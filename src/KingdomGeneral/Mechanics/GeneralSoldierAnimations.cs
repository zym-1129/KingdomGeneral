using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Godot;
using HarmonyLib;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

// Only immutable art/clip data is cached. Playback belongs to the creature node.
public static class GeneralSoldierAnimations
{
    public sealed class Clip
    {
        public int[] Indices { get; set; } = [];
        public bool Loop { get; set; }
    }
    public sealed class Frame { public int[] Rect { get; set; } = []; }
    public sealed class Asset
    {
        public string Id { get; set; } = "";
        public string File { get; set; } = "";
        public string Sha256 { get; set; } = "";
        public int Game { get; set; }
        public int[] Canvas { get; set; } = [];
        public float[] Anchor { get; set; } = [];
        public float DisplayScale { get; set; }
        public int Fps { get; set; }
        public int HitFrame { get; set; }
        public Dictionary<string, Clip> Animations { get; set; } = [];
        public Frame[] Frames { get; set; } = [];
    }
    private sealed class Catalog { public Asset[] Entries { get; set; } = []; }
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly Lazy<IReadOnlyDictionary<string, Asset>> CatalogData = new(() =>
        JsonSerializer.Deserialize<Catalog>(ReadResource("sources.json"), JsonOptions)!.Entries.ToDictionary(a => a.Id));
    private static readonly Dictionary<string, SpriteFrames> FrameCache = [];
    public static IReadOnlyDictionary<string, Asset> Assets => CatalogData.Value;

    public static string Key(GeneralSoldier soldier) => soldier.GetType().Name["General".Length..];
    public static byte[] ReadResource(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("KingdomGeneral.Assets.SoldierAnimations." + file)
            ?? throw new InvalidOperationException("Missing soldier animation: " + file);
        using var buffer = new MemoryStream(); stream.CopyTo(buffer); return buffer.ToArray();
    }
    public static float DeathDuration(GeneralSoldier soldier) => Assets[Key(soldier)].Animations["death"].Indices.Length / 30f;
    public static string AttackClip(string key, int sequence)
    {
        var clips = Assets[key].Animations.Keys.Where(k => k.StartsWith("attack", StringComparison.Ordinal)).ToArray();
        return clips[sequence % clips.Length];
    }

    private static SpriteFrames Frames(string key)
    {
        if (FrameCache.TryGetValue(key, out var cached)) return cached;
        var asset = Assets[key];
        using var image = new Image();
        if (image.LoadPngFromBuffer(ReadResource(asset.File)) != Error.Ok) throw new InvalidDataException(asset.File);
        var sheet = ImageTexture.CreateFromImage(image);
        var result = new SpriteFrames(); result.RemoveAnimation("default");
        foreach (var (name, clip) in asset.Animations)
        {
            result.AddAnimation(name); result.SetAnimationSpeed(name, asset.Fps); result.SetAnimationLoop(name, clip.Loop);
            foreach (var index in clip.Indices)
            {
                var r = asset.Frames[index].Rect;
                result.AddFrame(name, new AtlasTexture { Atlas = sheet, Region = new Rect2(r[0], r[1], r[2], r[3]) });
            }
        }
        FrameCache[key] = result; return result;
    }

    private static AnimatedSprite2D Sprite(string key)
    {
        var a = Assets[key];
        return new AnimatedSprite2D
        {
            Name = "Visuals", SpriteFrames = Frames(key), Centered = false,
            Scale = Vector2.One * a.DisplayScale,
            // Draw-space anchoring keeps native facing flips at this pet's
            // formation slot, and also preserves the holy impact's ground origin.
            Offset = new Vector2(-a.Canvas[0] * a.Anchor[0], -a.Canvas[1] * (1f - a.Anchor[1])),
            TextureFilter = CanvasItem.TextureFilterEnum.Linear
        };
    }
    public static NCreatureVisuals CreateVisuals(GeneralSoldier soldier)
    {
        var root = new NCreatureVisuals { Name = "General" + Key(soldier) + "Visuals" };
        var sprite = Sprite(Key(soldier));
        Add(root, sprite);
        Add(root, new Control { Name = "Bounds", Position = new Vector2(-43, -94), Size = new Vector2(86, 94), MouseFilter = Control.MouseFilterEnum.Ignore });
        Add(root, new Marker2D { Name = "IntentPos", Position = new Vector2(0, -110) });
        Add(root, new Marker2D { Name = "CenterPos", Position = new Vector2(0, -45) });
        Add(root, new Marker2D { Name = "OrbPos", Position = new Vector2(0, -110) });
        Add(root, new Marker2D { Name = "TalkPos", Position = new Vector2(0, -110) });
        sprite.AnimationFinished += () =>
        {
            if (GodotObject.IsInstanceValid(sprite) && sprite.Animation != "death") sprite.Play("idle");
        };
        sprite.Play("idle");
        return root;
    }
    private static void Add(NCreatureVisuals root, Node child)
    {
        root.AddChild(child); child.Owner = root; child.UniqueNameInOwner = true;
    }

    public sealed class Playback
    {
        private readonly AnimatedSprite2D? _sprite;
        private readonly Creature _soldier;
        private readonly long _start = Stopwatch.GetTimestamp();
        private readonly float _duration;
        private readonly float _hit;
        private readonly bool _holy;
        internal Playback(Creature soldier, AnimatedSprite2D? sprite, Asset asset, string clip, bool holy)
        {
            _soldier = soldier; _sprite = sprite; _holy = holy;
            _duration = asset.Animations[clip].Indices.Length / (float)asset.Fps;
            _hit = Math.Min(holy ? 15 : asset.HitFrame, asset.Animations[clip].Indices.Length - 1) / (float)asset.Fps;
        }
        // Multi-hit soldiers retain one original swing. Its second damage event
        // occurs later in the same animation, never by duplicating gameplay hits.
        public async Task WaitForHit(int index = 0)
        {
            if (_sprite is null) return;
            await WaitUntil(Math.Min(_duration, _hit + index * Math.Max(1f / 30f, (_duration - _hit) * 0.6f)));
            if (_holy && index == 0 && _soldier.IsAlive) ShowHolyStrike(_soldier);
        }
        public async Task Finish()
        {
            if (_sprite is null || !_soldier.IsAlive || !GodotObject.IsInstanceValid(_sprite)) return;
            await WaitUntil(_duration);
        }
        private async Task WaitUntil(float time)
        {
            var remaining = time - (float)Stopwatch.GetElapsedTime(_start).TotalSeconds;
            if (remaining > 0 && _soldier.IsAlive && GodotObject.IsInstanceValid(_sprite))
                await Cmd.CustomScaledWait(remaining, remaining);
        }
    }
    public static Playback BeginAttack(Creature soldier, bool holy = false)
    {
        var a = Assets[Key((GeneralSoldier)soldier.Monster!)];
        var clip = holy ? "holystrike" : AttackClip(a.Id, 0);
        AnimatedSprite2D? sprite = null;
        if (!TestMode.IsOn && soldier.GetCreatureNode() is { } node)
        {
            sprite = node.Visuals.Body as AnimatedSprite2D;
            if (sprite is not null && GodotObject.IsInstanceValid(sprite))
            {
                if (!holy)
                {
                    var sequence = sprite.GetMeta("GeneralAttackSequence", 0).AsInt32();
                    clip = AttackClip(a.Id, sequence);
                    sprite.SetMeta("GeneralAttackSequence", sequence + 1);
                }
                sprite.Stop(); sprite.Play(clip);
            }
        }
        return new Playback(soldier, sprite, a, clip, holy);
    }
    private static void ShowHolyStrike(Creature soldier)
    {
        var node = soldier.GetCreatureNode(); var room = NCombatRoom.Instance;
        if (node is null || room is null) return;
        // Original hit decal is an impact at the paladin's feet, not an enemy
        // actor or a second attack. Damage still belongs to the paladin once.
        var effect = Sprite("HolyStrike"); effect.Name = "GeneralHolyStrikeImpact";
        room.CombatVfxContainer.AddChild(effect);
        effect.GlobalPosition += node.GlobalPosition + new Vector2(35, 0);
        effect.AnimationFinished += effect.QueueFree;
        effect.Play("effect");
    }
    public static void Register(Harmony harmony) => harmony.CreateClassProcessor(typeof(DeathAnimation)).Patch();
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    private static class DeathAnimation
    {
        private static void Prefix(NCreature __instance)
        {
            if (!TestMode.IsOn && __instance.Entity.Monster is GeneralSoldier && __instance.Visuals.Body is AnimatedSprite2D sprite)
                sprite.Play("death");
        }
    }
}

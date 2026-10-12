using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Godot;
using HarmonyLib;
using KingdomGeneral.Monsters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

// Immutable art data only. Per-creature playback is kept on its own native node.
public static class GeneralEventMonsterAnimations
{
    public sealed class Clip
    {
        public int[] Indices { get; set; } = [];
        public bool Loop { get; set; }
    }
    public sealed class Sheet
    {
        public string File { get; set; } = "";
        public string Sha256 { get; set; } = "";
        public int[] Size { get; set; } = [];
    }
    public sealed class Frame
    {
        public string File { get; set; } = "";
        public int[] Rect { get; set; } = [];
    }
    public sealed class Asset
    {
        public string Id { get; set; } = "";
        public Sheet[] Files { get; set; } = [];
        public int Game { get; set; }
        public int[] Canvas { get; set; } = [];
        public float[] Origin { get; set; } = [];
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
    public static string Key(GeneralEventMonster monster) => monster.GetType().Name["General".Length..];
    public static byte[] ReadResource(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("KingdomGeneral.Assets.EventMonsterAnimations." + file)
            ?? throw new InvalidOperationException("Missing event enemy animation: " + file);
        using var buffer = new MemoryStream(); stream.CopyTo(buffer); return buffer.ToArray();
    }
    public static float DeathDuration(GeneralEventMonster monster)
    {
        var a = Assets[Key(monster)]; return a.Animations["death"].Indices.Length / (float)a.Fps;
    }
    private static SpriteFrames Frames(string key)
    {
        if (FrameCache.TryGetValue(key, out var cached)) return cached;
        var asset = Assets[key]; var sheets = new Dictionary<string, ImageTexture>();
        foreach (var file in asset.Files)
        {
            using var image = new Image();
            if (image.LoadPngFromBuffer(ReadResource(file.File)) != Error.Ok) throw new InvalidDataException(file.File);
            sheets.Add(file.File, ImageTexture.CreateFromImage(image));
        }
        var result = new SpriteFrames(); result.RemoveAnimation("default");
        foreach (var (name, clip) in asset.Animations)
        {
            result.AddAnimation(name); result.SetAnimationSpeed(name, asset.Fps); result.SetAnimationLoop(name, clip.Loop);
            foreach (var index in clip.Indices)
            {
                var f = asset.Frames[index]; var r = f.Rect;
                result.AddFrame(name, new AtlasTexture { Atlas = sheets[f.File], Region = new Rect2(r[0], r[1], r[2], r[3]) });
            }
        }
        FrameCache[key] = result; return result;
    }
    public static NCreatureVisuals CreateVisuals(GeneralEventMonster monster)
    {
        var key = Key(monster); var a = Assets[key]; var boss = key == "Overseer";
        var root = new NCreatureVisuals { Name = "General" + key + "Visuals" };
        var sprite = new AnimatedSprite2D
        {
            Name = "Visuals", SpriteFrames = Frames(key), Centered = false, FlipH = !boss,
            Scale = Vector2.One * a.DisplayScale, Position = -new Vector2(a.Origin[0], a.Origin[1]) * a.DisplayScale,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear
        };
        Add(root, sprite);
        var height = boss ? 400 : key == "Acolyte" ? 130 : 150;
        var width = boss ? 560 : 120;
        Add(root, new Control { Name = "Bounds", Position = new Vector2(-width / 2f, -height), Size = new Vector2(width, height), MouseFilter = Control.MouseFilterEnum.Ignore });
        Add(root, new Marker2D { Name = "IntentPos", Position = new Vector2(0, -height - 22) });
        Add(root, new Marker2D { Name = "CenterPos", Position = new Vector2(0, -height / 2f) });
        Add(root, new Marker2D { Name = "OrbPos", Position = new Vector2(0, -height - 22) });
        Add(root, new Marker2D { Name = "TalkPos", Position = new Vector2(0, -height - 22) });
        sprite.AnimationFinished += () =>
        {
            if (GodotObject.IsInstanceValid(sprite) && sprite.Animation != "death" && sprite.Animation != "sacrifice") sprite.Play("idle");
        };
        sprite.Play("idle"); return root;
    }
    private static void Add(NCreatureVisuals root, Node child)
    {
        root.AddChild(child); child.Owner = root; child.UniqueNameInOwner = true;
    }
    public sealed class Playback
    {
        private readonly AnimatedSprite2D? _sprite;
        private readonly Creature _creature;
        private readonly long _start = Stopwatch.GetTimestamp();
        private readonly float _duration;
        private readonly float _hit;
        internal Playback(Creature creature, AnimatedSprite2D? sprite, Asset a, string clip)
        {
            _creature = creature; _sprite = sprite;
            _duration = a.Animations[clip].Indices.Length / (float)a.Fps;
            _hit = Math.Min(a.HitFrame, a.Animations[clip].Indices.Length - 1) / (float)a.Fps;
        }
        public Task WaitForHit() => WaitUntil(_hit);
        public Task Finish() => WaitUntil(_duration);
        private async Task WaitUntil(float time)
        {
            if (_sprite is null || !_creature.IsAlive || !GodotObject.IsInstanceValid(_sprite)) return;
            var remaining = time - (float)Stopwatch.GetElapsedTime(_start).TotalSeconds;
            if (remaining > 0) await Cmd.CustomScaledWait(remaining, remaining);
        }
    }
    public static Playback Begin(Creature creature, string clip)
    {
        var a = Assets[Key((GeneralEventMonster)creature.Monster!)];
        AnimatedSprite2D? sprite = null;
        if (!TestMode.IsOn && creature.GetCreatureNode() is { } node)
        {
            sprite = node.Visuals.Body as AnimatedSprite2D;
            if (sprite is not null && GodotObject.IsInstanceValid(sprite))
            {
                if (clip == "attack" && a.Id == "AcolyteTentacle")
                {
                    var sequence = sprite.GetMeta("GeneralTentacleAttackSequence", 0).AsInt32();
                    clip = sequence % 2 == 0 ? "attack" : "attack2";
                    sprite.SetMeta("GeneralTentacleAttackSequence", sequence + 1);
                }
                sprite.Stop(); sprite.Play(clip);
            }
        }
        return new Playback(creature, sprite, a, clip);
    }
    public static void Register(Harmony harmony) => harmony.CreateClassProcessor(typeof(DeathAnimation)).Patch();
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    private static class DeathAnimation
    {
        private static void Prefix(NCreature __instance)
        {
            if (!TestMode.IsOn && __instance.Entity.Monster is GeneralEventMonster && __instance.Visuals.Body is AnimatedSprite2D sprite)
                sprite.Play("death");
        }
    }
}

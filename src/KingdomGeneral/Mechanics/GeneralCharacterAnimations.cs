using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Godot;
using HarmonyLib;
using KingdomGeneral.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

public static class GeneralCharacterAnimations
{
    public sealed class Clip
    {
        public string Id { get; set; } = "";
        public string File { get; set; } = "";
        public string Sha256 { get; set; } = "";
        public float Fps { get; set; }
        public bool Loop { get; set; }
        public int[] Pivot { get; set; } = [];
        public int? ImpactFrame { get; set; }
        public int[][] Rects { get; set; } = [];
        public float Duration => Rects.Length / Fps;
    }
    public sealed class Catalog
    {
        public float DisplayScale { get; set; }
        public string MasterSha256 { get; set; } = "";
        public Clip[] Entries { get; set; } = [];
    }
    private static readonly Lazy<Catalog> Data = new(() => JsonSerializer.Deserialize<Catalog>(ReadResource("sources.json"),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!);
    public static Catalog Assets => Data.Value;
    private static SpriteFrames? _frames;
    private static readonly ConditionalWeakTable<NCreatureVisuals, Playback> Players = new();

    public static byte[] ReadResource(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("KingdomGeneral.Assets.CharacterAnimations." + file)
            ?? throw new InvalidDataException("Missing General animation: " + file);
        using var buffer = new MemoryStream(); stream.CopyTo(buffer); return buffer.ToArray();
    }
    private static SpriteFrames Frames()
    {
        if (_frames is not null) return _frames;
        var frames = new SpriteFrames(); frames.RemoveAnimation("default");
        foreach (var clip in Assets.Entries)
        {
            using var image = new Image();
            if (image.LoadPngFromBuffer(ReadResource(clip.File)) != Error.Ok) throw new InvalidDataException(clip.File);
            var atlas = ImageTexture.CreateFromImage(image);
            frames.AddAnimation(clip.Id); frames.SetAnimationSpeed(clip.Id, clip.Fps); frames.SetAnimationLoop(clip.Id, clip.Loop);
            foreach (var r in clip.Rects)
                frames.AddFrame(clip.Id, new AtlasTexture { Atlas = atlas, Region = new Rect2(r[0], r[1], r[2], r[3]) });
        }
        return _frames = frames;
    }
    public static NCreatureVisuals CreateVisuals()
    {
        var root = new NCreatureVisuals { Name = "GeneralCharacterVisuals" };
        var pivot = Assets.Entries[0].Pivot;
        var sprite = new AnimatedSprite2D
        {
            Name = "Visuals", SpriteFrames = Frames(), Centered = false,
            Scale = Vector2.One * Assets.DisplayScale,
            // SurroundedPower flips the body's Scale. Keep its transform at
            // the feet; the image registration belongs in drawing coordinates.
            Offset = -new Vector2(pivot[0], pivot[1]),
            TextureFilter = CanvasItem.TextureFilterEnum.Linear
        };
        Add(root, sprite);
        Add(root, new Control { Name = "Bounds", Position = new Vector2(-180, -285), Size = new Vector2(360, 285), MouseFilter = Control.MouseFilterEnum.Ignore });
        Add(root, new Control { Name = "FormVfx", MouseFilter = Control.MouseFilterEnum.Ignore });
        Add(root, new Marker2D { Name = "CenterPos", Position = new Vector2(0, -145) });
        foreach (var name in new[] { "IntentPos", "OrbPos", "TalkPos" })
            Add(root, new Marker2D { Name = name, Position = new Vector2(0, -310) });
        Players.Add(root, new Playback(sprite));
        sprite.Play("idle_loop");
        return root;
    }
    private static void Add(NCreatureVisuals root, Node child)
    {
        root.AddChild(child); child.Owner = root; child.UniqueNameInOwner = true;
    }
    private sealed class Playback
    {
        public readonly AnimatedSprite2D Sprite;
        private readonly GeneralCharacterAnimationState _state = new();
        private Creature? _creature;
        public Playback(AnimatedSprite2D sprite)
        {
            Sprite = sprite;
            sprite.AnimationFinished += () =>
            {
                if (_creature is { } c && _state.Finish(c.CurrentHp, c.MaxHp)) Play();
            };
            sprite.TreeExiting += () =>
            {
                if (_creature is not { } c) return;
                c.CurrentHpChanged -= HpChanged; c.MaxHpChanged -= HpChanged;
                _creature = null;
            };
        }
        public void Bind(Creature creature)
        {
            if (ReferenceEquals(_creature, creature)) return;
            if (_creature is { } previous)
            {
                previous.CurrentHpChanged -= HpChanged; previous.MaxHpChanged -= HpChanged;
            }
            _creature = creature;
            creature.CurrentHpChanged += HpChanged; creature.MaxHpChanged += HpChanged;
            Trigger(creature.IsDead ? "Dead" : "Idle");
            if (creature.IsDead) { Sprite.Stop(); Sprite.Frame = 11; }
        }
        private void HpChanged(int before, int after)
        {
            if (_creature is { } c && _state.RefreshHealth(c.CurrentHp, c.MaxHp)) Play();
        }
        public void Trigger(string trigger)
        {
            if (_creature is { } c && _state.Trigger(trigger, c.CurrentHp, c.MaxHp)) Play();
        }
        private void Play()
        {
            // Native TriggerAnim halves attack/cast waits in Fast mode. Keep the impact frame aligned.
            Sprite.SpeedScale = _state.Clip is "attack" or "cast" && SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? 2f : 1f;
            Sprite.Stop(); Sprite.Play(_state.Clip);
        }
    }
    private static bool TryGet(NCreature node, out Playback playback)
    {
        playback = null!;
        return node.Entity.Player?.Character is General && Players.TryGetValue(node.Visuals, out playback!);
    }
    public static void Register(Harmony harmony)
    {
        foreach (var type in new[] { typeof(Ready), typeof(Trigger), typeof(Death), typeof(Revive), typeof(ReviveIdle), typeof(Length),
            typeof(Remaining), typeof(Hurt), typeof(Idle), typeof(CardCasting), typeof(Relax) })
            harmony.CreateClassProcessor(type).Patch();
    }
    [HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
    private static class Ready
    {
        private static void Postfix(NCreature __instance)
        {
            if (TryGet(__instance, out var playback)) playback.Bind(__instance.Entity);
        }
    }
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
    private static class Trigger
    {
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(NCreature __instance, string trigger)
        {
            if (!TryGet(__instance, out var playback)) return true;
            playback.Trigger(trigger); return false; // One dispatcher, before BaseLib's generic alias handler.
        }
    }
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    private static class Death
    {
        private static void Prefix(NCreature __instance)
        {
            if (!TryGet(__instance, out var playback) || __instance.DeathAnimationTask is { IsCompleted: false }) return;
            playback.Trigger("Dead");
            SfxCmd.PlayDeath(__instance.Entity.Player!);
            __instance.Visuals.RemoveFormVfx();
            // BaseLib's AnimDie wrapper plays die and awaits General.DeathAnimTime;
            // leave native UI/fade/cancellation/removal and its fast/instant rules intact.
        }
    }
    [HarmonyPatch(typeof(NCreature), "ImmediatelySetIdle")]
    private static class ReviveIdle
    {
        private static void Prefix(NCreature __instance)
        {
            if (TryGet(__instance, out var playback)) playback.Trigger("Revive");
        }
    }
    [HarmonyPatch(typeof(NCreature), "AnimTempRevive")]
    private static class Revive
    {
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(NCreature __instance)
        {
            if (!TryGet(__instance, out var playback)) return true;
            // BaseLib 3.4.7 treats a found AnimatedSprite2D as handled even if
            // its requested revive clip is absent. Explicitly preserve the native
            // 0.2s fade-out -> idle -> 0.2s fade-in for this seven-clip character.
            var tween = __instance.CreateTween();
            tween.TweenProperty(__instance.Visuals, "modulate:a", 0f, 0.2);
            tween.TweenCallback(Callable.From(() => playback.Trigger("Revive")));
            tween.TweenProperty(__instance.Visuals, "modulate:a", 1f, 0.2);
            return false;
        }
    }
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.GetCurrentAnimationLength))]
    private static class Length
    {
        private static bool Prefix(NCreature __instance, ref float __result)
        {
            if (!TryGet(__instance, out var p)) return true;
            __result = Assets.Entries.Single(c => c.Id == p.Sprite.Animation).Duration / p.Sprite.SpeedScale; return false;
        }
    }
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.GetCurrentAnimationTimeRemaining))]
    private static class Remaining
    {
        private static bool Prefix(NCreature __instance, ref float __result)
        {
            if (!TryGet(__instance, out var p)) return true;
            var clip = Assets.Entries.Single(c => c.Id == p.Sprite.Animation);
            __result = p.Sprite.IsPlaying() ? Math.Max(0, (clip.Rects.Length - p.Sprite.Frame - p.Sprite.FrameProgress) / clip.Fps / p.Sprite.SpeedScale) : 0;
            return false;
        }
    }
    [HarmonyPatch(typeof(NCreatureVisuals), nameof(NCreatureVisuals.IsPlayingHurtAnimation))]
    private static class Hurt
    {
        private static bool Prefix(NCreatureVisuals __instance, ref bool __result)
        {
            if (!Players.TryGetValue(__instance, out var p)) return true;
            __result = p.Sprite.Animation == "hurt"; return false;
        }
    }
    [HarmonyPatch(typeof(NCreatureVisuals), nameof(NCreatureVisuals.IsPlayingIdleAnimation))]
    private static class Idle
    {
        private static bool Prefix(NCreatureVisuals __instance, ref bool __result)
        {
            if (!Players.TryGetValue(__instance, out var p)) return true;
            __result = p.Sprite.Animation == "idle_loop" || p.Sprite.Animation == "low_health_loop"; return false;
        }
    }
    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
    private static class CardCasting
    {
        private static void Postfix(CardPlay __1, ref Task __result)
        {
            if (!TestMode.IsOn && __1.IsFirstInSeries && __1.Card.Owner.Character is General
                && __1.Card.Type is CardType.Skill or CardType.Power)
                __result = CastAfterHooks(__result, __1);
        }
        private static async Task CastAfterHooks(Task hooks, CardPlay play)
        {
            await hooks;
            await CreatureCmd.TriggerAnim(play.Card.Owner.Creature, play.Card.Type == CardType.Power ? "PowerUp" : "Cast", play.Card.Owner.Character.CastAnimDelay);
        }
    }
    [HarmonyPatch(typeof(NCreature), "OnCombatEnded")]
    private static class Relax
    {
        private static void Postfix(NCreature __instance)
        {
            if (__instance.Entity.IsAlive && TryGet(__instance, out var p)) p.Trigger("Relaxed");
        }
    }
}

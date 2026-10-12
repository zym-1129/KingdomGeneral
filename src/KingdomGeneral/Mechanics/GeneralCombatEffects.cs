using System.Reflection;
using System.Text.Json;
using Godot;
using KingdomGeneral.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

// Presentation only: no random selection, DamageCmd, powers, cooldown or saves.
public static class GeneralCombatEffects
{
    public sealed class Frame { public string File { get; set; } = ""; public int[] Rect { get; set; } = []; }
    public sealed class Sheet { public string File { get; set; } = ""; public string Sha256 { get; set; } = ""; public int[] Size { get; set; } = []; }
    public sealed class Asset
    {
        public string Id { get; set; } = "";
        public int Game { get; set; }
        public int Fps { get; set; }
        public int[] Canvas { get; set; } = [];
        public float[] Origin { get; set; } = [];
        public float DisplayScale { get; set; }
        public Sheet[] Files { get; set; } = [];
        public Frame[] Frames { get; set; } = [];
    }
    public sealed class Route
    {
        public string CardId { get; set; } = "";
        public string[] Effects { get; set; } = [];
        public string Target { get; set; } = "selected";
        public int Repeat { get; set; } = 1;
        public float Gap { get; set; }
        public bool Travel { get; set; }
        public float ImpactDelay { get; set; }
    }
    private sealed class Catalog
    {
        public Asset[] Entries { get; set; } = [];
        public Route[] Cards { get; set; } = [];
        public Dictionary<string, string> Excluded { get; set; } = [];
    }
    private static readonly Lazy<Catalog> Data = new(() => JsonSerializer.Deserialize<Catalog>(ReadResource("sources.json"),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!);
    private static readonly Lazy<IReadOnlyDictionary<string, Asset>> AssetData = new(() => Data.Value.Entries.ToDictionary(e => e.Id));
    private static readonly Lazy<IReadOnlyDictionary<string, Route>> RouteData = new(() => Data.Value.Cards.ToDictionary(e => e.CardId));
    private static readonly Dictionary<string, SpriteFrames> FrameCache = [];
    public static IReadOnlyDictionary<string, Asset> Assets => AssetData.Value;
    public static IReadOnlyDictionary<string, Route> Routes => RouteData.Value;
    public static IReadOnlyDictionary<string, string> Excluded => Data.Value.Excluded;
    public static byte[] ReadResource(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("KingdomGeneral.Assets.CombatEffects." + file)
            ?? throw new InvalidDataException("Missing combat effect: " + file);
        using var buffer = new MemoryStream(); stream.CopyTo(buffer); return buffer.ToArray();
    }
    private static SpriteFrames Frames(string key)
    {
        if (FrameCache.TryGetValue(key, out var cached)) return cached;
        var a = Assets[key]; var textures = new Dictionary<string, ImageTexture>();
        foreach (var page in a.Files)
        {
            using var image = new Image();
            if (image.LoadPngFromBuffer(ReadResource(page.File)) != Error.Ok) throw new InvalidDataException(page.File);
            textures.Add(page.File, ImageTexture.CreateFromImage(image));
        }
        var frames = new SpriteFrames(); frames.RemoveAnimation("default");
        frames.AddAnimation("effect"); frames.SetAnimationLoop("effect", false); frames.SetAnimationSpeed("effect", a.Fps);
        foreach (var f in a.Frames)
        {
            var r = f.Rect;
            var texture = new AtlasTexture { Atlas = textures[f.File], Region = new Rect2(r[0], r[1], r[2], r[3]) };
            frames.AddFrame("effect", texture, a.Frames.Length == 1 ? 10 : 1);
        }
        FrameCache[key] = frames; return frames;
    }
    private static bool Enabled => !TestMode.IsOn && !NonInteractiveMode.IsActive && NCombatRoom.Instance is not null;
    private static Vector2? Center(Creature c) => c.GetCreatureNode()?.VfxSpawnPosition;
    private static Vector2? Feet(Creature c) => c.GetCreatureNode()?.GlobalPosition;
    private static bool Ground(string key) => key is "LavaGround" or "LavaSmoke" or "FrostSpikes" or "FireColumn" or "SoulHit" or "ThunderHit" or "OverseerCrater";

    // One finite native tween owns start delay, movement/fade and cleanup. It is
    // bound to the effect root, so room exit/disposal cancels it automatically.
    private static bool Spawn(string key, Vector2 position, float delay = 0, Vector2? from = null, Vector2? beamStart = null)
    {
        var room = NCombatRoom.Instance;
        if (room is null || !GodotObject.IsInstanceValid(room)) return false;
        Node2D? root = null;
        try
        {
            var a = Assets[key]; var duration = Math.Max(10f / a.Fps, a.Frames.Length / (float)a.Fps);
            root = new Node2D { Name = "GeneralEffect" + key, Visible = false };
            var sprite = new AnimatedSprite2D
            {
                SpriteFrames = Frames(key), Centered = false,
                Position = -new Vector2(a.Origin[0], a.Origin[1]) * a.DisplayScale,
                Scale = Vector2.One * a.DisplayScale, TextureFilter = CanvasItem.TextureFilterEnum.Linear
            };
            root.AddChild(sprite); room.CombatVfxContainer.AddChild(root);
            root.GlobalPosition = from ?? position;
            if (from is { } origin) root.Rotation = (position - origin).Angle();
            if (beamStart is { } start)
            {
                var delta = position - start;
                root.GlobalPosition = (position + start) / 2;
                // The original ray's long texture axis follows source→target.
                var vertical = a.Canvas[1] > a.Canvas[0];
                var scale = key == "OverseerRay" ? 100f / Math.Min(a.Canvas[0], a.Canvas[1]) : a.DisplayScale;
                sprite.Scale = vertical ? new Vector2(scale, delta.Length() / a.Canvas[1]) : new Vector2(delta.Length() / a.Canvas[0], scale);
                sprite.Position = -new Vector2(a.Canvas[0], a.Canvas[1]) * sprite.Scale / 2;
                root.Rotation = delta.Angle() - (vertical ? MathF.PI / 2 : 0);
            }
            var ownedRoot = root;
            var tween = root.CreateTween();
            if (delay > 0) tween.TweenInterval(delay);
            tween.TweenCallback(Callable.From(() => { ownedRoot.Visible = true; sprite.Play("effect"); }));
            if (from is not null)
            {
                tween.TweenProperty(root, "global_position", position, .22);
                duration = Math.Max(.23f, duration);
                tween.TweenInterval(Math.Max(0, duration - .22f));
            }
            else tween.TweenInterval(duration);
            tween.TweenProperty(root, "modulate:a", 0f, .10);
            tween.TweenCallback(Callable.From(ownedRoot.QueueFree));
            return true;
        }
        catch (Exception error)
        {
            if (root is not null && GodotObject.IsInstanceValid(root)) root.QueueFree();
            GD.PushWarning($"[KingdomGeneral] Combat effect {key}: {error.Message}");
            return false; // Art cannot interrupt a card or enemy turn.
        }
    }
    public static int Repeats(GeneralCard card, Route route) => card.DesignId switch
    {
        "GENERAL_REPEATING_CROSSBOW" => card.IsUpgraded ? 6 : 5,
        "GENERAL_BRAVE_CHARGE" => GeneralSoldierCmd.Active(card.Owner).Count() * (card.IsUpgraded ? 3 : 2),
        "GENERAL_RAIN_OF_ARROWS" => card.Owner.Creature.GetPower<Powers.GeneralArcherTowerPower>()?.Level ?? 0,
        _ => route.Repeat
    };
    public static async Task PlayCard(GeneralCard card, CardPlay play)
    {
        if (!Enabled || card.CombatState is null || !card.Owner.Creature.IsAlive || !Routes.TryGetValue(card.DesignId, out var route) || route.Target == "resolved") return;
        if (card.DesignId == "GENERAL_FINISHING_FIRE" && card.Owner.Creature.GetPower<Powers.GeneralArcherTowerPower>() is null) return;
        var targets = route.Target switch
        {
            "owner" => new[] { card.Owner.Creature },
            "allies" => new[] { card.Owner.Creature }.Concat(GeneralSoldierCmd.Active(card.Owner)).ToArray(),
            "enemies" or "enemyArea" => GeneralTowerDamage.Enemies(card.Owner.Creature),
            _ => play.Target is { IsAlive: true } target ? new[] { target } : []
        };
        var repeats = Repeats(card, route); var played = false;
        var area = targets.Select(Center).OfType<Vector2>().ToArray();
        if (route.Target == "enemyArea" && area.Length > 0)
        {
            var center = area.Aggregate(Vector2.Zero, (v, p) => v + p) / area.Length;
            played |= Sequence(route, center, Center(card.Owner.Creature), repeats);
        }
        else foreach (var target in targets.Where(c => c.IsAlive))
        {
            if (Center(target) is not { } center) continue;
            for (var i = 0; i < repeats; i++)
                for (var j = 0; j < route.Effects.Length; j++)
                {
                    var key = route.Effects[j]; var point = Ground(key) ? Feet(target) ?? center : center;
                    if (key == "StormCloud" && i > 0) continue;
                    // Tall ray textures end at the target rather than bisecting it.
                    if (key is "ThunderRay" or "FlashLightning") point += new Vector2(0, -270);
                    if (key == "StormCloud") point += new Vector2(0, -155);
                    if (key == "SoulFall") point += new Vector2(0, -100);
                    var from = route.Travel && j == 0 ? key == "Fireball" ? point + new Vector2(-100, -320) : Center(card.Owner.Creature) : null;
                    var hitDelay = route.Travel && j > 0 ? .22f : key == "SoulHit" ? .43f : key == "StormBolt" ? .1f : 0;
                    played |= Spawn(key, point, i * route.Gap + hitDelay, from, key == "StormBolt" ? center + new Vector2(0, -155) : null);
                }
        }
        if (played) await Cmd.CustomScaledWait(route.ImpactDelay, route.ImpactDelay);
    }
    public static async Task PlayResolvedTarget(GeneralCard card, Creature target)
    {
        // The native attack has already chosen this target. Never make a second
        // random selection or imply that a random attack hits every enemy.
        if (!Enabled || !target.IsAlive || !Routes.TryGetValue(card.DesignId, out var route) || route.Target != "resolved" || Center(target) is not { } center) return;
        var played = false;
        foreach (var key in route.Effects)
            played |= Spawn(key, key == "ThunderRay" ? center + new Vector2(0, -270) : Feet(target) ?? center);
        if (played) await Cmd.CustomScaledWait(route.ImpactDelay, route.ImpactDelay);
    }
    private static bool Sequence(Route route, Vector2 point, Vector2? source, int repeats)
    {
        var played = false;
        for (var i = 0; i < repeats; i++)
            for (var j = 0; j < route.Effects.Length; j++)
                played |= Spawn(route.Effects[j], point, i * route.Gap + (route.Travel && j > 0 ? .22f : 0), route.Travel && j == 0 ? source : null);
        return played;
    }
    public static async Task PlayOverseer(Creature source, IEnumerable<Creature> targets, string clip)
    {
        if (!Enabled || !source.IsAlive || Center(source) is not { } eye) return;
        var played = false;
        foreach (var target in targets.Where(c => c.IsAlive))
        {
            if (Center(target) is not { } center) continue;
            if (clip == "slam")
            {
                for (var i = 0; i < 2; i++)
                {
                    played |= Spawn("OverseerCrater", Feet(target) ?? center, i * .18f);
                    played |= Spawn("OverseerHit", center, i * .18f);
                }
            }
            else
            {
                played |= Spawn("OverseerRay", center, beamStart: eye);
                played |= Spawn("OverseerHit", center, .1f);
            }
        }
        if (played) await Cmd.CustomScaledWait(.12f, .12f);
    }
}

using System.Reflection;
using System.Text.Json;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
namespace KingdomGeneral.Mechanics;

public static class GeneralNonCombatAnimations
{
    public const string MerchantPath = "res://KingdomGeneral/noncombat/merchant.tscn";
    public const string RestPath = "res://KingdomGeneral/noncombat/rest.tscn";
    public const string Marker = "kingdomgeneral_noncombat";
    private static readonly Dictionary<string, PackedScene> Scenes = [];
    private static SpriteFrames? _frames;
    private static readonly Lazy<JsonDocument> Data = new(() => JsonDocument.Parse(Read("sources.json")));
    public static JsonElement Assets => Data.Value.RootElement;
    public static byte[] Read(string file)
    {
        using var stream = typeof(GeneralNonCombatAnimations).Assembly.GetManifestResourceStream("KingdomGeneral.Assets.NonCombatAnimations." + file)
            ?? throw new InvalidDataException(file);
        using var buffer = new MemoryStream(); stream.CopyTo(buffer); return buffer.ToArray();
    }
    public static bool OwnsScene(string path) => path is MerchantPath or RestPath;
    public static bool IsOurs(Node node) => node.HasMeta(Marker);
    public static string RestAnimation(int act) => act switch { 0 => "overgrowth_loop", 1 => "hive_loop", 2 => "glory_loop", _ => throw new ArgumentOutOfRangeException(nameof(act)) };
    public static SpriteFrames Frames()
    {
        if (_frames is not null) return _frames;
        var frames = new SpriteFrames(); frames.RemoveAnimation("default");
        foreach (var e in Assets.GetProperty("entries").EnumerateArray())
        {
            using var image = new Image();
            if (image.LoadPngFromBuffer(Read(e.GetProperty("file").GetString()!)) != Error.Ok) throw new InvalidDataException("Noncombat PNG");
            var atlas = ImageTexture.CreateFromImage(image);
            var names = e.GetProperty("id").GetString() == "merchant" ? new[] { "relaxed_loop" } : new[] { RestAnimation(0), RestAnimation(1), RestAnimation(2) };
            foreach (var name in names)
            {
                frames.AddAnimation(name); frames.SetAnimationSpeed(name, e.GetProperty("fps").GetDouble()); frames.SetAnimationLoop(name, true);
                foreach (var row in e.GetProperty("rects").EnumerateArray())
                {
                    var r = row.EnumerateArray().Select(x => x.GetInt32()).ToArray();
                    frames.AddFrame(name, new AtlasTexture { Atlas = atlas, Region = new Rect2(r[0], r[1], r[2], r[3]) });
                }
            }
        }
        // Game-over can request die while the player is in the shop. Reuse the
        // already accepted real death sequence instead of ignoring that request.
        var death = GeneralCharacterAnimations.Assets.Entries.Single(c => c.Id == "die");
        using (var image = new Image())
        {
            if (image.LoadPngFromBuffer(GeneralCharacterAnimations.ReadResource(death.File)) != Error.Ok) throw new InvalidDataException(death.File);
            var atlas = ImageTexture.CreateFromImage(image);
            frames.AddAnimation("die"); frames.SetAnimationSpeed("die", death.Fps); frames.SetAnimationLoop("die", false);
            foreach (var r in death.Rects) frames.AddFrame("die", new AtlasTexture { Atlas = atlas, Region = new Rect2(r[0], r[1], r[2], r[3]) });
        }
        return _frames = frames;
    }
    public static PackedScene Scene(string path)
    {
        if (!OwnsScene(path)) throw new ArgumentOutOfRangeException(nameof(path));
        if (Scenes.TryGetValue(path, out var cached)) return cached;
        var rest = path == RestPath;
        var fallback = rest ? "res://scenes/rest_site/characters/ironclad_rest_site.tscn" : "res://scenes/merchant/characters/ironclad_merchant.tscn";
        // Clone the genuine native root and interaction nodes; never edit its resource.
        var node = ResourceLoader.Load<PackedScene>(fallback).Instantiate<Node2D>();
        foreach (var child in node.GetChildren().Where(c => c.GetClass() == "SpineSprite").ToArray())
        { node.RemoveChild(child); child.Free(); }
        node.SetMeta(Marker, rest ? "rest" : "merchant");
        node.Name = rest ? "GeneralRestSite" : "GeneralMerchant";
        var scale = Assets.GetProperty(rest ? "restScale" : "merchantScale").GetSingle();
        var foot = rest ? new Vector2(60, 240) : Vector2.Zero;
        var sprite = new AnimatedSprite2D { Name = "GeneralBody", SpriteFrames = Frames(), Centered = false,
            Scale = Vector2.One * scale, Position = foot - new Vector2(320,464) * scale,
            Autoplay = rest ? RestAnimation(0) : "relaxed_loop", TextureFilter = CanvasItem.TextureFilterEnum.Linear };
        node.AddChild(sprite); sprite.Owner = node; sprite.UniqueNameInOwner = true;
        node.MoveChild(sprite, 0);
        if (rest)
        {
            var limits = Assets.GetProperty("entries").EnumerateArray().Single(e => e.GetProperty("id").GetString() == "campfire").GetProperty("bounds").EnumerateArray().Select(v => v.GetInt32()).ToArray();
            var rect = new Rect2(sprite.Position + new Vector2(limits[0],limits[1]) * scale, new Vector2(limits[2]-limits[0],limits[3]-limits[1]) * scale).Grow(18);
            var bounds = node.GetNode<Control>("%Hitbox"); bounds.Position = rect.Position; bounds.Size = rect.Size;
            var reticle = node.GetNode<Control>("%SelectionReticle"); reticle.Position = bounds.Position; reticle.Size = bounds.Size;
            node.GetNode<Control>("%ThoughtBubbleLeft").Position = new Vector2(rect.Position.X+50,rect.Position.Y-15);
            node.GetNode<Control>("%ThoughtBubbleRight").Position = new Vector2(rect.End.X-50,rect.Position.Y-15);
        }
        var result = new PackedScene();
        var error = result.Pack(node); node.Free();
        if (error != Error.Ok) throw new InvalidDataException("Cannot pack General noncombat scene: " + error);
        result.TakeOverPath(path); Scenes[path] = result; return result;
    }
    // Some shared character factories validate Exists/Load before using AssetCache.
    // Publish the pinned PackedScenes before any character path can be inspected.
    public static void PrepareScenes()
    {
        Scene(RestPath);
        Scene(MerchantPath);
    }
    public static void Register()
    {
        var h = new Harmony("KingdomGeneral.NonCombat");
        h.CreateClassProcessor(typeof(MerchantReady)).Patch(); h.CreateClassProcessor(typeof(MerchantPlay)).Patch();
        h.CreateClassProcessor(typeof(RestReady)).Patch(); h.CreateClassProcessor(typeof(RestFlip)).Patch();
    }
    [HarmonyPatch(typeof(NMerchantCharacter), nameof(NMerchantCharacter._Ready))]
    private static class MerchantReady
    {
        private static bool Prefix(NMerchantCharacter __instance)
        { if (!IsOurs(__instance)) return true; __instance.GetNode<AnimatedSprite2D>("%GeneralBody").Play("relaxed_loop"); return false; }
    }
    [HarmonyPatch(typeof(NMerchantCharacter), nameof(NMerchantCharacter.PlayAnimation))]
    private static class MerchantPlay
    {
        private static bool Prefix(NMerchantCharacter __instance, string anim, bool loop)
        {
            if (!IsOurs(__instance)) return true;
            var sprite = __instance.GetNode<AnimatedSprite2D>("%GeneralBody");
            if (sprite.SpriteFrames.HasAnimation(anim)) { sprite.Frame = 0; sprite.Play(anim); }
            return false;
        }
    }
    [HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready))]
    private static class RestReady
    {
        private static void Postfix(NRestSiteCharacter __instance)
        { if (IsOurs(__instance)) __instance.GetNode<AnimatedSprite2D>("%GeneralBody").Play(RestAnimation(__instance.Player.RunState.CurrentActIndex)); }
    }
    [HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter.FlipX))]
    private static class RestFlip
    {
        private static void Postfix(NRestSiteCharacter __instance)
        { if (!IsOurs(__instance)) return; var sprite = __instance.GetNode<AnimatedSprite2D>("%GeneralBody"); sprite.Scale = new Vector2(-sprite.Scale.X,sprite.Scale.Y); sprite.Position = new Vector2(-sprite.Position.X,sprite.Position.Y); }
    }
}

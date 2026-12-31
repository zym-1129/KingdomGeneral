using System.Reflection;
using Godot;
using HarmonyLib;
using KingdomGeneral.Characters;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

// Only immutable textures are shared. Native NHandImage owns movement and gestures.
public static class GeneralHandAssets
{
    public const string Prefix = "res://KingdomGeneral/hands/";
    public static readonly string[] Keys = ["Point", "Rock", "Paper", "Scissors"];
    private static readonly Dictionary<string, Texture2D> Textures = [];
    // Events can ask AssetCache for CharacterModel's native paths before
    // the four hand getters run. Both names must resolve to one pinned texture.
    private static readonly Dictionary<string, string> PathKeys = Keys
        .SelectMany(key => new[] {
            (Path: Prefix + key + ".png", Key: key),
            (Path: $"res://images/ui/hands/multiplayer_hand_kingdomgeneral-general_{key.ToLowerInvariant()}.png", Key: key)
        }).ToDictionary(item => item.Path, item => item.Key, StringComparer.Ordinal);
    public static bool Owns(string path) => path != null && PathKeys.ContainsKey(path);
    public static Texture2D TextureForPath(string path) => Texture(PathKeys[path]);
    public static Texture2D Texture(string key)
    {
        if (Textures.TryGetValue(key, out var texture)) return texture;
        if (!Keys.Contains(key)) throw new ArgumentOutOfRangeException(nameof(key));
        using var stream = typeof(GeneralHandAssets).Assembly.GetManifestResourceStream("KingdomGeneral.Assets.Hands." + key + ".png")
            ?? throw new InvalidDataException("Missing hand: " + key);
        using var bytes = new MemoryStream(); stream.CopyTo(bytes);
        using var image = new Image();
        if (image.LoadPngFromBuffer(bytes.ToArray()) != Error.Ok) throw new InvalidDataException(key);
        texture = ImageTexture.CreateFromImage(image);
        texture.TakeOverPath(Prefix + key + ".png");
        Textures[key] = texture; return texture;
    }
    public static void InstallPatches(Harmony harmony) => harmony.CreateClassProcessor(typeof(HandTextures)).Patch();
    [HarmonyPatch]
    private static class HandTextures
    {
        private static IEnumerable<MethodBase> TargetMethods() => new[] {"ArmPointingTexture", "ArmRockTexture", "ArmPaperTexture", "ArmScissorsTexture"}
            .Select(name => (MethodBase)AccessTools.PropertyGetter(typeof(CharacterModel), name));
        private static bool Prefix(CharacterModel __instance, MethodBase __originalMethod, ref Texture2D __result)
        {
            if (__instance is not General) return true;
            var key = __originalMethod.Name switch
            {
                "get_ArmPointingTexture" => "Point", "get_ArmRockTexture" => "Rock",
                "get_ArmPaperTexture" => "Paper", "get_ArmScissorsTexture" => "Scissors",
                _ => throw new InvalidOperationException(__originalMethod.Name)
            };
            __result = Texture(key); return false;
        }
    }
}

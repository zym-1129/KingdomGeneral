using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using HarmonyLib;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Models;
internal static class HandAssetChecks
{
    public static int Run()
    {
        var checks = 0;
        void Check(bool value, string why) { if (!value) throw new InvalidOperationException(why); checks++; }
        var cache = (Dictionary<string, Texture2D>)AccessTools.Field(typeof(GeneralHandAssets), "Textures").GetValue(null)!;
        var assembly = typeof(GeneralHandAssets).Assembly;
        using var manifest = JsonDocument.Parse(assembly.GetManifestResourceStream("KingdomGeneral.Assets.Hands.sources.json")!);
        var assets = (AssetCache)RuntimeHelpers.GetUninitializedObject(typeof(AssetCache));
        var filter = AccessTools.Method(AccessTools.Inner(typeof(GeneralUIAssets), "PreloadOwnedAsset"), "Prefix");
        const string foreign = "res://images/ui/hands/multiplayer_hand_ironclad_point.png";
        var character = ModelDb.Character<General>();
        foreach (var e in manifest.RootElement.GetProperty("entries").EnumerateArray())
        {
            var key = e.GetProperty("key").GetString()!;
            using var stream = assembly.GetManifestResourceStream("KingdomGeneral.Assets.Hands." + key + ".png")!;
            using var bytes = new MemoryStream(); stream.CopyTo(bytes); var raw = bytes.ToArray();
            Check(Convert.ToHexString(SHA256.HashData(raw)).Equals(e.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase), "Hand PNG SHA " + key);
            Check(System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(16,4)) == 422 && System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(20,4)) == 1200, "Native hand canvas " + key);
            var texture = (ImageTexture)RuntimeHelpers.GetUninitializedObject(typeof(ImageTexture)); GC.SuppressFinalize(texture); cache[key] = texture;
            var getter = key == "Point" ? "ArmPointingTexture" : "Arm" + key + "Texture";
            Check(ReferenceEquals(typeof(CharacterModel).GetProperty(getter)!.GetValue(character), texture), "Actual native hand getter routes General " + key);
            Check(GeneralUIAssets.Owns(GeneralHandAssets.Prefix + key + ".png"), "Hands bypass disposable AssetCache " + key);
            var native = (string)AccessTools.Property(typeof(CharacterModel), getter + "Path").GetValue(character)!;
            Check(native == $"res://images/ui/hands/multiplayer_hand_kingdomgeneral-general_{key.ToLowerInvariant()}.png", "Actual hand path " + key);
            var embedded = GeneralHandAssets.Prefix + key + ".png";
            object[] args = [new[] { native, foreign, embedded, native, native + ".import" }];
            filter.Invoke(null, args);
            Check(((IEnumerable<string>)args[0]).SequenceEqual([foreign, native + ".import"]), "Preload leaked alias or removed foreign path " + key);
            Check(ReferenceEquals(assets.GetTexture2D(native), texture), "Native hand cache lookup " + key);
            Check(ReferenceEquals(assets.GetTexture2D(embedded), texture), "Embedded hand cache lookup " + key);
        }
        Check(!GeneralHandAssets.Owns("res://images/ui/hands/multiplayer_hand_ironclad_point.png"), "Foreign hand assets remain native");
        return checks;
    }
}

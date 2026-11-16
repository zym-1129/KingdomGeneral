using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using HarmonyLib;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;

public static class SelectionPosterChecks
{
    public static int Run()
    {
        var cases = 0;
        void Check(bool value, string message)
        {
            if (!value) throw new InvalidOperationException("Selection poster: " + message);
            cases++;
        }
        // Read the actual built DLL, not a fixture asset. Reject any image different from the approved v03.
        var bytes = GeneralSelectionPoster.ImageBytes();
        const string approved = "d87a060bc2fbec74827d1749612f47a9d086bf50231495bb8f2b006036ff48ba";
        Check(Convert.ToHexStringLower(SHA256.HashData(bytes)) == approved, "approved image SHA256");
        Check(bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), "real PNG resource");
        Check(BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4)) == 1672
            && BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4)) == 941, "original dimensions");
        using var manifest = typeof(GeneralSelectionPoster).Assembly.GetManifestResourceStream("KingdomGeneral.Assets.CharacterArt.sources.json")!;
        using var doc = JsonDocument.Parse(manifest);
        Check(doc.RootElement.GetProperty("sha256").GetString() == approved, "embedded source manifest agrees");

        // Harmony actually compiles all six postfix adapters against the installed API, including
        // its private Control field injection. No window, native node or save is created.
        GeneralSelectionPoster.Register();
        foreach (var (type, name) in new[]
        {
            (typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter)),
            (typeof(NCharacterSelectScreen), "DoRandomCharacterChange"),
            (typeof(NMultiplayerLoadGameScreen), "AfterMultiplayerStarted"),
            (typeof(NBlitzScreen), "SelectCharacter"),
            (typeof(NBlitzScreen), "DoRandomCharacterChange"),
            (typeof(NDreadScreen), "SetSelectedCharacterVisuals")
        })
        {
            MethodInfo method = AccessTools.Method(type, name);
            Check(Harmony.GetPatchInfo(method)?.Postfixes.Count(p => p.owner == "KingdomGeneral.SelectionPoster") == 1,
                "real postfix installation: " + name);
        }
        new Harmony("KingdomGeneral.SelectionPoster").UnpatchAll("KingdomGeneral.SelectionPoster");
        return cases;
    }
}

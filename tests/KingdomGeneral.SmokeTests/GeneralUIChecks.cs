using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using HarmonyLib;
using KingdomGeneral.Mechanics;
using KingdomGeneral.CardPools;
using KingdomGeneral.RelicPools;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.HoverTips;
using KingdomGeneral.Cards.Models;

public static class GeneralUIChecks
{
    public static int Setup(Assembly baseLib)
    {
        var cases = 0;
        void Check(bool value, string label) { if (!value) throw new Exception("General UI: " + label); cases++; }
        var harmony = new Harmony("KingdomGeneral.Tests.UI");
        // v0.113 probes an atlas before its loose PNG fallback. Only the
        // filesystem probe needs an engine; retain the resolver and BaseLib hook.
        harmony.Patch(AccessTools.Method(typeof(EnergyIconHelper), nameof(EnergyIconHelper.GetPath), [typeof(string)]),
            transpiler: new HarmonyMethod(typeof(GeneralUIChecks), nameof(HeadlessAtlasProbe)));
        // v0.115 adds a native energy hover tip that loads a Godot texture.
        // Keep the real tip, text and path selection; replace only the image fetch.
        harmony.Patch(AccessTools.Method(typeof(HoverTipFactory), "ForEnergyWithIconPath"),
            transpiler: new HarmonyMethod(typeof(GeneralUIChecks), nameof(HeadlessEnergyTip)));
        var patches = baseLib.GetType("BaseLib.Patches.UI.CustomEnergyIconPatches", true)!;
        foreach (var child in patches.GetNestedTypes(BindingFlags.NonPublic)) harmony.CreateClassProcessor(child).Patch();
        GeneralUIAssets.InstallPatches(harmony);
        var targets = typeof(GeneralUIAssets).GetNestedType("SelectPortrait", BindingFlags.NonPublic)!
            .GetMethod("TargetMethods")!.Invoke(null, null) as IEnumerable<MethodBase>;
        Check(targets!.Count() == 5, "five actual selection methods patched");
        var calls = targets!.SelectMany(m => PatchProcessor.GetCurrentInstructions(m)).Count(i => i.operand is MethodInfo method && method.DeclaringType == typeof(GeneralUIAssets) && method.Name is "Selection" or "LockedSelection");
        Check(calls == 6, "six native selection texture call sites replaced");
        var pool = ModelDb.CardPool<GeneralCardPool>();
        Check(pool.EnergyColorName.Contains('∴'), "unique BaseLib prefix");
        Check(ModelDb.RelicPool<GeneralRelicPool>().EnergyColorName == pool.EnergyColorName, "relic prefix");
        Check(EnergyIconHelper.GetPath(pool.EnergyColorName) == GeneralUIAssets.CostPath, "real native cost resolver");
        Check(EnergyIconHelper.GetPath("ironclad") != GeneralUIAssets.CostPath, "foreign costs unchanged");
        using var doc = JsonDocument.Parse(GeneralUIAssets.Read("sources.json"));
        foreach (var asset in doc.RootElement.GetProperty("entries").EnumerateArray())
        {
            var raw = GeneralUIAssets.Read(asset.GetProperty("file").GetString()!);
            Check(Convert.ToHexString(SHA256.HashData(raw)).Equals(asset.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase), "embedded export SHA");
            Check(GeneralUIAssets.Owns(GeneralUIAssets.Prefix + asset.GetProperty("file").GetString()), "owned path");
        }
        Check(!GeneralUIAssets.Owns("res://images/ironclad.png"), "foreign assets not owned");
        var card = ModelDb.Card<GeneralAnotherWave>().ToMutable();
        var original = card.GetDescriptionForPile(PileType.None, null);
        Check(Regex.Matches(original, Regex.Escape("[img]" + GeneralUIAssets.InlinePath + "[/img]")).Count == 2, "native formatter two symbols");
        card.UpgradeInternal();
        var preview = card.GetDescriptionForUpgradePreview();
        Check(Regex.Matches(preview, Regex.Escape("[img]" + GeneralUIAssets.InlinePath + "[/img]")).Count == 3, "native formatter three symbols");
        Check(Regex.Matches(preview, @"\[green\]\[img\]res://KingdomGeneral/ui/Inline.png\[/img\]\[/green\]").Count == 1, "only extra energy symbol green");
        Check(!preview.Contains('{'), "no unresolved SmartFormat");
        return cases;
    }

    private static IEnumerable<CodeInstruction> HeadlessAtlasProbe(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.operand is MethodInfo method && method.DeclaringType == typeof(Godot.ResourceLoader)
                && method.Name == nameof(Godot.ResourceLoader.Exists))
                instruction.operand = AccessTools.Method(typeof(GeneralUIChecks), nameof(NoAtlas));
            yield return instruction;
        }
    }
    private static bool NoAtlas(string path, string typeHint) => false;

    private static IEnumerable<CodeInstruction> HeadlessEnergyTip(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        var call = code.Single(i => i.Calls(AccessTools.Method(typeof(AssetCache), nameof(AssetCache.GetTexture2D))));
        call.opcode = System.Reflection.Emit.OpCodes.Call;
        call.operand = AccessTools.Method(typeof(GeneralUIChecks), nameof(NoEnergyTipTexture));
        return code;
    }

    private static Godot.Texture2D? NoEnergyTipTexture(AssetCache cache, string path) => null;
}


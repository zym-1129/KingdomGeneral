using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using HarmonyLib;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;

internal static class TowerIconChecks
{
    private static Dictionary<string, Texture2D> Cache =>
        (Dictionary<string, Texture2D>)AccessTools.Field(typeof(GeneralTowerIcons), "Textures").GetValue(null)!;

    public static async Task<int> Run()
    {
        var count = 0;
        var hoverFallback = new Harmony("KingdomGeneral.HeadlessTowerIconHoverFallback");
        hoverFallback.Patch(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon)),
            prefix: new HarmonyMethod(typeof(TowerIconChecks), nameof(OtherPowerIcon)) { priority = Priority.Last });
        void Check(bool value, string reason)
        { if (!value) throw new InvalidOperationException(reason); count++; }
        var assembly = typeof(GeneralTowerIcons).Assembly;
        using var manifest = assembly.GetManifestResourceStream("KingdomGeneral.Assets.TowerPowerIcons.sources.json")!;
        using var data = JsonDocument.Parse(manifest);
        var entries = data.RootElement.EnumerateArray().ToArray();
        var expected = Enum.GetValues<GeneralTowerKind>().Select(k => k.ToString())
            .Concat(Enum.GetValues<GeneralTowerBranch>().Where(b => b != GeneralTowerBranch.None).Select(b => b.ToString())).Order();
        Check(entries.Length == 16 && entries.Select(e => e.GetProperty("asset_id").GetString()).Order().SequenceEqual(expected),
            "Exactly four base and twelve branch construction icons are embedded.");
        foreach (var e in entries)
        {
            var id = e.GetProperty("asset_id").GetString()!;
            using var stream = assembly.GetManifestResourceStream("KingdomGeneral.Assets.TowerPowerIcons." + e.GetProperty("file").GetString())!;
            using var bytes = new MemoryStream(); stream.CopyTo(bytes); var raw = bytes.ToArray();
            var size = e.GetProperty("size").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            Check(raw.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                && BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(16, 4)) == size[0]
                && BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(20, 4)) == size[1]
                && Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant() == e.GetProperty("sha256").GetString(),
                "Embedded PNG matches exact original construction-menu crop: " + id);
            Check(e.GetProperty("binding").GetString()!.Contains(e.GetProperty("game").GetInt32() == 4
                ? "metagame_settings" : "tower_menus_data"), "Source is a construction binding rather than encyclopedia art: " + id);
            if (Enum.TryParse<GeneralTowerKind>(id, out _))
                Check(e.GetProperty("game").GetInt32() == 1 && e.GetProperty("frame").GetString() != "main_icons_0005",
                    "Base tower uses KR1 build icon, not a generic upgrade arrow.");
            var texture = (ImageTexture)RuntimeHelpers.GetUninitializedObject(typeof(ImageTexture));
            GC.SuppressFinalize(texture); Cache.Add(id, texture);
        }
        using (var stream = assembly.GetManifestResourceStream("KingdomGeneral.KingdomGeneral.json")!)
        using (var metadata = JsonDocument.Parse(stream))
            Check(Version.TryParse(metadata.RootElement.GetProperty("version").GetString(), out _),
                "Startup log version comes from the embedded release manifest.");
        var reloadInstructions = PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(NPower), "Reload"));
        Check(reloadInstructions.Any(i => i.Calls(AccessTools.Method(typeof(GeneralHeroPortraits), nameof(GeneralHeroPortraits.CombatIcon))))
            && reloadInstructions.Any(i => i.Calls(AccessTools.Method(typeof(GeneralHeroPortraits), nameof(GeneralHeroPortraits.CombatFlashIcon)))),
            "Real native combat icon and flash call sites use the shared hero/tower bridge.");
        Check(Harmony.GetPatchInfo(AccessTools.Method(typeof(NPower), "OnDisplayAmountChanged")).Prefixes
            .Any(p => p.PatchMethod.DeclaringType == typeof(GeneralTowerIcons)),
            "Native level/branch display notifications reload textures before flashing.");
        Check(GeneralTowerIcons.Source(ModelDb.Power<WeakPower>()) is null
            && GeneralTowerIcons.Source(ModelDb.Power<GeneralGeraldPower>()) is null,
            "Vanilla and hero powers remain outside tower routing.");
        var context = new ThrowingPlayerChoiceContext();
        foreach (var kind in Enum.GetValues<GeneralTowerKind>())
        {
            var (_, player, _) = SpellCombatChecks.MakeCombat();
            for (var level = 1; level <= 3; level++)
            {
                await GeneralTowerCmd.Build(context, player, kind, null);
                var power = GeneralTowerCmd.Get(player, kind)!;
                Check(power.Level == level && GeneralTowerIcons.Source(power) == kind.ToString(),
                    "Actual I-III construction retains the base icon and level: " + kind + level);
                Routes(power, kind.ToString());
            }
        }
        foreach (var branch in Enum.GetValues<GeneralTowerBranch>().Where(b => b != GeneralTowerBranch.None))
        {
            var (_, player, _) = SpellCombatChecks.MakeCombat();
            var kind = branch.Kind();
            await GeneralTowerCmd.SelectBranch(context, player, branch, null);
            var unlock = GeneralTowerCmd.Unlock(player, kind)!;
            Check(GeneralTowerIcons.Source(unlock) == kind.ToString(), "Unlock marker reuses its base tower image.");
            Routes(unlock, kind.ToString());
            var power = GeneralTowerCmd.Get(player, kind)!;
            var notifications = 0; power.DisplayAmountChanged += () => notifications++;
            while (power.Level < 3) await GeneralTowerCmd.Build(context, player, kind, null);
            Check(GeneralTowerIcons.Source(power) == kind.ToString(), "Selecting IV branch before IV does not show a built IV tower.");
            Routes(power, kind.ToString());
            await GeneralTowerCmd.Build(context, player, kind, null);
            Check(power.Level == 4 && GeneralTowerIcons.Source(power) == branch.ToString() && notifications > 0,
                "Actual III-IV upgrade notifies the existing power and selects its branch icon: " + branch);
            Routes(power, branch.ToString());
            var (_, teammate, _) = SpellCombatChecks.MakeCombat();
            await GeneralTowerCmd.Build(context, teammate, kind, null);
            foreach (var replacement in Enum.GetValues<GeneralTowerBranch>().Where(b => b != GeneralTowerBranch.None && b.Kind() == kind))
            {
                notifications = 0;
                await GeneralTowerCmd.SelectBranch(context, player, replacement, null);
                Check(ReferenceEquals(power, GeneralTowerCmd.Get(player, kind)) && power.Level == 4 && notifications > 0,
                    "Same-level IV switch retains the power/level and requests an image refresh.");
                Routes(power, replacement.ToString());
                Check(GeneralTowerIcons.Source(GeneralTowerCmd.Get(teammate, kind)!) == kind.ToString(),
                    "Another player's tower does not inherit the changed branch texture.");
            }
        }
        hoverFallback.UnpatchAll(hoverFallback.Id);
        return count;

        void Routes(PowerModel power, string source)
        {
            var texture = Cache[source];
            Check(ReferenceEquals(power.Icon, texture), "Actual small icon getter: " + source);
            Check(ReferenceEquals(power.BigIcon, texture), "Actual big icon getter: " + source);
            Check(ReferenceEquals(GeneralHeroPortraits.CombatIcon(power), texture), "Native combat bridge: " + source);
            Check(ReferenceEquals(GeneralHeroPortraits.CombatFlashIcon(power), texture), "Native flash bridge: " + source);
            Check(ReferenceEquals(power.HoverTips.OfType<HoverTip>().First().Icon, texture), "Actual hover icon: " + source);
        }
    }

    // Keep identity stand-ins available to later fixtures that enumerate hovertips.
    // Only artwork is substituted; native tower commands, models and events are real.
    public static void Cleanup() => Cache.Clear();
    private static bool OtherPowerIcon(PowerModel __instance, ref Texture2D? __result)
    {
        if (GeneralTowerIcons.Source(__instance) is not null || __instance is GeneralHeroPower) return true;
        __result = null; return false;
    }
}

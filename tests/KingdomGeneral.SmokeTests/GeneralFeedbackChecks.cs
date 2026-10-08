using System.Reflection;
using System.Runtime.Loader;
using KingdomGeneral.Relics;
using KingdomGeneral.RelicPools;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Models;

internal static class GeneralFeedbackChecks
{
    // Called after actual BaseLib character and localization initialization.
    public static int Run()
    {
        var cases = 0;
        void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); cases++; }
        var relics = ModelDb.RelicPool<GeneralRelicPool>().AllRelics.ToArray();
        var (_, player, _) = SpellCombatChecks.MakeCombat();
        InitializeUnlocks(player);
        var listed = ModelDb.AllRelicPools.SelectMany(p => p.AllRelics).ToHashSet();
        var console = new RelicConsoleCmd();
        var candidates = console.GetArgumentCompletions(player, ["add", "KINGDOMGENERAL"]).Candidates;
        var lookup = typeof(RelicConsoleCmd).GetMethod("GetRelicById", BindingFlags.NonPublic | BindingFlags.Static)!;
        foreach (var relic in relics)
        {
            Check(listed.Contains(relic), "FreeLoadout catalog source includes " + relic.Id);
            Check(player.UnlockState.Relics.Contains(relic), "Native compendium unlocked set includes " + relic.Id);
            Check(candidates.Contains(relic.Id.Entry) && lookup.Invoke(null, [relic.Id.Entry]) == relic,
                "Native console completion and lookup include " + relic.Id);
            var preview = relic.ToMutable();
            Check(!preview.ShowCounter, "Unowned preview safely hides counters: " + relic.Id);
            Check(!preview.DynamicDescription.GetFormattedText().Contains("???"), "Unowned preview description: " + relic.Id);
        }
        // Optional installed-console integration probe; production has no dependency.
        var path = Environment.GetEnvironmentVariable("GENERAL_FREELOADOUT_DLL");
        if (!string.IsNullOrEmpty(path))
        {
            var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path));
            typeof(GeneralRelic).Assembly.GetType("KingdomGeneral.Mechanics.GeneralRelicCatalogDiagnostics", true)!
                .GetMethod("Register", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
            foreach (var name in new[] { "Build", "AddRelicEntry" })
            {
                var method = assembly.GetType("FreeLoadout.Tabs.AddRelicsTab", true)!
                    .GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!;
                Check(HarmonyLib.Harmony.GetPatchInfo(method)!.Owners.Contains("KingdomGeneral.RelicCatalogDiagnostics"),
                    "Read-only runtime diagnostic attaches to actual FreeLoadout method " + name);
            }
            var searchKey = assembly.GetType("FreeLoadout.Tabs.AddRelicsTab", true)!
                .GetMethod("SearchKeyOf", BindingFlags.NonPublic | BindingFlags.Static)!;
            foreach (var relic in relics)
            {
                var title = relic.Title.GetFormattedText();
                var key = (string)searchKey.Invoke(null, [relic, title])!;
                Check(key.Contains(title.ToLowerInvariant()) && key.Contains(relic.Id.Entry.ToLowerInvariant()),
                    "Actual FreeLoadout localized entry: " + relic.Id);
            }
        }
        return cases;
    }

    internal static void InitializeUnlocks(MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        // The minimal fixture has no acts/encounters; prevent unrelated eager all-encounter initialization.
        new HarmonyLib.Harmony("KingdomGeneral.HeadlessUnlockEncounters").Patch(
            typeof(ModelDb).GetProperty("AllEncounters")!.GetMethod!,
            prefix: new HarmonyLib.HarmonyMethod(typeof(GeneralFeedbackChecks), nameof(EmptyEncounters)));
        var unlocks = new MegaCrit.Sts2.Core.Unlocks.UnlockState([], [], 0);
        typeof(MegaCrit.Sts2.Core.Entities.Players.Player).GetField("<UnlockState>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(player, unlocks);
    }
    private static bool EmptyEncounters(ref IEnumerable<EncounterModel> __result)
    { __result = []; return false; }
}

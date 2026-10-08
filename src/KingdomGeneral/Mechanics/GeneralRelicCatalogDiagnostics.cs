using System.Reflection;
using Godot;
using HarmonyLib;
using KingdomGeneral.RelicPools;
using KingdomGeneral.Relics;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

// Temporary read-only probe for the reported missing entries in FreeLoadout 0.11.0.
// Remove after the user's real panel repro is diagnosed; never rewrite its catalog.
internal static class GeneralRelicCatalogDiagnostics
{
    internal static void Register()
    {
        var assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "FreeLoadout");
        var method = assembly?.GetType("FreeLoadout.Tabs.AddRelicsTab")?
            .GetMethod("Build", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (method is null) return;
        var harmony = new Harmony("KingdomGeneral.RelicCatalogDiagnostics");
        harmony.Patch(method,
            prefix: new HarmonyMethod(typeof(GeneralRelicCatalogDiagnostics), nameof(BeforeListBuild)));
        var addEntry = assembly!.GetType("FreeLoadout.Tabs.AddRelicsTab")!
            .GetMethod("AddRelicEntry", BindingFlags.Static | BindingFlags.NonPublic);
        if (addEntry is not null)
            harmony.Patch(addEntry, finalizer: new HarmonyMethod(typeof(GeneralRelicCatalogDiagnostics), nameof(AfterEntryBuild)));
    }

    private static void BeforeListBuild()
    {
        try
        {
            var source = ModelDb.AllRelicPools.SelectMany(p => p.AllRelics).ToArray();
            var expected = ModelDb.RelicPool<GeneralRelicPool>().AllRelics.ToArray();
            var present = expected.Where(source.Contains).Select(r => r.Id.Entry + ":" + r.Title.GetFormattedText());
            var missing = expected.Where(r => !source.Contains(r)).Select(r => r.Id.Entry);
            GD.Print("[DEBUG-relic-catalog] FreeLoadout list build; present=" + string.Join(",", present)
                + "; missing=" + string.Join(",", missing));
        }
        catch (Exception error)
        {
            // A diagnostic must not break another Mod's panel.
            GD.Print("[DEBUG-relic-catalog] probe failed: " + error.GetType().Name + ": " + error.Message);
        }
    }

    private static Exception? AfterEntryBuild(RelicModel relic, Exception? __exception)
    {
        if (relic is GeneralRelic)
            GD.Print("[DEBUG-relic-catalog] entry=" + relic.Id.Entry + "; result="
                + (__exception is null ? "completed" : __exception.GetType().Name + ": " + __exception.Message));
        return __exception;
    }
}

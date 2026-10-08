using System.Reflection;
using HarmonyLib;
using KingdomGeneral.Characters;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

// ModelDb caches an AllCharacters snapshot for potions. A startup consumer can
// take that snapshot before BaseLib's custom character constructors have run.
// Rebuild the native catalog once all canonical models have their IDs, preserving
// every character/shared pool and keeping General's potions character-exclusive.
public static class GeneralPotionCatalogPatches
{
    private static readonly FieldInfo[] CatalogCaches =
    [
        AccessTools.Field(typeof(ModelDb), "_allCharacterPotionPools"),
        AccessTools.Field(typeof(ModelDb), "_allPotionPools"),
        AccessTools.Field(typeof(ModelDb), "_allPotions")
    ];

    public static void Register() => new Harmony("KingdomGeneral.PotionCatalog")
        .CreateClassProcessor(typeof(ModelsReadyPatch)).Patch();

    [HarmonyPatch(typeof(ModelDb), nameof(ModelDb.InitIds))]
    private static class ModelsReadyPatch
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix()
        {
            if (!ModelDb.Contains(typeof(General))) return;
            foreach (var cache in CatalogCaches) cache.SetValue(null, null);
        }
    }
}

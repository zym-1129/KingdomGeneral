using System.Reflection;
using HarmonyLib;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Potions;
using MegaCrit.Sts2.Core.Models;

internal static class GeneralPotionCatalogChecks
{
    public static int Initialize(Type[] models, Type character, Assembly baseLib)
    {
        var cases = 0;
        void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); cases++; }
        GeneralPotionCatalogPatches.Register();
        new Harmony("KingdomGeneral.HeadlessRelicCharacterPool").CreateClassProcessor(baseLib
            .GetType("BaseLib.Patches.Content.AddCustomCharacters", true)!).Patch();
        ModelDb.Init(models.Where(t => t != character).ToArray());
        var earlyPools = ModelDb.AllPotionPools.ToArray();
        var early = ModelDb.AllPotions.ToArray();
        Check(!early.OfType<GeneralPotion>().Any(), "Early catalog should not discover General yet.");
        Check(ModelDb.AllPotions.SequenceEqual(early), "Early global potion cache is populated and stable.");
        ModelDb.Inject(character);
        SpellCombatChecks.EnableHeadlessLogging();
        MegaCrit.Sts2.Core.Modding.AssemblyInfo.Init();
        MegaCrit.Sts2.Core.Modding.AssemblyInfo.MockTypes = character.Assembly.GetTypes()
            .ToDictionary(t => t, _ => ((MegaCrit.Sts2.Core.Modding.Mod?)null, true));
        MegaCrit.Sts2.Core.Multiplayer.Serialization.ModelIdSerializationCache.Init();
        ModelDb.InitIds();
        var currentPools = ModelDb.AllPotionPools.ToArray();
        var potions = currentPools.SelectMany(p => p.AllPotions).OfType<GeneralPotion>().ToArray();
        Check(potions.Length == 3, "FreeLoadout source is missing the three potions after late General registration.");
        Check(ModelDb.AllPotions.OfType<GeneralPotion>().Count() == 3, "Cached native global potion catalog is missing General potions.");
        Check(currentPools.Length == earlyPools.Length + 1 && earlyPools.All(currentPools.Contains), "All native pools are preserved, with exactly one General pool added.");
        Check(ModelDb.AllPotions.ToHashSet().SetEquals(early.Concat(potions)), "Native global potion identities are preserved without duplicates.");
        Check(ModelDb.AllCharacterPotionPools.Contains(potions[0].Pool), "Character potion category includes General.");
        Check(!ModelDb.PotionPool<MegaCrit.Sts2.Core.Models.PotionPools.SharedPotionPool>().AllPotions
            .OfType<GeneralPotion>().Any(), "General potions are not added to shared rewards.");
        Check(ModelDb.AllCharacters.Where(c => c.GetType() != character).All(c => !c.PotionPool.AllPotions
            .OfType<GeneralPotion>().Any()), "Other characters retain their own potion pools.");
        return cases;
    }
}

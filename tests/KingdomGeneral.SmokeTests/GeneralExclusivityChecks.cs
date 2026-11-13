using System.Reflection;
using KingdomGeneral.Characters;
using KingdomGeneral.PotionPools;
using KingdomGeneral.Potions;
using KingdomGeneral.RelicPools;
using KingdomGeneral.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.PotionPools;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

internal static class GeneralExclusivityChecks
{
    public static int Run()
    {
        var cases = 0;
        void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); cases++; }
        var characters = ModelDb.AllCharacters.ToArray();
        Check(characters.Length == 7, "Audit General plus all six native character models, including Fool.");
        var generalRelics = ModelDb.RelicPool<GeneralRelicPool>().AllRelics.ToHashSet();
        var generalPotions = ModelDb.PotionPool<GeneralPotionPool>().AllPotions.ToHashSet();
        Check(!ModelDb.RelicPool<GeneralRelicPool>().IsShared && !ModelDb.PotionPool<GeneralPotionPool>().IsShared,
            "General pools are character-exclusive despite their shared energy icon color.");
        Check(generalRelics.Count == 6 && generalPotions.Count == 3, "Audit all nine General items.");
        Check(!ModelDb.RelicPool<SharedRelicPool>().AllRelics.Intersect(generalRelics).Any(), "No General relic in shared pool.");
        Check(!ModelDb.PotionPool<SharedPotionPool>().AllPotions.Intersect(generalPotions).Any(), "No General potion in shared pool.");
        foreach (var allUnlocked in new[] { false, true })
        foreach (var character in characters)
        {
            var player = SpellCombatChecks.MakePlayer(1, character);
            GeneralFeedbackChecks.InitializeUnlocks(player, allUnlocked);
            var sharedRelics = ModelDb.RelicPool<SharedRelicPool>().GetUnlockedRelics(player.UnlockState).ToHashSet();
            var sharedPotions = ModelDb.PotionPool<SharedPotionPool>().GetUnlockedPotions(player.UnlockState).ToHashSet();
            var ownRelics = character.RelicPool.GetUnlockedRelics(player.UnlockState).ToHashSet();
            var ownPotions = character.PotionPool.GetUnlockedPotions(player.UnlockState).ToHashSet();
            var foreignRelics = characters.Where(c => c != character).SelectMany(c => c.RelicPool.AllRelics).Except(sharedRelics).ToHashSet();
            var foreignPotions = characters.Where(c => c != character).SelectMany(c => c.PotionPool.AllPotions).Except(sharedPotions).ToHashSet();
            var bag = new RelicGrabBag();
            bag.Populate(player, new Rng(123));
            var queues = (Dictionary<RelicRarity, List<RelicModel>>)typeof(RelicGrabBag)
                .GetField("_deques", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(bag)!;
            var relicOptions = queues.Values.SelectMany(r => r).ToHashSet();
            var potionOptions = PotionFactory.GetPotionOptions(player).ToHashSet();
            var label = $"{character.Id}, allUnlocked={allUnlocked}";
            Check(relicOptions.SetEquals(sharedRelics.Concat(ownRelics).Where(r =>
                r.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare or RelicRarity.Shop)),
                "Native reward/shop bag is exactly own+shared, no Starter: " + label);
            Check(!relicOptions.Overlaps(foreignRelics), "No foreign exclusive relic reward/shop candidate: " + label);
            Check(potionOptions.SetEquals(sharedPotions.Concat(ownPotions)), "Native potion candidates are exactly own+shared: " + label);
            Check(!potionOptions.Overlaps(foreignPotions), "No foreign exclusive potion candidate: " + label);
            if (character is General)
            {
                Check(relicOptions.Intersect(generalRelics).Count() == 4, "General gets exactly four ordinary exclusive relics: " + label);
                Check(potionOptions.IsSupersetOf(generalPotions), "General can obtain all three exclusive potions: " + label);
            }
            else
            {
                Check(!ownRelics.Overlaps(generalRelics) && !relicOptions.Overlaps(generalRelics), "Other characters never roll General relics: " + label);
                Check(!ownPotions.Overlaps(generalPotions) && !potionOptions.Overlaps(generalPotions), "Other characters never roll General potions: " + label);
            }
            // Exercise the real out-of-combat, in-combat and shop-three-bottle factories.
            // Full candidate-set assertions above prove exclusion; fixed seeds verify callers use that set.
            Check(Enumerable.Range(0, 64).All(seed => potionOptions.Contains(
                PotionFactory.CreateRandomPotionOutOfCombat(player, new Rng((uint)seed)))), "Actual potion rewards stay in pool: " + label);
            Check(Enumerable.Range(0, 64).All(seed => potionOptions.Contains(
                PotionFactory.CreateRandomPotionInCombat(player, new Rng((uint)seed)))), "Actual combat-generated potions stay in pool: " + label);
            Check(Enumerable.Range(0, 64).All(seed => PotionFactory.CreateRandomPotionsOutOfCombat(player, 3,
                new Rng((uint)seed)).All(potionOptions.Contains)), "Actual shop potion generation stays in pool: " + label);
        }
        // Compendium/console discovery is intentionally global, unlike natural obtain pools.
        Check(ModelDb.AllRelics.ToHashSet().IsSupersetOf(generalRelics), "Global relic catalog retains all General models.");
        Check(ModelDb.AllPotions.ToHashSet().IsSupersetOf(generalPotions), "Global potion catalog retains all General models.");
        return cases;
    }
}

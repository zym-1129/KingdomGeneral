using HarmonyLib;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using KingdomGeneral.Localization;

namespace KingdomGeneral.Mechanics;

public static class GeneralSoldierHoverTips
{
    // Prototypes only. Live health and damage are read when hovered, never cached.
    public static IEnumerable<GeneralSoldier> Species => [ModelDb.Monster<GeneralMilitia>(),
        ModelDb.Monster<GeneralFootman>(), ModelDb.Monster<GeneralKnight>(), ModelDb.Monster<GeneralDesertWarrior>(),
        ModelDb.Monster<GeneralPaladin>(), ModelDb.Monster<GeneralBarbarian>(),
        ModelDb.Monster<GeneralBladeSinger>(), ModelDb.Monster<GeneralGargoyle>()];
    public static string Name(GeneralSoldier model) => new LocString("monsters", model.Id.Entry + ".name").GetFormattedText();
    private static string RuleName(GeneralSoldier model)
    {
        using var scope = GeneralLocalization.UseLanguage("zhs");
        return model.Localization.Single(entry => entry.Item1 == "name").Item2;
    }
    public static bool MentionsSpecies(string text) => Species.Any(s => GeneralLocalization.SimplifyRules(text).Contains(RuleName(s)));
    public static IHoverTip ForSpecies(GeneralSoldier soldier, bool live = false)
    {
        var description = new LocString("monsters", soldier.Id.Entry + (live ? ".liveDescription" : ".description"));
        description.Add("Hp", live ? soldier.Creature.CurrentHp : soldier.MinInitialHp);
        description.Add("MaxHp", live ? soldier.Creature.MaxHp : soldier.MaxInitialHp);
        // Species descriptions use the normal attack, not the paladin's next holy strike.
        description.Add("Damage", soldier.BaseAttackDamage);
        description.Add("Hits", soldier.AttackHits);
        return new HoverTip(new LocString("monsters", soldier.Id.Entry + ".name"), description);
    }
    public static IEnumerable<IHoverTip> ForText(string text)
    {
        text = GeneralLocalization.SimplifyRules(text);
        foreach (var species in Species.OrderByDescending(s => RuleName(s).Length))
        {
            var name = RuleName(species);
            if (!text.Contains(name)) continue;
            yield return ForSpecies(species);
            text = text.Replace(name, ""); // 圣骑士 must not also introduce 骑士.
        }
    }
    public static IEnumerable<IHoverTip> ForBarracks(int level = 0, GeneralTowerBranch branch = GeneralTowerBranch.None)
    {
        if (branch is GeneralTowerBranch.HolyOrder) yield return ForSpecies(ModelDb.Monster<GeneralPaladin>());
        else if (branch is GeneralTowerBranch.Barbarians) yield return ForSpecies(ModelDb.Monster<GeneralBarbarian>());
        else if (branch is GeneralTowerBranch.BladeSingers) yield return ForSpecies(ModelDb.Monster<GeneralBladeSinger>());
        else if (level > 0) yield return ForSpecies(level switch { 1 => ModelDb.Monster<GeneralMilitia>(),
            2 => ModelDb.Monster<GeneralFootman>(), _ => ModelDb.Monster<GeneralKnight>() });
        else foreach (var s in Species.Take(3)) yield return ForSpecies(s);
    }
    public static void Register(Harmony harmony) => harmony.CreateClassProcessor(typeof(SoldierTips)).Patch();
    [HarmonyPatch(typeof(Creature), nameof(Creature.HoverTips), MethodType.Getter)]
    private static class SoldierTips
    {
        private static void Postfix(Creature __instance, ref IEnumerable<IHoverTip> __result)
        {
            if (__instance.Monster is not GeneralSoldier soldier || !CombatManager.Instance.IsInProgress) return;
            __result = __result.Append(ForSpecies(soldier, live: true)).Append(GeneralTowerHoverTips.ForSummon())
                .DistinctBy(t => t.Id).ToArray();
        }
    }
}

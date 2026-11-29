using System.Text.RegularExpressions;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Powers;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace KingdomGeneral.Mechanics;

// Display only: do not change GainsBlock (also used by enchantment eligibility),
// card keywords, effects, random streams or the original card description.
public static class GeneralCardHoverTips
{
    private static readonly Regex Tags = new(@"\[[^\]]*\]", RegexOptions.Compiled);
    private static readonly Regex BlockGain = new(@"(?:获得|给予)[^。\n]*格挡", RegexOptions.Compiled);
    public static string Rules(GeneralCard card) => GeneralLocalization.SimplifyRules(Tags.Replace(card.HoverRulesText, ""));
    public static bool GrantsBlock(GeneralCard card) => BlockGain.IsMatch(Rules(card));
    internal static IHoverTip Text(string key) => new HoverTip(
        new LocString("card_keywords", "GENERAL_SPELL_KEYWORDS." + key + ".title"),
        new LocString("card_keywords", "GENERAL_SPELL_KEYWORDS." + key + ".description"));

    public static void Register(Harmony harmony)
    {
        harmony.CreateClassProcessor(typeof(CardTips)).Patch();
        GeneralSoldierHoverTips.Register(harmony);
    }

    private static IEnumerable<IHoverTip> Related(GeneralCard card)
    {
        var text = Rules(card);
        if (text.Contains("力量")) yield return HoverTipFactory.FromPower<StrengthPower>();
        if (text.Contains("敏捷")) yield return HoverTipFactory.FromPower<DexterityPower>();
        if (text.Contains("活力")) yield return HoverTipFactory.FromPower<VigorPower>();
        if (text.Contains("易伤")) yield return HoverTipFactory.FromPower<VulnerablePower>();
        if (text.Contains("虚弱")) yield return HoverTipFactory.FromPower<WeakPower>();
        if (text.Contains("中毒")) yield return HoverTipFactory.FromPower<PoisonPower>();
        if (text.Contains("流血")) yield return HoverTipFactory.FromPower<GeneralBleedPower>();
        if (text.Contains("灼伤") || text.Contains("灼烧")) yield return HoverTipFactory.FromPower<GeneralBurnPower>();
        if (text.Contains("诅咒")) yield return HoverTipFactory.FromPower<GeneralCursePower>();
        if (text.Contains("击晕")) yield return Text("stun");
        if (text.Contains("法术")) yield return HoverTipFactory.FromKeyword(GeneralSpellKeywords.Spell);
        if (text.Contains("冷却")) yield return Text("cooldown");
        if (text.Contains("英雄")) yield return HoverTipFactory.FromKeyword(GeneralSpellKeywords.Hero);
        if (text.Contains("防御塔")) yield return HoverTipFactory.FromKeyword(GeneralSpellKeywords.Tower);
        foreach (var (name, kind) in new[] { ("箭塔", GeneralTowerKind.Archers), ("兵营", GeneralTowerKind.Barracks),
            ("法师塔", GeneralTowerKind.Mages), ("炮塔", GeneralTowerKind.Artillery) })
            if (text.Contains(name) && card is not GeneralTowerCard && card.ConstructionChoiceLevel == 0)
                foreach (var tip in GeneralTowerHoverTips.ForTower(kind)) yield return tip;
        if (text.Contains("士兵") || text.Contains("召集") || GeneralSoldierHoverTips.MentionsSpecies(text))
            yield return GeneralTowerHoverTips.ForSummon();
        foreach (var tip in GeneralSoldierHoverTips.ForText(text)) yield return tip;
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.HoverTips), MethodType.Getter)]
    private static class CardTips
    {
        private static void Postfix(CardModel __instance, ref IEnumerable<IHoverTip> __result)
        {
            if (__instance is not GeneralCard card) return;
            var tips = __result.Concat(Related(card));
            var block = HoverTipFactory.Static(StaticHoverTip.Block);
            if (GrantsBlock(card)) tips = tips.Append(block);
            // Preserve an explicit Block hint supplied by an enchantment or
            // affliction, but not the automatic hint caused by a zero BlockVar.
            else if (card.Enchantment?.HoverTips.Any(t => t.Id == block.Id) != true
                && card.Affliction?.HoverTips.Any(t => t.Id == block.Id) != true)
                tips = tips.Where(t => t.Id != block.Id);
            __result = tips.DistinctBy(t => t.Id).ToArray();
        }
    }
}

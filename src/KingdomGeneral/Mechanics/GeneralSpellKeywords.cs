using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using BaseLib.Patches.Localization;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

// Definition metadata only. No mutable player/combat state is stored here.
public sealed class GeneralSpellKeywords : AbstractModel, ILocalizationProvider
{
    public static readonly CardKeyword Spell = CustomEnums.GenerateKey<CardKeyword>("KingdomGeneral", "Spell");
    public static readonly CardKeyword Cooldown2 = CustomEnums.GenerateKey<CardKeyword>("KingdomGeneral", "Cooldown2");
    public static readonly CardKeyword Cooldown1 = CustomEnums.GenerateKey<CardKeyword>("KingdomGeneral", "Cooldown1");
    public static readonly CardKeyword Cooldown3 = CustomEnums.GenerateKey<CardKeyword>("KingdomGeneral", "Cooldown3");
    public static readonly CardKeyword Cooldown4 = CustomEnums.GenerateKey<CardKeyword>("KingdomGeneral", "Cooldown4");
    public static readonly CardKeyword Tower = CustomEnums.GenerateKey<CardKeyword>("KingdomGeneral", "Tower");
    public static readonly CardKeyword Hero = CustomEnums.GenerateKey<CardKeyword>("KingdomGeneral", "Hero");
    public override bool ShouldReceiveCombatHooks => false;
    public string LocTable => "card_keywords";
    public List<(string, string)> Localization => GeneralLocalization.Load("keywords");

    public static void Register()
    {
        RegisterKeyword(Spell, "GENERAL_SPELL_KEYWORDS.spell");
        RegisterKeyword(Cooldown2, "GENERAL_SPELL_KEYWORDS.cooldown2");
        RegisterKeyword(Cooldown1, "GENERAL_SPELL_KEYWORDS.cooldown1");
        RegisterKeyword(Cooldown3, "GENERAL_SPELL_KEYWORDS.cooldown3");
        RegisterKeyword(Cooldown4, "GENERAL_SPELL_KEYWORDS.cooldown4");
        RegisterKeyword(Tower, "GENERAL_SPELL_KEYWORDS.tower");
        RegisterKeyword(Hero, "GENERAL_SPELL_KEYWORDS.hero");
    }

    private static void RegisterKeyword(CardKeyword keyword, string key)
    {
        CustomKeywords.KeywordIDs[(int)keyword] = new CustomKeywords.KeywordInfo(key)
            { AutoPosition = AutoKeywordPosition.After, RichKeyword = true };
        if (!AutoKeywordText.AdditionalAfterKeywords.Contains(keyword))
            AutoKeywordText.AdditionalAfterKeywords.Add(keyword);
    }
}

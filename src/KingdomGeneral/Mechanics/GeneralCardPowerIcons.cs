using Godot;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

public static class GeneralCardPowerIcons
{
    // Only powers actually granted by source cards; native Strength/Vigor stay native.
    public static string? Source(PowerModel model) => model switch
    {
        GeneralPassivePower passive when GeneralTechnologyPortraits.HasPortrait(passive.CardId) => passive.CardId,
        GeneralArchitectPower => "GENERAL_ALLIANCE_OATH",
        GeneralTurnTowerDamagePower => "GENERAL_RUNE_SHIELD",
        GeneralNextTurnBlockPower => "GENERAL_SUPPLY_LINE",
        GeneralBlackAegisPower => "GENERAL_COVER_ROTATION",
        GeneralFatePower => "GENERAL_GENERAL_EPIC",
        _ => null
    };

    public static bool TryGet(PowerModel model, out Texture2D texture)
    {
        if (Source(model) is not { } id) { texture = null!; return false; }
        texture = (GeneralTechnologyPortraits.HasPortrait(id)
            ? GeneralTechnologyPortraits.GetPortrait(id) : GeneralHeroSpellPortraits.GetPortrait(id))!;
        return true;
    }
}

using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace KingdomGeneral.Potions;

public sealed class GeneralElixirOfMight() : GeneralPotion("GENERAL_POTION_ELIXIR_OF_MIGHT", "strength_potion")
{
    public override PotionRarity Rarity => PotionRarity.Common;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Summon", 1)];
    public override IEnumerable<IHoverTip> ExtraHoverTips => [GeneralTowerHoverTips.ForSummon()];
    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        if (!InCombat) return;
        for (var i = 0; i < DynamicVars["Summon"].BaseValue && InCombat; i++)
            await GeneralSoldierCmd.Summon(choiceContext, Owner, 2);
    }
}

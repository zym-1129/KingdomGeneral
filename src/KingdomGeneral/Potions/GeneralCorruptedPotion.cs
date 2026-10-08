using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Potions;

public sealed class GeneralCorruptedPotion() : GeneralPotion("GENERAL_POTION_CORRUPTED_POTION", "poison_potion")
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Levels", 1), new HpLossVar(2)];
    public override IEnumerable<IHoverTip> ExtraHoverTips => Enum.GetValues<GeneralTowerKind>()
        .SelectMany(kind => GeneralTowerHoverTips.ForTower(kind));
    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        if (!InCombat) return;
        foreach (var kind in Enum.GetValues<GeneralTowerKind>())
            for (var i = 0; i < DynamicVars["Levels"].BaseValue && InCombat; i++)
                await GeneralTowerCmd.Build(choiceContext, Owner, kind, null);
        if (InCombat)
            await CreatureCmd.Damage(choiceContext, Owner.Creature, DynamicVars.HpLoss.BaseValue,
                ValueProp.Unpowered | ValueProp.Unblockable, null, null, null);
    }
}

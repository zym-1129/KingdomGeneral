using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Potions;

public sealed class GeneralFrozotov() : GeneralPotion("GENERAL_POTION_FROZOTOV", "weak_potion")
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override TargetType TargetType => TargetType.AllEnemies;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(2), new BlockVar(8, ValueProp.Unpowered)];
    public override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.Static(StaticHoverTip.Block)];
    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        if (!InCombat) return;
        foreach (var enemy in Owner.Creature.CombatState!.HittableEnemies.ToArray())
            await PowerCmd.Apply<WeakPower>(choiceContext, enemy, DynamicVars.Weak.BaseValue, Owner.Creature, null);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null);
    }
}

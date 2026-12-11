using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Soldiers;

public sealed class GeneralBladeSinger : GeneralSoldier
{
    protected override string LocalizationSection => "BladeSinger";
    public override int MinInitialHp => 6;
    public override int MaxInitialHp => 6;
    public override int BaseAttackDamage => 2;
    public override int AttackHits => 2;
    // Native redirection forwards OverkillDamage to the general. Cap the pet's
    // HP loss after redirection so that this enemy attack has no overkill to forward.
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        var loss = base.ModifyHpLostAfterOsty(target, amount, props, dealer, cardSource, timing);
        return target == Creature && dealer?.Side == CombatSide.Enemy && props.IsPoweredAttack()
            ? Math.Min(loss, Creature.CurrentHp) : loss;
    }
}

using BaseLib.Abstracts;
using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralCursePower : CustomPowerModel
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", "TowerCurse");
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/inferno_power.tres";
    public override string CustomBigIconPath => "res://images/powers/inferno_power.png";
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? play) => target == Owner && Owner.Side == CombatSide.Enemy
        && !props.HasFlag(GeneralTowerDamage.FixedArrow)
        && (!(props.HasFlag(ValueProp.Unpowered) && props.HasFlag(ValueProp.Unblockable)) || props.HasFlag(GeneralTowerDamage.TowerEffect)) ? 1.25m : 1m;
    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (side == CombatSide.Enemy && Owner.Side == side && Owner.IsAlive && Owner.CombatState == state && participants.Contains(Owner))
            await CreatureCmd.Damage(context, Owner, 4, ValueProp.Unpowered | ValueProp.Unblockable, Applier, null, null);
    }
    public override async Task AfterSideTurnEndLate(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || Owner.Side != side || !Owner.IsAlive || !participants.Contains(Owner)) return;
        if (Amount <= 1) await PowerCmd.Remove(this);
        else await PowerCmd.Apply<GeneralCursePower>(context, Owner, -1, null, null);
    }
}

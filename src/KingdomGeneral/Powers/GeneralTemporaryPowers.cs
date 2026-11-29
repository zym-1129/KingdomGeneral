using KingdomGeneral.Localization;
using BaseLib.Abstracts;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public abstract class GeneralTemporaryPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/loop_power.tres";
    public override string CustomBigIconPath => "res://images/powers/loop_power.png";
}
public sealed class GeneralTurnTowerDamagePower : GeneralTemporaryPower
{
    public override List<(string, string)> Localization => [("title", GeneralLocalization.Text("power.towerDamage.title")), ("description", GeneralLocalization.Text("power.towerDamage.description"))];
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? play) =>
        Owner.IsAlive && dealer?.Monster is GeneralSoldier && dealer.PetOwner?.Creature == Owner
        && dealer.CombatState == Owner.CombatState && (target is null || target.Side == CombatSide.Enemy && target.CombatState == Owner.CombatState)
        ? Amount : 0;
    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    { foreach (var soldier in GeneralSoldierCmd.Active(Owner.Player!)) await GeneralSoldierPresentation.RefreshAttackIntent(soldier); }
    public override async Task AfterSideTurnEndLate(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        await PowerCmd.Remove(this);
        foreach (var soldier in GeneralSoldierCmd.Active(Owner.Player!)) await GeneralSoldierPresentation.RefreshAttackIntent(soldier);
    }
}
public sealed class GeneralNextTurnBlockPower : GeneralTemporaryPower
{
    public override List<(string, string)> Localization => [("title", GeneralLocalization.Text("power.nextBlock.title")), ("description", GeneralLocalization.Text("power.nextBlock.description"))];
    public override async Task AfterBlockCleared(Creature creature)
    {
        if (creature != Owner) return;
        // Match native BlockNextTurnPower: Amount is already modified at play
        // time. Pay it after block clearing without applying modifiers again.
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        await PowerCmd.Remove(this);
    }
}

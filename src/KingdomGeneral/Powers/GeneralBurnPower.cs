using BaseLib.Abstracts;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralBurnPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", "Burn");
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Duration", 2m)];
    public int RemainingTurns => DynamicVars["Duration"].IntValue;
    public override LocString Description
    {
        get
        {
            var description = base.Description;
            description.Add("Duration", RemainingTurns);
            return description;
        }
    }
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/inferno_power.tres";
    public override string CustomBigIconPath => "res://images/powers/inferno_power.png";

    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power,
        decimal amount, Creature? applier, CardModel? source)
    {
        if (power == this && amount > 0) DynamicVars["Duration"].BaseValue = 2m;
        return Task.CompletedTask;
    }

    // Like native Poison, tick after per-creature turn initialization. Killing a
    // participant in BeforeSideTurnStart leaves a detached corpse in that snapshot.
    public override async Task AfterSideTurnStart(
        CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Enemy || Owner.Side != side || !participants.Contains(Owner)
            || !Owner.IsAlive || Owner.CombatState != combatState || Amount <= 0 || RemainingTurns <= 0) return;
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner, Amount,
            ValueProp.Unblockable | ValueProp.Unpowered, Applier, null, null);
        if (!Owner.IsAlive || Owner.GetPower<GeneralBurnPower>() != this) return;
        DynamicVars["Duration"].BaseValue -= 1m;
        if (RemainingTurns == 0) await PowerCmd.Remove(this);
    }
}

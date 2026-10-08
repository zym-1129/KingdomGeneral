using BaseLib.Abstracts;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralBleedPower : CustomPowerModel
{
    // Transient result of this owner's turn-end tick, never shared across powers.
    private bool _pendingVulnerable;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", "Bleed");
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/rupture_power.tres";
    public override string CustomBigIconPath => "res://images/powers/rupture_power.png";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext,
        CombatSide side, IEnumerable<Creature> participants)
    {
        _pendingVulnerable = false;
        if (Owner.Side != side || !participants.Contains(Owner) || !Owner.IsAlive
            || Owner.CombatState is null || Amount <= 0) return;

        var stacks = Amount;
        await CreatureCmd.Damage(choiceContext, Owner, stacks,
            ValueProp.Unblockable | ValueProp.Unpowered, Applier, null, null);
        _pendingVulnerable = stacks >= 10 && Owner.IsAlive;
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext,
        CombatSide side, IEnumerable<Creature> participants)
    {
        var shouldApply = _pendingVulnerable;
        _pendingVulnerable = false;
        if (!shouldApply || Owner.Side != side || !participants.Contains(Owner)
            || !Owner.IsAlive || Owner.CombatState is null
            || Owner.GetPower<GeneralBleedPower>() != this) return;

        // Duration powers tick in AfterSideTurnEnd. Apply afterward so the newly
        // gained Vulnerable survives to the next attacking turn, regardless of listener order.
        await PowerCmd.Apply<VulnerablePower>(choiceContext, Owner, 1m, null, null);
    }
}

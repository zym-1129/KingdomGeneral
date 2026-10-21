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
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;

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
    public override List<(string, string)> Localization => [("title", "皇家号令"), ("description", "本回合，你的所有防御塔行动和士兵造成的伤害增加{Amount}点。")];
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
    private List<(int Amount, CardPlay Play)> _pending = [];
    private bool _resolving;
    protected override void DeepCloneFields() { base.DeepCloneFields(); _pending = []; _resolving = false; }
    public override int DisplayAmount
    {
        get
        {
            if (!IsMutable || Owner.CombatState is not { } state || !Owner.IsAlive) return Amount;
            if (_resolving) return 0;
            int Preview(int amount, CardPlay? play) => (int)Math.Max(0, Hook.ModifyBlock(state,
                Owner, amount, ValueProp.Move, play?.Card, play, out _));
            var total = _pending.Sum(grant => Preview(grant.Amount, grant.Play));
            var untracked = Amount - _pending.Sum(grant => grant.Amount);
            return total + (untracked > 0 ? Preview(untracked, null) : 0);
        }
    }
    public override LocString Description
    {
        get { var text = base.Description; text.Add("PreviewBlock", DisplayAmount); return text; }
    }
    public void Remember(CardPlay play, int amount)
    {
        AssertMutable();
        if (play.Card.Owner.Creature == Owner && amount > 0)
        { _pending.Add((amount, play)); InvokeDisplayAmountChanged(); }
    }
    public override List<(string, string)> Localization => [("title", "军团士兵"), ("description", "下回合开始时，获得{PreviewBlock}点[gold]格挡[/gold]。")];
    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (_resolving || side != CombatSide.Player || !participants.Contains(Owner) || state != Owner.CombatState || !Owner.IsAlive) return;
        _resolving = true;
        // Resolve each original play with next-turn modifiers. Preserve the real
        // card source and BlockGained history; do not synthesize another play.
        var pending = _pending.ToArray();
        _pending.Clear();
        foreach (var grant in pending)
        {
            if (!Owner.IsAlive || Owner.CombatState != state) break;
            await CreatureCmd.GainBlock(Owner, grant.Amount, ValueProp.Move, grant.Play);
        }
        var untracked = Amount - pending.Sum(grant => grant.Amount);
        if (untracked > 0 && Owner.IsAlive) await CreatureCmd.GainBlock(Owner, untracked, ValueProp.Move, null);
        await PowerCmd.Remove(this);
    }
}

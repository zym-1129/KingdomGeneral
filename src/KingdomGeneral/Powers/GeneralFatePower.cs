using BaseLib.Abstracts;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralFatePower : CustomPowerModel
{
    private bool _preventingHit;
    private bool _used;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", "Fate");
    public override string CustomPackedIconPath => "res://images/powers/missing_power.png";
    public override string CustomBigIconPath => CustomPackedIconPath;
    [SavedProperty]
    public bool WasUsed { get => _used; set { AssertMutable(); _used = value; } }
    private bool Available => !WasUsed && !Owner.HasPower<GeneralFateSpentPower>();
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? source, DamagePreviewTiming timing)
    {
        if (Available && target == Owner && target.CurrentHp > 0 && amount >= target.CurrentHp)
        { if (timing == DamagePreviewTiming.None) _preventingHit = true; return 0; }
        return amount;
    }
    public override Task AfterModifyingHpLostAfterOsty()
    {
        if (!_preventingHit) return Task.CompletedTask;
        _preventingHit = false;
        return Restore();
    }
    public override bool ShouldDieLate(Creature creature) => creature != Owner || !Available || creature.MaxHp <= 0;
    public override Task AfterPreventingDeath(Creature creature) => creature == Owner && Available ? Restore() : Task.CompletedTask;
    private async Task Restore()
    {
        WasUsed = true;
        var health = Math.Max(1, decimal.Floor(Owner.MaxHp * Amount / 100m));
        if (health > Owner.CurrentHp) await CreatureCmd.Heal(Owner, health - Owner.CurrentHp);
        else await CreatureCmd.SetCurrentHp(Owner, health);
        // The visible protection is consumed; this combat-local marker prevents rearming it.
        await PowerCmd.Apply<GeneralFateSpentPower>(new ThrowingPlayerChoiceContext(), Owner, 1, Owner, null);
        await PowerCmd.Remove(this);
    }
}

public sealed class GeneralFateSpentPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    protected override bool IsVisibleInternal => false;
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", "FateSpent");
    public override string CustomPackedIconPath => "res://images/powers/missing_power.png";
    public override string CustomBigIconPath => CustomPackedIconPath;
}

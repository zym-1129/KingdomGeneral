using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Relics;

public sealed class GeneralElynieSword() : GeneralRelic("GENERAL_RELIC_MJOLNIR", "lizard_tail")
{
    private bool _wasUsed;
    private bool _preventingHit;
    public override RelicRarity Rarity => RelicRarity.Rare;
    public override bool IsUsedUp => WasUsed;
    public override bool ShowCounter => true;
    public override int DisplayAmount => WasUsed ? 0 : 1;
    [SavedProperty]
    public bool WasUsed
    {
        get => _wasUsed;
        set { AssertMutable(); _wasUsed = value; Status = value ? RelicStatus.Disabled : RelicStatus.Normal; InvokeDisplayAmountChanged(); }
    }
    // After player block and soldier redirection, prevent only the fatal HP loss.
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource)
    {
        if (!WasUsed && target == Owner.Creature && target.CurrentHp > 0 && amount >= target.CurrentHp)
        { _preventingHit = true; return 0; }
        return amount;
    }
    public override async Task AfterModifyingHpLostAfterOsty()
    {
        if (!_preventingHit) return;
        _preventingHit = false;
        await Restore();
    }
    // Native zero-HP death prevention also covers loss routes that bypass damage modifiers.
    public override bool ShouldDieLate(Creature creature) => creature != Owner.Creature || WasUsed || creature.MaxHp <= 0;
    public override Task AfterPreventingDeath(Creature creature) => creature == Owner.Creature && !WasUsed
        ? Restore() : Task.CompletedTask;
    private async Task Restore()
    {
        WasUsed = true;
        Flash();
        var health = Math.Max(1, decimal.Floor(Owner.Creature.MaxHp * 0.7m));
        if (health > Owner.Creature.CurrentHp)
            await CreatureCmd.Heal(Owner.Creature, health - Owner.Creature.CurrentHp);
        else
            await CreatureCmd.SetCurrentHp(Owner.Creature, health);
    }
}

using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.HoverTips;
using KingdomGeneral.Powers;

namespace KingdomGeneral.Relics;

public sealed class GeneralAncientHammer() : GeneralRelic("GENERAL_RELIC_TEAR_OF_ELYNIE", "vajra")
{
    private int _attacks;
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    public override bool ShowCounter => InCombat && CombatManager.Instance.IsInProgress;
    public override int DisplayAmount => _attacks;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<WeakPower>()];
    private void RefreshCounter()
    {
        Status = _attacks >= 3 ? RelicStatus.Disabled : _attacks == 2 ? RelicStatus.Active : RelicStatus.Normal;
        InvokeDisplayAmountChanged();
    }
    public override Task BeforeCombatStart() { _attacks = 0; RefreshCounter(); return Task.CompletedTask; }
    public override Task AfterCombatEnd(CombatRoom room) => BeforeCombatStart();
    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (InCombat && side == CombatSide.Player && state == Owner.Creature.CombatState && participants.Contains(Owner.Creature))
        { _attacks = 0; RefreshCounter(); }
        return Task.CompletedTask;
    }
    public override async Task AfterCardPlayedLate(PlayerChoiceContext context, CardPlay play)
    {
        if (!InCombat || play.Card.Owner != Owner || play.Card.Type != CardType.Attack
            || play.PlayIndex != play.PlayCount - 1 || _attacks >= 3) return;
        _attacks++;
        RefreshCounter();
        if (_attacks != 3) return;
        Flash();
        var enemies = Owner.Creature.CombatState!.HittableEnemies.ToArray();
        await CreatureCmd.Damage(context, enemies, 6, GeneralHeroPower.PassiveDamage, Owner.Creature, null, null);
        foreach (var enemy in enemies.Where(enemy => enemy.IsAlive))
            await PowerCmd.Apply<WeakPower>(context, enemy, 1, Owner.Creature, null);
    }
}

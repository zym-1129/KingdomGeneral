using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace KingdomGeneral.Monsters;

public sealed class GeneralAcolyte : GeneralEventMonster
{
    public override int MinInitialHp => 18;
    public override int MaxInitialHp => 18;
    protected override string LocalizationSection => "Acolyte";
    public override async Task AfterAddedToRoom() =>
        await PowerCmd.Apply<MinionPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var attack = new MoveState("ACOLYTE_ATTACK", _ => Attack(6), new SingleAttackIntent(6));
        var sacrifice = new MoveState("SACRIFICE", Sacrifice, new SummonIntent());
        attack.FollowUpState = sacrifice; sacrifice.FollowUpState = sacrifice;
        return new MonsterMoveStateMachine([attack, sacrifice], attack);
    }
    private async Task Sacrifice(IReadOnlyList<Creature> targets)
    {
        if (!Creature.IsAlive || !CombatState.Enemies.Any(c => c.IsAlive && c.Monster is GeneralOverseer)) return;
        var combat = CombatState;
        var slot = Creature.SlotName;
        await GeneralEventMonsterAnimations.Begin(Creature, "sacrifice").Finish();
        if (!Creature.IsAlive) return;
        await CreatureCmd.Escape(Creature);
        await CreatureCmd.Add<GeneralAcolyteTentacle>(combat, slot);
    }
}

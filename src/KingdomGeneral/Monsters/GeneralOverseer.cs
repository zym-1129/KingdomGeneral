using KingdomGeneral.Mechanics;
using KingdomGeneral.Encounters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace KingdomGeneral.Monsters;

public sealed class GeneralOverseer : GeneralEventMonster
{
    public override int MinInitialHp => 160;
    public override int MaxInitialHp => 160;
    protected override string LocalizationSection => "Overseer";
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var gaze = new MoveState("GAZE", targets => Attack(16, visualTargets: targets), new SingleAttackIntent(16));
        var slam = new MoveState("TENTACLE_SLAM", targets => Attack(8, 2, "slam", targets), new MultiAttackIntent(8, 2));
        var summon = new MoveState("OTHERWORLDLY_SUMMON", Summon, new DebuffIntent(), new SummonIntent());
        gaze.FollowUpState = slam; slam.FollowUpState = summon; summon.FollowUpState = gaze;
        return new MonsterMoveStateMachine([gaze, slam, summon], gaze);
    }
    private async Task Summon(IReadOnlyList<Creature> targets)
    {
        var animation = GeneralEventMonsterAnimations.Begin(Creature, "summon");
        await animation.WaitForHit();
        foreach (var target in targets.Where(c => c.IsAlive))
            await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), target, 2, Creature, null);
        foreach (var slot in new[] { "second", "third" })
        {
            if (CombatState.Enemies.Any(c => c.IsAlive && c.SlotName == slot)) continue;
            await CreatureCmd.Add<GeneralAcolyte>(CombatState, slot);
            break;
        }
        await animation.Finish();
    }
    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented && !Creature.IsAlive
            && CombatState.Encounter is GeneralOverseerEncounter encounter) encounter.MarkDefeated();
        // Native MinionPower removes remaining secondary enemies with their leader.
        return Task.CompletedTask;
    }
}

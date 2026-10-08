using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace KingdomGeneral.Monsters;

public sealed class GeneralAcolyteTentacle : GeneralEventMonster
{
    public override int MinInitialHp => 18;
    public override int MaxInitialHp => 18;
    protected override string LocalizationSection => "AcolyteTentacle";
    protected override float PlaceholderScale => 0.85f;
    protected override Color PlaceholderColor => new("FF8EC8FF");
    public override async Task AfterAddedToRoom() =>
        await PowerCmd.Apply<MinionPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var attack = new MoveState("TENTACLE_ATTACK", _ => Attack(9), new SingleAttackIntent(9));
        attack.FollowUpState = attack;
        return new MonsterMoveStateMachine([attack], attack);
    }
}

using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace KingdomGeneral.Soldiers;

public sealed class GeneralPaladin : GeneralSoldier
{
    private int _holyProgress;
    protected override string LocalizationSection => "Paladin";
    public override int MinInitialHp => 12;
    public override int MaxInitialHp => 12;
    public override int BaseAttackDamage => 3;
    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (side != CombatSide.Player || !Creature.IsAlive || Creature.CombatState != state
            || Creature.PetOwner is not { } player || !player.Creature.IsAlive || !participants.Contains(player.Creature)) return;
        await CreatureCmd.Heal(Creature, 4);
        _holyProgress = Math.Min(2, _holyProgress + 1);
    }
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        await base.BeforeSideTurnEnd(context, side, participants);
        if (side != CombatSide.Player || !Creature.IsAlive || _holyProgress < 2
            || Creature.PetOwner is not { } player || !player.Creature.IsAlive || !participants.Contains(player.Creature)) return;
        _holyProgress = 0;
        var targets = GeneralTowerDamage.Enemies(Creature);
        if (targets.Length > 0)
            await CreatureCmd.Damage(context, targets, 6, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, Creature, null, null);
    }
}

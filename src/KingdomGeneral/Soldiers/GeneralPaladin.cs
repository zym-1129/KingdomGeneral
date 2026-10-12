using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Soldiers;

public sealed class GeneralPaladin : GeneralSoldier
{
    private bool _nextHolyStrike;
    public bool NextHolyStrike => _nextHolyStrike;
    public int NextAttackDamage => NextHolyStrike ? 6 : AttackDamage;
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
    }
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !Creature.IsAlive
            || Creature.PetOwner is not { } player || !player.Creature.IsAlive || !participants.Contains(player.Creature)) return;
        if (!NextHolyStrike)
        {
            if (GeneralTowerDamage.Enemies(Creature).Length == 0) return;
            await GeneralSoldierCmd.Attack(context, Creature);
            _nextHolyStrike = true;
            await GeneralSoldierPresentation.RefreshAttackIntent(Creature);
            return;
        }
        var targets = GeneralTowerDamage.Enemies(Creature);
        if (targets.Length == 0) return;
        var animation = GeneralSoldierAnimations.BeginAttack(Creature, holy: true);
        await animation.WaitForHit();
        if (!Creature.IsAlive) return;
        await CreatureCmd.Damage(context, targets, 6, ValueProp.Move, Creature, null, null);
        await GeneralSoldierCmd.AfterAttack(context, Creature, targets);
        await animation.Finish();
        _nextHolyStrike = false;
        await GeneralSoldierPresentation.RefreshAttackIntent(Creature);
    }
}

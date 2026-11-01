using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace KingdomGeneral.Powers;

public sealed class GeneralArtilleryTowerPower : GeneralTowerPower
{
    protected override string LocalizationSection => "ArtilleryTower";
    public override GeneralTowerKind Kind => GeneralTowerKind.Artillery;
    protected override int EffectAmount => Math.Min(Level, 3) * 4;
    private Dictionary<CardModel, (Creature Target, int Damage)>? _splash;
    protected override void DeepCloneFields() { base.DeepCloneFields(); _splash = null; }
    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState state)
    {
        if (player == Owner.Player && state == Owner.CombatState) { ResetBranchTurns(); _splash?.Clear(); }
        return Task.CompletedTask;
    }
    // Commanded actions are distinct from the passive per-hit card bonus and IV attack-card procs.
    public async Task Act(PlayerChoiceContext context)
    {
        if (!Owner.IsAlive || Owner.CombatState is null || GeneralTowerDamage.Enemies(Owner).Length == 0) return;
        // A tower action is not an attack card: do not add the passive AoE-card bonus.
        await GeneralTowerDamage.All(context, Owner, EffectAmount, GeneralTowerDamage.CannonAction);
        await GeneralTowerCmd.RecordAction(context, Owner.Player!, Kind);
    }
    public bool Affects(Creature? dealer, CardModel? card, ValueProp props) =>
        dealer == Owner && Owner.IsAlive && card?.Owner.Creature == Owner
        && card.Type == CardType.Attack && card.TargetType == TargetType.AllEnemies && props.IsPoweredAttack();
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        (Affects(dealer, cardSource, props) || dealer == Owner && Owner.IsAlive
            && Owner.HasPower<GeneralSmartTargetingPower>() && cardSource?.Owner.Creature == Owner
            && cardSource.Type == CardType.Attack && props.IsPoweredAttack()
            && cardSource.TargetType is TargetType.AnyEnemy or TargetType.RandomEnemy) ? EffectAmount + GeneralTowerDamage.Flat(Owner, Kind, target) : 0m;
    public override Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (ActiveBranch != GeneralTowerBranch.Tesla || dealer != Owner || target.Side != CombatSide.Enemy
            || !props.IsPoweredAttack() || cardSource?.Owner.Creature != Owner || cardSource.Type != CardType.Attack
            || cardSource.TargetType is not (TargetType.AnyEnemy or TargetType.RandomEnemy)) return Task.CompletedTask;
        _splash ??= new();
        var prior = _splash.GetValueOrDefault(cardSource);
        if (prior.Target is null || prior.Target == target)
            _splash[cardSource] = (target, prior.Damage + result.TotalDamage + result.OverkillDamage);
        return Task.CompletedTask;
    }
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card.Owner.Creature != Owner || !Owner.IsAlive || play.Card.Type != CardType.Attack) return;
        var branch = ActiveBranch;
        if (branch == GeneralTowerBranch.Tesla)
        {
            if (_splash?.Remove(play.Card, out var splash) == true && splash.Damage > 0)
            {
                var other = GeneralTowerDamage.Enemies(Owner).Where(e => e != splash.Target).ToArray();
                if (other.Length > 0)
                    await CreatureCmd.Damage(context, other, splash.Damage + GeneralTowerDamage.Flat(Owner, Kind) * (1m + Owner.GetPowerAmount<GeneralKnowledgePower>() / 100m), ValueProp.Unpowered | ValueProp.Move | GeneralTowerDamage.AlreadyScaled, Owner, null, null);
            }
            await GeneralTowerDamage.All(context, Owner, 6);
        }
        else if (play.Card.TargetType == TargetType.AllEnemies && !Progress.UsedThisTurn
            && branch is GeneralTowerBranch.BattleMecha or GeneralTowerBranch.Dwaarp)
        {
            Progress.UsedThisTurn = true;
            if (branch == GeneralTowerBranch.BattleMecha)
            {
                for (var i = 0; i < 2; i++)
                    if (GeneralTowerCmd.RandomEnemy(Owner) is { } target)
                        await CreatureCmd.Damage(context, target, 14 + GeneralTowerDamage.Flat(Owner, Kind, target), ValueProp.Unpowered | GeneralTowerDamage.TowerEffect, Owner, null, null);
            }
            else
            {
                await GeneralTowerDamage.All(context, Owner, 8);
                foreach (var target in GeneralTowerDamage.Enemies(Owner))
                    await PowerCmd.Apply<GeneralBurnPower>(context, target, 3, Owner, null);
            }
        }
        else _splash?.Remove(play.Card);
        if (play.Card.TargetType == TargetType.AllEnemies || branch == GeneralTowerBranch.Tesla)
            await GeneralTowerCmd.RecordAction(context, Owner.Player!, Kind);
    }
}

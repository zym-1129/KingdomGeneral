using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace KingdomGeneral.Powers;

public sealed class GeneralMageTowerPower : GeneralTowerPower
{
    private bool _firedThisTurn;
    private Creature? _lastRayTarget;
    private int _rayCharge;
    protected override string LocalizationSection => "MageTower";
    public override GeneralTowerKind Kind => GeneralTowerKind.Mages;
    protected override int EffectAmount => new[] { 4, 6, 8, 8 }[Level - 1];
    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState state)
    {
        if (player == Owner.Player && state == Owner.CombatState) _firedThisTurn = false;
        return Task.CompletedTask;
    }
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        var state = Owner.CombatState;
        if (state is null || !Owner.IsAlive || _firedThisTurn || play.Card.Owner.Creature != Owner
            || play.Card.Type != CardType.Skill) return;
        var count = CombatManager.Instance.History.CardPlaysFinished.Count(entry =>
            entry.Actor == Owner && entry.HappenedThisTurn(state) && entry.CardPlay.Card.Type == CardType.Skill);
        if (count != 2) return;
        _firedThisTurn = true;
        await Act(context);
    }
    public async Task Act(PlayerChoiceContext context)
    {
        var state = Owner.CombatState;
        if (state is null || !Owner.IsAlive) return;
        var target = GeneralTowerCmd.RandomEnemy(Owner);
        if (target is null) return;
        var branch = ActiveBranch;
        var progress = Progress;
        var damage = EffectAmount;
        if (branch == GeneralTowerBranch.BlazingGem)
        {
            _rayCharge = target == _lastRayTarget ? Math.Min(_rayCharge + 1, 3) : 0;
            _lastRayTarget = target;
            damage = 8 + 6 * _rayCharge;
        }
        await CreatureCmd.Damage(context, target, damage + GeneralTowerDamage.Flat(Owner, Kind, target),
            ValueProp.Unpowered | ValueProp.Unblockable | GeneralTowerDamage.TowerEffect, Owner, null, null);
        if (target.IsAlive && target.CombatState == state)
        {
            await PowerCmd.Apply<DexterityPower>(context, target, -1m, Owner, null);
            if (branch == GeneralTowerBranch.Sorcerer)
                await PowerCmd.Apply<GeneralCursePower>(context, target, 1, Owner, null);
        }
        if (branch == GeneralTowerBranch.BlazingGem && target.IsDead)
            await GeneralTowerDamage.All(context, Owner, 6, except: target, kind: Kind);
        if (branch == GeneralTowerBranch.Mausoleum && ++progress.Actions >= 2)
        {
            progress.Actions = 0;
            if (Owner.Player is { } player) await GeneralSoldierCmd.SummonGargoyle(context, player);
        }
        await GeneralTowerCmd.RecordAction(context, Owner.Player!, Kind);
        foreach (var hero in GeneralHeroCmd.All(Owner.Player!)) await hero.AfterMageActionOrSpell(context);
    }
}

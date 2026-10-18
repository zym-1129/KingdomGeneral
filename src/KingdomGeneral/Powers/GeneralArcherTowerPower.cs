using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralArcherTowerPower : GeneralTowerPower
{
    protected override string LocalizationSection => "ArcherTower";
    public override GeneralTowerKind Kind => GeneralTowerKind.Archers;
    protected override int EffectAmount => new[] { 2, 3, 4, 4 }[Level - 1]
        + (IsMutable && Owner.Player is { } player && GeneralHeroCmd.Has(player, GeneralHero.Eridan) ? 3 : 0)
        + (IsMutable ? Owner.GetPowerAmount<StrengthPower>() : 0);
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card.Owner.Creature != Owner || !Owner.IsAlive
            || play.Card.Type != CardType.Attack
            || play.Card.TargetType is not (TargetType.AnyEnemy or TargetType.RandomEnemy)) return;
        await Act(context);
    }
    public async Task Act(PlayerChoiceContext context)
    {
        if (!Owner.IsAlive) return;
        var affected = new HashSet<MegaCrit.Sts2.Core.Entities.Creatures.Creature>();
        var target = GeneralTowerCmd.RandomEnemy(Owner);
        if (target is null) return;
        affected.Add(target);
        var branch = ActiveBranch;
        var progress = Progress;
        await CreatureCmd.Damage(context, target, new[] { 2, 3, 4, 4 }[Level - 1] + GeneralTowerDamage.Flat(Owner, Kind, target), ValueProp.Unpowered | GeneralTowerDamage.FixedArrow
            | (branch == GeneralTowerBranch.ArcaneArchers ? ValueProp.Unblockable : 0), Owner, null, null);
        if (branch == GeneralTowerBranch.Rangers && target.IsAlive && target.CombatState == Owner.CombatState)
            await PowerCmd.Apply<PoisonPower>(context, target, 1, Owner, null);
        var actionThreshold = branch == GeneralTowerBranch.ArcaneArchers ? 2 : 3;
        if (branch is GeneralTowerBranch.Musketeers or GeneralTowerBranch.ArcaneArchers && ++progress.Actions >= actionThreshold)
        {
            progress.Actions = 0;
            foreach (var enemy in GeneralTowerDamage.Enemies(Owner)) affected.Add(enemy);
            await GeneralTowerDamage.All(context, Owner, branch == GeneralTowerBranch.Musketeers ? 18 : 8,
                GeneralTowerDamage.FixedArrow | (branch == GeneralTowerBranch.ArcaneArchers ? ValueProp.Unblockable : 0), kind: GeneralTowerKind.Archers);
            if (branch == GeneralTowerBranch.ArcaneArchers && GeneralTowerCmd.RandomEnemy(Owner) is { } weakTarget)
                await PowerCmd.Apply<WeakPower>(context, weakTarget, 1, Owner, null);
        }
        if (Owner.GetPower<GeneralBloodlettingPower>() is { } blood)
            foreach (var enemy in affected.Where(e => e.IsAlive && e.CombatState == Owner.CombatState))
                await PowerCmd.Apply<GeneralBleedPower>(context, enemy, 2 * blood.Amount, Owner, null);
        await GeneralTowerCmd.RecordAction(context, Owner.Player!, Kind);
    }
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState state)
    {
        if (player != Owner.Player || state != Owner.CombatState || !Owner.IsAlive || ActiveBranch != GeneralTowerBranch.Rangers) return;
        if (++Progress.Turns < 2) return;
        Progress.Turns = 0;
        foreach (var target in GeneralTowerDamage.Enemies(Owner))
            await PowerCmd.Apply<StrengthPower>(context, target, -1, Owner, null);
    }
}

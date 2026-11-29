using BaseLib.Abstracts;
using KingdomGeneral.Cards;
using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralHeroTurn
{
    public int Attacks;
    public bool Skill;
    public bool Fired;
    public bool SpellFired;
    public bool SummonFired;
}

public abstract class GeneralHeroPower : CustomPowerModel
{
    public abstract GeneralHero Hero { get; }
    // Transferred with the single active Power, never stored globally. Leaving
    // and returning does not refresh once-per-turn effects or Alric's turn progress.
    // Alric's three-summon residence quota belongs to this Power instance instead.
    internal Dictionary<GeneralHero, GeneralHeroTurn> TurnLedger { get; private set; } = null!;
    private CardPlay? _entryPlay;
    private HashSet<Creature> _exploded = null!;
    private Queue<Creature> _deathQueue = null!;
    private bool _exploding;
    public int EnergySpent { get; private set; }
    public bool StunUsed { get; private set; }
    public int ResidenceSummons { get; private set; }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", Hero.ToString());
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/loop_power.tres";
    public override string CustomBigIconPath => "res://images/powers/loop_power.png";
    public override LocString Description
    {
        get { var text = base.Description; text.Add("Energy", EnergySpent); text.Add("StunState", StunUsed ? GeneralLocalization.Text("hero.stunUsed") : GeneralLocalization.Text("hero.stunUnused")); text.Add("energyPrefix", ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().EnergyColorName); return text; }
    }
    internal void Initialize(Dictionary<GeneralHero, GeneralHeroTurn> ledger, CardPlay? entryPlay)
    {
        AssertMutable(); TurnLedger = ledger; _entryPlay = entryPlay;
        _exploded = []; _deathQueue = []; ResidenceSummons = 0;
    }
    private GeneralHeroTurn Turn
    {
        get { TurnLedger ??= new(); if (!TurnLedger.TryGetValue(Hero, out var turn)) TurnLedger[Hero] = turn = new(); return turn; }
    }
    private bool IsActive => IsMutable && Owner.IsAlive && Owner.CombatState is not null && Owner.Powers.Contains(this);
    public const ValueProp PassiveDamage = ValueProp.Move | (ValueProp)(1 << 20);

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (IsActive) GeneralHeroAudio.Play(Hero);
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side, IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (IsActive && side == CombatSide.Player && Owner.CombatState == state && participants.Contains(Owner))
            TurnLedger?.Clear();
        return Task.CompletedTask;
    }
    public override async Task AfterCardPlayedLate(PlayerChoiceContext context, CardPlay play)
    {
        if (!IsActive || play.Card.Owner.Creature != Owner) return;
        // Replays count as one played card. A newly entered hero cannot respond
        // to the play which installed it, including that play's final replay.
        if (play.PlayIndex != play.PlayCount - 1) return;
        if (_entryPlay is not null && play.Card == _entryPlay.Card)
        { _entryPlay = null; return; }
        var turn = Turn;
        if (play.Card.Type == CardType.Attack) turn.Attacks++;
        if (play.Card.Type == CardType.Skill) turn.Skill = true;
        if (Hero == GeneralHero.Alric && turn.Attacks > 0 && turn.Skill && !turn.Fired && ResidenceSummons < 3)
        {
            turn.Fired = true;
            if (await GeneralSoldierCmd.SummonDesertWarrior(context, Owner.Player!) is not null) ResidenceSummons++;
        }
        if (play.Card.Type == CardType.Attack)
        {
            if (Hero == GeneralHero.GeraldBeyond)
                foreach (var soldier in GeneralSoldierCmd.Active(Owner.Player!))
                {
                    await CreatureCmd.GainBlock(soldier, 1, ValueProp.Unpowered, null);
                    await PowerCmd.Apply<StrengthPower>(context, soldier, 1, Owner, null);
                }
            if (Hero == GeneralHero.Alleria && !turn.Fired)
            { turn.Fired = true; await DamageAll(context, 12); }
            if (Hero == GeneralHero.Asra && !turn.Fired)
            {
                turn.Fired = true;
                var targets = play.Card.TargetType == TargetType.AllEnemies ? Enemies()
                    : play.Target is { } target ? new[] { target } : [];
                foreach (var enemy in targets.Where(enemy => enemy.IsAlive && enemy.Side == CombatSide.Enemy))
                    await PowerCmd.Apply<PoisonPower>(context, enemy, 4, Owner, null);
            }
            if (Hero == GeneralHero.Ashbite && !turn.Fired)
            {
                turn.Fired = true;
                foreach (var enemy in Enemies()) await PowerCmd.Apply<GeneralBurnPower>(context, enemy, 3, Owner, null);
            }

        }
        if (Hero == GeneralHero.TenShi && !turn.Fired && CombatManager.Instance.History.CardPlaysFinished.Count(entry =>
            entry.Actor == Owner && entry.HappenedThisTurn(Owner.CombatState!) && entry.CardPlay.PlayIndex == entry.CardPlay.PlayCount - 1) == 3)
        {
            turn.Fired = true;
            await PowerCmd.Apply<StrengthPower>(context, Owner, 1, Owner, null);
            await PowerCmd.Apply<DexterityPower>(context, Owner, 1, Owner, null);
        }
        if (!play.Card.Keywords.Contains(GeneralSpellKeywords.Spell)) return;
        if (Hero == GeneralHero.Veznan) { await AfterMageActionOrSpell(context); return; }
        if (turn.SpellFired) return;
        turn.SpellFired = true;
        switch (Hero)
        {
            case GeneralHero.Elora:
                foreach (var enemy in Enemies()) await PowerCmd.Apply<WeakPower>(context, enemy, 2, Owner, null);
                break;
            case GeneralHero.Magnus: await DamageAll(context, 18); break;
            case GeneralHero.Nyru:
                // AfterCardPlayedLate runs before the engine moves the just-cast
                // spell from Play into its result pile. Include that real copy.
                var cooling = GeneralCooldownPile.For(Owner.Player!)?.Cards.OfType<GeneralSpellCard>() ?? [];
                if (play.Card is GeneralSpellCard justCast && play.ResultPile == GeneralCooldownPile.Cooldown)
                    cooling = cooling.Append(justCast);
                var cards = cooling.Where(card => card.RemainingCooldown > 0).Distinct().Cast<CardModel>().ToArray();
                if (cards.Length == 0) break;
                var chosen = (await CardSelectCmd.FromSimpleGrid(context, cards, Owner.Player!,
                    new CardSelectorPrefs(new LocString("powers", Id.Entry + ".selectionScreenPrompt"), 1))).FirstOrDefault() as GeneralSpellCard;
                if (chosen is not null && (chosen.Pile == GeneralCooldownPile.For(Owner.Player!)
                    || chosen == play.Card && play.ResultPile == GeneralCooldownPile.Cooldown))
                {
                    chosen.RemainingCooldown = Math.Max(1, chosen.RemainingCooldown - 1);
                    if (chosen == play.Card)
                    {
                        // The native Played event follows AfterCardPlayedCleanup.
                        // A new discount on this cast must survive that cleanup.
                        void DiscountNextPlay()
                        {
                            chosen.Played -= DiscountNextPlay;
                            chosen.EnergyCost.AddUntilPlayed(-1);
                        }
                        chosen.Played += DiscountNextPlay;
                    }
                    else chosen.EnergyCost.AddUntilPlayed(-1);
                }
                break;
        }
    }
    public async Task AfterMageActionOrSpell(PlayerChoiceContext context)
    {
        if (!IsActive || Hero != GeneralHero.Veznan || Turn.SpellFired) return;
        Turn.SpellFired = true;
        var enemies = Enemies();
        if (enemies.Length == 0) return;
        var min = enemies.Min(enemy => enemy.CurrentHp);
        var victim = Owner.CombatState!.RunState.Rng.CombatTargets.NextItem(enemies.Where(enemy => enemy.CurrentHp == min).ToArray());
        if (victim is null) return;
        var results = await CreatureCmd.Damage(context, victim, 13, ValueProp.Unpowered | ValueProp.Unblockable, Owner, null, null);
        if (results.Any(result => result.WasTargetKilled) && IsActive) await PlayerCmd.GainEnergy(1, Owner.Player!);
    }
    public override async Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        // Self-damage (Burn, Decay/curses, costs) cannot meet this predicate.
        if (!IsActive || dealer != Owner || target.Side != CombatSide.Enemy || target.CombatState != Owner.CombatState
            || result.UnblockedDamage <= 0 || !props.IsPoweredAttack() || (props & (ValueProp)(1 << 20)) != 0
            || cardSource?.Type != CardType.Attack || cardSource.Owner.Creature != Owner
            || _entryPlay?.Card == cardSource) return;
        if (Hero == GeneralHero.Bonehart && target.IsAlive)
            await PowerCmd.Apply<PoisonPower>(context, target, 2, Owner, null);
        if (Hero == GeneralHero.Dianyun && !Turn.Fired)
        { Turn.Fired = true; await PlayerCmd.GainGold(7, Owner.Player!); }
    }
    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (IsActive && (Hero is GeneralHero.Gerald or GeneralHero.GeraldBeyond) && target == Owner && result.BlockedDamage > 0
            && props.IsPoweredAttack() && dealer is { IsAlive: true, Side: CombatSide.Enemy }
            && dealer.CombatState == Owner.CombatState)
            await CreatureCmd.Damage(context, dealer, result.BlockedDamage * (Hero == GeneralHero.GeraldBeyond ? 2 : 1), ValueProp.Unpowered, Owner, null, null);
    }
    public override async Task AfterEnergySpent(CardModel card, int amount)
    {
        if (!IsActive || Hero != GeneralHero.Eiskalt || StunUsed || amount <= 0 || card.Owner.Creature != Owner) return;
        EnergySpent = Math.Min(4, EnergySpent + amount);
        if (EnergySpent < 4) return;
        StunUsed = true;
        foreach (var enemy in Enemies()) await CreatureCmd.Stun(enemy);
    }
    public override async Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (!IsActive || Hero != GeneralHero.Bonehart || wasRemovalPrevented || creature.Side != CombatSide.Enemy
            || creature.CombatState != Owner.CombatState || !_exploded.Add(creature)) return;
        _deathQueue.Enqueue(creature);
        if (_exploding) return;
        _exploding = true;
        try { while (_deathQueue.TryDequeue(out _) && IsActive) await DamageAll(context, 20); }
        finally { _exploding = false; }
    }
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!IsActive || Hero != GeneralHero.Wilbur || side != CombatSide.Player || !participants.Contains(Owner)) return;
        for (var i = 0; i < 4 && IsActive; i++)
        { var target = GeneralTowerCmd.RandomEnemy(Owner); if (target is null) break; await CreatureCmd.Damage(context, target, 3, PassiveDamage, Owner, null, null); }
    }
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? play) =>
        IsActive && Hero == GeneralHero.Nivus && dealer == Owner
        && (target is null || target.Side == CombatSide.Enemy && target.CombatState == Owner.CombatState)
        && cardSource?.Owner.Creature == Owner && cardSource.Keywords.Contains(GeneralSpellKeywords.Spell) ? 6 : 0;
    public async Task AfterSoldierSummoned(PlayerChoiceContext context, Creature soldier)
    {
        if (!IsActive || Hero != GeneralHero.Denas || Turn.SummonFired || !soldier.IsAlive
            || soldier.PetOwner?.Creature != Owner || soldier.Monster is not GeneralSoldier) return;
        Turn.SummonFired = true;
        await PowerCmd.Apply<StrengthPower>(context, soldier, 3, Owner, null);
        await CreatureCmd.GainMaxHp(soldier, 6); // Native command heals the gained maximum once.
        if (soldier.GetCreatureNode() is { } node) await node.UpdateIntent([]);
    }
    private Creature[] Enemies() => Owner.CombatState?.GetOpponentsOf(Owner).Where(enemy => enemy.IsAlive && enemy.IsHittable).ToArray() ?? [];
    private async Task DamageAll(PlayerChoiceContext context, int amount)
    {
        var targets = Enemies();
        if (targets.Length > 0) await CreatureCmd.Damage(context, targets, amount, PassiveDamage, Owner, null, null);
    }
}

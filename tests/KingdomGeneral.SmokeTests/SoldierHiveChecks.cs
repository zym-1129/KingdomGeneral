using System.Reflection;
using KingdomGeneral.Encounters;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Monsters;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class SoldierHiveChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        var previous = LocalContext.NetId;
        var context = new ThrowingPlayerChoiceContext();
        try
        {
            LocalContext.NetId = 1;
            foreach (var species in Enumerable.Range(0, 8))
            foreach (var stacks in new[] { 1, 2 })
            foreach (var natural in new[] { false, true })
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                var soldier = await Add(species, player);
                var model = (GeneralSoldier)soldier.Monster!;
                await PowerCmd.Apply<PersonalHivePower>(context, enemy, stacks, null, null);
                if (natural) await model.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
                else await GeneralSoldierCmd.Attack(context, soldier, enemy);
                var cards = player.PlayerCombatState!.DrawPile.Cards;
                Check(cards.Count == stacks * model.AttackHits && cards.All(c => c is Dazed && c.Owner == player), "All soldier hits generate native Hive Dazed for their owning player, per hit and stack");
                Check(enemy.CurrentHp == 100 - model.AttackDamage * model.AttackHits, "Hive does not change soldier damage or hit count");
                Check(soldier.PetOwner == player && soldier.Player is null && soldier.CurrentHp == soldier.MaxHp,
                    "Hive receiver adaptation does not mutate real soldier ownership or take retaliation damage");
            }
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                var paladin = (await PlayerCmd.AddPet<GeneralPaladin>(player));
                var other = SpellCombatChecks.AddEnemy(state);
                foreach (var e in new[] { enemy, other }) await PowerCmd.Apply<PersonalHivePower>(context, e, 2, null, null);
                var model = (GeneralPaladin)paladin.Monster!;
                await model.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
                await model.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
                Check(player.PlayerCombatState!.DrawPile.Cards.Count == 6,
                    "Paladin single hit and two-target Holy Strike generate two Hive cards per hit");
                Check(new[] { enemy.CurrentHp, other.CurrentHp }.Order().SequenceEqual(new[] { 93, 96 }), "Holy Strike still attacks both enemies");
            }
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                var other = SpellCombatChecks.AddEnemy(state);
                var barbarian = await PlayerCmd.AddPet<GeneralBarbarian>(player);
                foreach (var e in new[] { enemy, other }) await PowerCmd.Apply<PersonalHivePower>(context, e, 1, null, null);
                await GeneralSoldierCmd.Attack(context, barbarian, enemy);
                Check(player.PlayerCombatState!.DrawPile.Cards.Count == 2, "Barbarian direct attack and cleave each generate Hive cards");
            }
            foreach (var fatal in new[] { false, true })
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                var soldier = (await GeneralSoldierCmd.Summon(context, player, 1))!;
                player.Creature.GainBlockInternal(5);
                await PowerCmd.Apply<PersonalHivePower>(context, enemy, 1, null, null);
                await PowerCmd.Apply<ThornsPower>(context, enemy, fatal ? 20 : 1, null, null);
                await GeneralSoldierCmd.Attack(context, soldier, enemy);
                Check(player.PlayerCombatState!.DrawPile.Cards.Count == 1, "Hive creates cards even when native Thorns kills the attacker first");
                Check(player.Creature.CurrentHp == 75 && player.Creature.Block == 5 && (fatal ? soldier.IsDead : soldier.CurrentHp == 2),
                    "Hive adaptation preserves soldier-owned Thorns and no overflow");
            }
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                var soldier = (await GeneralSoldierCmd.Summon(context, player, 1))!;
                await GeneralHeroCmd.Switch(context, player, GeneralHero.Dianyun, null, null);
                var gold = player.Gold;
                await PowerCmd.Apply<PersonalHivePower>(context, enemy, 1, null, null);
                await GeneralSoldierCmd.Attack(context, soldier, enemy);
                Check(player.Gold == gold, "Hive recipient adaptation never turns soldier damage into a General direct attack for Dianyun");
                enemy.GainBlockInternal(10);
                await GeneralSoldierCmd.Attack(context, soldier, enemy);
                Check(player.PlayerCombatState!.DrawPile.Cards.Count == 2 && enemy.CurrentHp == 99,
                    "Fully blocked soldier attacks still create native Hive cards");
                await CreatureCmd.Damage(context, enemy, 2, ValueProp.Unpowered, soldier, null, null);
                Check(player.PlayerCombatState.DrawPile.Cards.Count == 2, "Unpowered damage still does not trigger Hive");
            }
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                var ally = SpellCombatChecks.MakePlayer(2, ModelDb.Character<Necrobinder>());
                state.AddPlayer(ally); ally.ResetCombatState();
                await PowerCmd.Apply<PersonalHivePower>(context, enemy, 1, null, null);
                var soldier = (await GeneralSoldierCmd.Summon(context, ally, 2))!;
                await GeneralSoldierCmd.Attack(context, soldier, enemy);
                Check(player.PlayerCombatState!.DrawPile.Cards.Count == 0 && ally.PlayerCombatState!.DrawPile.Cards.Count == 1,
                    "Ally soldier Hive cards go only to the ally owner");
                await OstyCmd.Summon(context, ally, 6, null);
                await CreatureCmd.Damage(context, enemy, 2, ValueProp.Move, ally.Osty, null, null);
                Check(ally.PlayerCombatState!.DrawPile.Cards.OfType<Dazed>().Count() == 2, "Native Osty still receives Hive status cards");
                await CreatureCmd.Damage(context, enemy, 2, ValueProp.Move, player.Creature, null, null);
                Check(player.PlayerCombatState.DrawPile.Cards.OfType<Dazed>().Count() == 1, "Native General attacks retain their own Hive cards");
            }
            {
                var player = SpellCombatChecks.MakePlayer(180);
                var run = GeneralEventChecks.MakeRun(player);
                var state = new CombatState((GeneralOverseerEncounter)ModelDb.Encounter<GeneralOverseerEncounter>().ToMutable(), run);
                state.AddPlayer(player); player.ResetCombatState(); LocalContext.NetId = player.NetId;
                var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState", true)!;
                var turn = Activator.CreateInstance(turnType, [state])!;
                turnType.GetProperty("IsInProgress")!.SetValue(turn, true); turnType.GetProperty("IsStarting")!.SetValue(turn, false);
                SpellCombatChecks.SetTurnState(turn);
                foreach (var _ in Enumerable.Range(0, 2))
                {
                    var enemy = await CreatureCmd.Add<GeneralOverseer>(state);
                    await PowerCmd.Apply<PersonalHivePower>(context, enemy, 1, null, null);
                }
                await GeneralSoldierCmd.Summon(context, player, 1);
                await Hook.BeforeSideTurnEnd(state, CombatSide.Player, [player.Creature]);
                Check(player.PlayerCombatState!.DrawPile.Cards.Count == 1, "Actual owner end-turn hook completes and generates native Hive cards");
                Check(state.Enemies.Sum(e => e.CurrentHp) == 319, "Actual end-turn soldier attack still deals its one damage");
                state.CurrentSide = CombatSide.Enemy;
                foreach (var enemy in state.Enemies) enemy.Monster!.OnSideSwitch();
                var participants = state.CreaturesOnCurrentSide.ToList();
                foreach (var creature in participants) creature.BeforeTurnStart(CombatSide.Enemy);
                await Hook.BeforeSideTurnStart(state, CombatSide.Enemy, participants);
                foreach (var creature in participants) await creature.AfterTurnStart(CombatSide.Enemy);
                foreach (var creature in participants) await Hook.AfterBlockCleared(state, creature);
                await Hook.AfterSideTurnStart(state, CombatSide.Enemy, participants);
                foreach (var enemy in state.Enemies.ToArray()) await enemy.TakeTurn();
                Check(player.Creature.CurrentHp == 46, "After soldier Hive trigger both real enemy TakeTurn attacks complete: 32 damage less militia's 3 HP");
            }
            return cases;
        }
        finally { LocalContext.NetId = previous; SpellCombatChecks.SetTurnState(null); }

        void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); cases++; }
        static Task<Creature> Add(int species, Player player) => species switch
        {
            0 => PlayerCmd.AddPet<GeneralMilitia>(player), 1 => PlayerCmd.AddPet<GeneralFootman>(player),
            2 => PlayerCmd.AddPet<GeneralKnight>(player), 3 => PlayerCmd.AddPet<GeneralPaladin>(player),
            4 => PlayerCmd.AddPet<GeneralBarbarian>(player), 5 => PlayerCmd.AddPet<GeneralDesertWarrior>(player),
            6 => PlayerCmd.AddPet<GeneralBladeSinger>(player), _ => PlayerCmd.AddPet<GeneralGargoyle>(player)
        };
    }
}

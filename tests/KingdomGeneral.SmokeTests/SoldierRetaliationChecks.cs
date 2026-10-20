using System.Reflection;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class SoldierRetaliationChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        var context = new ThrowingPlayerChoiceContext();
        foreach (var species in Enumerable.Range(0, 8))
        foreach (var ownBlock in new[] { 0, 2, 6 })
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var soldier = await Add(species, player);
            var model = (GeneralSoldier)soldier.Monster!;
            player.Creature.GainBlockInternal(5);
            soldier.GainBlockInternal(ownBlock);
            await PowerCmd.Apply<ThornsPower>(context, enemy, 3, null, null);
            await GeneralSoldierCmd.Attack(context, soldier, enemy);
            Check(player.Creature.CurrentHp == 75 && player.Creature.Block == 5,
                $"{model.GetType().Name}: Thorns cannot spend owner HP/block (actual {player.Creature.CurrentHp}/{player.Creature.Block})");
            Check(soldier.CurrentHp == soldier.MaxHp - Math.Max(0, 3 * model.AttackHits - ownBlock)
                && soldier.Block == Math.Max(0, ownBlock - 3 * model.AttackHits), $"Thorns spends attacking {model.GetType().Name} block/HP per hit: HP={soldier.CurrentHp}/{soldier.MaxHp}, block={soldier.Block}, initialBlock={ownBlock}, hits={model.AttackHits}");
            Check(enemy.CurrentHp == 100 - model.AttackDamage * model.AttackHits, "Native attack damage and hit count preserved");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var front = (await GeneralSoldierCmd.Summon(context, player, 1))!;
            var rear = (await GeneralSoldierCmd.Summon(context, player, 2))!;
            player.Creature.GainBlockInternal(5);
            await PowerCmd.Apply<ThornsPower>(context, enemy, 3, null, null);
            await GeneralSoldierCmd.Attack(context, rear, enemy);
            Check(front.CurrentHp == 3 && rear.CurrentHp == 1 && player.Creature.Block == 5,
                "Retaliation hits the attacker, never the oldest/front soldier");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var blade = await Add(6, player);
            var next = (await GeneralSoldierCmd.Summon(context, player, 1))!;
            player.Creature.GainBlockInternal(5);
            await PowerCmd.Apply<ThornsPower>(context, enemy, 20, null, null);
            await GeneralSoldierCmd.Attack(context, blade, enemy);
            Check(blade.IsDead && GeneralSoldierCmd.Active(player).SequenceEqual([next]), "Fatal retaliation removes attacker from native pet collection");
            Check(player.Creature.CurrentHp == 75 && player.Creature.Block == 5 && next.CurrentHp == 3,
                "Retaliation overkill cannot spill to owner or another soldier");
            Check(enemy.CurrentHp == 98, "Fatal first-hit retaliation prevents the second soldier attack hit");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var other = SpellCombatChecks.AddEnemy(state);
            var paladin = await Add(3, player);
            var model = (GeneralPaladin)paladin.Monster!;
            player.Creature.GainBlockInternal(8);
            await PowerCmd.Apply<ThornsPower>(context, enemy, 3, null, null);
            await PowerCmd.Apply<ThornsPower>(context, other, 3, null, null);
            await model.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
            Check(paladin.CurrentHp == 5 && model.NextHolyStrike, "Natural end-turn single attack receives its own Thorns");
            await model.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
            Check(paladin.IsDead && !model.NextHolyStrike, "Holy Strike receives Thorns from each hit enemy");
            Check(player.Creature.CurrentHp == 75 && player.Creature.Block == 8, "Holy Strike never spends General HP/block");
            Check(new[] { enemy.CurrentHp, other.CurrentHp }.Order().SequenceEqual(new[] { 93, 96 }), "Paladin single and all-enemy damage preserved");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var other = SpellCombatChecks.AddEnemy(state);
            var barbarian = await Add(4, player);
            player.Creature.GainBlockInternal(8);
            await PowerCmd.Apply<ThornsPower>(context, enemy, 3, null, null);
            await PowerCmd.Apply<ThornsPower>(context, other, 3, null, null);
            await GeneralSoldierCmd.Attack(context, barbarian, enemy);
            Check(barbarian.IsDead && player.Creature.Block == 8 && player.Creature.CurrentHp == 75,
                "Barbarian direct and cleave retaliation both hit Barbarian");
            Check(enemy.CurrentHp == 96 && other.CurrentHp == 98, "Barbarian cleave damage unchanged");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var soldier = (await GeneralSoldierCmd.Summon(context, player, 1))!;
            player.Creature.GainBlockInternal(8);
            await PowerCmd.Apply<GeneralKnowledgePower>(context, player.Creature, 100, null, null);
            await PowerCmd.Apply<GeneralMoonBladePower>(context, player.Creature, 2, null, null);
            await PowerCmd.Apply<ThornsPower>(context, enemy, 1, null, null);
            await GeneralSoldierCmd.Attack(context, soldier, enemy);
            Check(enemy.CurrentHp == 94, "Owner Knowledge still scales soldier attack and Moon Blade");
            Check(soldier.CurrentHp == 2 && player.Creature.Block == 8, "Knowledge does not amplify enemy retaliation; Moon Blade does not cause another Thorns hit");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var first = (await GeneralSoldierCmd.Summon(context, player, 1))!;
            var second = (await GeneralSoldierCmd.Summon(context, player, 2))!;
            player.Creature.GainBlockInternal(5);
            await PowerCmd.Apply<ThornsPower>(context, enemy, 3, null, null);
            var card = state.CreateCard(ModelDb.Card<GeneralRally>(), player);
            player.PlayerCombatState!.PlayPile.AddInternal(card);
            var play = new CardPlay { Card = card, Player = player, Target = enemy, Resources = default,
                IsAutoPlay = false, ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1 };
            await (Task)card.GetType().GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(card, [context, play])!;
            Check(first.IsDead && second.IsDead && player.Creature.Block == 5 && player.Creature.CurrentHp == 75,
                "Team Spirit command applies retaliation separately to each attacking soldier");
            Check(enemy.CurrentHp == 95, "Team Spirit repeats living footman's attack; dead militia cannot attack again");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            player.Creature.GainBlockInternal(5);
            await PowerCmd.Apply<ThornsPower>(context, enemy, 3, null, null);
            await CreatureCmd.Damage(context, enemy, 2, ValueProp.Move, player.Creature, null, null);
            Check(player.Creature.CurrentHp == 75 && player.Creature.Block == 2, "General's own attacks still receive native Thorns");
            var ally = SpellCombatChecks.MakePlayer(2, ModelDb.Character<Necrobinder>());
            state.AddPlayer(ally); ally.ResetCombatState();
            await OstyCmd.Summon(context, ally, 6, null);
            ally.Creature.GainBlockInternal(5);
            await CreatureCmd.Damage(context, enemy, 2, ValueProp.Move, ally.Osty, null, null);
            Check(ally.Creature.CurrentHp == 75 && ally.Creature.Block == 2 && ally.Osty!.CurrentHp == 6,
                "Native Osty retains its original owner-block rule");
            var knight = (await GeneralSoldierCmd.Summon(context, ally, 3))!;
            await GeneralSoldierCmd.Attack(context, knight, enemy);
            Check(knight.CurrentHp == 2 && ally.Creature.Block == 2 && ally.Osty!.CurrentHp == 6,
                "Ally-owned soldier takes its own retaliation alongside Osty");
        }
        SpellCombatChecks.SetTurnState(null);
        return cases;

        void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); cases++; }
        static Task<Creature> Add(int species, Player player) => species switch
        {
            0 => PlayerCmd.AddPet<GeneralMilitia>(player),
            1 => PlayerCmd.AddPet<GeneralFootman>(player),
            2 => PlayerCmd.AddPet<GeneralKnight>(player),
            3 => PlayerCmd.AddPet<GeneralPaladin>(player),
            4 => PlayerCmd.AddPet<GeneralBarbarian>(player),
            5 => PlayerCmd.AddPet<GeneralDesertWarrior>(player),
            6 => PlayerCmd.AddPet<GeneralBladeSinger>(player),
            _ => PlayerCmd.AddPet<GeneralGargoyle>(player)
        };
    }
}

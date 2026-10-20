using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class BalanceCombatChecks
{
    public static async Task<int> Run()
    {
        var count = 0;
        var context = new ThrowingPlayerChoiceContext();
        var previous = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = 1;
        try
        {
            Check(GeneralHeroCmd.Prototype(GeneralHero.Asra).SmartDescription.GetFormattedText().Contains("4层"), "Asra hover matches four poison gameplay");
            foreach (var bonus in new[] { 3, 4 })
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                await PowerCmd.Apply<GeneralMoonBladePower>(context, player.Creature, bonus, null, null);
                var blade = await PlayerCmd.AddPet<GeneralBladeSinger>(player);
                await GeneralSoldierCmd.Attack(context, blade, enemy);
                Check(enemy.CurrentHp == 100 - 4 - 2 * bonus, "Both blade-singer hits each trigger Moon Blade exactly once");
                enemy.GainBlockInternal(100);
                await GeneralSoldierCmd.Attack(context, blade, enemy);
                Check(enemy.CurrentHp == 100 - 4 - 2 * bonus && enemy.Block == 96, "Fully blocked damage cannot trigger penetrating Moon Blade");
                (state, player, enemy) = SpellCombatChecks.MakeCombat();
                await PowerCmd.Apply<GeneralMoonBladePower>(context, player.Creature, bonus, null, null);
                var other = SpellCombatChecks.AddEnemy(state);
                var barbarian = await PlayerCmd.AddPet<GeneralBarbarian>(player);
                await GeneralSoldierCmd.Attack(context, barbarian, enemy);
                Check(enemy.CurrentHp == 96 - bonus && other.CurrentHp == 98 - bonus, "Barbarian main hit and cleave each trigger one bonus");
                (state, player, enemy) = SpellCombatChecks.MakeCombat();
                other = SpellCombatChecks.AddEnemy(state);
                await PowerCmd.Apply<GeneralMoonBladePower>(context, player.Creature, bonus, null, null);
                var paladin = await PlayerCmd.AddPet<GeneralPaladin>(player);
                var model = (GeneralPaladin)paladin.Monster!;
                await model.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
                var hp = enemy.CurrentHp; var hp2 = other.CurrentHp;
                await model.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
                Check(enemy.CurrentHp == hp - 4 - bonus && other.CurrentHp == hp2 - 4 - bonus, "Each Holy Strike target triggers Moon Blade once without recursion");
            }
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                await PowerCmd.Apply<GeneralMoonBladePower>(context, player.Creature, 2, null, null);
                var soldier = await PlayerCmd.AddPet<GeneralMilitia>(player);
                await PowerCmd.Apply<ThornsPower>(context, enemy, 3, null, null);
                await GeneralSoldierCmd.Attack(context, soldier, enemy);
                Check(soldier.IsDead && enemy.CurrentHp == 97, $"Already dealt damage triggers Moon Blade when retaliation kills soldier: enemy={enemy.CurrentHp}, dead={soldier.IsDead}, petOwner={soldier.PetOwner?.NetId}, combat={soldier.CombatState==state}");
            }
            foreach (var magic in new[] { false, true })
            foreach (var nivus in new[] { false, true })
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                enemy.SetMaxHpInternal(1000); enemy.SetCurrentHpInternal(1000);
                if (magic) await PowerCmd.Apply<GeneralMagicPower>(context, player.Creature, 1, null, null);
                if (nivus) await GeneralHeroCmd.Switch(context, player, GeneralHero.Nivus, null);
                var extra = (magic ? 8 : 0) + (nivus ? 6 : 0);
                var storm = state.CreateCard(ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().AllCards
                    .OfType<GeneralCard>().Single(c => c.DesignId == "GENERAL_DRAGON_BREATH"), player);
                for (var i = 0; i < 5; i++)
                    await CreatureCmd.Damage(context, enemy, 6, ValueProp.Move, player.Creature, storm, null);
                Check(enemy.CurrentHp == 1000 - 5 * (6 + extra), "Magic and Nivus stack once on every spell hit");
                await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
                var hp = enemy.CurrentHp;
                await player.Creature.GetPower<GeneralMageTowerPower>()!.Act(context);
                Check(enemy.CurrentHp == hp - 4 - extra, "Mage tower receives each additive bonus once");
                hp = enemy.CurrentHp;
                await PowerCmd.Apply<GeneralBurnPower>(context, enemy, 4, player.Creature, null);
                await enemy.GetPower<GeneralBurnPower>()!.AfterSideTurnStart(CombatSide.Enemy, [enemy], state);
                Check(enemy.CurrentHp == hp - 4, "Spell and tower bonuses do not change Burn loss");
                var ownHp = player.Creature.CurrentHp;
                await CreatureCmd.Damage(context, player.Creature, 2, ValueProp.Unpowered | ValueProp.Unblockable, player.Creature, storm, null);
                Check(player.Creature.CurrentHp == ownHp - 2, "Spell bonus excludes self damage");
            }
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                await GeneralHeroCmd.Switch(context, player, GeneralHero.Alric, null);
                var hero = GeneralHeroCmd.Active(player)!;
                async Task Played(CardModel card) => await Hook.AfterCardPlayed(state, context,
                    new CardPlay { Card = card, Player = player, Target = enemy, ResultPile = PileType.Discard,
                        Resources = default, IsAutoPlay = false, PlayIndex = 0, PlayCount = 1 });
                for (var turn = 0; turn < 4; turn++)
                {
                    await hero.BeforeSideTurnStart(context, CombatSide.Player, [player.Creature], state);
                    await Played(state.CreateCard(ModelDb.Card<GeneralDefend>(), player));
                    await Played(state.CreateCard(ModelDb.Card<GeneralStrike>(), player));
                    Check(hero.ResidenceSummons == Math.Min(3, turn + 1), "Alric stops after three successful summons per residence");
                    await GeneralHeroCmd.Switch(context, player, GeneralHero.Alric, null);
                    Check(GeneralHeroCmd.Active(player) == hero && hero.ResidenceSummons == Math.Min(3, turn + 1), "Same hero replay never resets residence quota");
                }
                await GeneralHeroCmd.Switch(context, player, GeneralHero.Gerald, null);
                await GeneralHeroCmd.Switch(context, player, GeneralHero.Alric, null);
                hero = GeneralHeroCmd.Active(player)!;
                Check(hero.ResidenceSummons == 0, "Real leave/reentry resets residence quota");
                await hero.BeforeSideTurnStart(context, CombatSide.Player, [player.Creature], state);
                await Played(state.CreateCard(ModelDb.Card<GeneralStrike>(), player));
                await Played(state.CreateCard(ModelDb.Card<GeneralDefend>(), player));
                Check(hero.ResidenceSummons == 1, "New residence can summon again");
            }
            {
                var (state, player, _) = SpellCombatChecks.MakeCombat();
                var storm = (GeneralActionCard)state.CreateCard(ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().AllCards
                    .OfType<GeneralCard>().Single(c => c.DesignId == "GENERAL_DRAGON_BREATH"), player);
                Check(storm.CooldownTurns == 4 && storm.EnergyCost.GetWithModifiers(CostModifiers.All) == 3
                    && storm.Keywords.Contains(GeneralSpellKeywords.Cooldown4), "Perfect Storm costs three and displays cooldown four");
                await storm.AfterCardPlayed(context, new CardPlay { Card = storm, Player = player, Target = null, ResultPile = GeneralCooldownPile.Cooldown,
                    Resources = default, IsAutoPlay = false, PlayIndex = 0, PlayCount = 1 });
                await CardPileCmd.Add(storm, GeneralCooldownPile.Cooldown);
                for (var i = 1; i <= 4; i++)
                {
                    await Hook.BeforeHandDraw(state, player, context);
                    Check(storm.RemainingCooldown == 4 - i && storm.Pile?.Type == (i == 4 ? PileType.Draw : GeneralCooldownPile.Cooldown), "Four real owner draw hooks return same spell only on fourth turn");
                }
                storm.UpgradeInternal(); storm.FinalizeUpgradeInternal();
                Check(storm.EnergyCost.GetWithModifiers(CostModifiers.All) == 3 && storm.CooldownTurns == 4, "Upgraded Perfect Storm retains three cost/four cooldown");
            }
            return count;
        }
        finally { MegaCrit.Sts2.Core.Context.LocalContext.NetId = previous; SpellCombatChecks.SetTurnState(null); }
        void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); count++; }
    }
}

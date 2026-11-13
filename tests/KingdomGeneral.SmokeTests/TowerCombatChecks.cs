using System.Reflection;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;

internal static class TowerCombatChecks
{
    public static async Task<int> Run()
    {
        int cases = 0;
        var context = new ThrowingPlayerChoiceContext();
        var (state, player, enemy) = SpellCombatChecks.MakeCombat();
        var build = (GeneralEstablishLine)state.CreateCard(ModelDb.Card<GeneralEstablishLine>(), player);
        player.PlayerCombatState!.PlayPile.AddInternal(build);
        var initialChoices = GeneralTowerCmd.Choices(player);
        Check(initialChoices.Count == 4 && initialChoices[0].Card.Title == "箭塔 I"
            && initialChoices[0].Card.GetDescriptionForPile(PileType.None).Contains("2点伤害")
            && !initialChoices[0].Card.GetDescriptionForPile(PileType.None).Contains("抽"), "Choice cards show tower-specific effects without unrelated scaffold rewards");
        using (MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new Selector(typeof(GeneralBuildBarracks))))
            await Cast(build);
        Check(player.Creature.Block == 4, "Actual construction grants four block");
        Check(player.Creature.GetPowerAmount<GeneralBarracksTowerPower>() == 1, "Actual four-option selector builds requested I barracks");
        Check(GeneralSoldierCmd.Active(player).Single().MaxHp == 3, "Build 0 to I immediately creates independent militia");
        Check(GeneralSoldierCmd.Active(player).Single().Monster is GeneralMilitia, "I barracks summons correct species");
        Check(GeneralSoldierCmd.Active(player).Single().Monster!.Title.GetFormattedText() == "民兵", "Actual BaseLib localization names soldier");
        var barracks = player.Creature.GetPower<GeneralBarracksTowerPower>()!;
        await barracks.BeforeHandDraw(player, context, state);
        Check(barracks.RecruitmentProgress == 1 && GeneralSoldierCmd.Active(player).Count == 1, "First next turn waits without auto recruitment");
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Barracks, build);
        Check(barracks.Level == 2 && barracks.RecruitmentProgress == 1 && GeneralSoldierCmd.Active(player).Last().MaxHp == 4, "II upgrade immediately summons footman and preserves progress");
        await barracks.BeforeHandDraw(player, context, state);
        Check(barracks.RecruitmentProgress == 2 && GeneralSoldierCmd.Active(player).Count == 2, "Second start still waits");
        await barracks.BeforeHandDraw(player, context, state);
        Check(barracks.RecruitmentProgress == 0 && GeneralSoldierCmd.Active(player).Count == 3, "Third start automatically fills third soldier");
        var oldest = GeneralSoldierCmd.Active(player)[0];
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Barracks, build);
        Check(barracks.Level == 3 && GeneralSoldierCmd.Active(player).Count == 3
            && GeneralSoldierCmd.Active(player).Last().Monster is GeneralKnight, "III upgrade replaces oldest at capacity");
        Check(oldest.IsAlive && !state.ContainsCreature(oldest) && !player.PlayerCombatState.Pets.Contains(oldest), "Retreat is not death and detaches collection/creature");
        var soldiers = GeneralSoldierCmd.Active(player).ToArray();
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Barracks, build);
        Check(barracks.Level == 3 && GeneralSoldierCmd.Active(player).SequenceEqual(soldiers), "Full-level construction does not recruit");
        Check(!GeneralTowerCmd.Choices(player).Any(o => o.Kind == GeneralTowerKind.Barracks), "Full tower omitted from selection");
        await CreatureCmd.Damage(context, player.Creature, 7, ValueProp.Move, enemy, null, null);
        Check(player.Creature.CurrentHp == 75 && player.Creature.Block == 0 && soldiers[0].CurrentHp == 1, "General block first, then earliest living soldier takes remaining attack");
        Check(soldiers[1].CurrentHp == 4 && soldiers[2].CurrentHp == 5, "Other soldiers do not share first attack");
        await CreatureCmd.Damage(context, player.Creature, 9, ValueProp.Move, enemy, null, null);
        Check(soldiers[0].IsDead && player.Creature.CurrentHp == 67 && soldiers[1].CurrentHp == 4, "Soldier death overkill goes to general without a second redirect");
        await CreatureCmd.Damage(context, player.Creature, 2, ValueProp.Move, enemy, null, null);
        Check(soldiers[1].CurrentHp == 2 && player.Creature.CurrentHp == 67, "Next hit finds next earliest living soldier");
        await CreatureCmd.Damage(context, player.Creature, 2, ValueProp.Unpowered | ValueProp.Unblockable, enemy, null, null);
        Check(player.Creature.CurrentHp == 65 && soldiers[1].CurrentHp == 2, "HP loss bypasses soldiers");
        await PowerCmd.Apply<StrengthPower>(context, player.Creature, 50, null, null);
        await PowerCmd.Apply<WeakPower>(context, player.Creature, 3, null, null);
        await PowerCmd.Apply<WeakPower>(context, soldiers[1], 3, null, null);
        await PowerCmd.Apply<VulnerablePower>(context, enemy, 3, null, null);
        enemy.GainBlockInternal(1);
        var hp = enemy.CurrentHp;
        await GeneralSoldierCmd.Attack(context, soldiers[1], enemy);
        Check(enemy.CurrentHp == hp - 2 && enemy.Block == 0, "Footman two damage accepts Vulnerable, ignores owner Strength/Weak and own Weak, blocked normally");
        hp = enemy.CurrentHp;
        await ((GeneralSoldier)soldiers[2].Monster!).BeforeSideTurnEnd(context, CombatSide.Enemy, new[] { player.Creature });
        Check(enemy.CurrentHp == hp, "Soldier does not attack on enemy end");
        await ((GeneralSoldier)soldiers[2].Monster!).BeforeSideTurnEnd(context, CombatSide.Player, new[] { player.Creature });
        Check(enemy.CurrentHp == hp - 4, "Living knight attacks on owner's end, target Vulnerable multiplies three to four");
        player.PlayerCombatState.AfterCombatEnd();
        Check(player.PlayerCombatState.Pets.Count == 0, "Native combat cleanup clears pet collection");

        (state, player, enemy) = SpellCombatChecks.MakeCombat();
        enemy.SetMaxHpInternal(1000); enemy.SetCurrentHpInternal(1000);
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
        var archer = player.Creature.GetPower<GeneralArcherTowerPower>()!;
        var strike = state.CreateCard(ModelDb.Card<GeneralStrike>(), player);
        var rain = state.CreateCard(ModelDb.Card<GeneralRainOfFire>(), player);
        await PowerCmd.Apply<StrengthPower>(context, player.Creature, 10, null, null);
        await PowerCmd.Apply<WeakPower>(context, player.Creature, 3, null, null);
        await PowerCmd.Apply<VulnerablePower>(context, enemy, 3, null, null);
        for (var level = 1; level <= 3; level++)
        {
            var expected = new[] { 2, 3, 4 }[level - 1] * 3 / 2;
            hp = enemy.CurrentHp;
            await archer.AfterCardPlayed(context, Play(strike));
            Check(enemy.CurrentHp == hp - expected, "Archer level " + level + " accepts target Vulnerable, ignores owner Strength and Weak");
            hp = enemy.CurrentHp;
            await archer.AfterCardPlayed(context, Play(strike));
            Check(enemy.CurrentHp == hp - expected, "Every attack triggers, without once-per-turn cap");
            if (level < 3) await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
        }
        hp = enemy.CurrentHp;
        await archer.AfterCardPlayed(context, Play(rain));
        Check(enemy.CurrentHp == hp, "Archer excludes area attacks");
        enemy.GainBlockInternal(20);
        await archer.AfterCardPlayed(context, Play(strike));
        Check(enemy.CurrentHp == hp && enemy.Block == 14, "Vulnerable arrow damage ignores Strength and still respects block");

        (state, player, enemy) = SpellCombatChecks.MakeCombat();
        rain = state.CreateCard(ModelDb.Card<GeneralRainOfFire>(), player);
        strike = state.CreateCard(ModelDb.Card<GeneralStrike>(), player);
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Artillery, null);
        for (int level = 1; level <= 3; level++)
        {
            hp = enemy.CurrentHp;
            enemy.GainBlockInternal(20);
            var block = enemy.Block;
            await CreatureCmd.Damage(context, enemy, 2, ValueProp.Move, player.Creature, rain, Play(rain));
            Check(enemy.CurrentHp == hp - (2 + level * 4) && enemy.Block == block, "Artillery tier bonus and penetration preserve block, level " + level);
            if (level < 3) await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Artillery, null);
        }
        hp = enemy.CurrentHp;
        var oldBlock = enemy.Block;
        await CreatureCmd.Damage(context, enemy, 2, ValueProp.Move, player.Creature, strike, Play(strike));
        Check(enemy.CurrentHp == hp && enemy.Block == oldBlock - 2, "Artillery leaves single-target attack unchanged");
        await PowerCmd.Apply<StrengthPower>(context, player.Creature, 2, null, null);
        await PowerCmd.Apply<WeakPower>(context, player.Creature, 3, null, null);
        await PowerCmd.Apply<VulnerablePower>(context, enemy, 3, null, null);
        hp = enemy.CurrentHp;
        await CreatureCmd.Damage(context, enemy, 1, ValueProp.Move, player.Creature, rain, Play(rain));
        Check(enemy.CurrentHp == hp - 16, "AoE still applies native Strength/Weak/Vulnerable after additive bonus (15*.75*1.5 floors 16)");
        hp = enemy.CurrentHp;
        await CreatureCmd.Damage(context, enemy, 4, ValueProp.Unpowered | ValueProp.Unblockable, player.Creature, rain, null);
        Check(enemy.CurrentHp == hp - 4, "Artillery excludes secondary HP loss even with AoE source");

        (state, player, enemy) = SpellCombatChecks.MakeCombat();
        CombatManager.Instance.History.Clear();
        var defend = state.CreateCard(ModelDb.Card<GeneralDefend>(), player);
        build = (GeneralEstablishLine)state.CreateCard(ModelDb.Card<GeneralEstablishLine>(), player);
        CombatManager.Instance.History.CardPlayFinished(state, Play(defend));
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
        var mage = player.Creature.GetPower<GeneralMageTowerPower>()!;
        enemy.GainBlockInternal(20);
        CombatManager.Instance.History.CardPlayFinished(state, Play(build));
        await mage.AfterCardPlayed(context, Play(build));
        Check(enemy.CurrentHp == 96 && enemy.Block == 20 && enemy.GetPowerAmount<DexterityPower>() == -1,
            "Second skill including pre-build history deals piercing four and -1 Dexterity");
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
        CombatManager.Instance.History.CardPlayFinished(state, Play(defend));
        await mage.AfterCardPlayed(context, Play(defend));
        Check(enemy.CurrentHp == 96 && mage.Level == 2, "Third skill and upgrade do not refresh Mage trigger");
        for (var level = 2; level <= 3; level++)
        {
            player.PlayerCombatState!.IncrementTurnNumber();
            await mage.BeforeHandDraw(player, context, state);
            CombatManager.Instance.History.CardPlayFinished(state, Play(defend));
            await mage.AfterCardPlayed(context, Play(defend));
            hp = enemy.CurrentHp;
            CombatManager.Instance.History.CardPlayFinished(state, Play(build));
            await mage.AfterCardPlayed(context, Play(build));
            Check(enemy.CurrentHp == hp - (level == 2 ? 6 : 8), "Mage next-turn tier " + level + " damage");
            if (level == 2) await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
        }
        Check(enemy.GetPowerAmount<DexterityPower>() == -3 && enemy.Block == 20, "Dexterity reductions stack without consuming block");
        foreach (var kind in Enum.GetValues<GeneralTowerKind>())
            while ((GeneralTowerCmd.Get(player, kind)?.Level ?? 0) < 3)
                await GeneralTowerCmd.Build(context, player, kind, null);
        Check(GeneralTowerCmd.Choices(player).Count == 0, "All III towers remove choice window");
        var previousBlock = player.Creature.Block;
        await Cast(build);
        Check(player.Creature.Block == previousBlock + 4, "All towers capped: construction still grants four block");
        build.UpgradeInternal(); build.FinalizeUpgradeInternal();
        Check(build.EnergyCost.GetWithModifiers(CostModifiers.All) == 0 && build.DynamicVars.Block.BaseValue == 4, "Construction upgrade only lowers energy, block remains four");
        SpellCombatChecks.SetTurnState(null);
        return cases;

        void Check(bool passed, string message) { if (!passed) throw new InvalidOperationException(message); cases++; }
        async Task Cast(GeneralEstablishLine construction) => await (Task)typeof(GeneralEstablishLine)
            .GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(construction, [context, Play(construction)])!;
    }
    private static CardPlay Play(CardModel card) => new()
    {
        Card = card, Player = card.Owner, Target = null, Resources = default, IsAutoPlay = false,
        ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1
    };
    private sealed class Selector(Type selectedType) : ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect) =>
            Task.FromResult<IEnumerable<CardModel>>([options.Single(card => card.GetType() == selectedType)]);
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options,
            IReadOnlyList<CardRewardAlternative> alternatives) => throw new NotSupportedException();
    }
}

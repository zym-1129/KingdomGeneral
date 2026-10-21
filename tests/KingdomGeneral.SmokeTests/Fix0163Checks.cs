using System.Reflection;
using MegaCrit.Sts2.Core.Combat;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Hooks;

internal static class Fix0163Checks
{
    public static async Task<int> Run()
    {
        var count = 0;
        var context = new ThrowingPlayerChoiceContext();
        void Check(bool ok, string why)
        { if (!ok) throw new InvalidOperationException("0.16.3: " + why); count++; }
        // Equalize the two cards' block bases only in this differential fixture.
        // Production Legion Soldiers retains immediate 10/14 and delayed 6/8.
        async Task<(int Locked, int Later, decimal Block)> RunCard(bool vanilla, bool upgrade, int scenario)
        {
            var (state, player, _) = SpellCombatChecks.MakeCombat();
            var creature = player.Creature;
            if (scenario == 1) await PowerCmd.Apply<FrailPower>(context, creature, 2, null, null);
            if (scenario == 2) await PowerCmd.Apply<DexterityPower>(context, creature, 2, null, null);
            if (scenario == 3) await PowerCmd.Apply<ShadowmeldPower>(context, creature, 1, null, null);
            if (scenario == 4) await PowerCmd.Apply<UnmovablePower>(context, creature, 1, null, null);
            CardModel card = vanilla ? state.CreateCard(ModelDb.Card<DodgeAndRoll>(), player)
                : state.CreateCard(ModelDb.Card<GeneralSupplyLine>(), player);
            if (upgrade) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
            card.DynamicVars.Block.UpgradeValueBy(vanilla ? 2 : -(upgrade ? 6 : 4));
            await CardPileCmd.Add(card, PileType.Play);
            var play = new CardPlay { Card = card, Player = player, Target = null, Resources = default,
                PlayCount = 1, PlayIndex = 0, ResultPile = PileType.Discard, IsAutoPlay = false };
            await Hook.BeforeCardPlayed(state, play);
            await (Task)card.GetType().GetMethod("OnPlay", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(card, [context, play])!;
            CombatManager.Instance.History.CardPlayFinished(state, play);
            PowerModel power = vanilla ? creature.GetPower<BlockNextTurnPower>()!
                : creature.GetPower<GeneralNextTurnBlockPower>()!;
            var locked = power.DisplayAmount;
            if (scenario == 0) await PowerCmd.Apply<FrailPower>(context, creature, 2, null, null);
            if (scenario == 1) await PowerCmd.Remove(creature.GetPower<FrailPower>()!);
            if (scenario == 2) await PowerCmd.Remove(creature.GetPower<DexterityPower>()!);
            if (scenario == 3) await PowerCmd.Remove(creature.GetPower<ShadowmeldPower>()!);
            if (scenario == 4) await PowerCmd.Remove(creature.GetPower<UnmovablePower>()!);
            var later = power.DisplayAmount;
            creature.LoseBlockInternal(creature.Block);
            // Native delayed block resolves after the turn's block clear.
            await power.AfterBlockCleared(creature);
            return (locked, later, creature.Block);
        }
        foreach (var upgrade in new[] { false, true })
        foreach (var scenario in Enumerable.Range(0, 5))
        {
            var native = await RunCard(true, upgrade, scenario);
            var general = await RunCard(false, upgrade, scenario);
            Check(general.Locked == native.Locked, "play-time snapshot matches Dodge and Roll");
            Check(general.Later == general.Locked, "later buffs/debuffs cannot change the locked amount");
            Check(general.Block == native.Block, "block-clear payout matches Dodge and Roll without recalculation");
        }
        return count;
    }
}

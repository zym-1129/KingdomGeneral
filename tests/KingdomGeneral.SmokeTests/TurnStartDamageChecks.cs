using System.Reflection;
using KingdomGeneral.Encounters;
using KingdomGeneral.Monsters;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Entities.Players;

internal static class TurnStartDamageChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        var previousNetId = LocalContext.NetId;
        try
        {
            foreach (var (burnCount, curseCount, survivorCount) in new[]
                { (1, 0, 2), (0, 1, 2), (2, 0, 1), (1, 1, 1), (1, 0, 0), (0, 1, 0) })
            {
                var (state, player, _) = Fixture();
                var victims = new List<Creature>();
                for (var i = 0; i < burnCount + curseCount; i++)
                {
                    var victim = SpellCombatChecks.AddEnemy(state, 1);
                    victim.GainBlockInternal(50); victims.Add(victim);
                    if (i < burnCount) await PowerCmd.Apply<GeneralBurnPower>(Context(), victim, 2, player.Creature, null);
                    else await PowerCmd.Apply<GeneralCursePower>(Context(), victim, 1, player.Creature, null);
                }
                for (var i = 0; i < survivorCount; i++) await CreatureCmd.Add<GeneralOverseer>(state);
                await Start(state, CombatSide.Enemy);
                Check(victims.All(v => v.IsDead && !state.ContainsCreature(v)), "Every lethal Burn/curse target dies before any enemy acts.");
                await Act(state);
                Check(player.Creature.CurrentHp == 75 - 16 * survivorCount, "All surviving enemies act after turn-start deaths; none act if the last enemy dies.");
            }

            // Verify multi-target nonlethal ticks, full two-turn Burn, and no early/double tick.
            {
                var (state, player, _) = Fixture();
                await CreatureCmd.Add<GeneralOverseer>(state);
                await CreatureCmd.Add<GeneralOverseer>(state);
                foreach (var enemy in state.Enemies)
                {
                    enemy.GainBlockInternal(50);
                    await PowerCmd.Apply<GeneralBurnPower>(Context(), enemy, 3, player.Creature, null);
                }
                await Start(state, CombatSide.Enemy);
                Check(state.Enemies.All(e => e.CurrentHp == 157 && e.Block == 0 && e.GetPower<GeneralBurnPower>()!.RemainingTurns == 1),
                    "Nonlethal multi-target Burn ticks once after native block cleanup.");
                await Hook.AfterSideTurnEnd(state, CombatSide.Enemy, state.Enemies.ToList());
                Check(state.Enemies.All(e => e.CurrentHp == 157), "Enemy turn-end does not also tick Burn.");
                await Start(state, CombatSide.Enemy);
                Check(state.Enemies.All(e => e.CurrentHp == 154 && e.GetPower<GeneralBurnPower>() is null),
                    "Second enemy start ticks once and removes every Burn power.");
            }

            // Exercise native EndEnemyTurnInternal, not only the Bleed power callback.
            foreach (var lethal in new[] { true, false })
            {
                var (state, player, turn) = Fixture();
                var victim = SpellCombatChecks.AddEnemy(state, lethal ? 1 : 30);
                await PowerCmd.Apply<GeneralBleedPower>(Context(), victim, 10, player.Creature, null);
                await CreatureCmd.Add<GeneralOverseer>(state);
                await CreatureCmd.Add<GeneralOverseer>(state);
                state.CurrentSide = CombatSide.Enemy;
                await (Task)typeof(CombatManager).GetMethod("EndEnemyTurnInternal", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .Invoke(CombatManager.Instance, [turn])!;
                Check(lethal ? victim.IsDead && !state.ContainsCreature(victim) && victim.GetPower<VulnerablePower>() is null
                    : victim.CurrentHp == 20 && victim.GetPowerAmount<GeneralBleedPower>() == 10 && victim.GetPowerAmount<VulnerablePower>() == 1,
                    "Native Bleed end-phase kills cleanly or grants next-turn Vulnerable without stack decay.");
                await Start(state, CombatSide.Player);
                Check(player.Creature.CurrentHp == 75, "Player turn initialization continues after Bleed death.");
                await Start(state, CombatSide.Enemy);
                foreach (var enemy in state.Enemies.Where(e => e.Monster is GeneralOverseer)) await enemy.TakeTurn();
                Check(player.Creature.CurrentHp == 43, "Both other enemies act on the next enemy turn after Bleed resolution.");
                if (!lethal) Check(victim.CurrentHp == 20, "Bleed remains turn-end-only.");
            }
            return cases;
        }
        finally
        {
            LocalContext.NetId = previousNetId;
            SpellCombatChecks.SetTurnState(null);
        }

        void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); cases++; }
    }

    private static ThrowingPlayerChoiceContext Context() => new();
    private static (CombatState, Player, object) Fixture()
    {
        var player = SpellCombatChecks.MakePlayer(180);
        var run = GeneralEventChecks.MakeRun(player);
        var state = new CombatState((GeneralOverseerEncounter)ModelDb.Encounter<GeneralOverseerEncounter>().ToMutable(), run);
        state.AddPlayer(player); player.ResetCombatState();
        var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState", true)!;
        var turn = Activator.CreateInstance(turnType, [state])!;
        turnType.GetProperty("IsInProgress")!.SetValue(turn, true);
        turnType.GetProperty("IsStarting")!.SetValue(turn, false);
        SpellCombatChecks.SetTurnState(turn);
        LocalContext.NetId = player.NetId;
        return (state, player, turn);
    }
    private static async Task Start(CombatState state, CombatSide side)
    {
        state.CurrentSide = side;
        foreach (var enemy in state.Enemies) enemy.Monster!.OnSideSwitch();
        // Exact native StartTurn initialization order, omitting only banners/waits/network UI.
        var participants = state.CreaturesOnCurrentSide.ToList();
        foreach (var creature in participants) creature.BeforeTurnStart(side);
        await Hook.BeforeSideTurnStart(state, side, participants);
        foreach (var creature in participants) await creature.AfterTurnStart(side);
        foreach (var creature in participants) await Hook.AfterBlockCleared(state, creature);
        await Hook.AfterSideTurnStart(state, side, participants);
    }
    private static async Task Act(CombatState state)
    {
        foreach (var enemy in state.Enemies.ToList())
            if (state.ContainsCreature(enemy)) await enemy.TakeTurn();
    }
}

using System.Reflection;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

// Exercise the real BranchingPlayerChoiceContext (not PushSelector, which skips
// SignalPlayerChoiceBegun altogether). Only the network scheduler/UI are stubbed.
internal static class ArchitectChoiceChecks
{
    private static readonly List<(ulong? Queue, ulong Chooser)> Choices = [];
    private static TaskCompletionSource? Gate;
    private static readonly List<Task> Pending = [];
    private static bool Assign(Task task, ref Task __result)
    { Pending.Add(task); __result = Task.CompletedTask; return false; }
    private static bool HookBegin(HookPlayerChoiceContext __instance, Player chooser, ref Task __result)
    { Choices.Add((__instance.OwnerId, chooser.NetId)); __result = Task.CompletedTask; return false; }
    private static bool HookEnd(ref Task __result) { __result = Task.CompletedTask; return false; }
    private static bool Select(PlayerChoiceContext context, IReadOnlyList<CardModel> cardsIn,
        Player player, ref Task<IEnumerable<CardModel>> __result)
    { __result = Choose(context, cardsIn, player); return false; }
    private static async Task<IEnumerable<CardModel>> Choose(PlayerChoiceContext context, IReadOnlyList<CardModel> cards, Player player)
    {
        await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.None);
        if (player.NetId == 2 && Gate is not null) await Gate.Task;
        await context.SignalPlayerChoiceEnded();
        return [cards[0]];
    }
    private sealed class OwnedContext(ulong owner) : PlayerChoiceContext
    {
        public override ulong? OwnerId => owner;
        public override GameActionType? GameActionType => MegaCrit.Sts2.Core.Entities.Multiplayer.GameActionType.Combat;
        public override Task SignalPlayerChoiceBegun(Player chooser, PlayerChoiceOptions options)
        { Choices.Add((OwnerId, chooser.NetId)); return Task.CompletedTask; }
        public override Task SignalPlayerChoiceEnded() => Task.CompletedTask;
    }
    public static async Task<int> Run()
    {
        var harmony = new Harmony("KingdomGeneral.Test.ArchitectChoice");
        var previous = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        try
        {
            harmony.Patch(AccessTools.Method(typeof(CardSelectCmd), nameof(CardSelectCmd.FromSimpleGrid)),
                prefix: new HarmonyMethod(typeof(ArchitectChoiceChecks), nameof(Select)));
            harmony.Patch(AccessTools.Method(typeof(HookPlayerChoiceContext), nameof(HookPlayerChoiceContext.SignalPlayerChoiceBegun)),
                prefix: new HarmonyMethod(typeof(ArchitectChoiceChecks), nameof(HookBegin)));
            harmony.Patch(AccessTools.Method(typeof(HookPlayerChoiceContext), nameof(HookPlayerChoiceContext.SignalPlayerChoiceEnded)),
                prefix: new HarmonyMethod(typeof(ArchitectChoiceChecks), nameof(HookEnd)));
            harmony.Patch(AccessTools.Method(typeof(HookPlayerChoiceContext), nameof(HookPlayerChoiceContext.AssignTaskAndWaitForPauseOrCompletion)),
                prefix: new HarmonyMethod(typeof(ArchitectChoiceChecks), nameof(Assign)));
            var checks = 0;
            foreach (var delayed in new[] { false, true })
            foreach (var local in new ulong[] { 1, 2, 3, 4 })
            {
                var (state, caster, _) = SpellCombatChecks.MakeCombat();
                var players = new List<Player> { caster };
                foreach (var id in new ulong[] { 2, 3, 4 })
                { var p = SpellCombatChecks.MakePlayer(id); state.AddPlayer(p); p.ResetCombatState(); players.Add(p); }
                MegaCrit.Sts2.Core.Context.LocalContext.NetId = local;
                Choices.Clear(); Pending.Clear(); Gate = delayed ? new TaskCompletionSource() : null;
                var card = state.CreateCard(ModelDb.Card<GeneralAllianceOath>(), caster);
                caster.PlayerCombatState!.PlayPile.AddInternal(card);
                var outer = new BranchingPlayerChoiceContext(card, local, new OwnedContext(caster.NetId));
                var play = new CardPlay { Card = card, Player = caster, Target = null, Resources = default, IsAutoPlay = false, PlayIndex = 0, PlayCount = 1, ResultPile = PileType.Discard };
                var task = (Task)typeof(GeneralMultiplayerCard).GetMethod("OnPlay", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(card, [outer, play])!;
                await outer.AssignTaskAndWaitForPauseOrCompletion(task);
                await task;
                if (delayed)
                {
                    // Simulate native OnPlayWrapper moving a power out of the combat
                    // pile while another player's independently scheduled choice waits.
                    caster.PlayerCombatState.PlayPile.RemoveInternal(card);
                    Gate!.SetResult();
                }
                await Task.WhenAll(Pending);
                if (Choices.Count != 4 || Choices.Any(c => c.Queue != c.Chooser))
                    throw new InvalidOperationException("Architect recipient choice used another player's action queue: " + string.Join(",", Choices));
                if (players.Any(p => GeneralTowerCmd.Get(p, GeneralTowerKind.Archers)?.Level != 1 || !p.Creature.HasPower<GeneralArchitectPower>()))
                    throw new InvalidOperationException("Architect did not complete each recipient's tower and buff.");
                checks += 2;
            }
            return checks;
        }
        finally { Gate = null; Pending.Clear(); harmony.UnpatchAll(harmony.Id); MegaCrit.Sts2.Core.Context.LocalContext.NetId = previous; }
    }
}

using System.Reflection;
using System.Text.Json;
using KingdomGeneral.Encounters;
using KingdomGeneral.Events;
using KingdomGeneral.Monsters;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Models.Dread.Dominions;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

internal static class DreadEventChecks
{
    public static async Task<int> Run()
    {
        var count = 0; var rows = new List<object>();
        void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException("Dread events: " + why); count++; }
        var events = new GeneralEvent[] { ModelDb.Event<GeneralUmbraSeal>(), ModelDb.Event<GeneralOverseerBattle>() };
        foreach (var act in new[] { 0, 1, 2 })
        {
            var player = SpellCombatChecks.MakePlayer(440);
            var run = GeneralEventChecks.MakeRunForMode(GameMode.Dread, player); run.CurrentActIndex = act;
            Check(run.GameMode == GameMode.Dread && run.RunModels.OfType<DreadRunModel>().Count() == 1, "Native Dread run setup");
            Check(events[0].IsAllowed(run) == (act >= 1), "Umbra remains act II/III only in Dread");
            Check(events[1].IsAllowed(run) == (act == 0), "Overseer remains act I only in Dread");
            foreach (var model in events)
            {
                var room = new EventRoom(model);
                Check(new EventRoom(room.ToSerializable()).CanonicalEvent.Id == model.Id, "Event room model resolves after serialization");
            }
        }
        var dominions = typeof(DominionModel).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(DominionModel)) && t.Namespace == typeof(KinDominion).Namespace)
            .Select(t => (DominionModel)typeof(ModelDb).GetMethods().Single(m => m.Name == "Dominion" && m.IsGenericMethodDefinition)
                .MakeGenericMethod(t).Invoke(null, null)!).ToArray();
        Check(dominions.Length == 12, "All current 12 native Boss dominions checked");
        foreach (var canonical in dominions)
        {
            var player = SpellCombatChecks.MakePlayer(441);
            var run = GeneralEventChecks.MakeRunForMode(GameMode.Dread, player);
            run.SetDominion(canonical);
            var original = run.Dominion!;
            var parent = new EventRoom(events[1]); run.PushRoom(parent);
            await Hook.BeforeRoomEntered(run, parent);
            await Hook.AfterRoomEntered(run, parent);
            Check(ReferenceEquals(run.Dominion, original), canonical.GetType().Name + " persists entering event");
            var encounter = ModelDb.Encounter<GeneralOverseerEncounter>().ToMutable();
            encounter.GenerateMonstersWithSlots(run);
            var room = new CombatRoom(encounter, run) { ParentEventId = events[1].Id };
            run.PushRoom(room);
            await Hook.BeforeRoomEntered(run, room);
            Check(ReferenceEquals(room.CombatState.Dominion, original) && ReferenceEquals(run.Dominion, original), "Event Monster room inherits, never clears Boss dominion");
            var state = room.CombatState; state.AddPlayer(player); player.ResetCombatState();
            var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState", true)!;
            var turn = Activator.CreateInstance(turnType, [state])!;
            turnType.GetProperty("IsInProgress")!.SetValue(turn, true);
            turnType.GetProperty("IsStarting")!.SetValue(turn, false);
            SpellCombatChecks.SetTurnState(turn);
            foreach (var (monster, slot) in encounter.MonstersWithSlots)
            {
                var creature = state.CreateCreature(monster, CombatSide.Enemy, slot); state.AddCreature(creature);
                await monster.AfterAddedToRoom();
            }
            await Hook.AfterRoomEntered(run, room);
            var enemies = state.Enemies.ToArray();
            Check(enemies.Length == 3 && enemies.Count(e => e.Monster is GeneralOverseer) == 1, "All event enemies load");
            var applied = original switch
            {
                AeonglassDominion => player.Creature.GetPowerAmount<AeonglassDominionPower>() == 1,
                InsatiableDominion => player.Creature.GetPowerAmount<InsatiableDominionPower>() == 1,
                KaiserCrabDominion => enemies.All(e => e.GetPowerAmount<PlatingPower>() == 7),
                LagavulinMatriarchDominion => player.Creature.GetPowerAmount<LagavulinMatriarchDominionPower>() == 1,
                QueenDominion => player.Creature.GetPowerAmount<YouAreMinePower>() == 3,
                KinDominion => player.Creature.GetPowerAmount<WeakPower>() == 2 && player.Creature.GetPowerAmount<FrailPower>() == 2,
                CeremonialBeastDominion => enemies.All(e => e.GetPowerAmount<RitualPower>() == 1),
                TestSubjectDominion => enemies.All(e => e.GetPowerAmount<StrengthPower>() == 3),
                VantomDominion => enemies.All(e => e.GetPowerAmount<SlipperyPower>() == 1),
                WaterfallGiantDominion => enemies.All(e => e.GetPowerAmount<ExplosivePower>() == 3),
                SoulFyshDominion or KnowledgeDemonDominion => true, // Their actual later hook is exercised below.
                _ => false
            };
            Check(applied, canonical.GetType().Name + " actual native room-entry effect");
            if (original is SoulFyshDominion)
            {
                await original.BeforeCombatStart();
                Check(player.PlayerCombatState!.DrawPile.Cards.OfType<Beckon>().Count() == 1, "SoulFysh adds Beckon to real draw pile");
                await original.BeforeCombatStart();
                Check(player.PlayerCombatState.DrawPile.Cards.OfType<Beckon>().Count() == 1, "SoulFysh start hook only once");
            }
            if (original is KnowledgeDemonDominion)
            {
                using var choose = MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new ChooseFirst());
                await original.BeforeHandDraw(player, new ThrowingPlayerChoiceContext(), state);
                Check(player.Creature.GetPowerAmount<SlothPower>() == 3, "Knowledge Demon native selection applies Sloth 3");
            }
            Check(ReferenceEquals(run.Dominion, original), "Dominion not replaced by event Boss");
            rows.Add(new { dominion = canonical.GetType().Name, enemyCount = enemies.Length, roomEntryApplied = applied, retained = true });
            SpellCombatChecks.SetTurnState(null);
        }
        File.WriteAllText(".work/dread-event-checks.json", JsonSerializer.Serialize(new { checks = count, dominions = rows, nativeRenderingTested = false }, new JsonSerializerOptions { WriteIndented = true }));
        return count;
    }
    private sealed class ChooseFirst : MegaCrit.Sts2.Core.TestSupport.ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect) => Task.FromResult(options.Take(1));
        public MegaCrit.Sts2.Core.TestSupport.CardRewardSelection GetSelectedCardReward(IReadOnlyList<MegaCrit.Sts2.Core.Entities.Cards.CardCreationResult> options,
            IReadOnlyList<MegaCrit.Sts2.Core.Entities.CardRewardAlternatives.CardRewardAlternative> alternatives) => throw new NotSupportedException();
    }
}

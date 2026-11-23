using System.Reflection;
using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Characters;
using KingdomGeneral.Encounters;
using KingdomGeneral.Events;
using KingdomGeneral.Monsters;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.ValueProps;

internal static class GeneralEventChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); cases++; }
        var models = new AbstractModel[] { ModelDb.Event<GeneralUmbraSeal>(), ModelDb.Event<GeneralOverseerBattle>(),
            ModelDb.Encounter<GeneralOverseerEncounter>(), ModelDb.Monster<GeneralOverseer>(),
            ModelDb.Monster<GeneralAcolyte>(), ModelDb.Monster<GeneralAcolyteTentacle>(), ModelDb.Character<General>() };
        typeof(CustomEventModel).Assembly.GetType("BaseLib.Patches.Localization.ModelLocPatch", true)!
            .GetMethod("AddModelLoc", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [models.ToDictionary(m => m.Id, m => m)]);
        foreach (var model in models)
            Check(model.Id.Entry.StartsWith("KINGDOMGENERAL-"), "All six new IDs use the actual runtime prefix.");
        var events = models.OfType<GeneralEvent>().ToArray();
        Check(events[0].Id.Entry == "KINGDOMGENERAL-GENERAL_UMBRA_SEAL", "Verified native console event ID for Umbra Seal.");
        Check(events[1].Id.Entry == "KINGDOMGENERAL-GENERAL_OVERSEER_BATTLE", "Verified native console event ID for Overseer battle.");
        Check(events.All(e => CustomContentDictionary.SharedCustomEvents.Contains(e)), "Both events register in BaseLib's native shared candidate catalog.");
        var canonicalEncounter = ModelDb.Encounter<GeneralOverseerEncounter>();
        var assetRoutes = new HarmonyLib.Harmony("KingdomGeneral.HeadlessEventAssetRoutes");
        AnimationRequests.Clear();
        assetRoutes.Patch(typeof(KingdomGeneral.Mechanics.GeneralEventMonsterAnimations).GetMethod("Begin")!,
            prefix: new HarmonyLib.HarmonyMethod(typeof(GeneralEventChecks), nameof(CaptureAnimation)));
        foreach (var name in new[] { "InitialPortraitPath", "VisualsPath" })
            assetRoutes.CreateClassProcessor(typeof(CustomEventModel).Assembly.GetType("BaseLib.Abstracts." + name, true)!).Patch();
        foreach (var e in events)
            Check((string)typeof(EventModel).GetProperty("InitialPortraitPath", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(e)!
                == e.CustomInitialPortraitPath, "Actual native portrait getter routes to the approved event illustration.");
        Check((string)typeof(EncounterModel).GetProperty("ScenePath", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(canonicalEncounter)!
            == "res://scenes/encounters/exoskeletons_weak.tscn",
            "Actual native encounter getter routes to the verified three-slot scene.");
        foreach (var m in models.OfType<GeneralEventMonster>())
            Check(m.CustomVisualPath is null && !m.AssetPaths.Any(p => p.Contains("creature_visuals/")),
                "Original raster event enemies omit nonexistent scene preloads.");
        Check(CustomContentDictionary.CustomEncounters.Contains(canonicalEncounter), "Event encounter registers for model discovery.");
        Check(!canonicalEncounter.IsValidForAct(ModelDb.Act<Overgrowth>()) && !canonicalEncounter.IsValidForAct(ModelDb.Act<Hive>())
            && !canonicalEncounter.IsValidForAct(ModelDb.Act<Glory>()), "Event enemies never enter ordinary monster/elite/Boss pools.");
        Check(!canonicalEncounter.ShouldGiveRewards && canonicalEncounter.RoomType == RoomType.Monster,
            "No normal combat reward or map Boss advancement.");
        foreach (var character in ModelDb.AllCharacters)
        foreach (var act in new[] { 0, 1, 2 })
        {
            var player = SpellCombatChecks.MakePlayer(80, character);
            var run = MakeRun(player); run.CurrentActIndex = act;
            Check(events[0].IsAllowed(run) == (character is General && act >= 1), "Seal eligibility by character and act.");
            Check(events[1].IsAllowed(run) == (character is General && act == 0), "Overseer eligibility by character and act.");
        }
        var p = SpellCombatChecks.MakePlayer(90);
        var runState = MakeRun(p); runState.CurrentActIndex = 1;
        runState.AppendToMapPointHistory(MapPointType.Unknown, RoomType.Event, events[0].Id);
        Check(!events[0].IsAllowed(runState), "Already visited seal is excluded across acts.");
        runState.CurrentActIndex = 0;
        runState.AppendToMapPointHistory(MapPointType.Unknown, RoomType.Event, events[1].Id);
        Check(!events[1].IsAllowed(runState), "Already visited battle is excluded in first act.");
        var teammate = SpellCombatChecks.MakePlayer(91);
        var multiplayer = MakeRun(SpellCombatChecks.MakePlayer(92), teammate); multiplayer.CurrentActIndex = 1;
        Check(events.All(e => !e.IsAllowed(multiplayer)), "Both events excluded from multiplayer.");

        SpellCombatChecks.SetTurnState(null);
        // Alternatives initialize controller StringNames and require native Godot.
        // Suppress that UI-only list in this isolated process; the native card
        // factory, rarity odds and serializable reward recipe stay unchanged.
        new HarmonyLib.Harmony("KingdomGeneral.HeadlessEventRewards").Patch(
            typeof(CardRewardAlternative).GetMethod("Generate")!,
            prefix: new HarmonyLib.HarmonyMethod(typeof(GeneralEventChecks), nameof(NoControllerAlternatives)));
        using var selector = MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new Selector());
        async Task<(GeneralUmbraSeal Event, Player Player)> Seal(int hp = 75, int max = 75)
        {
            var player = SpellCombatChecks.MakePlayer(100);
            var run = MakeRun(player);
            player.Creature.SetMaxHpInternal(max); player.Creature.SetCurrentHpInternal(hp);
            var card = run.CreateCard(ModelDb.Card<GeneralStrike>(), player);
            player.Deck.AddInternal(card);
            var e = (GeneralUmbraSeal)ModelDb.Event<GeneralUmbraSeal>().ToMutable();
            await e.BeginEvent(player, null, false);
            Check(e.CurrentOptions.Count == 3 && !e.Title.GetFormattedText().Contains("???"), "Native seal initial page and three localized options.");
            foreach (var option in e.CurrentOptions)
                Check(!option.Title.GetFormattedText().Contains("???") && !option.Description.GetFormattedText().Contains("???"), "Native localized option text.");
            return (e, player);
        }
        Selector.Cancel = true;
        var seal = await Seal();
        await seal.Event.CurrentOptions[0].Chosen();
        Check(!seal.Event.IsFinished && seal.Player.Creature.MaxHp == 75 && seal.Player.Deck.Cards.Count == 1,
            "Cancel removal restores options without payment or removal.");
        Selector.Cancel = false;
        await seal.Event.CurrentOptions[0].Chosen();
        Check(seal.Event.IsFinished && seal.Player.Creature.MaxHp == 69 && seal.Player.Creature.CurrentHp == 69
            && seal.Player.Deck.Cards.Count == 0, "Actual removal command and max-HP loss/clamp.");
        seal = await Seal(30); await seal.Event.CurrentOptions[0].Chosen();
        Check(seal.Player.Creature.MaxHp == 69 && seal.Player.Creature.CurrentHp == 30, "No additional current-HP payment below new maximum.");
        seal = await Seal(6, 6);
        Check(seal.Event.CurrentOptions[0].IsLocked, "Insufficient maximum HP disables seal.");
        seal = await Seal();
        seal.Player.Deck.Cards[0].RemoveFromCurrentPile();
        var options = (IReadOnlyList<MegaCrit.Sts2.Core.Events.EventOption>)typeof(GeneralUmbraSeal)
            .GetMethod("GenerateInitialOptions", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(seal.Event, null)!;
        Check(options[0].IsLocked, "Empty removable deck disables seal.");
        seal = await Seal(); await seal.Event.CurrentOptions[1].Chosen();
        Check(seal.Event.IsFinished && seal.Player.Deck.Cards.OfType<GeneralSoulImpact>().Single().IsUpgraded
            && seal.Player.Deck.Cards.OfType<Decay>().Count() == 1, "Actual shadow choice adds existing upgraded spell and native curse.");
        Check(seal.Player.Deck.Cards.OfType<GeneralSoulImpact>().Single().DynamicVars.Damage.BaseValue == 10,
            "Shadow reward uses the current upgraded Soul Impact ten damage per hit.");
        seal = await Seal(); await seal.Event.CurrentOptions[2].Chosen();
        Check(seal.Event.IsFinished && seal.Player.Creature.CurrentHp == 75 && seal.Player.Gold == 99 && seal.Player.Deck.Cards.Count == 1,
            "Leave seal has no hidden payment/reward.");

        async Task<(GeneralOverseerBattle Event, Player Player)> BattleEvent(int hp = 75)
        {
            var player = SpellCombatChecks.MakePlayer(110); var run = MakeRun(player);
            player.Creature.SetCurrentHpInternal(hp);
            var e = (GeneralOverseerBattle)ModelDb.Event<GeneralOverseerBattle>().ToMutable();
            await e.BeginEvent(player, new EventCombatSynchronizer(run, run), false);
            Check(e.IsShared && e.CurrentOptions.Count == 3 && !e.Title.GetFormattedText().Contains("???"), "Native battle event initialization and localized page.");
            return (e, player);
        }
        var battleEvent = await BattleEvent(10);
        Check(battleEvent.Event.CurrentOptions[1].IsLocked, "10 HP cannot select nonfatal retreat payment.");
        battleEvent = await BattleEvent(11); await battleEvent.Event.CurrentOptions[1].Chosen();
        Check(battleEvent.Event.IsFinished && battleEvent.Player.Creature.CurrentHp == 1 && battleEvent.Player.Gold == 249,
            "Actual crystal choice loses 10 HP and grants 150 gold.");
        battleEvent = await BattleEvent(); await battleEvent.Event.CurrentOptions[2].Chosen();
        Check(battleEvent.Event.IsFinished && battleEvent.Player.Creature.CurrentHp == 75 && battleEvent.Player.Gold == 99,
            "Free retreat has no hidden consequences.");
        battleEvent = await BattleEvent();
        battleEvent.Player.RelicGrabBag.Populate(battleEvent.Player, new Rng(7));
        var rewards = (List<Reward>)typeof(GeneralOverseerBattle).GetMethod("CreateCombatRewards", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(battleEvent.Event, null)!;
        Check(rewards.Count == 4 && rewards.OfType<GoldReward>().Single().ToSerializable().GoldAmount == 100,
            "Exactly four reward rows: 100 gold, two relics, Boss card choice.");
        Check(rewards.OfType<RelicReward>().Select(r => r.Relic!.Id).Distinct().Count() == 2
            && rewards.OfType<RelicReward>().All(r => r.Relic!.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare),
            "Two different normal relics without Shop/starter/ancient items.");
        foreach (var reward in rewards)
        {
            var serialized = reward.ToSerializable();
            var restored = Reward.FromSerializable(serialized, battleEvent.Player);
            Check(restored.GetType() == reward.GetType(), "Native reward serialization round-trip: " + reward.GetType().Name);
            if (restored is CardReward cardReward)
            {
                Check(serialized.RarityOdds == CardRarityOddsType.BossEncounter && serialized.OptionCount == 3,
                    "Uses exact native Boss rarity recipe and three choices.");
                cardReward.Populate();
                Check(cardReward.Cards.Count() == 3 && cardReward.Cards.All(c => c.Rarity == CardRarity.Rare
                    && c.Pool == battleEvent.Player.Character.CardPool && c.MultiplayerConstraint != CardMultiplayerConstraint.MultiplayerOnly)
                    && cardReward.Cards.Select(c => c.Id).Distinct().Count() == 3 && cardReward.CanSkip,
                    "Actual native factory generates three distinct General solo rares with skip.");
            }
        }

        var playerCombat = SpellCombatChecks.MakePlayer(120); var combatRun = MakeRun(playerCombat);
        var encounter = (GeneralOverseerEncounter)canonicalEncounter.ToMutable();
        encounter.GenerateMonstersWithSlots(combatRun);
        Check(encounter.MonstersWithSlots.Select(m => m.Item2).SequenceEqual(encounter.Slots)
            && encounter.AllPossibleMonsters.Count() == 3, "All three enemies preload and use stable native scene slots.");
        var state = new CombatState(encounter, combatRun);
        state.AddPlayer(playerCombat); playerCombat.ResetCombatState();
        var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState", true)!;
        var turn = Activator.CreateInstance(turnType, [state])!;
        turnType.GetProperty("IsInProgress")!.SetValue(turn, true);
        turnType.GetProperty("IsStarting")!.SetValue(turn, false);
        SpellCombatChecks.SetTurnState(turn);
        foreach (var (monster, slot) in encounter.MonstersWithSlots) await CreatureCmd.Add(monster, state, CombatSide.Enemy, slot);
        var boss = state.Enemies.Single(c => c.Monster is GeneralOverseer);
        var guards = state.Enemies.Where(c => c.Monster is GeneralAcolyte).ToArray();
        Check(boss.CurrentHp == 160 && guards.All(g => g.CurrentHp == 18 && g.IsSecondaryEnemy), "Actual spawn HP and native MinionPower.");
        foreach (var enemy in state.Enemies) enemy.Monster!.OnSideSwitch();
        Check(boss.Monster!.NextMove.Intents.OfType<SingleAttackIntent>().Single().GetTotalDamage([playerCombat.Creature], boss) == 16,
            "Native gaze intent displays the actual strengthened damage.");
        Check(boss.GetPowerAmount<WeakPower>() == 0, "Unmodified gaze fixture has no Weak.");
        // AttackIntent applies combat modifiers only for the local player.
        var previousIntentNetId = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = playerCombat.NetId;
        await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), boss, 2, playerCombat.Creature, null);
        var weakGazeDamage = boss.Monster.NextMove.Intents.OfType<SingleAttackIntent>().Single().GetTotalDamage([playerCombat.Creature], boss);
        Check(weakGazeDamage == 12,
            $"Native Weak makes strengthened gaze display 12, coinciding with the old base damage; actual={weakGazeDamage}, Weak={boss.GetPowerAmount<WeakPower>()}.");
        await PowerCmd.Remove(boss.GetPower<WeakPower>()!);
        Check(boss.Monster.NextMove.Intents.OfType<SingleAttackIntent>().Single().GetTotalDamage([playerCombat.Creature], boss) == 16,
            "Removing Weak restores gaze preview to 16 without rebuilding its move.");
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = previousIntentNetId;
        await boss.TakeTurn();
        Check(playerCombat.Creature.CurrentHp == 59, "Actual gaze attack deals 16.");
        Check(AnimationRequests.Last() == "GeneralOverseer:attack", "Real gaze requests its original mark animation once.");
        boss.Monster!.RollMove([playerCombat.Creature]);
        var slamIntent = boss.Monster.NextMove.Intents.OfType<MultiAttackIntent>().Single();
        Check(slamIntent.GetTotalDamage([playerCombat.Creature], boss) == 16 && slamIntent.Repeats == 2,
            "Native slam intent displays eight damage twice.");
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = playerCombat.NetId;
        await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), boss, 2, playerCombat.Creature, null);
        Check(slamIntent.GetTotalDamage([playerCombat.Creature], boss) == 12 && slamIntent.Repeats == 2,
            "Native Weak makes strengthened slam display six twice, coinciding with the old base damage.");
        await PowerCmd.Remove(boss.GetPower<WeakPower>()!);
        Check(slamIntent.GetTotalDamage([playerCombat.Creature], boss) == 16 && boss.GetPowerAmount<WeakPower>() == 0,
            "Removing Weak restores slam preview to eight twice before the actual attack.");
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = previousIntentNetId;
        await boss.TakeTurn();
        Check(playerCombat.Creature.CurrentHp == 43, "Actual slam attacks twice for eight.");
        Check(AnimationRequests.Last() == "GeneralOverseer:slam", "Two native damage hits share one distinct original boss clip.");
        boss.Monster!.RollMove([playerCombat.Creature]);
        await boss.TakeTurn();
        Check(playerCombat.Creature.GetPowerAmount<WeakPower>() == 2 && state.Enemies.Count == 3,
            "Full guard slots: summon applies two Weak without adding a guard.");
        Check(AnimationRequests.Last() == "GeneralOverseer:summon", "Full slots still play original boss casting action.");
        Check(guards[0].Monster!.NextMove.Intents.OfType<SingleAttackIntent>().Single().GetTotalDamage([playerCombat.Creature], guards[0]) == 6,
            "Native acolyte intent displays the actual strengthened damage.");
        await guards[0].TakeTurn();
        Check(playerCombat.Creature.CurrentHp == 37, "Acolyte first move attacks for six.");
        Check(AnimationRequests.Last() == "GeneralAcolyte:attack", "Real acolyte uses original attack clip.");
        guards[0].Monster!.RollMove([playerCombat.Creature]);
        state.CurrentSide = CombatSide.Enemy;
        await guards[0].TakeTurn();
        var tentacle = state.Enemies.Single(c => c.Monster is GeneralAcolyteTentacle);
        Check(AnimationRequests.TakeLast(2).SequenceEqual(new[] { "GeneralAcolyte:sacrifice", "GeneralAcolyteTentacle:raise" }),
            "Actual replacement plays sacrifice then emergence without an extra attack.");
        Check(!state.ContainsCreature(guards[0]) && tentacle.SlotName == "second" && tentacle.CurrentHp == 18
            && state.Enemies.Count == 3, "Sacrifice replaces acolyte in its own guard slot without increasing count.");
        await tentacle.TakeTurn();
        Check(playerCombat.Creature.CurrentHp == 37 && tentacle.Monster!.SpawnedThisTurn,
            "New tentacle cannot attack in its spawning enemy turn.");
        tentacle.Monster!.OnSideSwitch(); tentacle.Monster!.RollMove([playerCombat.Creature]);
        Check(tentacle.Monster.NextMove.Intents.OfType<SingleAttackIntent>().Single().GetTotalDamage([playerCombat.Creature], tentacle) == 9,
            "Native tentacle intent displays the actual strengthened damage.");
        await tentacle.TakeTurn();
        Check(playerCombat.Creature.CurrentHp == 28, "Tentacle's next turn attacks for nine.");
        Check(AnimationRequests.Last() == "GeneralAcolyteTentacle:attack", "Real tentacle attacks with its own original body.");
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), guards[1], 18, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        Check(state.Enemies.Count == 2 && state.Enemies.Count(c => c.Monster is GeneralAcolyteTentacle) == 1,
            "Killing an acolyte before sacrifice does not create a tentacle.");
        boss.Monster!.RollMove([playerCombat.Creature]); // return to gaze
        boss.Monster!.RollMove([playerCombat.Creature]); // RollMove does not advance an unperformed move.
        await boss.Monster!.MoveStateMachine!.States.Values.OfType<MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState>()
            .Single(m => m.Id == "OTHERWORLDLY_SUMMON").PerformMove([playerCombat.Creature]);
        Check(state.Enemies.Count == 3 && state.Enemies.Single(c => c.Monster is GeneralAcolyte).SlotName == "third",
            "Summon fills only the empty guard slot.");
        Check(playerCombat.Creature.GetPowerAmount<WeakPower>() == 4,
            "A later summon adds another two Weak even when filling an empty slot.");
        var previousNetId = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        try
        {
            MegaCrit.Sts2.Core.Context.LocalContext.NetId = playerCombat.NetId;
            await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), boss, 160, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        }
        finally { MegaCrit.Sts2.Core.Context.LocalContext.NetId = previousNetId; }
        Check(encounter.WasDefeated && state.Enemies.Count == 0, $"Actual leader death kills remaining native minions and marks victory: defeated={encounter.WasDefeated}, enemies={state.Enemies.Count}, bossHp={boss.CurrentHp}.");
        var restoredEncounter = (GeneralOverseerEncounter)canonicalEncounter.ToMutable();
        restoredEncounter.LoadCustomState(encounter.SaveCustomState());
        Check(restoredEncounter.WasDefeated && !canonicalEncounter.WasDefeated, "Victory custom state restores without changing canonical model.");
        var defeatedEvent = await BattleEvent();
        await defeatedEvent.Event.Resume(new CombatRoom(new CombatState((GeneralOverseerEncounter)canonicalEncounter.ToMutable(), defeatedEvent.Player.RunState)));
        Check(!defeatedEvent.Event.IsFinished, "Leaving an unbeaten encounter grants no victory reward.");
        var rewardUi = new HarmonyLib.Harmony("KingdomGeneral.HeadlessEventHandoff");
        rewardUi.Patch(typeof(RewardsCmd).GetMethod("OfferCustom")!,
            prefix: new HarmonyLib.HarmonyMethod(typeof(GeneralEventChecks), nameof(CaptureRewardUi)));
        rewardUi.Patch(typeof(EventCombatSynchronizer).GetMethod("ReadyToEnterCombat")!,
            prefix: new HarmonyLib.HarmonyMethod(typeof(GeneralEventChecks), nameof(CaptureCombatUi)));
        var eventToFight = await BattleEvent();
        eventToFight.Player.RelicGrabBag.Populate(eventToFight.Player, new Rng(9));
        CombatHandoffs = 0; RewardOffers = 0; OfferedRewards = [];
        await eventToFight.Event.CurrentOptions[0].Chosen();
        Check(CombatHandoffs == 1 && CombatEncounter == canonicalEncounter && ResumeAfterCombat && OfferedRewards.Count == 4,
            "Actual event command passes the canonical encounter, four serializable rewards and resume=true to the native synchronizer.");
        typeof(GeneralOverseerBattle).GetMethod("Fight", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(eventToFight.Event, null);
        Check(CombatHandoffs == 1, "Repeated fight callback cannot pull more relics or enter combat twice.");
        var victory = (GeneralOverseerEncounter)canonicalEncounter.ToMutable(); victory.MarkDefeated();
        var room = new CombatRoom(new CombatState(victory, eventToFight.Player.RunState))
            { ParentEventId = eventToFight.Event.Id, ShouldResumeParentEventAfterCombat = true };
        foreach (var reward in OfferedRewards) room.AddExtraReward(eventToFight.Player, reward);
        room.MarkPreFinished();
        var savedRoom = room.ToSerializable();
        var loadedRoom = CombatRoom.FromSerializable(savedRoom, eventToFight.Player.RunState);
        Check(loadedRoom.ParentEventId == eventToFight.Event.Id && loadedRoom.ShouldResumeParentEventAfterCombat && loadedRoom.IsPreFinished
            && ((GeneralOverseerEncounter)loadedRoom.Encounter).WasDefeated && loadedRoom.ExtraRewards[eventToFight.Player].Count == 4,
            "Actual finished combat-room round-trip retains victory, parent event and all four rewards.");
        await eventToFight.Event.Resume(loadedRoom);
        Check(eventToFight.Event.IsFinished && RewardOffers == 1 && OfferedRewards.Count == 4,
            "Victory returns to the ending page and hands off exactly the stored native reward set.");
        await eventToFight.Event.Resume(loadedRoom);
        Check(RewardOffers == 1, "Repeated resume cannot offer the rewards twice.");
        var deadEvent = await BattleEvent(); deadEvent.Player.Creature.SetCurrentHpInternal(0);
        await deadEvent.Event.Resume(new CombatRoom(new CombatState(victory, deadEvent.Player.RunState)));
        Check(!deadEvent.Event.IsFinished && RewardOffers == 1, "Dead General never receives victory rewards.");
        rewardUi.UnpatchAll(rewardUi.Id);
        assetRoutes.UnpatchAll(assetRoutes.Id);
        SpellCombatChecks.SetTurnState(null);
        return cases;
    }

    internal static RunState MakeRun(params Player[] players)
        => MakeRunForMode(GameMode.Standard, players);
    internal static RunState MakeRunForMode(GameMode mode, params Player[] players)
    {
        foreach (var player in players) GeneralFeedbackChecks.InitializeUnlocks(player, true);
        var rng = new RunRngSet("GENERAL-EVENT-TEST");
        var ctor = typeof(RunState).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single(c => c.GetParameters().Length == 10);
        var run = (RunState)ctor.Invoke([players,
            new ActModel[] { ModelDb.Act<Overgrowth>().ToMutable(), ModelDb.Act<Hive>().ToMutable(), ModelDb.Act<Glory>().ToMutable() },
            Array.Empty<ModifierModel>(), mode, false, 0,
            rng, new MegaCrit.Sts2.Core.Odds.RunOddsSet(rng.UnknownMapPoint), new RelicGrabBag(), 0]);
        typeof(RunState).GetProperty("BadgeModels")!.SetValue(run, Array.Empty<BadgeModel>());
        var scaling = (MultiplayerScalingModel)ModelDb.RunModel<MultiplayerScalingModel>().MutableClone();
        scaling.OnRunCreated(run);
        var runModels = new List<RunModel> { scaling };
        if (mode == GameMode.Dread)
        {
            var dread = (RunModel)ModelDb.RunModel<MegaCrit.Sts2.Core.Models.Dread.DreadRunModel>().MutableClone();
            dread.OnRunCreated(run); runModels.Add(dread);
        }
        typeof(RunState).GetProperty("RunModels")!.SetValue(run, runModels.ToArray());
        foreach (var player in players)
        {
            typeof(Player).GetProperty("RunState")!.SetValue(player, run);
            player.InitializeSeed("GENERAL-EVENT-TEST");
        }
        return run;
    }
    private static bool NoControllerAlternatives(ref IReadOnlyList<CardRewardAlternative> __result)
    { __result = []; return false; }
    private static int CombatHandoffs;
    private static readonly List<string> AnimationRequests = [];
    private static void CaptureAnimation(Creature creature, string clip) =>
        AnimationRequests.Add(creature.Monster!.GetType().Name + ":" + clip);
    private static int RewardOffers;
    private static EncounterModel? CombatEncounter;
    private static bool ResumeAfterCombat;
    private static List<Reward> OfferedRewards = [];
    // Only suppress native scene/network presentation at the boundary. Event,
    // combat, reward serialization and factory logic above run unmodified.
    private static bool CaptureCombatUi(EncounterModel canonicalEncounter, Player player,
        IReadOnlyList<Reward> extraRewards, bool shouldResumeAfterCombat)
    {
        CombatHandoffs++; CombatEncounter = canonicalEncounter; ResumeAfterCombat = shouldResumeAfterCombat;
        OfferedRewards = extraRewards.ToList(); return false;
    }
    private static bool CaptureRewardUi(List<Reward> rewards, ref Task __result)
    { RewardOffers++; OfferedRewards = rewards; __result = Task.CompletedTask; return false; }
    private sealed class Selector : ICardSelector
    {
        public static bool Cancel;
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect) =>
            Task.FromResult(Cancel ? Enumerable.Empty<CardModel>() : options.Take(maxSelect));
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<CardRewardAlternative> alternatives) =>
            throw new NotSupportedException();
    }
}

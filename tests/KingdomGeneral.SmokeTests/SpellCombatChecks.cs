using System.Reflection;
using HarmonyLib;
using BaseLib.Patches.Content;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;

internal static class SpellCombatChecks
{
    public static void EnableRuntimeIds(Type prefixPatch) =>
        new Harmony("KingdomGeneral.HeadlessNamespacedIds").CreateClassProcessor(prefixPatch).Patch();

    public static void Setup()
    {
        var harmony = new Harmony("KingdomGeneral.HeadlessSpellChecks");
        EnableHeadlessLogging();
        var draw = AccessTools.Method(typeof(CardPileCmd), "DrawInternal");
        harmony.Patch(AccessTools.Method(draw.GetCustomAttribute<System.Runtime.CompilerServices.AsyncStateMachineAttribute>()!.StateMachineType, "MoveNext"),
            transpiler: new HarmonyMethod(typeof(SpellCombatChecks), nameof(NoNativeDebugAudio)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(MegaCrit.Sts2.Core.Saves.SaveManager), "Instance"),
            prefix: new HarmonyMethod(typeof(SpellCombatChecks), nameof(NoTestSaveManager)));
        GeneralCooldownPile.Register();
        GeneralSpellKeywords.Register();
        GeneralCombatPatches.Register();
        SetupLocalizationAndPiles(harmony);
    }

    private static IEnumerable<CodeInstruction> NoNativeDebugAudio(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            // This debug-only singleton now initializes Godot StringName even
            // in TestMode. Suppress only the sound request, never the draw.
            if (instruction.operand is MethodInfo method && method.Name == "get_Instance"
                && method.DeclaringType?.FullName == "MegaCrit.Sts2.Core.Audio.Debug.NDebugAudioManager")
            { instruction.opcode = System.Reflection.Emit.OpCodes.Ldnull; instruction.operand = null; }
            yield return instruction;
        }
    }

    public static void EnableHeadlessLogging()
    {
        var harmony = new Harmony("KingdomGeneral.HeadlessLogging");
        // Logger checks Godot.OS even in TestMode. Replace only that environment
        // probe in this isolated test process; gameplay methods remain real.
        harmony.Patch(AccessTools.Method(typeof(MegaCrit.Sts2.Core.Logging.Logger), "GetIsRunningFromGodotEditor"),
            prefix: new HarmonyMethod(typeof(SpellCombatChecks), nameof(HeadlessLoggerProbe)));
        harmony.Patch(AccessTools.Method(typeof(MegaCrit.Sts2.Core.Logging.ConsoleLogPrinter), "Print"),
            prefix: new HarmonyMethod(typeof(SpellCombatChecks), nameof(SkipNativeLogPrint)));
    }

    private static void SetupLocalizationAndPiles(Harmony harmony)
    {
        var keywordModel = ModelDb.GetById<GeneralSpellKeywords>(ModelDb.GetId<GeneralSpellKeywords>());
        typeof(CustomPiles).Assembly.GetType("BaseLib.Patches.Localization.ModelLocPatch", true)!
            .GetMethod("AddModelLoc", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, new object[] { new Dictionary<ModelId, AbstractModel> { [keywordModel.Id] = keywordModel,
                [ModelDb.Monster<KingdomGeneral.Soldiers.GeneralMilitia>().Id] = ModelDb.Monster<KingdomGeneral.Soldiers.GeneralMilitia>(),
                [ModelDb.Monster<KingdomGeneral.Soldiers.GeneralFootman>().Id] = ModelDb.Monster<KingdomGeneral.Soldiers.GeneralFootman>(),
                [ModelDb.Monster<KingdomGeneral.Soldiers.GeneralDesertWarrior>().Id] = ModelDb.Monster<KingdomGeneral.Soldiers.GeneralDesertWarrior>(),
                [ModelDb.Monster<KingdomGeneral.Soldiers.GeneralPaladin>().Id] = ModelDb.Monster<KingdomGeneral.Soldiers.GeneralPaladin>(),
                [ModelDb.Monster<KingdomGeneral.Soldiers.GeneralBarbarian>().Id] = ModelDb.Monster<KingdomGeneral.Soldiers.GeneralBarbarian>(),
                [ModelDb.Monster<KingdomGeneral.Soldiers.GeneralBladeSinger>().Id] = ModelDb.Monster<KingdomGeneral.Soldiers.GeneralBladeSinger>(),
                [ModelDb.Monster<KingdomGeneral.Soldiers.GeneralGargoyle>().Id] = ModelDb.Monster<KingdomGeneral.Soldiers.GeneralGargoyle>(),
                [ModelDb.Monster<KingdomGeneral.Soldiers.GeneralKnight>().Id] = ModelDb.Monster<KingdomGeneral.Soldiers.GeneralKnight>() } });
        // Apply actual BaseLib integration for pile lookup, membership and keyword
        // formatting; no native UI patches or game installation writes.
        foreach (var name in new[] { "Content.GetCombatPile", "Content.IsCombatPile", "Content.SpecialPileInCombat",
            "Content.GetCustomLocKey", "Localization.AutoKeywordText" })
            harmony.CreateClassProcessor(typeof(CustomPiles).Assembly.GetType("BaseLib.Patches." + name, true)!).Patch();
    }

    private static bool HeadlessLoggerProbe(ref bool __result) { __result = false; return false; }
    private static bool SkipNativeLogPrint() => false;
    private static bool NoTestSaveManager(ref MegaCrit.Sts2.Core.Saves.SaveManager? __result)
    { __result = null; return false; }

    public static async Task<int> Run()
    {
        var cases = 0;
        var context = new ThrowingPlayerChoiceContext();
        var (state, player, enemy) = MakeCombat();
        var card = (GeneralRainOfFire)state.CreateCard(ModelDb.Card<GeneralRainOfFire>(), player);
        Check(card.DynamicVars.Damage.BaseValue == 16 && card.DynamicVars["Burn"].BaseValue == 4
            && card.CooldownTurns == 3, "Rain base values and cooldown");
        Check(card.Keywords.Contains(GeneralSpellKeywords.Spell) && card.Keywords.Contains(GeneralSpellKeywords.Cooldown3), "Real custom keywords present");
        Check(new MegaCrit.Sts2.Core.Localization.LocString("card_keywords", "GENERAL_SPELL_KEYWORDS.spell.title").GetFormattedText() == "法术"
            && new MegaCrit.Sts2.Core.Localization.LocString("card_keywords", "GENERAL_SPELL_KEYWORDS.cooldown3.title").GetFormattedText() == "冷却3", "Actual BaseLib model localization injects both keyword titles");
        player.PlayerCombatState!.PlayPile.AddInternal(card);
        var otherEnemy = AddEnemy(state);
        var play = Play(card);
        await Cast(card, play);
        Check(enemy.CurrentHp == 84 && otherEnemy.CurrentHp == 84, "Actual Rain OnPlay damages all enemies");
        Check(enemy.GetPowerAmount<GeneralBurnPower>() == 4 && otherEnemy.GetPowerAmount<GeneralBurnPower>() == 4, "Actual Rain applies Burn to each enemy");
        card.UpgradeInternal();
        card.FinalizeUpgradeInternal();
        Check(card.DynamicVars.Damage.BaseValue == 20 && card.DynamicVars["Burn"].BaseValue == 6, "Rain upgraded values");
        await Cast(card, play);
        Check(enemy.CurrentHp == 64 && enemy.GetPowerAmount<GeneralBurnPower>() == 10, "Actual upgraded Rain hits and stacks six Burn");

        var burn = enemy.GetPower<GeneralBurnPower>()!;
        enemy.GainBlockInternal(50);
        await PowerCmd.Apply<VulnerablePower>(context, enemy, 3, null, null);
        await PowerCmd.Apply<WeakPower>(context, enemy, 3, null, null);
        await burn.BeforeSideTurnStart(context, CombatSide.Enemy, new[] { enemy }, state);
        Check(enemy.CurrentHp == 64 && burn.RemainingTurns == 2, "Pre-initialization hook no longer ticks Burn");
        await burn.AfterSideTurnStart(CombatSide.Player, new[] { enemy }, state);
        Check(enemy.CurrentHp == 64 && burn.RemainingTurns == 2, "Burn ignores player-side start");
        await burn.AfterSideTurnStart(CombatSide.Enemy, Array.Empty<Creature>(), state);
        Check(enemy.CurrentHp == 64, "Burn ignores nonparticipants");
        await burn.AfterSideTurnStart(CombatSide.Enemy, new[] { enemy }, new CombatState());
        Check(enemy.CurrentHp == 64 && burn.RemainingTurns == 2, "Burn ignores another combat's turn start");
        await burn.BeforeSideTurnEnd(context, CombatSide.Enemy, new[] { enemy });
        Check(enemy.CurrentHp == 64 && burn.RemainingTurns == 2, "Old enemy turn-end hook no longer ticks Burn");
        var previousNetId = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        try
        {
            MegaCrit.Sts2.Core.Context.LocalContext.NetId = player.NetId;
            await Hook.AfterSideTurnStart(state, CombatSide.Enemy, new[] { enemy });
        }
        finally { MegaCrit.Sts2.Core.Context.LocalContext.NetId = previousNetId; }
        Check(enemy.CurrentHp == 54 && enemy.Block == 50 && burn.Amount == 10 && burn.RemainingTurns == 1, "First tick bypasses block/multipliers without stack decay");
        await burn.BeforeSideTurnEnd(context, CombatSide.Enemy, new[] { enemy });
        Check(enemy.CurrentHp == 54 && burn.RemainingTurns == 1, "Enemy turn end after start does not double-tick");
        var burnText = burn.Description;
        burnText.Add("Amount", burn.Amount);
        Check(burnText.GetFormattedText().Contains("敌方回合开始时") && burnText.GetFormattedText().Contains("剩余1个敌方回合"), "Burn hover source shows actual remaining duration");
        await PowerCmd.Apply<GeneralBurnPower>(context, enemy, 3, null, null);
        Check(burn.Amount == 13 && burn.RemainingTurns == 2, "Stacking refreshes whole duration to two");
        await Tick(enemy);
        Check(enemy.CurrentHp == 41 && burn.RemainingTurns == 1, "Refreshed first tick is full thirteen");
        await PowerCmd.Apply<ArtifactPower>(context, enemy, 1, null, null);
        await PowerCmd.Apply<GeneralBurnPower>(context, enemy, 4, null, null);
        Check(burn.Amount == 13 && burn.RemainingTurns == 1 && enemy.GetPowerAmount<ArtifactPower>() == 0, "Blocked reapplication does not refresh Burn");
        await Tick(enemy);
        Check(enemy.CurrentHp == 28 && enemy.GetPower<GeneralBurnPower>() is null, "Second tick removes Burn");
        await Tick(enemy);
        Check(enemy.CurrentHp == 28, "Expired Burn stops ticking");
        await Tick(otherEnemy);
        Check(otherEnemy.CurrentHp == 54 && otherEnemy.GetPower<GeneralBurnPower>()!.RemainingTurns == 1, "Each enemy owns independent Burn duration");
        var dying = AddEnemy(state, 3);
        await PowerCmd.Apply<GeneralBurnPower>(context, dying, 4, null, null);
        await Tick(dying);
        Check(dying.IsDead && !state.ContainsCreature(dying) && dying.GetPower<GeneralBurnPower>() is null, "Lethal Burn stops and removes its power");

        // The result pile is chosen by the actual virtual method; the real final
        // replay hook starts cooldown only once, before the engine moves the card.
        var result = (CardLocation)typeof(GeneralRainOfFire).GetMethod("GetResultLocationForCardPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(card, null)!;
        Check(result.pileType == GeneralCooldownPile.Cooldown, "Normal spell result points at custom cooldown pile");
        await card.AfterCardPlayed(context, Play(card, 0, 2));
        Check(card.RemainingCooldown == 0, "First replay does not prematurely start cooldown");
        await card.AfterCardPlayed(context, Play(card, 1, 2));
        await card.AfterCardPlayed(context, Play(card, 1, 2));
        Check(card.RemainingCooldown == 3 && player.Creature.GetPowerAmount<GeneralCooldownPower>() == 1, "Final replay starts one cooldown entry");
        card.SetToFreeThisCombat();
        Check(card.EnergyCost.GetWithModifiers(CostModifiers.All) == 0, "Native TouchOfInsanity combat discount sets zero");
        var pile = GeneralCooldownPile.For(player)!;
        await CardPileCmd.Add(card, GeneralCooldownPile.Cooldown, skipVisuals: true);
        Check(card.Pile == pile && pile.IsCombatPile && player.Piles.Contains(pile), "Actual BaseLib custom pile lookup/membership works");
        Check(!player.PlayerCombatState!.DrawPile.Cards.Contains(card) && !player.PlayerCombatState!.DiscardPile.Cards.Contains(card), "Cooling card excluded from normal draw and discard");
        var clock = player.Creature.GetPower<GeneralCooldownPower>()!;
        Check(clock.Description.GetFormattedText().Contains(card.Title + "：3"), "Cooldown tooltip shows actual upgraded card title and remaining time: " + clock.Description.GetFormattedText());
        await clock.BeforeHandDraw(MakePlayer(2), context, state);
        Check(card.RemainingCooldown == 3, "Another player's draw does not advance cooldown");
        await Hook.BeforeHandDraw(state, player, context);
        Check(card.RemainingCooldown == 2 && card.Pile == pile, "First own draw-start tick is three to two");
        var second = (GeneralRainOfFire)state.CreateCard(ModelDb.Card<GeneralRainOfFire>(), player);
        player.PlayerCombatState!.PlayPile.AddInternal(second);
        await second.AfterCardPlayed(context, Play(second));
        await CardPileCmd.Add(second, GeneralCooldownPile.Cooldown, skipVisuals: true);
        Check(second.RemainingCooldown == 3 && card.RemainingCooldown == 2 && clock.Amount == 2, "Two actual copies have independent clocks");
        var firstFiller = state.CreateCard(ModelDb.Card<GeneralStrike>(), player);
        var secondFiller = state.CreateCard(ModelDb.Card<GeneralDefend>(), player);
        player.PlayerCombatState!.DrawPile.AddInternal(firstFiller);
        player.PlayerCombatState!.DrawPile.AddInternal(secondFiller);
        await Hook.BeforeHandDraw(state, player, context);
        Check(card.RemainingCooldown == 1 && second.RemainingCooldown == 2, "Second tick retains both cooling copies");
        await Hook.BeforeHandDraw(state, player, context);
        Check(card.RemainingCooldown == 0 && card.Pile == player.PlayerCombatState!.DrawPile && second.RemainingCooldown == 1 && second.Pile == pile, "Due copy returns to draw pile before draw; later copy remains cooling");
        Check(player.PlayerCombatState!.DrawPile.Cards.Where(c => c != card).SequenceEqual(new[] { firstFiller, secondFiller }), "Random insertion preserves other card order");
        Check(card.EnergyCost.GetWithModifiers(CostModifiers.All) == 0, "Same actual spell keeps combat-long discount after cooldown return");
        Check(card.IsUpgraded && clock.Amount == 1, "Returned actual copy retains upgrade and count updates");
        await Hook.BeforeHandDraw(state, player, context);
        Check(second.Pile == player.PlayerCombatState!.DrawPile && pile.Cards.Count == 0
            && player.Creature.GetPower<GeneralCooldownPower>() is null, "Last return empties cooldown and removes indicator");
        second.AddKeyword(CardKeyword.Exhaust);
        var exhaustResult = (CardLocation)typeof(GeneralRainOfFire).GetMethod("GetResultLocationForCardPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(second, null)!;
        Check(exhaustResult.pileType == PileType.Exhaust, "Native Exhaust overrides cooldown destination");
        var previousPile = pile;
        player.PlayerCombatState!.AfterCombatEnd();
        Check(previousPile.Cards.Count == 0, "Native combat cleanup includes custom pile");
        player.ResetCombatState();
        Check(GeneralCooldownPile.For(player) != previousPile && GeneralCooldownPile.For(player)!.Cards.Count == 0, "New combat receives fresh per-player cooldown pile");
        SetTurnState(null);
        return cases;

        void Check(bool condition, string reason) { if (!condition) throw new InvalidOperationException(reason); cases++; }
        async Task Tick(Creature target)
        {
            if (target.GetPower<GeneralBurnPower>() is { } power)
                await power.AfterSideTurnStart(CombatSide.Enemy, new[] { target }, state);
        }
        async Task Cast(GeneralRainOfFire rain, CardPlay action)
        {
            await (Task)typeof(GeneralRainOfFire).GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(rain, new object[] { context, action })!;
        }
    }

    private static CardPlay Play(GeneralRainOfFire card, int index = 0, int count = 1) => new()
    {
        Card = card, Player = card.Owner, Target = null, ResultPile = GeneralCooldownPile.Cooldown,
        Resources = default, IsAutoPlay = false, PlayIndex = index, PlayCount = count
    };

    internal static (CombatState, Player, Creature) MakeCombat()
    {
        var state = new CombatState();
        var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState", true)!;
        var turn = Activator.CreateInstance(turnType, new object[] { state })!;
        turnType.GetProperty("IsInProgress")!.SetValue(turn, true);
        turnType.GetProperty("IsStarting")!.SetValue(turn, false);
        SetTurnState(turn);
        var player = MakePlayer(1);
        state.AddPlayer(player);
        player.ResetCombatState();
        return (state, player, AddEnemy(state));
    }

    internal static Creature AddEnemy(CombatState state, int hp = 100)
    {
        var enemy = state.CreateCreature(ModelDb.Monster<TwigSlimeS>().ToMutable(), CombatSide.Enemy, null);
        enemy.SetMaxHpInternal(hp);
        enemy.SetCurrentHpInternal(hp);
        state.AddCreature(enemy);
        return enemy;
    }

    internal static Player MakePlayer(ulong id, CharacterModel? character = null)
    {
        // No inventory/unlock initialization: UnlockState's eager "all" field
        // requires every vanilla encounter. Use the actual player constructor
        // with an unused null unlock fixture, keeping the test ModelDb minimal.
        var constructor = typeof(Player).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
            .Single(c => c.GetParameters().Length == 15);
        return TestPlayerCollection.Register((Player)constructor.Invoke(new object?[] { character ?? ModelDb.Character<General>(), id,
            75, 75, 3, 99, 3, 0, new MegaCrit.Sts2.Core.Runs.RelicGrabBag(), null,
            null, null, null, null, null }));
    }

    internal static void SetTurnState(object? value) => typeof(CombatManager)
        .GetField("_turnState", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(CombatManager.Instance, value);
}

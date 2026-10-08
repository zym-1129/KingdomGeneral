using System.Reflection;
using BaseLib.Abstracts;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Relics;
using KingdomGeneral.RelicPools;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.ValueProps;

internal static class GeneralRelicChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        new Harmony("KingdomGeneral.HeadlessRelicCharacterPool").CreateClassProcessor(typeof(CustomRelicModel).Assembly
            .GetType("BaseLib.Patches.Content.AddCustomCharacters", true)!).Patch();
        void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); cases++; }
        var pool = ModelDb.RelicPool<GeneralRelicPool>();
        var relics = pool.AllRelics.Cast<GeneralRelic>().ToArray();
        Check(relics.Length == 6 && relics.Select(r => r.DesignId).Distinct().Count() == 6, "Six stable General relic identities");
        Check(pool.GetUnlockedRelics(null!).Count() == 4 && pool.GetUnlockedRelics(null!).All(r => r.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare or RelicRarity.Shop),
            "Only four exclusive non-starter relics enter normal grab bags");
        Check(ModelDb.Relic<GeneralSunGem>().Rarity == RelicRarity.Shop
            && ModelDb.Relic<GeneralAnurianCrystal>().Rarity == RelicRarity.Common
            && ModelDb.Relic<GeneralAncientHammer>().Rarity == RelicRarity.Uncommon
            && ModelDb.Relic<GeneralElynieSword>().Rarity == RelicRarity.Rare
            && pool.GetUnlockedRelics(null!).Select(r => r.Rarity).Distinct().Count() == 4,
            "Four exclusive relics occupy Common, Uncommon, Rare and Shop once each");
        var locPatch = typeof(CustomRelicModel).Assembly.GetType("BaseLib.Patches.Localization.ModelLocPatch", true)!;
        locPatch.GetMethod("AddModelLoc", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null,
            [relics.ToDictionary(r => r.Id, r => (AbstractModel)r)]);
        foreach (var relic in relics)
        {
            Check(!string.IsNullOrWhiteSpace(relic.Title.GetFormattedText()), "Native relic title: " + relic.DesignId);
            Check(!relic.DynamicDescription.GetFormattedText().Contains("???"), "Native relic description: " + relic.DesignId);
            Check(!relic.Flavor.GetFormattedText().Contains("???"), "Native relic flavor: " + relic.DesignId);
        }
        new Harmony("KingdomGeneral.HeadlessOrobasUpgrade").CreateClassProcessor(typeof(CustomRelicModel).Assembly
            .GetType("BaseLib.Patches.Content.StarterUpgradePatches", true)!).Patch();

        var context = new ThrowingPlayerChoiceContext();
        var (state, player, enemy) = SpellCombatChecks.MakeCombat();
        var rewardBag = new MegaCrit.Sts2.Core.Runs.RelicGrabBag();
        rewardBag.Populate(pool.GetUnlockedRelics(player.UnlockState), new MegaCrit.Sts2.Core.Random.Rng(42));
        Check(rewardBag.PullFromFront(RelicRarity.Shop, state.RunState) is GeneralSunGem,
            "Native Shop rarity draw obtains the Sun Gem");
        var normalBag = new MegaCrit.Sts2.Core.Runs.RelicGrabBag();
        normalBag.Populate(pool.GetUnlockedRelics(player.UnlockState), new MegaCrit.Sts2.Core.Random.Rng(42));
        foreach (var (rarity, expected) in new[] { (RelicRarity.Common, typeof(GeneralAnurianCrystal)),
            (RelicRarity.Uncommon, typeof(GeneralAncientHammer)), (RelicRarity.Rare, typeof(GeneralElynieSword)) })
            Check(normalBag.PullFromFront(rarity, state.RunState)?.GetType() == expected,
                "Native rarity queue returns the correct exclusive and excludes Sun Gem: " + rarity);
        Check(normalBag.PullFromFront(RelicRarity.Shop, state.RunState) is GeneralSunGem,
            "Normal draws preserve Sun Gem in its independent Shop queue");
        T Add<T>() where T : RelicModel
        { var r = (T)ModelDb.Relic<T>().ToMutable(); player.AddRelicInternal(r); return r; }
        void Reset() { (state, player, enemy) = SpellCombatChecks.MakeCombat(); enemy.SetMaxHpInternal(10000); enemy.SetCurrentHpInternal(10000); }
        async Task Start(RelicModel relic) => await relic.BeforeSideTurnStart(context, CombatSide.Player, [player.Creature], state);
        CardPlay Play(CardModel card, int index = 0, int count = 1, PileType? pile = null) => new()
        { Card = card, Player = player, Target = null, IsAutoPlay = false, ResultPile = pile ?? PileType.Discard, PlayIndex = index, PlayCount = count, Resources = default };
        T Card<T>() where T : CardModel => (T)state.CreateCard(ModelDb.Card<T>(), player);

        using var selector = CardSelectCmd.PushSelector(new Selector());
        foreach (var kind in Enum.GetValues<GeneralTowerKind>())
        {
            Reset(); Selector.Index = (int)kind;
            var tear = Add<GeneralElynieTear>();
            await tear.BeforeCombatStart();
            await tear.BeforeSideTurnStart(context, CombatSide.Enemy, [enemy], state);
            Check(Enum.GetValues<GeneralTowerKind>().All(k => GeneralTowerCmd.Get(player, k) is null), "Enemy turn does not deploy starter tower");
            await Start(tear); await Start(tear);
            Check(GeneralTowerCmd.Get(player, kind)?.Level == 1 && Enum.GetValues<GeneralTowerKind>().Count(k => GeneralTowerCmd.Get(player, k) is not null) == 1,
                "Starter chooses one tower only once: " + kind);
            Check(GeneralTowerCmd.MaxLevel(player, kind) == 3, "Starter cannot unlock IV");
            if (kind == GeneralTowerKind.Barracks)
            {
                Check(GeneralSoldierCmd.Active(player).Count == 1 && player.Creature.GetPower<GeneralBarracksTowerPower>()!.RecruitmentProgress == 0,
                    "Starter barracks immediately summons militia before the first turn's progression");
                await Hook.BeforeHandDraw(state, player, context);
                Check(player.Creature.GetPower<GeneralBarracksTowerPower>()!.RecruitmentProgress == 1, "First natural draw advances starter barracks to one");
            }
        }
        Reset(); Selector.Index = 0;
        var initial = Add<GeneralElynieTear>();
        var touch = (TouchOfOrobas)ModelDb.GetById<RelicModel>(ModelDb.GetId<TouchOfOrobas>()).ToMutable();
        Check(touch.SetupForPlayer(player) && touch.StarterRelic == initial.Id && touch.UpgradedRelic == ModelDb.Relic<GeneralCorruptedElynieTear>().Id,
            "Actual BaseLib/Orobas setup recognizes General's initial and upgraded relic");
        player.AddRelicInternal(touch);
        await touch.AfterObtained();
        Check(player.GetRelic<GeneralElynieTear>() is null && player.GetRelic<GeneralCorruptedElynieTear>() is not null, "Native Orobas obtain replaces starter");
        var upgraded = player.GetRelic<GeneralCorruptedElynieTear>()!;
        await Start(upgraded); await Start(upgraded);
        Check(Enum.GetValues<GeneralTowerKind>().Count(k => GeneralTowerCmd.Get(player, k)?.Level == 1) == 2,
            "Upgraded starter builds two different I towers, no duplicate deploy");
        Check(GeneralSoldierCmd.Active(player).Count == 1, "Second selected tower's barracks summons exactly one militia");
        Reset(); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
        await Start(Add<GeneralCorruptedElynieTear>());
        Check(GeneralTowerCmd.Get(player, GeneralTowerKind.Archers)!.Level == 1 && Enum.GetValues<GeneralTowerKind>().Count(k => GeneralTowerCmd.Get(player, k) is not null) == 3,
            "Prebuilt starter skips occupied slots instead of upgrading them");

        Reset(); var sword = Add<GeneralElynieSword>(); player.Creature.SetCurrentHpInternal(10);
        await CreatureCmd.Damage(context, player.Creature, 9, ValueProp.Unpowered | ValueProp.Unblockable, enemy, null, null);
        Check(player.Creature.CurrentHp == 1 && !sword.WasUsed, "Nonfatal damage preserves the sword");
        var hit = (await CreatureCmd.Damage(context, player.Creature, 100, ValueProp.Unpowered | ValueProp.Unblockable, enemy, null, null)).Single();
        Check(player.Creature.CurrentHp == 52 && sword.WasUsed && sword.IsUsedUp && sword.Status == RelicStatus.Disabled, "Fatal damage restores floor(75*70%) and permanently disables sword");
        Check(hit.UnblockedDamage == 0, "Protected hit deals zero actual HP damage");
        await sword.BeforeCombatStart();
        Check(sword.WasUsed, "Combat reset does not refresh sword");
        MegaCrit.Sts2.Core.Modding.AssemblyInfo.Init();
        MegaCrit.Sts2.Core.Modding.AssemblyInfo.MockTypes = typeof(GeneralRelic).Assembly.GetTypes()
            .ToDictionary(t => t, _ => ((MegaCrit.Sts2.Core.Modding.Mod?)null, true));
        MegaCrit.Sts2.Core.Multiplayer.Serialization.ModelIdSerializationCache.Init();
        var restored = (GeneralElynieSword)RelicModel.FromSerializable(sword.ToSerializable());
        Check(restored.WasUsed && restored.Status == RelicStatus.Disabled && restored.IsUsedUp, "Actual native relic save/load retains sword exhaustion");
        await CreatureCmd.Damage(context, player.Creature, 1, ValueProp.Unpowered | ValueProp.Unblockable, enemy, null, null);
        Check(player.Creature.CurrentHp == 51, "Later segments after sword protection still damage the player");
        Reset(); sword = Add<GeneralElynieSword>(); player.Creature.SetCurrentHpInternal(10);
        await GeneralSoldierCmd.Summon(context, player, 1);
        await CreatureCmd.Damage(context, player.Creature, 6, ValueProp.Move, enemy, null, null);
        Check(player.Creature.CurrentHp == 10 && !sword.WasUsed, "Soldier absorbs enemy attack before fatal sword check");
        Reset(); sword = Add<GeneralElynieSword>(); player.Creature.SetCurrentHpInternal(75);
        await CreatureCmd.Damage(context, player.Creature, 1000, ValueProp.Unpowered | ValueProp.Unblockable, enemy, null, null);
        Check(player.Creature.CurrentHp == 52, "Sword restores to 70 percent instead of adding 70 percent to previous HP");
        Check(sword.DisplayAmount == 0 && sword.ShowCounter, "Sword shows its exhausted lifetime charge");
        Reset(); sword = Add<GeneralElynieSword>();
        Check(sword.DisplayAmount == 1, "Unused sword displays one remaining charge");
        player.Creature.SetCurrentHpInternal(1);
        await PowerCmd.Apply<GeneralBleedPower>(context, player.Creature, 4, enemy, null);
        await player.Creature.GetPower<GeneralBleedPower>()!.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
        Check(player.Creature.CurrentHp == 52 && sword.WasUsed, "Fatal attributed Bleed also consumes sword and restores exact HP");
        Reset(); sword = Add<GeneralElynieSword>(); player.Creature.SetCurrentHpInternal(1);
        await CreatureCmd.SetCurrentHp(player.Creature, 0);
        Check(player.Creature.CurrentHp == 52 && sword.WasUsed, "Native zero-HP death fallback protects non-damage HP loss routes");
        Reset(); var unused = Add<GeneralElynieSword>();
        var unusedCopy = (GeneralElynieSword)RelicModel.FromSerializable(unused.ToSerializable());
        Check(!unusedCopy.WasUsed && unusedCopy.DisplayAmount == 1, "Unused sword save retains its charge");

        Reset(); var hammer = Add<GeneralAncientHammer>(); var changes = 0; hammer.DisplayAmountChanged += () => changes++;
        await Start(hammer);
        Check(hammer.ShowCounter && hammer.DisplayAmount == 0, "Native relic counter starts at zero in combat");
        await hammer.AfterCardPlayedLate(context, Play(Card<GeneralDefend>()));
        Check(hammer.DisplayAmount == 0, "Skills do not advance hammer");
        await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>(), 0, 2));
        Check(hammer.DisplayAmount == 0, "Replays do not count until final replay");
        for (var n = 1; n <= 3; n++)
        {
            await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>()));
            Check(hammer.DisplayAmount == n, "Native counter advances: " + n);
        }
        Check(enemy.CurrentHp == 9994 && enemy.GetPowerAmount<WeakPower>() == 1 && changes >= 4,
            "Third attack deals hammer damage, Weak, and publishes UI updates");
        for (var n = 0; n < 3; n++) await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>()));
        Check(hammer.DisplayAmount == 3 && enemy.CurrentHp == 9994, "Hammer is once per owner turn");
        await hammer.BeforeSideTurnStart(context, CombatSide.Enemy, [enemy], state);
        Check(hammer.DisplayAmount == 3, "Enemy turn does not reset hammer");
        await Start(hammer);
        Check(hammer.DisplayAmount == 0 && hammer.Status == RelicStatus.Normal, "Owner turn resets hammer counter and activation");
        Reset(); hammer = Add<GeneralAncientHammer>(); await PowerCmd.Apply<GeneralKnowledgePower>(context, player.Creature, 100, player.Creature, null);
        await CreatureCmd.GainBlock(enemy, 5, ValueProp.Unpowered, null);
        for (var n = 0; n < 3; n++) await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>()));
        Check(enemy.CurrentHp == 9993 && enemy.Block == 0, "Knowledge doubles hammer's six damage; enemy block still applies");

        Reset(); var crystal = Add<GeneralAnurianCrystal>(); var crystalEvents = 0; crystal.DisplayAmountChanged += () => crystalEvents++;
        var fire = Card<GeneralRainOfFire>();
        await fire.AfterCardPlayed(context, Play(fire, 0, 2, GeneralCooldownPile.Cooldown));
        Check(fire.RemainingCooldown == 0 && crystal.DisplayAmount == 0, "Nonfinal replay does not start/discount cooldown");
        await fire.AfterCardPlayed(context, Play(fire, 1, 2, GeneralCooldownPile.Cooldown));
        Check(fire.RemainingCooldown == 1 && crystal.ShowCounter && crystal.DisplayAmount == 1 && crystalEvents == 1, "First real cooldown gets one reduction and native counter update");
        var fire2 = Card<GeneralRainOfFire>();
        await fire2.AfterCardPlayed(context, Play(fire2, pile: GeneralCooldownPile.Cooldown));
        Check(fire2.RemainingCooldown == 2, "Second spell keeps its normal cooldown");
        await Start(crystal);
        Check(crystal.DisplayAmount == 0, "Owner turn resets crystal counter");
        var fire3 = Card<GeneralRainOfFire>();
        await fire3.AfterCardPlayed(context, Play(fire3, pile: PileType.Exhaust));
        Check(crystal.DisplayAmount == 0 && fire3.RemainingCooldown == 0, "Exhausted spell consumes no crystal opportunity");
        // Crystal is invoked only on the real cooldown-entry path; use its stable integration point to inspect thresholds.
        var reduce = typeof(GeneralAnurianCrystal).GetMethod("ReduceCooldown", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Check((int)reduce.Invoke(crystal, [fire3, 1])! == 1 && crystal.DisplayAmount == 0, "Cooldown one neither changes nor consumes opportunity");
        Check((int)reduce.Invoke(crystal, [fire3, 3])! == 2 && crystal.DisplayAmount == 1, "Cooldown three discounts to two");
        Reset(); crystal = Add<GeneralAnurianCrystal>(); fire = Card<GeneralRainOfFire>();
        await fire.AfterCardPlayed(context, Play(fire, pile: GeneralCooldownPile.Cooldown));
        await CardPileCmd.Add(fire, GeneralCooldownPile.Cooldown);
        await Hook.BeforeHandDraw(state, player, context);
        Check(fire.RemainingCooldown == 0 && fire.Pile == player.PlayerCombatState!.DrawPile && fire.CooldownTurns == 2,
            "Discounted real copy returns to draw pile next turn; printed base cooldown remains two");

        Reset(); var gem = Add<GeneralSunGem>(); var gemEvents = 0; gem.DisplayAmountChanged += () => gemEvents++;
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Barracks, null);
        Check(gem.DisplayAmount == 0 && enemy.CurrentHp == 10000, "Barracks recruitment is not an output tower action");
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
        Check(gem.DisplayAmount == 0 && enemy.CurrentHp == 10000, "Building output tower does not proc gem");
        await CreatureCmd.GainBlock(enemy, 100, ValueProp.Unpowered, null);
        await player.Creature.GetPower<GeneralArcherTowerPower>()!.Act(context);
        Check(gem.DisplayAmount == 1 && gem.ShowCounter && gemEvents == 1 && enemy.CurrentHp == 9996 && enemy.Block == 99,
            "First arrow action applies independent four piercing relic damage and UI counter");
        await player.Creature.GetPower<GeneralArcherTowerPower>()!.Act(context);
        Check(enemy.CurrentHp == 9996 && gemEvents == 1, "Extra arrow action cannot recursively retrigger gem");
        await Start(gem); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
        await player.Creature.GetPower<GeneralMageTowerPower>()!.Act(context);
        Check(enemy.CurrentHp == 9989 && gem.DisplayAmount == 1, "Next owner turn mage action triggers its three damage plus gem four");
        Reset(); gem = Add<GeneralSunGem>(); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Artillery, null);
        await Hook.AfterCardPlayed(state, context, Play(Card<GeneralBuildArtillery>()));
        Check(enemy.CurrentHp == 9996 && gem.DisplayAmount == 1, "Artillery attack-contribution action also triggers gem");
        foreach (var kind in new[] { GeneralTowerKind.Archers, GeneralTowerKind.Mages, GeneralTowerKind.Artillery })
        {
            Reset(); gem = Add<GeneralSunGem>();
            await PowerCmd.Apply<GeneralKnowledgePower>(context, player.Creature, 100, player.Creature, null);
            await PowerCmd.Apply<StrengthPower>(context, player.Creature, 50, player.Creature, null);
            await PowerCmd.Apply<WeakPower>(context, player.Creature, 1, player.Creature, null);
            await PowerCmd.Apply<VulnerablePower>(context, enemy, 1, player.Creature, null);
            await CreatureCmd.GainBlock(enemy, 100, ValueProp.Unpowered, null);
            await GeneralTowerCmd.RecordAction(context, player, kind);
            Check(enemy.CurrentHp == 9988 && enemy.Block == 100,
                "Gem ignores player Strength/Weak and block, accepts target Vulnerable and Knowledge: " + kind + ", HP=" + enemy.CurrentHp + ", block=" + enemy.Block);
        }
        Reset(); Selector.Index = 0;
        foreach (var kind in Enum.GetValues<GeneralTowerKind>()) await GeneralTowerCmd.Build(context, player, kind, null);
        await Start(Add<GeneralCorruptedElynieTear>());
        Check(Enum.GetValues<GeneralTowerKind>().All(k => GeneralTowerCmd.Get(player, k)!.Level == 1), "Full tower slots leave starter harmless, never upgrade");
        Reset(); var owner = player; hammer = Add<GeneralAncientHammer>(); gem = Add<GeneralSunGem>(); crystal = Add<GeneralAnurianCrystal>();
        var other = SpellCombatChecks.MakePlayer(2); state.AddPlayer(other); other.ResetCombatState();
        var foreignAttack = state.CreateCard(ModelDb.Card<GeneralStrike>(), other);
        for (var i = 0; i < 3; i++) await hammer.AfterCardPlayedLate(context, Play(foreignAttack));
        await GeneralTowerCmd.RecordAction(context, other, GeneralTowerKind.Archers);
        Check(hammer.DisplayAmount == 0 && gem.DisplayAmount == 0 && crystal.DisplayAmount == 0, "Other player's attacks and tower actions cannot consume owner relics");
        await hammer.AfterCombatEnd(null!); await gem.AfterCombatEnd(null!); await crystal.AfterCombatEnd(null!);
        Check(hammer.Status == RelicStatus.Normal && gem.Status == RelicStatus.Normal && crystal.Status == RelicStatus.Normal,
            "Combat end clears transient counters and restores map icon status");

        SpellCombatChecks.SetTurnState(null);
        Check(!hammer.ShowCounter && !crystal.ShowCounter && !gem.ShowCounter, "Counters hide outside combat like native Letter Opener");
        return cases;
    }
    private sealed class Selector : ICardSelector
    {
        public static int Index;
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect) =>
            Task.FromResult(options.Skip(Math.Min(Index, options.Count() - 1)).Take(maxSelect));
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<CardRewardAlternative> alternatives) => throw new NotSupportedException();
    }
}

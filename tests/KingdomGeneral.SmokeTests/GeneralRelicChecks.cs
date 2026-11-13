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
        void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); cases++; }
        var pool = ModelDb.RelicPool<GeneralRelicPool>();
        var relics = pool.AllRelics.Cast<GeneralRelic>().ToArray();
        Check(relics.Length == 6 && relics.Select(r => r.DesignId).Distinct().Count() == 6, "Six stable General relic identities");
        Check(pool.GetUnlockedRelics(null!).Count() == 6,
            "All six relics are unlocked for compendium details");
        Check(ModelDb.Relic<GeneralSunGem>().Rarity == RelicRarity.Shop
            && ModelDb.Relic<GeneralAnurianCrystal>().Rarity == RelicRarity.Common
            && ModelDb.Relic<GeneralAncientHammer>().Rarity == RelicRarity.Uncommon
            && ModelDb.Relic<GeneralElynieSword>().Rarity == RelicRarity.Rare
            && pool.GetUnlockedRelics(null!).Where(r => r.Rarity != RelicRarity.Starter).Select(r => r.Rarity).Distinct().Count() == 4,
            "Four exclusive relics occupy Common, Uncommon, Rare and Shop once each");
        var locPatch = typeof(CustomRelicModel).Assembly.GetType("BaseLib.Patches.Localization.ModelLocPatch", true)!;
        locPatch.GetMethod("AddModelLoc", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null,
            [relics.ToDictionary(r => r.Id, r => (AbstractModel)r)]);
        foreach (var relic in relics)
        {
            Check(!string.IsNullOrWhiteSpace(relic.Title.GetFormattedText()), "Native relic title: " + relic.DesignId);
            Check(!relic.DynamicDescription.GetFormattedText().Contains("???"), "Native relic description: " + relic.DesignId);
            if (relic is GeneralSunGem)
                Check(relic.DynamicDescription.GetFormattedText().Contains("[img]res://KingdomGeneral/ui/Inline.png[/img]"), "Sun gem uses General inline energy symbol");
            Check(!relic.Flavor.GetFormattedText().Contains("???"), "Native relic flavor: " + relic.DesignId);
        }
        new Harmony("KingdomGeneral.HeadlessOrobasUpgrade").CreateClassProcessor(typeof(CustomRelicModel).Assembly
            .GetType("BaseLib.Patches.Content.StarterUpgradePatches", true)!).Patch();

        var context = new ThrowingPlayerChoiceContext();
        var (state, player, enemy) = SpellCombatChecks.MakeCombat();
        var nativeBag = new MegaCrit.Sts2.Core.Runs.RelicGrabBag();
        GeneralFeedbackChecks.InitializeUnlocks(player);
        nativeBag.Populate(player, new MegaCrit.Sts2.Core.Random.Rng(42));
        var queues = (Dictionary<RelicRarity, List<RelicModel>>)typeof(MegaCrit.Sts2.Core.Runs.RelicGrabBag)
            .GetField("_deques", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(nativeBag)!;
        Check(!queues.ContainsKey(RelicRarity.Starter), "Actual player grab bag filters unlocked Starter relics");
        Check(relics.Where(r => r.Rarity != RelicRarity.Starter).All(r => queues[r.Rarity].Contains(r)),
            "Actual player grab bag includes all four normal General relics");
        Check(queues.Values.SelectMany(r => r).Any(r => r is not GeneralRelic), "Shared relics remain in reward bag");
        var rewardBag = new MegaCrit.Sts2.Core.Runs.RelicGrabBag();
        rewardBag.Populate(pool.GetUnlockedRelics(player.UnlockState).Where(r => r.Rarity != RelicRarity.Starter), new MegaCrit.Sts2.Core.Random.Rng(42));
        Check(rewardBag.PullFromFront(RelicRarity.Shop, state.RunState) is GeneralSunGem,
            "Native Shop rarity draw obtains the Sun Gem");
        var normalBag = new MegaCrit.Sts2.Core.Runs.RelicGrabBag();
        normalBag.Populate(pool.GetUnlockedRelics(player.UnlockState).Where(r => r.Rarity != RelicRarity.Starter), new MegaCrit.Sts2.Core.Random.Rng(42));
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

        using var selector = MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new Selector());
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
        Check(player.Creature.CurrentHp == 7 && !sword.WasUsed, "Soldier absorbs three and remaining three hits General before fatal sword check");
        Reset(); sword = Add<GeneralElynieSword>(); player.Creature.SetCurrentHpInternal(75);
        await CreatureCmd.Damage(context, player.Creature, 1000, ValueProp.Unpowered | ValueProp.Unblockable, enemy, null, null);
        Check(player.Creature.CurrentHp == 52, "Sword restores to 70 percent instead of adding 70 percent to previous HP");
        Check(!sword.ShowCounter, "Exhausted sword has no numeric icon counter");
        Reset(); sword = Add<GeneralElynieSword>();
        Check(!sword.ShowCounter, "Unused sword has no numeric icon counter");
        player.Creature.SetCurrentHpInternal(1);
        await PowerCmd.Apply<GeneralBleedPower>(context, player.Creature, 4, enemy, null);
        await player.Creature.GetPower<GeneralBleedPower>()!.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
        Check(player.Creature.CurrentHp == 52 && sword.WasUsed, "Fatal attributed Bleed also consumes sword and restores exact HP");
        Reset(); sword = Add<GeneralElynieSword>(); player.Creature.SetCurrentHpInternal(1);
        await CreatureCmd.SetCurrentHp(player.Creature, 0);
        Check(player.Creature.CurrentHp == 52 && sword.WasUsed, "Native zero-HP death fallback protects non-damage HP loss routes");
        Reset(); var unused = Add<GeneralElynieSword>();
        var unusedCopy = (GeneralElynieSword)RelicModel.FromSerializable(unused.ToSerializable());
        Check(!unusedCopy.WasUsed && !unusedCopy.ShowCounter, "Unused sword save retains its charge without displaying a number");

        Reset(); var hammer = Add<GeneralAncientHammer>(); var changes = 0; hammer.DisplayAmountChanged += () => changes++;
        await hammer.BeforeCombatStart();
        Check(hammer.ShowCounter && hammer.DisplayAmount == 0, "Only hammer starts a visible native counter in combat");
        await hammer.AfterCardPlayedLate(context, Play(Card<GeneralDefend>()));
        Check(hammer.DisplayAmount == 0, "Skills do not advance hammer");
        await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>(), 0, 2));
        Check(hammer.DisplayAmount == 0, "Replays do not count until final replay");
        for (var n = 1; n <= 9; n++)
        {
            await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>()));
            Check(hammer.DisplayAmount == n % 3, "Counter repeats each group of three: " + n);
            Check(enemy.CurrentHp == 10000 - 6 * (n / 3) && enemy.GetPowerAmount<WeakPower>() == n / 3,
                "Every third attack deals six damage and one Weak without a turn limit: " + n);
        }
        Check(changes >= 13 && hammer.Status == RelicStatus.Normal, "Repeated procs publish UI updates and do not disable the hammer");
        for (var n = 0; n < 2; n++) await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>()));
        Check(hammer.DisplayAmount == 2 && hammer.Status == RelicStatus.Active, "Two attacks highlight the upcoming hammer proc");
        await hammer.BeforeSideTurnStart(context, CombatSide.Enemy, [enemy], state);
        await Start(hammer);
        Check(hammer.DisplayAmount == 2, "Neither enemy nor owner turn clears incomplete attack groups");
        await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>()));
        Check(hammer.DisplayAmount == 0 && enemy.CurrentHp == 9976 && enemy.GetPowerAmount<WeakPower>() == 4,
            "Third attack across the turn boundary procs normally");
        await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>()));
        await hammer.AfterCombatEnd(null!); await hammer.BeforeCombatStart();
        Check(hammer.DisplayAmount == 0 && hammer.Status == RelicStatus.Normal, "A new combat clears leftover attacks");
        Reset(); hammer = Add<GeneralAncientHammer>(); await PowerCmd.Apply<GeneralKnowledgePower>(context, player.Creature, 100, player.Creature, null);
        await CreatureCmd.GainBlock(enemy, 5, ValueProp.Unpowered, null);
        for (var n = 0; n < 3; n++) await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>()));
        Check(enemy.CurrentHp == 9993 && enemy.Block == 0, "Knowledge doubles hammer's six damage; enemy block still applies");
        Reset(); hammer = Add<GeneralAncientHammer>(); var secondEnemy = SpellCombatChecks.AddEnemy(state);
        secondEnemy.SetMaxHpInternal(10000); secondEnemy.SetCurrentHpInternal(10000);
        for (var n = 0; n < 3; n++) await hammer.AfterCardPlayedLate(context, Play(Card<GeneralStrike>()));
        Check(enemy.CurrentHp == 9994 && secondEnemy.CurrentHp == 9994 && enemy.GetPowerAmount<WeakPower>() == 1
            && secondEnemy.GetPowerAmount<WeakPower>() == 1, "Hammer damages and weakens every live target");

        Reset(); var crystal = Add<GeneralAnurianCrystal>(); var crystalEvents = 0; crystal.DisplayAmountChanged += () => crystalEvents++;
        var fire = Card<GeneralRainOfFire>();
        await fire.AfterCardPlayed(context, Play(fire, 0, 2, GeneralCooldownPile.Cooldown));
        Check(fire.RemainingCooldown == 0 && crystal.Status == RelicStatus.Normal, "Nonfinal replay does not start/discount cooldown");
        await fire.AfterCardPlayed(context, Play(fire, 1, 2, GeneralCooldownPile.Cooldown));
        Check(fire.RemainingCooldown == 2 && !crystal.ShowCounter && crystal.Status == RelicStatus.Disabled && crystalEvents == 0, "First real cooldown gets one reduction without numeric counter updates");
        var fire2 = Card<GeneralRainOfFire>();
        await fire2.AfterCardPlayed(context, Play(fire2, pile: GeneralCooldownPile.Cooldown));
        Check(fire2.RemainingCooldown == 3, "Second spell keeps its normal cooldown");
        await Start(crystal);
        Check(crystal.Status == RelicStatus.Normal && !crystal.ShowCounter, "Owner turn refreshes crystal opportunity without a number");
        var fire3 = Card<GeneralRainOfFire>();
        await fire3.AfterCardPlayed(context, Play(fire3, pile: PileType.Exhaust));
        Check(crystal.Status == RelicStatus.Normal && fire3.RemainingCooldown == 0, "Exhausted spell consumes no crystal opportunity");
        // Crystal is invoked only on the real cooldown-entry path; use its stable integration point to inspect thresholds.
        var reduce = typeof(GeneralAnurianCrystal).GetMethod("ReduceCooldown", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Check((int)reduce.Invoke(crystal, [fire3, 1])! == 1 && crystal.Status == RelicStatus.Normal, "Cooldown one neither changes nor consumes opportunity");
        Check((int)reduce.Invoke(crystal, [fire3, 3])! == 2 && crystal.Status == RelicStatus.Disabled, "Cooldown three discounts to two");
        Reset(); crystal = Add<GeneralAnurianCrystal>(); fire = Card<GeneralRainOfFire>();
        await fire.AfterCardPlayed(context, Play(fire, pile: GeneralCooldownPile.Cooldown));
        await CardPileCmd.Add(fire, GeneralCooldownPile.Cooldown);
        await Hook.BeforeHandDraw(state, player, context);
        await Hook.BeforeHandDraw(state, player, context);
        Check(fire.RemainingCooldown == 0 && fire.Pile == player.PlayerCombatState!.DrawPile && fire.CooldownTurns == 3,
            "Discounted real copy returns after two turns; printed base cooldown remains three");

        async Task BeginEnergyTurn()
        {
            player.PlayerCombatState!.ResetEnergy();
            await Hook.AfterEnergyReset(state, player);
        }
        foreach (var kind in Enum.GetValues<GeneralTowerKind>())
        {
            Reset(); var currentGem = Add<GeneralSunGem>();
            await currentGem.BeforeCombatStart(); await BeginEnergyTurn();
            var energy = player.PlayerCombatState!.Energy;
            await GeneralTowerCmd.Build(context, player, kind, null);
            Check(player.PlayerCombatState.Energy == energy + 1 && currentGem.Status == RelicStatus.Disabled
                && !currentGem.ShowCounter && enemy.CurrentHp == (kind == GeneralTowerKind.Artillery ? 9996 : 10000), "First construction grants one energy; cannon alone deals build damage: " + kind);
            await GeneralTowerCmd.Build(context, player, kind, null);
            Check(player.PlayerCombatState.Energy == energy + 1, "Another upgrade this turn grants no further energy: " + kind);
            player.PlayerCombatState.IncrementTurnNumber(); await BeginEnergyTurn();
            energy = player.PlayerCombatState.Energy;
            await GeneralTowerCmd.Build(context, player, kind, null);
            Check(GeneralTowerCmd.Get(player, kind)!.Level == 3 && player.PlayerCombatState.Energy == energy + 1,
                "Next owner turn's actual upgrade grants energy: " + kind);
            player.PlayerCombatState.IncrementTurnNumber(); await BeginEnergyTurn(); energy = player.PlayerCombatState.Energy;
            await GeneralTowerCmd.Build(context, player, kind, null);
            Check(player.PlayerCombatState.Energy == energy && currentGem.Status == RelicStatus.Normal,
                "At max level failed construction preserves energy and opportunity: " + kind);
            await GeneralTowerCmd.RecordAction(context, player, kind);
            Check(player.PlayerCombatState.Energy == energy && currentGem.Status == RelicStatus.Normal && enemy.CurrentHp == (kind == GeneralTowerKind.Artillery ? 9976 : 10000),
                "Tower actions no longer proc Sun Gem: " + kind);
        }
        Reset(); var gem = Add<GeneralSunGem>(); var gemEvents = 0; gem.DisplayAmountChanged += () => gemEvents++;
        await gem.BeforeCombatStart(); await BeginEnergyTurn();
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
        Check(player.PlayerCombatState!.Energy == player.PlayerCombatState.MaxEnergy + 1 && gemEvents == 0,
            "Different tower kinds share a single energy reward and publish no numeric event");
        for (var i = 0; i < 2; i++) await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
        player.PlayerCombatState.IncrementTurnNumber(); await BeginEnergyTurn();
        await GeneralTowerCmd.SelectBranch(context, player, GeneralTowerBranch.Rangers, null);
        Check(GeneralTowerCmd.Get(player, GeneralTowerKind.Archers)!.Level == 4 && player.PlayerCombatState.Energy == player.PlayerCombatState.MaxEnergy + 1,
            "Actual III to IV unlock upgrade grants energy");
        player.PlayerCombatState.IncrementTurnNumber(); await BeginEnergyTurn();
        await GeneralTowerCmd.SelectBranch(context, player, GeneralTowerBranch.Musketeers, null);
        Check(player.PlayerCombatState.Energy == player.PlayerCombatState.MaxEnergy && gem.Status == RelicStatus.Normal,
            "Switching IV branch at the same level does not grant energy or consume the opportunity");
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
        Check(player.PlayerCombatState.Energy == player.PlayerCombatState.MaxEnergy + 1, "Successful other tower upgrade still gets the preserved reward");
        foreach (var isUpgraded in new[] { false, true })
        {
            Reset(); Selector.Index = 0;
            RelicModel tear = isUpgraded ? Add<GeneralCorruptedElynieTear>() : Add<GeneralElynieTear>();
            gem = Add<GeneralSunGem>();
            await tear.BeforeCombatStart(); await gem.BeforeCombatStart();
            await Start(tear); await Start(gem);
            Check(player.PlayerCombatState!.Energy == 0, "Prebuild energy waits for the native reset: " + isUpgraded);
            await BeginEnergyTurn();
            Check(player.PlayerCombatState.Energy == player.PlayerCombatState.MaxEnergy + 1 && gem.Status == RelicStatus.Disabled,
                "One or two starter prebuilds reward energy once after reset regardless of relic hook order: " + isUpgraded);
            await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
            Check(player.PlayerCombatState.Energy == player.PlayerCombatState.MaxEnergy + 1, "First-turn card build cannot double-proc after starter prebuild");
            await Hook.AfterEnergyReset(state, player);
            Check(player.PlayerCombatState.Energy == player.PlayerCombatState.MaxEnergy + 1, "Repeated reset hook does not pay a queued reward twice");
        }
        Reset(); gem = Add<GeneralSunGem>(); await gem.BeforeCombatStart(); await Start(gem);
        Selector.Index = 0; await Start(Add<GeneralElynieTear>()); await BeginEnergyTurn();
        Check(player.PlayerCombatState!.Energy == player.PlayerCombatState.MaxEnergy + 1, "Reverse relic order also preserves starter reward");
        Reset(); player.PlayerCombatState!.Phase = PlayerTurnPhase.Play; player.PlayerCombatState.ResetEnergy();
        gem = Add<GeneralSunGem>(); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
        Check(player.PlayerCombatState.Energy == player.PlayerCombatState.MaxEnergy + 1, "Mid-turn acquisition rewards construction immediately");
        Reset(); Selector.Index = 0;
        foreach (var kind in Enum.GetValues<GeneralTowerKind>()) await GeneralTowerCmd.Build(context, player, kind, null);
        await Start(Add<GeneralCorruptedElynieTear>());
        Check(Enum.GetValues<GeneralTowerKind>().All(k => GeneralTowerCmd.Get(player, k)!.Level == 1), "Full tower slots leave starter harmless, never upgrade");
        Reset(); var owner = player; hammer = Add<GeneralAncientHammer>(); gem = Add<GeneralSunGem>(); crystal = Add<GeneralAnurianCrystal>();
        var other = SpellCombatChecks.MakePlayer(2); state.AddPlayer(other); other.ResetCombatState();
        var foreignAttack = state.CreateCard(ModelDb.Card<GeneralStrike>(), other);
        for (var i = 0; i < 3; i++) await hammer.AfterCardPlayedLate(context, Play(foreignAttack));
        await GeneralTowerCmd.Build(context, other, GeneralTowerKind.Archers, null);
        Check(hammer.DisplayAmount == 0 && gem.Status == RelicStatus.Normal && crystal.Status == RelicStatus.Normal
            && owner.PlayerCombatState!.Energy == 0, "Other player's attacks and construction cannot consume owner relics");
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

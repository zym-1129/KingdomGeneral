using System.Reflection;
using KingdomGeneral.Cards;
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
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;

internal static class SoloCardCombatChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        var context = new ThrowingPlayerChoiceContext();
        using var selector = MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new Selector());
        var (state, player, enemy) = SpellCombatChecks.MakeCombat();
        T New<T>(bool upgraded = false) where T : CardModel
        {
            var card = (T)state.CreateCard(ModelDb.Card<T>(), player);
            if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
            return card;
        }
        void Check(bool passed, string reason) { if (!passed) throw new InvalidOperationException(reason); cases++; }
        void Reset()
        { (state, player, enemy) = SpellCombatChecks.MakeCombat(); enemy.SetMaxHpInternal(10000); enemy.SetCurrentHpInternal(10000); }
        void Fill()
        {
            for (var i = 0; i < 12; i++) player.PlayerCombatState!.DrawPile.AddInternal(New<GeneralStrike>());
        }
        async Task Cast(CardModel card, Creature? target = null)
        {
            if (card.Pile is null) player.PlayerCombatState!.PlayPile.AddInternal(card);
            var result = (CardLocation)card.GetType().GetMethod("GetResultLocationForCardPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(card, null)!;
            var play = new CardPlay { Card = card, Player = player, Target = target, ResultPile = result.pileType,
                Resources = default, IsAutoPlay = false, PlayIndex = 0, PlayCount = 1 };
            await Hook.BeforeCardPlayed(state, play);
            await (Task)card.GetType().GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(card, [context, play])!;
            CombatManager.Instance.History.CardPlayFinished(state, play);
            await Hook.AfterCardPlayed(state, context, play);
            if (result.pileType != PileType.None) await CardPileCmd.Add(card, result.pileType);
        }
        async Task Troops(int count = 2)
        { for (var i = 0; i < count; i++) await GeneralSoldierCmd.Summon(context, player, 1); }
        async Task Activate(GeneralTowerBranch branch)
        {
            for (var i = 0; i < 3; i++) await GeneralTowerCmd.Build(context, player, branch.Kind(), null);
            await GeneralTowerCmd.SelectBranch(context, player, branch, null);
        }
        foreach (var upgraded in new[] { false, true })
        for (var towers = 0; towers <= 4; towers++)
        {
            Reset(); Fill();
            foreach (var kind in Enum.GetValues<GeneralTowerKind>().Take(towers))
                await GeneralTowerCmd.Build(context, player, kind, null);
            var energy = player.PlayerCombatState!.Energy;
            var merchant = New<GeneralQuickCast>(upgraded);
            await Cast(merchant);
            Check(player.PlayerCombatState.Energy == energy + towers, "Merchant Guild energy for each of four tower kinds");
            Check(player.PlayerCombatState.Hand.Cards.Count == towers + (upgraded ? 1 : 0),
                "Merchant Guild independently draws one extra on upgrade for tower count " + towers);
            Check(merchant.EnergyCost.GetWithModifiers(CostModifiers.None) == 2 && merchant.Pile?.Type == PileType.Discard,
                "Merchant Guild costs two and reusable");
        }
        foreach (var upgraded in new[] { false, true })
        foreach (var branch in new[] { GeneralTowerBranch.Rangers, GeneralTowerBranch.Musketeers, GeneralTowerBranch.ArcaneArchers })
        foreach (var volley in new[] { false, true })
        {
            Reset(); await Activate(branch);
            CardModel card = volley ? New<GeneralArrowVolley>(upgraded) : New<GeneralFinishingFire>(upgraded);
            var actions = volley ? upgraded ? 3 : 2 : upgraded ? 5 : 4;
            await Cast(card, enemy);
            var burst = branch == GeneralTowerBranch.Musketeers ? actions / 3 * 18
                : branch == GeneralTowerBranch.ArcaneArchers ? actions / 2 * 8 : 0;
            Check(enemy.CurrentHp == 10000 - actions * 4 - burst - (volley ? upgraded ? 8 : 6 : 0),
                $"Tower command executes one base action per count and advances periodic bursts: {branch}, volley={volley}, upgraded={upgraded}");
            Check(enemy.GetPowerAmount<PoisonPower>() == (branch == GeneralTowerBranch.Rangers ? actions : 0)
                && enemy.GetPowerAmount<StrengthPower>() == 0,
                "Ranger commanded attacks each add one poison without advancing turn-based Strength reduction");
            if (branch == GeneralTowerBranch.ArcaneArchers)
                Check(enemy.GetPowerAmount<WeakPower>() == actions / 2 + (volley ? 0 : upgraded ? 3 : 2),
                    "Arcane bursts add one Weak each, plus Finishing fire's separate card debuff");
        }
        foreach (var upgraded in new[] { false, true })
        {
            Reset(); await Activate(GeneralTowerBranch.Sorcerer);
            await Cast(New<GeneralAirFirst>(upgraded), enemy);
            Check(enemy.CurrentHp == 10000 - (upgraded ? 6 : 4) - 8 && enemy.GetPowerAmount<DexterityPower>() == -1
                && enemy.GetPowerAmount<GeneralCursePower>() == 1,
                "Mage command executes strengthened base attack and attached Sorcerer debuffs once");
            Reset(); await Activate(GeneralTowerBranch.Mausoleum);
            await Cast(New<GeneralAirFirst>(upgraded), enemy);
            Check(GeneralSoldierCmd.Active(player).Count == 0, "First Mausoleum commanded action does not recruit early");
            await Cast(New<GeneralAirFirst>(upgraded), enemy);
            Check(GeneralSoldierCmd.Active(player).Count == 1 && enemy.GetPowerAmount<DexterityPower>() == -2
                && enemy.CurrentHp == 10000 - 2 * ((upgraded ? 6 : 4) + 8),
                "Two commanded base mage attacks advance Mausoleum recruitment exactly once");
            Reset(); await Activate(GeneralTowerBranch.BlazingGem);
            await Cast(New<GeneralAirFirst>(upgraded), enemy); await Cast(New<GeneralAirFirst>(upgraded), enemy);
            Check(enemy.CurrentHp == 10000 - 2 * (upgraded ? 6 : 4) - 8 - 14 && enemy.GetPowerAmount<DexterityPower>() == -2,
                "Commanded Gem rays use current base attack and advance same-target charge normally");
        }
        Check(New<GeneralBuildArchers>().Type == CardType.Attack && New<GeneralBuildArchers>().TargetType == TargetType.RandomEnemy,
            "Archer construction is a random-target attack");
        Check(New<GeneralBuildArtillery>().Type == CardType.Attack && New<GeneralBuildArtillery>().TargetType == TargetType.AllEnemies,
            "Artillery construction is an all-enemy attack");
        Check(ModelDb.Enchantment<Instinct>().CanEnchantCardType(New<GeneralFrozenFront>().Type),
            "Native Instinct accepts Ice spike's attack type");
        // Execute every new card in both states with real command/choice hooks.
        // This catches missing ModelDb dependencies, invalid pile destinations,
        // unformatted selection prompts and accidentally incomplete dispatch.
        foreach (var prototype in ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().AllCards.OfType<GeneralActionCard>())
        foreach (var upgraded in new[] { false, true })
        {
            Reset(); Fill(); await Troops();
            foreach (var kind in Enum.GetValues<GeneralTowerKind>()) await GeneralTowerCmd.Build(context, player, kind, null);
            await GeneralHeroCmd.Switch(context, player, GeneralHero.Gerald, null);
            player.PlayerCombatState!.DiscardPile.AddInternal(New<GeneralDefend>());
            player.PlayerCombatState.DiscardPile.AddInternal(New<GeneralStrike>());
            player.PlayerCombatState.Hand.AddInternal(New<GeneralRainOfFire>());
            player.PlayerCombatState.DrawPile.AddInternal(New<GeneralSmartTargeting>());
            var cooling = New<GeneralLightningBolt>(); typeof(GeneralSpellCard).GetProperty("RemainingCooldown")!.SetValue(cooling, 1);
            await CardPileCmd.Add(cooling, GeneralCooldownPile.Cooldown);
            var card = state.CreateCard(prototype, player);
            if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
            try { await Cast(card, enemy); }
            catch (Exception ex) { throw new InvalidOperationException($"Execution failed: {prototype.DesignId}, upgraded={upgraded}", ex); }
            Check(card is GeneralSpellCard { CooldownTurns: > 0 } ? card.Pile?.Type == GeneralCooldownPile.Cooldown
                : card.Pile?.Type != GeneralCooldownPile.Cooldown, "Only actual spells enter cooldown: " + prototype.DesignId);
        }
        foreach (var upgraded in new[] { false, true })
        {
            Reset(); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
            await Cast(New<GeneralDefend>());
            await Cast(New<GeneralBuildArchers>(upgraded));
            await Cast(New<GeneralBuildArtillery>(upgraded));
            Check(enemy.GetPowerAmount<DexterityPower>() == 0,
                "Attack builders do not advance the second-skill mage trigger");
            await Cast(New<GeneralDefend>());
            Check(enemy.GetPowerAmount<DexterityPower>() == -1,
                "Mage fires on the actual second skill after attack builders");
            Reset(); await GeneralHeroCmd.Switch(context, player, GeneralHero.Dianyun, null);
            var gold = player.Gold; await Cast(New<GeneralBuildArchers>(upgraded));
            Check(player.Gold == gold + 7,
                "Archer construction's direct attack earns Dianyun's once-per-turn gold");
            Reset(); await Cast(New<GeneralBuildArchers>(upgraded));
            Check(enemy.CurrentHp == 9992 && player.Creature.GetPowerAmount<GeneralArcherTowerPower>() == 1,
                "Archer construction hits twice and then triggers newly built tower once as an attack card");
            Reset(); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Artillery, null);
            await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Artillery, null);
            await CreatureCmd.GainBlock(enemy, 100, ValueProp.Unpowered, null);
            await Cast(New<GeneralBuildArtillery>(upgraded));
            Check(enemy.CurrentHp == 9974 && enemy.Block == 88 && player.Creature.GetPowerAmount<GeneralArtilleryTowerPower>() == 3,
                "Construction attack benefits from pre-existing II cannon bonus and penetration before upgrading");
            foreach (var hero in new[] { false, true })
            {
                Reset(); Fill(); await Troops();
                if (hero) await GeneralHeroCmd.Switch(context, player, GeneralHero.Gerald, null);
                var rally = New<GeneralRally>(upgraded); await Cast(rally, enemy);
                Check(enemy.CurrentHp == 9996 && player.PlayerCombatState!.Hand.Cards.Count == (hero ? upgraded ? 2 : 1 : 0)
                    && rally.EnergyCost.GetWithModifiers(CostModifiers.All) == 1,
                    "Rally commands two attacks per troop and one energy; only conditional draw upgrades");
            }
            foreach (var strength in new[] { 0, 5 })
            foreach (var instinct in new[] { false, true })
            foreach (var knowledge in new[] { 0, 50, 100 })
            {
                Reset(); var ice = New<GeneralFrozenFront>(upgraded);
                if (strength > 0) await PowerCmd.Apply<StrengthPower>(context, player.Creature, strength, player.Creature, null);
                if (instinct) ice.EnchantInternal(ModelDb.Enchantment<Instinct>().ToMutable(), 1);
                if (knowledge > 0) await PowerCmd.Apply<GeneralKnowledgePower>(context, player.Creature, knowledge, player.Creature, null);
                await Cast(ice, enemy);
                // Native Hook.ModifyDamage applies enchantment before additive
                // combat powers (Strength), then applies combat multipliers.
                var expected = (int)(((upgraded ? 1500m : 1000m) * (instinct ? 2m : 1m) + strength) * (1m + knowledge / 100m));
                Check(enemy.CurrentHp == 10000 - expected,
                    $"Ice spike native additive/multiplicative modifiers: upgrade={upgraded}, Strength={strength}, Instinct={instinct}, Knowledge={knowledge}, expected={expected}, actual={10000-enemy.CurrentHp}");
            }
            Reset(); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
            await Cast(New<GeneralArrowVolley>(upgraded), enemy);
            Check(enemy.CurrentHp == 10000 - (upgraded ? 8 : 6) - 2 * (upgraded ? 3 : 2), "Double arrows includes one normal trigger plus one/two commanded triggers");
            Reset(); await Troops(3);
            var energy = player.PlayerCombatState!.Energy;
            await Cast(New<GeneralFieldSupplies>(upgraded));
            Check(player.Creature.Block == (upgraded ? 9 : 6) && player.PlayerCombatState.Energy == energy + 3, "Rations supplies current-turn energy per live soldier");
            Reset(); await Troops();
            await Cast(New<GeneralShieldBash>(upgraded));
            var troop = GeneralSoldierCmd.Active(player)[0];
            await PowerCmd.Apply<WeakPower>(context, troop, 2, null, null);
            await PowerCmd.Apply<VulnerablePower>(context, enemy, 2, null, null);
            await GeneralSoldierCmd.Attack(context, troop, enemy);
            Check(enemy.CurrentHp == 10000 - (upgraded ? 7 : 6), "Troop Strength participates, own Weak ignored, target Vulnerable retained");
            Reset(); await Troops();
            await Cast(New<GeneralBraveCharge>(upgraded), enemy);
            Check(enemy.CurrentHp == 10000 - (upgraded ? 18 : 12), "Blade dance repeats twice/thrice for each soldier");
            Reset(); await Cast(New<GeneralBuildArtillery>(upgraded));
            Check(enemy.CurrentHp == 9990 && player.Creature.GetPowerAmount<GeneralArtilleryTowerPower>() == 1, "Cannon construction six attack then four build damage");
            Reset(); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Artillery, null);
            await Cast(New<GeneralArtilleryCover>(upgraded));
            Check(enemy.CurrentHp == 9996 - (upgraded ? 20 : 16) && enemy.GetPowerAmount<GeneralBurnPower>() == (upgraded ? 9 : 6), "Furnace applies tower bonus and conditional extra burn after cannon construction");
            Reset(); await Cast(New<GeneralFrozenFront>(upgraded), enemy);
            Check(enemy.CurrentHp == (upgraded ? 8500 : 9000), "Ice spike uses actual enemy maximum life percentage");
            Reset(); Fill(); await Cast(New<GeneralScoutReport>(upgraded));
            Check(player.PlayerCombatState!.Hand.Cards.Count == (upgraded ? 4 : 3) && player.Creature.GetPowerAmount<VigorPower>() == (upgraded ? 3 : 2), "Falconer draws and grants native Vigor");
            Reset(); Fill(); await Cast(New<GeneralTacticalRetreat>(upgraded));
            Check(player.Creature.Block == (upgraded ? 14 : 10) && player.PlayerCombatState!.DiscardPile.Cards.Count == 3
                && player.PlayerCombatState.Hand.Cards.Count == 0, "Perfect parry draws then discards exactly two");
            Reset(); await Troops();
            foreach (var unit in GeneralSoldierCmd.Active(player)) unit.SetCurrentHpInternal(1);
            await Cast(New<GeneralGarrison>(upgraded));
            Check(GeneralSoldierCmd.Active(player).All(t => t.CurrentHp == 3 && t.Block == (upgraded ? 5 : 3)), "Sanctuary heals and blocks each soldier independently");
            var first = GeneralSoldierCmd.Active(player)[0];
            await CreatureCmd.Damage(context, player.Creature, player.Creature.Block + 4, ValueProp.Move, enemy, null, null);
            Check(first.CurrentHp == (upgraded ? 3 : 2) && first.Block == (upgraded ? 1 : 0), "Redirected attack consumes troop block after General block");
        }
        Reset(); player.Gold = 2; await Cast(New<GeneralRebuildLine>());
        Check(player.Gold == 0 && GeneralSoldierCmd.Active(player).Count == 3, "Insufficient gold still recruits three");
        var retired = GeneralSoldierCmd.Active(player).ToArray(); await Cast(New<GeneralRebuildLine>());
        Check(GeneralSoldierCmd.Active(player).Count == 3 && retired.All(t => t.IsAlive && !state.ContainsCreature(t)), "Zero gold repeated recruitment retires oldest without death");
        Reset(); await Cast(New<GeneralHeroRotation>());
        await GeneralHeroCmd.Switch(context, player, GeneralHero.Eridan, null);
        await GeneralHeroCmd.Switch(context, player, GeneralHero.Denas, null);
        Check(GeneralHeroCmd.All(player).Select(p => p.Hero).SequenceEqual(new[] { GeneralHero.Eridan, GeneralHero.Denas }), "Dual mode maintains two distinct heroes in arrival order");
        await GeneralHeroCmd.Switch(context, player, GeneralHero.Eridan, null);
        await GeneralHeroCmd.Switch(context, player, GeneralHero.Nivus, null);
        Check(GeneralHeroCmd.All(player).Select(p => p.Hero).SequenceEqual(new[] { GeneralHero.Denas, GeneralHero.Nivus }), "Same hero does not refresh order, next new hero replaces oldest");
        await Troops(1);
        Check(GeneralSoldierCmd.Active(player)[0].MaxHp == 9, "Denas works while second hero coexists");
        await Cast(New<GeneralLightningBolt>(), enemy);
        Check(enemy.CurrentHp == 9980, "Second resident Nivus adds spell damage");
        Reset(); Fill();
        var spell0 = New<GeneralRainOfFire>(); player.PlayerCombatState!.Hand.AddInternal(spell0);
        await Cast(New<GeneralRoyalReserves>());
        Check(spell0.EnergyCost.GetWithModifiers(CostModifiers.All) == 0, "Research sets selected actual hand spell to zero for combat");
        await Cast(spell0);
        await Hook.BeforeHandDraw(state, player, context); await Hook.BeforeHandDraw(state, player, context); await Hook.BeforeHandDraw(state, player, context);
        Check(spell0.Pile?.Type == PileType.Draw && spell0.EnergyCost.GetWithModifiers(CostModifiers.All) == 0, "Research cost survives actual cooldown return");
        Reset(); await Cast(New<GeneralSpellCoordination>());
        var rain = New<GeneralRainOfFire>(); await Cast(rain);
        Check(rain.EnergyCost.GetWithModifiers(CostModifiers.All) == 1, "Restock decreases used actual spell cost after use");
        await Hook.BeforeHandDraw(state, player, context); await Hook.BeforeHandDraw(state, player, context); await Hook.BeforeHandDraw(state, player, context);
        await Cast(rain);
        Check(rain.EnergyCost.GetWithModifiers(CostModifiers.All) == 0, "Second use further reduces same spell");
        Reset(); rain = New<GeneralRainOfFire>(); await Cast(rain);
        await Cast(New<GeneralTimeDispatch>(true));
        Check(rain.Pile?.Type == PileType.Hand && rain.RemainingCooldown == 0 && rain.EnergyCost.GetWithModifiers(CostModifiers.All) == 0
            && !player.Creature.HasPower<GeneralCooldownPower>(), "Gnome returns same spell, clears cooldown and discounts this turn");
        rain.EnergyCost.EndOfTurnCleanup();
        Check(rain.EnergyCost.GetWithModifiers(CostModifiers.All) == 2, "Gnome temporary discount expires without changing combat base");
        await Cast(rain);
        Check(rain.RemainingCooldown == 3, "Returned spell can start a fresh full cooldown");
        Reset(); Fill(); await Cast(New<GeneralUnitedFront>());
        var baseline = player.PlayerCombatState!.Energy;
        foreach (var kind in Enum.GetValues<GeneralTowerKind>()) await GeneralTowerCmd.RecordAction(context, player, kind);
        Check(player.PlayerCombatState.Energy == baseline && player.PlayerCombatState.Hand.Cards.Count == 0, "Tower actions alone do not trigger United front or grant old rewards");
        foreach (var kind in Enum.GetValues<GeneralTowerKind>()) await GeneralTowerCmd.RecordAction(context, player, kind);
        Check(player.PlayerCombatState.Energy == baseline, "Repeated tower actions cannot recurse into United front");
        Reset(); await Cast(New<GeneralUnitedFront>());
        var hpFront = enemy.CurrentHp;
        await Cast(New<GeneralBuildArchers>());
        Check(enemy.CurrentHp == hpFront - 6 - 2 - 2, "United front: arrow builder hits twice for three and commands one tier-I arrow plus natural attack trigger");
        await Cast(New<GeneralBuildBarracks>());
        Check(GeneralSoldierCmd.Active(player).Count == 2, "United front: barracks build summons normally, then commands one current soldier");
        hpFront = enemy.CurrentHp;
        await Cast(New<GeneralBuildArtillery>());
        Check(enemy.CurrentHp == hpFront - 6 - 4 - 4, "United front: cannon card hit, construction action and exactly one commanded action");
        Reset(); await Cast(New<GeneralUnitedFront>());
        hpFront = enemy.CurrentHp;
        Fill(); await Cast(New<GeneralBuildMages>());
        Check(enemy.CurrentHp == hpFront - 4, "United front: mage builder commands tier-I ray without requiring second skill");
        Reset(); await Cast(New<GeneralUnitedFront>());
        await Activate(GeneralTowerBranch.Musketeers);
        hpFront = enemy.CurrentHp;
        await Cast(New<GeneralMusketeerGarrison>());
        Check(enemy.CurrentHp == hpFront - 4, "United front: capped IV branch card still commands its tower once");
        await Cast(New<GeneralMusketeerGarrison>());
        await Cast(New<GeneralMusketeerGarrison>());
        Check(enemy.CurrentHp == hpFront - 12 - 18, "United front extra shots advance IV counter normally without recursion");
        await Cast(New<GeneralUnitedFront>());
        hpFront = enemy.CurrentHp;
        await Cast(New<GeneralMusketeerGarrison>());
        Check(enemy.CurrentHp == hpFront - 8, "Two United front stacks command two basic actions per tower card");
        Reset(); await Cast(New<GeneralShieldwallDrills>()); await Troops(1);
        var armored = GeneralSoldierCmd.Active(player).Single();
        Check(armored.MaxHp == 6 && armored.CurrentHp == 6 && player.Creature.Block == 0, "Fine armor applies only to future recruits, no immediate General block");
        await player.Creature.GetPower<GeneralFineArmorPower>()!.AfterPlayerTurnStart(context, player);
        Check(armored.Block == 3, "Fine armor blocks each soldier at turn start");
        Reset(); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
        await Cast(New<GeneralBattlefieldAcademy>());
        await player.Creature.GetPower<GeneralArcherTowerPower>()!.Act(context);
        await player.Creature.GetPower<GeneralArcherTowerPower>()!.Act(context);
        Check(enemy.GetPowerAmount<GeneralBleedPower>() == 4, "Every commanded arrow action bleeds its living target");
        Reset(); Fill(); await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Artillery, null);
        await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Mages, null);
        await Cast(New<GeneralRuneResonance>());
        await Cast(New<GeneralForTheKingdom>());
        var hp = enemy.CurrentHp;
        await player.Creature.GetPower<GeneralMageTowerPower>()!.Act(context);
        Check(enemy.CurrentHp == hp - 18, "Mage base plus magic bonus plus temporary universal tower bonus");
        await CreatureCmd.Damage(context, enemy, 10, ValueProp.Move, player.Creature, New<GeneralRainOfFire>(), null);
        Check(enemy.CurrentHp == hp - 46, "Universal tower bonus increases cannon contribution only once");
        foreach (var upgraded in new[] { false, true })
        {
            Reset(); await Cast(New<GeneralRoyalArsenal>(upgraded));
            await Cast(New<GeneralRoyalArsenal>(upgraded));
            Check(player.Creature.Powers.OfType<GeneralKnowledgePower>().Count() == 1 && player.Creature.GetPowerAmount<GeneralKnowledgePower>() == (upgraded ? 100 : 50), "Knowledge repeated casts never stack");
            await Cast(New<GeneralStrike>(), enemy);
            Check(enemy.CurrentHp == 10000 - (upgraded ? 12 : 9), "Knowledge scales direct General attacks");
            await Troops(1); hp = enemy.CurrentHp;
            await GeneralSoldierCmd.Attack(context, GeneralSoldierCmd.Active(player)[0], enemy);
            Check(enemy.CurrentHp == hp - (upgraded ? 2 : 1), "Knowledge scales soldier damage");
            await PowerCmd.Apply<GeneralBurnPower>(context, enemy, 4, player.Creature, null); hp = enemy.CurrentHp;
            await enemy.GetPower<GeneralBurnPower>()!.AfterSideTurnStart( CombatSide.Enemy, [enemy], state);
            Check(enemy.CurrentHp == hp - (upgraded ? 8 : 6) && enemy.GetPowerAmount<GeneralBurnPower>() == 4, "Knowledge scales burn HP loss without altering stacks");
            await PowerCmd.Apply<GeneralBleedPower>(context, enemy, 6, player.Creature, null); hp = enemy.CurrentHp;
            await enemy.GetPower<GeneralBleedPower>()!.BeforeSideTurnEnd(context, CombatSide.Enemy, [enemy]);
            Check(enemy.CurrentHp == hp - (upgraded ? 12 : 9), "Knowledge scales bleed independently");
            await PowerCmd.Apply<PoisonPower>(context, enemy, 4, player.Creature, null); hp = enemy.CurrentHp;
            Check(enemy.GetPower<PoisonPower>()!.CalculateTotalDamageNextTurn() == (upgraded ? 8 : 6), "Native poison preview includes Knowledge source multiplier");
            await enemy.GetPower<PoisonPower>()!.Trigger();
            Check(enemy.CurrentHp == hp - (upgraded ? 8 : 6) && enemy.GetPowerAmount<PoisonPower>() == 3, "Knowledge scales native poison and keeps normal decrement");
            var ownHp = player.Creature.CurrentHp; Fill();
            await Cast(New<GeneralStopClickingSheep>());
            Check(player.Creature.CurrentHp == ownHp - 2, "Knowledge never increases own HP payment");
        }
        Reset(); await Cast(New<GeneralRoyalArsenal>()); await Cast(New<GeneralRoyalArsenal>(true)); await Cast(New<GeneralRoyalArsenal>());
        Check(player.Creature.GetPowerAmount<GeneralKnowledgePower>() == 100 && player.Creature.Powers.OfType<GeneralKnowledgePower>().Count() == 1,
            "Upgraded Knowledge replaces weaker percentage; weaker replay cannot stack or downgrade");
        SpellCombatChecks.SetTurnState(null);
        return cases;
    }
    private sealed class Selector : ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect) => Task.FromResult(options.Take(maxSelect));
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<CardRewardAlternative> alternatives) => throw new NotSupportedException();
    }
}

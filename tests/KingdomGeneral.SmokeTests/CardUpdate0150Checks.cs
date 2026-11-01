using System.Reflection;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class CardUpdate0150Checks
{
    public static async Task<int> Run()
    {
        var checks = 0;
        var context = new ThrowingPlayerChoiceContext();
        void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); checks++; }
        async Task Cast(CardModel card, Creature? target = null)
        {
            card.Owner.PlayerCombatState!.PlayPile.AddInternal(card);
            var result = (CardLocation)card.GetType().GetMethod("GetResultLocationForCardPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(card, null)!;
            var play = new CardPlay { Card = card, Player = card.Owner, Target = target,
                Resources = default, IsAutoPlay = false, PlayCount = 1, PlayIndex = 0, ResultPile = result.pileType };
            await Hook.BeforeCardPlayed(card.Owner.Creature.CombatState!, play);
            await (Task)card.GetType().GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(card, [context, play])!;
            await Hook.AfterCardPlayed(card.Owner.Creature.CombatState!, context, play);
            if (result.pileType != PileType.None) await CardPileCmd.Add(card, result.pileType);
        }
        foreach (var (key, text) in ModelDb.Power<GeneralArcherTowerPower>().Localization.Where(p => p.Item1.EndsWith("description")))
            Check(text.Contains("力量") && text.Contains("易伤") && text.Contains("不受[gold]力量[/gold]和[gold]虚弱[/gold]影响"), "All base and IV arrow hover descriptions use current modifier rules: " + key);
        foreach (var upgraded in new[] { false, true })
        {
            for (var n = 0; n <= 3; n++)
            {
                var (state, p, e) = SpellCombatChecks.MakeCombat();
                for (var i = 0; i < n; i++) await PlayerCmd.AddPet<GeneralMilitia>(p);
                await PowerCmd.Apply<DexterityPower>(context, p.Creature, 3, null, null);
                var card = state.CreateCard(ModelDb.Card<GeneralHoldTheLine>(), p);
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                await Cast(card);
                Check(p.Creature.Block == 6 * (1 + n), "Defensive stance grants separate blocks; Dexterity applies to each grant");
            }
            {
                var (state, p, e) = SpellCombatChecks.MakeCombat();
                var card = state.CreateCard(ModelDb.Card<GeneralWeCanHold>(), p);
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                Check(card.EnergyCost.GetWithModifiers(CostModifiers.All) == (upgraded ? 2 : 3), "Boss quote skill costs 3/2");
                await Cast(card);
                Check(p.Creature.GetPowerAmount<StrengthPower>() == 3 && p.Creature.GetPowerAmount<DexterityPower>() == 3 && p.Creature.Block == 0,
                    "Boss quote grants native Strength/Dexterity instead of block");
            }
            {
                var (state, p, e) = SpellCombatChecks.MakeCombat();
                e.SetMaxHpInternal(1000); e.SetCurrentHpInternal(1000);
                var other = SpellCombatChecks.AddEnemy(state); other.SetMaxHpInternal(1000); other.SetCurrentHpInternal(1000);
                var card = state.CreateCard(ModelDb.Card<GeneralDragonBreath>(), p);
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                await GeneralTowerCmd.Build(context, p, GeneralTowerKind.Artillery, null);
                await PowerCmd.Apply<StrengthPower>(context, p.Creature, 2, null, null);
                e.GainBlockInternal(100); other.GainBlockInternal(100);
                await Cast(card);
                var damage = 5 * ((upgraded ? 8 : 6) + 4 + 2);
                Check(e.CurrentHp == 996 - damage && other.CurrentHp == 996 - damage && e.Block == 100 && other.Block == 100,
                    "Perfect storm hits every target five times, with native per-hit Strength and cannon penetration/bonus");
                Check(((GeneralSpellCard)card).RemainingCooldown == 4, "Perfect storm retains cooldown four");
            }
        }
        foreach (var branch in new[] { GeneralTowerBranch.None, GeneralTowerBranch.Rangers, GeneralTowerBranch.Musketeers, GeneralTowerBranch.ArcaneArchers })
        {
            var (state, p, e) = SpellCombatChecks.MakeCombat();
            e.SetMaxHpInternal(1000); e.SetCurrentHpInternal(1000);
            await PowerCmd.Apply<StrengthPower>(context, p.Creature, 2, null, null);
            await PowerCmd.Apply<WeakPower>(context, p.Creature, 2, null, null);
            await PowerCmd.Apply<VulnerablePower>(context, e, 2, null, null);
            await PowerCmd.Apply<ThornsPower>(context, e, 5, null, null);
            await GeneralTowerCmd.Build(context, p, GeneralTowerKind.Archers, null);
            if (branch != GeneralTowerBranch.None)
            {
                await GeneralTowerCmd.Build(context, p, GeneralTowerKind.Archers, null);
                await GeneralTowerCmd.Build(context, p, GeneralTowerKind.Archers, null);
                await GeneralTowerCmd.SelectBranch(context, p, branch, null);
            }
            var arrow = p.Creature.GetPower<GeneralArcherTowerPower>()!;
            var actions = branch == GeneralTowerBranch.Musketeers ? 3 : 2;
            for (var i = 0; i < actions; i++) await arrow.Act(context);
            var baseDamage = branch == GeneralTowerBranch.None ? 3 : 6;
            var burst = branch == GeneralTowerBranch.Musketeers ? 27 : branch == GeneralTowerBranch.ArcaneArchers ? 12 : 0;
            Check(e.CurrentHp == 1000 - actions * baseDamage - burst, "Every arrow shot and IV burst receives Vulnerable exactly once; Strength/Weak excluded: " + branch);
            Check(p.Creature.CurrentHp == 75, "Arrow retains tower hit ownership/Unpowered flags and does not become a card attack: " + branch);
            if (branch == GeneralTowerBranch.Rangers) Check(e.GetPowerAmount<PoisonPower>() == actions, "Ranger poison remains one per action");
        }
        foreach (var level in new[] { 0, 1, 2, 3, 4 })
        {
            var (state, p, e) = SpellCombatChecks.MakeCombat();
            e.SetMaxHpInternal(1000); e.SetCurrentHpInternal(1000);
            var smart = state.CreateCard(ModelDb.Card<GeneralSmartTargeting>(), p);
            await Cast(smart);
            await Cast(state.CreateCard(ModelDb.Card<GeneralSmartTargeting>(), p));
            Check(p.Creature.GetPowerAmount<GeneralSmartTargetingPower>() == 1, "Smart targeting cannot stack");
            for (var i = 0; i < Math.Min(level, 3); i++) await GeneralTowerCmd.Build(context, p, GeneralTowerKind.Artillery, null);
            if (level == 4) await GeneralTowerCmd.SelectBranch(context, p, GeneralTowerBranch.BattleMecha, null);
            var strike = state.CreateCard(ModelDb.Card<GeneralStrike>(), p);
            var bonus = Math.Min(level, 3) * 4;
            e.GainBlockInternal(100);
            await CreatureCmd.Damage(context, e, 6, ValueProp.Move, p.Creature, strike, null);
            Check(e.CurrentHp == 1000 - (level == 0 ? 0 : level == 1 ? 4 : level == 2 ? 12 : level == 3 ? 24 : 36) && e.Block == 94 - bonus, "Cannon single-target damage bonus scales with actual tower and does not pierce block");
            e.LoseBlockInternal(e.Block);
            var volley = state.CreateCard(ModelDb.Card<GeneralArrowVolley>(), p);
            await Cast(volley, e);
            Check(e.CurrentHp == 1000 - (level == 0 ? 0 : level == 1 ? 4 : level == 2 ? 12 : level == 3 ? 24 : 36) - 2 * (3 + bonus), "Cannon bonus applies to each single-target hit, without triggering T200 missiles");
        }
        Check(!typeof(GeneralCard).Assembly.GetTypes().Any(t => t.Name is "GeneralEngineerDrills" or "GeneralArtillerySpotter" or "GeneralLogisticsPower" or "GeneralShockPower"),
            "Retired card and Power models are absent from runtime registration");
        return checks;
    }
}

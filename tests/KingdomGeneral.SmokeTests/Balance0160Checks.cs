using System.Reflection;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.TestSupport;

internal static class Balance0160Checks
{
    public static async Task<int> Run()
    {
        int checks = 0;
        var context = new ThrowingPlayerChoiceContext();
        using var selector = MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new FirstSelector());
        void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException("0.16: " + reason); checks++; }
        async Task Cast(CardModel card, Creature? target = null)
        {
            await CardPileCmd.Add(card, PileType.Play);
            var result = (CardLocation)card.GetType().GetMethod("GetResultLocationForCardPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(card, null)!;
            var play = new CardPlay { Card = card, Player = card.Owner, Target = target, Resources = default,
                IsAutoPlay = false, PlayCount = 1, PlayIndex = 0, ResultPile = result.pileType };
            await Hook.BeforeCardPlayed(card.CombatState!, play);
            await (Task)card.GetType().GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(card, [context, play])!;
            CombatManager.Instance.History.CardPlayFinished(card.CombatState!, play);
            await Hook.AfterCardPlayed(card.CombatState!, context, play);
            if (result.pileType != PileType.None) await CardPileCmd.Add(card, result.pileType);
            else await CardPileCmd.RemoveFromCombat(card);
            card.EnergyCost.AfterCardPlayedCleanup();
            // Mirror the native CardModel event after cost cleanup, not just OnPlay.
            if (typeof(CardModel).GetField("Played", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(card) is Action played) played();
        }
        foreach (var upgraded in new[] { false, true })
        {
            var (s,p,e) = SpellCombatChecks.MakeCombat();
            T New<T>() where T : CardModel { var c=(T)s.CreateCard(ModelDb.Card<T>(),p); if(upgraded){c.UpgradeInternal();c.FinalizeUpgradeInternal();} return c; }
            var soul=New<GeneralSoulImpact>();
            await PowerCmd.Apply<StrengthPower>(context,p.Creature,2,null,null);
            await Cast(soul);
            Check(e.CurrentHp==100-2*((upgraded?10:7)+2) && e.GetPowerAmount<StrengthPower>()==-(upgraded?2:1),"Soul Impact has two real powered hits, then Strength loss");
            var armor=New<GeneralShieldwallDrills>(); await Cast(armor);
            var troop=(await GeneralSoldierCmd.Summon(context,p,1))!;
            Check(troop.MaxHp==(upgraded?7:6),"Fine Armor enhances new recruits by 3/4");
            await p.Creature.GetPower<GeneralFineArmorPower>()!.AfterPlayerTurnStart(context,p);
            Check(troop.Block==(upgraded?4:3),"Fine Armor grants 3/4 soldier block");
            troop.SetCurrentHpInternal(1); troop.LoseBlockInternal(troop.Block);
            await Cast(New<GeneralDianyun>());
            Check(troop.CurrentHp==(upgraded?5:4) && troop.GetPowerAmount<StrengthPower>()==(upgraded?2:1),"Dianyun heals and grants native soldier Strength");
            (s,p,e)=SpellCombatChecks.MakeCombat();
            var gnome=New<GeneralTimeDispatch>();
            var draw=New<GeneralRainOfFire>(); var discard=New<GeneralLightningBolt>(); var cooling=New<GeneralSoulImpact>(); var exhausted=New<GeneralHolyAegis>();
            await CardPileCmd.Add(draw,PileType.Draw); await CardPileCmd.Add(discard,PileType.Discard);
            typeof(GeneralSpellCard).GetProperty("RemainingCooldown")!.SetValue(cooling,3);
            await CardPileCmd.Add(cooling,GeneralCooldownPile.Cooldown); await CardPileCmd.Add(exhausted,PileType.Exhaust);
            await Cast(gnome);
            Check(new CardModel[]{draw,discard,cooling}.All(c=>c.Pile?.Type==PileType.Hand) && exhausted.Pile?.Type==PileType.Exhaust,"Gnome recalls only real draw/discard/cooldown spells, never exhausted");
            Check(cooling.RemainingCooldown==0 && cooling.EnergyCost.GetWithModifiers(CostModifiers.All)==(upgraded?0:1),"Gnome clears clock and reduces cost this turn");
            Check(!p.Creature.HasPower<GeneralCooldownPower>(),"Gnome removes empty cooldown indicator");
            (s,p,e)=SpellCombatChecks.MakeCombat();
            var mine=New<GeneralRotateGuards>();
            Check(mine.Keywords.Contains(CardKeyword.Retain)&&mine.Keywords.Contains(CardKeyword.Exhaust),"Mine has native Retain and Exhaust");
        }
        {
            var (s,p,e)=SpellCombatChecks.MakeCombat();
            await GeneralHeroCmd.Switch(context,p,GeneralHero.Nyru,null);
            var rain=(GeneralRainOfFire)s.CreateCard(ModelDb.Card<GeneralRainOfFire>(),p);
            await Cast(rain);
            Check(rain.RemainingCooldown==2 && rain.EnergyCost.GetWithModifiers(CostModifiers.All)==1,"Nyru just-cast discount survives native cleanup");
            rain.EnergyCost.EndOfTurnCleanup();
            Check(rain.EnergyCost.GetWithModifiers(CostModifiers.All)==1,"Nyru discount persists across turns");
            await GeneralHeroCmd.Active(p)!.BeforeSideTurnStart(context,CombatSide.Player,[p.Creature],s);
            await Cast(s.CreateCard(ModelDb.Card<GeneralReinforcements>(),p));
            Check(rain.RemainingCooldown==1&&rain.EnergyCost.GetWithModifiers(CostModifiers.All)==0,"Repeated Nyru selection stacks and clamps cooldown at one");
            await GeneralHeroCmd.Switch(context,p,GeneralHero.Gerald,null);
            await Cast(rain);
            Check(rain.EnergyCost.GetWithModifiers(CostModifiers.All)==2,"Next cast consumes all Nyru discounts");
        }
        {
            var (s,p,e)=SpellCombatChecks.MakeCombat();
            await Cast(s.CreateCard(ModelDb.Card<GeneralStrike>(),p),e);
            await Cast(s.CreateCard(ModelDb.Card<GeneralTenShi>(),p));
            Check(p.Creature.GetPowerAmount<StrengthPower>()==0,"Entering Ten Shi on second card does not respond to itself");
            await Cast(s.CreateCard(ModelDb.Card<GeneralDefend>(),p));
            Check(p.Creature.GetPowerAmount<StrengthPower>()==1&&p.Creature.GetPowerAmount<DexterityPower>()==1,"Ten Shi third card counts cards played before residence");
            await Cast(s.CreateCard(ModelDb.Card<GeneralDefend>(),p));
            Check(p.Creature.GetPowerAmount<StrengthPower>()==1,"Ten Shi fourth card cannot retrigger");
        }
        foreach (var branch in new[]{GeneralTowerBranch.Tesla,GeneralTowerBranch.BattleMecha,GeneralTowerBranch.Dwaarp})
        {
            var(s,p,e)=SpellCombatChecks.MakeCombat(); e.SetMaxHpInternal(1000);e.SetCurrentHpInternal(1000);
            await PowerCmd.Apply<StrengthPower>(context,p.Creature,100,null,null);
            await PowerCmd.Apply<VulnerablePower>(context,e,2,null,null);
            for(var level=1;level<=3;level++)
            {
                var hp=e.CurrentHp;
                await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Artillery,null);
                Check(e.CurrentHp==hp-level*4*3/2,"Cannon construction produces 4/8/12 only, Vulnerable once, no own bonus or Strength");
            }
            var before=e.CurrentHp; await GeneralTowerCmd.SelectBranch(context,p,branch,null);
            Check(e.CurrentHp==before-18,"Upgrade IV fires twelve only");
            await PowerCmd.Apply<GeneralTurnTowerDamagePower>(context,p.Creature,6,null,null);
            await PowerCmd.Apply<GeneralKnowledgePower>(context,p.Creature,100,null,null);
            before=e.CurrentHp; await GeneralTowerCmd.Act(context,p,GeneralTowerKind.Artillery);
            Check(e.CurrentHp==before-54&&!e.HasPower<GeneralBurnPower>(),"All IV commanded actions use twelve plus turn bonus without own cannon amplification, Knowledge and Vulnerable, no natural branch proc");
        }
        {
            var(s,p,e)=SpellCombatChecks.MakeCombat();e.SetMaxHpInternal(1000);e.SetCurrentHpInternal(1000);
            await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Archers,null);
            await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Barracks,null);
            await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Mages,null);
            await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Artillery,null);
            await GeneralHeroCmd.Switch(context,p,GeneralHero.Veznan,null);
            var hp=e.CurrentHp;await p.Creature.GetPower<GeneralMageTowerPower>()!.Act(context);
            Check(e.CurrentHp==hp-4-13,"Veznan responds to mage action");
            hp=e.CurrentHp; await p.Creature.GetPower<GeneralMageTowerPower>()!.Act(context);
            Check(e.CurrentHp==hp-4,"Mage and spell share one Veznan trigger");
            var b=p.Creature.GetPower<GeneralBarracksTowerPower>()!; await b.BeforeHandDraw(p,context,s);
            hp=e.CurrentHp;
            await Cast(s.CreateCard(ModelDb.Card<GeneralForTheKingdom>(),p));
            Check(e.CurrentHp==hp-56,"For Kingdom executes two full arrow/mage/cannon rounds with bonus applied first");
            Check(GeneralSoldierCmd.Active(p).Count==3&&b.RecruitmentProgress==1,"For Kingdom commands barracks twice and preserves auto-recruitment progress");
            await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Barracks,null);
            await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Barracks,null);
            await GeneralTowerCmd.SelectBranch(context,p,GeneralTowerBranch.BladeSingers,null);
            var blade=GeneralSoldierCmd.Active(p).Last();
            hp=e.CurrentHp;await GeneralSoldierCmd.Attack(context,blade,e);
            Check(e.CurrentHp==hp-16,"Temporary tower bonus applies separately to both blade-singer hits");
            await p.Creature.GetPower<GeneralTurnTowerDamagePower>()!.AfterSideTurnEndLate(context,CombatSide.Player,[p.Creature]);
            hp=e.CurrentHp;await GeneralSoldierCmd.Attack(context,blade,e);
            Check(e.CurrentHp==hp-4,"Temporary soldier bonus expires with Power");
            var oldSoldiers=GeneralSoldierCmd.Active(p).ToArray(); hp=e.CurrentHp;
            await Cast(s.CreateCard(ModelDb.Card<GeneralWeCanHold>(),p));
            Check(e.CurrentHp==hp-28&&GeneralSoldierCmd.Active(p).Count==3&&oldSoldiers.All(c=>!s.ContainsCreature(c)),
                $"Boss quote recruits three current blade-singers, each attacks twice; the second skill also triggers mage four: dealt={hp-e.CurrentHp}, soldiers={GeneralSoldierCmd.Active(p).Count}");
            Check(b.RecruitmentProgress==1&&p.Creature.GetPowerAmount<StrengthPower>()==3&&p.Creature.GetPowerAmount<DexterityPower>()==3,
                "Boss quote preserves barracks clock and grants native Strength/Dexterity");
        }
        return checks;
    }
    private sealed class FirstSelector:ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options,int minSelect,int maxSelect)=>Task.FromResult(options.Take(maxSelect));
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options,IReadOnlyList<CardRewardAlternative> alternatives)=>throw new NotSupportedException();
    }
}

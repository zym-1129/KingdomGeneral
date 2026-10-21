using System.Reflection;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Relics;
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
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.TestSupport;

internal static class Fix0161Checks
{
    public static async Task<int> Run()
    {
        var count=0;
        var context=new ThrowingPlayerChoiceContext();
        using var selector=CardSelectCmd.PushSelector(new FirstSelector());
        void Check(bool ok,string reason){if(!ok)throw new InvalidOperationException("0.16.1: "+reason);count++;}
        async Task Cast(CardModel card,Creature? target=null)
        {
            await CardPileCmd.Add(card,PileType.Play);
            var result=(CardLocation)card.GetType().GetMethod("GetResultLocationForCardPlay",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(card,null)!;
            var play=new CardPlay{Card=card,Player=card.Owner,Target=target,PlayCount=1,PlayIndex=0,ResultPile=result.pileType,Resources=default,IsAutoPlay=false};
            await Hook.BeforeCardPlayed(card.CombatState!,play);
            await (Task)card.GetType().GetMethod("OnPlay",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(card,[context,play])!;
            CombatManager.Instance.History.CardPlayFinished(card.CombatState!,play);
            await Hook.AfterCardPlayed(card.CombatState!,context,play);
            await CardPileCmd.Add(card,result.pileType);
        }
        {
            var(s,p,e)=SpellCombatChecks.MakeCombat();
            var troop=(await GeneralSoldierCmd.Summon(context,p,1))!;
            await PowerCmd.Apply<StrengthPower>(context,troop,2,null,null);
            await PowerCmd.Apply<GeneralTurnTowerDamagePower>(context,p.Creature,6,p.Creature,null);
            var model=(GeneralSoldier)troop.Monster!;
            Check(model.PreviewAttackDamage==9,"soldier intent includes temporary tower bonus and own Strength");
            await PowerCmd.Apply<GeneralKnowledgePower>(context,p.Creature,50,p.Creature,null);
            Check(model.PreviewAttackDamage==13,"preview applies Knowledge after additive damage");
            await PowerCmd.Apply<VulnerablePower>(context,e,2,p.Creature,null);
            Check(new GeneralSoldierAttackIntent(model).GetIntentLabel([e],troop).GetFormattedText()=="13","preview deliberately ignores target Vulnerable");
            var hp=e.CurrentHp;await GeneralSoldierCmd.Attack(context,troop,e);
            Check(hp-e.CurrentHp==20,"actual attack still applies target Vulnerable");
            await p.Creature.GetPower<GeneralTurnTowerDamagePower>()!.AfterSideTurnEndLate(context,CombatSide.Player,[p.Creature]);
            Check(model.PreviewAttackDamage==4,"preview removes expired tower bonus");
            var blade=await PlayerCmd.AddPet<GeneralBladeSinger>(p);
            await PowerCmd.Apply<GeneralTurnTowerDamagePower>(context,p.Creature,4,p.Creature,null);
            var bladeModel=(GeneralSoldier)blade.Monster!;
            var bladeLabel=new GeneralSoldierMultiAttackIntent(bladeModel).GetIntentLabel([],blade).GetFormattedText();
            Check(bladeModel.PreviewAttackDamage==9&&bladeLabel.Contains("9")&&bladeLabel.Contains("2"),"multi-hit soldier previews per-hit tower bonus and repeat count");
            var paladin=await PlayerCmd.AddPet<GeneralPaladin>(p);
            var paladinModel=(GeneralPaladin)paladin.Monster!;
            Check(paladinModel.PreviewAttackDamage==10,"paladin ordinary attack preview includes tower/Knowledge");
            e.SetMaxHpInternal(1000);e.SetCurrentHpInternal(1000);
            await paladinModel.BeforeSideTurnEnd(context,CombatSide.Player,[p.Creature]);
            Check(paladinModel.NextHolyStrike&&paladinModel.PreviewAttackDamage==12,"holy strike preview switches to enhanced full-area hit");
        }
        foreach(var upgraded in new[]{false,true})
        {
            var(s,p,e)=SpellCombatChecks.MakeCombat();
            var rain=(GeneralRainOfFire)s.CreateCard(ModelDb.Card<GeneralRainOfFire>(),p);
            var sibling=(GeneralRainOfFire)s.CreateCard(ModelDb.Card<GeneralRainOfFire>(),p);
            e.SetMaxHpInternal(1000);e.SetCurrentHpInternal(1000);
            await CardPileCmd.Add(rain,PileType.Hand);
            var study=s.CreateCard(ModelDb.Card<GeneralRoyalReserves>(),p);
            if(upgraded){study.UpgradeInternal();study.FinalizeUpgradeInternal();}
            Check(study.Keywords.Contains(CardKeyword.Retain)&&study.Keywords.Contains(CardKeyword.Exhaust),"Research has native Retain and Exhaust");
            await Cast(study);
            Check(rain.EnergyCost.GetWithModifiers(CostModifiers.All)==0,"Research retains combat zero cost");
            await Cast(rain);
            Check(rain.RemainingCooldown==2&&rain.Keywords.Contains(GeneralSpellKeywords.Cooldown2),"Research reduces recurring cooldown and visible keyword to two");
            await Hook.BeforeHandDraw(s,p,context);await Hook.BeforeHandDraw(s,p,context);
            Check(rain.Pile?.Type==PileType.Draw,"reduced cooldown returns original spell after two draws");
            await CardPileCmd.Add(rain,PileType.Hand);
            await Cast(s.CreateCard(ModelDb.Card<GeneralRoyalReserves>(),p));await Cast(rain);
            Check(rain.RemainingCooldown==1&&rain.Keywords.Contains(GeneralSpellKeywords.Cooldown1),"repeated Research stacks down to one");
            await Hook.BeforeHandDraw(s,p,context);await CardPileCmd.Add(rain,PileType.Hand);
            await Cast(s.CreateCard(ModelDb.Card<GeneralRoyalReserves>(),p));await Cast(rain);
            Check(rain.RemainingCooldown==1,"Research cannot reduce cooldown below one");
            await Cast(sibling);
            Check(sibling.RemainingCooldown==3&&ModelDb.Card<GeneralRainOfFire>().CooldownTurns==3,"Research leaves sibling and prototype unchanged");
        }
        foreach(var upgraded in new[]{false,true})
        {
            var(s,p,e)=SpellCombatChecks.MakeCombat();
            var card=s.CreateCard(ModelDb.Card<GeneralSupplyLine>(),p);
            if(upgraded){card.UpgradeInternal();card.FinalizeUpgradeInternal();}
            await Cast(card);p.Creature.LoseBlockInternal(p.Creature.Block);
            await PowerCmd.Apply<DexterityPower>(context,p.Creature,2,null,null);
            await PowerCmd.Apply<FrailPower>(context,p.Creature,2,null,null);
            await PowerCmd.Apply<ShadowmeldPower>(context,p.Creature,1,null,null);
            await PowerCmd.Apply<UnmovablePower>(context,p.Creature,1,null,null);
            p.PlayerCombatState!.IncrementTurnNumber();
            await p.Creature.GetPower<GeneralNextTurnBlockPower>()!.AfterSideTurnStart(CombatSide.Player,[p.Creature],s);
            Check(p.Creature.Block==(upgraded?30:24),"next-turn block uses live Dexterity/Frail/Shadowmeld/Unmovable");
            Check(!p.Creature.HasPower<GeneralNextTurnBlockPower>(),"delayed block is consumed once");
            await PowerCmd.Remove(p.Creature.GetPower<FrailPower>()!);await PowerCmd.Remove(p.Creature.GetPower<ShadowmeldPower>()!);
            p.Creature.LoseBlockInternal(p.Creature.Block);
            await Cast(s.CreateCard(ModelDb.Card<GeneralDefend>(),p));
            Check(p.Creature.Block==7,"delayed card block consumes Unmovable first-card quota");
        }
        {
            var(s,p,e)=SpellCombatChecks.MakeCombat();
            await Cast(s.CreateCard(ModelDb.Card<GeneralSupplyLine>(),p));
            p.Creature.LoseBlockInternal(p.Creature.Block);
            // Acquire a source-sensitive native relic only after the original
            // immediate block. Its next-turn hook must see the real skill card.
            var relic=(Vambrace)ModelDb.Relic<Vambrace>().ToMutable();p.AddRelicInternal(relic);
            await relic.BeforeCombatStart();
            p.PlayerCombatState!.IncrementTurnNumber();
            await p.Creature.GetPower<GeneralNextTurnBlockPower>()!.AfterSideTurnStart(CombatSide.Player,[p.Creature],s);
            Check(p.Creature.Block==12,"source-sensitive Vambrace modifies delayed card block");
        }
        {
            var(s,p,e)=SpellCombatChecks.MakeCombat();
            await Cast(s.CreateCard(ModelDb.Card<GeneralSupplyLine>(),p));
            await Cast(s.CreateCard(ModelDb.Card<GeneralSupplyLine>(),p));
            p.Creature.LoseBlockInternal(p.Creature.Block);
            await PowerCmd.Apply<DexterityPower>(context,p.Creature,2,null,null);
            await PowerCmd.Apply<UnmovablePower>(context,p.Creature,1,null,null);
            p.PlayerCombatState!.IncrementTurnNumber();
            await p.Creature.GetPower<GeneralNextTurnBlockPower>()!.AfterSideTurnStart(CombatSide.Player,[p.Creature],s);
            Check(p.Creature.Block==24,"two pending plays each gain Dexterity, only first consumes Unmovable double");
        }
        {
            var(s,p,e)=SpellCombatChecks.MakeCombat();
            var crystal=(GeneralAnurianCrystal)ModelDb.Relic<GeneralAnurianCrystal>().ToMutable();p.AddRelicInternal(crystal);
            await crystal.BeforeCombatStart();
            var rain=(GeneralRainOfFire)s.CreateCard(ModelDb.Card<GeneralRainOfFire>(),p);
            await CardPileCmd.Add(rain,PileType.Hand);await Cast(s.CreateCard(ModelDb.Card<GeneralRoyalReserves>(),p));
            await Cast(rain);
            Check(rain.RemainingCooldown==1,"Research effective cooldown is passed into Anurian Crystal");
            await Hook.BeforeHandDraw(s,p,context);await CardPileCmd.Add(rain,PileType.Hand);
            await Cast(s.CreateCard(ModelDb.Card<GeneralRoyalReserves>(),p));
            await crystal.BeforeCombatStart();await Cast(rain);
            Check(rain.RemainingCooldown==1&&crystal.Status==MegaCrit.Sts2.Core.Entities.Relics.RelicStatus.Normal,"one-turn spell preserves Crystal's unused charge");
        }
        return count;
    }
    private sealed class FirstSelector:ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options,int minSelect,int maxSelect)=>Task.FromResult(options.Take(maxSelect));
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options,IReadOnlyList<CardRewardAlternative> alternatives)=>throw new NotSupportedException();
    }
}

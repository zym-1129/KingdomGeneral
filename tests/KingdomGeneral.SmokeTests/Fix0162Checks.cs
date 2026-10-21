using System.Reflection;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

internal static class Fix0162Checks
{
    public static async Task<int> Run()
    {
        var count=0;
        void Check(bool ok,string message){if(!ok)throw new InvalidOperationException("0.16.2: "+message);count++;}
        var context=new ThrowingPlayerChoiceContext();
        foreach(var upgraded in new[]{false,true})
        {
            var(s,p,e)=SpellCombatChecks.MakeCombat();
            var card=s.CreateCard(ModelDb.Card<GeneralSupplyLine>(),p);
            if(upgraded){card.UpgradeInternal();card.FinalizeUpgradeInternal();}
            await CardPileCmd.Add(card,PileType.Play);
            var play=new CardPlay{Card=card,Player=p,Target=null,Resources=default,IsAutoPlay=false,PlayIndex=0,PlayCount=1,ResultPile=PileType.Discard};
            await (Task)card.GetType().GetMethod("OnPlay",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(card,[context,play])!;
            var power=p.Creature.GetPower<GeneralNextTurnBlockPower>()!;
            var basis=upgraded?8:6;
            Check(power.DisplayAmount==basis,"unmodified counter matches base delayed block");
            await PowerCmd.Apply<DexterityPower>(context,p.Creature,2,null,null);
            Check(power.DisplayAmount==basis+2,"counter updates after Dexterity changes");
            Check(power.Description.GetFormattedText().Contains($"获得{basis+2}点"),"hover description uses modified preview, not raw Amount");
            var hp=p.Creature.CurrentHp;var block=p.Creature.Block;var history=CombatManager.Instance.History.Entries.Count();
            for(var i=0;i<20;i++){_=power.DisplayAmount;_=power.Description.GetFormattedText();}
            Check(power.Amount==basis&&p.Creature.CurrentHp==hp&&p.Creature.Block==block&&CombatManager.Instance.History.Entries.Count()==history,"preview does not grant block or mutate stacks/history");
            await PowerCmd.Apply<ShadowmeldPower>(context,p.Creature,1,null,null);
            Check(power.DisplayAmount==(basis+2)*2,"Shadowmeld participates in displayed preview");
            await PowerCmd.Remove(p.Creature.GetPower<ShadowmeldPower>()!);
            await PowerCmd.Apply<FrailPower>(context,p.Creature,2,null,null);
            Check(power.DisplayAmount==(int)((basis+2)*.75m),"Frail participates in displayed preview");
            p.Creature.LoseBlockInternal(p.Creature.Block);
            var preview=power.DisplayAmount;
            await power.AfterSideTurnStart(CombatSide.Player,[p.Creature],s);
            Check(p.Creature.Block==preview,"actual next-turn block matches unchanged preview state");
        }
        return count;
    }
}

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
        string Describe(PowerModel power)
        {
            var text=power.Description;
            typeof(PowerModel).GetMethod("AddDumbVariablesToDescription",BindingFlags.NonPublic|BindingFlags.Instance)!
                .Invoke(power,[text,null]);
            return text.GetFormattedText();
        }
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
            Check(power.DisplayAmount==basis,"counter keeps play-time snapshot after Dexterity changes");
            Check(Describe(power).Contains($"获得{basis}点"),"hover description uses locked Amount");
            var hp=p.Creature.CurrentHp;var block=p.Creature.Block;var history=CombatManager.Instance.History.Entries.Count();
            for(var i=0;i<20;i++){_=power.DisplayAmount;_=Describe(power);}
            Check(power.Amount==basis&&p.Creature.CurrentHp==hp&&p.Creature.Block==block&&CombatManager.Instance.History.Entries.Count()==history,"preview does not grant block or mutate stacks/history");
            await PowerCmd.Apply<ShadowmeldPower>(context,p.Creature,1,null,null);
            Check(power.DisplayAmount==basis,"later Shadowmeld does not change snapshot");
            await PowerCmd.Remove(p.Creature.GetPower<ShadowmeldPower>()!);
            await PowerCmd.Apply<FrailPower>(context,p.Creature,2,null,null);
            Check(power.DisplayAmount==basis,"later Frail does not change snapshot");
            p.Creature.LoseBlockInternal(p.Creature.Block);
            var preview=power.DisplayAmount;
            await power.AfterBlockCleared(p.Creature);
            Check(p.Creature.Block==preview,"actual next-turn block matches unchanged preview state");
        }
        return count;
    }
}

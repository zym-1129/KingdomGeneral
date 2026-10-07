using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.CardPools;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Cards;
using HarmonyLib;
using System.Reflection;

internal static class TowerFeedbackChecks
{
    public static async Task<int> Run()
    {
        var count=0; var context=new ThrowingPlayerChoiceContext();
        var previousNetId=MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        var hoverHarmony=new Harmony("KingdomGeneral.HeadlessTowerFeedbackIcons");
        hoverHarmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel),"Icon"),prefix:new HarmonyMethod(typeof(TowerFeedbackChecks),nameof(NoNativeIcon)) { priority=Priority.First });
        try
        {
            var (state,player,enemy)=SpellCombatChecks.MakeCombat();
            MegaCrit.Sts2.Core.Context.LocalContext.NetId=player.NetId;
            await GeneralTowerCmd.SelectBranch(context,player,GeneralTowerBranch.HolyOrder,null);
            for(var i=0;i<3;i++) await GeneralTowerCmd.Build(context,player,GeneralTowerKind.Barracks,null);
            var paladin=GeneralSoldierCmd.Active(player).Single(pet=>pet.Monster is GeneralPaladin);
            foreach(var pet in GeneralSoldierCmd.Active(player).Where(pet=>pet!=paladin)) await CreatureCmd.Escape(pet);
            var other=SpellCombatChecks.AddEnemy(state);
            Check(new GeneralSoldierAttackIntent((GeneralSoldier)paladin.Monster!).GetIntentLabel([],paladin).GetFormattedText()=="3","Paladin initial native intent is three");
            // Build during the player turn, after BeforeSideTurnStart has already happened.
            await Hook.BeforeSideTurnEnd(state,CombatSide.Player,[player.Creature]);
            Check(enemy.CurrentHp+other.CurrentHp==197,"First summoned-turn paladin action deals three total");
            Check(new GeneralSoldierAttackIntent((GeneralSoldier)paladin.Monster!).GetIntentLabel([],paladin).GetFormattedText()=="6","Paladin next native intent is holy six");
            paladin.SetCurrentHpInternal(4);
            await Hook.BeforeSideTurnStart(state,CombatSide.Player,[player.Creature]);
            Check(paladin.CurrentHp==8,"Paladin self heal four still follows native owner start");
            var hp=enemy.CurrentHp;var otherHp=other.CurrentHp;
            await Hook.BeforeSideTurnEnd(state,CombatSide.Player,[player.Creature]);
            Check(enemy.CurrentHp==hp-6 && other.CurrentHp==otherHp-6,"Second paladin action through native hooks is only all-enemy six, not extra single three");
            Check(new GeneralSoldierAttackIntent((GeneralSoldier)paladin.Monster!).GetIntentLabel([],paladin).GetFormattedText()=="3","After holy strike intent returns to single attack");
            hp=enemy.CurrentHp+other.CurrentHp;
            await Hook.BeforeSideTurnStart(state,CombatSide.Player,[player.Creature]);
            await Hook.BeforeSideTurnEnd(state,CombatSide.Player,[player.Creature]);
            Check(enemy.CurrentHp+other.CurrentHp==hp-3 && paladin.CurrentHp==12,"Third action returns to single three and heal remains capped");
            await PowerCmd.Apply<StrengthPower>(context,player.Creature,50,null,null);
            await PowerCmd.Apply<WeakPower>(context,player.Creature,2,null,null);
            await PowerCmd.Apply<WeakPower>(context,paladin,2,null,null);
            await PowerCmd.Apply<VulnerablePower>(context,enemy,2,null,null);
            hp=enemy.CurrentHp;otherHp=other.CurrentHp;
            await Hook.BeforeSideTurnEnd(state,CombatSide.Player,[player.Creature]);
            Check(enemy.CurrentHp==hp-9 && other.CurrentHp==otherHp-6,"Holy strike is dealt by soldier: ignores general strength/weak and soldier weak, accepts enemy vulnerable");
            Check(player.Creature.GetPower<GeneralBarracksTowerPower>()!.HoverTips.Count()>=2,"Barracks power exposes separate mechanic hover description");

            foreach(var kind in Enum.GetValues<GeneralTowerKind>())
            {
                (state,player,enemy)=SpellCombatChecks.MakeCombat();
                var choice=GeneralTowerCmd.Choices(player).Single(option=>option.Kind==kind).Card;
                Check(choice.HoverTips.OfType<HoverTip>().Any(t=>t.Title?.EndsWith("机制")==true),"Base construction choice has mechanism hover "+kind);
                for(var level=1;level<=3;level++)
                {
                    await GeneralTowerCmd.Build(context,player,kind,null);
                    var power=GeneralTowerCmd.Get(player,kind)!;
                    var tips=power.HoverTips.OfType<HoverTip>().ToArray();
                    Check(tips.Any(t=>t.Title?.EndsWith("机制")==true),"Live base tower mechanic hover "+kind+level);
                    Check(tips.All(t=>!t.Description.Contains('{')),"Base power hover formats every dynamic field "+kind+level);
                }
            }
            foreach(var prototype in ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralTowerCard>())
            {
                (state,player,enemy)=SpellCombatChecks.MakeCombat();
                var card=(GeneralTowerCard)state.CreateCard(prototype,player);
                var tips=card.HoverTips.OfType<HoverTip>().ToArray();
                Check(tips.Any(t=>t.Title==card.Title+"机制"),"Compendium IV card has named branch mechanism hover "+card.Title);
                var text=card.GetDescriptionForPile(PileType.None);
                Check(!text.Contains("Power") && !text.Contains("计算") && !text.Contains("存活可命中") && text.Length<230,"IV card body contains concise effects, no implementation examples "+card.Title);
                var baseText=text;card.UpgradeInternal();card.FinalizeUpgradeInternal();
                Check(card.GetDescriptionForPile(PileType.None)==baseText,"IV upgrading only cost keeps concise body unchanged "+prototype.Title);
                await GeneralTowerCmd.SelectBranch(context,player,card.Branch,card);
                while(GeneralTowerCmd.Get(player,card.Branch.Kind())!.Level<3)await GeneralTowerCmd.Build(context,player,card.Branch.Kind(),card);
                var ivChoice=GeneralTowerCmd.Choices(player).Single(option=>option.Kind==card.Branch.Kind()).Card;
                Check(ivChoice.HoverTips.OfType<HoverTip>().Any(t=>t.Title==prototype.Title+"机制"),"IV construction choice preserves branch mechanism hover "+prototype.Title);
                await GeneralTowerCmd.Build(context,player,card.Branch.Kind(),card);
                var power=GeneralTowerCmd.Get(player,card.Branch.Kind())!;
                var powerTips=power.HoverTips.OfType<HoverTip>().ToArray();
                Check(powerTips.Any(t=>t.Title==prototype.Title+"机制"),"IV buff exposes named mechanism hover "+prototype.Title);
                Check(powerTips.All(t=>!t.Description.Contains('{')),"IV buff hover formats every field "+prototype.Title);
                Check(GeneralTowerCmd.Unlock(player,card.Branch.Kind())!.HoverTips.OfType<HoverTip>().Any(t=>t.Title==prototype.Title+"机制"),"Unlock marker exposes selected branch mechanism "+prototype.Title);
            }
            return count;
        }
        finally {hoverHarmony.UnpatchAll(hoverHarmony.Id);SpellCombatChecks.SetTurnState(null);MegaCrit.Sts2.Core.Context.LocalContext.NetId=previousNetId;}
        void Check(bool condition,string reason){if(!condition)throw new InvalidOperationException("Tower feedback: "+reason);count++;}
    }
    private static bool NoNativeIcon(ref Godot.Texture2D? __result){__result=null;return false;}
}

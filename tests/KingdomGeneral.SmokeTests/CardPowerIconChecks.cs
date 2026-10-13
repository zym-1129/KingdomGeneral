using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.CardPools;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

internal static class CardPowerIconChecks
{
    public static async Task<int> Run()
    {
        var count=0;
        var expected=new Dictionary<Type,string>
        {
            [typeof(GeneralLogisticsPower)]="GENERAL_ENGINEER_DRILLS",[typeof(GeneralFineArmorPower)]="GENERAL_SHIELDWALL_DRILLS",
            [typeof(GeneralMagicPower)]="GENERAL_RUNE_RESONANCE",[typeof(GeneralShockPower)]="GENERAL_ARTILLERY_SPOTTER",
            [typeof(GeneralObsidianPower)]="GENERAL_QUIVER_SUPPLIES",[typeof(GeneralMoonBladePower)]="GENERAL_LEGION_DISCIPLINE",
            [typeof(GeneralBloodlettingPower)]="GENERAL_BATTLEFIELD_ACADEMY",[typeof(GeneralEnchantedArmorPower)]="GENERAL_KINGDOM_BANNER",
            [typeof(GeneralRestockPower)]="GENERAL_SPELL_COORDINATION",[typeof(GeneralArchitectPower)]="GENERAL_ALLIANCE_OATH",
            [typeof(GeneralNextTurnBlockPower)]="GENERAL_SUPPLY_LINE",[typeof(GeneralBlackAegisPower)]="GENERAL_COVER_ROTATION",
            [typeof(GeneralFatePower)]="GENERAL_GENERAL_EPIC",[typeof(GeneralTurnTowerDamagePower)]="GENERAL_RUNE_SHIELD"
        };
        foreach(var (type,id) in expected)
        {
            var helper=GeneralTechnologyPortraits.HasPortrait(id)?typeof(GeneralTechnologyPortraits):typeof(GeneralHeroSpellPortraits);
            var cache=(Dictionary<string,Texture2D>)AccessTools.Field(helper,"Textures").GetValue(null)!;
            var texture=(ImageTexture)RuntimeHelpers.GetUninitializedObject(typeof(ImageTexture));GC.SuppressFinalize(texture);cache[id]=texture;
        }
        foreach(var type in typeof(GeneralFatePower).Assembly.GetTypes().Where(t=>!t.IsAbstract && t.IsSubclassOf(typeof(PowerModel))))
        {
            var power=(PowerModel)typeof(ModelDb).GetMethods().Single(m=>m.Name=="Power" && m.IsGenericMethodDefinition && m.GetParameters().Length==0).MakeGenericMethod(type).Invoke(null,null)!;
            Check(GeneralCardPowerIcons.Source(power)==expected.GetValueOrDefault(type),"Exact source whitelist: "+type.Name);
        }
        var reload=PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(NPower),"Reload"));
        Check(reload.Count(x=>x.Calls(AccessTools.Method(typeof(GeneralHeroPortraits),nameof(GeneralHeroPortraits.CombatIcon))))==1,"Reuse sole small icon call site");
        foreach(var upgraded in new[]{false,true})
        foreach(var (type,id) in expected)
        {
            var (state,player,enemy)=SpellCombatChecks.MakeCombat();
            var ally=SpellCombatChecks.MakePlayer(2);state.AddPlayer(ally);ally.ResetCombatState();
            // Avoid an unrelated interactive construction selector in the architect card fixture.
            if(id=="GENERAL_ALLIANCE_OATH")
                foreach(var p in state.Players)
                foreach(var kind in Enum.GetValues<GeneralTowerKind>())await GeneralTowerCmd.Build(new ThrowingPlayerChoiceContext(),p,kind,null);
            // Royal Order also draws two cards; supply a real draw pile so this
            // icon fixture does not enter the native empty-deck thought bubble.
            if(id=="GENERAL_RUNE_SHIELD")
                for(var i=0;i<2;i++) player.PlayerCombatState!.DrawPile.AddInternal(state.CreateCard(ModelDb.Card<KingdomGeneral.Cards.Models.GeneralStrike>(),player));
            var model=ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralCard>().Single(c=>c.DesignId==id);
            var card=(GeneralCard)state.CreateCard(model,player);player.PlayerCombatState!.PlayPile.AddInternal(card);
            if(upgraded){card.UpgradeInternal();card.FinalizeUpgradeInternal();}
            var play=new CardPlay{Card=card,Player=player,Target=card.TargetType==TargetType.AnyAlly?ally.Creature:null,Resources=default,IsAutoPlay=false,PlayCount=1,PlayIndex=0,ResultPile=PileType.Discard};
            await (Task)card.GetType().GetMethod("OnPlay",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(card,[new ThrowingPlayerChoiceContext(),play])!;
            var owner=id=="GENERAL_COVER_ROTATION"?ally:player;
            var power=owner.Creature.Powers.Single(p=>p.GetType()==type);
            Check(GeneralCardPowerIcons.TryGet(power,out var texture) && ReferenceEquals(texture,card.CustomPortrait),"Actual card grants a power with identical source card icon "+id);
            Check(ReferenceEquals(power.Icon,texture) && ReferenceEquals(power.BigIcon,texture),"Small/big original texture");
            Check(ReferenceEquals(GeneralHeroPortraits.CombatIcon(power),texture) && ReferenceEquals(GeneralHeroPortraits.CombatFlashIcon(power),texture),"Bloodbar and flash original texture");
            Check(ReferenceEquals(power.HoverTips.OfType<HoverTip>().First().Icon,texture),"HoverTip original texture");
            if(id=="GENERAL_ALLIANCE_OATH")Check(ReferenceEquals(ally.Creature.GetPower<GeneralArchitectPower>()!.Icon,texture),"Ally architect shares the technology icon");
        }
        SpellCombatChecks.SetTurnState(null);
        return count;
        void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);count++;}
    }
}

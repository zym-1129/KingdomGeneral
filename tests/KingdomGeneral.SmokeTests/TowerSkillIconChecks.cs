using System.Runtime.CompilerServices;
using System.Text.Json;
using Godot;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

internal static class TowerSkillIconChecks
{
    private static Dictionary<string,Texture2D> Cache => (Dictionary<string,Texture2D>)AccessTools.Field(typeof(GeneralTowerSkillPortraits),"Textures").GetValue(null)!;
    public static async Task<int> Run()
    {
        var count=0;
        const string id="GENERAL_ROYAL_ARSENAL";
        using var stream=typeof(GeneralTowerSkillPortraits).Assembly.GetManifestResourceStream("KingdomGeneral.Assets.TowerSkillPortraits.sources.json")!;
        using var manifest=JsonDocument.Parse(stream);
        var entry=manifest.RootElement.EnumerateArray().Single(e=>e.GetProperty("card_id").GetString()==id);
        Check(entry.GetProperty("game").GetInt32()==6 && entry.GetProperty("name_key").GetString()=="TOWER_WIZARD_4_SKILL_B_NAME","Knowledge uses its actual skill icon identity");
        var texture=(ImageTexture)RuntimeHelpers.GetUninitializedObject(typeof(ImageTexture));GC.SuppressFinalize(texture);Cache.Add(id,texture);
        foreach(var model in typeof(GeneralKnowledgePower).Assembly.GetTypes().Where(t=>!t.IsAbstract && t.IsSubclassOf(typeof(PowerModel))))
        {
            var power=(PowerModel)typeof(ModelDb).GetMethods().Single(m=>m.Name=="Power" && m.IsGenericMethodDefinition && m.GetParameters().Length==0).MakeGenericMethod(model).Invoke(null,null)!;
            Check(GeneralTowerSkillPortraits.PowerSource(power)==(power is GeneralKnowledgePower?id:null),"Only a tower-skill ability receives its matching artwork: "+model.Name);
        }
        var reload=PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(NPower),"Reload"));
        Check(reload.Any(x=>x.Calls(AccessTools.Method(typeof(GeneralHeroPortraits),nameof(GeneralHeroPortraits.CombatIcon)))) && reload.Any(x=>x.Calls(AccessTools.Method(typeof(GeneralHeroPortraits),nameof(GeneralHeroPortraits.CombatFlashIcon)))),"Reuse existing native combat/flash route");
        foreach(var upgraded in new[]{false,true})
        {
            var (state,player,enemy)=SpellCombatChecks.MakeCombat();
            var card=(GeneralRoyalArsenal)state.CreateCard(ModelDb.Card<GeneralRoyalArsenal>(),player);
            player.PlayerCombatState!.PlayPile.AddInternal(card);
            if(upgraded){card.UpgradeInternal();card.FinalizeUpgradeInternal();}
            var play=new CardPlay{Card=card,Player=player,Target=null,Resources=default,ResultPile=PileType.None,IsAutoPlay=false,PlayCount=1,PlayIndex=0};
            await (Task)AccessTools.Method(typeof(GeneralActionCard),"OnPlay").Invoke(card,[new ThrowingPlayerChoiceContext(),play])!;
            var power=player.Creature.GetPower<GeneralKnowledgePower>()!;
            Check(power.Amount==(upgraded?100:50) && ReferenceEquals(card.CustomPortrait,texture),"Real ability still grants correct percentage and same card art");
            Check(ReferenceEquals(power.Icon,texture) && ReferenceEquals(power.BigIcon,texture),"Small and big model icon getters use skill art");
            Check(ReferenceEquals(GeneralHeroPortraits.CombatIcon(power),texture) && ReferenceEquals(GeneralHeroPortraits.CombatFlashIcon(power),texture),"Bloodbar icon and flash use skill art");
            Check(ReferenceEquals(power.HoverTips.OfType<HoverTip>().First().Icon,texture),"Native hover tip icon uses skill art");
            await (Task)AccessTools.Method(typeof(GeneralActionCard),"OnPlay").Invoke(card,[new ThrowingPlayerChoiceContext(),play])!;
            Check(player.Creature.Powers.OfType<GeneralKnowledgePower>().Count()==1 && power.Amount==(upgraded?100:50),"Replaying ability never stacks and preserves icon");
        }
        SpellCombatChecks.SetTurnState(null);
        return count;
        void Check(bool value,string reason){if(!value)throw new InvalidOperationException(reason);count++;}
    }
}

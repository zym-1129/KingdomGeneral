using System.Security.Cryptography;
using System.Reflection;
using HarmonyLib;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Models;
public static class NonCombatAnimationChecks
{
    public static int Run()
    {
        var count=0; void Check(bool ok,string text){if(!ok)throw new Exception("Noncombat: "+text);count++;}
        Check(PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(KingdomGeneral.Entry),"Initialize"))
            .Any(i=>i.Calls(AccessTools.Method(typeof(GeneralNonCombatAnimations),nameof(GeneralNonCombatAnimations.PrepareScenes)))),"actual initializer publishes scenes before path validation");
        var preparation=PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(GeneralNonCombatAnimations),nameof(GeneralNonCombatAnimations.PrepareScenes)));
        Check(preparation.Any(i=>Equals(i.operand,GeneralNonCombatAnimations.RestPath)) && preparation.Any(i=>Equals(i.operand,GeneralNonCombatAnimations.MerchantPath)),"both direct ResourceLoader paths pre-registered");
        var a=GeneralNonCombatAnimations.Assets;
        Check(a.GetProperty("entries").GetArrayLength()==2,"two approved clips");
        foreach(var e in a.GetProperty("entries").EnumerateArray())
        {
            var bytes=GeneralNonCombatAnimations.Read(e.GetProperty("file").GetString()!);
            Check(Convert.ToHexStringLower(SHA256.HashData(bytes))==e.GetProperty("sha256").GetString(),"actual embedded atlas hash");
            var expectedFps=e.GetProperty("id").GetString()=="campfire" ? 2.4 : 6.0;
            Check(e.GetProperty("fps").GetDouble()==expectedFps && e.GetProperty("loop").GetBoolean(),"merchant2seconds/rest5seconds loop speed");
            Check(e.GetProperty("rects").GetArrayLength()==12,"complete12frames");
            var i=0;
            foreach(var row in e.GetProperty("rects").EnumerateArray())
            { Check(row.EnumerateArray().Select(x=>x.GetInt32()).SequenceEqual(new[]{i%4*640,i/4*512,640,512}),"row-major order");i++; }
        }
        var g=ModelDb.Character<General>();
        Check(g.CustomMerchantAnimPath==GeneralNonCombatAnimations.MerchantPath,"dedicated shop path");
        Check(g.CustomRestSiteAnimPath==GeneralNonCombatAnimations.RestPath,"dedicated rest path");
        foreach(var path in new[]{g.CustomRestSiteAnimPath,g.CustomMerchantAnimPath})Check(GeneralUIAssets.Owns(path!),"pinned asset/cache bypass");
        Check(!GeneralNonCombatAnimations.OwnsScene("res://scenes/rest_site/characters/ironclad_rest_site.tscn"),"foreign/native assets untouched");
        Check(Enumerable.Range(0,3).Select(GeneralNonCombatAnimations.RestAnimation).SequenceEqual(new[]{"overgrowth_loop","hive_loop","glory_loop"}),"all3act routes");
        GeneralNonCombatAnimations.Register();
        foreach(var target in new[]{
            AccessTools.Method(typeof(MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantCharacter),"_Ready"),
            AccessTools.Method(typeof(MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantCharacter),"PlayAnimation"),
            AccessTools.Method(typeof(MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteCharacter),"_Ready"),
            AccessTools.Method(typeof(MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteCharacter),"FlipX")})
            Check(Harmony.GetPatchInfo(target)!.Owners.Contains("KingdomGeneral.NonCombat"),"exact native Harmony target: "+target.Name);
        Check(GeneralCharacterAnimations.Assets.Entries.Single(c=>c.Id=="die").Rects.Length==12,"shop game-over reuses accepted death");
        return count;
    }
}

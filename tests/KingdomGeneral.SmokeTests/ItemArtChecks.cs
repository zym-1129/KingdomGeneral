using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using HarmonyLib;
using BaseLib.Abstracts;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Relics;
using KingdomGeneral.Potions;
using KingdomGeneral.RelicPools;
using KingdomGeneral.PotionPools;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Models.Potions;

public static class ItemArtChecks
{
    public static int Run()
    {
        var count=0;void Check(bool ok,string why){if(!ok)throw new Exception("Item art: "+why);count++;}
        var harmony=new Harmony("KingdomGeneral.Tests.ItemArt");
        foreach(var name in new[]{"ImagePatch","OutlinePatch","LargeImagePatch"})
            harmony.CreateClassProcessor(typeof(CustomPotionModel).GetNestedType(name,BindingFlags.NonPublic)!).Patch();
        try
        {
        Check(PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(KingdomGeneral.Entry),"Initialize"))
            .Any(i=>i.Calls(AccessTools.Method(typeof(GeneralItemArt),nameof(GeneralItemArt.Register)))),"real initializer eagerly publishes item textures");
        using var manifest=JsonDocument.Parse(GeneralItemArt.Read("sources.json"));
        var assets=manifest.RootElement.GetProperty("entries").EnumerateArray().ToArray();
        Check(assets.Length==27 && manifest.RootElement.GetProperty("masterCount").GetInt32()==9,"nine masters/27exports");
        foreach(var e in assets)
        {
            var file=e.GetProperty("file").GetString()!;var path=GeneralItemArt.PathFor(e.GetProperty("designId").GetString()!,e.GetProperty("variant").GetString()!);
            Check(path==GeneralItemArt.Prefix+file && GeneralItemArt.Owns(path) && GeneralUIAssets.Owns(path),"exact resource/cache ownership");
            var raw=GeneralItemArt.Read(file);
            Check(Convert.ToHexStringLower(SHA256.HashData(raw))==e.GetProperty("sha256").GetString(),"actual embedded SHA256");
            var size=e.GetProperty("size").EnumerateArray().Select(v=>v.GetInt32()).ToArray();
            Check(System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(16,4))==size[0]
                && System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(20,4))==size[1],"native format dimensions");
        }
        foreach(var relic in ModelDb.RelicPool<GeneralRelicPool>().AllRelics.Cast<GeneralRelic>())
        {
            foreach(var model in new[]{relic,(GeneralRelic)relic.ToMutable()})
            {
                Check(model.IconPath==GeneralItemArt.PathFor(model.DesignId,"small"),"canonical/mutable relic icon");
                Check((string)AccessTools.PropertyGetter(typeof(GeneralRelic),"PackedIconOutlinePath").Invoke(model,null)! ==GeneralItemArt.PathFor(model.DesignId,"outline"),"relic native outline");
                Check((string)AccessTools.PropertyGetter(typeof(GeneralRelic),"BigIconPath").Invoke(model,null)! ==GeneralItemArt.PathFor(model.DesignId,"large"),"relic native large path");
            }
        }
        foreach(var potion in ModelDb.PotionPool<GeneralPotionPool>().AllPotions.Cast<GeneralPotion>())
        {
            foreach(var model in new[]{potion,(GeneralPotion)potion.ToMutable()})
            {
                Check(model.ImagePath==GeneralItemArt.PathFor(model.DesignId,"small"),"actual BaseLib potion image getter");
                Check(model.CustomPackedOutlinePath==GeneralItemArt.PathFor(model.DesignId,"outline"),"potion outline override");
                Check(model.LargeImagePath==GeneralItemArt.PathFor(model.DesignId,"large"),"actual BaseLib large getter");
            }
        }
        var paths=new object[]{assets.Select(e=>GeneralItemArt.Prefix+e.GetProperty("file").GetString()).Append("res://images/powers/missing_power.png")};
        var filter=typeof(GeneralUIAssets).GetNestedType("PreloadOwnedAsset",BindingFlags.NonPublic)!.GetMethod("Prefix",BindingFlags.NonPublic|BindingFlags.Static)!;
        filter.Invoke(null,paths);
        Check(((IEnumerable<string>)paths[0]).SequenceEqual(new[]{"res://images/powers/missing_power.png"}),"threaded native preload excludes only owned paths");
        Check(!GeneralItemArt.Owns("res://KingdomGeneral/items/unknown.png") && !GeneralItemArt.Owns("res://images/relics/lizard_tail.png"),"unknown and native assets not intercepted");
        Check(ModelDb.Relic<LizardTail>().IconPath!=GeneralItemArt.PathFor("GENERAL_RELIC_MJOLNIR","small")
            && !GeneralItemArt.Owns(ModelDb.Potion<FirePotion>().ImagePath),"other character/common artwork preserved");
        return count;
        }
        finally { harmony.UnpatchAll(harmony.Id); }
    }
}

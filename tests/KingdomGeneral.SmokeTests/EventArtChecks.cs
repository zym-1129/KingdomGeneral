using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using BaseLib.Abstracts;
using HarmonyLib;
using KingdomGeneral.Events;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;

internal static class EventArtChecks
{
    public static int Run()
    {
        var count=0;void Check(bool ok,string why){if(!ok)throw new Exception("Event art: "+why);count++;}
        var harmony=new Harmony("KingdomGeneral.Tests.EventArt");
        harmony.CreateClassProcessor(typeof(CustomEventModel).Assembly.GetType("BaseLib.Abstracts.InitialPortraitPath",true)!).Patch();
        try
        {
            Check(PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(KingdomGeneral.Entry),"Initialize"))
                .Any(i=>i.Calls(AccessTools.Method(typeof(GeneralEventArt),nameof(GeneralEventArt.Register)))),"initializer eagerly publishes event textures");
            using var manifest=JsonDocument.Parse(GeneralEventArt.Read("sources.json"));
            var entries=manifest.RootElement.GetProperty("entries").EnumerateArray().ToArray();
            Check(entries.Length==2,"exact two approved illustrations");
            foreach(var e in entries)
            {
                var file=e.GetProperty("file").GetString()!;var path=GeneralEventArt.PathFor(e.GetProperty("designId").GetString()!);
                Check(path==GeneralEventArt.Prefix+file && GeneralEventArt.Owns(path) && GeneralUIAssets.Owns(path),"exact path/cache ownership");
                var raw=GeneralEventArt.Read(file);
                Check(Convert.ToHexStringLower(SHA256.HashData(raw))==e.GetProperty("sha256").GetString(),"embedded original bytes");
                Check(System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(16,4))==1774
                    && System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(20,4))==887,"approved full image size");
            }
            foreach(var canonical in new GeneralEvent[]{ModelDb.Event<GeneralUmbraSeal>(),ModelDb.Event<GeneralOverseerBattle>()})
            foreach(var model in new[]{canonical,(GeneralEvent)canonical.ToMutable()})
            {
                var path=GeneralEventArt.PathFor(model.DesignId);
                Check((string)AccessTools.PropertyGetter(typeof(EventModel),"InitialPortraitPath").Invoke(model,null)! == path,"real BaseLib initial portrait getter");
                // Finish changes text/options only; it must not replace the portrait route.
                if(model!=canonical)
                {
                    foreach(var page in model is GeneralUmbraSeal ? new[]{"SEAL","SHADOW","LEAVE"} : new[]{"VICTORY","CRYSTAL","LEAVE"})
                    {
                        var copy=(GeneralEvent)canonical.ToMutable();
                        AccessTools.Method(typeof(GeneralEvent),"Finish").Invoke(copy,new object[]{page});
                        Check(copy.IsFinished && copy.CustomInitialPortraitPath==path,"all finished pages retain illustration");
                    }
                }
            }
            var paths=new object[]{entries.Select(e=>GeneralEventArt.Prefix+e.GetProperty("file").GetString()).Append("res://images/events/abyssal_baths.png")};
            Check(PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(EventModel),nameof(EventModel.GetAssetPaths)))
                .Any(i=>i.Calls(AccessTools.PropertyGetter(typeof(EventModel),"InitialPortraitPath"))),"native preload uses the same portrait getter");
            typeof(GeneralUIAssets).GetNestedType("PreloadOwnedAsset",BindingFlags.NonPublic)!.GetMethod("Prefix",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,paths);
            Check(((IEnumerable<string>)paths[0]).SequenceEqual(new[]{"res://images/events/abyssal_baths.png"}),"preload filter preserves native events");
            Check(!GeneralEventArt.Owns("res://KingdomGeneral/events/unknown.png") && !GeneralEventArt.Owns("res://images/events/abyssal_baths.png"),"foreign/unknown images not owned");
            var refresh=PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(NEventRoom),"RefreshEventState"));
            Check(!refresh.Any(i=>i.Calls(AccessTools.Method(typeof(NEventLayout),"SetPortrait"))),"native state refresh does not overwrite portrait");
            var initialize=PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(NEventLayout),"InitializeVisuals"));
            Check(initialize.Any(i=>i.Calls(AccessTools.Method(typeof(EventModel),nameof(EventModel.CreateInitialPortrait)))),"new and resumed room layouts load model portrait");
            return count;
        }
        finally {harmony.UnpatchAll(harmony.Id);}
    }
}

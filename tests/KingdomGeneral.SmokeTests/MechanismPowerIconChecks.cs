using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using HarmonyLib;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
internal static class MechanismPowerIconChecks
{
    public static void Setup()
    {
        var cache=(Dictionary<string,Texture2D>)AccessTools.Field(typeof(GeneralMechanismPowerIcons),"Textures").GetValue(null)!;
        foreach(var key in new[]{"Cooldown","DualHero","UnitedFront","Curse"})
        {
            var image=(ImageTexture)RuntimeHelpers.GetUninitializedObject(typeof(ImageTexture));
            GC.SuppressFinalize(image);cache[key]=image;
        }
    }
    public static int Run()
    {
        var count=0;
        void Check(bool value,string why){if(!value)throw new InvalidOperationException(why);count++;}
        var assembly=typeof(GeneralMechanismPowerIcons).Assembly;
        using var stream=assembly.GetManifestResourceStream("KingdomGeneral.Assets.MechanismPowerIcons.sources.json")!;
        using var manifest=JsonDocument.Parse(stream);
        foreach(var e in manifest.RootElement.GetProperty("entries").EnumerateArray())
        {
            using var png=assembly.GetManifestResourceStream("KingdomGeneral.Assets.MechanismPowerIcons."+e.GetProperty("file").GetString())!;
            using var bytes=new MemoryStream();png.CopyTo(bytes);var raw=bytes.ToArray();
            Check(Convert.ToHexString(SHA256.HashData(raw)).Equals(e.GetProperty("sha256").GetString(),StringComparison.OrdinalIgnoreCase),"Embedded mechanism icon SHA");
            Check(raw.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),"Real PNG signature");
            Check(System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(16,4))==256 && System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(20,4))==256,"Native icon size256");
        }
        foreach(var type in assembly.GetTypes().Where(t=>!t.IsAbstract && t.IsSubclassOf(typeof(PowerModel))))
        {
            var power=(PowerModel)typeof(ModelDb).GetMethods().Single(m=>m.Name=="Power" && m.IsGenericMethodDefinition && m.GetParameters().Length==0).MakeGenericMethod(type).Invoke(null,null)!;
            var key=power is GeneralCooldownPower?"Cooldown":power is GeneralDualHeroPower?"DualHero":power is GeneralUnitedFrontPower?"UnitedFront":power is GeneralCursePower?"Curse":null;
            Check(GeneralMechanismPowerIcons.Source(power)==key,"Exact four-power scope: "+type.Name);
            if(key is null)continue;
            Check(GeneralMechanismPowerIcons.TryGet(power,out var texture),"Dedicated texture available");
            Check(ReferenceEquals(power.Icon,texture) && ReferenceEquals(power.BigIcon,texture),"Native small and big getters use approved art");
            Check(ReferenceEquals(GeneralHeroPortraits.CombatIcon(power),texture) && ReferenceEquals(GeneralHeroPortraits.CombatFlashIcon(power),texture),"Bloodbar and flash use approved art");
            Check(ReferenceEquals(power.HoverTips.OfType<HoverTip>().First().Icon,texture),"HoverTip uses approved art");
            var mutable=power.ToMutable();
            Check(GeneralMechanismPowerIcons.TryGet(mutable,out var same) && ReferenceEquals(same,texture),"Mutable power shares immutable artwork cache");
        }
        var instructions=PatchProcessor.GetCurrentInstructions(AccessTools.Method(typeof(NPower),"Reload"));
        Check(instructions.Count(i=>i.Calls(AccessTools.Method(typeof(GeneralHeroPortraits),nameof(GeneralHeroPortraits.CombatIcon))))==1,"Only one native small-icon call site");
        return count;
    }
}

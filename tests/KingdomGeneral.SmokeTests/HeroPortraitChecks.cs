using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomGeneral.Mechanics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using System.Runtime.CompilerServices;

internal static class HeroPortraitChecks
{
    private static Texture2D _small = null!;
    private static Texture2D _big = null!;
    public static int Run()
    {
        var assembly = typeof(GeneralHeroPortraits).Assembly;
        using var manifest = assembly.GetManifestResourceStream("KingdomGeneral.Assets.HeroPortraits.sources.json")!;
        using var data = JsonDocument.Parse(manifest);
        var entries = data.RootElement.EnumerateArray().ToArray();
        var expected = Enum.GetValues<GeneralHero>().Select(GeneralHeroPortraits.PortraitSource).Distinct().Select(h => h.ToString()).Order().ToArray();
        // Validate the actual combat icon call site, not only the hover texture
        // getter. A getter can have been inlined before late mod registration.
        var reload = AccessTools.Method(typeof(NPower), "Reload");
        var instructions = PatchProcessor.GetCurrentInstructions(reload);
        if (!instructions.Any(code => code.operand is System.Reflection.MethodInfo method
            && method.DeclaringType == typeof(GeneralHeroPortraits) && method.Name == "CombatIcon"))
            throw new InvalidOperationException("Native NPower.Reload still uses the placeholder combat icon route.");
        if (!instructions.Any(code => code.Calls(AccessTools.Method(typeof(GeneralHeroPortraits), nameof(GeneralHeroPortraits.CombatFlashIcon))))
            || instructions.Any(code => code.Calls(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon)))
                || code.Calls(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.BigIcon)))))
            throw new InvalidOperationException("Both native combat texture assignments must reach the hero-aware routes.");
        if (!entries.Select(item=>item.GetProperty("hero").GetString()).Order().SequenceEqual(expected))
            throw new InvalidOperationException("Every hero must have one source-backed portrait.");
        foreach (var entry in entries)
        {
            var name = entry.GetProperty("hero").GetString();
            var identityFrame = name switch
            {
                "Asra" => "hero_portrait_0003",
                "Dianyun" => "hero_portrait_0014",
                "Nyru" => "hero_portraits_0003",
                _ => null
            };
            if (identityFrame != null && entry.GetProperty("frame").GetString() != identityFrame)
                throw new InvalidOperationException("Portrait identity differs from confirmed original hero: " + name);
            using var resource = assembly.GetManifestResourceStream($"KingdomGeneral.Assets.HeroPortraits.{name}.png")
                ?? throw new InvalidOperationException("Missing embedded portrait " + name);
            using var output = new MemoryStream(); resource.CopyTo(output); var bytes = output.ToArray();
            var size = entry.GetProperty("size").EnumerateArray().Select(n=>n.GetInt32()).ToArray();
            if (!bytes.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})
                || BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4)) != size[0]
                || BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4)) != size[1]
                || Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant() != entry.GetProperty("sha256").GetString())
                throw new InvalidOperationException("Embedded portrait differs from verified atlas crop: " + name);
        }
        // Keep native image creation out of this isolated process. Cached
        // texture identities exercise real production routing for every hero
        // and prove ordinary powers still choose their own small/big textures.
        var cache = (Dictionary<GeneralHero, Texture2D>)AccessTools.Field(typeof(GeneralHeroPortraits), "Textures").GetValue(null)!;
        var harmony = new Harmony("KingdomGeneral.HeadlessPortraitFallback");
        _small = DummyTexture(); _big = DummyTexture();
        var smallGetter = AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon));
        var bigGetter = AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.BigIcon));
        harmony.Patch(smallGetter, prefix: new HarmonyMethod(typeof(HeroPortraitChecks), nameof(SmallFallback)) { priority = Priority.Last });
        harmony.Patch(bigGetter, prefix: new HarmonyMethod(typeof(HeroPortraitChecks), nameof(BigFallback)) { priority = Priority.Last });
        try
        {
            foreach (var hero in Enum.GetValues<GeneralHero>())
            {
                var source = GeneralHeroPortraits.PortraitSource(hero);
                if (!cache.TryGetValue(source, out var texture)) { texture = DummyTexture(); cache.Add(source, texture); }
                var power = GeneralHeroCmd.Prototype(hero);
                if (!ReferenceEquals(GeneralHeroPortraits.CombatIcon(power), texture)
                    || !ReferenceEquals(GeneralHeroPortraits.CombatFlashIcon(power), texture))
                    throw new InvalidOperationException("Combat icon/flash use another hero's texture: " + hero);
            }
            if (!ReferenceEquals(GeneralHeroPortraits.CombatIcon(ModelDb.Power<WeakPower>()), _small)
                || !ReferenceEquals(GeneralHeroPortraits.CombatFlashIcon(ModelDb.Power<WeakPower>()), _big))
                throw new InvalidOperationException("Native non-hero small/big icons were changed.");
        }
        finally
        {
            cache.Clear();
            harmony.Unpatch(smallGetter, HarmonyPatchType.All, harmony.Id);
            harmony.Unpatch(bigGetter, HarmonyPatchType.All, harmony.Id);
        }
        return entries.Length + 3 + 2 + Enum.GetValues<GeneralHero>().Length * 2 + 2;
    }
    private static Texture2D DummyTexture()
    {
        var value = (ImageTexture)RuntimeHelpers.GetUninitializedObject(typeof(ImageTexture));
        GC.SuppressFinalize(value); return value;
    }
    private static bool SmallFallback(PowerModel __instance, ref Texture2D __result)
    { if (__instance is KingdomGeneral.Powers.GeneralHeroPower) return true; __result = _small; return false; }
    private static bool BigFallback(PowerModel __instance, ref Texture2D __result)
    { if (__instance is KingdomGeneral.Powers.GeneralHeroPower) return true; __result = _big; return false; }
}

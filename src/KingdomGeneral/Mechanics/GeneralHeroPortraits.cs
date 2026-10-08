using Godot;
using HarmonyLib;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using System.Runtime.CompilerServices;

namespace KingdomGeneral.Mechanics;

public static class GeneralHeroPortraits
{
    // Immutable art resources only; no combat state is cached here.
    private static readonly Dictionary<GeneralHero, Texture2D> Textures = [];
    public static void Register(Harmony harmony)
    {
        foreach (var property in new[] { nameof(PowerModel.Icon), nameof(PowerModel.BigIcon) })
            harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), property),
                prefix: new HarmonyMethod(typeof(GeneralHeroPortraits), nameof(Portrait)) { priority = Priority.First });
        // Reload may already contain an inlined small Icon getter before mod
        // initialization. Rewrite the native UI call site itself as well.
        harmony.Patch(AccessTools.Method(typeof(NPower), "Reload"),
            transpiler: new HarmonyMethod(typeof(GeneralHeroPortraits), nameof(CombatTextures)));
    }
    private static IEnumerable<CodeInstruction> CombatTextures(IEnumerable<CodeInstruction> instructions)
    {
        var small = AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon));
        var big = AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.BigIcon));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(small) || instruction.Calls(big))
            {
                instruction.opcode = System.Reflection.Emit.OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(GeneralHeroPortraits),
                    instruction.Calls(big) ? nameof(CombatFlashIcon) : nameof(CombatIcon));
            }
            yield return instruction;
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Texture2D CombatIcon(PowerModel model)
        => model is GeneralHeroPower hero ? GetPortrait(hero.Hero) : model.Icon;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Texture2D CombatFlashIcon(PowerModel model)
        => model is GeneralHeroPower hero ? GetPortrait(hero.Hero) : model.BigIcon;

    private static bool Portrait(PowerModel __instance, ref Texture2D __result)
    {
        if (__instance is not GeneralHeroPower hero) return true;
        __result = GetPortrait(hero.Hero);
        return false;
    }
    private static Texture2D GetPortrait(GeneralHero hero)
    {
        hero = PortraitSource(hero);
        if (!Textures.TryGetValue(hero, out var texture))
        {
            using var stream = typeof(GeneralHeroPortraits).Assembly.GetManifestResourceStream(
                $"KingdomGeneral.Assets.HeroPortraits.{hero}.png")
                ?? throw new InvalidOperationException($"Missing portrait: {hero}");
            using var bytes = new MemoryStream(); stream.CopyTo(bytes);
            using var image = new Image();
            var result = image.LoadPngFromBuffer(bytes.ToArray());
            if (result != Error.Ok) throw new InvalidOperationException($"Invalid portrait: {hero} ({result})");
            texture = ImageTexture.CreateFromImage(image);
            Textures.Add(hero, texture);
        }
        return texture;
    }
    public static GeneralHero PortraitSource(GeneralHero hero) => hero == GeneralHero.GeraldBeyond ? GeneralHero.Gerald : hero;
}

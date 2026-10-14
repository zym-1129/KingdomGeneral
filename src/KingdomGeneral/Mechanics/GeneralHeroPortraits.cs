using Godot;
using HarmonyLib;
using KingdomGeneral.Powers;
using KingdomGeneral.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using System.Runtime.CompilerServices;

namespace KingdomGeneral.Mechanics;

public static class GeneralHeroPortraits
{
    // Immutable art resources only; no combat state is cached here.
    private static readonly Dictionary<GeneralHero, Texture2D> Textures = [];
    private sealed record PortraitLayout(TextureRect.StretchModeEnum StretchMode);
    private static readonly ConditionalWeakTable<NCard, PortraitLayout> AncientLayouts = new();
    public static void Register(Harmony harmony)
    {
        foreach (var property in new[] { nameof(PowerModel.Icon), nameof(PowerModel.BigIcon) })
            harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), property),
                prefix: new HarmonyMethod(typeof(GeneralHeroPortraits), nameof(Portrait)) { priority = Priority.First });
        // Reload may already contain an inlined small Icon getter before mod
        // initialization. Rewrite the native UI call site itself as well.
        harmony.Patch(AccessTools.Method(typeof(NPower), "Reload"),
            transpiler: new HarmonyMethod(typeof(GeneralHeroPortraits), nameof(CombatTextures)));
        harmony.Patch(AccessTools.Method(typeof(NCard), "UpdatePortrait"),
            postfix: new HarmonyMethod(typeof(GeneralHeroPortraits), nameof(FitAncientHeroPortrait)));
    }
    private static void FitAncientHeroPortrait(NCard __instance)
    {
        if (__instance.Model is GeneralHeroCard { Rarity: CardRarity.Ancient })
        {
            var portrait = __instance.GetNode<TextureRect>("%AncientPortrait");
            AncientLayouts.GetValue(__instance, _ => new PortraitLayout(portrait.StretchMode));
            portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        }
        else if (AncientLayouts.TryGetValue(__instance, out var original))
        {
            // Card nodes can be reused for another model; restore its native layout.
            __instance.GetNode<TextureRect>("%AncientPortrait").StretchMode = original.StretchMode;
            AncientLayouts.Remove(__instance);
        }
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
        => model is GeneralHeroPower hero ? GetPortrait(hero.Hero)
            : GeneralTowerIcons.TryGet(model, out var texture) ? texture
            : GeneralTowerSkillPortraits.TryGetPowerIcon(model, out texture) ? texture
            : GeneralMechanismPowerIcons.TryGet(model, out texture) ? texture
            : GeneralCardPowerIcons.TryGet(model, out texture) ? texture : model.Icon;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Texture2D CombatFlashIcon(PowerModel model)
        => model is GeneralHeroPower hero ? GetPortrait(hero.Hero)
            : GeneralTowerIcons.TryGet(model, out var texture) ? texture
            : GeneralTowerSkillPortraits.TryGetPowerIcon(model, out texture) ? texture
            : GeneralMechanismPowerIcons.TryGet(model, out texture) ? texture
            : GeneralCardPowerIcons.TryGet(model, out texture) ? texture : model.BigIcon;

    private static bool Portrait(PowerModel __instance, ref Texture2D __result)
    {
        if (__instance is GeneralHeroPower hero) __result = GetPortrait(hero.Hero);
        else if (GeneralTowerSkillPortraits.TryGetPowerIcon(__instance, out var texture)) __result = texture;
        else if (GeneralMechanismPowerIcons.TryGet(__instance, out texture)) __result = texture;
        else if (GeneralCardPowerIcons.TryGet(__instance, out texture)) __result = texture;
        else return true;
        return false;
    }
    internal static Texture2D GetPortrait(GeneralHero hero)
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

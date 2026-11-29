using Godot;
using HarmonyLib;
using KingdomGeneral.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Models;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace KingdomGeneral.Mechanics;

public static class GeneralTechnologyPortraits
{
    // Resource cache only. Technology artwork never holds player/combat state.
    private static readonly HashSet<string> CardIds = ReadCardIds();
    private static readonly Dictionary<string, Texture2D> Textures = [];
    private sealed record Layout(TextureRect.StretchModeEnum StretchMode);
    private static readonly ConditionalWeakTable<NCard, Layout> Layouts = new();

    private static HashSet<string> ReadCardIds()
    {
        using var stream = typeof(GeneralTechnologyPortraits).Assembly.GetManifestResourceStream(
            "KingdomGeneral.Assets.TechnologyPortraits.sources.json")
            ?? throw new InvalidOperationException("Missing technology artwork manifest.");
        using var data = JsonDocument.Parse(stream);
        return data.RootElement.EnumerateArray().Select(e => e.GetProperty("card_id").GetString()!).ToHashSet();
    }
    public static bool HasPortrait(string cardId) => CardIds.Contains(cardId);

    public static bool NeedsBackdrop(MegaCrit.Sts2.Core.Models.CardModel? model) => model is GeneralCard card
        && (card is GeneralHeroCard || HasPortrait(card.DesignId) || GeneralTowerSkillPortraits.HasPortrait(card.DesignId)
            || GeneralHeroSpellPortraits.HasPortrait(card.DesignId) || GeneralTowerPortraits.HasPortrait(card.DesignId)
            || GeneralBasicTowerPortraits.HasPortrait(card.DesignId) || GeneralSupplementalPortraits.HasPortrait(card.DesignId));

    private const string BackdropName = "GeneralPortraitBackdrop";
    private static void SetBackdrop(TextureRect portrait, bool visible)
    {
        var backdrop = portrait.GetNodeOrNull<ColorRect>(BackdropName);
        if (visible && backdrop is null)
        {
            // The native playable-card highlight sits behind the illustration.
            // Cover both transparent pixels and aspect-fitting gutters while
            // leaving the card's exterior highlight and the source PNG intact.
            backdrop = new ColorRect
            {
                Name = BackdropName, Color = new Color("2B2520"),
                MouseFilter = Control.MouseFilterEnum.Ignore, ShowBehindParent = true
            };
            portrait.AddChild(backdrop);
            backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        if (backdrop is not null) backdrop.Visible = visible;
    }

    internal static Texture2D? GetPortrait(string cardId)
    {
        if (!HasPortrait(cardId)) return null;
        if (!Textures.TryGetValue(cardId, out var texture))
        {
            using var stream = typeof(GeneralTechnologyPortraits).Assembly.GetManifestResourceStream(
                $"KingdomGeneral.Assets.TechnologyPortraits.{cardId}.png")
                ?? throw new InvalidOperationException($"Missing technology artwork: {cardId}");
            using var bytes = new MemoryStream(); stream.CopyTo(bytes);
            using var image = new Image();
            var result = image.LoadPngFromBuffer(bytes.ToArray());
            if (result != Error.Ok) throw new InvalidOperationException($"Invalid technology artwork: {cardId} ({result})");
            texture = ImageTexture.CreateFromImage(image); Textures.Add(cardId, texture);
        }
        return texture;
    }

    public static void Register(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(NCard), "UpdatePortrait"),
            postfix: new HarmonyMethod(typeof(GeneralTechnologyPortraits), nameof(FitPortrait)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.BigPortrait)),
            prefix: new HarmonyMethod(typeof(GeneralTechnologyPortraits), nameof(UseInspectPortrait)));
    }

    private static bool UseInspectPortrait(CardModel __instance, ref Texture2D __result)
    {
        // Inspect overwrites NCard's portrait after UpdateVisuals, bypassing
        // BaseLib's normal Portrait hook. Our embedded PNGs already contain
        // the full image; use the same cached texture and construction variant.
        if (__instance is not GeneralCard card || card.CustomPortrait is not { } portrait) return true;
        __result = portrait;
        return false;
    }

    private static void FitPortrait(NCard __instance)
    {
        var needsBackdrop = NeedsBackdrop(__instance.Model);
        // Each background inherits its portrait's native visibility and mask.
        // Reused nodes hide it again for missing artwork and other characters.
        SetBackdrop(__instance.GetNode<TextureRect>("%Portrait"), needsBackdrop);
        SetBackdrop(__instance.GetNode<TextureRect>("%AncientPortrait"), needsBackdrop);
        // Keep a single fitting hook so reused nodes restore their original layout
        // when moving between technology, tower skills, hero skills/spells, tower illustrations and other artwork.
        if (__instance.Model is GeneralCard card && (HasPortrait(card.DesignId) || GeneralTowerSkillPortraits.HasPortrait(card.DesignId)
            || GeneralHeroSpellPortraits.HasPortrait(card.DesignId) || GeneralTowerPortraits.HasPortrait(card.DesignId)
            || GeneralBasicTowerPortraits.HasPortrait(card.DesignId) || GeneralSupplementalPortraits.HasPortrait(card.DesignId)))
        {
            var portrait = __instance.GetNode<TextureRect>("%Portrait");
            Layouts.GetValue(__instance, _ => new Layout(portrait.StretchMode));
            portrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        }
        else if (Layouts.TryGetValue(__instance, out var original))
        {
            __instance.GetNode<TextureRect>("%Portrait").StretchMode = original.StretchMode;
            Layouts.Remove(__instance);
        }
    }
}

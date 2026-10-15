using Godot;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Modding;
using System.Text.Json;

namespace KingdomGeneral;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    public static void Initialize()
    {
        GeneralUIAssets.Register();
        GeneralItemArt.Register();
        GeneralEventArt.Register();
        GeneralNonCombatAnimations.Register();
        GeneralNonCombatAnimations.PrepareScenes();
        GeneralCooldownPile.Register();
        GeneralSpellKeywords.Register();
        GeneralCombatPatches.Register();
        GeneralDialoguePatches.Register();
        GeneralPotionCatalogPatches.Register();
        GeneralSelectionPoster.Register();
        using var manifest = typeof(Entry).Assembly.GetManifestResourceStream("KingdomGeneral.KingdomGeneral.json")!;
        using var metadata = JsonDocument.Parse(manifest);
        GD.Print($"[KingdomGeneral] {metadata.RootElement.GetProperty("version").GetString()} loaded: original tower construction icons enabled; BaseLib required.");
    }
}

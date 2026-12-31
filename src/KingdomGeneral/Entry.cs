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
        KingdomGeneral.Localization.GeneralLocalization.Register();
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
        var mod = metadata.RootElement;
        var baseLib = mod.GetProperty("dependencies").EnumerateArray()
            .Single(dep => dep.GetProperty("id").GetString() == "BaseLib");
        GD.Print($"[KingdomGeneral] {mod.GetProperty("version").GetString()} loaded. Requires STS2 >= {mod.GetProperty("min_game_version").GetString()}, BaseLib >= {baseLib.GetProperty("min_version").GetString()}.");
    }
}

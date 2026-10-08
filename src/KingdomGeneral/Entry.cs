using Godot;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Modding;

namespace KingdomGeneral;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    public static void Initialize()
    {
        GeneralCooldownPile.Register();
        GeneralSpellKeywords.Register();
        GeneralCombatPatches.Register();
        GeneralDialoguePatches.Register();
        GeneralRelicCatalogDiagnostics.Register();
        GD.Print("[KingdomGeneral] 0.9.4 loaded: relic compendium/preview fixes and Merchant Guild upgrade; BaseLib required.");
    }
}

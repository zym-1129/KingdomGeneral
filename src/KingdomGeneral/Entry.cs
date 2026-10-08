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
        GeneralPotionCatalogPatches.Register();
        GD.Print("[KingdomGeneral] 0.10.2 loaded: explicit missing-art placeholders for General relics and potions; BaseLib required.");
    }
}

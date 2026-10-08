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
        GD.Print("[KingdomGeneral] 0.12.0 loaded: General ancient cards use BaseLib transcendence/tome integration; fatal protection is once per combat; BaseLib required.");
    }
}

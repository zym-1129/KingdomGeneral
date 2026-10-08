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
        GD.Print("[KingdomGeneral] 0.9.2 loaded: one General exclusive relic per Common/Uncommon/Rare/Shop rarity; BaseLib required.");
    }
}

using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace KingdomGeneral;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    public static void Initialize()
    {
        // BaseLib discovers the character model through the loaded assembly.
        GD.Print("[KingdomGeneral] 0.1.0 loaded: character-selection prototype; BaseLib required.");
    }
}

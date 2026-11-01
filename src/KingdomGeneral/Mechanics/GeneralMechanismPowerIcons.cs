using Godot;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Models;
namespace KingdomGeneral.Mechanics;

public static class GeneralMechanismPowerIcons
{
    // Immutable art only; no player or battle state is cached.
    private static readonly Dictionary<string, Texture2D> Textures = [];
    public static string? Source(PowerModel model) => model switch
    {
        GeneralCooldownPower => "Cooldown",
        GeneralDualHeroPower => "DualHero",
        GeneralUnitedFrontPower => "UnitedFront",
        GeneralCursePower => "Curse",
        _ => null
    };
    public static bool TryGet(PowerModel model, out Texture2D texture)
    {
        if (Source(model) is not { } key) { texture = null!; return false; }
        if (Textures.TryGetValue(key, out texture!)) return true;
        using var stream = typeof(GeneralMechanismPowerIcons).Assembly.GetManifestResourceStream(
            $"KingdomGeneral.Assets.MechanismPowerIcons.{key}.png")
            ?? throw new InvalidDataException("Missing mechanism icon: " + key);
        using var bytes = new MemoryStream(); stream.CopyTo(bytes);
        using var image = new Image();
        if (image.LoadPngFromBuffer(bytes.ToArray()) != Error.Ok) throw new InvalidDataException(key);
        texture = ImageTexture.CreateFromImage(image);
        Textures[key] = texture;
        return true;
    }
}

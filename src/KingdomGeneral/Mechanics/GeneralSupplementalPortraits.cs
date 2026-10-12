using Godot;
using System.Text.Json;

namespace KingdomGeneral.Mechanics;

public static class GeneralSupplementalPortraits
{
    // Immutable asset identities and texture cache only; no player/combat state.
    private static readonly HashSet<string> CardIds = ReadCardIds();
    private static readonly Dictionary<string, Texture2D> Textures = [];

    private static HashSet<string> ReadCardIds()
    {
        using var stream = typeof(GeneralSupplementalPortraits).Assembly.GetManifestResourceStream(
            "KingdomGeneral.Assets.SupplementalPortraits.sources.json")
            ?? throw new InvalidOperationException("Missing supplemental card artwork manifest.");
        using var data = JsonDocument.Parse(stream);
        return data.RootElement.EnumerateArray().Select(e => e.GetProperty("card_id").GetString()!).ToHashSet();
    }

    public static bool HasPortrait(string cardId) => CardIds.Contains(cardId);

    internal static Texture2D? GetPortrait(string cardId)
    {
        if (!HasPortrait(cardId)) return null;
        if (!Textures.TryGetValue(cardId, out var texture))
        {
            using var stream = typeof(GeneralSupplementalPortraits).Assembly.GetManifestResourceStream(
                $"KingdomGeneral.Assets.SupplementalPortraits.{cardId}.png")
                ?? throw new InvalidOperationException($"Missing supplemental card artwork: {cardId}");
            using var bytes = new MemoryStream(); stream.CopyTo(bytes);
            using var image = new Image();
            var result = image.LoadPngFromBuffer(bytes.ToArray());
            if (result != Error.Ok) throw new InvalidOperationException($"Invalid supplemental card artwork: {cardId} ({result})");
            texture = ImageTexture.CreateFromImage(image); Textures.Add(cardId, texture);
        }
        return texture;
    }
}

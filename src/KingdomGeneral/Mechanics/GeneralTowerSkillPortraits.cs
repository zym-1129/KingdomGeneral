using Godot;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Models;
using System.Text.Json;

namespace KingdomGeneral.Mechanics;

public static class GeneralTowerSkillPortraits
{
    // Immutable asset identities and texture cache only; no player/combat state.
    private static readonly HashSet<string> CardIds = ReadCardIds();
    private static readonly Dictionary<string, Texture2D> Textures = [];

    private static HashSet<string> ReadCardIds()
    {
        using var stream = typeof(GeneralTowerSkillPortraits).Assembly.GetManifestResourceStream(
            "KingdomGeneral.Assets.TowerSkillPortraits.sources.json")
            ?? throw new InvalidOperationException("Missing tower skill artwork manifest.");
        using var data = JsonDocument.Parse(stream);
        return data.RootElement.EnumerateArray().Select(e => e.GetProperty("card_id").GetString()!).ToHashSet();
    }

    public static bool HasPortrait(string cardId) => CardIds.Contains(cardId);

    public static string? PowerSource(PowerModel model) => model is GeneralPassivePower passive
        && HasPortrait(passive.CardId) ? passive.CardId : null;

    public static bool TryGetPowerIcon(PowerModel model, out Texture2D texture)
    {
        if (PowerSource(model) is not { } id) { texture = null!; return false; }
        texture = GetPortrait(id)!;
        return true;
    }

    internal static Texture2D? GetPortrait(string cardId)
    {
        if (!HasPortrait(cardId)) return null;
        if (!Textures.TryGetValue(cardId, out var texture))
        {
            using var stream = typeof(GeneralTowerSkillPortraits).Assembly.GetManifestResourceStream(
                $"KingdomGeneral.Assets.TowerSkillPortraits.{cardId}.png")
                ?? throw new InvalidOperationException($"Missing tower skill artwork: {cardId}");
            using var bytes = new MemoryStream(); stream.CopyTo(bytes);
            using var image = new Image();
            var result = image.LoadPngFromBuffer(bytes.ToArray());
            if (result != Error.Ok) throw new InvalidOperationException($"Invalid tower skill artwork: {cardId} ({result})");
            texture = ImageTexture.CreateFromImage(image); Textures.Add(cardId, texture);
        }
        return texture;
    }
}

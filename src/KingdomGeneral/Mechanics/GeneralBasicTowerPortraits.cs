using Godot;
using KingdomGeneral.Cards;
using System.Text.Json;

namespace KingdomGeneral.Mechanics;

public static class GeneralBasicTowerPortraits
{
    // Resource identities/cache only. ConstructionChoiceLevel is presentation metadata.
    private static readonly HashSet<string> CardIds = ReadCardIds();
    private static readonly Dictionary<string, Texture2D> Textures = [];

    private static HashSet<string> ReadCardIds()
    {
        using var stream = typeof(GeneralBasicTowerPortraits).Assembly.GetManifestResourceStream(
            "KingdomGeneral.Assets.BasicTowerPortraits.sources.json")
            ?? throw new InvalidOperationException("Missing basic tower encyclopedia artwork manifest.");
        using var data = JsonDocument.Parse(stream);
        return data.RootElement.EnumerateArray().Select(e => e.GetProperty("card_id").GetString()!).ToHashSet();
    }

    public static bool HasPortrait(string cardId) => CardIds.Contains(cardId);

    internal static Texture2D? GetPortrait(GeneralCard card)
    {
        if (!HasPortrait(card.DesignId)) return null;
        if (card.ConstructionChoiceLevel == 4)
            return GeneralTowerPortraits.GetPortrait(card.ConstructionChoiceBranch switch
            {
                GeneralTowerBranch.Rangers => "GENERAL_RANGERS_HIDEOUT",
                GeneralTowerBranch.Musketeers => "GENERAL_MUSKETEER_GARRISON",
                GeneralTowerBranch.ArcaneArchers => "GENERAL_ARCANE_ARCHERS",
                GeneralTowerBranch.HolyOrder => "GENERAL_HOLY_ORDER",
                GeneralTowerBranch.Barbarians => "GENERAL_BARBARIAN_HALL",
                GeneralTowerBranch.BladeSingers => "GENERAL_BLADE_SINGERS_HALL",
                GeneralTowerBranch.Sorcerer => "GENERAL_SORCERER_MAGE",
                GeneralTowerBranch.BlazingGem => "GENERAL_BLAZING_GEM",
                GeneralTowerBranch.Mausoleum => "GENERAL_SPECTERS_MAUSOLEUM",
                GeneralTowerBranch.Tesla => "GENERAL_TESLA_X104",
                GeneralTowerBranch.BattleMecha => "GENERAL_BATTLE_MECHA_T200",
                GeneralTowerBranch.Dwaarp => "GENERAL_DWAARP",
                _ => throw new InvalidOperationException("IV construction artwork needs a selected branch.")
            });
        var level = card.ConstructionChoiceLevel == 0 ? 1 : card.ConstructionChoiceLevel;
        var assetId = card.DesignId["GENERAL_BUILD_".Length..] + "_" + level;
        if (!Textures.TryGetValue(assetId, out var texture))
        {
            using var stream = typeof(GeneralBasicTowerPortraits).Assembly.GetManifestResourceStream(
                $"KingdomGeneral.Assets.BasicTowerPortraits.{assetId}.png")
                ?? throw new InvalidOperationException($"Missing basic tower encyclopedia artwork: {assetId}");
            using var bytes = new MemoryStream(); stream.CopyTo(bytes);
            using var image = new Image();
            var result = image.LoadPngFromBuffer(bytes.ToArray());
            if (result != Error.Ok) throw new InvalidOperationException($"Invalid basic tower artwork: {assetId} ({result})");
            texture = ImageTexture.CreateFromImage(image); Textures.Add(assetId, texture);
        }
        return texture;
    }
}

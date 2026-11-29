using System.Collections.Frozen;
using System.Reflection;
using System.Text.Json;
using KingdomGeneral.Localization;

namespace KingdomGeneral.Cards;

internal sealed record CardDefinition(
    string Id, string ClassName, string Name, string Pool, string Type, string Rarity,
    string Target, int Cost, int UpgradedCost, string[] StandardKeywords,
    string Description, string BaseText, string UpgradedText, bool Implemented);

internal static class GeneralCardCatalog
{
    // Immutable presentation data only; no player or combat state is stored here.
    private static readonly FrozenDictionary<string, CardDefinition> Definitions = Load();

    public static CardDefinition Get(string id) => Definitions[id];
    private static readonly Lazy<FrozenDictionary<string, CardDefinition>> Traditional = new(() =>
        GeneralLocalization.Read("cards", "zht").Deserialize<CardDefinition[]>(new JsonSerializerOptions
            { PropertyNameCaseInsensitive = true })!.ToFrozenDictionary(card => card.Id));
    private static readonly Lazy<FrozenDictionary<string, CardDefinition>> English = new(() =>
        GeneralLocalization.Read("cards", "eng").Deserialize<CardDefinition[]>(new JsonSerializerOptions
            { PropertyNameCaseInsensitive = true })!.ToFrozenDictionary(card => card.Id));
    public static CardDefinition GetLocalized(string id) => GeneralLocalization.Language switch
        { "zht" => Traditional.Value[id], "eng" => English.Value[id], _ => Definitions[id] };

    private static FrozenDictionary<string, CardDefinition> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
            "KingdomGeneral.Localization.zhs.cards.json")
            ?? throw new InvalidOperationException("将军卡牌文本未嵌入程序集。");
        var cards = JsonSerializer.Deserialize<CardDefinition[]>(stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("将军卡牌目录为空。");
        if (cards.Length != 98) throw new InvalidOperationException("将军卡牌目录应包含98种牌。");
        return cards.ToFrozenDictionary(card => card.Id);
    }
}

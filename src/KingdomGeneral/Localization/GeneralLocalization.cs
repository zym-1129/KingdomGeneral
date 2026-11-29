using System.Reflection;
using System.Text.Json;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Text.RegularExpressions;
using BaseLib.Abstracts;
using BaseLib.Patches.Localization;
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Localization;

internal static class GeneralLocalization
{
    // Immutable text caches only. No player, combat or save state is stored here.
    private static readonly ConcurrentDictionary<(string Language, string Resource), JsonElement> Resources = new();
    private static FrozenDictionary<string, FrozenDictionary<string, FrozenDictionary<string, string>>>? _modelTables;
    [ThreadStatic] private static string? _requestedLanguage;
    internal static string Language => _requestedLanguage ?? SelectLanguage(LocManager.Instance?.Language);
    internal static string SelectLanguage(string? language) => language is "zht" or "eng" ? language : "zhs";
    internal static IDisposable UseLanguage(string language) => new LanguageScope(SelectLanguage(language));
    private sealed class LanguageScope : IDisposable
    {
        private readonly string? _previous = _requestedLanguage;
        public LanguageScope(string language) => _requestedLanguage = language;
        public void Dispose() => _requestedLanguage = _previous;
    }
    internal static JsonElement Read(string resource, string? language = null) => Resources.GetOrAdd(
        (SelectLanguage(language ?? Language), resource), key =>
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                $"KingdomGeneral.Localization.{key.Language}.{key.Resource}.json")
                ?? Assembly.GetExecutingAssembly().GetManifestResourceStream($"KingdomGeneral.Localization.zhs.{key.Resource}.json")
                ?? throw new InvalidOperationException("Missing General localization resource: " + key.Resource);
            using var document = JsonDocument.Parse(stream);
            return document.RootElement.Clone();
        });
    public static List<(string, string)> Load(string resource = "characters", string? section = null)
    {
        JsonElement Section(string language) => section is null ? Read(resource, language) : Read(resource, language).GetProperty(section);
        var entries = Section("zhs").Deserialize<Dictionary<string, string>>()!;
        if (Language != "zhs") foreach (var (key, value) in Section(Language).Deserialize<Dictionary<string, string>>()!) entries[key] = value;
        return entries.Select(entry => (entry.Key, entry.Value)).ToList();
    }
    public static string Text(string key)
    {
        var content = Read("ui");
        return content.TryGetProperty(key, out var text) ? text.GetString()! : Read("ui", "zhs").GetProperty(key).GetString()!;
    }
    public static string SoldierSummary(int level) => Text("soldierSummary." + Math.Clamp(level, 1, 4));
    private static readonly Lazy<(Regex Pattern, Dictionary<string, string> Terms)> RuleTerms = new(() =>
    {
        var terms = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var language in new[] { "zht", "eng" })
        {
            foreach (var item in Read("ui", "zhs").EnumerateObject().Where(item => item.Name.StartsWith("term.", StringComparison.Ordinal)))
                terms[Read("ui", language).GetProperty(item.Name).GetString()!] = item.Value.GetString()!;
            foreach (var item in Read("monsters", "zhs").EnumerateObject())
                if (item.Value.TryGetProperty("name", out var name)) terms[Read("monsters", language).GetProperty(item.Name).GetProperty("name").GetString()!] = name.GetString()!;
        }
        // English inflections are presentation only. Match whole words in one
        // pass, so "Archer Tower" cannot become an unrelated generic Tower.
        foreach (var (singular, plural) in new[] { ("Hero", "Heroes"), ("Spell", "Spells"), ("Tower", "Towers"),
            ("soldier", "soldiers"), ("Summon", "Summoned"), ("Footman", "Footmen"), ("Knight", "Knights"),
            ("Paladin", "Paladins"), ("Barbarian", "Barbarians"), ("Bladesinger", "Bladesingers"), ("Guardian Gargoyle", "Guardian Gargoyles") })
            terms[plural] = terms[singular];
        var alternatives = terms.Keys.OrderByDescending(key => key.Length).Select(key =>
            Regex.IsMatch(key, "^[A-Za-z]") ? @"\b" + Regex.Escape(key) + @"\b" : Regex.Escape(key));
        return (new Regex(string.Join("|", alternatives), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), terms);
    });
    // Semantic hover matching uses the unchanged source wording, never display text.
    internal static string SimplifyRules(string text)
    {
        var (pattern, terms) = RuleTerms.Value;
        return pattern.Replace(text, match => terms[match.Value]);
    }

    public static void Register()
    {
        var harmony = new Harmony("KingdomGeneral.Localization");
        harmony.CreateClassProcessor(typeof(ModelsReady)).Patch();
        harmony.CreateClassProcessor(typeof(LanguageTables)).Patch();
    }
    internal static void InitializeModels(IEnumerable<AbstractModel> models)
    {
        var owned = models.Where(model => model.GetType().Namespace?.StartsWith("KingdomGeneral.", StringComparison.Ordinal) == true
            && model is ILocalizationProvider).ToArray();
        _modelTables = new[] { "zhs", "zht", "eng" }.ToFrozenDictionary(language => language, language =>
        {
            using var scope = UseLanguage(language);
            var tables = new Dictionary<string, Dictionary<string, string>>();
            foreach (var model in owned)
            {
                var provider = (ILocalizationProvider)model;
                var table = provider.LocTable ?? model switch
                {
                    CardModel => "cards", PowerModel => "powers", CharacterModel => "characters", MonsterModel => "monsters",
                    RelicModel => "relics", PotionModel => "potions", EventModel => "events", EncounterModel => "encounters",
                    _ => throw new InvalidOperationException("Unknown General localization table: " + model.Id)
                };
                if (!tables.TryGetValue(table, out var entries)) tables[table] = entries = new();
                foreach (var (key, value) in provider.Localization ?? []) entries[model.Id.Entry + "." + key] = SimpleLoc.TrySimplify(value);
            }
            return tables.ToFrozenDictionary(pair => pair.Key, pair => pair.Value.ToFrozenDictionary());
        });
    }
    internal static void MergeTables(string language, Dictionary<string, LocTable> tables)
    {
        if (_modelTables is null) return;
        foreach (var (name, values) in _modelTables[SelectLanguage(language)])
            if (tables.TryGetValue(name, out var table)) table.MergeWith(values.ToDictionary(pair => pair.Key, pair => pair.Value));
        // Native HoverTipFactory caches formatted strings, not LocStrings. Drop
        // only our entries before UI callbacks; leave all other Mods untouched.
        var keywords = (Dictionary<CardKeyword, HoverTip>)AccessTools.Field(typeof(HoverTipFactory), "_keywordHoverTips").GetValue(null)!;
        foreach (var keyword in new[] { GeneralSpellKeywords.Spell, GeneralSpellKeywords.Cooldown1, GeneralSpellKeywords.Cooldown2,
            GeneralSpellKeywords.Cooldown3, GeneralSpellKeywords.Cooldown4, GeneralSpellKeywords.Tower, GeneralSpellKeywords.Hero })
            keywords.Remove(keyword);
        var potions = (Dictionary<ModelId, HoverTip>)AccessTools.Field(typeof(HoverTipFactory), "_potionHoverTips").GetValue(null)!;
        foreach (var id in potions.Keys.Where(id => id.Entry.StartsWith("KINGDOMGENERAL-", StringComparison.Ordinal)).ToArray())
            potions.Remove(id);
    }
    [HarmonyPatch(typeof(ModelDb), "Init")]
    private static class ModelsReady
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(Dictionary<ModelId, AbstractModel> ____contentById) => InitializeModels(____contentById.Values);
    }
    [HarmonyPatch(typeof(LocManager), "SetLanguageInternal")]
    private static class LanguageTables
    {
        // The path is loaded before LocManager.Language changes. Merge into the
        // new tables before native locale callbacks, using the explicit argument.
        private static void Prefix(string language, Dictionary<string, LocTable> tables) => MergeTables(language, tables);
    }
}

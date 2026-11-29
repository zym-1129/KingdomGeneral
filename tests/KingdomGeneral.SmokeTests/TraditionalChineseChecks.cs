using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using HarmonyLib;
using BaseLib.Abstracts;
using KingdomGeneral.Cards;
using KingdomGeneral.CardPools;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.TestSupport;

internal static class TraditionalChineseChecks
{
    private static Func<string, Dictionary<string, string>> _read = null!;
    private static string? _callbackTitle;
    private static bool ReadTable(string path, ref Dictionary<string, string> __result)
    { __result = _read(path["res://".Length..]); return false; }
    private static bool ObserveCallback()
    {
        _callbackTitle = new LocString("characters", ModelDb.Character<General>().Id.Entry + ".title").GetFormattedText();
        return false;
    }
    public static int Run(Func<string, Dictionary<string, string>> read)
    {
        var count = 0;
        void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException("Traditional Chinese: " + message); count++; }
        var mod = typeof(GeneralCard).Assembly;
        var helper = mod.GetType("KingdomGeneral.Localization.GeneralLocalization", true)!;
        var flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        var instance = LocManager.Instance;
        var tablesField = AccessTools.Field(typeof(LocManager), "_tables");
        var original = (Dictionary<string, LocTable>)tablesField.GetValue(instance)!;
        var originalLanguage = instance.Language;
        var originalCulture = instance.CultureInfo;
        var originalComparer = instance.StringComparer;
        var originalValidation = instance.ValidationErrors;
        var originalTestMode = TestMode.IsOn;
        var harmony = new Harmony("KingdomGeneral.TraditionalChineseChecks");
        _read = read;
        var load = AccessTools.Method(typeof(LocManager), "LoadTable");
        harmony.Patch(load, prefix: new HarmonyMethod(typeof(TraditionalChineseChecks), nameof(ReadTable)));
        harmony.Patch(AccessTools.Method(typeof(LocManager), "TriggerLocaleChange"), prefix: new HarmonyMethod(typeof(TraditionalChineseChecks), nameof(ObserveCallback)));
        helper.GetMethod("Register", flags)!.Invoke(null, null);
        try
        {
            var models = (Dictionary<ModelId, AbstractModel>)AccessTools.Field(typeof(ModelDb), "_contentById").GetValue(null)!;
            helper.GetMethod("InitializeModels", flags)!.Invoke(null, [models.Values]);
            Check(mod.GetManifestResourceNames().Count(n => n.StartsWith("KingdomGeneral.Localization.zht.", StringComparison.Ordinal)) == 12, "Twelve Traditional tables embedded");
            Check(mod.GetManifestResourceNames().Count(n => n.StartsWith("KingdomGeneral.Localization.zhs.", StringComparison.Ordinal)) == 12, "Twelve source tables embedded");
            foreach (var language in new[] { "zht", "eng", "zhs", "zht" })
            {
                var fresh = original.Keys.ToDictionary(name => name, name => new LocTable(name,
                    (Dictionary<string, string>)load.Invoke(null, ["res://localization/" + language + "/" + name + ".json"])!, null));
                // Real native state transition and General prefix. Only callback
                // dispatch/rendering is intercepted; no user settings or saves.
                TestMode.IsOn = false;
                AccessTools.Method(typeof(LocManager), "SetLanguageInternal").Invoke(instance, [language, fresh, false, new List<LocValidationError>()]);
                TestMode.IsOn = originalTestMode;
                var expected = language == "eng" ? "The General" : language == "zht" ? "將軍" : "将军";
                Check(_callbackTitle == expected, "New tables available before native locale callbacks: " + language);
                Check(new LocString("characters", ModelDb.Character<General>().Id.Entry + ".shortTitle").GetFormattedText() == (language == "eng" ? "General" : expected), "Mode short title follows language: " + language);
                Check((string)helper.GetMethod("Text", flags)!.Invoke(null, ["hero.stunUnused"])! == (language == "eng" ? "unused" : language == "zht" ? "未發動" : "未发动"), "Dynamic hero state text: " + language);
                var ancientValues = (Dictionary<string, string>)AccessTools.Field(typeof(LocTable), "_translations").GetValue(fresh["ancients"])!;
                Check(ancientValues.Any(p => p.Key.Contains(ModelDb.Character<General>().Id.Entry, StringComparison.Ordinal)
                    && p.Value == (language == "eng" ? "Respond" : language == "zht" ? "回應" : "回应")), "Dialogue uses path locale before current Language changes");
                if (language != "zht") continue;
                using var catalog = JsonDocument.Parse(mod.GetManifestResourceStream("KingdomGeneral.Localization.zht.cards.json")!);
                var entries = catalog.RootElement.EnumerateArray().ToDictionary(c => c.GetProperty("id").GetString()!, c => c.Clone());
                foreach (var canonical in ModelDb.CardPool<GeneralCardPool>().AllCards.Cast<GeneralCard>())
                {
                    var (combat, player, enemy) = SpellCombatChecks.MakeCombat();
                    var card = (GeneralCard)combat.CreateCard(canonical, player);
                    player.PlayerCombatState!.Hand.AddInternal(card);
                    Check(card.Title == entries[card.DesignId].GetProperty("name").GetString(), "Card title " + card.DesignId);
                    var text = card.GetDescriptionForPile(PileType.None);
                    Check(text.Length > 0 && !Regex.IsMatch(text, "伤害|获得|张牌|选择|敌人|格挡"), "Traditional body and automatic keywords " + card.DesignId);
                    card.UpgradeInternal();
                    var preview = card.GetDescriptionForUpgradePreview();
                    card.FinalizeUpgradeInternal();
                    var finalized = card.GetDescriptionForUpgradePreview();
                    Check(preview.Length > 0 && finalized.Length > 0 && !Regex.IsMatch(finalized, @"\{(?:Damage|Block|IfUpgraded)"), "Both upgrade rendering paths " + card.DesignId);
                    if (card.DesignId == "GENERAL_SUPPLY_LINE")
                        Check(preview.Contains("[green]14[/green]") && finalized.Contains("[green]14[/green]"), "Legionnaires upgrade highlights survive finalization");
                }
                foreach (var power in models.Values.OfType<PowerModel>().Where(power => power.GetType().Namespace?.StartsWith("KingdomGeneral.", StringComparison.Ordinal) == true))
                {
                    var values = (Dictionary<string, string>)AccessTools.Field(typeof(LocTable), "_translations").GetValue(fresh["powers"])!;
                    var declared = ((ILocalizationProvider)power).Localization!;
                    Check(declared.All(pair => values.TryGetValue(power.Id.Entry + "." + pair.Item1, out var text) && text == pair.Item2), "Power prototype refreshed after language switch " + power.Id);
                }
                var constructionId = ModelDb.CardPool<GeneralCardPool>().AllCards.Cast<GeneralCard>().Single(c => c.DesignId == "GENERAL_ESTABLISH_LINE").Id.Entry;
                Check(new LocString("cards", constructionId + ".selectionScreenPrompt").GetFormattedText() == "選擇要建造或升級的防禦塔。", "Construction selection prompt localized");
                Check(GeneralSoldierHoverTips.ForText("召集1名聖騎士。").Count() == 1, "Paladin tooltip does not also match knight");
                Check(GeneralSoldierHoverTips.MentionsSpecies("召集1名騎士。"), "Traditional species matching");
            }
            Check((string)helper.GetMethod("SelectLanguage", flags)!.Invoke(null, ["jpn"])! == "zhs", "Other locales retain source fallback");
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
            tablesField.SetValue(instance, original);
            AccessTools.Property(typeof(LocManager), "Language").SetValue(instance, originalLanguage);
            AccessTools.Property(typeof(LocManager), "CultureInfo").SetValue(instance, originalCulture);
            AccessTools.Property(typeof(LocManager), "StringComparer").SetValue(instance, originalComparer);
            AccessTools.Property(typeof(LocManager), "ValidationErrors").SetValue(instance, originalValidation);
            TestMode.IsOn = originalTestMode;
        }
        return count;
    }
}

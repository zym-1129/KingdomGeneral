using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using BaseLib.Abstracts;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.CardPools;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.TestSupport;

internal static class EnglishLocalizationChecks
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
    private static bool NoIcon(ref Godot.Texture2D? __result) { __result = null; return false; }
    public static async Task<int> Run(Func<string, Dictionary<string, string>> read)
    {
        var count = 0;
        void Check(bool condition, string reason) { count++; if (!condition) throw new InvalidOperationException("English localization: " + reason); }
        static bool Clean(string? text) => !string.IsNullOrWhiteSpace(text) && !Regex.IsMatch(text, @"[\u3400-\u9fff]|\{[A-Za-z_]");
        static string Plain(string text)
        {
            text = Regex.Replace(text, @"\{energyPrefix:energyIcons\((\d+)\)\}", m => string.Concat(Enumerable.Repeat("[Energy]", int.Parse(m.Groups[1].Value))));
            text = text.Replace("[img]res://KingdomGeneral/ui/Inline.png[/img]", "[Energy]");
            return Regex.Replace(text, @"\[(?!Energy\])[^\]]+\]", "");
        }
        static bool ExactBody(GeneralCard card, string actual, string authored)
        {
            authored = Regex.Replace(authored, @"\{(\w+):diff\(\)\}", m => card.DynamicVars[m.Groups[1].Value].BaseValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
            actual = Plain(actual); authored = Plain(authored);
            // Native automatic keywords are outside the authored body. Compare
            // the complete effect, not a collection of contained fragments.
            var start = actual.IndexOf(authored, StringComparison.Ordinal);
            if (start < 0) return false;
            var extra = (actual[..start] + actual[(start + authored.Length)..]).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return extra.All(line => Regex.IsMatch(line, @"^(?:Exhaust|Retain|Innate|Ethereal|Hero|Tower|Spell|Cooldown [1-4])\.$"));
        }
        var mod = typeof(GeneralCard).Assembly;
        var helper = mod.GetType("KingdomGeneral.Localization.GeneralLocalization", true)!;
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var manager = LocManager.Instance;
        var tableField = AccessTools.Field(typeof(LocManager), "_tables");
        var original = (Dictionary<string, LocTable>)tableField.GetValue(manager)!;
        var originalLanguage = manager.Language;
        var originalCulture = manager.CultureInfo;
        var originalComparer = manager.StringComparer;
        var originalValidation = manager.ValidationErrors;
        var originalTestMode = TestMode.IsOn;
        var keywordCache = (Dictionary<CardKeyword, HoverTip>)AccessTools.Field(typeof(HoverTipFactory), "_keywordHoverTips").GetValue(null)!;
        var originalKeywords = keywordCache.ToDictionary(pair => pair.Key, pair => pair.Value);
        // A fresh English launch has no previously formatted native keywords.
        // Native v0.114.0 does not invalidate its own cache on locale changes;
        // production must not clear other characters' or Mods' entries for it.
        keywordCache.Clear();
        var harmony = new Harmony("KingdomGeneral.EnglishLocalizationChecks");
        _read = read;
        var load = AccessTools.Method(typeof(LocManager), "LoadTable");
        harmony.Patch(load, prefix: new HarmonyMethod(typeof(EnglishLocalizationChecks), nameof(ReadTable)));
        harmony.Patch(AccessTools.Method(typeof(LocManager), "TriggerLocaleChange"), prefix: new HarmonyMethod(typeof(EnglishLocalizationChecks), nameof(ObserveCallback)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon)),
            prefix: new HarmonyMethod(typeof(EnglishLocalizationChecks), nameof(NoIcon)) { priority = Priority.First + 2 });
        var rows = new List<object>();
        try
        {
            Check(mod.GetManifestResourceNames().Count(n => n.StartsWith("KingdomGeneral.Localization.eng.", StringComparison.Ordinal)) == 12, "12 embedded English tables");
            using var catalog = JsonDocument.Parse(mod.GetManifestResourceStream("KingdomGeneral.Localization.eng.cards.json")!);
            var entries = catalog.RootElement.EnumerateArray().ToDictionary(c => c.GetProperty("id").GetString()!, c => c.Clone());
            var models = (Dictionary<ModelId, AbstractModel>)AccessTools.Field(typeof(ModelDb), "_contentById").GetValue(null)!;
            foreach (var language in new[] { "eng", "zht", "eng", "zhs" })
            {
                var fresh = original.Keys.ToDictionary(name => name, name => new LocTable(name,
                    (Dictionary<string, string>)load.Invoke(null, ["res://localization/" + language + "/" + name + ".json"])!, null));
                TestMode.IsOn = false;
                AccessTools.Method(typeof(LocManager), "SetLanguageInternal").Invoke(manager, [language, fresh, false, new List<LocValidationError>()]);
                TestMode.IsOn = originalTestMode;
                Check(_callbackTitle == (language == "eng" ? "The General" : language == "zht" ? "將軍" : "将军"), "callback sees target language " + language);
                var translations = (Dictionary<string, string>)AccessTools.Field(typeof(LocTable), "_translations").GetValue(fresh["cards"])!;
                Check(keywordCache.ContainsKey(CardKeyword.Exhaust) == (language != "eng" || rows.Count > 0), "native keyword cache is not cleared by production switching");
                Check(translations["STRIKE_IRONCLAD.description"] == read("localization/" + language + "/cards.json")["STRIKE_IRONCLAD.description"], "vanilla text untouched " + language);
                if (language == "zht")
                    Check(((HoverTip)HoverTipFactory.FromKeyword(GeneralSpellKeywords.Hero)).Title == "英雄", "own keyword cache refreshes in Traditional");
                if (language != "eng") continue;
                Check(new LocString("characters", ModelDb.Character<General>().Id.Entry + ".shortTitle").GetFormattedText() == "General", "mode short title");
                foreach (var model in models.Values.Where(m => m is ILocalizationProvider && m.GetType().Namespace?.StartsWith("KingdomGeneral.", StringComparison.Ordinal) == true))
                {
                    var provider = (ILocalizationProvider)model;
                    var table = provider.LocTable ?? model switch {
                        CardModel => "cards", PowerModel => "powers", CharacterModel => "characters", MonsterModel => "monsters",
                        RelicModel => "relics", PotionModel => "potions", EventModel => "events", EncounterModel => "encounters",
                        _ => throw new InvalidOperationException("Unknown table " + model.Id) };
                    var values = (Dictionary<string, string>)AccessTools.Field(typeof(LocTable), "_translations").GetValue(fresh[table])!;
                    Check(provider.Localization!.All(p => values[model.Id.Entry + "." + p.Item1] == p.Item2), "all model provider entries " + model.Id);
                }
                foreach (var canonical in ModelDb.CardPool<GeneralCardPool>().AllCards.Cast<GeneralCard>())
                {
                    var (combat, player, enemy) = SpellCombatChecks.MakeCombat();
                    var card = (GeneralCard)combat.CreateCard(canonical, player);
                    player.PlayerCombatState!.Hand.AddInternal(card);
                    var entry = entries[card.DesignId];
                    Check(card.Title == entry.GetProperty("name").GetString(), "original name " + card.DesignId);
                    Check(translations[card.Id.Entry + ".description"] == entry.GetProperty("description").GetString(), "exact English template " + card.DesignId);
                    var basic = card.GetDescriptionForPile(PileType.None);
                    Check(Clean(basic), "base body " + card.DesignId + ": " + basic);
                    Check(ExactBody(card, basic, entry.GetProperty("baseText").GetString()!), "exact base body " + card.DesignId + ": " + basic);
                    var baseTips = card.HoverTips.OfType<HoverTip>().ToArray();
                    Check(baseTips.All(t => Clean(t.Title) && Clean(t.Description)), "English base hover tips " + card.DesignId + ": " + string.Join("; ", baseTips.Where(t => !Clean(t.Title) || !Clean(t.Description)).Select(t => t.Title + " / " + t.Description)));
                    card.UpgradeInternal();
                    var preview = card.GetDescriptionForUpgradePreview();
                    card.FinalizeUpgradeInternal();
                    var finalized = card.GetDescriptionForUpgradePreview();
                    var upgraded = card.GetDescriptionForPile(PileType.None);
                    Check(Clean(preview) && Clean(finalized) && Clean(upgraded), "all upgrade paths " + card.DesignId);
                    Check(ExactBody(card, upgraded, entry.GetProperty("upgradedText").GetString()!), "exact upgraded body " + card.DesignId + ": " + upgraded);
                    Check(card.HoverTips.OfType<HoverTip>().All(t => Clean(t.Title) && Clean(t.Description)), "English upgraded hover tips " + card.DesignId);
                    foreach (var token in card.DesignId switch {
                        "GENERAL_SUPPLY_LINE" => new[] { "14", "8" },
                        "GENERAL_FOCUS_FIRE" => new[] { "3" },
                        "GENERAL_REPEATING_CROSSBOW" => new[] { "6" },
                        _ => Array.Empty<string>() })
                        Check(preview.Contains("[green]" + token + "[/green]") && finalized.Contains("[green]" + token + "[/green]"), "changed number remains green " + card.DesignId + "/" + token);
                    if (card.DesignId == "GENERAL_NYRU")
                        Check(basic.Contains("Draw 1 card.") && upgraded.Contains("Draw 2 cards."), "native singular/plural formatting");
                    rows.Add(new { id = card.DesignId, title = entry.GetProperty("name").GetString(), basic, upgraded, preview, finalized });
                }
                foreach (var model in models.Values.OfType<PowerModel>().Where(p => p.GetType().Namespace?.StartsWith("KingdomGeneral.", StringComparison.Ordinal) == true))
                {
                    Check(Clean(model.GetDumbHoverTip().Description), "Power prototype " + model.Id);
                    var (combat, player, enemy) = SpellCombatChecks.MakeCombat();
                    var target = model.Type == PowerType.Debuff ? enemy : player.Creature;
                    await PowerCmd.Apply(new ThrowingPlayerChoiceContext(), model.ToMutable(), target, model is GeneralFatePower ? 70 : 3, null, null);
                    var power = target.Powers.Single(p => p.Id == model.Id);
                    var tips = power.HoverTips.OfType<HoverTip>().ToArray();
                    Check(tips.All(t => Clean(t.Title) && Clean(t.Description)), "live Power " + model.Id);
                    if (model is GeneralFatePower)
                        Check(tips.Any(t => t.Description.Contains("70%")), "Fate actual heal percentage");
                }
                Check(GeneralSoldierHoverTips.ForText("Summon 1 Paladin.").Count() == 1, "Paladin has one species tip");
                Check(GeneralSoldierHoverTips.ForText("Summon 3 Footmen.").OfType<HoverTip>().Single().Title == "Footman", "English plural species");
                Check((string)helper.GetMethod("SimplifyRules", flags)!.Invoke(null, ["Weakness is not Weak."])! == "Weakness is not 虚弱.", "whole-word semantic matching");
                Check((string)helper.GetMethod("Text", flags)!.Invoke(null, ["selection.construction"])! == "Choose a tower to build or upgrade.", "selection UI");
                var ancient = (Dictionary<string, string>)AccessTools.Field(typeof(LocTable), "_translations").GetValue(fresh["ancients"])!;
                Check(ancient.Any(p => p.Key.Contains(ModelDb.Character<General>().Id.Entry, StringComparison.Ordinal) && p.Value == "Respond"), "dialogue path uses requested language");
            }
            File.WriteAllText(".work/english-localization-runtime.json", JsonSerializer.Serialize(new { count, cardsPerSwitch = entries.Count, rows }, new JsonSerializerOptions { WriteIndented = true }));
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
            tableField.SetValue(manager, original);
            AccessTools.Property(typeof(LocManager), "Language").SetValue(manager, originalLanguage);
            AccessTools.Property(typeof(LocManager), "CultureInfo").SetValue(manager, originalCulture);
            AccessTools.Property(typeof(LocManager), "StringComparer").SetValue(manager, originalComparer);
            AccessTools.Property(typeof(LocManager), "ValidationErrors").SetValue(manager, originalValidation);
            TestMode.IsOn = originalTestMode;
            keywordCache.Clear();
            foreach (var pair in originalKeywords) keywordCache[pair.Key] = pair.Value;
        }
        return count;
    }
}

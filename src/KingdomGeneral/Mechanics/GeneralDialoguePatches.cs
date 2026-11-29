using System.Reflection;
using System.Text.Json;
using BaseLib.Utils;
using HarmonyLib;
using KingdomGeneral.Characters;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using KingdomGeneral.Localization;

namespace KingdomGeneral.Mechanics;

// Dialogue content is immutable. Visits/wins and random selection remain native.
public static class GeneralDialoguePatches
{
    private sealed record Line(string Speaker, string Text);
    private sealed record Definition(string Id, string Ancient, int? VisitIndex, bool Repeating, Line[] Lines);
    private static readonly Definition[] Definitions = Load();
    private static Definition[] Load() => GeneralLocalization.Read("dialogues").Deserialize<Definition[]>(
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new InvalidOperationException("Empty General dialogue resource.");
    public static void Register()
    {
        var harmony = new Harmony("KingdomGeneral.Dialogues");
        harmony.CreateClassProcessor(typeof(PopulatePatch)).Patch();
        harmony.CreateClassProcessor(typeof(LoadTranslationsPatch)).Patch();
    }
    private static Dictionary<string, string> Translations(string characterEntry)
    {
        var result = new Dictionary<string, string>();
        foreach (var group in Load().GroupBy(d => d.Ancient))
        {
            var index = 0;
            foreach (var definition in group)
            {
                var stem = AncientDialogueUtil.BaseLocKey(group.Key, characterEntry) + index++;
                if (definition.VisitIndex is { } visit) result.Add(stem + "-visit", visit.ToString());
                if (group.Key == "THE_ARCHITECT")
                {
                    result.Add(stem + "-startattack", nameof(ArchitectAttackers.None));
                    result.Add(stem + "-endattack", nameof(ArchitectAttackers.Both));
                }
                for (var i = 0; i < definition.Lines.Length; i++)
                {
                    var line = definition.Lines[i];
                    var key = stem + "-" + i + (definition.Repeating ? "r" : "");
                    result.Add(key + "." + line.Speaker, line.Text);
                    if (i + 1 < definition.Lines.Length)
                        result.Add(key + ".next", definition.Lines[i + 1].Speaker == "char" ? GeneralLocalization.Text("dialogue.respond") : GeneralLocalization.Text("dialogue.continue"));
                }
            }
        }
        return result;
    }
    [HarmonyPatch(typeof(LocManager), "LoadTable")]
    private static class LoadTranslationsPatch
    {
        // Include the embedded Chinese fallback when tables are reloaded after a
        // language switch, without changing any vanilla keys or disk files.
        [HarmonyPostfix]
        private static void Postfix(string path, Dictionary<string, string>? __result)
        {
            if (__result is null || !path.StartsWith("res://localization/", StringComparison.Ordinal)
                || !path.EndsWith("/ancients.json", StringComparison.Ordinal)) return;
            var language = path["res://localization/".Length..].Split('/')[0];
            using var scope = GeneralLocalization.UseLanguage(language);
            foreach (var (key, value) in Translations(ModelDb.GetId<General>().Entry)) __result[key] = value;
        }
    }
    [HarmonyPatch(typeof(AncientDialogueSet), nameof(AncientDialogueSet.PopulateLocKeys))]
    private static class PopulatePatch
    {
        // Run after BaseLib's character discovery. Its parser assigns default
        // visit indices 1/4 to repeat groups; our repeats intentionally use null.
        [HarmonyPrefix, HarmonyPriority(Priority.Last)]
        private static void Prefix(AncientDialogueSet __instance, string ancientEntry)
        {
            var definitions = Definitions.Where(d => d.Ancient == ancientEntry).ToArray();
            if (definitions.Length == 0) return;
            var entry = ModelDb.Character<General>().Id.Entry;
            LocManager.Instance.GetTable("ancients").MergeWith(Translations(entry));
            var parsed = AncientDialogueUtil.GetDialoguesForKey("ancients", AncientDialogueUtil.BaseLocKey(ancientEntry, entry));
            if (parsed.Count != definitions.Length) throw new InvalidOperationException("General dialogue parse mismatch: " + ancientEntry);
            __instance.CharacterDialogues[entry] = definitions.Select((d, i) => new AncientDialogue(
                Enumerable.Repeat("", parsed[i].Lines.Count).ToArray())
            {
                VisitIndex = d.VisitIndex,
                IsRepeating = d.Repeating,
                StartAttackers = ArchitectAttackers.None,
                EndAttackers = ancientEntry == "THE_ARCHITECT" ? ArchitectAttackers.Both : ArchitectAttackers.None
            }).ToArray();
        }
    }
}

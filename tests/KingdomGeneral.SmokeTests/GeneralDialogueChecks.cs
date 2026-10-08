using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using System.Reflection;
using BaseLib.Abstracts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Events;

internal static class GeneralDialogueChecks
{
    public static int Run()
    {
        var count = 0;
        void Check(bool pass, string reason) { if (!pass) throw new InvalidOperationException(reason); count++; }
        // Exercise BaseLib's real prefix together with the mod's lower-priority
        // prefix, not just a hand-built dialogue set.
        var basePatch = typeof(CustomCharacterModel).Assembly.GetType("BaseLib.Patches.Localization.AddAncientDialogues", true)!;
        new Harmony("KingdomGeneral.TestAncientDiscovery").CreateClassProcessor(basePatch).Patch();
        GeneralDialoguePatches.Register();
        var character = ModelDb.Character<General>();
        (string Entry, AncientDialogueSet Set)[] sets =
        [
            ("NEOW", ModelDb.Event<Neow>().DialogueSet), ("DARV", ModelDb.Event<Darv>().DialogueSet),
            ("TEZCATARA", ModelDb.Event<Tezcatara>().DialogueSet), ("OROBAS", ModelDb.Event<Orobas>().DialogueSet),
            ("PAEL", ModelDb.Event<Pael>().DialogueSet), ("NONUPEIPE", ModelDb.Event<Nonupeipe>().DialogueSet),
            ("TANX", ModelDb.Event<Tanx>().DialogueSet), ("VAKUU", ModelDb.Event<Vakuu>().DialogueSet),
            ("THE_ARCHITECT", ModelDb.Event<TheArchitect>().DialogueSet)
        ];
        Check(sets.Sum(s => s.Set.CharacterDialogues[character.Id.Entry].Count) == 21, "All 21 designed dialogues registered under actual prefixed General ID");
        Check(sets.Sum(s => s.Set.CharacterDialogues[character.Id.Entry].Sum(d => d.Lines.Count)) == 57, "All 57 speaker lines present");
        foreach (var (entry, set) in sets)
        {
            var dialogues = set.CharacterDialogues[character.Id.Entry];
            Check(dialogues.Count == (entry == "THE_ARCHITECT" ? 4 : entry == "VAKUU" ? 3 : 2), "Expected group count: " + entry);
            var firstEver = set.FirstVisitEverDialogue;
            var vanilla = set.CharacterDialogues.Where(p => p.Key != character.Id.Entry).ToDictionary(p => p.Key, p => p.Value);
            set.PopulateLocKeys(entry);
            Check(set.CharacterDialogues[character.Id.Entry].Count == dialogues.Count, "Repeated population does not duplicate General groups: " + entry);
            Check(ReferenceEquals(firstEver, set.FirstVisitEverDialogue) && vanilla.All(p => ReferenceEquals(p.Value, set.CharacterDialogues[p.Key])),
                "Vanilla first-visit and other characters are preserved: " + entry);
            foreach (var dialogue in set.CharacterDialogues[character.Id.Entry])
            for (var i = 0; i < dialogue.Lines.Count; i++)
            {
                var line = dialogue.Lines[i];
                var text = line.LineText ?? throw new InvalidOperationException("Unpopulated dialogue line");
                Check(LocString.Exists("ancients", text.LocEntryKey) && !text.GetFormattedText().Contains(".talk."), "Actual localized speaker text: " + text.LocEntryKey);
                Check(line.Speaker == (i % 2 == 0 ? AncientDialogueSpeaker.Ancient : AncientDialogueSpeaker.Character), "Alternating speakers are derived correctly");
                if (i < dialogue.Lines.Count - 1)
                    Check(line.NextButtonText is { } next && LocString.Exists("ancients", next.LocEntryKey)
                        && next.GetFormattedText() == (i % 2 == 0 ? "回应" : "继续"), "Every intermediate button has correct repeat suffix and text");
                Check(text.LocEntryKey.Contains(i + (dialogue.IsRepeating ? "r." : ".")), "Repeat suffix covers every line");
            }
            foreach (var visits in new[] { 0, 1, 2, 3, 4, 10, 100, int.MaxValue })
            foreach (var allowAny in new[] { false, true })
                Check(set.GetValidDialogues(character.Id, visits, 100, allowAny).Any(), $"Nonempty native candidate pool: {entry}, visits={visits}, ANY={allowAny}");
            if (firstEver is not null)
                Check(set.GetValidDialogues(character.Id, 0, 0, true).Single() == firstEver, "Global first encounter retains native priority: " + entry);
        }
        var architect = sets.Last().Set;
        for (var wins = 0; wins < 3; wins++)
            Check(architect.GetValidDialogues(character.Id, wins, 100, false).Single() == architect.CharacterDialogues[character.Id.Entry][wins], "Architect selects by prior character wins " + wins);
        Check(architect.GetValidDialogues(character.Id, 3, 100, false).Count() == 2, "After third win both repeating Architect groups remain eligible");
        Check(architect.CharacterDialogues[character.Id.Entry].All(d => d.StartAttackers == ArchitectAttackers.None && d.EndAttackers == ArchitectAttackers.Both), "All Architect finales use native both-side ending attacks");
        Check(character.GetArchitectAttackVfx().Count > 0, "Existing placeholder character provides native finale VFX");
        var ending = (TheArchitect)ModelDb.Event<TheArchitect>().ToMutable();
        var dialogueField = typeof(TheArchitect).GetField("_dialogue", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var option = typeof(TheArchitect).GetMethod("CreateProceedOption", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var lineOption = typeof(TheArchitect).GetMethod("CreateOptionForCurrentLine", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var lineIndex = typeof(TheArchitect).GetField("_currentLineIndex", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var onChosen = typeof(EventOption).GetProperty("OnChosen", BindingFlags.Instance | BindingFlags.NonPublic)!;
        foreach (var dialogue in architect.CharacterDialogues[character.Id.Entry])
        {
            dialogueField.SetValue(ending, dialogue);
            var proceed = (EventOption)option.Invoke(ending, null)!;
            Check((onChosen.GetValue(proceed) as Delegate)?.Method.Name == "WinRun" && proceed.Title is not null && proceed.Description is not null,
                "Each final dialogue retains the real native WinRun callback and localization");
            for (var i = 0; i < dialogue.Lines.Count; i++)
            {
                lineIndex.SetValue(ending, i);
                var current = (EventOption)lineOption.Invoke(ending, null)!;
                Check((onChosen.GetValue(current) as Delegate)?.Method.Name == (i == dialogue.Lines.Count - 1 ? "WinRun" : "AdvanceDialogue"),
                    "Native Architect buttons advance each line and end in WinRun");
            }
        }
        var loadPatch = typeof(GeneralDialoguePatches).GetNestedType("LoadTranslationsPatch", BindingFlags.NonPublic)!
            .GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic)!;
        foreach (var language in new[] { "zhs", "eng", "zht" })
        {
            var translations = new Dictionary<string, string> { ["VANILLA.sentinel"] = "preserved" };
            loadPatch.Invoke(null, ["res://localization/" + language + "/ancients.json", translations]);
            Check(translations["VANILLA.sentinel"] == "preserved" && translations.Keys.Count(k => k.Contains(".talk." + character.Id.Entry + ".")
                && (k.EndsWith(".char") || k.EndsWith(".ancient"))) == 57,
                "Native table reload includes all own speaker keys and preserves vanilla: " + language);
        }
        var vakuu = sets.Single(s => s.Entry == "VAKUU").Set.CharacterDialogues[character.Id.Entry][2];
        Check(vakuu.Lines[0].LineText?.GetFormattedText() == "摩洛克和奥洛克向我提起过你，利尼维亚守护者"
            && vakuu.Lines[1].LineText?.GetFormattedText() == "那你应该知道我不会被恶魔欺骗", "User's demon-introduction wording preserved");
        Check(sets.Single(s => s.Entry == "DARV").Set.CharacterDialogues[character.Id.Entry][1].Lines[1].LineText?.GetFormattedText() == "来把锤子，现在是锤子时间！", "User's hammer-time line preserved");
        Check(sets.Single(s => s.Entry == "TANX").Set.CharacterDialogues[character.Id.Entry][1].Lines[1].LineText?.GetFormattedText() == "我没有恐惧。毕竟我可不想永生不死。", "User's Tanx reply preserved");
        return count;
    }
}

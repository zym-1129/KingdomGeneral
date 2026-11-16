using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;

/// <summary>Real Harmony screen wrappers, with only native rendering/lobby bodies intercepted.</summary>
public static class ModeSelectionChecks
{
    private static readonly List<(Control Container, string Entry, bool Named)> Requests = [];
    private static string? _name;
    private static bool SkipNative() => false;
    private static bool SkipStringName(StringName __instance) { GC.SuppressFinalize(__instance); return false; }
    private static bool CaptureBackground(Control container, string entry, bool requireNamed)
    { Requests.Add((container, entry, requireNamed)); return false; }
    private static bool CaptureName(LocString locString)
    {
        try { _name = locString.GetFormattedText(); }
        catch (LocException error) { _name = error.Message; }
        return false;
    }
    private static T Node<T>() where T : GodotObject
    {
        var node = (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
        GC.SuppressFinalize(node);
        return node;
    }
    private static void Set(object obj, string field, object? value) => AccessTools.Field(obj.GetType(), field).SetValue(obj, value);

    public static int Run()
    {
        var cases = 0;
        var failures = new List<string>();
        void Check(bool value, string message) { cases++; if (!value) failures.Add(message); }
        var harness = new Harmony("KingdomGeneral.Tests.ModeSelection");
        harness.Patch(AccessTools.Constructor(typeof(StringName), [typeof(string)]),
            prefix: new HarmonyMethod(typeof(ModeSelectionChecks), nameof(SkipStringName)));
        GeneralSelectionPoster.Register();
        try
        {
            harness.Patch(AccessTools.Method(typeof(GeneralSelectionPoster), "ReplaceBackground"),
                prefix: new HarmonyMethod(typeof(ModeSelectionChecks), nameof(CaptureBackground)));
            var general = ModelDb.Character<General>();
            var foreign = ModelDb.Character<Ironclad>();
            foreach (var (type, methodName) in new[] {
                (typeof(NBlitzScreen), "SelectCharacter"),
                (typeof(NDreadScreen), "SetSelectedCharacterVisuals") })
            {
                var method = AccessTools.Method(type, methodName);
                harness.Patch(method, prefix: new HarmonyMethod(typeof(ModeSelectionChecks), nameof(SkipNative)));
                var screen = (GodotObject)RuntimeHelpers.GetUninitializedObject(type);
                GC.SuppressFinalize(screen);
                var container = Node<Control>();
                Set(screen, "_bgContainer", container);
                var button = Node<NCharacterSelectButton>();
                foreach (var displayed in new CharacterModel[] { general, foreign, general })
                {
                    Requests.Clear();
                    Set(button, "_character", displayed);
                    method.Invoke(screen, [type == typeof(NBlitzScreen) ? button : displayed]);
                    Check(displayed == general ? Requests.Count == 1 && ReferenceEquals(Requests[0].Container, container)
                        && Requests[0].Entry == general.Id.Entry : Requests.Count == 0,
                        type.Name + " selects " + displayed.Id.Entry);
                }
                if (type == typeof(NDreadScreen))
                {
                    // The native Dread rotation prioritizes its temporary display override.
                    var rotating = new RotatingCharacter();
                    foreach (var (temporary, current, expected) in new (CharacterModel?, CharacterModel?, bool)[] {
                        (general, foreign, true), (foreign, general, false), (null, general, true), (null, foreign, false), (null, null, false) })
                    {
                        Set(screen, "_rotatingDisplayCharacterOverride", temporary);
                        Set(screen, "_rotatingCharacter", current);
                        Requests.Clear();
                        method.Invoke(screen, [rotating]);
                        Check(Requests.Count == (expected ? 1 : 0), "Dread rotation follows actual display character");
                    }
                }
            }
            var random = AccessTools.Method(typeof(NBlitzScreen), "DoRandomCharacterChange");
            harness.Patch(random, prefix: new HarmonyMethod(typeof(ModeSelectionChecks), nameof(SkipRandom)));
            var blitz = Node<NBlitzScreen>();
            var randomContainer = Node<Control>();
            Set(blitz, "_bgContainer", randomContainer);
            foreach (var selected in new CharacterModel[] { general, foreign })
            {
                Requests.Clear();
                random.Invoke(blitz, [SpellCombatChecks.MakePlayer(1, selected)]);
                Check(selected == general ? Requests.Count == 1 && !Requests[0].Named
                    && ReferenceEquals(Requests[0].Container, randomContainer) : Requests.Count == 0,
                    "Blitz random resolves actual player character");
            }
            // Keep the native single-argument name method and actual localized ShortTitle.
            harness.Patch(AccessTools.Method(typeof(NDreadNameText), nameof(NDreadNameText.SetNameText), [typeof(LocString), typeof(Color)]),
                prefix: new HarmonyMethod(typeof(ModeSelectionChecks), nameof(CaptureName)));
            var label = Node<NDreadNameText>();
            label.SetNameText(general);
            Check(_name == "将军", "native Dread banner must say 将军, got " + _name);
            Check(general.Title.GetFormattedText() == "将军", "Blitz/native full title remains 将军");
            label.SetNameText(foreign);
            Check(_name == foreign.ShortTitle.GetFormattedText() && _name != "将军", "foreign banner unchanged");
        }
        finally
        {
            harness.UnpatchAll(harness.Id);
            new Harmony("KingdomGeneral.SelectionPoster").UnpatchAll("KingdomGeneral.SelectionPoster");
        }
        if (failures.Count != 0) throw new InvalidOperationException("Mode selection failures:\n" + string.Join("\n", failures));
        return cases;
    }
    private static bool SkipRandom(ref Task __result) { __result = Task.CompletedTask; return false; }
}

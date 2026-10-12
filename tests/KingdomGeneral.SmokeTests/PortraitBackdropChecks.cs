using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.CardPools;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

internal static class PortraitBackdropChecks
{
    private static readonly ConditionalWeakTable<NodePath, PathValue> Paths = new();
    private sealed record PathValue(string Value);
    private static readonly List<(TextureRect Portrait, bool Visible)> Requests = [];
    private static TextureRect _normal = null!;
    private static TextureRect _ancient = null!;
    private static TextureRect.StretchModeEnum _stretch;

    public static int Run()
    {
        var cases = 0;
        var harmony = new Harmony("KingdomGeneral.HeadlessPortraitBackdropChecks");
        var ctor = AccessTools.Constructor(typeof(NodePath), [typeof(string)]);
        var stringNameCtor = AccessTools.Constructor(typeof(StringName), [typeof(string)]);
        var getNode = typeof(Node).GetMethods().Single(m => m.Name == nameof(Node.GetNode) && !m.IsGenericMethod
            && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(NodePath) }));
        var setter = AccessTools.PropertySetter(typeof(TextureRect), nameof(TextureRect.StretchMode));
        var getter = AccessTools.PropertyGetter(typeof(TextureRect), nameof(TextureRect.StretchMode));
        var backdrop = AccessTools.Method(typeof(GeneralTechnologyPortraits), "SetBackdrop");
        harmony.Patch(ctor, prefix: new HarmonyMethod(typeof(PortraitBackdropChecks), nameof(PathConstructor)));
        harmony.Patch(stringNameCtor, prefix: new HarmonyMethod(typeof(PortraitBackdropChecks), nameof(StringNameConstructor)));
        harmony.Patch(getNode, prefix: new HarmonyMethod(typeof(PortraitBackdropChecks), nameof(GetNode)));
        harmony.Patch(setter, prefix: new HarmonyMethod(typeof(PortraitBackdropChecks), nameof(SetStretch)));
        harmony.Patch(getter, prefix: new HarmonyMethod(typeof(PortraitBackdropChecks), nameof(GetStretch)));
        harmony.Patch(backdrop, prefix: new HarmonyMethod(typeof(PortraitBackdropChecks), nameof(Capture)));
        try
        {
            _normal = Dummy<TextureRect>(); _ancient = Dummy<TextureRect>();
            var node = Dummy<NCard>();
            var modelField = AccessTools.Field(typeof(NCard), "_model");
            var fit = AccessTools.Method(typeof(GeneralTechnologyPortraits), "FitPortrait");
            var cards = ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralCard>().ToArray();
            Check(cards.Count(GeneralTechnologyPortraits.NeedsBackdrop) == 99, "All 99 supplied-art cards get backing, including 18 hero cards");
            foreach (var canonical in cards)
            foreach (var upgraded in new[] { false, true })
            {
                var card = (GeneralCard)canonical.ToMutable();
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                var expected = card is GeneralHeroCard || GeneralTechnologyPortraits.HasPortrait(card.DesignId)
                    || GeneralTowerSkillPortraits.HasPortrait(card.DesignId) || GeneralHeroSpellPortraits.HasPortrait(card.DesignId)
                    || GeneralTowerPortraits.HasPortrait(card.DesignId) || GeneralBasicTowerPortraits.HasPortrait(card.DesignId) || GeneralSupplementalPortraits.HasPortrait(card.DesignId);
                modelField.SetValue(node, card);
                Requests.Clear();
                fit.Invoke(null, [node]);
                Check(Requests.SequenceEqual(new[] { (_normal, expected), (_ancient, expected) }), "Real UpdatePortrait hook routes both ordinary and ancient backing: " + card.DesignId);
                Check(GeneralTechnologyPortraits.NeedsBackdrop(card) == expected, "Base/upgrade scope stays consistent");
            }
            foreach (var canonical in cards.Where(c => GeneralBasicTowerPortraits.HasPortrait(c.DesignId)))
            foreach (var level in new[] { 1, 2, 3 })
            {
                var choice = (GeneralCard)canonical.ToMutable();
                AccessTools.Method(typeof(GeneralCard), "SetConstructionChoice").Invoke(choice,
                    ["display title is not used for artwork", "description", GeneralTowerBranch.None, level]);
                modelField.SetValue(node, choice); Requests.Clear(); fit.Invoke(null, [node]);
                Check(Requests.SequenceEqual(new[] { (_normal, true), (_ancient, true) }), "Construction backing follows actual fit hook");
                Check(_stretch == TextureRect.StretchModeEnum.KeepAspectCentered, "Construction level retains original illustration aspect ratio");
            }
            modelField.SetValue(node, ModelDb.Card<MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad>());
            Requests.Clear(); fit.Invoke(null, [node]);
            Check(Requests.SequenceEqual(new[] { (_normal, false), (_ancient, false) }), "Reused node hides both backings for another character");
            Check(!GeneralTechnologyPortraits.NeedsBackdrop(null), "Missing model receives no backing");
        }
        finally
        {
            foreach (var method in new MethodBase[] { ctor, stringNameCtor, getNode, setter, getter, backdrop })
                harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id);
            _normal = null!; _ancient = null!;
        }
        return cases;
        void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); cases++; }
    }

    private static T Dummy<T>() where T : class
    { var value = (T)RuntimeHelpers.GetUninitializedObject(typeof(T)); GC.SuppressFinalize(value); return value; }
    private static bool PathConstructor(NodePath __instance, string __0)
    { GC.SuppressFinalize(__instance); Paths.Add(__instance, new PathValue(__0)); return false; }
    private static bool StringNameConstructor(StringName __instance)
    { GC.SuppressFinalize(__instance); return false; }
    private static bool GetNode(NodePath __0, ref Node __result)
    {
        __result = Paths.GetValue(__0, _ => throw new InvalidOperationException("Unexpected native node path")).Value switch
        {
            "%Portrait" => _normal, "%AncientPortrait" => _ancient,
            _ => throw new InvalidOperationException("Unexpected portrait node")
        };
        return false;
    }
    private static bool Capture(TextureRect portrait, bool visible)
    { Requests.Add((portrait, visible)); return false; }
    private static bool SetStretch(TextureRect.StretchModeEnum __0)
    { _stretch = __0; return false; }
    private static bool GetStretch(ref TextureRect.StretchModeEnum __result)
    { __result = _stretch; return false; }
}

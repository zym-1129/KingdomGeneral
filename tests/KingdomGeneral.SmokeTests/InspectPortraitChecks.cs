using System.Reflection;
using System.Runtime.CompilerServices;
using System.Collections;
using System.Text.Json;
using Godot;
using HarmonyLib;
using BaseLib.Abstracts;
using KingdomGeneral.Cards;
using KingdomGeneral.CardPools;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Cards;

internal static class InspectPortraitChecks
{
    private static Texture2D _nativeFallback = null!;
    private static Texture2D? _displayed;
    private static AssetCache _assets = null!;
    private static string? _loadedPath;
    private static T Dummy<T>() where T : class
    { var item = (T)RuntimeHelpers.GetUninitializedObject(typeof(T)); GC.SuppressFinalize(item); return item; }
    public static int Run()
    {
        var harmony = new Harmony("KingdomGeneral.InspectPortraitChecks");
        _nativeFallback = Dummy<ImageTexture>(); _assets = Dummy<AssetCache>();
        var caches = new List<(IDictionary Cache, List<(object Key, object? Value)> Previous)>();
        foreach (var helper in new[] { typeof(GeneralHeroPortraits), typeof(GeneralTechnologyPortraits), typeof(GeneralTowerSkillPortraits),
            typeof(GeneralHeroSpellPortraits), typeof(GeneralTowerPortraits), typeof(GeneralBasicTowerPortraits), typeof(GeneralSupplementalPortraits) })
        {
            var cache = (IDictionary)AccessTools.Field(helper, "Textures").GetValue(null)!;
            var saved = cache.Keys.Cast<object>().Select(key => (key, cache[key])).ToList();
            caches.Add((cache, saved));
            var category = helper.Name.Replace("General", "");
            foreach (var resource in helper.Assembly.GetManifestResourceNames().Where(n => n.StartsWith("KingdomGeneral.Assets." + category + ".", StringComparison.Ordinal) && n.EndsWith(".png", StringComparison.Ordinal)))
            {
                var key = resource.Split('.')[3];
                object identity = helper == typeof(GeneralHeroPortraits) ? Enum.Parse<GeneralHero>(key) : key;
                if (!cache.Contains(identity)) cache[identity] = Dummy<ImageTexture>();
            }
        }
        var normalGetter = AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.Portrait));
        // Actual installed BaseLib patches. Only native resource boundaries are
        // replaced; BigPortrait and NCard.SetPortraitTexture execute unchanged.
        foreach (var name in new[] { "CustomCardPortrait", "CustomCardPortraitPngPath" })
            harmony.CreateClassProcessor(typeof(CustomCardModel).Assembly.GetType("BaseLib.Abstracts." + name, true)!).Patch();
        harmony.Patch(AccessTools.Method(typeof(ResourceLoader), nameof(ResourceLoader.Exists), [typeof(string), typeof(string)]),
            prefix: new HarmonyMethod(typeof(InspectPortraitChecks), nameof(Exists)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(PreloadManager), nameof(PreloadManager.Cache)),
            prefix: new HarmonyMethod(typeof(InspectPortraitChecks), nameof(Cache)));
        harmony.Patch(AccessTools.Method(typeof(AssetCache), nameof(AssetCache.GetTexture2D)),
            prefix: new HarmonyMethod(typeof(InspectPortraitChecks), nameof(Load)));
        // BigPortrait can already have inlined GetTexture2D when the real
        // registration patches it. Stub the non-generic cache boundary too.
        var getAsset = typeof(AssetCache).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Single(m => m.Name == "GetAsset" && !m.IsGenericMethod
            && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(string) }));
        harmony.Patch(getAsset, prefix: new HarmonyMethod(typeof(InspectPortraitChecks), nameof(LoadResource)) { priority = Priority.First + 10 });
        harmony.Patch(AccessTools.PropertySetter(typeof(TextureRect), nameof(TextureRect.Texture)),
            prefix: new HarmonyMethod(typeof(InspectPortraitChecks), nameof(SetTexture)));
        harmony.Patch(AccessTools.Method(typeof(NCard), "UpdatePortraitBlurParams"),
            prefix: new HarmonyMethod(typeof(InspectPortraitChecks), nameof(SkipNativeShader)));
        harmony.Patch(AccessTools.Constructor(typeof(StringName), [typeof(string)]),
            prefix: new HarmonyMethod(typeof(InspectPortraitChecks), nameof(NoNativeString)));
        // The real initializer/GeneralCombatPatches path must have installed
        // the fix. Never make this fixture pass by installing the fix itself.
        if (Harmony.GetPatchInfo(AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.BigPortrait)))?.Prefixes
            .Any(p => p.PatchMethod.DeclaringType == typeof(GeneralTechnologyPortraits) && p.PatchMethod.Name == "UseInspectPortrait") != true)
            throw new InvalidOperationException("Inspect portrait: production BigPortrait hook is not registered.");
        var manager = LocManager.Instance;
        var originalLanguage = manager.Language;
        var rows = new List<object>();
        var checks = 0;
        void Check(bool condition, string message) { checks++; if (!condition) throw new InvalidOperationException("Inspect portrait: " + message); }
        try
        {
            var node = Dummy<NCard>();
            AccessTools.Field(typeof(NCard), "_portrait").SetValue(node, Dummy<TextureRect>());
            AccessTools.Field(typeof(NCard), "_ancientPortrait").SetValue(node, Dummy<TextureRect>());
            void Inspect(GeneralCard card, string language, string variant)
            {
                AccessTools.Field(typeof(NCard), "_model").SetValue(node, card);
                var own = card.CustomPortrait;
                _loadedPath = null;
                _displayed = (Texture2D)normalGetter.Invoke(card, null)!;
                Check(own is not null && ReferenceEquals(_displayed, own), "list has own image " + card.DesignId);
                // The real detail screen does exactly this after UpdateVisuals.
                node.SetPortraitTexture(card.BigPortrait);
                Check(ReferenceEquals(_displayed, own), "detail lost image " + card.DesignId + "/" + language + "/" + variant + "; nativeLoad=" + _loadedPath);
                Check(_loadedPath is null, "own art must not fall back to packed standalone PNG " + card.DesignId);
                rows.Add(new { id = card.DesignId, language, variant, sameTexture = ReferenceEquals(_displayed, own) });
            }
            var source = ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralCard>().ToArray();
            foreach (var language in new[] { "zhs", "zht", "eng" })
            {
                AccessTools.Property(typeof(LocManager), "Language").SetValue(manager, language);
                foreach (var canonical in source)
                foreach (var upgraded in new[] { false, true })
                {
                    var card = (GeneralCard)canonical.ToMutable();
                    if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                    Inspect(card, language, upgraded ? "upgraded" : "base");
                }
                foreach (var canonical in source.Where(c => GeneralBasicTowerPortraits.HasPortrait(c.DesignId)))
                foreach (var level in new[] { 1, 2, 3 })
                {
                    var card = (GeneralCard)canonical.ToMutable();
                    AccessTools.Method(typeof(GeneralCard), "SetConstructionChoice").Invoke(card, ["Choice", "Choice", GeneralTowerBranch.None, level]);
                    Inspect(card, language, "construction-" + level);
                }
                foreach (var canonical in source.Where(c => GeneralBasicTowerPortraits.HasPortrait(c.DesignId)))
                {
                    var branches = canonical.DesignId switch {
                        "GENERAL_BUILD_ARCHERS" => new[] { GeneralTowerBranch.Rangers, GeneralTowerBranch.Musketeers, GeneralTowerBranch.ArcaneArchers },
                        "GENERAL_BUILD_BARRACKS" => new[] { GeneralTowerBranch.HolyOrder, GeneralTowerBranch.Barbarians, GeneralTowerBranch.BladeSingers },
                        "GENERAL_BUILD_MAGES" => new[] { GeneralTowerBranch.Sorcerer, GeneralTowerBranch.BlazingGem, GeneralTowerBranch.Mausoleum },
                        _ => new[] { GeneralTowerBranch.Tesla, GeneralTowerBranch.BattleMecha, GeneralTowerBranch.Dwaarp } };
                    foreach (var branch in branches)
                    {
                        var card = (GeneralCard)canonical.ToMutable();
                        AccessTools.Method(typeof(GeneralCard), "SetConstructionChoice").Invoke(card, ["Choice", "Choice", branch, 4]);
                        Inspect(card, language, "construction-" + branch);
                    }
                }
                foreach (var native in new CardModel[] { ModelDb.Card<MegaCrit.Sts2.Core.Models.Cards.StrikeIronclad>(), ModelDb.Card<MegaCrit.Sts2.Core.Models.Cards.DefendIronclad>() })
                {
                    _loadedPath = null;
                    Check(ReferenceEquals(native.BigPortrait, _nativeFallback) && _loadedPath is not null, "native standalone-art entry is unchanged");
                }
            }
            File.WriteAllText(".work/inspect-portrait-regression.json", JsonSerializer.Serialize(new { checks, formalCards = source.Length, languages = 3, rows, nativeRenderingTested = false }, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("INSPECT_PORTRAIT formalCards=" + source.Length + "; variants=" + rows.Count + "; languages=3; list/detail textures match");
            return checks;
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
            AccessTools.Property(typeof(LocManager), "Language").SetValue(manager, originalLanguage);
            foreach (var (cache, previous) in caches)
            { cache.Clear(); foreach (var pair in previous) cache[pair.Key] = pair.Value; }
        }
    }
    private static bool Exists(string path, ref bool __result)
    { __result = true; return false; }
    private static bool Cache(ref AssetCache __result) { __result = _assets; return false; }
    private static bool Load(string path, ref Texture2D __result)
    { _loadedPath = path; __result = _nativeFallback; return false; }
    private static bool LoadResource(string path, ref Resource __result)
    { _loadedPath = path; __result = _nativeFallback; return false; }
    private static bool SetTexture(Texture2D value) { _displayed = value; return false; }
    private static bool SkipNativeShader() => false;
    private static bool NoNativeString(StringName __instance) { GC.SuppressFinalize(__instance); return false; }
}

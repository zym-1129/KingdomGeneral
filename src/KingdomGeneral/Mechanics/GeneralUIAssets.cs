using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using KingdomGeneral.Characters;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace KingdomGeneral.Mechanics;

// Resources are embedded and pinned in the native resource cache. No loose files or PCK writes.
public static class GeneralUIAssets
{
    public const string Prefix = "res://KingdomGeneral/ui/";
    public const string SmallPath = Prefix + "Small.png";
    public const string SmallOutlinePath = Prefix + "SmallOutline.png";
    public const string CounterPath = Prefix + "Counter.png";
    public const string InlinePath = Prefix + "Inline.png";
    public const string CostPath = Prefix + "Cost.png";
    public const string BlankPath = Prefix + "Blank.png";
    public static readonly string[] Keys = ["Selection", "SelectionLocked", "Small", "SmallOutline", "Counter", "Inline", "Cost", "Blank"];
    private static readonly Dictionary<string, Texture2D> Textures = [];
    public static bool Owns(string path) => GeneralHandAssets.Owns(path) || GeneralEventArt.Owns(path) || GeneralItemArt.Owns(path) || GeneralNonCombatAnimations.OwnsScene(path) || Keys.Any(k => path == Prefix + k + ".png");
    public static byte[] Read(string file)
    {
        using var stream = typeof(GeneralUIAssets).Assembly.GetManifestResourceStream("KingdomGeneral.Assets.GeneralUI." + file)
            ?? throw new InvalidDataException("Missing General UI asset: " + file);
        using var output = new MemoryStream(); stream.CopyTo(output); return output.ToArray();
    }
    public static Texture2D Texture(string key)
    {
        if (Textures.TryGetValue(key, out var value) && GodotObject.IsInstanceValid(value)) return value;
        if (!Keys.Contains(key)) throw new ArgumentOutOfRangeException(nameof(key));
        using var image = new Image();
        if (image.LoadPngFromBuffer(Read(key + ".png")) != Error.Ok) throw new InvalidDataException(key);
        var texture = ImageTexture.CreateFromImage(image);
        texture.TakeOverPath(Prefix + key + ".png");
        Textures[key] = texture; return texture;
    }
    public static Control CreateSmallIcon() => new TextureRect
    {
        Texture = Texture("Small"), MouseFilter = Control.MouseFilterEnum.Ignore,
        AnchorRight = 1, AnchorBottom = 1, GrowHorizontal = Control.GrowDirection.Both, GrowVertical = Control.GrowDirection.Both,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
    };
    public static Texture2D Selection(CharacterModel character) => character is General ? Texture("Selection") : character.CharacterSelectIcon;
    public static Texture2D LockedSelection(CharacterModel character) => character is General ? Texture("SelectionLocked") : character.CharacterSelectLockedIcon;

    public static void Register()
    {
        foreach (var key in Keys) Texture(key);
        InstallPatches(new Harmony("KingdomGeneral.GeneralUI"));
    }
    public static void InstallPatches(Harmony harmony)
    {
        GeneralHandAssets.InstallPatches(harmony);
        harmony.CreateClassProcessor(typeof(OwnedAsset)).Patch();
        harmony.CreateClassProcessor(typeof(PreloadOwnedAsset)).Patch();
        harmony.CreateClassProcessor(typeof(SelectPortrait)).Patch();
    }
    // Native AssetCache explicitly Dispose()s textures at menu boundaries. Our pinned
    // resources must never enter that disposable cache, including threaded preloads.
    [HarmonyPatch]
    private static class OwnedAsset
    {
        private static MethodBase TargetMethod() => typeof(AssetCache).GetMethods(BindingFlags.NonPublic | BindingFlags.Instance)
            .Single(m => m.Name == "GetAsset" && !m.IsGenericMethod && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(string) }));
        private static bool Prefix(string path, ref Resource __result)
        {
            if (!Owns(path)) return true;
            __result = GeneralHandAssets.Owns(path) ? GeneralHandAssets.Texture(Path.GetFileNameWithoutExtension(path))
                : GeneralEventArt.Owns(path) ? GeneralEventArt.Texture(path)
                : GeneralItemArt.Owns(path) ? GeneralItemArt.Texture(path)
                : GeneralNonCombatAnimations.OwnsScene(path) ? GeneralNonCombatAnimations.Scene(path)
                : Texture(Path.GetFileNameWithoutExtension(path)); return false;
        }
    }
    [HarmonyPatch(typeof(AssetCache), nameof(AssetCache.CreateSession))]
    private static class PreloadOwnedAsset
    {
        private static void Prefix(ref IEnumerable<string> paths) => paths = paths.Where(p => !Owns(p)).ToArray();
    }
    // CharacterSelectIcon has a CompressedTexture2D return type. Replacing the path
    // with ImageTexture would throw. Adapt only these actual TextureRect call sites.
    [HarmonyPatch]
    private static class SelectPortrait
    {
        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var name in new[] { "Init", "LockForAnimation", "DebugUnlock", "UnlockIfPossible" })
                yield return AccessTools.Method(typeof(NCharacterSelectButton), name);
            var method = AccessTools.Method(typeof(NCharacterSelectButton), "AnimateUnlock");
            yield return method.GetCustomAttribute<AsyncStateMachineAttribute>()!.StateMachineType.GetMethod("MoveNext", BindingFlags.NonPublic | BindingFlags.Instance)!;
        }
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var normal = AccessTools.PropertyGetter(typeof(CharacterModel), nameof(CharacterModel.CharacterSelectIcon));
            var locked = AccessTools.PropertyGetter(typeof(CharacterModel), nameof(CharacterModel.CharacterSelectLockedIcon));
            var count = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(normal) || instruction.Calls(locked))
                {
                    var helper = instruction.Calls(normal) ? nameof(Selection) : nameof(LockedSelection);
                    instruction.opcode = OpCodes.Call; instruction.operand = AccessTools.Method(typeof(GeneralUIAssets), helper); count++;
                }
                yield return instruction;
            }
            if (count == 0) throw new InvalidOperationException("General selection avatar: native texture call site not found.");
        }
    }
}

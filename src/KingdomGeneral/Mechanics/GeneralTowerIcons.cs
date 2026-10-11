using Godot;
using HarmonyLib;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace KingdomGeneral.Mechanics;

public static class GeneralTowerIcons
{
    // Immutable artwork only. Tower level and branch are always read from the model.
    private static readonly Dictionary<string, Texture2D> Textures = [];
    private static readonly Action<NPower> Reload = AccessTools.MethodDelegate<Action<NPower>>(
        AccessTools.Method(typeof(NPower), "Reload"));

    public static void Register(Harmony harmony)
    {
        foreach (var property in new[] { nameof(PowerModel.Icon), nameof(PowerModel.BigIcon) })
            harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), property),
                prefix: new HarmonyMethod(typeof(GeneralTowerIcons), nameof(Icon)) { priority = Priority.First });
        // Native amount changes only refresh the number. Reload before the flash
        // so III -> IV and same-level branch replacement also refresh both images.
        harmony.Patch(AccessTools.Method(typeof(NPower), "OnDisplayAmountChanged"),
            prefix: new HarmonyMethod(typeof(GeneralTowerIcons), nameof(Refresh)));
    }

    public static string? Source(PowerModel model) => model switch
    {
        GeneralTowerPower tower => tower.ActiveBranch == GeneralTowerBranch.None
            ? tower.Kind.ToString() : tower.ActiveBranch.ToString(),
        GeneralArcherUnlockPower => nameof(GeneralTowerKind.Archers),
        GeneralBarracksUnlockPower => nameof(GeneralTowerKind.Barracks),
        GeneralMageUnlockPower => nameof(GeneralTowerKind.Mages),
        GeneralArtilleryUnlockPower => nameof(GeneralTowerKind.Artillery),
        _ => null
    };

    public static bool TryGet(PowerModel model, out Texture2D texture)
    {
        if (Source(model) is not { } source) { texture = null!; return false; }
        if (!Textures.TryGetValue(source, out texture!))
        {
            using var stream = typeof(GeneralTowerIcons).Assembly.GetManifestResourceStream(
                $"KingdomGeneral.Assets.TowerPowerIcons.{source}.png")
                ?? throw new InvalidOperationException($"Missing tower icon: {source}");
            using var bytes = new MemoryStream(); stream.CopyTo(bytes);
            using var image = new Image();
            var result = image.LoadPngFromBuffer(bytes.ToArray());
            if (result != Error.Ok) throw new InvalidOperationException($"Invalid tower icon: {source} ({result})");
            texture = ImageTexture.CreateFromImage(image);
            Textures.Add(source, texture);
        }
        return true;
    }

    private static bool Icon(PowerModel __instance, ref Texture2D __result)
    {
        if (!TryGet(__instance, out var texture)) return true;
        __result = texture; return false;
    }

    private static void Refresh(NPower __instance)
    {
        if (__instance.Model is GeneralTowerPower or GeneralTowerUnlockPower) Reload(__instance);
    }
}

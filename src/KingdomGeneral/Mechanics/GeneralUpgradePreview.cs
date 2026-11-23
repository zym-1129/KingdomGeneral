using HarmonyLib;
using KingdomGeneral.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Cards;
using System.Reflection;
using System.Reflection.Emit;

namespace KingdomGeneral.Mechanics;

// Inspect screens can receive an already upgraded card, whose transient upgrade
// flags were finalized earlier. Restore only formatting flags for this one call.
[HarmonyPatch(typeof(CardModel), nameof(CardModel.GetDescriptionForUpgradePreview))]
internal static class GeneralUpgradePreview
{
    // SetPreviewTarget/Reload can render an upgrade card in Normal mode.
    // Preserve the same text-diff mode while its transient upgrade is pending.
    [HarmonyPatch]
    internal static class RefreshText
    {
        private static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(CardModel))
            .Single(m => m.Name == "GetDescriptionForPile" && m.GetParameters().Length == 3);

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var constructor = AccessTools.Constructor(typeof(IfUpgradedVar), [typeof(UpgradeDisplay)]);
            var matches = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Newobj && Equals(instruction.operand, constructor))
                {
                    var loadCard = new CodeInstruction(OpCodes.Ldarg_0);
                    loadCard.MoveLabelsFrom(instruction);
                    loadCard.MoveBlocksFrom(instruction);
                    yield return loadCard;
                    yield return new CodeInstruction(OpCodes.Ldarg_1);
                    yield return CodeInstruction.Call(typeof(RefreshText), nameof(Display));
                    matches++;
                }
                yield return instruction;
            }
            if (matches != 1) throw new InvalidOperationException("Expected one native IfUpgradedVar construction.");
        }

        private static UpgradeDisplay Display(UpgradeDisplay display, CardModel card, PileType pile) =>
            display == UpgradeDisplay.Upgraded && pile == PileType.None
                && card is GeneralCard { IsMutable: true, IsTextUpgradePending: true }
                    ? UpgradeDisplay.UpgradePreview : display;
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.FinalizeUpgradeInternal))]
    internal static class FinalizeText
    {
        private static void Postfix(CardModel __instance)
        {
            if (__instance is GeneralCard card) card.IsTextUpgradePending = false;
        }
    }

    private static void Prefix(CardModel __instance, out List<DynamicVar>? __state)
    {
        __state = null;
        if (__instance is not GeneralCard { IsMutable: true, IsUpgraded: true } card) return;
        foreach (var value in card.DynamicVars.Values)
        {
            if (value.WasJustUpgraded || !card.CanonicalInstance.DynamicVars.TryGetValue(value.Name, out var original)
                || original.BaseValue == value.BaseValue) continue;
            (__state ??= []).Add(value);
            // UpgradeValueBy resets previews even for zero; preserve the already
            // calculated enchantment/Strength/Dexterity values from NCard.
            var preview = value.PreviewValue;
            var enchanted = value.EnchantedValue;
            value.UpgradeValueBy(0);
            value.PreviewValue = preview;
            value.EnchantedValue = enchanted;
        }
    }

    private static void Finalizer(List<DynamicVar>? __state)
    {
        if (__state is null) return;
        foreach (var value in __state) value.FinalizeUpgrade();
    }
}

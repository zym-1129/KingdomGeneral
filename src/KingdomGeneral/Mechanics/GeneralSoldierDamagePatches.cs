using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Runs;

namespace KingdomGeneral.Mechanics;

// Native pet damage spends the owner's block (designed for Osty). Soldiers
// have their own block: change only the lookup in the native result calculation.
[HarmonyPatch]
internal static class GeneralSoldierDamagePatches
{
    private static MethodBase TargetMethod()
    {
        // Both real damage and previews share this calculation. Since v0.115,
        // the last argument tells HP-loss hooks when damage would occur.
        return AccessTools.Method(typeof(CreatureCmd), "GetDamageResults",
            [typeof(IRunState), typeof(ICombatState), typeof(Creature), typeof(decimal), typeof(ValueProp),
                typeof(Creature), typeof(CardModel), typeof(DamagePreviewTiming)])
            ?? throw new MissingMethodException("CreatureCmd.GetDamageResults v0.115 signature changed.");
    }

    // A direct hit on a soldier already spends its own block in native code.
    // Do not reuse a redirect marker from an earlier calculation or preview.
    private static void Prefix(Creature target)
    {
        if (target.Monster is GeneralSoldier soldier) soldier.ResetDamageRedirect();
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        var getter = AccessTools.PropertyGetter(typeof(Creature), nameof(Creature.PetOwner));
        var matches = code.Where(instruction => instruction.Calls(getter)).ToArray();
        if (matches.Length != 1)
            throw new InvalidOperationException("Native damage pet-block lookup changed; expected exactly one PetOwner access.");
        matches[0].opcode = OpCodes.Call;
        matches[0].operand = AccessTools.Method(typeof(GeneralSoldierDamagePatches), nameof(BlockOwner));
        return code;
    }

    private static Player? BlockOwner(Creature target) => target.Monster is GeneralSoldier ? null : target.PetOwner;
}

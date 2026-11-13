using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Mechanics;

// Native pet damage spends the owner's block (designed for Osty). Soldiers
// have their own block: change only the lookup inside the native damage body.
[HarmonyPatch]
internal static class GeneralSoldierDamagePatches
{
    private static MethodBase TargetMethod()
    {
        var damage = AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.Damage),
            [typeof(PlayerChoiceContext), typeof(IEnumerable<DamageTargetData>), typeof(decimal), typeof(ValueProp),
                typeof(Creature), typeof(CardModel), typeof(CardPlay), typeof(ModifyDamageHookType)]);
        return AccessTools.Method(damage.GetCustomAttribute<AsyncStateMachineAttribute>()!.StateMachineType, "MoveNext");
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

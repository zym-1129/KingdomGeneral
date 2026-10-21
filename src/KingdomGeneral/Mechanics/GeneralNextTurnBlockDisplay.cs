using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace KingdomGeneral.Mechanics;

// A single number-only observer per deferred-block widget. No tooltip rebuild,
// texture reload, particle flash, gameplay mutation, or per-frame polling.
public static class GeneralNextTurnBlockDisplay
{
    private static readonly ConditionalWeakTable<NPower, Watch> Watches = new();
    private static readonly Action<NPower> RefreshAmount = AccessTools.MethodDelegate<Action<NPower>>(
        AccessTools.Method(typeof(NPower), "RefreshAmount"));
    public static void Register(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(NPower), nameof(NPower._Ready)),
            postfix: new HarmonyMethod(typeof(GeneralNextTurnBlockDisplay), nameof(Ready)));
        harmony.Patch(AccessTools.Method(typeof(NPower), nameof(NPower._ExitTree)),
            prefix: new HarmonyMethod(typeof(GeneralNextTurnBlockDisplay), nameof(Exit)));
    }
    private static void Ready(NPower __instance)
    {
        if (__instance.Model is not GeneralNextTurnBlockPower || Watches.TryGetValue(__instance, out _)) return;
        var watch = new Watch(__instance);
        Watches.Add(__instance, watch);
        CombatManager.Instance.StateTracker.CombatStateChanged += watch.Changed;
    }
    private static void Exit(NPower __instance)
    {
        if (!Watches.TryGetValue(__instance, out var watch)) return;
        CombatManager.Instance.StateTracker.CombatStateChanged -= watch.Changed;
        Watches.Remove(__instance);
    }
    private sealed class Watch(NPower node)
    {
        private int _last = node.Model.DisplayAmount;
        public void Changed(CombatState state)
        {
            if (!GodotObject.IsInstanceValid(node) || !node.IsInsideTree()
                || node.Model is not GeneralNextTurnBlockPower power || power.Owner.CombatState != state) return;
            var current = power.DisplayAmount;
            if (current == _last) return;
            _last = current;
            RefreshAmount(node);
        }
    }
}

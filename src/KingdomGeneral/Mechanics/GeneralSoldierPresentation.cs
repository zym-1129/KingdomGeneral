using Godot;
using HarmonyLib;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace KingdomGeneral.Mechanics;

// Native generic pets are spread across the owner's unscaled bounds, and are
// made non-interactable (which also hides their HP and suppresses damage VFX).
// Override those presentation decisions only for living General soldiers.
public static class GeneralSoldierPresentation
{
    private const string AttackIntentName = "GeneralSoldierAttackIntent";
    public static async Task RefreshAttackIntent(Creature soldier)
    {
        if (MegaCrit.Sts2.Core.TestSupport.TestMode.IsOn || !soldier.IsAlive || soldier.CombatState is null) return;
        if (soldier.GetCreatureNode() is { } node) await node.UpdateIntent(Array.Empty<Creature>());
    }

    public static void Register(Harmony harmony)
    {
        harmony.CreateClassProcessor(typeof(KeepSoldierVisible)).Patch();
        harmony.CreateClassProcessor(typeof(SpawnLayout)).Patch();
        harmony.CreateClassProcessor(typeof(InitialLayout)).Patch();
        harmony.CreateClassProcessor(typeof(RemovalLayout)).Patch();
        harmony.CreateClassProcessor(typeof(SoldierIntent)).Patch();
    }

    // Reserve at least the width of a readable native HP bar. Slot positions
    // depend on earlier widths, never on the total number of summoned soldiers.
    public static Vector2[] FormationOffsets(float ownerWidth, IReadOnlyList<float> widths)
    {
        var positions = new Vector2[widths.Count];
        var left = ownerWidth * 0.5f + 32f;
        for (var i = 0; i < widths.Count; i++)
        {
            var width = Math.Max(widths[i], 104f);
            positions[i] = new Vector2(left + width * 0.5f, 20f);
            left += width + 32f;
        }
        return positions;
    }

    private static void Arrange(IEnumerable<NCreature> nodes)
    {
        var all = nodes.ToArray();
        foreach (var ownerNode in all.Where(node => node.Entity.IsPlayer))
        {
            if (ownerNode.Entity.Player is not { } owner) continue;
            var soldiers = GeneralSoldierCmd.Active(owner)
                .Select(entity => all.FirstOrDefault(node => node.Entity == entity))
                .OfType<NCreature>().ToArray();
            if (soldiers.Length == 0) continue;
            var offsets = FormationOffsets(ownerNode.Hitbox.Size.X,
                soldiers.Select(node => node.Hitbox.Size.X).ToArray());
            for (var i = 0; i < soldiers.Length; i++)
            {
                var node = soldiers[i];
                node.Position = ownerNode.Position + offsets[i];
                node.SetIsInteractable(true, changeVisibilityImmediately: true);
                TaskHelper.RunSafely(node.UpdateIntent(Array.Empty<Creature>()));
                // The original hover area assumes a full-sized creature.
                var hpHover = node.GetNode<NCreatureStateDisplay>("%HealthBar").GetNode<Control>("%HpBarHitbox");
                hpHover.Position = new Vector2(node.Hitbox.Position.X - 12f, -6f);
                hpHover.Size = new Vector2(node.Hitbox.Size.X + 24f, 28f);
            }
        }
    }

    private static void UpdateAttackIntent(NCreature node)
    {
        var intent = node.IntentContainer.GetNodeOrNull<NIntent>(AttackIntentName);
        if (intent is null)
        {
            intent = NIntent.Create(0f);
            intent.Name = AttackIntentName;
            node.IntentContainer.AddChild(intent);
        }
        intent.SetFrozen(false);
        var soldier = (GeneralSoldier)node.Entity.Monster!;
        MegaCrit.Sts2.Core.MonsterMoves.Intents.AbstractIntent attack = soldier.AttackHits > 1
            ? new GeneralSoldierMultiAttackIntent(soldier) : new GeneralSoldierAttackIntent(soldier);
        intent.UpdateIntent(attack,
            Array.Empty<Creature>(), node.Entity);
        node.IntentContainer.Size = new Vector2(128f, 64f);
        node.IntentContainer.Position = new Vector2(-64f, node.Hitbox.Position.Y - 76f);
        node.IntentContainer.Modulate = Colors.White;
    }

    // Vanilla UpdateIntent reads the monster's enemy-turn move. These pets
    // attack in the owner's end-turn hook, so keep their idle move unchanged
    // and supply a presentation-only intent to the native widget instead.
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.UpdateIntent))]
    private static class SoldierIntent
    {
        private static bool Prefix(NCreature __instance, ref Task __result)
        {
            if (__instance.Entity.Monster is not GeneralSoldier) return true;
            if (__instance.Entity.IsAlive) UpdateAttackIntent(__instance);
            __result = Task.CompletedTask;
            return false;
        }
    }

    // v0.113 splits the public request from the final visibility decision.
    // Patch the latter so the native remote-pet check cannot hide soldier HP.
    [HarmonyPatch(typeof(NCreature), "SetIsInteractableInternal")]
    private static class KeepSoldierVisible
    {
        private static void Prefix(NCreature __instance, ref bool on)
        {
            if (__instance.Entity is { IsAlive: true, Monster: GeneralSoldier, PetOwner: not null }) on = true;
        }
    }

    [HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature))]
    private static class SpawnLayout
    {
        private static void Postfix(NCombatRoom __instance, Creature creature)
        {
            if (creature.Monster is GeneralSoldier) Arrange(__instance.CreatureNodes);
        }
    }

    [HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.PositionPlayersAndPets))]
    private static class InitialLayout
    {
        private static void Postfix(List<NCreature> creatureNodes) => Arrange(creatureNodes);
    }

    [HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.RemoveCreatureNode))]
    private static class RemovalLayout
    {
        private static void Postfix(NCombatRoom __instance, NCreature node)
        {
            if (node.Entity.Monster is GeneralSoldier) Arrange(__instance.CreatureNodes);
        }
    }
}

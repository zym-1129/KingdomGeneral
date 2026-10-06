using Godot;
using HarmonyLib;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace KingdomGeneral.Mechanics;

// Native generic pets are spread across the owner's unscaled bounds, and are
// made non-interactable (which also hides their HP and suppresses damage VFX).
// Override those presentation decisions only for living General soldiers.
public static class GeneralSoldierPresentation
{
    private const string AttackLabelName = "GeneralSoldierAttack";

    public static void Register(Harmony harmony)
    {
        harmony.CreateClassProcessor(typeof(KeepSoldierVisible)).Patch();
        harmony.CreateClassProcessor(typeof(SpawnLayout)).Patch();
        harmony.CreateClassProcessor(typeof(InitialLayout)).Patch();
        harmony.CreateClassProcessor(typeof(RemovalLayout)).Patch();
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
                node.ToggleIsInteractable(true);
                UpdateAttackLabel(node);
                // The original hover area assumes a full-sized creature.
                var hpHover = node.GetNode<NCreatureStateDisplay>("%HealthBar").GetNode<Control>("%HpBarHitbox");
                hpHover.Position = new Vector2(node.Hitbox.Position.X - 12f, -6f);
                hpHover.Size = new Vector2(node.Hitbox.Size.X + 24f, 28f);
            }
        }
    }

    private static void UpdateAttackLabel(NCreature node)
    {
        var label = node.GetNodeOrNull<Label>(AttackLabelName);
        if (label is null)
        {
            label = new Label
            {
                Name = AttackLabelName, MouseFilter = Control.MouseFilterEnum.Ignore,
                HorizontalAlignment = HorizontalAlignment.Center, ZIndex = 2
            };
            label.AddThemeFontSizeOverride("font_size", 20);
            label.AddThemeConstantOverride("outline_size", 4);
            label.AddThemeColorOverride("font_color", new Color(1f, 0.87f, 0.55f));
            label.AddThemeColorOverride("font_outline_color", Colors.Black);
            node.AddChild(label);
        }
        label.Text = ((GeneralSoldier)node.Entity.Monster!).AttackText;
        label.Size = new Vector2(128f, 28f);
        label.Position = new Vector2(-64f, node.Hitbox.Position.Y - 30f);
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.ToggleIsInteractable))]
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

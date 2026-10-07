using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Mechanics;

public static class GeneralTowerDamage
{
    // Marks distinguish ordinary tower damage from direct HP loss and fixed arrow shots.
    public const ValueProp TowerEffect = (ValueProp)(1 << 21);
    public const ValueProp FixedArrow = (ValueProp)(1 << 22);
    public static Creature[] Enemies(Creature owner) => owner.CombatState?.HittableEnemies.ToArray() ?? [];
    public static async Task All(PlayerChoiceContext context, Creature owner, int damage, ValueProp extra = 0, Creature? except = null)
    {
        var targets = Enemies(owner).Where(e => e != except).ToArray();
        if (targets.Length > 0 && owner.IsAlive)
            await CreatureCmd.Damage(context, targets, damage, ValueProp.Unpowered | TowerEffect | extra, owner, null, null);
    }
}

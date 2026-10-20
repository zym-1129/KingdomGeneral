using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using KingdomGeneral.Powers;

namespace KingdomGeneral.Mechanics;

public static class GeneralTowerDamage
{
    // Marks distinguish ordinary tower damage from direct HP loss and arrow shots with selective native modifiers.
    public const ValueProp TowerEffect = (ValueProp)(1 << 21);
    public const ValueProp FixedArrow = (ValueProp)(1 << 22);
    public const ValueProp CannonAction = (ValueProp)(1 << 25);
    public const ValueProp AlreadyScaled = (ValueProp)(1 << 23);
    public static int Flat(Creature owner, GeneralTowerKind kind, Creature? target = null) =>
        owner.GetPowerAmount<GeneralTurnTowerDamagePower>() + owner.GetPowerAmount<GeneralArchitectPower>()
        + (kind == GeneralTowerKind.Archers && owner.Player is { } player && GeneralHeroCmd.Has(player, GeneralHero.Eridan) ? 4 : 0)
        + (kind == GeneralTowerKind.Mages ? 8 * owner.GetPowerAmount<GeneralMagicPower>() : 0)
        + (kind == GeneralTowerKind.Mages && owner.Player is { } magePlayer && GeneralHeroCmd.Has(magePlayer, GeneralHero.Nivus) ? 6 : 0)
        + (kind == GeneralTowerKind.Archers && target?.Block == 0 ? 4 * owner.GetPowerAmount<GeneralObsidianPower>() : 0);
    public static Creature[] Enemies(Creature owner) => owner.CombatState?.HittableEnemies.ToArray() ?? [];
    public static async Task All(PlayerChoiceContext context, Creature owner, int damage, ValueProp extra = 0, Creature? except = null, GeneralTowerKind kind = GeneralTowerKind.Artillery)
    {
        var targets = Enemies(owner).Where(e => e != except).ToArray();
        if (targets.Length > 0 && owner.IsAlive)
            foreach (var target in targets.Where(t => t.IsAlive))
                await CreatureCmd.Damage(context, target, damage + Flat(owner, kind, target), ValueProp.Unpowered | TowerEffect | extra, owner, null, null);
    }
}

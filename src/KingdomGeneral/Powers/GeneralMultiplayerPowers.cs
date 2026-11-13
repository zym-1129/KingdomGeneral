using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralArchitectPower : GeneralTemporaryPower
{
    public override List<(string, string)> Localization =>
        [("title", "建筑大师"), ("description", "箭塔、炮塔和法师塔行动造成的伤害增加{Amount}点。")];
}

public sealed class GeneralBlackAegisPower : GeneralTemporaryPower
{
    // Native instancing preserves each caster's damage ownership while repeated
    // casts by the same player add to one pending explosion without extra timers.
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;
    public override List<(string, string)> Localization =>
        [("title", "黑曜庇护"), ("description", "格挡被敌人击破或下回合开始时，对所有敌人造成{Amount}点伤害。")];

    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? source)
    {
        if (target != Owner || !Owner.Powers.Contains(this)) return;
        if (result.WasTargetKilled || !Owner.IsAlive) { await PowerCmd.Remove(this); return; }
        if (result.WasBlockBroken && props.IsPoweredAttack() && dealer?.Side == CombatSide.Enemy)
            await Explode(context);
    }
    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (side == CombatSide.Player && state == Owner.CombatState && participants.Contains(Owner))
            await Explode(new ThrowingPlayerChoiceContext());
    }
    public override async Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Owner && !Owner.IsAlive && Owner.Powers.Contains(this)) await PowerCmd.Remove(this);
    }
    private async Task Explode(PlayerChoiceContext context)
    {
        if (!Owner.Powers.Contains(this)) return;
        var damage = Amount;
        var state = Owner.CombatState;
        await PowerCmd.Remove(this); // Remove before damage hooks to prevent recursive or duplicate explosions.
        if (!Owner.IsAlive || state is null || Applier?.Player is null || Applier.CombatState != state) return;
        foreach (var enemy in state.HittableEnemies.ToArray())
            if (enemy.IsAlive && enemy.CombatState == state)
                await CreatureCmd.Damage(context, enemy, damage, GeneralHeroPower.PassiveDamage, Applier, null, null);
    }
}

using System.Reflection;
using KingdomGeneral.Soldiers;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Mechanics;

public static class GeneralSoldierCmd
{
    // Native Pets is insertion ordered. Avoid GetPet<T>, which finds only one.
    public static IReadOnlyList<Creature> Active(Player player) => player.PlayerCombatState?.Pets
        .Where(pet => pet.Monster is GeneralSoldier && pet.IsAlive
            && pet.CombatState == player.Creature.CombatState).ToArray() ?? [];

    // v0.111.0 exposes no detach-pet command. This native handler only removes
    // the pet from the collection and unsubscribes its Died listener; no death
    // event is emitted. Invoke before Escape while the combat is still attached.
    private static readonly MethodInfo DetachPet = typeof(PlayerCombatState)
        .GetMethod("OnPetDied", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new MissingMethodException("PlayerCombatState.OnPetDied");

    public static async Task<Creature?> Summon(PlayerChoiceContext context, Player player, int level)
        => level switch
        {
            1 => await SummonSpecies<GeneralMilitia>(context, player),
            2 => await SummonSpecies<GeneralFootman>(context, player),
            _ => await SummonSpecies<GeneralKnight>(context, player)
        };

    public static Task<Creature?> SummonBarracks(PlayerChoiceContext context, Player player)
    {
        var tower = player.Creature.GetPower<GeneralBarracksTowerPower>();
        return tower?.ActiveBranch switch
        {
            GeneralTowerBranch.HolyOrder => SummonSpecies<GeneralPaladin>(context, player),
            GeneralTowerBranch.Barbarians => SummonSpecies<GeneralBarbarian>(context, player),
            GeneralTowerBranch.BladeSingers => SummonSpecies<GeneralBladeSinger>(context, player),
            _ => Summon(context, player, tower?.Level ?? 1)
        };
    }
    public static Task<Creature?> SummonGargoyle(PlayerChoiceContext context, Player player) => SummonSpecies<GeneralGargoyle>(context, player);
    public static Task<Creature?> SummonDesertWarrior(PlayerChoiceContext context, Player player) => SummonSpecies<GeneralDesertWarrior>(context, player);

    private static async Task<Creature?> SummonSpecies<T>(PlayerChoiceContext context, Player player) where T : GeneralSoldier
    {
        if (!player.Creature.IsAlive || player.Creature.CombatState is null) return null;
        var active = Active(player);
        if (active.Count >= 3)
        {
            var oldest = active[0];
            DetachPet.Invoke(player.PlayerCombatState, [oldest]);
            await CreatureCmd.Escape(oldest);
        }
        var soldier = await PlayerCmd.AddPet<T>(player);
        if (player.Creature.GetPower<GeneralFineArmorPower>() is { } armor) await CreatureCmd.GainMaxHp(soldier, 2 * armor.Amount);
        foreach (var hero in GeneralHeroCmd.All(player)) await hero.AfterSoldierSummoned(context, soldier);
        return soldier;
    }

    public static async Task Attack(PlayerChoiceContext context, Creature soldier, Creature? target = null)
    {
        if (!soldier.IsAlive || soldier.Monster is not GeneralSoldier model
            || soldier.PetOwner?.Creature.IsAlive != true || soldier.CombatState is null) return;
        target ??= GeneralTowerCmd.RandomEnemy(soldier);
        if (target is null || !target.IsAlive || target.CombatState != soldier.CombatState) return;
        var animation = GeneralSoldierAnimations.BeginAttack(soldier);
        await animation.WaitForHit();
        if (!soldier.IsAlive || !target.IsAlive) return;
        for (var i = 0; i < model.AttackHits && soldier.IsAlive && target.IsAlive; i++)
        {
            if (i > 0) await animation.WaitForHit(i);
            if (!soldier.IsAlive || !target.IsAlive) break;
            await CreatureCmd.Damage(context, target, model.AttackDamage, ValueProp.Move, soldier, null, null);
        }
        await AfterAttack(context, soldier, [target]);
        if (soldier.IsAlive && model is GeneralBarbarian)
        {
            var others = GeneralTowerDamage.Enemies(soldier).Where(e => e != target).ToArray();
            if (others.Length > 0) await CreatureCmd.Damage(context, others, 2, ValueProp.Move, soldier, null, null);
        }
        await animation.Finish();
    }
    public static async Task AfterAttack(PlayerChoiceContext context, Creature soldier, IEnumerable<Creature> targets)
    {
        if (soldier.PetOwner?.Creature.GetPower<GeneralMoonBladePower>() is not { } moon) return;
        foreach (var target in targets.Distinct().Where(t => t.IsAlive && t.CombatState == soldier.CombatState))
            await CreatureCmd.Damage(context, target, 2 * moon.Amount, ValueProp.Unpowered | ValueProp.Unblockable, soldier, null, null);
    }
}

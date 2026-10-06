using System.Reflection;
using KingdomGeneral.Soldiers;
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
    {
        if (!player.Creature.IsAlive || player.Creature.CombatState is null) return null;
        var active = Active(player);
        if (active.Count >= 3)
        {
            var oldest = active[0];
            DetachPet.Invoke(player.PlayerCombatState, [oldest]);
            await CreatureCmd.Escape(oldest);
        }
        var soldier = level switch
        {
            1 => await PlayerCmd.AddPet<GeneralMilitia>(player),
            2 => await PlayerCmd.AddPet<GeneralFootman>(player),
            _ => await PlayerCmd.AddPet<GeneralKnight>(player)
        };
        if (GeneralHeroCmd.Active(player) is { } hero) await hero.AfterSoldierSummoned(soldier);
        return soldier;
    }

    public static async Task<Creature?> SummonDesertWarrior(PlayerChoiceContext context, Player player)
    {
        if (!player.Creature.IsAlive || player.Creature.CombatState is null) return null;
        if (Active(player) is { Count: >= 3 } active)
        {
            DetachPet.Invoke(player.PlayerCombatState, [active[0]]);
            await CreatureCmd.Escape(active[0]);
        }
        var soldier = await PlayerCmd.AddPet<GeneralDesertWarrior>(player);
        if (GeneralHeroCmd.Active(player) is { } hero) await hero.AfterSoldierSummoned(soldier);
        return soldier;
    }

    public static async Task Attack(PlayerChoiceContext context, Creature soldier, Creature? target = null)
    {
        if (!soldier.IsAlive || soldier.Monster is not GeneralSoldier model
            || soldier.PetOwner?.Creature.IsAlive != true || soldier.CombatState is null) return;
        target ??= GeneralTowerCmd.RandomEnemy(soldier);
        if (target is null || !target.IsAlive || target.CombatState != soldier.CombatState) return;
        await CreatureCmd.TriggerAnim(soldier, "Attack", 0.2f);
        if (!soldier.IsAlive || !target.IsAlive) return;
        await CreatureCmd.Damage(context, target, model.AttackDamage, ValueProp.Move, soldier, null, null);
    }
}

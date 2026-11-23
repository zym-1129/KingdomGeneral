using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class PowerScopeChecks
{
    public static async Task<int> Run()
    {
        var context = new ThrowingPlayerChoiceContext();
        var failures = new List<string>(); var count = 0;
        void Check(bool ok, string message) { count++; if (!ok) failures.Add(message); }
        {
            var (_, player, enemy) = SpellCombatChecks.MakeCombat();
            for (var i = 0; i < 3; i++) await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
            await PowerCmd.Apply<GeneralCursePower>(context, enemy, 1, player.Creature, null);
            var hp = enemy.CurrentHp;
            await player.Creature.GetPower<GeneralArcherTowerPower>()!.Act(context);
            Check(hp - enemy.CurrentHp == 5, $"Curse must amplify III arrow 4 to 5; actual={hp - enemy.CurrentHp}");
        }
        {
            var (_, player, enemy) = SpellCombatChecks.MakeCombat();
            var soldier = (await GeneralSoldierCmd.Summon(context, player, 1))!;
            await PowerCmd.Apply<GeneralArchitectPower>(context, player.Creature, 2, player.Creature, null);
            var hp = enemy.CurrentHp;
            await GeneralSoldierCmd.Attack(context, soldier, enemy);
            Check(hp - enemy.CurrentHp == 3, $"Architect +2 must amplify militia 1 to 3; actual={hp - enemy.CurrentHp}");
        }
        foreach (var branch in new[] { GeneralTowerBranch.Rangers, GeneralTowerBranch.Musketeers, GeneralTowerBranch.ArcaneArchers })
        {
            var (_, player, enemy) = SpellCombatChecks.MakeCombat();
            enemy.SetMaxHpInternal(1000); enemy.SetCurrentHpInternal(1000);
            for (var i = 0; i < 3; i++) await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Archers, null);
            await GeneralTowerCmd.SelectBranch(context, player, branch, null);
            await PowerCmd.Apply<StrengthPower>(context, player.Creature, 100, null, null);
            await PowerCmd.Apply<WeakPower>(context, player.Creature, 2, null, null);
            await PowerCmd.Apply<GeneralCursePower>(context, enemy, 2, player.Creature, null);
            var hp = enemy.CurrentHp;
            await player.Creature.GetPower<GeneralArcherTowerPower>()!.Act(context);
            Check(hp - enemy.CurrentHp == 5, branch + " normal shot gains Curse without Strength/Weak");
            await PowerCmd.Apply<VulnerablePower>(context, enemy, 2, player.Creature, null);
            hp = enemy.CurrentHp;
            await player.Creature.GetPower<GeneralArcherTowerPower>()!.Act(context);
            Check(hp - enemy.CurrentHp == (branch == GeneralTowerBranch.ArcaneArchers ? 24 : 8), branch + " Curse combines with Vulnerable on shot and extra area hit");
            hp = enemy.CurrentHp;
            await enemy.GetPower<GeneralCursePower>()!.AfterSideTurnStart(CombatSide.Enemy, [enemy], enemy.CombatState!);
            Check(hp - enemy.CurrentHp == 4, "Curse direct HP loss is not amplified by Curse/Vulnerable");
        }
        Func<MegaCrit.Sts2.Core.Entities.Players.Player, Task<Creature>>[] summon = [
            p => PlayerCmd.AddPet<GeneralMilitia>(p), p => PlayerCmd.AddPet<GeneralFootman>(p),
            p => PlayerCmd.AddPet<GeneralKnight>(p), p => PlayerCmd.AddPet<GeneralPaladin>(p),
            p => PlayerCmd.AddPet<GeneralBarbarian>(p), p => PlayerCmd.AddPet<GeneralBladeSinger>(p),
            p => PlayerCmd.AddPet<GeneralDesertWarrior>(p), p => PlayerCmd.AddPet<GeneralGargoyle>(p)];
        foreach (var architect in new[] { 2, 3 })
        foreach (var recruit in summon)
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            enemy.SetMaxHpInternal(1000); enemy.SetCurrentHpInternal(1000);
            var other = SpellCombatChecks.AddEnemy(state, 1000);
            var troop = await recruit(player); var model = (GeneralSoldier)troop.Monster!;
            await PowerCmd.Apply<GeneralArchitectPower>(context, player.Creature, architect, player.Creature, null);
            Check(model.PreviewAttackDamage == model.AttackDamage + architect, model.GetType().Name + " intent includes Architect");
            var hp = enemy.CurrentHp; var otherHp = other.CurrentHp;
            await GeneralSoldierCmd.Attack(context, troop, enemy);
            Check(hp - enemy.CurrentHp == (model.AttackDamage + architect) * model.AttackHits, model.GetType().Name + " each hit gains Architect once");
            if (model is GeneralBarbarian) Check(otherHp - other.CurrentHp == 2 + architect, "Barbarian secondary area gains Architect");
            await PowerCmd.Apply<GeneralArchitectPower>(context, player.Creature, 1, player.Creature, null);
            await PowerCmd.Apply<GeneralTurnTowerDamagePower>(context, player.Creature, 6, player.Creature, null);
            await PowerCmd.Apply<StrengthPower>(context, troop, 2, null, null);
            await PowerCmd.Apply<WeakPower>(context, troop, 2, null, null);
            await PowerCmd.Apply<GeneralKnowledgePower>(context, player.Creature, 50, player.Creature, null);
            var expected = (int)((model.AttackDamage + architect + 1 + 6 + 2) * 1.5m);
            Check(model.PreviewAttackDamage == expected, "Intent stacks Architect/turn bonus/Strength/Knowledge without Weak");
            hp = enemy.CurrentHp;
            await GeneralSoldierCmd.Attack(context, troop, enemy);
            Check(hp - enemy.CurrentHp == expected * model.AttackHits, "Actual multi-hit damage matches stacked intent");
            if (model is GeneralPaladin paladin)
            {
                await paladin.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
                Check(paladin.NextHolyStrike && model.PreviewAttackDamage == (int)((4 + architect + 1 + 6 + 2) * 1.5m), "Holy Strike intent includes Architect");
                hp = enemy.CurrentHp; otherHp = other.CurrentHp;
                await paladin.BeforeSideTurnEnd(context, CombatSide.Player, [player.Creature]);
                var holy = (int)((4 + architect + 1 + 6 + 2) * 1.5m);
                Check(hp - enemy.CurrentHp == holy && otherHp - other.CurrentHp == holy, "Holy Strike gains Architect once per enemy");
            }
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var ally = SpellCombatChecks.MakePlayer(2); state.AddPlayer(ally); ally.ResetCombatState();
            var owned = (await GeneralSoldierCmd.SummonDesertWarrior(context, player))!;
            var allied = (await GeneralSoldierCmd.Summon(context, ally, 1))!;
            await PowerCmd.Apply<GeneralArchitectPower>(context, player.Creature, 2, player.Creature, null);
            var hp = enemy.CurrentHp;
            await GeneralSoldierCmd.Attack(context, allied, enemy);
            Check(hp - enemy.CurrentHp == 1 && ((GeneralSoldier)allied.Monster!).PreviewAttackDamage == 1, "Architect does not leak into teammate's soldiers");
            hp = enemy.CurrentHp;
            await CreatureCmd.Damage(context, enemy, 6, ValueProp.Move, player.Creature, null, null);
            Check(hp - enemy.CurrentHp == 6, "Architect does not amplify General direct attacks");
            var power = player.Creature.GetPower<GeneralArchitectPower>()!;
            Check(power.ModifyDamageAdditive(player.Creature, 2, ValueProp.Move, owned, null, null) == 0, "Architect excludes friendly targets");
            var (_, _, foreignEnemy) = SpellCombatChecks.MakeCombat();
            Check(power.ModifyDamageAdditive(foreignEnemy, 2, ValueProp.Move, owned, null, null) == 0, "Architect excludes another combat");
        }
        if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n", failures));
        return count;
    }
}

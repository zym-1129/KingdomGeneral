using System.Reflection;
using HarmonyLib;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

internal static class Beta115Checks
{
    public static async Task<int> Run()
    {
        var count = 0;
        void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException("Beta 0.115: " + reason); count++; }
        var patchAudit = new Harmony("KingdomGeneral.Beta115PatchAudit");
        try
        {
            foreach (var type in typeof(GeneralCombatPatches).Assembly.GetTypes()
                .Where(t => t.GetCustomAttributes(typeof(HarmonyPatch), false).Length > 0))
            {
                // Reapplying a structural transpiler to an already patched body
                // would audit the modified IL rather than the native target.
                var installed = Harmony.GetAllPatchedMethods().Any(method =>
                {
                    var info = Harmony.GetPatchInfo(method)!;
                    return info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
                        .Any(p => p.PatchMethod.DeclaringType == type);
                });
                if (installed) { Check(true, "Existing Harmony installation: " + type.FullName); continue; }
                var methods = patchAudit.CreateClassProcessor(type).Patch();
                Check(methods is { Count: > 0 }, "Actual Harmony installation: " + type.FullName);
            }
        }
        finally { patchAudit.UnpatchAll(patchAudit.Id); }
        var calculate = AccessTools.Method(typeof(CreatureCmd), "GetDamageResults");
        Check(calculate is { IsStatic: true, IsPrivate: true } && calculate.GetParameters() is { Length: 8 } parameters
            && parameters[^1].ParameterType == typeof(DamagePreviewTiming),
            "Shared damage calculator accepts the native preview timing");
        Check(Harmony.GetPatchInfo(calculate)?.Transpilers.Count(p => p.PatchMethod.DeclaringType?.Assembly == typeof(GeneralCombatPatches).Assembly) == 1,
            "Exactly one General transpiler targets result calculation, including native previews");
        Check(typeof(CardModel).GetMethod("UpgradeInternal", [typeof(bool)])?.GetParameters()[0].IsOptional == true,
            "Recompiled upgrades use native silent argument");
        Check(typeof(Creature).GetMethod("DamageBlockInternal", [typeof(decimal), typeof(ValueProp), typeof(bool)])?.GetParameters()[2].IsOptional == true,
            "Recompiled shield spending uses native dryRun argument");
        var context = new ThrowingPlayerChoiceContext();
        foreach (var ownBlock in new[] { 0, 5 })
        foreach (var soldierBlock in new[] { 0, 3, 6 })
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var troop = (await GeneralSoldierCmd.Summon(context, player, 1))!;
            player.Creature.GainBlockInternal(ownBlock); troop.GainBlockInternal(soldierBlock);
            const int hpDamage = 4;
            var expectedTroopLoss = Math.Min(3, Math.Max(0, hpDamage - soldierBlock));
            var expectedOverflow = Math.Max(0, hpDamage - soldierBlock - 3);
            for (var repeat = 0; repeat < 2; repeat++)
            {
                var preview = CreatureCmd.GetDamageResultsPreview(state.RunState, state, player.Creature, ownBlock + hpDamage,
                    ValueProp.Move, enemy, null, DamagePreviewTiming.Immediate);
                Check(player.Creature.Block == ownBlock && player.Creature.CurrentHp == 75 && troop.Block == soldierBlock && troop.CurrentHp == 3,
                    "Repeated result previews never consume player/soldier block or HP");
                Check(preview.Sum(r => r.UnblockedDamage) == expectedTroopLoss + expectedOverflow,
                    "Native preview computes soldier block and overkill once");
            }
            await CreatureCmd.Damage(context, player.Creature, ownBlock + hpDamage, ValueProp.Move, enemy, null, null);
            Check(player.Creature.Block == 0 && player.Creature.CurrentHp == 75 - expectedOverflow
                && troop.CurrentHp == 3 - expectedTroopLoss && troop.Block == Math.Max(0, soldierBlock - hpDamage),
                "Actual redirected damage retains soldier block until apply callbacks");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var blade = await MegaCrit.Sts2.Core.Commands.PlayerCmd.AddPet<GeneralBladeSinger>(player);
            blade.GainBlockInternal(3);
            var preview = CreatureCmd.GetDamageResultsPreview(state.RunState, state, player.Creature, 20, ValueProp.Move, enemy, null, DamagePreviewTiming.Immediate);
            Check(preview.Sum(r => r.UnblockedDamage) == 6 && blade.CurrentHp == 6 && blade.Block == 3, "Blade singer preview caps the whole attack without mutation");
            await CreatureCmd.Damage(context, player.Creature, 20, ValueProp.Move, enemy, null, null);
            Check(blade.IsDead && blade.Block == 0 && player.Creature.CurrentHp == 75, "Blade singer still prevents entire attack overflow");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var troop = (await GeneralSoldierCmd.Summon(context, player, 1))!;
            player.Creature.GainBlockInternal(1);
            troop.GainBlockInternal(5);
            _ = CreatureCmd.GetDamageResultsPreview(state.RunState, state, player.Creature, 3, ValueProp.Move, enemy, null, DamagePreviewTiming.Immediate);
            await CreatureCmd.Damage(context, troop, 6, ValueProp.Move, enemy, null, null);
            Check(troop.CurrentHp == 2 && troop.Block == 0 && player.Creature.CurrentHp == 75 && player.Creature.Block == 1,
                "A direct hit after a redirected preview spends only the soldier's native block");
        }
        {
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            await PowerCmd.Apply<GeneralFatePower>(context, player.Creature, 50, player.Creature, null);
            player.Creature.SetCurrentHpInternal(5);
            var fate = player.Creature.GetPower<GeneralFatePower>()!;
            _ = CreatureCmd.GetDamageResultsPreview(state.RunState, state, player.Creature, 20, ValueProp.Move, enemy, null, DamagePreviewTiming.Immediate);
            _ = CreatureCmd.GetDamageResultsPreview(state.RunState, state, player.Creature, 20, ValueProp.Unpowered, enemy, null, DamagePreviewTiming.Poison);
            var pending = AccessTools.Field(typeof(GeneralFatePower), "_preventingHit");
            Check(player.Creature.CurrentHp == 5 && !fate.WasUsed && !(bool)pending.GetValue(fate)! && !player.Creature.HasPower<GeneralFateSpentPower>(),
                "Fatal preview neither heals nor consumes Fate");
            await CreatureCmd.Damage(context, player.Creature, 2, ValueProp.Move, enemy, null, null);
            Check(player.Creature.CurrentHp == 3 && player.Creature.HasPower<GeneralFatePower>(), "Nonfatal real hit after fatal preview remains nonfatal");
            await CreatureCmd.Damage(context, player.Creature, 20, ValueProp.Move, enemy, null, null);
            Check(player.Creature.CurrentHp == 37 && player.Creature.HasPower<GeneralFateSpentPower>(), "Real fatal hit consumes Fate once at exact 50 percent");
        }
        return count;
    }
}

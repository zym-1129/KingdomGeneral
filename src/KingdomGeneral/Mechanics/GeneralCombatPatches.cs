using System.Reflection;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Hooks;

namespace KingdomGeneral.Mechanics;

public static class GeneralCombatPatches
{
    public static void Register()
    {
        var harmony = new Harmony("KingdomGeneral.BasicTowers");
        harmony.CreateClassProcessor(typeof(GeneralUpgradePreview)).Patch();
        harmony.CreateClassProcessor(typeof(GeneralUpgradePreview.RefreshText)).Patch();
        harmony.CreateClassProcessor(typeof(GeneralUpgradePreview.FinalizeText)).Patch();
        harmony.CreateClassProcessor(typeof(ArtilleryPenetration)).Patch();
        harmony.CreateClassProcessor(typeof(SoldierIgnoresWeak)).Patch();
        harmony.CreateClassProcessor(typeof(GeneralSoldierDamagePatches)).Patch();
        harmony.CreateClassProcessor(typeof(SoldierPersonalHiveRecipient)).Patch();
        harmony.CreateClassProcessor(typeof(ConstructionChoiceText)).Patch();
        harmony.CreateClassProcessor(typeof(HeroPassiveStrength)).Patch();
        harmony.CreateClassProcessor(typeof(ArrowVulnerable)).Patch();
        harmony.CreateClassProcessor(typeof(AttributedPoison)).Patch();
        harmony.CreateClassProcessor(typeof(AttributedPoisonPreview)).Patch();
        GeneralHeroPortraits.Register(harmony);
        GeneralTowerIcons.Register(harmony);
        GeneralTechnologyPortraits.Register(harmony);
        GeneralSoldierPresentation.Register(harmony);
        GeneralCardHoverTips.Register(harmony);
        GeneralSoldierAnimations.Register(harmony);
        GeneralEventMonsterAnimations.Register(harmony);
        GeneralCharacterAnimations.Register(harmony);
        GeneralOverseerPresentation.Register(harmony);
    }
    [HarmonyPatch(typeof(PoisonPower), nameof(PoisonPower.CalculateTotalDamageNextTurn))]
    private static class AttributedPoisonPreview
    {
        private static bool Prefix(PoisonPower __instance, ref int __result)
        {
            var state = __instance.Owner.CombatState;
            if (__instance.Owner.Side != CombatSide.Enemy || __instance.Applier is not { } source
                || !source.HasPower<GeneralKnowledgePower>() || state is null || source.CombatState != state) return true;
            var count = Math.Min(__instance.Amount, 1 + state.GetOpponentsOf(__instance.Owner).Where(c => c.IsAlive)
                .Sum(c => c.GetPowerAmount<AccelerantPower>()));
            __result = 0;
            for (var i = 0; i < count; i++)
                __result += (int)Hook.ModifyDamage(state.RunState, state, __instance.Owner, source, __instance.Amount - i,
                    ValueProp.Unpowered | ValueProp.Unblockable, null, null, ModifyDamageHookType.All, CardPreviewMode.None, out _);
            return false;
        }
    }

    // Vanilla poison passes a null dealer. Replace only ticks with a friendly
    // Knowledge Scroll source, preserving vanilla poison stacks/trigger count.
    [HarmonyPatch(typeof(PoisonPower), nameof(PoisonPower.Trigger))]
    private static class AttributedPoison
    {
        private static bool Prefix(PoisonPower __instance, ref Task __result)
        {
            if (__instance.Owner.Side != CombatSide.Enemy || __instance.Applier is not { } source
                || !source.HasPower<GeneralKnowledgePower>() || source.CombatState != __instance.Owner.CombatState) return true;
            __result = Tick(__instance, source);
            return false;
        }
        private static async Task Tick(PoisonPower poison, Creature source)
        {
            var targets = poison.Owner.CombatState!.GetOpponentsOf(poison.Owner).Where(c => c.IsAlive);
            var count = Math.Min(poison.Amount, 1 + targets.Sum(c => c.GetPowerAmount<AccelerantPower>()));
            for (var i = 0; i < count && poison.Owner.IsAlive; i++)
            {
                await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), poison.Owner, poison.Amount,
                    ValueProp.Unpowered | ValueProp.Unblockable, source, null, null);
                if (poison.Owner.IsAlive) await PowerCmd.Decrement(poison);
            }
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.Description), MethodType.Getter)]
    private static class ConstructionChoiceText
    {
        private static bool Prefix(CardModel __instance, ref LocString __result)
        {
            if (__instance is not GeneralCard { ConstructionChoiceDescription: { } text }) return true;
            __result = new LocString("cards", ModelDb.Card<GeneralEstablishLine>().Id.Entry + ".choiceDescription");
            __result.Add("Text", text);
            return false;
        }
    }

    [HarmonyPatch]
    private static class ArtilleryPenetration
    {
        private static MethodBase TargetMethod() => AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.Damage),
            [typeof(PlayerChoiceContext), typeof(IEnumerable<DamageTargetData>), typeof(decimal), typeof(ValueProp),
                typeof(Creature), typeof(CardModel), typeof(CardPlay), typeof(ModifyDamageHookType)]);
        private static void Prefix(ref ValueProp props, Creature? dealer, CardModel? cardSource)
        {
            if (dealer?.GetPower<GeneralArtilleryTowerPower>()?.Affects(dealer, cardSource, props) == true
                || cardSource is GeneralHeroCard { Hero: GeneralHero.Veznan } && props.IsPoweredAttack())
                props |= ValueProp.Unblockable;
        }
    }

    [HarmonyPatch(typeof(PersonalHivePower), nameof(PersonalHivePower.AfterDamageReceived))]
    private static class SoldierPersonalHiveRecipient
    {
        private static void Prefix(ref Creature? dealer)
        {
            // Hive's native command expects dealer.Player. Normalize only this
            // method's recipient argument, leaving actual damage/Thorns ownership
            // untouched. Native stacks, blocked hits, cards and timing all remain.
            if (dealer?.Monster is GeneralSoldier && dealer.PetOwner is { } player)
                dealer = player.Creature;
        }
    }

    [HarmonyPatch(typeof(WeakPower), nameof(WeakPower.ModifyDamageMultiplicative))]
    private static class SoldierIgnoresWeak
    {
        private static bool Prefix(Creature? dealer, ValueProp props, ref decimal __result)
        {
            if (dealer?.Monster is not GeneralSoldier && (props & (ValueProp)(1 << 20)) == 0) return true;
            __result = 1m;
            return false;
        }
    }

    // Change only the native Vulnerable modifier input, keeping the real hit Unpowered.
    // Arrow actions remain tower damage: no card attack/proc/retaliation conversion.
    [HarmonyPatch(typeof(VulnerablePower), nameof(VulnerablePower.ModifyDamageMultiplicative))]
    private static class ArrowVulnerable
    {
        private static void Prefix(ref ValueProp props)
        { if (props.HasFlag(GeneralTowerDamage.FixedArrow) || props.HasFlag(GeneralTowerDamage.CannonAction)) props = (props & ~ValueProp.Unpowered) | ValueProp.Move; }
    }

    [HarmonyPatch(typeof(StrengthPower), nameof(StrengthPower.ModifyDamageAdditive))]
    private static class HeroPassiveStrength
    {
        private static bool Prefix(ValueProp props, ref decimal __result)
        {
            if ((props & (ValueProp)(1 << 20)) == 0) return true;
            __result = 0m;
            return false;
        }
    }
}

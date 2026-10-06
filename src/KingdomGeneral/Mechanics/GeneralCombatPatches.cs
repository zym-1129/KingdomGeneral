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

namespace KingdomGeneral.Mechanics;

public static class GeneralCombatPatches
{
    public static void Register()
    {
        var harmony = new Harmony("KingdomGeneral.BasicTowers");
        harmony.CreateClassProcessor(typeof(ArtilleryPenetration)).Patch();
        harmony.CreateClassProcessor(typeof(SoldierIgnoresWeak)).Patch();
        harmony.CreateClassProcessor(typeof(ConstructionChoiceText)).Patch();
        harmony.CreateClassProcessor(typeof(HeroPassiveStrength)).Patch();
        GeneralHeroPortraits.Register(harmony);
        GeneralSoldierPresentation.Register(harmony);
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
            [typeof(PlayerChoiceContext), typeof(IEnumerable<Creature>), typeof(decimal), typeof(ValueProp),
                typeof(Creature), typeof(CardModel), typeof(CardPlay)]);
        private static void Prefix(ref ValueProp props, Creature? dealer, CardModel? cardSource)
        {
            if (dealer?.GetPower<GeneralArtilleryTowerPower>()?.Affects(dealer, cardSource, props) == true
                || cardSource is GeneralHeroCard { Hero: GeneralHero.Veznan } && props.IsPoweredAttack())
                props |= ValueProp.Unblockable;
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

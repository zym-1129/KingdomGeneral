using System.Reflection;
using Godot;
using HarmonyLib;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class CrabFacingChecks
{
    public static async Task<int> Run()
    {
        var count = 0;
        void Check(bool value, string message)
        { if (!value) throw new InvalidOperationException("Crab facing: " + message); count++; }
        var context = new ThrowingPlayerChoiceContext();
        var (state, player, left) = SpellCombatChecks.MakeCombat();
        var right = SpellCombatChecks.AddEnemy(state);
        var previousNetId = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = player.NetId;
        await PowerCmd.Apply<BackAttackLeftPower>(context, left, 1, left, null);
        await PowerCmd.Apply<BackAttackRightPower>(context, right, 1, right, null);
        var surrounded = (await PowerCmd.Apply<SurroundedPower>(context, player.Creature, 1, right, null))!;
        var strike = state.CreateCard(ModelDb.Card<GeneralStrike>(), player);
        Check(surrounded.Facing == SurroundedPower.Direction.Right, "native initial facing is right");
        await surrounded.BeforeCardPlayed(new CardPlay { Card = strike, Player = player, Target = left,
            ResultPile = PileType.Discard, Resources = default, IsAutoPlay = false, PlayIndex = 0, PlayCount = 1 });
        Check(surrounded.Facing == SurroundedPower.Direction.Left, "native targeting changes facing before card play");
        Check(surrounded.ModifyDamageMultiplicative(player.Creature, 10, ValueProp.Move, right, null, null) == 1.5m,
            "opposite-side back attack keeps its original multiplier");
        await CreatureCmd.Damage(context, left, 1000, ValueProp.Unpowered, player.Creature, null, null);
        Check(left.IsDead && surrounded.Facing == SurroundedPower.Direction.Right,
            "real death hook automatically faces remaining right-side claw");
        Check(surrounded.ModifyDamageMultiplicative(player.Creature, 10, ValueProp.Move, right, null, null) == 1m,
            "remaining front-side attack loses back-attack multiplier");

        // No native Godot object construction in headless tests. Inspect the
        // actual built factory; the companion engine regression measures pixels.
        var generalFactory = AccessTools.Method(typeof(GeneralCharacterAnimations), "CreateVisuals");
        var il = PatchProcessor.GetOriginalInstructions(generalFactory).ToArray();
        var start = Array.FindIndex(il, i => i.operand is ConstructorInfo c && c.DeclaringType == typeof(AnimatedSprite2D));
        var setters = il.Skip(start).TakeWhile(i => i.operand is not MethodInfo m
            || m.DeclaringType != typeof(GeneralCharacterAnimations) || m.Name != "Add")
            .Select(i => i.operand).OfType<MethodInfo>().ToArray();
        Check(start >= 0 && setters.Any(m => m.Name == "set_Offset" && m.DeclaringType == typeof(AnimatedSprite2D)),
            "actual General sprite factory registers feet with draw Offset, not transform Position");
        Check(setters.All(m => m.Name != "set_Position" || m.DeclaringType != typeof(Node2D)),
            "General body origin remains the creature's ground position");
        setters = PatchProcessor.GetOriginalInstructions(AccessTools.Method(typeof(GeneralSoldierAnimations), "Sprite"))
            .Select(i => i.operand).OfType<MethodInfo>().ToArray();
        Check(setters.Any(m => m.Name == "set_Offset" && m.DeclaringType == typeof(AnimatedSprite2D))
            && setters.All(m => m.Name != "set_Position" || m.DeclaringType != typeof(Node2D)),
            "all eight soldiers and holy impact use the same stable draw-anchor factory");
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = previousNetId;
        SpellCombatChecks.SetTurnState(null);
        return count;
    }
}

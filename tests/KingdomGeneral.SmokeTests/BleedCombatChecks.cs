using KingdomGeneral.Cards.Models;
using KingdomGeneral.Powers;
using System.Reflection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.TestSupport;

internal static class BleedCombatChecks
{
    public static async Task<int> Run()
    {
        TestMode.IsOn = true; // Isolated process only; use the game's own command test mode.
        var cases = 0;
        var context = new ThrowingPlayerChoiceContext();
        var card = ModelDb.Card<GeneralSwordThrust>().ToMutable();
        Check(card.DynamicVars.Damage.BaseValue == 8 && card.DynamicVars["Bleed"].BaseValue == 3, "Base card values");
        card.UpgradeInternal();
        Check(card.DynamicVars.Damage.BaseValue == 11 && card.DynamicVars["Bleed"].BaseValue == 4, "Upgraded card values");
        // HoverTip construction loads textures through native Godot. Validate its
        // actual source text here; the rendered hover panel is checked in game.
        var description = ModelDb.Power<GeneralBleedPower>().SmartDescription.GetFormattedText();
        Check(description.Contains("流血层数不衰减") && description.Contains("12层流血"), "Bleed hover source text is localized");

        var target = MakeTarget();
        var bleed = await PowerCmd.Apply<GeneralBleedPower>(context, target, 3, null, null);
        var stacked = await PowerCmd.Apply<GeneralBleedPower>(context, target, 4, null, null);
        Check(bleed == stacked && bleed!.Amount == 7 && target.Powers.OfType<GeneralBleedPower>().Count() == 1, "Repeated application stacks one power");
        await Tick(target);
        Check(target.CurrentHp == 93 && bleed!.Amount == 7, "Persistent seven stacks deal seven HP loss");
        await Tick(target);
        Check(target.CurrentHp == 86 && bleed!.Amount == 7, "Second turn repeats without decay");
        Check(target.GetPowerAmount<VulnerablePower>() == 0, "Below twelve does not grant Vulnerable");

        var eleven = MakeTarget();
        await PowerCmd.Apply<GeneralBleedPower>(context, eleven, 11, null, null);
        await Tick(eleven);
        Check(eleven.CurrentHp == 89 && eleven.GetPowerAmount<VulnerablePower>() == 0, "Eleven stacks do not grant Vulnerable");

        var threshold = MakeTarget();
        threshold.GainBlockInternal(50);
        await PowerCmd.Apply<GeneralBleedPower>(context, threshold, 12, null, null);
        await PowerCmd.Apply<StrengthPower>(context, threshold, 20, null, null);
        await PowerCmd.Apply<WeakPower>(context, threshold, 5, null, null);
        await PowerCmd.Apply<VulnerablePower>(context, threshold, 3, null, null);
        await Tick(threshold);
        Check(threshold.CurrentHp == 88 && threshold.Block == 50, "Bleed bypasses block and ignores Strength/Weak/Vulnerable multipliers");
        Check(threshold.GetPowerAmount<VulnerablePower>() == 3, "Existing Vulnerable ticks then gains one; no skipped duration tick");

        var ten = MakeTarget();
        var tenBleed = (await PowerCmd.Apply<GeneralBleedPower>(context, ten, 12, null, null))!;
        await Tick(ten);
        Check(ten.CurrentHp == 88 && ten.GetPowerAmount<VulnerablePower>() == 1, "Exactly twelve grants next-turn Vulnerable");
        await Tick(ten);
        Check(ten.CurrentHp == 76 && ten.GetPowerAmount<VulnerablePower>() == 1, "Threshold triggers again next turn");
        await tenBleed.BeforeSideTurnEnd(context, CombatSide.Player, new[] { ten });
        await tenBleed.AfterSideTurnEndLate(context, CombatSide.Player, new[] { ten });
        Check(ten.CurrentHp == 76, "Wrong side does not tick");
        await tenBleed.BeforeSideTurnEnd(context, CombatSide.Enemy, Array.Empty<Creature>());
        await tenBleed.AfterSideTurnEndLate(context, CombatSide.Enemy, Array.Empty<Creature>());
        Check(ten.CurrentHp == 76, "Nonparticipant does not tick");

        var other = MakeTarget();
        await PowerCmd.Apply<GeneralBleedPower>(context, other, 4, null, null);
        await Tick(other);
        Check(other.CurrentHp == 96 && ten.CurrentHp == 76 && tenBleed.Amount == 12, "Targets and combats have independent stacks and state");

        var protectedTarget = MakeTarget();
        await PowerCmd.Apply<ArtifactPower>(context, protectedTarget, 1, null, null);
        await PowerCmd.Apply<GeneralBleedPower>(context, protectedTarget, 3, null, null);
        Check(protectedTarget.GetPower<GeneralBleedPower>() is null && protectedTarget.GetPowerAmount<ArtifactPower>() == 0,
            $"Vanilla Artifact blocks the Debuff (bleed={protectedTarget.GetPowerAmount<GeneralBleedPower>()}, artifact={protectedTarget.GetPowerAmount<ArtifactPower>()})");

        var dying = MakeTarget(5);
        await PowerCmd.Apply<GeneralBleedPower>(context, dying, 10, null, null);
        await Tick(dying);
        Check(dying.IsDead && dying.GetPower<VulnerablePower>() is null, "Lethal Bleed does not apply Vulnerable after death");
        typeof(CombatManager).GetField("_turnState", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(CombatManager.Instance, null);
        return cases;

        void Check(bool condition, string reason)
        {
            if (!condition) throw new InvalidOperationException(reason);
            cases++;
        }

        async Task Tick(Creature creature)
        {
            var power = creature.GetPower<GeneralBleedPower>()!;
            await power.BeforeSideTurnEnd(context, creature.Side, new[] { creature });
            // Invoke the real duration powers before the late phase, matching the
            // verified Hook.AfterSideTurnEnd dispatcher. This does not simulate UI.
            foreach (var duration in creature.Powers.ToArray())
                await duration.AfterSideTurnEnd(context, creature.Side, new[] { creature });
            await power.AfterSideTurnEndLate(context, creature.Side, new[] { creature });
        }
    }

    private static Creature MakeTarget(int hp = 100)
    {
        var state = new CombatState();
        var creature = state.CreateCreature(ModelDb.Monster<TwigSlimeS>().ToMutable(), CombatSide.Enemy, null);
        creature.SetMaxHpInternal(hp);
        creature.SetCurrentHpInternal(hp);
        state.AddCreature(creature);
        // Game hooks suppress all listeners outside an active/starting combat.
        // Populate only its test phase state, without starting a native turn loop.
        var turnType = typeof(CombatManager).Assembly.GetType("MegaCrit.Sts2.Core.Combat.CombatTurnState", true)!;
        var turn = Activator.CreateInstance(turnType, new object[] { state })!;
        typeof(CombatManager).GetField("_turnState", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(CombatManager.Instance, turn);
        return creature;
    }
}

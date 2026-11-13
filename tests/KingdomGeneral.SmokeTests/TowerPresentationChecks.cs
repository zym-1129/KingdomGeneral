using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Soldiers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;

internal static class TowerPresentationChecks
{
    private static bool _lastInteractable;

    public static async Task<int> Run()
    {
        var cases = 0;
        var (_, player, _) = SpellCombatChecks.MakeCombat();
        var soldier = await GeneralSoldierCmd.Summon(new ThrowingPlayerChoiceContext(), player, 1);
        var node = (NCreature)RuntimeHelpers.GetUninitializedObject(typeof(NCreature));
        typeof(NCreature).GetField("<Entity>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(node, soldier);
        var method = AccessTools.Method(typeof(NCreature), "SetIsInteractableInternal");
        var harmony = new Harmony("KingdomGeneral.HeadlessSoldierUiProbe");
        // Run real production prefixes; intercept only the Godot-native body.
        // Native UpdateInteractability hides remote pets through SetIsInteractableInternal.
        harmony.Patch(method, prefix: new HarmonyMethod(typeof(TowerPresentationChecks), nameof(CaptureInteraction)) { priority = Priority.Last });
        try
        {
            method.Invoke(node, [false, true]);
            Check(_lastInteractable, "Native pet setup must keep soldier HP and damage VFX enabled");
            Check(new GeneralSoldierAttackIntent((GeneralSoldier)soldier!.Monster!).GetIntentLabel(Array.Empty<MegaCrit.Sts2.Core.Entities.Creatures.Creature>(), soldier).GetFormattedText() == "1", "Native single attack format shows militia damage");
            soldier.LoseHpInternal(100, ValueProp.Unpowered);
            method.Invoke(node, [false, true]);
            Check(!_lastInteractable, "Dead soldiers retain native hiding behavior");
            typeof(NCreature).GetField("<Entity>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(node, player.Creature);
            method.Invoke(node, [false, true]);
            Check(!_lastInteractable, "Normal general/player interaction is unchanged");
        }
        finally { harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id); }
        for (var count = 1; count <= 3; count++)
        {
            var offsets = GeneralSoldierPresentation.FormationOffsets(242, Enumerable.Repeat(84.7f, count).ToArray());
            Check(offsets[0] == new Vector2(205, 20), "First slot never drifts with soldier count");
            Check(offsets.Select(offset => offset.X).Distinct().Count() == count
                && offsets.Zip(offsets.Skip(1), (a, b) => b.X - a.X).All(gap => gap >= 128), "Separate HP/attack labels have readable spacing");
            if (count > 1)
            {
                var prior = GeneralSoldierPresentation.FormationOffsets(242, Enumerable.Repeat(84.7f, count - 1).ToArray());
                Check(prior.SequenceEqual(offsets.Take(prior.Length)), "Appending a soldier does not stretch existing positions");
            }
        }
        Check(GeneralSoldierPresentation.FormationOffsets(242, Array.Empty<float>()).Length == 0, "Empty formation is valid");

        var context = new ThrowingPlayerChoiceContext();
        foreach (var level in new[] { 1, 2, 3 })
        {
            (_, player, _) = SpellCombatChecks.MakeCombat();
            for (var previous = 1; previous < level; previous++)
                foreach (var kind in Enum.GetValues<GeneralTowerKind>())
                    await GeneralTowerCmd.Build(context, player, kind, null);
            foreach (var choice in GeneralTowerCmd.Choices(player))
            {
                var text = choice.Card.GetDescriptionForPile(PileType.None);
                var expected = choice.Kind switch
                {
                    GeneralTowerKind.Archers => $"造成{new[] { 2, 3, 4 }[level - 1]}点伤害",
                    GeneralTowerKind.Mages => $"造成{new[] { 4, 6, 8 }[level - 1]}点伤害",
                    GeneralTowerKind.Artillery => $"伤害增加{level * 4}",
                    _ => new[] { "民兵（3生命／1攻击）", "步兵（4生命／2攻击）", "骑士（5生命／3攻击）" }[level - 1]
                };
                Check(text.Contains(expected) && !text.Contains("choiceDescription") && !text.Contains('{'),
                    $"Namespaced {choice.Kind} {level} selection has resolved Chinese description");
            }
            var entity = await GeneralSoldierCmd.Summon(context, player, level);
            var intent = new GeneralSoldierAttackIntent((GeneralSoldier)entity!.Monster!);
            Check(intent.GetIntentLabel(new[] { player.Creature }, entity).GetFormattedText() == $"{level}", "Each species uses native numeric intent format");
            Check(intent.GetAnimation(Array.Empty<MegaCrit.Sts2.Core.Entities.Creatures.Creature>(), entity) == "attack_1", "Native low-damage attack icon animation reused");
            var tip = (MegaCrit.Sts2.Core.Localization.LocString)typeof(GeneralSoldierAttackIntent)
                .GetMethod("GetIntentDescription", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(intent, new object[] { Array.Empty<MegaCrit.Sts2.Core.Entities.Creatures.Creature>(), entity })!;
            Check(tip.GetFormattedText().Contains($"造成{level}点基础伤害")
                && tip.GetFormattedText().Contains("你的回合结束"), "Namespaced intent hover describes allied end-turn attack");
            Check(entity.Monster!.NextMove.Intents.Count == 0, "Icon does not add an executable enemy-turn move");
        }
        return cases;

        void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("UI regression: " + message);
            cases++;
        }
    }

    private static bool CaptureInteraction(bool on) { _lastInteractable = on; return false; }
}

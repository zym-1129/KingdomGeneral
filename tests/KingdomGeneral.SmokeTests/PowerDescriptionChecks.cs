using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using BaseLib.Abstracts;
using HarmonyLib;
using KingdomGeneral.Powers;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

internal static class PowerDescriptionChecks
{
    public static async Task<int> Run()
    {
        var harmony = new Harmony("KingdomGeneral.HeadlessPowerDescriptions");
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon)),
            prefix: new HarmonyMethod(typeof(PowerDescriptionChecks), nameof(NoIcon)) { priority = Priority.First + 2 });
        var models = typeof(GeneralFatePower).Assembly.GetTypes().Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(PowerModel)))
            .Select(t => (PowerModel)typeof(ModelDb).GetMethods().Single(m => m.Name == "Power" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0).MakeGenericMethod(t).Invoke(null, null)!).ToArray();
        typeof(CustomPowerModel).Assembly.GetType("BaseLib.Patches.Localization.ModelLocPatch", true)!
            .GetMethod("AddModelLoc", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, [models.ToDictionary(p => p.Id, p => (AbstractModel)p)]);
        var context = new ThrowingPlayerChoiceContext();
        var rows = new List<object>(); var failures = new List<string>(); var checks = 0;
        void Check(bool ok, string message) { checks++; if (!ok) failures.Add(message); }
        static string Plain(string s) => Regex.Replace(s, @"\[[^\]]*\]", "");
        try
        {
            Check(models.Length == 47, "Exact current concrete Power catalog");
            foreach (var model in models)
            {
                var prototype = model.GetDumbHoverTip();
                Check(!string.IsNullOrWhiteSpace(prototype.Description) && !prototype.Description.Contains('{'), model.Id + " canonical description unresolved");
                foreach (var amount in model is GeneralFatePower ? new[] { 50, 70 }
                    : model is GeneralKnowledgePower ? new[] { 50, 100 } : new[] { 1, 3 })
                {
                    var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                    var target = model.Type == PowerType.Debuff ? enemy : player.Creature;
                    var power = model.ToMutable();
                    // Source attribution is exercised by combat fixtures. Null
                    // avoids asking the UI for a live multiplayer platform name.
                    await PowerCmd.Apply(context, power, target, amount, null, null);
                    power = target.Powers.Single(p => p.Id == model.Id);
                    var live = power.HoverTips.OfType<HoverTip>().Select(t => (HoverTip?)t).FirstOrDefault();
                    Check(!power.IsVisible || live is not null && !string.IsNullOrWhiteSpace(live.Value.Description)
                        && !live.Value.Description.Contains('{') && !live.Value.Description.Contains("GENERAL_"), model.Id + " live description unresolved");
                    var text = Plain(live?.Description ?? "");
                    var expected = power switch
                    {
                        GeneralFatePower or GeneralKnowledgePower => new[] { amount + "%" },
                        GeneralFineArmorPower or GeneralMoonBladePower => new[] { amount + "点" },
                        GeneralObsidianPower => new[] { (amount * 4) + "点" },
                        GeneralMagicPower => new[] { (amount * 8) + "点" },
                        GeneralBloodlettingPower => new[] { (amount * 2) + "层" },
                        GeneralEnchantedArmorPower or GeneralNextTurnBlockPower or GeneralTurnTowerDamagePower
                            or GeneralArchitectPower or GeneralBlackAegisPower => new[] { amount + "点" },
                        GeneralRestockPower => new[] { "减少" + amount },
                        GeneralUnitedFrontPower => new[] { amount + "次" },
                        GeneralBleedPower => new[] { "等同于流血层数", "至少有12层" },
                        GeneralBurnPower => new[] { "失去" + amount + "点生命" },
                        GeneralCursePower => new[] { "40%", "失去4点生命", amount + "回合" },
                        GeneralArcherTowerPower or GeneralMageTowerPower or GeneralArtilleryTowerPower => new[] { ((GeneralTowerPower)power).DisplayDamage + "点" },
                        _ => Array.Empty<string>()
                    };
                    foreach (var fragment in expected) Check(text.Contains(fragment), model.Id + " wrong live value: " + text + " expected " + fragment);
                    rows.Add(new { model = model.GetType().Name, amount = power.Amount, visible = power.IsVisible, canonical = Plain(prototype.Description), live = text });
                }
            }
            var (arrowState, arrowPlayer, arrowEnemy) = SpellCombatChecks.MakeCombat();
            for (var i = 0; i < 3; i++) await GeneralTowerCmd.Build(context, arrowPlayer, GeneralTowerKind.Archers, null);
            await PowerCmd.Apply<GeneralCursePower>(context, arrowEnemy, 1, arrowPlayer.Creature, null);
            var beforeArrow = arrowEnemy.CurrentHp;
            await arrowPlayer.Creature.GetPower<GeneralArcherTowerPower>()!.Act(context);
            var (troopState, troopPlayer, troopEnemy) = SpellCombatChecks.MakeCombat();
            await PowerCmd.Apply<GeneralArchitectPower>(context, troopPlayer.Creature, 2, troopPlayer.Creature, null);
            var soldier = await GeneralSoldierCmd.Summon(context, troopPlayer, 1);
            var beforeSoldier = troopEnemy.CurrentHp;
            await GeneralSoldierCmd.Attack(context, soldier!, troopEnemy);
            var scopeReview = new {
                curseArrow = new { currentDamage = beforeArrow - arrowEnemy.CurrentHp, literalDescriptionDamage = 5, decision = "user-approved-fixed" },
                architectSoldier = new { currentDamage = beforeSoldier - troopEnemy.CurrentHp, literalDescriptionDamage = 3, decision = "user-approved-fixed" }
            };
            File.WriteAllText(".work/power-description-audit.json", JsonSerializer.Serialize(new { models = models.Length, checks, failures, rows, scopeReview }, new JsonSerializerOptions { WriteIndented = true }));
            if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n", failures));
            return checks;
        }
        finally { harmony.UnpatchAll(harmony.Id); }
    }
    private static bool NoIcon(ref Godot.Texture2D? __result) { __result = null; return false; }
}

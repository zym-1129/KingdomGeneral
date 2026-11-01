using System.Runtime.CompilerServices;
using System.Text.Json;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.CardPools;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Powers;

internal static class GeneralHoverTipChecks
{
    public static void SetupCaches()
    {
        foreach (var helper in new[] { typeof(GeneralHeroPortraits), typeof(GeneralTowerSkillPortraits),
            typeof(GeneralHeroSpellPortraits), typeof(GeneralTechnologyPortraits), typeof(GeneralTowerIcons) })
        {
            var cache = (System.Collections.IDictionary)AccessTools.Field(helper, "Textures").GetValue(null)!;
            var category = helper.Name.Replace("General", "");
            if (helper == typeof(GeneralTowerIcons)) category = "TowerPowerIcons";
            foreach (var resource in helper.Assembly.GetManifestResourceNames().Where(n => n.StartsWith("KingdomGeneral.Assets." + category + ".") && n.EndsWith(".png")))
            {
                var key = resource.Split('.')[3];
                object identity = helper == typeof(GeneralHeroPortraits) ? Enum.Parse<GeneralHero>(key) : key;
                if (cache.Contains(identity)) continue;
                var image = (Godot.ImageTexture)RuntimeHelpers.GetUninitializedObject(typeof(Godot.ImageTexture));
                GC.SuppressFinalize(image); cache[identity] = image;
            }
        }
    }
    public static async Task<int> Run()
    {
        SetupCaches();
        var harmony = new Harmony("KingdomGeneral.HeadlessHoverTips");
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), "Icon"),
            prefix: new HarmonyMethod(typeof(GeneralHoverTipChecks), nameof(NoNativeIcon)) { priority = Priority.Last });
        harmony.Patch(AccessTools.PropertyGetter(typeof(EnchantmentModel), "Icon"),
            prefix: new HarmonyMethod(typeof(GeneralHoverTipChecks), nameof(NoNativeIcon)));
        var count = 0;
        void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException("Hover regression: " + reason); count++; }
        try
        {
            var cards = ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralCard>().ToArray();
            // Independently reviewed effect list: ignores-block cards are deliberately absent.
            var blockCards = new HashSet<string> { "GENERAL_DEFEND", "GENERAL_ESTABLISH_LINE", "GENERAL_GERALD",
                "GENERAL_ALRIC", "GENERAL_BUILD_BARRACKS", "GENERAL_FIELD_SUPPLIES", "GENERAL_HOLD_THE_LINE",
                "GENERAL_REINFORCEMENTS", "GENERAL_ELORA", "GENERAL_SUPPLY_LINE", "GENERAL_TACTICAL_RETREAT",
                "GENERAL_HOLY_AEGIS", "GENERAL_GARRISON", "GENERAL_SHIELDWALL_DRILLS", "GENERAL_NYRU",
                "GENERAL_FOR_THE_KINGDOM", "GENERAL_KINGDOM_BANNER", "GENERAL_COVER_ROTATION",
                "GENERAL_KINGDOM_ATLAS", "GENERAL_DIANYUN", "GENERAL_DENAS" };
            var blockId = HoverTipFactory.Static(StaticHoverTip.Block).Id;
            var report = new List<object>();
            foreach (var canonical in cards)
            foreach (var upgraded in new[] { false, true })
            {
                var card = (GeneralCard)canonical.ToMutable();
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                var tips = card.HoverTips.ToArray();
                var textTips = tips.OfType<HoverTip>().ToArray();
                Check(tips.Any(t => t.Id == blockId) == blockCards.Contains(card.DesignId), card.Title + " block hint matches actual effect");
                Check(tips.Select(t => t.Id).Distinct().Count() == tips.Length, card.Title + " no duplicate IDs");
                Check(textTips.All(t => !string.IsNullOrWhiteSpace(t.Title) && !string.IsNullOrWhiteSpace(t.Description)
                    && !t.Description.Contains('{') && !t.Description.Contains("GENERAL_")), card.Title + " fully localized hints");
                foreach (var keyword in card.Keywords)
                    Check(tips.Any(t => t.Id == HoverTipFactory.FromKeyword(keyword).Id), card.Title + " preserves keyword " + keyword);
                var body = card.GetDescriptionForPile(MegaCrit.Sts2.Core.Entities.Cards.PileType.None);
                foreach (var term in new[] { "力量", "敏捷", "活力", "易伤", "虚弱", "中毒", "流血", "灼伤", "诅咒", "击晕" })
                    if (body.Contains(term)) Check(textTips.Any(t => t.Title == term), card.Title + " explains " + term);
                if (card is GeneralHeroCard hero)
                    Check(tips.Any(t => t.Id == GeneralHeroCmd.Prototype(hero.Hero).Id.ToString()), card.Title + " preserves named hero hint");
                report.Add(new { id = card.DesignId, upgraded, block = tips.Any(t => t.Id == blockId),
                    tips = textTips.Select(t => new { t.Title, t.Description }).ToArray() });
            }
            GeneralCard Card(string id, bool up = false)
            {
                var c = (GeneralCard)cards.Single(c => c.DesignId == id).ToMutable();
                if (up) { c.UpgradeInternal(); c.FinalizeUpgradeInternal(); } return c;
            }
            bool Has(string id, string title, bool up = false) => Card(id, up).HoverTips.OfType<HoverTip>().Any(t => t.Title == title);
            foreach (var (id, name) in new[] { ("GENERAL_ALRIC", "沙漠勇士"), ("GENERAL_DENAS", "骑士"),
                ("GENERAL_HOLY_ORDER", "圣骑士"), ("GENERAL_BARBARIAN_HALL", "蛮族"),
                ("GENERAL_BLADE_SINGERS_HALL", "咏剑士"), ("GENERAL_SPECTERS_MAUSOLEUM", "守墓石像鬼"),
                ("GENERAL_REINFORCEMENTS", "民兵"), ("GENERAL_BUILD_BARRACKS", "步兵") })
                foreach (var up in new[] { false, true }) Check(Has(id, name, up), id + " explains " + name);
            Check(Has("GENERAL_REBUILD_LINE", "民兵") && !Has("GENERAL_REBUILD_LINE", "步兵"), "6元3士兵 base only militia");
            Check(Has("GENERAL_REBUILD_LINE", "步兵", true) && !Has("GENERAL_REBUILD_LINE", "民兵", true), "6元3士兵 upgrade only footman");
            Check(!Has("GENERAL_HOLY_ORDER", "骑士"), "paladin is not also knight");
            var vanilla = ModelDb.Card<DefendIronclad>().ToMutable();
            Check(vanilla.HoverTips.Any(t => t.Id == blockId), "vanilla defend keeps block");
            Check(!ModelDb.Card<StrikeIronclad>().ToMutable().HoverTips.Any(t => t.Id == blockId), "vanilla strike unchanged");
            var enchanted = Card("GENERAL_FOREST_AMBUSH");
            var gainsBlockBefore = enchanted.GainsBlock;
            enchanted.EnchantInternal(ModelDb.Enchantment<MegaCrit.Sts2.Core.Models.Enchantments.Instinct>().ToMutable(), 1);
            Check(!enchanted.HoverTips.Any(t => t.Id == blockId), "unrelated enchantment does not restore spurious Block");
            Check(enchanted.GainsBlock == gainsBlockBefore, "display filter leaves gameplay GainsBlock unchanged");
            var context = new ThrowingPlayerChoiceContext();
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                foreach (var expected in new[] { "民兵", "步兵", "骑士" })
                {
                    var choice = GeneralTowerCmd.Choices(player).Single(c => c.Kind == GeneralTowerKind.Barracks).Card;
                    var names = choice.HoverTips.OfType<HoverTip>().Where(t => new[] { "民兵", "步兵", "骑士" }.Contains(t.Title)).Select(t => t.Title);
                    Check(names.SequenceEqual(new[] { expected }), "construction preview only explains resulting species " + expected);
                    await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Barracks, null);
                }
            }
            foreach (var prototype in GeneralSoldierHoverTips.Species)
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                var soldier = prototype switch
                {
                    GeneralMilitia => await GeneralSoldierCmd.Summon(context, player, 1),
                    GeneralFootman => await GeneralSoldierCmd.Summon(context, player, 2),
                    GeneralKnight => await GeneralSoldierCmd.Summon(context, player, 3),
                    GeneralDesertWarrior => await GeneralSoldierCmd.SummonDesertWarrior(context, player),
                    GeneralGargoyle => await GeneralSoldierCmd.SummonGargoyle(context, player),
                    _ => await SummonBranch(prototype, player, context)
                };
                Check(soldier!.HoverTips.OfType<HoverTip>().Any(t => t.Title == GeneralSoldierHoverTips.Name(prototype)), "live soldier shows species " + prototype.GetType().Name);
                await PowerCmd.Apply<StrengthPower>(context, soldier, 2, null, null);
                Check(soldier.HoverTips.OfType<HoverTip>().Any(t => t.Title == "力量"), "live soldier retains native powers");
                soldier.SetCurrentHpInternal(1);
                Check(soldier.HoverTips.OfType<HoverTip>().Any(t => t.Description.StartsWith("生命1/")), "live health is not cached");
                Check(!enemy.HoverTips.OfType<HoverTip>().Any(t => t.Title == GeneralSoldierHoverTips.Name(prototype)), "enemy tooltip isolation");
            }
            Directory.CreateDirectory(".work");
            File.WriteAllText(".work/card-hover-runtime-0172.json", JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            return count;
        }
        finally { harmony.UnpatchAll(harmony.Id); SpellCombatChecks.SetTurnState(null); }
    }
    private static async Task<MegaCrit.Sts2.Core.Entities.Creatures.Creature?> SummonBranch(GeneralSoldier prototype,
        MegaCrit.Sts2.Core.Entities.Players.Player player, PlayerChoiceContext context)
    {
        var branch = prototype is GeneralPaladin ? GeneralTowerBranch.HolyOrder : prototype is GeneralBarbarian
            ? GeneralTowerBranch.Barbarians : GeneralTowerBranch.BladeSingers;
        await GeneralTowerCmd.SelectBranch(context, player, branch, null);
        while (GeneralTowerCmd.Get(player, GeneralTowerKind.Barracks)!.Level < 4)
            await GeneralTowerCmd.Build(context, player, GeneralTowerKind.Barracks, null);
        return GeneralSoldierCmd.Active(player).Last();
    }
    private static bool NoNativeIcon(ref Godot.Texture2D? __result) { __result = null; return false; }
}

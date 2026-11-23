using System.Text.Json;
using System.Reflection;
using KingdomGeneral.Cards.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using System.Text.RegularExpressions;
using KingdomGeneral.Cards;
using KingdomGeneral.CardPools;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

internal static class CardPresentationChecks
{
    static string Plain(string text) => Regex.Replace(text, @"\[[^\]]*\]|<[^>]*>", "");
    public static async Task<int> Run()
    {
        var context = new ThrowingPlayerChoiceContext();
        var failures = new List<string>();
        var report = new List<object>();
        var count = 0;
        using var doc = JsonDocument.Parse(typeof(GeneralCard).Assembly.GetManifestResourceStream("KingdomGeneral.Localization.zhs.cards.json")!);
        var catalog = doc.RootElement.EnumerateArray().ToDictionary(c => c.GetProperty("id").GetString()!, c => c.Clone());
        foreach (var canonical in ModelDb.CardPool<GeneralCardPool>().AllCards.Cast<GeneralCard>())
        {
            // Follow NCard.UpdateVisuals: update every dynamic preview before formatting.
            var (state, player, enemy) = SpellCombatChecks.MakeCombat();
            var card = (GeneralCard)state.CreateCard(canonical, player);
            player.PlayerCombatState!.Hand.AddInternal(card);
            card.UpgradeInternal();
            card.UpgradePreviewType = CardUpgradePreviewType.Combat;
            card.DynamicVars.ClearPreview();
            card.UpdateDynamicVarPreview(CardPreviewMode.Upgrade, enemy, card.DynamicVars);
            var text = card.GetDescriptionForUpgradePreview();
            var green = Regex.Matches(text, @"\[green\](.*?)\[/green\]", RegexOptions.Singleline).Select(m => Plain(m.Groups[1].Value)).ToArray();
            var def = catalog[card.DesignId];
            string[] Numbers(string key) => Regex.Matches(Plain(def.GetProperty(key).GetString()!), @"\d+").Select(m => m.Value).ToArray();
            var expected = Numbers("baseText").Zip(Numbers("upgradedText")).Where(p => p.First != p.Second).Select(p => p.Second).ToArray();
            if (card.DesignId == "GENERAL_STRIKE") expected = ["9"];
            if (card.DesignId == "GENERAL_DEFEND") expected = ["8"];
            if (card.DesignId == "GENERAL_SWORD_THRUST") expected = ["11", "4"];
            if (card.DesignId == "GENERAL_RAIN_OF_FIRE") expected = ["20", "6"];
            if (card.DesignId == "GENERAL_ANOTHER_WAVE") expected = ["res://KingdomGeneral/ui/Inline.png"];
            if (card.DesignId == "GENERAL_REBUILD_LINE") expected = ["步"];
            if (card.DesignId == "GENERAL_QUICK_CAST") expected = ["\n抽1张牌。"];
            if (!green.SequenceEqual(expected)) failures.Add(card.DesignId + " upgrade: " + text);
            // NCard also performs a normal refresh (e.g. hover/focus after the
            // upgrade toggle). Dynamic flags survive; static show branches used
            // to lose their green color on this path.
            var refresh = card.GetDescriptionForPile(PileType.None);
            var refreshGreen = Regex.Matches(refresh, @"\[green\](.*?)\[/green\]", RegexOptions.Singleline).Select(m => Plain(m.Groups[1].Value)).ToArray();
            if (!refreshGreen.SequenceEqual(expected)) failures.Add(card.DesignId + " library normal refresh: " + refresh);
            count++;
            card.FinalizeUpgradeInternal();
            // NInspectCardScreen clones an already upgraded input without upgrading it again.
            var inspected = (GeneralCard)card.MutableClone();
            inspected.UpgradePreviewType = CardUpgradePreviewType.Deck;
            inspected.DynamicVars.ClearPreview();
            inspected.UpdateDynamicVarPreview(CardPreviewMode.Upgrade, null, inspected.DynamicVars);
            var library = inspected.GetDescriptionForUpgradePreview();
            var libraryGreen = Regex.Matches(library, @"\[green\](.*?)\[/green\]", RegexOptions.Singleline).Select(m => Plain(m.Groups[1].Value)).ToArray();
            if (!libraryGreen.SequenceEqual(expected)) failures.Add(card.DesignId + " finalized inspect upgrade: " + library);
            if (inspected.DynamicVars.Values.Any(v => v.WasJustUpgraded)) failures.Add(card.DesignId + " preview leaked upgrade flags");
            report.Add(new { id = card.DesignId, upgrade = text, green, expected, library, libraryGreen, refresh, refreshGreen }); count += 3;
            // Inspect both actual levels in combat, including every directly gained Block
            // and directly inflicted damage. Passive/tower/soldier text is deliberately excluded.
            foreach (var scenario in Enumerable.Range(0, 5))
            foreach (var upgraded in new[] { false, true })
            {
                (state, player, enemy) = SpellCombatChecks.MakeCombat();
                card = (GeneralCard)state.CreateCard(canonical, player);
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                player.PlayerCombatState!.Hand.AddInternal(card);
                var stat = scenario == 2 ? -2 : scenario is 1 or 3 ? 2 : 0;
                if (stat != 0) {
                    await PowerCmd.Apply<StrengthPower>(context, player.Creature, stat, null, null);
                    await PowerCmd.Apply<DexterityPower>(context, player.Creature, stat, null, null);
                }
                if (scenario == 3) {
                    await PowerCmd.Apply<WeakPower>(context, player.Creature, 2, null, null);
                    await PowerCmd.Apply<FrailPower>(context, player.Creature, 2, null, null);
                }
                if (scenario == 4 && card.Type == CardType.Attack)
                    CardCmd.Enchant((Instinct)ModelDb.Enchantment<Instinct>().MutableClone(), card, 1);
                if (scenario == 4 && card.Type == CardType.Skill && card.DynamicVars.TryGetValue("Block", out var bv) && bv.BaseValue > 0)
                    CardCmd.Enchant((Nimble)ModelDb.Enchantment<Nimble>().MutableClone(), card, 2);
                card.DynamicVars.ClearPreview();
                card.UpdateDynamicVarPreview(CardPreviewMode.Normal, enemy, card.DynamicVars);
                var shown = Plain(card.GetDescriptionForPile(PileType.Hand, enemy));
                if (card.DynamicVars.TryGetValue("Damage", out var damage) && damage.BaseValue > 0)
                {
                    var match = Regex.Match(shown, @"造成(\d+)点伤害");
                    if (!match.Success || int.Parse(match.Groups[1].Value) != (int)Math.Max(0, (damage.BaseValue * (scenario == 4 && card.Type == CardType.Attack ? 2 : 1) + stat) * (scenario == 3 ? 0.75m : 1)))
                        failures.Add(card.DesignId + " Strength: " + shown);
                    count++;
                }
                if (card.DesignId != "GENERAL_COVER_ROTATION" && card.DynamicVars.TryGetValue("Block", out var block) && block.BaseValue > 0)
                {
                    var match = Regex.Match(shown, @"获得(\d+)点格挡");
                    if (!match.Success || int.Parse(match.Groups[1].Value) != (int)Math.Max(0, (block.BaseValue + stat + (scenario == 4 && card.Enchantment is Nimble ? 2 : 0)) * (scenario == 3 ? 0.75m : 1)))
                        failures.Add(card.DesignId + " Dexterity: " + shown);
                    count++;
                }
            }
        }
        foreach (var upgraded in new[] { false, true })
        {
            var (state, player, _) = SpellCombatChecks.MakeCombat();
            var ally = SpellCombatChecks.MakePlayer(2); state.AddPlayer(ally); ally.ResetCombatState();
            await PowerCmd.Apply<DexterityPower>(context, player.Creature, 2, null, null);
            await PowerCmd.Apply<DexterityPower>(context, ally.Creature, 5, null, null);
            var card = state.CreateCard(ModelDb.Card<GeneralCoverRotation>(), player);
            if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
            player.PlayerCombatState!.Hand.AddInternal(card);
            card.DynamicVars.ClearPreview();
            card.UpdateDynamicVarPreview(CardPreviewMode.Normal, ally.Creature, card.DynamicVars);
            var shown = Plain(card.GetDescriptionForPile(PileType.Hand, ally.Creature));
            // Native Dexterity for card block belongs to the card owner, including ally-targeted block.
            var expected = (upgraded ? 16 : 12) + 2;
            if (!shown.Contains("给予另一名玩家" + expected + "点格挡")) failures.Add("Caster Dexterity in ally preview expected " + expected + ": " + shown);
            player.PlayerCombatState.Hand.RemoveInternal(card); player.PlayerCombatState.PlayPile.AddInternal(card);
            var play = new CardPlay { Card = card, Player = player, Target = ally.Creature, Resources = default, PlayCount = 1, PlayIndex = 0, ResultPile = PileType.Discard, IsAutoPlay = false };
            await (Task)typeof(GeneralMultiplayerCard).GetMethod("OnPlay", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(card, [context, play])!;
            if (ally.Creature.Block != expected) failures.Add("Ally actual block expected " + expected);
            count += 2;
        }
        File.WriteAllText(".work/card-presentation-audit.json", JsonSerializer.Serialize(new { count, failures, report }, new JsonSerializerOptions { WriteIndented = true }));
        if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n", failures));
        return count;
    }
}

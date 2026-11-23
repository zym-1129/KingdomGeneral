using System.Reflection;
using System.Text.RegularExpressions;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;

internal static class DefensiveStanceChecks
{
    public static async Task<int> Run()
    {
        var checks = 0;
        var context = new ThrowingPlayerChoiceContext();
        foreach (var upgraded in new[] { false, true })
        foreach (var scenario in Enumerable.Range(0, 4))
        foreach (var soldiers in Enumerable.Range(0, 4))
        {
            var (state, player, _) = SpellCombatChecks.MakeCombat();
            for (var i = 0; i < soldiers; i++) await GeneralSoldierCmd.Summon(context, player, 1);
            var card = state.CreateCard(ModelDb.Card<GeneralHoldTheLine>(), player);
            if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
            if (scenario > 0) CardCmd.Enchant((Nimble)ModelDb.Enchantment<Nimble>().MutableClone(), card, 2);
            if (scenario > 1) await PowerCmd.Apply<DexterityPower>(context, player.Creature, 2, null, null);
            if (scenario > 2) await PowerCmd.Apply<FrailPower>(context, player.Creature, 2, null, null);
            player.PlayerCombatState!.Hand.AddInternal(card);
            card.UpdateDynamicVarPreview(CardPreviewMode.Normal, null, card.DynamicVars);
            var text = Regex.Replace(card.GetDescriptionForPile(PileType.Hand), "<[^>]*>|\\[[^\\]]*\\]", "");
            var grants = Regex.Matches(text, @"获得(\d+)点格挡").Select(m => int.Parse(m.Groups[1].Value)).ToArray();
            var expected = scenario switch { 0 => 3, 1 => 5, 2 => 7, _ => 5 };
            if (grants.Length != 2 || grants.Any(n => n != expected))
                throw new InvalidOperationException($"Defensive Stance preview: upgrade={upgraded}, scenario={scenario}, troops={soldiers}, expected both {expected}: {text}");
            checks++;
            player.PlayerCombatState.Hand.RemoveInternal(card);
            player.PlayerCombatState.PlayPile.AddInternal(card);
            var play = new CardPlay { Card = card, Player = player, Target = null, Resources = default,
                PlayCount = 1, PlayIndex = 0, ResultPile = PileType.Discard, IsAutoPlay = false };
            await (Task)card.GetType().GetMethod("OnPlay", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(card, [context, play])!;
            if (player.Creature.Block != expected * (1 + soldiers))
                throw new InvalidOperationException("Defensive Stance grants must match each displayed block value");
            checks++;
        }
        return checks;
    }
}

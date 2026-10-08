using BaseLib.Abstracts;
using KingdomGeneral.Cards;
using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;

namespace KingdomGeneral.Powers;

public sealed class GeneralCooldownPower : CustomPowerModel
{
    public static async Task Synchronize(PlayerChoiceContext context, Player player)
    {
        var power = player.Creature.GetPower<GeneralCooldownPower>();
        var count = GeneralCooldownPile.For(player)?.Cards.Count ?? 0;
        if (power is null) return;
        if (count == 0) await PowerCmd.Remove(power);
        else if (power.Amount != count) await PowerCmd.ModifyAmount(context, power, count - power.Amount, null, null);
    }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", "Cooldown");
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/loop_power.tres";
    public override string CustomBigIconPath => "res://images/powers/loop_power.png";
    public override LocString Description
    {
        get
        {
            var description = base.Description;
            var cards = IsMutable && Owner.Player is { } player ? GeneralCooldownPile.For(player)?.Cards : null;
            description.Add("Cards", cards is null ? "" : string.Join("\n", cards.OfType<GeneralSpellCard>()
                .Select(card => $"{card.Title}：{card.RemainingCooldown}")));
            return description;
        }
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState state)
    {
        if (Owner.Player != player || Owner.CombatState != state || !Owner.IsAlive) return;
        var pile = GeneralCooldownPile.For(player);
        if (pile is null) return;
        foreach (var card in pile.Cards.OfType<GeneralSpellCard>().ToArray())
        {
            card.RemainingCooldown = Math.Max(0, card.RemainingCooldown - 1);
            if (card.RemainingCooldown == 0)
                await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Random);
        }
        var count = pile.Cards.Count;
        if (count == 0) await PowerCmd.Remove(this);
        else if (count != Amount) await PowerCmd.ModifyAmount(context, this, count - Amount, null, null);
    }
}

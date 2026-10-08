using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace KingdomGeneral.Cards;

public abstract class GeneralSpellCard(string id) : GeneralCard(id)
{
    public abstract int CooldownTurns { get; }
    protected abstract CardKeyword CooldownKeyword { get; }
    public int RemainingCooldown { get; internal set; }
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        CooldownTurns > 0 ? [..base.CanonicalKeywords, GeneralSpellKeywords.Spell, CooldownKeyword] : base.CanonicalKeywords;

    protected override CardLocation GetResultLocationForCardPlay()
    {
        var original = base.GetResultLocationForCardPlay();
        return CooldownTurns > 0 && original.pileType == PileType.Discard
            ? new CardLocation(Owner, GeneralCooldownPile.Cooldown, CardPilePosition.Bottom)
            : original;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (CooldownTurns <= 0 || play.Card != this || play.PlayIndex != play.PlayCount - 1
            || play.ResultPile != GeneralCooldownPile.Cooldown || RemainingCooldown > 0) return;
        RemainingCooldown = Owner.GetRelic<GeneralAnurianCrystal>()?.ReduceCooldown(this, CooldownTurns) ?? CooldownTurns;
        await PowerCmd.Apply<GeneralCooldownPower>(context, Owner.Creature, 1m, Owner.Creature, this);
    }
}

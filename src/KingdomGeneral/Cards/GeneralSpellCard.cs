using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace KingdomGeneral.Cards;

public abstract class GeneralSpellCard(string id) : GeneralCard(id)
{
    private int _combatCooldownReduction;
    public abstract int CooldownTurns { get; }
    public int EffectiveCooldownTurns => CooldownTurns > 0 ? Math.Max(1, CooldownTurns - _combatCooldownReduction) : 0;
    protected abstract CardKeyword CooldownKeyword { get; }
    public int RemainingCooldown { get; internal set; }
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        CooldownTurns > 0 ? [..base.CanonicalKeywords, GeneralSpellKeywords.Spell, CooldownKeyword] : base.CanonicalKeywords;

    public void ReduceCooldownThisCombat(int amount)
    {
        AssertMutable();
        if (CombatState is null || CooldownTurns <= 0 || amount <= 0) return;
        _combatCooldownReduction = Math.Min(CooldownTurns - 1, _combatCooldownReduction + amount);
        foreach (var keyword in new[] { GeneralSpellKeywords.Cooldown1, GeneralSpellKeywords.Cooldown2,
                     GeneralSpellKeywords.Cooldown3, GeneralSpellKeywords.Cooldown4 }) RemoveKeyword(keyword);
        AddKeyword(EffectiveCooldownTurns switch
        {
            1 => GeneralSpellKeywords.Cooldown1, 2 => GeneralSpellKeywords.Cooldown2,
            3 => GeneralSpellKeywords.Cooldown3, _ => GeneralSpellKeywords.Cooldown4
        });
    }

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
        var turns = EffectiveCooldownTurns;
        RemainingCooldown = Owner.GetRelic<GeneralAnurianCrystal>()?.ReduceCooldown(this, turns) ?? turns;
        await PowerCmd.Apply<GeneralCooldownPower>(context, Owner.Creature, 1m, Owner.Creature, this);
    }
}

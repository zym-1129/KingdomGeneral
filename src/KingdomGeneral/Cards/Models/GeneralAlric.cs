using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralAlric : GeneralHeroCard
{
    public GeneralAlric() : base("GENERAL_ALRIC") { }
    public override GeneralHero Hero => GeneralHero.Alric;
}

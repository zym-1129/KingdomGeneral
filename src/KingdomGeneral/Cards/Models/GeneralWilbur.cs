using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralWilbur : GeneralHeroCard
{
    public GeneralWilbur() : base("GENERAL_WILBUR") { }
    public override GeneralHero Hero => GeneralHero.Wilbur;
}

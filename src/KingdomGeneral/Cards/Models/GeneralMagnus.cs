using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralMagnus : GeneralHeroCard
{
    public GeneralMagnus() : base("GENERAL_MAGNUS") { }
    public override GeneralHero Hero => GeneralHero.Magnus;
}

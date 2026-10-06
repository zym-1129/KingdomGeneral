using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralAsra : GeneralHeroCard
{
    public GeneralAsra() : base("GENERAL_ASRA") { }
    public override GeneralHero Hero => GeneralHero.Asra;
}

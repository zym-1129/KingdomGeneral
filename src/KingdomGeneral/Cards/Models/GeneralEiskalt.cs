using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralEiskalt : GeneralHeroCard
{
    public GeneralEiskalt() : base("GENERAL_EISKALT") { }
    public override GeneralHero Hero => GeneralHero.Eiskalt;
}

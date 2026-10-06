using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralNivus : GeneralHeroCard
{
    public GeneralNivus() : base("GENERAL_NIVUS") { }
    public override GeneralHero Hero => GeneralHero.Nivus;
}

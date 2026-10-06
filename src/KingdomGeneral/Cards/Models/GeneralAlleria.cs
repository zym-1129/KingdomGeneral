using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralAlleria : GeneralHeroCard
{
    public GeneralAlleria() : base("GENERAL_ALLERIA") { }
    public override GeneralHero Hero => GeneralHero.Alleria;
}

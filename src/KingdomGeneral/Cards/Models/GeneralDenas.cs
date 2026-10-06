using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralDenas : GeneralHeroCard
{
    public GeneralDenas() : base("GENERAL_DENAS") { }
    public override GeneralHero Hero => GeneralHero.Denas;
}

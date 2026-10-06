using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralAshbite : GeneralHeroCard
{
    public GeneralAshbite() : base("GENERAL_ASHBITE") { }
    public override GeneralHero Hero => GeneralHero.Ashbite;
}

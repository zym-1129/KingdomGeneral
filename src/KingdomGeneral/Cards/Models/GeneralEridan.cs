using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralEridan : GeneralHeroCard
{
    public GeneralEridan() : base("GENERAL_ERIDAN") { }
    public override GeneralHero Hero => GeneralHero.Eridan;
}

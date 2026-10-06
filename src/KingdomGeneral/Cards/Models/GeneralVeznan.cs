using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralVeznan : GeneralHeroCard
{
    public GeneralVeznan() : base("GENERAL_VEZNAN") { }
    public override GeneralHero Hero => GeneralHero.Veznan;
}

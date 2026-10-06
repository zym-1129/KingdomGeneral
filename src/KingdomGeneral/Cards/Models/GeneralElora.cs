using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralElora : GeneralHeroCard
{
    public GeneralElora() : base("GENERAL_ELORA") { }
    public override GeneralHero Hero => GeneralHero.Elora;
}

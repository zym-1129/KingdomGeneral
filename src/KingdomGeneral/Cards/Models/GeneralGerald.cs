using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralGerald : GeneralHeroCard
{
    public GeneralGerald() : base("GENERAL_GERALD") { }
    public override GeneralHero Hero => GeneralHero.Gerald;
}

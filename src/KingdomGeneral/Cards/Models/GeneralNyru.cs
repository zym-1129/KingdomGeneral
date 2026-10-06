using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralNyru : GeneralHeroCard
{
    public GeneralNyru() : base("GENERAL_NYRU") { }
    public override GeneralHero Hero => GeneralHero.Nyru;
}

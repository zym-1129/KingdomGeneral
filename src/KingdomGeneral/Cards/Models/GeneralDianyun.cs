using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralDianyun : GeneralHeroCard
{
    public GeneralDianyun() : base("GENERAL_DIANYUN") { }
    public override GeneralHero Hero => GeneralHero.Dianyun;
}

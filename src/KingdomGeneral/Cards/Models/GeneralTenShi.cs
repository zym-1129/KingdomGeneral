using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralTenShi : GeneralHeroCard
{
    public GeneralTenShi() : base("GENERAL_TEN_SHI") { }
    public override GeneralHero Hero => GeneralHero.TenShi;
}

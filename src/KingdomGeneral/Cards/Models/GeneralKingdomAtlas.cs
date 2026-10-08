using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralKingdomAtlas : GeneralHeroCard
{
    public GeneralKingdomAtlas() : base("GENERAL_KINGDOM_ATLAS") { }
    public override GeneralHero Hero => GeneralHero.GeraldBeyond;
}

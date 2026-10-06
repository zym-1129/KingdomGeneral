using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralBonehart : GeneralHeroCard
{
    public GeneralBonehart() : base("GENERAL_BONEHART") { }
    public override GeneralHero Hero => GeneralHero.Bonehart;
}

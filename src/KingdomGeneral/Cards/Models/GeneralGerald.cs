using KingdomGeneral.Mechanics;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralGerald : GeneralHeroCard, BaseLib.Abstracts.ITranscendenceCard
{
    public GeneralGerald() : base("GENERAL_GERALD") { }
    public override GeneralHero Hero => GeneralHero.Gerald;
    public MegaCrit.Sts2.Core.Models.CardModel GetTranscendenceTransformedCard()
        => MegaCrit.Sts2.Core.Models.ModelDb.Card<GeneralKingdomAtlas>();
}

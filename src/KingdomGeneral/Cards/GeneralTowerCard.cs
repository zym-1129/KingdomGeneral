using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using KingdomGeneral.Powers;

namespace KingdomGeneral.Cards;

public abstract class GeneralTowerCard(string id) : GeneralCard(id)
{
    public abstract GeneralTowerBranch Branch { get; }
    public override IEnumerable<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, GeneralSpellKeywords.Tower];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Branch switch
    {
        GeneralTowerBranch.Rangers => [HoverTipFactory.FromPower<PoisonPower>()],
        GeneralTowerBranch.ArcaneArchers => [HoverTipFactory.FromPower<WeakPower>()],
        GeneralTowerBranch.Sorcerer => [HoverTipFactory.FromPower<GeneralCursePower>()],
        GeneralTowerBranch.Dwaarp => [HoverTipFactory.FromPower<GeneralBurnPower>()],
        _ => []
    };
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        GeneralTowerCmd.SelectBranch(context, Owner, Branch, this);
}

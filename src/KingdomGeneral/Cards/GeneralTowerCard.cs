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
    protected override IEnumerable<IHoverTip> ExtraHoverTips => GeneralTowerHoverTips.ForTower(Branch.Kind(), Branch);
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (play.IsFirstInSeries) GeneralTowerAudio.PlayBuild(Owner, Branch);
        await GeneralTowerCmd.SelectBranch(context, Owner, Branch, this);
        await GeneralUnitedFrontPower.Trigger(context, Owner, Branch.Kind());
    }
}

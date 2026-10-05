using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralDefend : GeneralCard
{
    public GeneralDefend() : base("GENERAL_DEFEND") { }
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5m, ValueProp.Move)];
    public override string CustomPortraitPath => "res://images/packed/card_portraits/ironclad/defend_ironclad.png";

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);

    protected override void OnUpgrade()
    {
        base.OnUpgrade();
        DynamicVars.Block.UpgradeValueBy(3m);
    }
}

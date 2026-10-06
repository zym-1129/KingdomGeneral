using BaseLib.Abstracts;
using BaseLib.Utils;
using KingdomGeneral.CardPools;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Cards;

[Pool(typeof(GeneralCardPool))]
public abstract class GeneralCard : CustomCardModel
{
    private readonly CardDefinition _definition;

    protected GeneralCard(string id) : this(GeneralCardCatalog.Get(id)) { }

    private GeneralCard(CardDefinition definition) : base(definition.Cost,
        Enum.Parse<CardType>(definition.Type), Enum.Parse<CardRarity>(definition.Rarity),
        Enum.Parse<TargetType>(definition.Target), showInCardLibrary: true)
    {
        _definition = definition;
    }

    public string DesignId => _definition.Id;
    public string? ConstructionChoiceTitle { get; private set; }
    public string? ConstructionChoiceDescription { get; private set; }
    public override string Title => ConstructionChoiceTitle ?? base.Title;
    internal void SetConstructionChoice(string title, string description)
    {
        AssertMutable();
        ConstructionChoiceTitle = title;
        ConstructionChoiceDescription = description;
    }
    public bool IsEffectImplemented => _definition.Implemented;
    public override CardPoolModel Pool => ModelDb.CardPool<GeneralCardPool>();
    public override CardMultiplayerConstraint MultiplayerConstraint => _definition.Pool == "MultiplayerOnly"
        ? CardMultiplayerConstraint.MultiplayerOnly : CardMultiplayerConstraint.None;
    public override IEnumerable<CardKeyword> CanonicalKeywords => _definition.StandardKeywords.Select(Enum.Parse<CardKeyword>);
    public override List<(string, string)> Localization => [("title", _definition.Name), ("description", _definition.Description)];
    public override string CustomPortraitPath => CardModel.MissingPortraitPath;

    // Presentation-only cards deliberately execute no designed combat effects.
    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;

    protected override void OnUpgrade()
    {
        var difference = _definition.UpgradedCost - _definition.Cost;
        if (difference != 0) EnergyCost.UpgradeBy(difference);
    }
}

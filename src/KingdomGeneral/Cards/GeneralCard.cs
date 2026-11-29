using BaseLib.Abstracts;
using BaseLib.Utils;
using KingdomGeneral.CardPools;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.HoverTips;
using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards;

[Pool(typeof(GeneralCardPool))]
public abstract class GeneralCard : CustomCardModel
{
    private readonly CardDefinition _definition;
    // Like DynamicVar.WasJustUpgraded, but also covers changes authored as
    // IfUpgraded text (debuff amounts, hit counts, and newly added effects).
    internal bool IsTextUpgradePending { get; set; }

    protected GeneralCard(string id) : this(GeneralCardCatalog.Get(id)) { }

    private GeneralCard(CardDefinition definition) : base(definition.Cost,
        Enum.Parse<CardType>(definition.Type), Enum.Parse<CardRarity>(definition.Rarity),
        Enum.Parse<TargetType>(definition.Target), showInCardLibrary: true)
    {
        _definition = definition;
    }

    public string DesignId => _definition.Id;
    // Authored current-side text, without rendering descriptions recursively.
    internal string HoverRulesText => ConstructionChoiceDescription
        ?? (IsUpgraded ? _definition.UpgradedText : _definition.BaseText);
    public string? ConstructionChoiceTitle { get; private set; }
    public string? ConstructionChoiceDescription { get; private set; }
    public GeneralTowerBranch ConstructionChoiceBranch { get; private set; }
    public int ConstructionChoiceLevel { get; private set; }
    public override string Title => ConstructionChoiceTitle ?? base.Title;
    internal void SetConstructionChoice(string title, string description, GeneralTowerBranch branch = GeneralTowerBranch.None, int level = 0)
    {
        AssertMutable();
        ConstructionChoiceTitle = title;
        ConstructionChoiceDescription = description;
        ConstructionChoiceBranch = branch;
        ConstructionChoiceLevel = level;
    }
    public bool IsEffectImplemented => _definition.Implemented;
    public override CardPoolModel Pool => ModelDb.CardPool<GeneralCardPool>();
    public override CardMultiplayerConstraint MultiplayerConstraint => _definition.Pool == "MultiplayerOnly"
        ? CardMultiplayerConstraint.MultiplayerOnly : CardMultiplayerConstraint.None;
    public override IEnumerable<CardKeyword> CanonicalKeywords => _definition.StandardKeywords.Select(Enum.Parse<CardKeyword>);
    public override List<(string, string)> Localization
    {
        get { var text = GeneralCardCatalog.GetLocalized(DesignId); return [("title", text.Name), ("description", text.Description)]; }
    }
    public override string CustomPortraitPath => CardModel.MissingPortraitPath;
    public override Godot.Texture2D? CustomPortrait => GeneralBasicTowerPortraits.GetPortrait(this)
        ?? GeneralTowerPortraits.GetPortrait(DesignId)
        ?? GeneralHeroSpellPortraits.GetPortrait(DesignId)
        ?? GeneralTowerSkillPortraits.GetPortrait(DesignId)
        ?? GeneralTechnologyPortraits.GetPortrait(DesignId)
        ?? GeneralSupplementalPortraits.GetPortrait(DesignId) ?? base.CustomPortrait;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => ConstructionChoiceBranch == GeneralTowerBranch.None
        ? GeneralTowerHoverTips.ForCard(DesignId, ConstructionChoiceLevel)
        : GeneralTowerHoverTips.ForTower(ConstructionChoiceBranch.Kind(), ConstructionChoiceBranch, ConstructionChoiceLevel);

    // Presentation-only cards deliberately execute no designed combat effects.
    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) => Task.CompletedTask;

    protected override void OnUpgrade()
    {
        IsTextUpgradePending = true;
        var difference = _definition.UpgradedCost - _definition.Cost;
        if (difference != 0) EnergyCost.UpgradeBy(difference);
    }
}

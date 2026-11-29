using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralEstablishLine : GeneralCard
{
    public GeneralEstablishLine() : base("GENERAL_ESTABLISH_LINE") { }
    public override IEnumerable<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, GeneralSpellKeywords.Tower];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4m, ValueProp.Move)];
    public override List<(string, string)> Localization =>
        [..base.Localization, ("selectionScreenPrompt", GeneralLocalization.Text("selection.construction")), ("choiceDescription", "{Text}")];
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (!Owner.Creature.IsAlive || CombatState is null) return;
        var options = GeneralTowerCmd.Choices(Owner);
        if (options.Count == 0) return;
        var selected = (await CardSelectCmd.FromSimpleGrid(context, options.Select(option => option.Card).ToArray(),
            Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
        if (selected is not null)
        {
            var kind = options.Single(option => option.Card == selected).Kind;
            await GeneralTowerCmd.BuildWithAudio(context, Owner, kind, this);
            await KingdomGeneral.Powers.GeneralUnitedFrontPower.Trigger(context, Owner, kind);
        }
    }
}

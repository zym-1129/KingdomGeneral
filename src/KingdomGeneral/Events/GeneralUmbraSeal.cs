using KingdomGeneral.Cards.Models;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.HoverTips;

namespace KingdomGeneral.Events;

public sealed class GeneralUmbraSeal : GeneralEvent
{
    public override string DesignId => "GENERAL_EVENT_UMBRA_SEAL";
    protected override bool AllowsAct(int index) => index >= 1;
    private bool CanSeal => Owner.Creature.MaxHp > 6 && Owner.Deck.Cards.Any(card => card.IsRemovable);
    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var spellPreview = ModelDb.Card<GeneralSoulImpact>().ToMutable();
        spellPreview.UpgradeInternal(); spellPreview.FinalizeUpgradeInternal();
        return [Choice(CanSeal ? "SEAL" : "SEAL_LOCKED", CanSeal ? Seal : null),
            Choice("SHADOW", BorrowShadow, HoverTipFactory.FromCard(spellPreview), HoverTipFactory.FromCard<Decay>()),
            Choice("LEAVE", Leave)];
    }

    private async Task Seal()
    {
        if (IsFinished || !CanSeal) return;
        var selected = (await CardSelectCmd.FromDeckForRemoval(Owner,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1)
                { Cancelable = true, RequireManualConfirmation = true })).SingleOrDefault();
        if (selected is null)
        {
            SetEventState(InitialDescription, GenerateInitialOptions());
            return;
        }
        await CreatureCmd.LoseMaxHp(new BlockingPlayerChoiceContext(), Owner.Creature, 6, false);
        await CardPileCmd.RemoveFromDeck(selected);
        Finish("SEAL");
    }

    private async Task BorrowShadow()
    {
        if (IsFinished) return;
        var card = Owner.RunState.CreateCard(ModelDb.Card<GeneralSoulImpact>(), Owner);
        CardCmd.Upgrade(card);
        var result = await CardPileCmd.Add(card, PileType.Deck);
        if (result.success) CardCmd.PreviewCardPileAdd(result, 2f);
        await CardPileCmd.AddCurseToDeck<Decay>(Owner);
        Finish("SHADOW");
    }

    private Task Leave() { if (!IsFinished) Finish("LEAVE"); return Task.CompletedTask; }
}

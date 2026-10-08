using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization;

namespace KingdomGeneral.Relics;

public abstract class GeneralStartingTear(string id, string icon) : GeneralRelic(id, icon)
{
    private bool _deployed;
    protected abstract int Towers { get; }
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override Task BeforeCombatStart()
    {
        _deployed = false;
        return Task.CompletedTask;
    }
    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (!InCombat || _deployed || side != CombatSide.Player || state != Owner.Creature.CombatState
            || !participants.Contains(Owner.Creature)) return;
        // If both forms were granted by a debug tool, the upgraded form takes precedence.
        if (this is GeneralElynieTear && Owner.GetRelic<GeneralCorruptedElynieTear>() is not null) return;
        _deployed = true;
        Flash();
        for (var i = 0; i < Towers && InCombat; i++)
        {
            var options = GeneralTowerCmd.Choices(Owner).Where(option => GeneralTowerCmd.Get(Owner, option.Kind) is null).ToArray();
            if (options.Length == 0) break;
            var chosen = (await CardSelectCmd.FromSimpleGrid(context, options.Select(option => option.Card).ToArray(), Owner,
                new CardSelectorPrefs(new LocString("relics", Id.Entry + ".selectionScreenPrompt"), 1))).FirstOrDefault();
            if (chosen is not null)
                await GeneralTowerCmd.Build(context, Owner, options.Single(option => option.Card == chosen).Kind, null);
        }
    }
}

public sealed class GeneralElynieTear() : GeneralStartingTear("GENERAL_RELIC_HAMMER_OF_AGES", "cracked_core")
{
    protected override int Towers => 1;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<GeneralCorruptedElynieTear>();
}

public sealed class GeneralCorruptedElynieTear() : GeneralStartingTear("GENERAL_RELIC_HAMMER_OF_AGES_AWAKENED", "infused_core")
{
    protected override int Towers => 2;
}

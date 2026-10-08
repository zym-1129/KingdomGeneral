using KingdomGeneral.Encounters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Events;

public sealed class GeneralOverseerBattle : GeneralEvent
{
    private bool _enteringCombat;
    private bool _settled;
    public override string DesignId => "GENERAL_EVENT_OVERSEER_BATTLE";
    // The native event-combat synchronizer requires this flag, including single-player.
    // Eligibility above still excludes every multiplayer run.
    public override bool IsShared => true;
    public override EncounterModel CanonicalEncounter => ModelDb.Encounter<GeneralOverseerEncounter>();
    protected override bool AllowsAct(int index) => index == 0;
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [Choice("FIGHT", Fight), Choice(Owner.Creature.CurrentHp > 10 ? "CRYSTAL" : "CRYSTAL_LOCKED",
        Owner.Creature.CurrentHp > 10 ? DestroyCrystal : null), Choice("LEAVE", Leave)];

    private Task Fight()
    {
        if (IsFinished || _enteringCombat) return Task.CompletedTask;
        _enteringCombat = true;
        EnterCombatWithoutExitingEvent(CanonicalEncounter, CreateCombatRewards(), true);
        return Task.CompletedTask;
    }

    private List<Reward> CreateCombatRewards()
    {
        var rewards = new List<Reward> { new GoldReward(100, Owner),
            new CardReward(CardCreationOptions.ForRoom(Owner, RoomType.Boss), 3, Owner) };
        var chosen = new HashSet<ModelId>();
        // Use the player's actual bag and native rarity odds. Trying other normal
        // buckets prevents an exhausted rarity from introducing duplicate Circlets.
        for (var i = 0; i < 2; i++)
        {
            var firstRarity = RelicFactory.RollRarity(Rng);
            foreach (var rarity in new[] { firstRarity, RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare }.Distinct())
            {
                var relic = Owner.RelicGrabBag.PullFromFront(rarity,
                    r => !chosen.Contains(r.Id) && !Owner.Relics.Any(owned => owned.Id == r.Id), Owner.RunState);
                if (relic is null) continue;
                Owner.RunState.SharedRelicGrabBag.Remove(relic);
                chosen.Add(relic.Id);
                rewards.Add(new RelicReward(relic.ToMutable(), Owner));
                break;
            }
        }
        return rewards;
    }

    public override async Task Resume(AbstractRoom exitedRoom)
    {
        if (_settled || IsFinished || exitedRoom is not CombatRoom room
            || room.Encounter is not GeneralOverseerEncounter encounter || !encounter.WasDefeated || !Owner.Creature.IsAlive) return;
        _settled = true;
        Finish("VICTORY");
        var rewards = room.ExtraRewards.TryGetValue(Owner, out var extra) ? extra.ToList() : [];
        await RewardsCmd.OfferCustom(Owner, rewards);
    }

    private async Task DestroyCrystal()
    {
        if (IsFinished || Owner.Creature.CurrentHp <= 10) return;
        await CreatureCmd.Damage(new BlockingPlayerChoiceContext(), Owner.Creature, 10,
            ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        await PlayerCmd.GainGold(150, Owner);
        Finish("CRYSTAL");
    }
    private Task Leave() { if (!IsFinished) Finish("LEAVE"); return Task.CompletedTask; }
}

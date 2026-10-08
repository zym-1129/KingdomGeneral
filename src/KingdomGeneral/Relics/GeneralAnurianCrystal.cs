using KingdomGeneral.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Rooms;

namespace KingdomGeneral.Relics;

public sealed class GeneralAnurianCrystal() : GeneralRelic("GENERAL_RELIC_ANURIAN_CRYSTAL", "frozen_egg")
{
    private bool _usedThisTurn;
    public override RelicRarity Rarity => RelicRarity.Common;
    public override bool ShowCounter => InCombat && CombatManager.Instance.IsInProgress;
    public override int DisplayAmount => _usedThisTurn ? 1 : 0;
    private void SetUsed(bool used)
    { _usedThisTurn = used; Status = used ? RelicStatus.Disabled : RelicStatus.Normal; InvokeDisplayAmountChanged(); }
    public override Task BeforeCombatStart() { SetUsed(false); return Task.CompletedTask; }
    public override Task AfterCombatEnd(CombatRoom room) => BeforeCombatStart();
    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (InCombat && side == CombatSide.Player && state == Owner.Creature.CombatState && participants.Contains(Owner.Creature))
            SetUsed(false);
        return Task.CompletedTask;
    }
    internal int ReduceCooldown(GeneralSpellCard spell, int turns)
    {
        if (!InCombat || spell.Owner != Owner || _usedThisTurn || turns < 2) return turns;
        SetUsed(true);
        Flash();
        return turns - 1;
    }
}

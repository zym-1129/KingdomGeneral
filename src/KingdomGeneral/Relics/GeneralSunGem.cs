using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Rooms;

namespace KingdomGeneral.Relics;

public sealed class GeneralSunGem() : GeneralRelic("GENERAL_RELIC_SUN_GEM", "oddly_smooth_stone")
{
    private bool _usedThisTurn;
    public override RelicRarity Rarity => RelicRarity.Uncommon;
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
    internal async Task AfterTowerAction(PlayerChoiceContext context, GeneralTowerKind kind)
    {
        if (!InCombat || _usedThisTurn || kind == GeneralTowerKind.Barracks) return;
        SetUsed(true);
        var enemy = GeneralTowerCmd.RandomEnemy(Owner.Creature);
        if (enemy is null) return;
        Flash();
        await CreatureCmd.Damage(context, enemy, 4, GeneralHeroPower.PassiveDamage | ValueProp.Unblockable, Owner.Creature, null, null);
    }
}

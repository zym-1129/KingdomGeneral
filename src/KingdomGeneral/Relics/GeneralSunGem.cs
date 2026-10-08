using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Rooms;

namespace KingdomGeneral.Relics;

public sealed class GeneralSunGem() : GeneralRelic("GENERAL_RELIC_SUN_GEM", "oddly_smooth_stone")
{
    private int _turn = -1;
    private int _energyReadyTurn = -1;
    private bool _usedThisTurn;
    private bool _pendingEnergy;
    public override RelicRarity Rarity => RelicRarity.Shop;

    public override Task BeforeCombatStart()
    {
        _turn = _energyReadyTurn = -1;
        _usedThisTurn = _pendingEnergy = false;
        Status = RelicStatus.Normal;
        return Task.CompletedTask;
    }
    public override Task AfterCombatEnd(CombatRoom room) => BeforeCombatStart();

    private void UpdateTurn()
    {
        var turn = Owner.PlayerCombatState!.TurnNumber;
        if (_turn == turn) return;
        _turn = turn;
        _usedThisTurn = _pendingEnergy = false;
        Status = RelicStatus.Normal;
    }

    public override async Task AfterEnergyReset(Player player)
    {
        if (!InCombat || player != Owner) return;
        UpdateTurn();
        _energyReadyTurn = _turn;
        if (!_pendingEnergy) return;
        _pendingEnergy = false;
        Flash();
        await PlayerCmd.GainEnergy(1, Owner);
    }

    internal async Task AfterTowerBuilt()
    {
        if (!InCombat) return;
        UpdateTurn();
        if (_usedThisTurn) return;
        _usedThisTurn = true;
        Status = RelicStatus.Disabled;
        // Starter towers are built before energy resets. Keep their reward until that reset;
        // late acquisition in the play phase can grant energy immediately without waiting a turn.
        if (_energyReadyTurn != _turn && Owner.PlayerCombatState!.Phase is PlayerTurnPhase.None or PlayerTurnPhase.Start)
        {
            _pendingEnergy = true;
            return;
        }
        Flash();
        await PlayerCmd.GainEnergy(1, Owner);
    }
}

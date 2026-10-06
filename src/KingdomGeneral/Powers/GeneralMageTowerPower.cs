using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralMageTowerPower : GeneralTowerPower
{
    private bool _firedThisTurn;
    protected override string LocalizationSection => "MageTower";
    protected override int EffectAmount => new[] { 3, 5, 7 }[Level - 1];
    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState state)
    {
        if (player == Owner.Player && state == Owner.CombatState) _firedThisTurn = false;
        return Task.CompletedTask;
    }
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        var state = Owner.CombatState;
        if (state is null || !Owner.IsAlive || _firedThisTurn || play.Card.Owner.Creature != Owner
            || play.Card.Type != CardType.Skill) return;
        var count = CombatManager.Instance.History.CardPlaysFinished.Count(entry =>
            entry.Actor == Owner && entry.HappenedThisTurn(state) && entry.CardPlay.Card.Type == CardType.Skill);
        if (count != 2) return;
        _firedThisTurn = true;
        var target = GeneralTowerCmd.RandomEnemy(Owner);
        if (target is null) return;
        await CreatureCmd.Damage(context, target, EffectAmount,
            ValueProp.Unpowered | ValueProp.Unblockable, Owner, null, null);
        if (target.IsAlive && target.CombatState == state)
            await PowerCmd.Apply<DexterityPower>(context, target, -1m, Owner, null);
    }
}

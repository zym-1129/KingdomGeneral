using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralArcherTowerPower : GeneralTowerPower
{
    protected override string LocalizationSection => "ArcherTower";
    protected override int EffectAmount => new[] { 1, 2, 4 }[Level - 1]
        + (IsMutable && Owner.Player is { } player && GeneralHeroCmd.Active(player)?.Hero == GeneralHero.Eridan ? 3 : 0);
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card.Owner.Creature != Owner || !Owner.IsAlive
            || play.Card.Type != CardType.Attack
            || play.Card.TargetType is not (TargetType.AnyEnemy or TargetType.RandomEnemy)) return;
        var target = GeneralTowerCmd.RandomEnemy(Owner);
        if (target is not null)
            await CreatureCmd.Damage(context, target, EffectAmount, ValueProp.Unpowered, Owner, null, null);
    }
}

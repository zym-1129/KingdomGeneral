using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public sealed class GeneralArtilleryTowerPower : GeneralTowerPower
{
    protected override string LocalizationSection => "ArtilleryTower";
    protected override int EffectAmount => Level * 3;
    public bool Affects(Creature? dealer, CardModel? card, ValueProp props) =>
        dealer == Owner && Owner.IsAlive && card?.Owner.Creature == Owner
        && card.Type == CardType.Attack && card.TargetType == TargetType.AllEnemies && props.IsPoweredAttack();
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        Affects(dealer, cardSource, props) ? EffectAmount : 0m;
}

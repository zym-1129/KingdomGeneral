using BaseLib.Abstracts;
using BaseLib.Utils;
using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using KingdomGeneral.PotionPools;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Potions;

namespace KingdomGeneral.Potions;

[Pool(typeof(GeneralPotionPool))]
public abstract class GeneralPotion(string designId) : CustomPotionModel
{
    public string DesignId => designId;
    public override List<(string, string)> Localization => GeneralLocalization.Load("potions", designId);
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    public override string CustomPackedImagePath => GeneralItemArt.PathFor(DesignId, "small");
    public override string CustomPackedOutlinePath => GeneralItemArt.PathFor(DesignId, "outline");
    public override string CustomLargeImagePath => GeneralItemArt.PathFor(DesignId, "large");
    protected bool InCombat => IsMutable && Owner is { } owner && owner.Creature.IsAlive
        && owner.Creature.CombatState is not null;
    public override bool PassesCustomUsabilityCheck => InCombat;
}

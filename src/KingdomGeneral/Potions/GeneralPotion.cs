using BaseLib.Abstracts;
using BaseLib.Utils;
using KingdomGeneral.Localization;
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
    public override string CustomPackedImagePath => "res://images/potions/missing_potion.png";
    public override string CustomPackedOutlinePath => CustomPackedImagePath;
    public override string CustomLargeImagePath => CustomPackedImagePath;
    protected bool InCombat => IsMutable && Owner is { } owner && owner.Creature.IsAlive
        && owner.Creature.CombatState is not null;
    public override bool PassesCustomUsabilityCheck => InCombat;
}

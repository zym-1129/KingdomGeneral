using BaseLib.Abstracts;

namespace KingdomGeneral.PotionPools;

public sealed class GeneralPotionPool : CustomPotionPoolModel
{
    public override string EnergyColorName => "ironclad";
    public override bool SeenByDefault => true;
}

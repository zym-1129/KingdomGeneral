using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;

namespace KingdomGeneral.RelicPools;

public sealed class GeneralRelicPool : CustomRelicPoolModel
{
    public override string EnergyColorName => "ironclad";
    public override bool SeenByDefault => true;
    // Starter forms remain visible in the library, but never enter reward/shop bags.
    public override IEnumerable<RelicModel> GetUnlockedRelics(UnlockState unlockState) =>
        AllRelics.Where(relic => relic.Rarity != RelicRarity.Starter);
}

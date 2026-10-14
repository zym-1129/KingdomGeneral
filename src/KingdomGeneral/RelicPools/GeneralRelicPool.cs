using BaseLib.Abstracts;
using KingdomGeneral.CardPools;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;

namespace KingdomGeneral.RelicPools;

public sealed class GeneralRelicPool : CustomRelicPoolModel
{
    public override string EnergyColorName => ModelDb.CardPool<GeneralCardPool>().EnergyColorName;
    public override bool SeenByDefault => true;
    // Unlocks also drive compendium visibility. Native RelicGrabBag.Populate(Player, Rng)
    // filters Starter rarity from reward/shop queues independently.
    public override IEnumerable<RelicModel> GetUnlockedRelics(UnlockState unlockState) => AllRelics;
}

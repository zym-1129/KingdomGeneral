using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralSpectersMausoleum() : GeneralTowerCard("GENERAL_SPECTERS_MAUSOLEUM")
{
    public override GeneralTowerBranch Branch => GeneralTowerBranch.Mausoleum;
}

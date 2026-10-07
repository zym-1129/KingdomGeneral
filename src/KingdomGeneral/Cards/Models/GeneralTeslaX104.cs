using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralTeslaX104() : GeneralTowerCard("GENERAL_TESLA_X104")
{
    public override GeneralTowerBranch Branch => GeneralTowerBranch.Tesla;
}

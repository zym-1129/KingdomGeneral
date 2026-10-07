using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralMusketeerGarrison() : GeneralTowerCard("GENERAL_MUSKETEER_GARRISON")
{
    public override GeneralTowerBranch Branch => GeneralTowerBranch.Musketeers;
}

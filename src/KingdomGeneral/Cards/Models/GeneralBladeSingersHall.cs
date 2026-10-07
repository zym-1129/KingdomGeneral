using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralBladeSingersHall() : GeneralTowerCard("GENERAL_BLADE_SINGERS_HALL")
{
    public override GeneralTowerBranch Branch => GeneralTowerBranch.BladeSingers;
}

using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralBarbarianHall() : GeneralTowerCard("GENERAL_BARBARIAN_HALL")
{
    public override GeneralTowerBranch Branch => GeneralTowerBranch.Barbarians;
}

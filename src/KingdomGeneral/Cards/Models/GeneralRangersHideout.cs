using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralRangersHideout() : GeneralTowerCard("GENERAL_RANGERS_HIDEOUT")
{
    public override GeneralTowerBranch Branch => GeneralTowerBranch.Rangers;
}

using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralHolyOrder() : GeneralTowerCard("GENERAL_HOLY_ORDER")
{
    public override GeneralTowerBranch Branch => GeneralTowerBranch.HolyOrder;
}

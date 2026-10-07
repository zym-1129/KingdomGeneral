using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralArcaneArchers() : GeneralTowerCard("GENERAL_ARCANE_ARCHERS")
{
    public override GeneralTowerBranch Branch => GeneralTowerBranch.ArcaneArchers;
}

using KingdomGeneral.Mechanics;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralSorcererMage() : GeneralTowerCard("GENERAL_SORCERER_MAGE")
{
    public override GeneralTowerBranch Branch => GeneralTowerBranch.Sorcerer;
}

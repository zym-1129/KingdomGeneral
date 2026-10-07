namespace KingdomGeneral.Mechanics;

public enum GeneralTowerBranch
{
    None, Rangers, Musketeers, ArcaneArchers, HolyOrder, Barbarians, BladeSingers,
    Sorcerer, BlazingGem, Mausoleum, Tesla, BattleMecha, Dwaarp
}

public static class GeneralTowerBranches
{
    public static GeneralTowerKind Kind(this GeneralTowerBranch branch) => branch switch
    {
        GeneralTowerBranch.Rangers or GeneralTowerBranch.Musketeers or GeneralTowerBranch.ArcaneArchers => GeneralTowerKind.Archers,
        GeneralTowerBranch.HolyOrder or GeneralTowerBranch.Barbarians or GeneralTowerBranch.BladeSingers => GeneralTowerKind.Barracks,
        GeneralTowerBranch.Sorcerer or GeneralTowerBranch.BlazingGem or GeneralTowerBranch.Mausoleum => GeneralTowerKind.Mages,
        GeneralTowerBranch.Tesla or GeneralTowerBranch.BattleMecha or GeneralTowerBranch.Dwaarp => GeneralTowerKind.Artillery,
        _ => throw new ArgumentOutOfRangeException(nameof(branch))
    };
}

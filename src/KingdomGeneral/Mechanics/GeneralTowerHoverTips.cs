using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace KingdomGeneral.Mechanics;

public static class GeneralTowerHoverTips
{
    private static GeneralTowerPower Prototype(GeneralTowerKind kind) => kind switch
    {
        GeneralTowerKind.Archers => ModelDb.Power<GeneralArcherTowerPower>(),
        GeneralTowerKind.Barracks => ModelDb.Power<GeneralBarracksTowerPower>(),
        GeneralTowerKind.Mages => ModelDb.Power<GeneralMageTowerPower>(),
        _ => ModelDb.Power<GeneralArtilleryTowerPower>()
    };
    private static IHoverTip Text(GeneralTowerKind kind, string key)
    {
        var id = Prototype(kind).Id.Entry + "." + key;
        return new HoverTip(new LocString("powers", id + ".title"), new LocString("powers", id + ".description"));
    }
    public static IEnumerable<IHoverTip> ForTower(GeneralTowerKind kind, GeneralTowerBranch branch = GeneralTowerBranch.None, int level = 0)
    {
        yield return Text(kind, "mechanic");
        if (branch != GeneralTowerBranch.None) yield return Text(kind, branch + ".mechanic");
        if (kind == GeneralTowerKind.Barracks || branch == GeneralTowerBranch.Mausoleum) yield return Text(GeneralTowerKind.Barracks, "summon");
        if (kind == GeneralTowerKind.Barracks)
            foreach (var tip in GeneralSoldierHoverTips.ForBarracks(level, branch)) yield return tip;
        if (branch == GeneralTowerBranch.Mausoleum)
            yield return GeneralSoldierHoverTips.ForSpecies(ModelDb.Monster<KingdomGeneral.Soldiers.GeneralGargoyle>());
        switch (branch)
        {
            case GeneralTowerBranch.Rangers: yield return HoverTipFactory.FromPower<PoisonPower>(); break;
            case GeneralTowerBranch.ArcaneArchers: yield return HoverTipFactory.FromPower<WeakPower>(); break;
            case GeneralTowerBranch.Sorcerer: yield return HoverTipFactory.FromPower<GeneralCursePower>(); break;
            case GeneralTowerBranch.Dwaarp: yield return HoverTipFactory.FromPower<GeneralBurnPower>(); break;
        }
    }
    public static IHoverTip ForSummon() => Text(GeneralTowerKind.Barracks, "summon");
    public static IEnumerable<IHoverTip> ForCard(string designId, int choiceLevel = 0) => designId switch
    {
        "GENERAL_BUILD_ARCHERS" => ForTower(GeneralTowerKind.Archers),
        "GENERAL_BUILD_BARRACKS" => ForTower(GeneralTowerKind.Barracks, level: choiceLevel),
        "GENERAL_BUILD_MAGES" => ForTower(GeneralTowerKind.Mages),
        "GENERAL_BUILD_ARTILLERY" => ForTower(GeneralTowerKind.Artillery),
        "GENERAL_ESTABLISH_LINE" => Enum.GetValues<GeneralTowerKind>().SelectMany(kind => ForTower(kind)),
        _ => []
    };
}

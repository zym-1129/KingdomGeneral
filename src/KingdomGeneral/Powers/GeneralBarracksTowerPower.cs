using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;

namespace KingdomGeneral.Powers;

public sealed class GeneralBarracksTowerPower : GeneralTowerPower
{
    public int RecruitmentProgress { get; private set; }
    protected override string LocalizationSection => "BarracksTower";
    public override GeneralTowerKind Kind => GeneralTowerKind.Barracks;
    public int RecruitmentInterval => ActiveBranch == GeneralTowerBranch.Barbarians ? 2 : 3;
    public override LocString Description
    {
        get
        {
            var text = base.Description;
            text.Add("Soldier", GeneralLocalization.SoldierSummary(Level));
            text.Add("Progress", RecruitmentProgress);
            return text;
        }
    }
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState state)
    {
        if (player != Owner.Player || state != Owner.CombatState || !Owner.IsAlive) return;
        RecruitmentProgress++;
        if (RecruitmentProgress < RecruitmentInterval) return;
        RecruitmentProgress = 0;
        await GeneralSoldierCmd.SummonBarracks(context, player);
        await GeneralTowerCmd.RecordAction(context, player, Kind);
    }
}

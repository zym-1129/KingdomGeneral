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
    public override LocString Description
    {
        get
        {
            var text = base.Description;
            text.Add("Soldier", new[] { "民兵（6生命／2攻击）", "步兵（8生命／3攻击）", "骑士（10生命／4攻击）" }[Level - 1]);
            text.Add("Progress", RecruitmentProgress);
            return text;
        }
    }
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState state)
    {
        if (player != Owner.Player || state != Owner.CombatState || !Owner.IsAlive) return;
        RecruitmentProgress++;
        if (RecruitmentProgress < 2) return;
        RecruitmentProgress = 0;
        await GeneralSoldierCmd.Summon(context, player, Level);
    }
}

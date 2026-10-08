using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public abstract class GeneralTemporaryPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/loop_power.tres";
    public override string CustomBigIconPath => "res://images/powers/loop_power.png";
}
public sealed class GeneralTurnTowerDamagePower : GeneralTemporaryPower
{
    public override List<(string, string)> Localization => [("title", "皇家号令"), ("description", "本回合，箭塔、炮塔和法师塔行动造成的伤害增加{Amount}点。")];
    public override async Task AfterSideTurnEndLate(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    { if (side == CombatSide.Player && participants.Contains(Owner)) await PowerCmd.Remove(this); }
}
public sealed class GeneralNextTurnBlockPower : GeneralTemporaryPower
{
    public override List<(string, string)> Localization => [("title", "军团士兵"), ("description", "下回合开始时，获得{Amount}点[gold]格挡[/gold]。")];
    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || state != Owner.CombatState || !Owner.IsAlive) return;
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Move, null);
        await PowerCmd.Remove(this);
    }
}

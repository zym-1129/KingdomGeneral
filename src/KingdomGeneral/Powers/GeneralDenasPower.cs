using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
namespace KingdomGeneral.Powers;

public sealed class GeneralDenasPower : GeneralHeroPower
{
    public override GeneralHero Hero => GeneralHero.Denas;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];
}

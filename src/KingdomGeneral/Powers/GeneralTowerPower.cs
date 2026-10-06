using BaseLib.Abstracts;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;

namespace KingdomGeneral.Powers;

public abstract class GeneralTowerPower : CustomPowerModel
{
    protected abstract string LocalizationSection { get; }
    public int Level => Math.Clamp(Amount, 1, 3);
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", LocalizationSection);
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/loop_power.tres";
    public override string CustomBigIconPath => "res://images/powers/loop_power.png";
    protected virtual int EffectAmount => 0;
    public override LocString Description
    {
        get
        {
            var text = base.Description;
            text.Add("Damage", EffectAmount);
            return text;
        }
    }
}

using BaseLib.Abstracts;
using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;

namespace KingdomGeneral.Powers;

public abstract class GeneralTowerUnlockPower : CustomPowerModel
{
    protected abstract string LocalizationSection { get; }
    public GeneralTowerBranch Branch { get; private set; }
    public void Select(GeneralTowerBranch branch) { AssertMutable(); Branch = branch; InvokeDisplayAmountChanged(); }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Branch == GeneralTowerBranch.None ? []
        : GeneralTowerHoverTips.ForTower(Branch.Kind(), Branch);
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", LocalizationSection);
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/loop_power.tres";
    public override string CustomBigIconPath => "res://images/powers/loop_power.png";
}

public sealed class GeneralArcherUnlockPower : GeneralTowerUnlockPower { protected override string LocalizationSection => "ArcherUnlock"; }
public sealed class GeneralBarracksUnlockPower : GeneralTowerUnlockPower { protected override string LocalizationSection => "BarracksUnlock"; }
public sealed class GeneralMageUnlockPower : GeneralTowerUnlockPower { protected override string LocalizationSection => "MageUnlock"; }
public sealed class GeneralArtilleryUnlockPower : GeneralTowerUnlockPower { protected override string LocalizationSection => "ArtilleryUnlock"; }

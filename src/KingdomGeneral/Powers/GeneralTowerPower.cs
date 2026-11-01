using BaseLib.Abstracts;
using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.HoverTips;

namespace KingdomGeneral.Powers;

public abstract class GeneralTowerPower : CustomPowerModel
{
    protected abstract string LocalizationSection { get; }
    public abstract GeneralTowerKind Kind { get; }
    public int Level => Math.Clamp(Amount, 1, 4);
    public GeneralTowerBranch ActiveBranch => IsMutable && Level == 4 && Owner.Player is { } player
        ? GeneralTowerCmd.Unlock(player, Kind)?.Branch ?? GeneralTowerBranch.None : GeneralTowerBranch.None;
    // Each mutable power owns its ledger. Inactive branches retain progress without advancing it.
    private Dictionary<GeneralTowerBranch, BranchProgress>? _branches;
    protected BranchProgress Progress => (_branches ??= new()).TryGetValue(ActiveBranch, out var progress)
        ? progress : _branches[ActiveBranch] = new BranchProgress();
    protected override void DeepCloneFields() { base.DeepCloneFields(); _branches = null; }
    protected sealed class BranchProgress
    {
        public int Actions;
        public int Turns;
        public bool UsedThisTurn;
    }
    protected void ResetBranchTurns()
    {
        if (_branches is not null) foreach (var progress in _branches.Values) progress.UsedThisTurn = false;
    }
    public void RefreshBranch() => InvokeDisplayAmountChanged();
    public override LocString Title => ActiveBranch == GeneralTowerBranch.None ? base.Title
        : new LocString("powers", Id.Entry + "." + ActiveBranch + ".title");
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => GeneralTowerHoverTips.ForTower(Kind, ActiveBranch, Level);
    public override List<(string, string)> Localization => GeneralLocalization.Load("powers", LocalizationSection);
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/loop_power.tres";
    public override string CustomBigIconPath => "res://images/powers/loop_power.png";
    protected virtual int EffectAmount => 0;
    public int DisplayDamage => EffectAmount;
    public override LocString Description
    {
        get
        {
            var text = ActiveBranch == GeneralTowerBranch.None ? base.Description
                : new LocString("powers", Id.Entry + "." + ActiveBranch + ".description");
            text.Add("Damage", EffectAmount);
            return text;
        }
    }
}

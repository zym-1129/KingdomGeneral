namespace KingdomGeneral.Soldiers;

public sealed class GeneralFootman : GeneralSoldier
{
    protected override string LocalizationSection => "Footman";
    public override int MinInitialHp => 4;
    public override int MaxInitialHp => 4;
    public override int BaseAttackDamage => 2;
}

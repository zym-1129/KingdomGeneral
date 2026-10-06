namespace KingdomGeneral.Soldiers;

public sealed class GeneralFootman : GeneralSoldier
{
    protected override string LocalizationSection => "Footman";
    public override int MinInitialHp => 8;
    public override int MaxInitialHp => 8;
    public override int BaseAttackDamage => 3;
}

namespace KingdomGeneral.Soldiers;

public sealed class GeneralKnight : GeneralSoldier
{
    protected override string LocalizationSection => "Knight";
    public override int MinInitialHp => 10;
    public override int MaxInitialHp => 10;
    public override int AttackDamage => 4;
}

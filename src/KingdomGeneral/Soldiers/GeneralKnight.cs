namespace KingdomGeneral.Soldiers;

public sealed class GeneralKnight : GeneralSoldier
{
    protected override string LocalizationSection => "Knight";
    public override int MinInitialHp => 5;
    public override int MaxInitialHp => 5;
    public override int BaseAttackDamage => 3;
}

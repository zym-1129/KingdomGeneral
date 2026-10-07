namespace KingdomGeneral.Soldiers;

public sealed class GeneralBarbarian : GeneralSoldier
{
    protected override string LocalizationSection => "Barbarian";
    public override int MinInitialHp => 8;
    public override int MaxInitialHp => 8;
    public override int BaseAttackDamage => 5;
}

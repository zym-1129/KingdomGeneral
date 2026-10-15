namespace KingdomGeneral.Soldiers;

public sealed class GeneralBarbarian : GeneralSoldier
{
    protected override string LocalizationSection => "Barbarian";
    public override int MinInitialHp => 6;
    public override int MaxInitialHp => 6;
    public override int BaseAttackDamage => 4;
}

namespace KingdomGeneral.Soldiers;

public sealed class GeneralGargoyle : GeneralSoldier
{
    protected override string LocalizationSection => "Gargoyle";
    public override int MinInitialHp => 10;
    public override int MaxInitialHp => 10;
    public override int BaseAttackDamage => 2;
}

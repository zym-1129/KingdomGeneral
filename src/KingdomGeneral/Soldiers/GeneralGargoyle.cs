namespace KingdomGeneral.Soldiers;

public sealed class GeneralGargoyle : GeneralSoldier
{
    protected override string LocalizationSection => "Gargoyle";
    public override int MinInitialHp => 5;
    public override int MaxInitialHp => 5;
    public override int BaseAttackDamage => 2;
}

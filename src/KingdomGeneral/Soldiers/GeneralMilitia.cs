namespace KingdomGeneral.Soldiers;

public sealed class GeneralMilitia : GeneralSoldier
{
    protected override string LocalizationSection => "Militia";
    public override int MinInitialHp => 6;
    public override int MaxInitialHp => 6;
    public override int BaseAttackDamage => 2;
}

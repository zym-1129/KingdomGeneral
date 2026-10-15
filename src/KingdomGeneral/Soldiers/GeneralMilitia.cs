namespace KingdomGeneral.Soldiers;

public sealed class GeneralMilitia : GeneralSoldier
{
    protected override string LocalizationSection => "Militia";
    public override int MinInitialHp => 3;
    public override int MaxInitialHp => 3;
    public override int BaseAttackDamage => 1;
}

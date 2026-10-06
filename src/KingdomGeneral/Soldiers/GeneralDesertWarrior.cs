namespace KingdomGeneral.Soldiers;

public sealed class GeneralDesertWarrior : GeneralSoldier
{
    protected override string LocalizationSection => "DesertWarrior";
    public override int MinInitialHp => 6;
    public override int MaxInitialHp => 6;
    public override int BaseAttackDamage => 3;
}

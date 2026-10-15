namespace KingdomGeneral.Soldiers;

public sealed class GeneralDesertWarrior : GeneralSoldier
{
    protected override string LocalizationSection => "DesertWarrior";
    public override int MinInitialHp => 4;
    public override int MaxInitialHp => 4;
    public override int BaseAttackDamage => 1;
}

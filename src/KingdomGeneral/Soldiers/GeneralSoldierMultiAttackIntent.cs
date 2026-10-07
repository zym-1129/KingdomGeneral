using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace KingdomGeneral.Soldiers;

public sealed class GeneralSoldierMultiAttackIntent(GeneralSoldier soldier) : MultiAttackIntent(soldier.AttackDamage, soldier.AttackHits)
{
    public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner) => soldier.AttackDamage * soldier.AttackHits;
    public override LocString GetIntentLabel(IEnumerable<Creature> targets, Creature owner)
    {
        var text = new LocString("intents", "FORMAT_DAMAGE_MULTI");
        text.Add("Damage", soldier.AttackDamage);
        text.Add("Repeat", soldier.AttackHits);
        return text;
    }
    protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
    {
        var text = new LocString("monsters", soldier.Id.Entry + ".attackIntentDescription");
        text.Add("Damage", soldier.AttackDamage);
        return text;
    }
}

using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace KingdomGeneral.Soldiers;

// Reuse the native attack icon/animation/number formatter. A soldier chooses a
// random enemy only when attacking, so its intent displays base damage without
// applying the vanilla enemy preview against the local player or drawing RNG.
public sealed class GeneralSoldierAttackIntent(GeneralSoldier soldier) : SingleAttackIntent(soldier.AttackDamage)
{
    public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner) => soldier.AttackDamage;

    protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
    {
        var text = new LocString("monsters", soldier.Id.Entry + ".attackIntentDescription");
        text.Add("Damage", soldier.AttackDamage);
        return text;
    }
}

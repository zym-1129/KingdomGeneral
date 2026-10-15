using BaseLib.Abstracts;
using KingdomGeneral.Cards;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Powers;

public abstract class GeneralPassivePower : CustomPowerModel
{
    public abstract string CardId { get; }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => CardId == "GENERAL_HERO_ROTATION" ? PowerStackType.Single : PowerStackType.Counter;
    public override List<(string, string)> Localization
    {
        get
        {
            var card = GeneralCardCatalog.Get(CardId);
            return [("title", card.Name), ("description", PowerText)];
        }
    }
    protected virtual string PowerText => CardId switch
    {
        "GENERAL_ENGINEER_DRILLS" => "每回合第一张[gold]防御塔[/gold]牌的费用减少{Amount}，最低为0。",
        "GENERAL_QUIVER_SUPPLIES" => "箭塔对没有[gold]格挡[/gold]的敌人造成的伤害增加{Bonus}点。",
        "GENERAL_SHIELDWALL_DRILLS" => "此后[gold]召集[/gold]的士兵最大生命值增加{Bonus}。\n在你的回合开始时，你的所有士兵获得{Bonus}点[gold]格挡[/gold]。",
        "GENERAL_RUNE_RESONANCE" => "法师塔行动和你的[gold]法术[/gold]牌造成的伤害增加{Bonus}点。",
        "GENERAL_ARTILLERY_SPOTTER" => "每回合炮塔首次行动后，给予所有敌人{Amount}层[gold]虚弱[/gold]。",
        "GENERAL_LEGION_DISCIPLINE" => "每当你的士兵造成伤害后，对该目标额外造成{Bonus}点伤害，无视格挡。",
        "GENERAL_BATTLEFIELD_ACADEMY" => "箭塔行动后，给予本次行动的存活目标{Bonus}层[gold]流血[/gold]。",
        "GENERAL_SPELL_COORDINATION" => "每次施放[gold]法术[/gold]后，使其在本场战斗的费用减少{Amount}，最低为0。",
        "GENERAL_UNITED_FRONT" => "每回合，四种塔都行动过后，获得{Bonus}点能量并抽{Bonus}张牌。\n每回合仅触发一次。",
        _ => GeneralCardCatalog.Get(CardId).BaseText
    };
    public override MegaCrit.Sts2.Core.Localization.LocString Description
    {
        get
        {
            var text = base.Description;
            text.Add("energyPrefix", ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().EnergyColorName);
            var stacks = IsMutable ? Amount : CardId is "GENERAL_SHIELDWALL_DRILLS" or "GENERAL_LEGION_DISCIPLINE" ? 2 : 1;
            text.Add("Amount", stacks);
            var factor = CardId switch { "GENERAL_QUIVER_SUPPLIES" => 3,
                "GENERAL_SHIELDWALL_DRILLS" or "GENERAL_LEGION_DISCIPLINE" => 1,
                "GENERAL_RUNE_RESONANCE" => 6, _ => 2 };
            text.Add("Bonus", factor * stacks);
            return text;
        }
    }
    public override string CustomPackedIconPath => "res://images/atlases/power_atlas.sprites/loop_power.tres";
    public override string CustomBigIconPath => "res://images/powers/loop_power.png";
    public static async Task Apply(PlayerChoiceContext context, Player player, string id, bool upgraded, CardModel source)
    {
        PowerModel model = id switch
        {
            "GENERAL_HERO_ROTATION" => ModelDb.Power<GeneralDualHeroPower>(),
            "GENERAL_ENGINEER_DRILLS" => ModelDb.Power<GeneralLogisticsPower>(),
            "GENERAL_QUIVER_SUPPLIES" => ModelDb.Power<GeneralObsidianPower>(),
            "GENERAL_SHIELDWALL_DRILLS" => ModelDb.Power<GeneralFineArmorPower>(),
            "GENERAL_RUNE_RESONANCE" => ModelDb.Power<GeneralMagicPower>(),
            "GENERAL_ARTILLERY_SPOTTER" => ModelDb.Power<GeneralShockPower>(),
            "GENERAL_LEGION_DISCIPLINE" => ModelDb.Power<GeneralMoonBladePower>(),
            "GENERAL_BATTLEFIELD_ACADEMY" => ModelDb.Power<GeneralBloodlettingPower>(),
            "GENERAL_KINGDOM_BANNER" => ModelDb.Power<GeneralEnchantedArmorPower>(),
            "GENERAL_SPELL_COORDINATION" => ModelDb.Power<GeneralRestockPower>(),
            "GENERAL_UNITED_FRONT" => ModelDb.Power<GeneralUnitedFrontPower>(),
            "GENERAL_ROYAL_ARSENAL" => ModelDb.Power<GeneralKnowledgePower>(),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        var amount = id switch { "GENERAL_KINGDOM_BANNER" => upgraded ? 4 : 3,
            "GENERAL_SHIELDWALL_DRILLS" or "GENERAL_LEGION_DISCIPLINE" => upgraded ? 3 : 2,
            "GENERAL_ROYAL_ARSENAL" => upgraded ? 100 : 50, _ => 1 };
        if (id == "GENERAL_HERO_ROTATION" && player.Creature.HasPower<GeneralDualHeroPower>()) return;
        if (model is GeneralKnowledgePower && player.Creature.GetPower<GeneralKnowledgePower>() is { } existing)
        {
            // A stronger copy replaces the percentage; neither copy can add a
            // second multiplier or downgrade a previously upgraded scroll.
            if (amount > existing.Amount)
            {
                await PowerCmd.ModifyAmount(context, existing, amount - existing.Amount, player.Creature, source);
                foreach (var troop in GeneralSoldierCmd.Active(player)) await GeneralSoldierPresentation.RefreshAttackIntent(troop);
            }
            return;
        }
        await PowerCmd.Apply(context, model.ToMutable(), player.Creature, amount, player.Creature, source);
        if (id == "GENERAL_ROYAL_ARSENAL")
            foreach (var troop in GeneralSoldierCmd.Active(player)) await GeneralSoldierPresentation.RefreshAttackIntent(troop);
    }
}
public sealed class GeneralDualHeroPower : GeneralPassivePower { public override string CardId => "GENERAL_HERO_ROTATION"; }
public sealed class GeneralObsidianPower : GeneralPassivePower { public override string CardId => "GENERAL_QUIVER_SUPPLIES"; }
public sealed class GeneralMagicPower : GeneralPassivePower
{
    public override string CardId => "GENERAL_RUNE_RESONANCE";
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? play) => dealer == Owner
        && (target is null || target.Side == CombatSide.Enemy && target.CombatState == Owner.CombatState)
        && cardSource?.Owner.Creature == Owner && cardSource.Keywords.Contains(GeneralSpellKeywords.Spell) ? 6 * Amount : 0;
}
public sealed class GeneralBloodlettingPower : GeneralPassivePower { public override string CardId => "GENERAL_BATTLEFIELD_ACADEMY"; }
public sealed class GeneralMoonBladePower : GeneralPassivePower
{
    public const ValueProp MoonDamage = (ValueProp)(1 << 24);
    public override string CardId => "GENERAL_LEGION_DISCIPLINE";
    public override async Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (!Owner.IsAlive || dealer?.Monster is not GeneralSoldier || dealer.PetOwner?.Creature != Owner
            || dealer.CombatState != Owner.CombatState || target.Side != CombatSide.Enemy || !target.IsAlive
            || target.CombatState != Owner.CombatState || result.UnblockedDamage <= 0 || props.HasFlag(MoonDamage)) return;
        // Native Thorns can kill the soldier before its damage callback.
        // This rider belongs to the commander's Power; use its living owner so
        // already-dealt soldier damage still earns the bonus.
        await CreatureCmd.Damage(context, target, Amount, ValueProp.Unpowered | ValueProp.Unblockable | MoonDamage, Owner, null, null);
    }
}

public sealed class GeneralLogisticsPower : GeneralPassivePower
{
    private bool _used;
    public override string CardId => "GENERAL_ENGINEER_DRILLS";
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        var affects = !_used && card.Owner.Creature == Owner && card.Keywords.Contains(GeneralSpellKeywords.Tower);
        modifiedCost = affects ? Math.Max(0, originalCost - Amount) : originalCost;
        return affects;
    }
    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (play.Card.Owner.Creature == Owner && play.Card.Keywords.Contains(GeneralSpellKeywords.Tower)) _used = true;
        return Task.CompletedTask;
    }
    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side, IReadOnlyList<Creature> participants, ICombatState state)
    { if (side == CombatSide.Player && participants.Contains(Owner) && state == Owner.CombatState) _used = false; return Task.CompletedTask; }
}
public sealed class GeneralFineArmorPower : GeneralPassivePower
{
    public override string CardId => "GENERAL_SHIELDWALL_DRILLS";
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive) return;
        foreach (var troop in GeneralSoldierCmd.Active(player)) await CreatureCmd.GainBlock(troop, Amount, ValueProp.Unpowered, null);
    }
}
public sealed class GeneralEnchantedArmorPower : GeneralPassivePower
{
    public override string CardId => "GENERAL_KINGDOM_BANNER";
    protected override string PowerText => "在你的回合开始时，每名士兵使你获得{Amount}点[gold]格挡[/gold]。";
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player == Owner.Player && Owner.IsAlive)
            await CreatureCmd.GainBlock(Owner, Amount * GeneralSoldierCmd.Active(player).Count, ValueProp.Move, null);
    }
}
public sealed class GeneralRestockPower : GeneralPassivePower
{
    public override string CardId => "GENERAL_SPELL_COORDINATION";
    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card.Owner.Creature == Owner && play.Card.Keywords.Contains(GeneralSpellKeywords.Spell))
            play.Card.EnergyCost.AddThisCombat(-Amount);
        return Task.CompletedTask;
    }
}
public sealed class GeneralShockPower : GeneralPassivePower
{
    private bool _used;
    public override string CardId => "GENERAL_ARTILLERY_SPOTTER";
    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side, IReadOnlyList<Creature> participants, ICombatState state)
    { if (side == CombatSide.Player && participants.Contains(Owner) && state == Owner.CombatState) _used = false; return Task.CompletedTask; }
    public async Task Trigger(PlayerChoiceContext context)
    {
        if (_used) return; _used = true;
        foreach (var enemy in GeneralTowerDamage.Enemies(Owner)) await PowerCmd.Apply<WeakPower>(context, enemy, Amount, Owner, null);
    }
}
public sealed class GeneralUnitedFrontPower : GeneralPassivePower
{
    private HashSet<GeneralTowerKind> _actions = [];
    private bool _used;
    protected override void DeepCloneFields() { base.DeepCloneFields(); _actions = []; _used = false; }
    public override string CardId => "GENERAL_UNITED_FRONT";
    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side, IReadOnlyList<Creature> participants, ICombatState state)
    { if (side == CombatSide.Player && participants.Contains(Owner) && state == Owner.CombatState) { _actions.Clear(); _used = false; } return Task.CompletedTask; }
    public async Task Record(PlayerChoiceContext context, GeneralTowerKind kind)
    {
        if (_used || !Owner.IsAlive) return;
        _actions.Add(kind);
        if (_actions.Count < 4) return;
        _used = true;
        await PlayerCmd.GainEnergy(2 * Amount, Owner.Player!);
        await CardPileCmd.Draw(context, 2 * Amount, Owner.Player!);
    }
}
public sealed class GeneralKnowledgePower : GeneralPassivePower
{
    public override string CardId => "GENERAL_ROYAL_ARSENAL";
    public override PowerStackType StackType => PowerStackType.Single;
    protected override string PowerText => "你造成的伤害增加{Amount}%。不可叠加。";
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? play)
        => target?.Side == CombatSide.Enemy && target.CombatState == Owner.CombatState
            && (dealer == Owner || dealer?.PetOwner == Owner.Player)
            && !props.HasFlag(GeneralTowerDamage.AlreadyScaled) ? 1m + Amount / 100m : 1m;
}

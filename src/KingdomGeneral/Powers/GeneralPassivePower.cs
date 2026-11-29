using KingdomGeneral.Localization;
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
    public override PowerStackType StackType => CardId is "GENERAL_HERO_ROTATION" or "GENERAL_SMART_TARGETING" ? PowerStackType.Single : PowerStackType.Counter;
    public override List<(string, string)> Localization
    {
        get
        {
            var card = GeneralCardCatalog.GetLocalized(CardId);
            return [("title", card.Name), ("description", PowerText)];
        }
    }
    protected virtual string PowerText => CardId switch
    {
        "GENERAL_SMART_TARGETING" => GeneralLocalization.Text("passive.GENERAL_SMART_TARGETING"),
        "GENERAL_QUIVER_SUPPLIES" => GeneralLocalization.Text("passive.GENERAL_QUIVER_SUPPLIES"),
        "GENERAL_SHIELDWALL_DRILLS" => GeneralLocalization.Text("passive.GENERAL_SHIELDWALL_DRILLS"),
        "GENERAL_RUNE_RESONANCE" => GeneralLocalization.Text("passive.GENERAL_RUNE_RESONANCE"),
        "GENERAL_LEGION_DISCIPLINE" => GeneralLocalization.Text("passive.GENERAL_LEGION_DISCIPLINE"),
        "GENERAL_BATTLEFIELD_ACADEMY" => GeneralLocalization.Text("passive.GENERAL_BATTLEFIELD_ACADEMY"),
        "GENERAL_SPELL_COORDINATION" => GeneralLocalization.Text("passive.GENERAL_SPELL_COORDINATION"),
        "GENERAL_UNITED_FRONT" => GeneralLocalization.Text("passive.GENERAL_UNITED_FRONT"),
        _ => GeneralCardCatalog.GetLocalized(CardId).BaseText
    };
    public override MegaCrit.Sts2.Core.Localization.LocString Description
    {
        get
        {
            var text = base.Description;
            text.Add("energyPrefix", ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().EnergyColorName);
            var stacks = IsMutable ? Amount : CardId is "GENERAL_SHIELDWALL_DRILLS" or "GENERAL_LEGION_DISCIPLINE" ? 3 : 1;
            text.Add("Amount", stacks);
            var factor = CardId switch { "GENERAL_QUIVER_SUPPLIES" => 4,
                "GENERAL_SHIELDWALL_DRILLS" or "GENERAL_LEGION_DISCIPLINE" => 1,
                "GENERAL_RUNE_RESONANCE" => 8, _ => 2 };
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
            "GENERAL_SMART_TARGETING" => ModelDb.Power<GeneralSmartTargetingPower>(),
            "GENERAL_QUIVER_SUPPLIES" => ModelDb.Power<GeneralObsidianPower>(),
            "GENERAL_SHIELDWALL_DRILLS" => ModelDb.Power<GeneralFineArmorPower>(),
            "GENERAL_RUNE_RESONANCE" => ModelDb.Power<GeneralMagicPower>(),
            "GENERAL_LEGION_DISCIPLINE" => ModelDb.Power<GeneralMoonBladePower>(),
            "GENERAL_BATTLEFIELD_ACADEMY" => ModelDb.Power<GeneralBloodlettingPower>(),
            "GENERAL_KINGDOM_BANNER" => ModelDb.Power<GeneralEnchantedArmorPower>(),
            "GENERAL_SPELL_COORDINATION" => ModelDb.Power<GeneralRestockPower>(),
            "GENERAL_UNITED_FRONT" => ModelDb.Power<GeneralUnitedFrontPower>(),
            "GENERAL_ROYAL_ARSENAL" => ModelDb.Power<GeneralKnowledgePower>(),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        var amount = id switch { "GENERAL_KINGDOM_BANNER" => upgraded ? 4 : 3,
            "GENERAL_SHIELDWALL_DRILLS" or "GENERAL_LEGION_DISCIPLINE" => upgraded ? 4 : 3,
            "GENERAL_ROYAL_ARSENAL" => upgraded ? 100 : 50, _ => 1 };
        if (id == "GENERAL_HERO_ROTATION" && player.Creature.HasPower<GeneralDualHeroPower>()) return;
        if (id == "GENERAL_SMART_TARGETING" && player.Creature.HasPower<GeneralSmartTargetingPower>()) return;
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
        && cardSource?.Owner.Creature == Owner && cardSource.Keywords.Contains(GeneralSpellKeywords.Spell) ? 8 * Amount : 0;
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

public sealed class GeneralSmartTargetingPower : GeneralPassivePower { public override string CardId => "GENERAL_SMART_TARGETING"; }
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
    protected override string PowerText => GeneralLocalization.Text("passive.enchantedArmor");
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
public sealed class GeneralUnitedFrontPower : GeneralPassivePower
{
    public override string CardId => "GENERAL_UNITED_FRONT";
    public static async Task Trigger(PlayerChoiceContext context, Player player, GeneralTowerKind kind)
    {
        if (player.Creature.GetPower<GeneralUnitedFrontPower>() is not { } power || !player.Creature.IsAlive) return;
        var state = player.Creature.CombatState;
        var count = power.Amount;
        for (var i = 0; i < count && player.Creature.IsAlive && player.Creature.CombatState == state; i++)
            await GeneralTowerCmd.Act(context, player, kind);
    }
}

public sealed class GeneralKnowledgePower : GeneralPassivePower
{
    public override string CardId => "GENERAL_ROYAL_ARSENAL";
    public override PowerStackType StackType => PowerStackType.Single;
    protected override string PowerText => GeneralLocalization.Text("passive.knowledge");
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? play)
        => target?.Side == CombatSide.Enemy && target.CombatState == Owner.CombatState
            && (dealer == Owner || dealer?.PetOwner == Owner.Player)
            && !props.HasFlag(GeneralTowerDamage.AlreadyScaled) ? 1m + Amount / 100m : 1m;
}

using BaseLib.Abstracts;
using Godot;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Powers;
using KingdomGeneral.Powers;

namespace KingdomGeneral.Soldiers;

public abstract class GeneralSoldier : CustomMonsterModel, ILocalizationProvider
{
    private decimal _pendingBlock;
    private bool _redirected;
    internal void ResetDamageRedirect() => _redirected = false;
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        // v0.114 calculates every redirected receiver before applying callbacks.
        // The later calculation for the owner must not erase this soldier's shield.
        if (target != Creature) return amount;
        var blocked = _redirected && dealer?.Side == CombatSide.Enemy && props.IsPoweredAttack() && !props.HasFlag(ValueProp.Unblockable)
            ? Math.Min(amount, Creature.Block) : 0;
        if (timing == DamagePreviewTiming.None) _pendingBlock = blocked;
        return amount - blocked;
    }
    public override Task AfterModifyingHpLostAfterOsty()
    {
        if (_pendingBlock > 0) Creature.DamageBlockInternal(_pendingBlock, ValueProp.Move);
        _pendingBlock = 0;
        _redirected = false;
        return Task.CompletedTask;
    }
    public abstract int BaseAttackDamage { get; }
    public virtual int AttackHits => 1;
    public int AttackBonus { get; private set; }
    public int AttackDamage => BaseAttackDamage + AttackBonus;
    public int PreviewAttackDamage
    {
        get
        {
            var damage = this is GeneralPaladin paladin ? paladin.NextAttackDamage : AttackDamage;
            if (!IsMutable) return damage;
            damage += Creature.GetPowerAmount<StrengthPower>();
            damage += Creature.PetOwner?.Creature.GetPowerAmount<GeneralTurnTowerDamagePower>() ?? 0;
            damage += Creature.PetOwner?.Creature.GetPowerAmount<GeneralArchitectPower>() ?? 0;
            var multiplier = 1m + (Creature.PetOwner?.Creature.GetPowerAmount<GeneralKnowledgePower>() ?? 0) / 100m;
            return (int)Math.Max(0, damage * multiplier);
        }
    }
    public void AddAttackBonus(int amount) { AssertMutable(); AttackBonus += amount; }
    protected abstract string LocalizationSection { get; }
    public string LocTable => "monsters";
    public List<(string, string)> Localization => GeneralLocalization.Load("monsters", LocalizationSection);
    public override string CustomAttackSfx => "event:/sfx/characters/ironclad/ironclad_attack";
    public override bool HasDeathSfx => false;
    // Runtime-built raster nodes have no .tscn to preload. Keep all native
    // intent assets while omitting the model's non-existent default scene.
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Where(path => path != VisualsPath);
    public override NCreatureVisuals CreateCustomVisuals() => GeneralSoldierAnimations.CreateVisuals(this);
    public override float DeathAnimLengthOverride => GeneralSoldierAnimations.DeathDuration(this);
    public override CreatureAnimator GenerateAnimator(MegaSprite controller) =>
        throw new InvalidOperationException("General soldiers use native raster SpriteFrames, not a Spine controller.");
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var idle = new MoveState("GENERAL_SOLDIER_IDLE", _ => Task.CompletedTask);
        idle.FollowUpState = idle;
        return new MonsterMoveStateMachine([idle], idle);
    }
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext context,
        CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !Creature.IsAlive || Creature.PetOwner is not { } player
            || !participants.Contains(player.Creature) || !player.Creature.IsAlive) return;
        await GeneralSoldierCmd.Attack(context, Creature);
    }
    public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount,
        MegaCrit.Sts2.Core.ValueProps.ValueProp props, Creature? dealer)
    {
        var player = Creature.PetOwner;
        if (player is null || target != player.Creature || dealer?.Side != CombatSide.Enemy
            || !props.IsPoweredAttack() || !Creature.IsAlive || amount <= 0
            || GeneralSoldierCmd.Active(player).FirstOrDefault() != Creature) return target;
        _redirected = true;
        return Creature;
    }
}

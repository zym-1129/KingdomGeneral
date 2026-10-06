using BaseLib.Abstracts;
using Godot;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Soldiers;

public abstract class GeneralSoldier : CustomMonsterModel, ILocalizationProvider
{
    public abstract int AttackDamage { get; }
    public string AttackText
    {
        get
        {
            var text = new LocString("monsters", Id.Entry + ".attackLabel");
            text.Add("Damage", AttackDamage);
            return text.GetFormattedText();
        }
    }
    protected abstract string LocalizationSection { get; }
    public string LocTable => "monsters";
    public List<(string, string)> Localization => GeneralLocalization.Load("monsters", LocalizationSection);
    public override string CustomVisualPath => "res://scenes/creature_visuals/ironclad.tscn";
    public override string CustomAttackSfx => "event:/sfx/characters/ironclad/ironclad_attack";
    public override bool HasDeathSfx => false;
    public override NCreatureVisuals CreateCustomVisuals()
    {
        var visuals = ModelDb.Character<Ironclad>().CreateVisuals();
        visuals.Scale = Vector2.One * 0.35f;
        return visuals;
    }
    public override CreatureAnimator GenerateAnimator(MegaSprite controller) =>
        ModelDb.Character<Ironclad>().GenerateAnimator(controller, Creature);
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
        return Creature;
    }
}

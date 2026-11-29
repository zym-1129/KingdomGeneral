using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace KingdomGeneral.Cards;

public abstract class GeneralMultiplayerCard(string id) : GeneralCard(id)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => DesignId == "GENERAL_ALLIANCE_OATH"
        ? [..base.CanonicalKeywords, GeneralSpellKeywords.Tower] : base.CanonicalKeywords;
    public override List<(string, string)> Localization =>
        [..base.Localization, ("selectionScreenPrompt", GeneralLocalization.Text("selection.emptyTower"))];
    protected override IEnumerable<DynamicVar> CanonicalVars => DesignId switch
    {
        "GENERAL_JOINT_CONSTRUCTION" => [new DynamicVar("Strength", 2)],
        "GENERAL_COVER_ROTATION" => [new BlockVar(12, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move), new DynamicVar("Blast", 8)],
        "GENERAL_SHARED_SUPPLIES" => [new HealVar(3)],
        "GENERAL_ALLIANCE_OATH" => [new DynamicVar("TowerDamage", 2)],
        _ => []
    };
    protected override void OnUpgrade()
    {
        base.OnUpgrade();
        switch (DesignId)
        {
            case "GENERAL_JOINT_CONSTRUCTION": DynamicVars["Strength"].UpgradeValueBy(1); break;
            case "GENERAL_COVER_ROTATION":
                DynamicVars.Block.UpgradeValueBy(4); DynamicVars["Blast"].UpgradeValueBy(4); break;
            case "GENERAL_SHARED_SUPPLIES": DynamicVars.Heal.UpgradeValueBy(2); break;
            case "GENERAL_ALLIANCE_OATH": DynamicVars["TowerDamage"].UpgradeValueBy(1); break;
        }
    }
    private Player? Ally(CardPlay play) => play.Target?.Player is { } player && player != Owner
        && player.Creature.IsAlive && player.Creature.CombatState == CombatState
        && CombatState!.Players.Contains(player) ? player : null;

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (CombatState is null || !Owner.Creature.IsAlive) return;
        if (TargetType == TargetType.AnyAlly)
        {
            var ally = Ally(play);
            if (ally is null) return;
            GeneralHeroSkillAudio.PlayCast(this, play);
            switch (DesignId)
            {
                case "GENERAL_JOINT_CONSTRUCTION":
                    await PowerCmd.Apply<StrengthPower>(context, ally.Creature, DynamicVars["Strength"].BaseValue, Owner.Creature, this);
                    foreach (var soldier in GeneralSoldierCmd.Active(Owner).ToArray())
                    {
                        await PowerCmd.Apply<StrengthPower>(context, soldier, 1, Owner.Creature, this);
                        await GeneralSoldierPresentation.RefreshAttackIntent(soldier);
                    }
                    break;
                case "GENERAL_COVER_ROTATION":
                    await CreatureCmd.GainBlock(ally.Creature, DynamicVars.Block, play);
                    await PowerCmd.Apply<GeneralBlackAegisPower>(context, ally.Creature, DynamicVars["Blast"].BaseValue, Owner.Creature, this);
                    break;
                case "GENERAL_SHARED_SUPPLIES":
                    await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
                    if (ally.Creature.IsAlive) await CreatureCmd.Heal(ally.Creature, DynamicVars.Heal.BaseValue);
                    foreach (var soldier in GeneralSoldierCmd.Active(Owner).ToArray())
                        await CreatureCmd.Heal(soldier, DynamicVars.Heal.BaseValue);
                    break;
            }
            return;
        }
        GeneralHeroSkillAudio.PlayCast(this, play);
        // Each recipient needs a separate native branch. One branch cannot
        // change owners repeatedly, and a power card may leave its combat pile
        // while another player's choice is pending: capture the combat itself.
        var state = CombatState;
        foreach (var player in state.Players.ToArray())
        {
            if (!player.Creature.IsAlive || player.Creature.CombatState != state) continue;
            if (DesignId == "GENERAL_BATTLEFIELD_COOPERATION")
                await GeneralSoldierCmd.Summon(context, player, 3);
            else if (DesignId == "GENERAL_ALLIANCE_OATH")
            {
                var branch = new BranchingPlayerChoiceContext(this, LocalContext.NetId ?? Owner.NetId, context);
                branch.PushModel(this);
                await branch.AssignTaskAndWaitForPauseOrCompletion(BuildForPlayer(branch, player, state));
            }
        }
    }
    private async Task BuildForPlayer(PlayerChoiceContext context, Player player, ICombatState state)
    {
        var options = GeneralTowerCmd.Choices(player).Where(option => GeneralTowerCmd.Get(player, option.Kind) is null).ToArray();
        GeneralTowerKind? selectedKind = null;
        if (options.Length > 0)
        {
            var selected = (await CardSelectCmd.FromSimpleGrid(context, options.Select(option => option.Card).ToArray(),
                player, new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
            if (selected is not null && player.Creature.IsAlive && player.Creature.CombatState == state)
            {
                var kind = options.Single(option => option.Card == selected).Kind;
                if (GeneralTowerCmd.Get(player, kind) is null)
                {
                    await GeneralTowerCmd.BuildWithAudio(context, player, kind, this);
                    selectedKind = kind;
                }
            }
        }
        if (!player.Creature.IsAlive || player.Creature.CombatState != state) return;
        await PowerCmd.Apply<GeneralArchitectPower>(context, player.Creature, DynamicVars["TowerDamage"].BaseValue, Owner.Creature, this);
        if (player == Owner && selectedKind is { } tower)
            await GeneralUnitedFrontPower.Trigger(context, player, tower);
    }
}

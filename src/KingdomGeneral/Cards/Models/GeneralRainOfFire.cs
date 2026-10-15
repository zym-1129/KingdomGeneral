using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralRainOfFire : GeneralSpellCard
{
    public GeneralRainOfFire() : base("GENERAL_RAIN_OF_FIRE") { }
    public override int CooldownTurns => 3;
    protected override CardKeyword CooldownKeyword => GeneralSpellKeywords.Cooldown3;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(14m, ValueProp.Move), new DynamicVar("Burn", 4m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<GeneralBurnPower>(DynamicVars["Burn"].IntValue)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var state = CombatState;
        if (state is null) return;
        GeneralSpellAudio.PlayCast(this, play);
        await GeneralCombatEffects.PlayCard(this, play);
        var targets = state.GetOpponentsOf(Owner.Creature).ToArray();
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play)
            .TargetingAllOpponents(state).WithHitFx("vfx/vfx_attack_slash").Execute(context);
        foreach (var target in targets.Where(target => target.IsAlive))
            await PowerCmd.Apply<GeneralBurnPower>(context, target,
                DynamicVars["Burn"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        base.OnUpgrade();
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars["Burn"].UpgradeValueBy(2m);
    }
}

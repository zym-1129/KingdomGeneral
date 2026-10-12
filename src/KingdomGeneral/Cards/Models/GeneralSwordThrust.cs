using KingdomGeneral.Powers;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Cards.Models;

public sealed class GeneralSwordThrust : GeneralCard
{
    public GeneralSwordThrust() : base("GENERAL_SWORD_THRUST") { }

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8m, ValueProp.Move), new DynamicVar("Bleed", 3m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<GeneralBleedPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        GeneralTowerSkillAudio.PlayUpgrade(this, cardPlay);
        await GeneralCombatEffects.PlayCard(this, cardPlay);
        var target = cardPlay.Target;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        if (target.IsAlive)
            await PowerCmd.Apply<GeneralBleedPower>(choiceContext, target,
                DynamicVars["Bleed"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        base.OnUpgrade();
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["Bleed"].UpgradeValueBy(1m);
    }
}

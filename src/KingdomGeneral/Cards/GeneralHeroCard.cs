using Godot;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace KingdomGeneral.Cards;

public abstract class GeneralHeroCard(string id) : GeneralCard(id)
{
    public abstract GeneralHero Hero { get; }
    public override Texture2D CustomPortrait => GeneralHeroPortraits.GetPortrait(Hero);
    public GeneralHeroSpec Spec => GeneralHeroSpec.For(Hero);
    public override IEnumerable<CardKeyword> CanonicalKeywords => [..base.CanonicalKeywords, GeneralSpellKeywords.Hero];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(Spec.Damage, Hero == GeneralHero.Veznan ? ValueProp.Move | ValueProp.Unblockable : ValueProp.Move),
        new BlockVar(Spec.Block, ValueProp.Move), new DynamicVar("Draw", Spec.Draw),
        new DynamicVar("Poison", Spec.Poison), new DynamicVar("Weak", Spec.Weak),
        new DynamicVar("Burn", Spec.Burn), new DynamicVar("Heal", Spec.Heal), new DynamicVar("Strength", Spec.Strength)
    ];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [HoverTipFactory.FromPower(GeneralHeroCmd.Prototype(Hero))];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var state = CombatState;
        if (state is null || !Owner.Creature.IsAlive) return;
        if (play.IsFirstInSeries && GeneralHeroCmd.Has(Owner, Hero)) GeneralHeroAudio.PlayTaunt(Owner, Hero);
        var targets = TargetType == TargetType.AllEnemies ? state.GetOpponentsOf(Owner.Creature).ToArray()
            : play.Target is { } target ? new[] { target } : [];
        if (Spec.Damage > 0 && targets.Length > 0)
        {
            var attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play)
                .WithHitCount(Spec.Hits).WithHitFx("vfx/vfx_attack_slash");
            if (TargetType == TargetType.AllEnemies) attack.TargetingAllOpponents(state);
            else attack.Targeting(targets[0]);
            await attack.Execute(context);
        }
        if (Spec.Block > 0 && Owner.Creature.IsAlive)
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        // Self-targeting heroes such as Elora still debuff every enemy.
        if (Spec.Weak > 0) targets = state.GetOpponentsOf(Owner.Creature).ToArray();
        foreach (var enemy in targets.Where(enemy => enemy.IsAlive))
        {
            if (Spec.Poison > 0) await PowerCmd.Apply<PoisonPower>(context, enemy, DynamicVars["Poison"].BaseValue, Owner.Creature, this);
            if (Spec.Weak > 0) await PowerCmd.Apply<WeakPower>(context, enemy, DynamicVars["Weak"].BaseValue, Owner.Creature, this);
            if (Spec.Burn > 0) await PowerCmd.Apply<GeneralBurnPower>(context, enemy, DynamicVars["Burn"].BaseValue, Owner.Creature, this);
        }
        if (Spec.Heal > 0)
            foreach (var soldier in GeneralSoldierCmd.Active(Owner))
                await CreatureCmd.Heal(soldier, DynamicVars["Heal"].BaseValue);
        if (Spec.Strength > 0)
            foreach (var soldier in GeneralSoldierCmd.Active(Owner))
            {
                await PowerCmd.Apply<StrengthPower>(context, soldier, DynamicVars["Strength"].BaseValue, Owner.Creature, this);
                await GeneralSoldierPresentation.RefreshAttackIntent(soldier);
            }
        if (Spec.Draw > 0) await CardPileCmd.Draw(context, DynamicVars["Draw"].BaseValue, Owner);
        if (Hero == GeneralHero.Denas) await GeneralSoldierCmd.Summon(context, Owner, 3);
        await GeneralHeroCmd.Switch(context, Owner, Hero, this, play);
    }

    protected override void OnUpgrade()
    {
        base.OnUpgrade();
        if (Spec.UpDamage != Spec.Damage) DynamicVars.Damage.UpgradeValueBy(Spec.UpDamage - Spec.Damage);
        if (Spec.UpBlock != Spec.Block) DynamicVars.Block.UpgradeValueBy(Spec.UpBlock - Spec.Block);
        foreach (var (name, value) in new[] { ("Draw", Spec.UpDraw - Spec.Draw), ("Poison", Spec.UpPoison - Spec.Poison),
            ("Weak", Spec.UpWeak - Spec.Weak), ("Burn", Spec.UpBurn - Spec.Burn), ("Heal", Spec.UpHeal - Spec.Heal), ("Strength", Spec.UpStrength - Spec.Strength) })
            if (value != 0) DynamicVars[name].UpgradeValueBy(value);
    }
}

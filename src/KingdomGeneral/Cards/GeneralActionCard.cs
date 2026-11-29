using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Hooks;

namespace KingdomGeneral.Cards;

// Shared execution for ordinary cards. Concrete models keep their stable IDs.
// Only actual spells enter the cooldown pile; ordinary cards have cooldown zero.
public abstract class GeneralActionCard(string id) : GeneralSpellCard(id)
{
    public GeneralActionSpec Spec => GeneralActionSpec.For(DesignId);
    public override List<(string, string)> Localization => [..base.Localization, ("selectionScreenPrompt", DesignId switch
    {
        "GENERAL_FOCUSED_MEDITATION" => GeneralLocalization.Text("selection.cooldown"),
        "GENERAL_ROYAL_RESERVES" => GeneralLocalization.Text("selection.study"),
        _ => GeneralLocalization.Text("selection.retrieve")
    })];
    public override int CooldownTurns => Spec.Cooldown;
    protected override CardKeyword CooldownKeyword => Spec.Cooldown switch
    { 1 => GeneralSpellKeywords.Cooldown1, 3 => GeneralSpellKeywords.Cooldown3, 4 => GeneralSpellKeywords.Cooldown4, _ => GeneralSpellKeywords.Cooldown2 };
    public override IEnumerable<CardKeyword> CanonicalKeywords => Spec.Tower
        ? [..base.CanonicalKeywords, GeneralSpellKeywords.Tower] : base.CanonicalKeywords;
    protected override IEnumerable<DynamicVar> CanonicalVars
    {
        get
        {
            yield return new DamageVar(Spec.Damage, ValueProp.Move);
            yield return new BlockVar(Spec.Block, ValueProp.Move);
            yield return new DynamicVar("Draw", Spec.Draw);
            if (DesignId == "GENERAL_SUPPLY_LINE") yield return new BlockVar("NextTurnBlock", 6, ValueProp.Move);
        }
    }
    private int V(int normal, int upgraded) => IsUpgraded ? upgraded : normal;
    protected override void OnUpgrade()
    {
        base.OnUpgrade();
        if (Spec.UpDamage != Spec.Damage) DynamicVars.Damage.UpgradeValueBy(Spec.UpDamage - Spec.Damage);
        if (Spec.UpBlock != Spec.Block) DynamicVars.Block.UpgradeValueBy(Spec.UpBlock - Spec.Block);
        if (Spec.UpDraw != Spec.Draw) DynamicVars["Draw"].UpgradeValueBy(Spec.UpDraw - Spec.Draw);
        if (DesignId == "GENERAL_SUPPLY_LINE") DynamicVars["NextTurnBlock"].UpgradeValueBy(2);
    }
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (CombatState is null || !Owner.Creature.IsAlive) return;
        GeneralSpellAudio.PlayCast(this, play);
        GeneralTowerSkillAudio.PlayUpgrade(this, play);
        GeneralHeroSkillAudio.PlayCast(this, play);
        await GeneralCombatEffects.PlayCard(this, play);
        var target = play.Target;
        var troops = GeneralSoldierCmd.Active(Owner).ToArray();
        var hits = DesignId switch
        {
            "GENERAL_ARROW_VOLLEY" or "GENERAL_ANTI_CAVALRY" or "GENERAL_BUILD_ARCHERS" or "GENERAL_SOUL_IMPACT" => 2,
            "GENERAL_REPEATING_CROSSBOW" => V(5, 6),
            "GENERAL_BRAVE_CHARGE" => troops.Length * V(2, 3),
            "GENERAL_DRAGON_BREATH" => 5,
            "GENERAL_THUNDER_STRIKE" => V(3, 4),
            "GENERAL_FOUR_FRONT_ASSAULT" => 3,
            "GENERAL_RAIN_OF_ARROWS" => Owner.Creature.GetPower<GeneralArcherTowerPower>()?.Level ?? 0,
            _ => 1
        };
        if (Spec.Damage > 0)
        {
            var damage = DynamicVars.Damage.BaseValue;
            if (DesignId == "GENERAL_FOREST_AMBUSH" && target?.Monster?.IntendsToAttack == false) damage += V(6, 8);
            await Attack(context, play, damage, hits, target, DesignId == "GENERAL_BUILD_ARCHERS" || TargetType == TargetType.RandomEnemy);
        }
        if (DesignId == "GENERAL_FROZEN_FRONT" && target is { IsAlive: true })
            await Attack(context, play, target.MaxHp * V(10, 15) / 100m, 1, target);
        decimal nextTurnBlock = 0;
        if (Spec.Block > 0)
        {
            // Snapshot both block values from the same play-time state. Unlike
            // DodgeAndRoll, this card has different immediate/deferred bases.
            // Read before immediate block consumes any first-card bonuses.
            if (DesignId == "GENERAL_SUPPLY_LINE")
                nextTurnBlock = Math.Max(0, Hook.ModifyBlock(CombatState, Owner.Creature,
                    DynamicVars["NextTurnBlock"].BaseValue, ValueProp.Move, this, play, out _));
            var amount = DynamicVars.Block.BaseValue;
            var grants = DesignId == "GENERAL_HOLD_THE_LINE" ? 1 + troops.Length : 1;
            for (var i = 0; i < grants; i++)
                await CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Move, play);
        }
        switch (DesignId)
        {
            case "GENERAL_ARROW_VOLLEY": await Arrow(context, V(1, 2)); break;
            case "GENERAL_SHIELD_BASH":
                foreach (var troop in troops)
                { await PowerCmd.Apply<StrengthPower>(context, troop, V(3, 4), Owner.Creature, this); await GeneralSoldierPresentation.RefreshAttackIntent(troop); } break;
            case "GENERAL_FOCUS_FIRE": await Debuff<VulnerablePower>(context, target, V(2, 3)); break;
            case "GENERAL_ANTI_CAVALRY": await Command(context, troops); break;
            case "GENERAL_AIR_FIRST":
                if (Owner.Creature.GetPower<GeneralMageTowerPower>() is { } mage) await mage.Act(context); break;
            case "GENERAL_BUILD_ARCHERS": await Build(context, GeneralTowerKind.Archers, play.IsFirstInSeries); break;
            case "GENERAL_BUILD_BARRACKS": await Build(context, GeneralTowerKind.Barracks, play.IsFirstInSeries); break;
            case "GENERAL_BUILD_MAGES":
                await CardPileCmd.Draw(context, DynamicVars["Draw"].BaseValue, Owner);
                await Build(context, GeneralTowerKind.Mages, play.IsFirstInSeries); break;
            case "GENERAL_BUILD_ARTILLERY": await Build(context, GeneralTowerKind.Artillery, play.IsFirstInSeries); break;
            case "GENERAL_FIELD_SUPPLIES": await PlayerCmd.GainEnergy(troops.Length, Owner); break;
            case "GENERAL_REINFORCEMENTS":
                for (var i = 0; i < V(1, 2); i++) await GeneralSoldierCmd.Summon(context, Owner, 1); break;
            case "GENERAL_RALLY":
                await Command(context, troops, target, 2);
                if (GeneralHeroCmd.All(Owner).Count > 0) await CardPileCmd.Draw(context, V(1, 2), Owner); break;
            case "GENERAL_ARTILLERY_COVER":
                await AllDebuff<GeneralBurnPower>(context, V(4, 6) + (Owner.Creature.HasPower<GeneralArtilleryTowerPower>() ? V(2, 3) : 0)); break;
            case "GENERAL_ICE_LANCE": await Debuff<WeakPower>(context, target, 2); break;
            case "GENERAL_SOUL_IMPACT": await AllDebuff<StrengthPower>(context, -V(1, 2)); break;
            case "GENERAL_EMERGENCY_BUILD":
                foreach (var troop in troops) await CreatureCmd.GainMaxHp(troop, V(6, 8)); break;
            case "GENERAL_ROTATE_GUARDS":
                await Retrieve(context, Owner.PlayerCombatState!.DiscardPile.Cards.ToArray(), V(1, 2)); break;
            case "GENERAL_SCOUT_REPORT": await PowerCmd.Apply<VigorPower>(context, Owner.Creature, V(2, 3), Owner.Creature, this); break;
            case "GENERAL_SUPPLY_LINE":
                await PowerCmd.Apply<GeneralNextTurnBlockPower>(context, Owner.Creature, nextTurnBlock, Owner.Creature, this); break;
            case "GENERAL_FOCUSED_MEDITATION":
                var cooling = GeneralCooldownPile.For(Owner)!.Cards.OfType<GeneralSpellCard>().Where(c => c.RemainingCooldown > 1).Cast<CardModel>().ToArray();
                foreach (var card in await Select(context, cooling, 1))
                    ((GeneralSpellCard)card).RemainingCooldown = Math.Max(1, ((GeneralSpellCard)card).RemainingCooldown - V(1, 2)); break;
            case "GENERAL_QUICK_CAST":
                var count = Enum.GetValues<GeneralTowerKind>().Count(k => GeneralTowerCmd.Get(Owner, k) is not null);
                await PlayerCmd.GainEnergy(count, Owner); await CardPileCmd.Draw(context, count + V(0, 1), Owner); break;
            case "GENERAL_RUNE_SHIELD": await PowerCmd.Apply<GeneralTurnTowerDamagePower>(context, Owner.Creature, V(4, 6), Owner.Creature, this); break;
            case "GENERAL_HOLY_AEGIS": await AllDebuff<WeakPower>(context, V(2, 3)); break;
            case "GENERAL_STOP_CLICKING_SHEEP":
                await CreatureCmd.Damage(context, Owner.Creature, 2, ValueProp.Unpowered | ValueProp.Unblockable, null, this, play); break;
            case "GENERAL_ANOTHER_WAVE":
                await PlayerCmd.GainEnergy(V(2, 3), Owner); await AllDebuff<StrengthPower>(context, 1); break;
            case "GENERAL_GARRISON":
                foreach (var troop in troops)
                { await CreatureCmd.Heal(troop, V(3, 5)); await CreatureCmd.GainBlock(troop, V(3, 5), ValueProp.Unpowered, null); } break;
            case "GENERAL_HELLFIRE_PILLAR":
                await AllDebuff<WeakPower>(context, V(2, 3)); await AllDebuff<GeneralBurnPower>(context, V(4, 6)); break;
            case "GENERAL_FINISHING_FIRE": await Arrow(context, V(4, 5)); await AllDebuff<WeakPower>(context, V(2, 3)); break;
            case "GENERAL_FOR_THE_KINGDOM":
                await PowerCmd.Apply<GeneralTurnTowerDamagePower>(context, Owner.Creature, V(6, 8), Owner.Creature, this);
                for (var i = 0; i < 2; i++)
                    foreach (var kind in Enum.GetValues<GeneralTowerKind>()) await GeneralTowerCmd.Act(context, Owner, kind);
                break;
            case "GENERAL_EMERGENCY_MOBILIZATION":
                foreach (var type in new[] { CardType.Attack, CardType.Skill, CardType.Power })
                    await Retrieve(context, Owner.PlayerCombatState!.DrawPile.Cards.Where(c => c.Type == type).ToArray(), 1); break;
            case "GENERAL_TIME_DISPATCH":
                foreach (var spell in Owner.PlayerCombatState!.DrawPile.Cards.Concat(Owner.PlayerCombatState.DiscardPile.Cards)
                    .Concat(GeneralCooldownPile.For(Owner)!.Cards).Where(c => c.Keywords.Contains(GeneralSpellKeywords.Spell)).ToArray())
                { if (spell is GeneralSpellCard coolingSpell) coolingSpell.RemainingCooldown = 0; spell.EnergyCost.AddThisTurn(-V(1, 2)); await CardPileCmd.Add(spell, PileType.Hand); }
                await GeneralCooldownPower.Synchronize(context, Owner); break;
            case "GENERAL_WE_CAN_HOLD":
                await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, 3, Owner.Creature, this);
                await PowerCmd.Apply<DexterityPower>(context, Owner.Creature, 3, Owner.Creature, this);
                for (var i = 0; i < 3; i++) await GeneralTowerCmd.Act(context, Owner, GeneralTowerKind.Barracks);
                await Command(context, GeneralSoldierCmd.Active(Owner).ToArray(), times: 2); break;
            case "GENERAL_REBUILD_LINE":
                await PlayerCmd.LoseGold(Math.Min(6, Owner.Gold), Owner);
                for (var i = 0; i < 3; i++) await GeneralSoldierCmd.Summon(context, Owner, V(1, 2)); break;
            case "GENERAL_ROYAL_RESERVES":
                foreach (var spell in await Select(context, Owner.PlayerCombatState!.Hand.Cards.Where(c => c != this && c.Keywords.Contains(GeneralSpellKeywords.Spell)).ToArray(), 1))
                {
                    spell.EnergyCost.SetThisCombat(0);
                    if (spell is GeneralSpellCard coolingSpell) coolingSpell.ReduceCooldownThisCombat(1);
                } break;
            default:
                if (Type == CardType.Power) await GeneralPassivePower.Apply(context, Owner, DesignId, IsUpgraded, this);
                break;
        }
        if (Spec.Draw > 0 && DesignId != "GENERAL_BUILD_MAGES") await CardPileCmd.Draw(context, DynamicVars["Draw"].BaseValue, Owner);
        if (DesignId == "GENERAL_TACTICAL_RETREAT")
        {
            var discard = await CardSelectCmd.FromHandForDiscard(context, Owner,
                new CardSelectorPrefs(CardSelectorPrefs.DiscardSelectionPrompt, Math.Min(2, Owner.PlayerCombatState!.Hand.Cards.Count)), null, this);
            await CardCmd.Discard(context, discard);
        }
    }
    private async Task Attack(PlayerChoiceContext context, CardPlay play, decimal amount, int hits, Creature? target, bool random = false)
    {
        if (hits <= 0) return;
        if (random)
        {
            for (var i = 0; i < hits; i++)
                if (GeneralTowerCmd.RandomEnemy(Owner.Creature) is { } enemy)
                {
                    await GeneralCombatEffects.PlayResolvedTarget(this, enemy);
                    await DamageCmd.Attack(amount).FromCard(this, play).Targeting(enemy).Execute(context);
                }
        }
        else
        {
            var attack = DamageCmd.Attack(amount).FromCard(this, play).WithHitCount(hits);
            if (TargetType == TargetType.AllEnemies || DesignId == "GENERAL_BUILD_ARTILLERY") attack.TargetingAllOpponents(CombatState!);
            else if (target is { IsAlive: true }) attack.Targeting(target);
            else return;
            await attack.Execute(context);
        }
    }
    private async Task Build(PlayerChoiceContext context, GeneralTowerKind kind, bool audio)
    {
        if (audio) await GeneralTowerCmd.BuildWithAudio(context, Owner, kind, this);
        else await GeneralTowerCmd.Build(context, Owner, kind, this);
        await GeneralUnitedFrontPower.Trigger(context, Owner, kind);
    }
    private async Task Arrow(PlayerChoiceContext context, int times)
    { for (var i = 0; i < times; i++) if (Owner.Creature.GetPower<GeneralArcherTowerPower>() is { } arrow) await arrow.Act(context); }
    private static async Task Command(PlayerChoiceContext context, IEnumerable<Creature> troops, Creature? target = null, int times = 1)
    { foreach (var troop in troops) for (var i = 0; i < times; i++) await GeneralSoldierCmd.Attack(context, troop, target); }
    private async Task Debuff<T>(PlayerChoiceContext context, Creature? target, int amount) where T : PowerModel
    { if (target is { IsAlive: true } && target.CombatState == CombatState) await PowerCmd.Apply<T>(context, target, amount, Owner.Creature, this); }
    private async Task AllDebuff<T>(PlayerChoiceContext context, int amount) where T : PowerModel
    { foreach (var enemy in GeneralTowerDamage.Enemies(Owner.Creature)) await Debuff<T>(context, enemy, amount); }
    private Task<IEnumerable<CardModel>> Select(PlayerChoiceContext context, IReadOnlyList<CardModel> cards, int max) => cards.Count == 0
        ? Task.FromResult<IEnumerable<CardModel>>([])
        : CardSelectCmd.FromSimpleGrid(context, cards, Owner, new CardSelectorPrefs(SelectionScreenPrompt, 0, Math.Min(max, cards.Count)));
    private async Task Retrieve(PlayerChoiceContext context, IReadOnlyList<CardModel> cards, int max)
    { foreach (var card in await Select(context, cards, max)) await CardPileCmd.Add(card, PileType.Hand); }
}

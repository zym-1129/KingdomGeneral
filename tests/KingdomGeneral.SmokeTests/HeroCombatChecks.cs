using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;

internal static class HeroCombatChecks
{
    public static async Task<int> Run()
    {
        var previous = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = 1;
        try { return await RunCore(); }
        finally { MegaCrit.Sts2.Core.Context.LocalContext.NetId = previous; }
    }
    private static async Task<int> RunCore()
    {
        var cases = 0;
        var context = new ThrowingPlayerChoiceContext();
        using var selection = MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new FirstSelector());
        // Independent instant-effect oracle, not read from the implementation.
        var expected = new[] {
            (GeneralHero.Gerald,0,0,1,8,10,0,0,0,0,0,0),
            (GeneralHero.GeraldBeyond,0,0,1,12,15,0,0,0,0,0,0),
            (GeneralHero.Alleria,9,12,1,0,0,0,0,0,0,0,0),
            (GeneralHero.Alric,7,7,1,7,7,0,0,0,0,0,0),
            (GeneralHero.Eridan,6,8,2,0,0,0,0,0,0,0,0),
            (GeneralHero.Asra,10,12,1,0,0,0,0,3,4,0,0),
            (GeneralHero.Elora,0,0,1,7,10,0,0,0,0,0,0),
            (GeneralHero.Magnus,0,0,1,0,0,2,3,0,0,0,0),
            (GeneralHero.Eiskalt,24,24,1,0,0,0,0,0,0,0,0),
            (GeneralHero.Bonehart,20,28,1,0,0,0,0,0,0,0,0),
            (GeneralHero.Nyru,0,0,1,10,12,1,2,0,0,0,0),
            (GeneralHero.Veznan,20,28,1,0,0,0,0,0,0,0,0),
            (GeneralHero.Dianyun,0,0,1,7,10,0,0,0,0,0,0),
            (GeneralHero.TenShi,8,10,1,0,0,0,0,0,0,4,5),
            (GeneralHero.Wilbur,3,4,4,0,0,0,0,0,0,0,0),
            (GeneralHero.Ashbite,12,16,1,0,0,0,0,0,0,4,6),
            (GeneralHero.Nivus,0,0,1,0,0,2,3,0,0,0,0),
            (GeneralHero.Denas,0,0,1,12,16,0,0,0,0,0,0)
        };
        var models = ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().AllCards.OfType<GeneralHeroCard>().ToArray();
        Check(models.Length == 18, "17 normal heroes plus transcendent Gerald");
        foreach (var row in expected)
        foreach (var upgraded in new[] { false, true })
        {
            var (s,p,e) = SpellCombatChecks.MakeCombat();
            var other = SpellCombatChecks.AddEnemy(s);
            var card = (GeneralHeroCard)s.CreateCard(models.Single(c => c.Hero == row.Item1), p);
            for (var i = 0; i < 5; i++) p.PlayerCombatState!.DrawPile.AddInternal(s.CreateCard(ModelDb.Card<GeneralStrike>(), p));
            Creature? soldier = null;
            if (card.Hero == GeneralHero.Dianyun)
            { soldier = await GeneralSoldierCmd.Summon(context,p,3); soldier!.SetCurrentHpInternal(1); }
            if (card.Hero == GeneralHero.Veznan) { e.GainBlockInternal(50); other.GainBlockInternal(50); }
            if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
            await Cast(card,e);
            var damage = (upgraded ? row.Item3 : row.Item2) * row.Item4;
            Check(e.CurrentHp == 100-damage && p.Creature.Block == (upgraded ? row.Item6 : row.Item5), $"{card.Hero} instant damage/block {upgraded}");
            Check(other.CurrentHp == 100-(card.TargetType==TargetType.AllEnemies ? damage : 0), $"{card.Hero} target scope {upgraded}");
            Check(p.PlayerCombatState!.Hand.Cards.Count == (upgraded ? row.Item8 : row.Item7), $"{card.Hero} draw {upgraded}");
            Check(e.GetPowerAmount<PoisonPower>() == (upgraded ? row.Item10 : row.Item9)
                && e.GetPowerAmount<GeneralBurnPower>() == (upgraded ? row.Item12 : row.Item11), $"{card.Hero} instant poison/burn {upgraded}");
            if (card.Hero==GeneralHero.Elora) Check(e.GetPowerAmount<WeakPower>()==(upgraded?2:1) && other.GetPowerAmount<WeakPower>()==(upgraded?2:1), "Elora all-enemy Weak");
            if (card.Hero==GeneralHero.Dianyun) Check(soldier!.CurrentHp==(upgraded?5:4) && p.Creature.CurrentHp==75, "Dianyun heals soldiers only");
            if (card.Hero==GeneralHero.Denas) Check(GeneralSoldierCmd.Active(p).Single().MaxHp==5
                && GeneralSoldierCmd.Active(p).Single().GetPowerAmount<StrengthPower>()==0
                && ((GeneralSoldier)GeneralSoldierCmd.Active(p).Single().Monster!).AttackDamage==3, "Denas entry knight not retroactively enhanced");
            Check(GeneralHeroCmd.Active(p)?.Hero==card.Hero && p.Creature.Powers.OfType<GeneralHeroPower>().Count()==1, "Exactly one named Power");
        }
        var (state,player,enemy)=SpellCombatChecks.MakeCombat();
        await Set(GeneralHero.Alleria);
        await PowerCmd.Apply<StrengthPower>(context,player.Creature,50,null,null);
        await PowerCmd.Apply<WeakPower>(context,player.Creature,2,null,null);
        await PowerCmd.Apply<VulnerablePower>(context,enemy,2,null,null);
        enemy.GainBlockInternal(2);
        await Played(New<GeneralStrike>());
        Check(enemy.CurrentHp==93 && enemy.Block==0,"Alleria passive ignores strength/weak, accepts vulnerable and block");
        await Played(New<GeneralStrike>()); Check(enemy.CurrentHp==93,"Alleria once per turn");
        await Set(GeneralHero.Magnus); await Set(GeneralHero.Alleria); await Played(New<GeneralStrike>());
        Check(enemy.CurrentHp==93,"Returning hero does not refresh once per turn");
        await Start(); await Played(New<GeneralStrike>()); Check(enemy.CurrentHp==84,"Owner start resets hero turn history");
        await Set(GeneralHero.Alric); await Played(New<GeneralDefend>()); await Set(GeneralHero.Magnus);
        await Played(New<GeneralStrike>()); await Set(GeneralHero.Alric);
        Check(GeneralSoldierCmd.Active(player).Count==0,"Inactive Alric does not count attacks");
        await Played(New<GeneralStrike>()); await Played(New<GeneralStrike>());
        var sand=GeneralSoldierCmd.Active(player).Single();
        Check(sand.Monster is GeneralDesertWarrior && sand.MaxHp==4 && ((GeneralSoldier)sand.Monster).AttackDamage==1,"Alric mixed cards summon one 4/1 desert warrior");
        await Start(); await Played(New<GeneralStrike>()); await Played(New<GeneralDefend>());
        Check(GeneralSoldierCmd.Active(player).Count==2,"Alric works in opposite order next turn");
        enemy.SetMaxHpInternal(1000); enemy.SetCurrentHpInternal(1000);
        await Set(GeneralHero.Eridan); await GeneralTowerCmd.Build(context,player,GeneralTowerKind.Archers,null);
        var archer=player.Creature.GetPower<GeneralArcherTowerPower>()!;
        var hp=enemy.CurrentHp; await archer.AfterCardPlayed(context,Play(New<GeneralStrike>(),enemy));
        Check(enemy.CurrentHp==hp-9,"Eridan I arrow adds four, ignores owner fifty Strength, accepts target Vulnerable");
        await Set(GeneralHero.Asra); await Played(New<GeneralStrike>(),enemy); await Played(New<GeneralStrike>(),enemy);
        Check(enemy.GetPowerAmount<PoisonPower>()==4,"Asra first attack target poison once");

        (state,player,enemy)=SpellCombatChecks.MakeCombat();
        await Set(GeneralHero.Gerald); player.Creature.GainBlockInternal(8);
        await CreatureCmd.Damage(context,player.Creature,11,ValueProp.Move,enemy,null,null);
        Check(enemy.CurrentHp==92 && player.Creature.CurrentHp==72,"Gerald reflects blocked eight, not health loss three");
        player.Creature.GainBlockInternal(10);
        await CreatureCmd.Damage(context,player.Creature,3,ValueProp.Unpowered|ValueProp.Unblockable,player.Creature,null,null);
        await CreatureCmd.Damage(context,player.Creature,3,ValueProp.Move,player.Creature,New<GeneralStrike>(),null);
        Check(enemy.CurrentHp==92,"Gerald excludes self costs, curses and self attacks");
        var ally=await GeneralSoldierCmd.Summon(context,player,1); var previous=player.Creature.CurrentHp;
        await CreatureCmd.Damage(context,player.Creature,10,ValueProp.Move,enemy,null,null);
        Check(enemy.CurrentHp==85 && player.Creature.CurrentHp==previous && ally!.IsDead,"Gerald reflects General block before soldier absorbs remainder");
        await Set(GeneralHero.Elora); await Played(New<GeneralRainOfFire>()); await Played(New<GeneralRainOfFire>());
        Check(enemy.GetPowerAmount<WeakPower>()==2,"Elora passive weak once");
        await Set(GeneralHero.Magnus); hp=enemy.CurrentHp; await Played(New<GeneralRainOfFire>());
        Check(enemy.CurrentHp==hp-18,"Magnus eighteen all-enemy damage after first spell");
        await Played(New<GeneralRainOfFire>()); Check(enemy.CurrentHp==hp-18,"Magnus subsequent spell no extra damage");

        (state,player,enemy)=SpellCombatChecks.MakeCombat();
        enemy.Monster!.SetUpForCombat(); enemy.Monster.RollMove([player.Creature]);
        await Set(GeneralHero.Eiskalt); var ice=GeneralHeroCmd.Active(player)!;
        await Hook.AfterEnergySpent(state,New<GeneralStrike>(),2); await Start();
        await Hook.AfterEnergySpent(state,New<GeneralStrike>(),0);
        Check(ice.EnergySpent==2 && !enemy.IsStunned,"Eiskalt energy persists across turns, zero ignored");
        await Hook.AfterEnergySpent(state,New<GeneralStrike>(),2);
        Check(ice.StunUsed && enemy.IsStunned,"Eiskalt real stun at four energy");
        await Set(GeneralHero.Eiskalt); Check(ReferenceEquals(ice,GeneralHeroCmd.Active(player)),"Same hero retains residence instance");
        await Hook.AfterEnergySpent(state,New<GeneralStrike>(),2); Check(ice.EnergySpent==4,"Stun does not retrigger");
        await Set(GeneralHero.Gerald); await Set(GeneralHero.Eiskalt);
        Check(!GeneralHeroCmd.Active(player)!.StunUsed && GeneralHeroCmd.Active(player)!.EnergySpent==0,"Leaving resets residence, not same-name replay");

        (state,player,enemy)=SpellCombatChecks.MakeCombat();
        await Set(GeneralHero.Bonehart); var strike=New<GeneralStrike>();
        await CreatureCmd.Damage(context,enemy,4,ValueProp.Move,player.Creature,strike,null);
        await CreatureCmd.Damage(context,enemy,4,ValueProp.Move,player.Creature,strike,null);
        Check(enemy.GetPowerAmount<PoisonPower>()==4,"Bonehart poison once per actual attack hit");
        enemy.GainBlockInternal(10);
        await CreatureCmd.Damage(context,enemy,4,ValueProp.Move,player.Creature,strike,null);
        await CreatureCmd.Damage(context,enemy,1,ValueProp.Unpowered|ValueProp.Unblockable,player.Creature,null,null);
        await CreatureCmd.Damage(context,enemy,1,GeneralHeroPower.PassiveDamage,player.Creature,null,null);
        await CreatureCmd.Damage(context,player.Creature,1,ValueProp.Unpowered|ValueProp.Unblockable,player.Creature,strike,null);
        var pet=await GeneralSoldierCmd.Summon(context,player,1); await GeneralSoldierCmd.Attack(context,pet!,enemy);
        Check(enemy.GetPowerAmount<PoisonPower>()==4 && player.Creature.GetPowerAmount<PoisonPower>()==0,"Bonehart excludes block-only, DOT, passive, soldier and self-damage");
        enemy.LoseBlockInternal(enemy.Block); var first=SpellCombatChecks.AddEnemy(state,1);var second=SpellCombatChecks.AddEnemy(state,15);hp=enemy.CurrentHp;
        await CreatureCmd.Damage(context,first,2,ValueProp.Move,player.Creature,strike,null);
        Check(second.IsDead && enemy.CurrentHp==hp-40 && enemy.GetPowerAmount<PoisonPower>()==4,$"Bonehart death explosions chain once per enemy without poison recursion: secondDead={second.IsDead}, hp={enemy.CurrentHp}, before={hp}, poison={enemy.GetPowerAmount<PoisonPower>()}");
        await GeneralHeroCmd.Active(player)!.AfterDeath(context,first,null,false,0);
        Check(enemy.CurrentHp==hp-40,"Duplicate death event cannot explode again");

        // NullRunState has no local audio/UI player. Gold logic and modifier
        // hooks remain real; suppress that optional SFX lookup in this fixture.
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = null;
        (state,player,enemy)=SpellCombatChecks.MakeCombat();
        await Set(GeneralHero.Dianyun);var gold=player.Gold;strike=New<GeneralStrike>();
        await CreatureCmd.Damage(context,player.Creature,3,ValueProp.Unpowered|ValueProp.Unblockable,player.Creature,null,null);
        await CreatureCmd.Damage(context,enemy,3,ValueProp.Unpowered,player.Creature,null,null);
        await CreatureCmd.Damage(context,enemy,3,ValueProp.Move,player.Creature,New<GeneralDefend>(),null);
        Check(player.Gold==gold,"Dianyun excludes self loss, passive and skill damage");
        var beforeSelf=player.Creature.CurrentHp;
        foreach (var curse in new CardModel[] { New<MegaCrit.Sts2.Core.Models.Cards.Decay>(), New<MegaCrit.Sts2.Core.Models.Cards.Burn>() })
        {
            player.PlayerCombatState!.Hand.AddInternal(curse);
            await (Task)curse.GetType().GetMethod("OnTurnEndInHand",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(curse,[context])!;
        }
        Check(player.Creature.CurrentHp==beforeSelf-4 && player.Gold==gold,"Real vanilla Decay and Burn damage cannot trigger gold");
        enemy.GainBlockInternal(6); await CreatureCmd.Damage(context,enemy,6,ValueProp.Move,player.Creature,strike,null);
        Check(player.Gold==gold,"Dianyun requires actual HP damage");
        await CreatureCmd.Damage(context,enemy,3,ValueProp.Move,player.Creature,strike,null);
        await CreatureCmd.Damage(context,enemy,3,ValueProp.Move,player.Creature,strike,null);
        Check(player.Gold==gold+7,"Dianyun gives exactly seven gold once");
        await Set(GeneralHero.Alleria);await Set(GeneralHero.Dianyun);
        await CreatureCmd.Damage(context,enemy,3,ValueProp.Move,player.Creature,strike,null);Check(player.Gold==gold+7,"Gold not farmed by switching");
        await Start();await CreatureCmd.Damage(context,enemy,3,ValueProp.Move,player.Creature,strike,null);Check(player.Gold==gold+14,"Gold resets next owner turn");
        MegaCrit.Sts2.Core.Combat.CombatManager.Instance.History.Clear();
        await Set(GeneralHero.TenShi);await Played(strike);await Played(strike);await Played(strike);await Played(strike);
        Check(player.Creature.GetPowerAmount<StrengthPower>()==1,"Ten Shi only third card, not fourth");
        await Set(GeneralHero.Wilbur); hp=enemy.CurrentHp;
        await GeneralHeroCmd.Active(player)!.BeforeSideTurnEnd(context,CombatSide.Player,[player.Creature]);
        Check(enemy.CurrentHp==hp-12,"Wilbur four separate three-damage attacks");
        await Set(GeneralHero.Ashbite);await Played(strike);await Played(strike);Check(enemy.GetPowerAmount<GeneralBurnPower>()==3,"Ashbite three burn once");

        (state,player,enemy)=SpellCombatChecks.MakeCombat();
        await Set(GeneralHero.Nivus); var rain=New<GeneralRainOfFire>();await Cast(rain);
        Check(enemy.CurrentHp==78 && enemy.GetPowerAmount<GeneralBurnPower>()==4,"Nivus adds six to spell direct damage only");
        await enemy.GetPower<GeneralBurnPower>()!.AfterSideTurnStart(CombatSide.Enemy,[enemy],state);
        Check(enemy.CurrentHp==74,"Nivus does not increase burn loss");
        await Set(GeneralHero.Nyru);var newRain=New<GeneralRainOfFire>();
        var rainPlay=Play(newRain);await Cast(newRain,null,rainPlay);
        Check(newRain.RemainingCooldown==2,"Nyru selects just-cast real spell before engine moves it");
        var laterRain=New<GeneralRainOfFire>();await Cast(laterRain);Check(laterRain.RemainingCooldown==3,"Nyru second spell no reduction");
        await Start(); await CardPileCmd.Add(laterRain,GeneralCooldownPile.Cooldown,skipVisuals:true);
        await Played(New<GeneralRainOfFire>());Check(laterRain.RemainingCooldown==2,"Nyru selects existing cooldown card");
        await Set(GeneralHero.Veznan);var weakTarget=SpellCombatChecks.AddEnemy(state,12);weakTarget.GainBlockInternal(100);
        var energy=player.PlayerCombatState!.Energy;await Played(New<GeneralRainOfFire>());
        Check(weakTarget.IsDead && player.PlayerCombatState.Energy==energy+1,"Veznan thirteen HP loss ignores block and refunds only its kill");

        (state,player,enemy)=SpellCombatChecks.MakeCombat();
        await Set(GeneralHero.Denas);var knight=await GeneralSoldierCmd.Summon(context,player,3);
        Check(knight!.MaxHp==11 && knight.CurrentHp==11 && knight.GetPowerAmount<StrengthPower>()==3
            && ((GeneralSoldier)knight.Monster!).AttackDamage==3,"Denas first new soldier +6 HP/+3 Strength, without changing base damage");
        Check(((GeneralSoldier)knight.Monster!).PreviewAttackDamage==6,"Denas Strength included once in soldier intent preview");
        var beforeSoldierAttack=enemy.CurrentHp;await GeneralSoldierCmd.Attack(context,knight,enemy);
        Check(enemy.CurrentHp==beforeSoldierAttack-6,"Denas applies actual native Strength to soldier attack once");
        var militia=await GeneralSoldierCmd.Summon(context,player,1);Check(militia!.MaxHp==3 && militia.GetPowerAmount<StrengthPower>()==0
            && ((GeneralSoldier)militia.Monster!).AttackDamage==1,"Denas second soldier unchanged");
        await Set(GeneralHero.Gerald);await Set(GeneralHero.Denas);var sand2=await GeneralSoldierCmd.SummonDesertWarrior(context,player);
        Check(sand2!.MaxHp==4 && sand2.GetPowerAmount<StrengthPower>()==0,"Denas once per turn survives hero switching");
        Check(knight.GetPowerAmount<StrengthPower>()==3 && ((GeneralSoldier)knight.Monster!).AttackDamage==3,
            "Native Strength remains on living soldier when hero is switched");
        await Start();var oldest=GeneralSoldierCmd.Active(player)[0];await GeneralSoldierCmd.SummonDesertWarrior(context,player);
        Check(GeneralSoldierCmd.Active(player).Count==3 && !state.ContainsCreature(oldest) && GeneralSoldierCmd.Active(player).Last().MaxHp==10
            && GeneralSoldierCmd.Active(player).Last().GetPowerAmount<StrengthPower>()==3,"Denas enhances replacement next turn with Strength, preserves cap and oldest retreat");
        Check(((GeneralSoldier)knight.Monster!).AttackDamage==3 && ModelDb.Monster<GeneralKnight>().AttackDamage==3,
            "Denas Strength never changes soldier base damage or canonical species");
        var otherPlayer=SpellCombatChecks.MakePlayer(2);state.AddPlayer(otherPlayer);otherPlayer.ResetCombatState();
        await GeneralHeroCmd.Switch(context,otherPlayer,GeneralHero.Denas,null);
        var isolated=await GeneralSoldierCmd.Summon(context,otherPlayer,1);
        Check(isolated!.MaxHp==9 && isolated.GetPowerAmount<StrengthPower>()==3,"Hero counters isolated by owner");
        await PowerCmd.Apply<StrengthPower>(context,isolated,3,otherPlayer.Creature,null);
        Check(isolated.GetPowerAmount<StrengthPower>()==6 && ((GeneralSoldier)isolated.Monster!).PreviewAttackDamage==7,
            "Denas native Strength stacks with other soldier Strength in intent");
        var beforeStackedAttack=enemy.CurrentHp;await GeneralSoldierCmd.Attack(context,isolated,enemy);
        Check(enemy.CurrentHp==beforeStackedAttack-7,"Stacked soldier Strength affects real attack exactly once");
        var (nextState,nextPlayer,_)=SpellCombatChecks.MakeCombat();
        await GeneralHeroCmd.Switch(context,nextPlayer,GeneralHero.Denas,null);
        var nextSoldier=await GeneralSoldierCmd.Summon(context,nextPlayer,1);
        Check(nextSoldier!.MaxHp==9 && nextSoldier.GetPowerAmount<StrengthPower>()==3,"Hero counters isolated by new combat");
        SpellCombatChecks.SetTurnState(null);
        return cases;

        void Check(bool result,string message) { if(!result)throw new InvalidOperationException(message);cases++; }
        Task Set(GeneralHero hero)=>GeneralHeroCmd.Switch(context,player,hero,null);
        Task Start()=>GeneralHeroCmd.Active(player)!.BeforeSideTurnStart(context,CombatSide.Player,[player.Creature],state);
        T New<T>() where T:CardModel => (T)state.CreateCard(ModelDb.Card<T>(),player);
        async Task Cast(CardModel card,Creature? target=null,CardPlay? play=null)
        {
            play??=Play(card,target);
            if (card.Pile is null) card.Owner.PlayerCombatState!.PlayPile.AddInternal(card);
            await (Task)card.GetType().GetMethod("OnPlay",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(card,[context,play])!;
            await Hook.AfterCardPlayed(card.CombatState!,context,play);
        }
        async Task Played(CardModel card,Creature? target=null)
        {
            var play = Play(card,target);
            MegaCrit.Sts2.Core.Combat.CombatManager.Instance.History.CardPlayFinished(state, play);
            await Hook.AfterCardPlayed(state,context,play);
        }
    }
    private static CardPlay Play(CardModel card,Creature? target=null)=>new()
    {
        Card=card,Player=card.Owner,Target=target,Resources=default,IsAutoPlay=false,
        ResultPile=card is GeneralSpellCard?GeneralCooldownPile.Cooldown:PileType.Discard,PlayIndex=0,PlayCount=1
    };
    private sealed class FirstSelector:ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options,int minSelect,int maxSelect)=>
            Task.FromResult(options.Take(maxSelect));
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options,IReadOnlyList<CardRewardAlternative> alternatives)=>throw new NotSupportedException();
    }
}

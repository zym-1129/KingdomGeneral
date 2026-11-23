using System.Reflection;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class FourthTierTowerCombatChecks
{
    public static async Task<int> Run()
    {
        var count = 0;
        var context = new ThrowingPlayerChoiceContext();
        var priorNetId = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        try
        {
            // Every actual card's OnPlay selects its branch, raises exactly one level,
            // and keeps one independent, non-stacking unlock per tower family.
            foreach (var prototype in ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().AllCards.OfType<GeneralTowerCard>())
            {
                var (state, player, enemy) = New();
                var card = (GeneralTowerCard)state.CreateCard(prototype, player);
                var kind = card.Branch.Kind();
                await Cast(card);
                Check(GeneralTowerCmd.Get(player, kind) is { Level: 1, ActiveBranch: GeneralTowerBranch.None }, card.Title + " selects dormant branch and builds I");
                Check(GeneralTowerCmd.MaxLevel(player, kind) == 4 && GeneralTowerCmd.Unlock(player, kind)!.Amount == 1, "Nonstacking unlock precedes upgrade");
                await GeneralTowerCmd.Build(context, player, kind, card);
                await GeneralTowerCmd.Build(context, player, kind, card);
                var choice = GeneralTowerCmd.Choices(player).Single(c => c.Kind == kind).Card;
                var desc = choice.GetDescriptionForPile(PileType.None, null);
                Check(choice.Title.Contains("IV") && !desc.Contains('{') && !desc.Contains(".description"), "IV construction choice formats actual selected branch");
                await GeneralTowerCmd.Build(context, player, kind, card);
                var tower = GeneralTowerCmd.Get(player, kind)!;
                Check(tower.Level == 4 && tower.ActiveBranch == card.Branch && tower.Title.GetFormattedText() == card.Title, "Only IV activates named buff");
                var pets = GeneralSoldierCmd.Active(player).ToArray();
                await Cast(card);
                Check(tower.Level == 4 && GeneralTowerCmd.Unlock(player, kind)!.Amount == 1 && GeneralSoldierCmd.Active(player).SequenceEqual(pets), "Same IV card cannot stack or recruit without upgrade");
                var text = tower.Description; text.Add("Amount", tower.Amount);
                Check(!text.GetFormattedText().Contains('{'), "Named live buff description localized");
                Check(card.EnergyCost.GetWithModifiers(CostModifiers.All) == (kind == GeneralTowerKind.Artillery ? 2 : 1), "IV base cost");
                card.UpgradeInternal(); card.FinalizeUpgradeInternal();
                Check(card.EnergyCost.GetWithModifiers(CostModifiers.All) == (kind == GeneralTowerKind.Artillery ? 1 : 0), "IV upgrade only reduces cost");
            }

            var (s, p, e) = New();
            foreach (var kind in Enum.GetValues<GeneralTowerKind>())
            {
                for (var i = 0; i < 4; i++) await GeneralTowerCmd.Build(context, p, kind, null);
                Check(GeneralTowerCmd.Get(p, kind)!.Level == 3, "Ordinary construction cannot create branchless IV");
            }
            await Activate(p, GeneralTowerBranch.Rangers);
            await Activate(p, GeneralTowerBranch.Sorcerer);
            await Activate(p, GeneralTowerBranch.BattleMecha);
            Check(GeneralTowerCmd.Get(p, GeneralTowerKind.Archers)!.ActiveBranch == GeneralTowerBranch.Rangers
                && GeneralTowerCmd.Get(p, GeneralTowerKind.Mages)!.ActiveBranch == GeneralTowerBranch.Sorcerer
                && GeneralTowerCmd.Get(p, GeneralTowerKind.Artillery)!.ActiveBranch == GeneralTowerBranch.BattleMecha, "Different IV families coexist");

            (s,p,e) = New(); await Activate(p, GeneralTowerBranch.Rangers);
            var archer = p.Creature.GetPower<GeneralArcherTowerPower>()!;
            var strike = s.CreateCard(ModelDb.Card<GeneralStrike>(),p);
            await PowerCmd.Apply<StrengthPower>(context,p.Creature,20,null,null);
            await PowerCmd.Apply<WeakPower>(context,p.Creature,3,null,null);
            await PowerCmd.Apply<VulnerablePower>(context,e,3,null,null);
            await PowerCmd.Apply<GeneralCursePower>(context,e,3,null,null);
            await archer.AfterCardPlayed(context,Play(strike));
            Check(e.CurrentHp == 92 && e.GetPowerAmount<PoisonPower>() == 1, "Rangers merges III shot once, four plus Vulnerable/Curse and one poison, Strength/Weak ignored");
            var other = SpellCombatChecks.AddEnemy(s);
            await archer.BeforeHandDraw(p,context,s);
            Check(e.GetPowerAmount<StrengthPower>() == 0, "Rangers first owner start waits");
            await archer.BeforeHandDraw(p,context,s);
            Check(e.GetPowerAmount<StrengthPower>() == -1 && other.GetPowerAmount<StrengthPower>() == -1, "Second start debuffs all living enemies");
            await PowerCmd.Remove(p.Creature.GetPower<StrengthPower>()!);
            await PowerCmd.Remove(e.GetPower<VulnerablePower>()!);
            await PowerCmd.Remove(e.GetPower<GeneralCursePower>()!);
            await Activate(p,GeneralTowerBranch.Musketeers);
            // Remove other target so the exact random single shot is deterministic.
            await CreatureCmd.Escape(other);
            e.SetCurrentHpInternal(100);
            await archer.AfterCardPlayed(context,Play(strike));
            await Activate(p,GeneralTowerBranch.Rangers); await Activate(p,GeneralTowerBranch.Musketeers);
            await archer.AfterCardPlayed(context,Play(strike));
            Check(e.CurrentHp == 92, "Musketeer counter retained across branch switch, no early burst");
            await archer.AfterCardPlayed(context,Play(strike));
            Check(e.CurrentHp == 70, "Third shot adds one 18 burst, ignores fixed shot modifiers");
            await Activate(p,GeneralTowerBranch.ArcaneArchers);
            e.GainBlockInternal(40); e.SetCurrentHpInternal(100);
            await archer.AfterCardPlayed(context,Play(strike));
            Check(e.CurrentHp==96 && e.Block==40 && e.GetPowerAmount<WeakPower>()==0,"Arcane first action only piercing four, no early burst/weak");
            await Activate(p,GeneralTowerBranch.Rangers);await Activate(p,GeneralTowerBranch.ArcaneArchers);
            await archer.AfterCardPlayed(context,Play(strike));
            Check(e.CurrentHp==84 && e.Block==40 && e.GetPowerAmount<WeakPower>()==1,"Arcane second action adds piercing eight and one weak, keeps counter across switches");
            await archer.AfterCardPlayed(context,Play(strike));
            Check(e.CurrentHp==80 && e.GetPowerAmount<WeakPower>()==1,"Arcane third action starts a new pair");
            await PowerCmd.Apply<ArtifactPower>(context,e,1,null,null);
            await archer.AfterCardPlayed(context,Play(strike));
            Check(e.CurrentHp==68 && e.Block==40 && e.GetPowerAmount<WeakPower>()==1 && e.GetPowerAmount<ArtifactPower>()==0,"Arcane fourth action bursts again; artifact blocks weak without blocking damage");
            (s,p,e)=New(); await Activate(p,GeneralTowerBranch.ArcaneArchers);
            archer=p.Creature.GetPower<GeneralArcherTowerPower>()!;strike=s.CreateCard(ModelDb.Card<GeneralStrike>(),p);
            other=SpellCombatChecks.AddEnemy(s);
            await archer.AfterCardPlayed(context,Play(strike));
            await archer.AfterCardPlayed(context,Play(strike));
            Check(e.CurrentHp+other.CurrentHp==176 && e.GetPowerAmount<WeakPower>()+other.GetPowerAmount<WeakPower>()==1,"Arcane burst hits every enemy but weak applies to exactly one random enemy");
            await CreatureCmd.Escape(other);e.SetCurrentHpInternal(9);
            await archer.AfterCardPlayed(context,Play(strike));
            await archer.AfterCardPlayed(context,Play(strike));
            Check(e.IsDead,"Arcane burst kills last enemy and safely skips random weak with no survivor");
            await archer.AfterCardPlayed(context,Play(strike));
            Check(GeneralTowerDamage.Enemies(p.Creature).Length==0,"Arcane empty battlefield safely skips burst and weak");

            (s,p,e)=New(); await Activate(p,GeneralTowerBranch.HolyOrder);
            var barracks=p.Creature.GetPower<GeneralBarracksTowerPower>()!;
            var paladin=GeneralSoldierCmd.Active(p).Last();
            Check(paladin.Monster is GeneralPaladin && paladin.MaxHp==8,"Actual IV upgrade summons current paladin, no extra knight");
            paladin.SetCurrentHpInternal(4);
            await ((GeneralPaladin)paladin.Monster!).BeforeSideTurnStart(context,CombatSide.Player,[p.Creature],s);
            Check(paladin.CurrentHp==7,"Paladin heals three on owner start");
            await ((GeneralPaladin)paladin.Monster!).BeforeSideTurnEnd(context,CombatSide.Player,[p.Creature]);
            Check(e.CurrentHp==97,"First paladin turn is natural three only");
            await ((GeneralPaladin)paladin.Monster!).BeforeSideTurnStart(context,CombatSide.Player,[p.Creature],s);
            await ((GeneralPaladin)paladin.Monster!).BeforeSideTurnEnd(context,CombatSide.Player,[p.Creature]);
            Check(paladin.CurrentHp==8 && e.CurrentHp==93,"Second turn holy strike four replaces natural three");
            await barracks.BeforeHandDraw(p,context,s);
            Check(barracks.RecruitmentProgress==1,"IV barracks keeps three-turn recruitment clock");
            await Activate(p,GeneralTowerBranch.BladeSingers);
            Check(barracks.RecruitmentProgress==1 && GeneralSoldierCmd.Active(p).Last()==paladin,"Branch replacement preserves waiting progress and existing paladin");
            await barracks.BeforeHandDraw(p,context,s);
            Check(barracks.RecruitmentProgress==2 && GeneralSoldierCmd.Active(p).Last()==paladin,"Blade branch also waits three turns");
            await barracks.BeforeHandDraw(p,context,s);
            Check(GeneralSoldierCmd.Active(p).Last().Monster is GeneralBladeSinger,"Next automatic recruitment uses current blade singer branch");
            await Activate(p,GeneralTowerBranch.Barbarians); await barracks.BeforeHandDraw(p,context,s);
            Check(barracks.RecruitmentProgress==1,"Barbarians wait first turn"); await barracks.BeforeHandDraw(p,context,s);
            var barbarian=GeneralSoldierCmd.Active(p).Last();
            Check(barbarian.Monster is GeneralBarbarian && barbarian.MaxHp==6,"Barbarian recruits each second owner start");
            other=SpellCombatChecks.AddEnemy(s); var hp=e.CurrentHp;
            await PowerCmd.Apply<WeakPower>(context,barbarian,3,null,null);
            await PowerCmd.Apply<VulnerablePower>(context,e,3,null,null);
            await GeneralSoldierCmd.Attack(context,barbarian,e);
            Check(e.CurrentHp==hp-6 && other.CurrentHp==98,"Barbarian four accepts vulnerable and ignores weak; swirl two to others");

            (s,p,e)=New(); await GeneralTowerCmd.SelectBranch(context,p,GeneralTowerBranch.BladeSingers,null);
            // At I the branch is dormant. Remove the three ordinary soldiers by filling with blades.
            await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Barracks,null);
            await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Barracks,null);
            await GeneralTowerCmd.Build(context,p,GeneralTowerKind.Barracks,null);
            await GeneralSoldierCmd.SummonBarracks(context,p); await GeneralSoldierCmd.SummonBarracks(context,p);
            var blade=GeneralSoldierCmd.Active(p)[0];
            await GeneralSoldierCmd.Attack(context,blade,e);
            Check(e.CurrentHp==96,"Blade natural attack is same target two twice");
            blade.SetCurrentHpInternal(5); p.Creature.GainBlockInternal(4);
            await CreatureCmd.Damage(context,p.Creature,24,ValueProp.Move,e,null,null);
            Check(blade.IsDead && p.Creature.CurrentHp==75 && p.Creature.Block==0,"Block first, blade consumes entire remaining attack without overflow");
            var nextBlade=GeneralSoldierCmd.Active(p)[0];
            await CreatureCmd.Damage(context,p.Creature,3,ValueProp.Unpowered|ValueProp.Unblockable,e,null,null);
            Check(p.Creature.CurrentHp==72 && nextBlade.CurrentHp==6,"Blade does not absorb status HP loss");
            var intent=new GeneralSoldierMultiAttackIntent((GeneralSoldier)nextBlade.Monster!);
            Check(intent.GetTotalDamage([],nextBlade)==4 && intent.Repeats==2,"Native multi intent displays blade attack twice");
            Check(intent.GetIntentLabel([],nextBlade).GetFormattedText().Contains('2'),"Native multi-hit label formats repeat count");

            (s,p,e)=New(); await Activate(p,GeneralTowerBranch.Sorcerer);
            var mage=p.Creature.GetPower<GeneralMageTowerPower>()!;
            e.GainBlockInternal(50); await Skills();
            Check(e.CurrentHp==92 && e.Block==50 && e.GetPowerAmount<DexterityPower>()==-1 && e.GetPowerAmount<GeneralCursePower>()==1,"Sorcerer one merged eight ray, one dexterity and curse");
            var curse=e.GetPower<GeneralCursePower>()!;
            await CreatureCmd.Damage(context,e,8,ValueProp.Move|ValueProp.Unblockable,p.Creature,null,null);
            Check(e.CurrentHp==81,"Curse amplifies ordinary attack by 40 percent");
            await curse.AfterSideTurnStart(CombatSide.Enemy,[e],s);
            Check(e.CurrentHp==77 && e.Block==50,"Curse tick loses exactly four, bypasses block and its own multiplier");
            await PowerCmd.Apply<GeneralCursePower>(context,e,1,p.Creature,null);
            Check(curse.Amount==2,"Reapplication extends duration only");
            await PowerCmd.Apply<ArtifactPower>(context,e,1,null,null);
            await PowerCmd.Apply<GeneralCursePower>(context,e,1,p.Creature,null);
            Check(curse.Amount==2 && e.GetPowerAmount<ArtifactPower>()==0,"Artifact prevents extension");
            await curse.AfterSideTurnEndLate(context,CombatSide.Enemy,[e]);
            Check(curse.Amount==1,"Curse duration decrements after enemy turn");
            await curse.AfterSideTurnEndLate(context,CombatSide.Enemy,[e]);
            Check(e.GetPower<GeneralCursePower>() is null,"Curse expires after last turn");
            await Activate(p,GeneralTowerBranch.Mausoleum);
            var before=GeneralSoldierCmd.Active(p).Count;
            await NextSkills();
            Check(GeneralSoldierCmd.Active(p).Count==before,"Mausoleum first IV action does not summon");
            await NextSkills();
            Check(GeneralSoldierCmd.Active(p).Last().Monster is GeneralGargoyle && GeneralSoldierCmd.Active(p).Last().MaxHp==5,"Mausoleum second action summons five HP two attack gargoyle");
            Check(e.GetPowerAmount<DexterityPower>()==-3,"Mage branches reduce dexterity once per action");

            (s,p,e)=New(); await Activate(p,GeneralTowerBranch.BlazingGem); mage=p.Creature.GetPower<GeneralMageTowerPower>()!;
            e.SetMaxHpInternal(300);e.SetCurrentHpInternal(300);
            foreach(var ray in new[]{8,14,20,26,26})
            { hp=e.CurrentHp; await NextSkills(); Check(e.CurrentHp==hp-ray,"Gem ray progression "+ray); }
            (s,p,e)=New(); await Activate(p,GeneralTowerBranch.BlazingGem); mage=p.Creature.GetPower<GeneralMageTowerPower>()!;
            other=SpellCombatChecks.AddEnemy(s); e.SetCurrentHpInternal(1); other.SetCurrentHpInternal(1);
            e.GainBlockInternal(30);other.GainBlockInternal(30);
            await Skills();
            var survivor=e.IsAlive ? e : other;
            Check(e.IsDead != other.IsDead && survivor.CurrentHp==1 && survivor.Block==24,"Gem killing ray causes one six explosion; explosion respects block and does not cast another ray");
            survivor.SetCurrentHpInternal(100); hp=survivor.CurrentHp;await NextSkills();
            Check(survivor.CurrentHp==hp-8 && survivor.Block==24,"Gem new ray target resets damage to eight");

            (s,p,e)=New(); await Activate(p,GeneralTowerBranch.BattleMecha);
            e.SetMaxHpInternal(1000); e.SetCurrentHpInternal(1000);
            var artillery=p.Creature.GetPower<GeneralArtilleryTowerPower>()!;
            var rain=s.CreateCard(ModelDb.Card<GeneralRainOfFire>(),p); e.GainBlockInternal(40);
            await CreatureCmd.Damage(context,e,1,ValueProp.Move,p.Creature,rain,Play(rain));
            Check(e.CurrentHp==987 && e.Block==40,"T200 preserves III +12 and group penetration exactly once");
            await artillery.AfterCardPlayed(context,Play(rain));
            Check(e.CurrentHp==987 && e.Block==12,"Two fourteen-damage missiles respect enemy block");
            await artillery.AfterCardPlayed(context,Play(rain));
            Check(e.Block==12,"Missiles once per owner turn");
            await Activate(p,GeneralTowerBranch.Dwaarp); await artillery.AfterCardPlayed(context,Play(rain));
            Check(e.Block==4 && e.GetPowerAmount<GeneralBurnPower>()==3,"Dwaarp furnace eight plus three burn");
            await Activate(p,GeneralTowerBranch.BattleMecha); await artillery.AfterCardPlayed(context,Play(rain));
            Check(e.Block==4,"Reentering T200 does not reset first group use");
            await artillery.BeforeHandDraw(p,context,s);await artillery.AfterCardPlayed(context,Play(rain));
            Check(e.CurrentHp==963 && e.Block==0,"Owner start resets two fourteen missiles");

            (s,p,e)=New(); await Activate(p,GeneralTowerBranch.Tesla); artillery=p.Creature.GetPower<GeneralArtilleryTowerPower>()!;
            e.SetMaxHpInternal(1000); e.SetCurrentHpInternal(1000);
            other=SpellCombatChecks.AddEnemy(s); strike=s.CreateCard(ModelDb.Card<GeneralStrike>(),p);
            e.GainBlockInternal(5);
            await CreatureCmd.Damage(context,e,6,ValueProp.Move,p.Creature,strike,Play(strike,e));
            await artillery.AfterCardPlayed(context,Play(strike,e));
            Check(e.CurrentHp==993 && other.CurrentHp==88,"Tesla single primary six (including blocked) splashes six once plus all six");
            await artillery.AfterCardPlayed(context,Play(strike,e));
            Check(other.CurrentHp==82,"Tesla consumes splash results; second hook cannot replay prior hit");
            rain=s.CreateCard(ModelDb.Card<GeneralRainOfFire>(),p); hp=e.CurrentHp;
            await CreatureCmd.Damage(context,e,1,ValueProp.Move,p.Creature,rain,Play(rain));
            await artillery.AfterCardPlayed(context,Play(rain));
            Check(e.CurrentHp==hp-19,"Tesla group primary +12 and all six, no single-target splash");
            (s,p,e)=New();await Activate(p,GeneralTowerBranch.Tesla);artillery=p.Creature.GetPower<GeneralArtilleryTowerPower>()!;
            e.SetMaxHpInternal(1000); e.SetCurrentHpInternal(1000);
            other=SpellCombatChecks.AddEnemy(s);strike=s.CreateCard(ModelDb.Card<GeneralStrike>(),p);
            await CreatureCmd.Damage(context,e,2,ValueProp.Move,p.Creature,strike,Play(strike,e));
            await CreatureCmd.Damage(context,e,3,ValueProp.Move,p.Creature,strike,Play(strike,e));
            await artillery.AfterCardPlayed(context,Play(strike,e));
            Check(e.CurrentHp==989 && other.CurrentHp==89,"Tesla aggregates multiple primary hits and splashes others once");
            e.SetCurrentHpInternal(1);other.SetCurrentHpInternal(100);
            await CreatureCmd.Damage(context,e,6,ValueProp.Move,p.Creature,strike,Play(strike,e));
            await artillery.AfterCardPlayed(context,Play(strike,e));
            Check(e.IsDead && other.CurrentHp==88,"Tesla preserves overkill damage in Omnislice-style splash");

            (s,p,e)=New();await Activate(p,GeneralTowerBranch.Sorcerer);mage=p.Creature.GetPower<GeneralMageTowerPower>()!;
            await Skills();var h=e.CurrentHp;
            await CreatureCmd.Damage(context,e,8,ValueProp.Unpowered|ValueProp.Unblockable|GeneralTowerDamage.TowerEffect,p.Creature,null,null);
            Check(e.CurrentHp==h-11,"Curse amplifies mage piercing damage while excluding direct HP loss");
            await PowerCmd.Apply<VulnerablePower>(context,e,2,null,null);
            h=e.CurrentHp;await CreatureCmd.Damage(context,e,8,ValueProp.Move,p.Creature,null,null);
            Check(e.CurrentHp==h-16,"Curse combines multiplicatively with native vulnerable");

            // A new combat and another player's power have independent branch clocks.
            (s,p,e)=New(); await Activate(p,GeneralTowerBranch.Musketeers); archer=p.Creature.GetPower<GeneralArcherTowerPower>()!;
            strike=s.CreateCard(ModelDb.Card<GeneralStrike>(),p);await archer.AfterCardPlayed(context,Play(strike));
            Check(e.CurrentHp==96,"Fresh combat has fresh branch counter");
            return count;

            async Task Skills()
            {
                var skill=s.CreateCard(ModelDb.Card<GeneralDefend>(),p);
                for(var i=0;i<2;i++)
                {
                    var play=Play(skill); CombatManager.Instance.History.CardPlayFinished(s,play);
                    await mage.AfterCardPlayed(context,play);
                }
            }
            async Task NextSkills()
            { p.PlayerCombatState!.IncrementTurnNumber();await mage.BeforeHandDraw(p,context,s);await Skills(); }
        }
        finally { SpellCombatChecks.SetTurnState(null); MegaCrit.Sts2.Core.Context.LocalContext.NetId=priorNetId; }

        void Check(bool condition,string reason){if(!condition)throw new InvalidOperationException("IV: "+reason);count++;}
        (CombatState, MegaCrit.Sts2.Core.Entities.Players.Player, Creature) New()
        { var combat=SpellCombatChecks.MakeCombat();MegaCrit.Sts2.Core.Context.LocalContext.NetId=combat.Item2.NetId;return combat; }
        async Task Activate(MegaCrit.Sts2.Core.Entities.Players.Player player,GeneralTowerBranch branch)
        {
            await GeneralTowerCmd.SelectBranch(context,player,branch,null);
            while(GeneralTowerCmd.Get(player,branch.Kind())!.Level<4)await GeneralTowerCmd.Build(context,player,branch.Kind(),null);
        }
        async Task Cast(CardModel card) => await (Task)typeof(GeneralTowerCard).GetMethod("OnPlay",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(card,[context,Play(card)])!;
    }
    private static CardPlay Play(CardModel card,Creature? target=null)=>new(){Card=card,Player=card.Owner,Target=target,Resources=default,IsAutoPlay=false,ResultPile=PileType.Discard,PlayIndex=0,PlayCount=1};
}

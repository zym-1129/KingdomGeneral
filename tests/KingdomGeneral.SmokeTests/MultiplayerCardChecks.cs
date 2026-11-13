using System.Reflection;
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
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;

internal static class MultiplayerCardChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        var context = new ThrowingPlayerChoiceContext();
        void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); cases++; }
        Player Add(CombatState state, ulong id, CharacterModel? character = null)
        { var player = SpellCombatChecks.MakePlayer(id, character); state.AddPlayer(player); player.ResetCombatState(); return player; }
        T New<T>(CombatState state, Player player, bool upgraded = false) where T : CardModel
        {
            var card = (T)state.CreateCard(ModelDb.Card<T>(), player);
            if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
            return card;
        }
        async Task Cast(CardModel card, Creature? target = null)
        {
            if (card.Pile is null) card.Owner.PlayerCombatState!.PlayPile.AddInternal(card);
            var play = new CardPlay { Card = card, Player = card.Owner, Target = target, Resources = default,
                ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1, IsAutoPlay = false };
            await (Task)typeof(GeneralMultiplayerCard).GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(card, [context, play])!;
        }
        foreach (var upgraded in new[] { false, true })
        {
            var (state, caster, enemy) = SpellCombatChecks.MakeCombat();
            var ally = Add(state, 2, ModelDb.Character<Ironclad>());
            var third = Add(state, 3, ModelDb.Character<Silent>());
            await GeneralSoldierCmd.Summon(context, caster, 1);
            await GeneralSoldierCmd.Summon(context, ally, 3);
            var soldier = GeneralSoldierCmd.Active(caster).Single();
            var allySoldier = GeneralSoldierCmd.Active(ally).Single();
            var inspire = New<GeneralJointConstruction>(state, caster, upgraded);
            foreach (var bad in new Creature?[] { null, caster.Creature, soldier, enemy }) await Cast(inspire, bad);
            Check(ally.Creature.GetPowerAmount<StrengthPower>() == 0 && soldier.GetPowerAmount<StrengthPower>() == 0, "Inspire rejects invalid/non-player/self targets without partial effects.");
            await Cast(inspire, ally.Creature);
            Check(ally.Creature.GetPowerAmount<StrengthPower>() == (upgraded ? 3 : 2) && soldier.GetPowerAmount<StrengthPower>() == 1,
                $"Inspire applies upgraded ally Strength and fixed own soldier Strength: ally={ally.Creature.GetPowerAmount<StrengthPower>()}, soldier={soldier.GetPowerAmount<StrengthPower>()}, target={inspire.TargetType}, sameState={ally.Creature.CombatState == state}, cardState={inspire.CombatState == state}, alive={caster.Creature.IsAlive}.");
            Check(caster.Creature.GetPowerAmount<StrengthPower>() == 0 && allySoldier.GetPowerAmount<StrengthPower>() == 0 && third.Creature.GetPowerAmount<StrengthPower>() == 0, "Inspire does not strengthen unrelated players or pets.");
            await Cast(inspire, ally.Creature);
            Check(soldier.GetPowerAmount<StrengthPower>() == 2, "Inspire can be reused.");

            caster.Creature.SetCurrentHpInternal(60); ally.Creature.SetCurrentHpInternal(60); third.Creature.SetCurrentHpInternal(60);
            soldier.SetCurrentHpInternal(1); allySoldier.SetCurrentHpInternal(1);
            var banner = New<GeneralSharedSupplies>(state, caster, upgraded);
            await Cast(banner, ally.Creature);
            var healing = upgraded ? 5 : 3;
            Check(caster.Creature.CurrentHp == 60 + healing && ally.Creature.CurrentHp == 60 + healing && soldier.CurrentHp == Math.Min(soldier.MaxHp, 1 + healing), "Banner heals caster, chosen ally and only caster soldiers.");
            Check(third.Creature.CurrentHp == 60 && allySoldier.CurrentHp == 1 && banner.Keywords.Contains(CardKeyword.Exhaust), "Banner leaves other players/pets unchanged and is Exhaust.");
            await Cast(banner, ally.Creature);
            Check(soldier.CurrentHp == soldier.MaxHp, "Banner respects soldier maximum HP.");
            var shield = New<GeneralCoverRotation>(state, caster, upgraded);
            await Cast(shield, third.Creature);
            Check(third.Creature.Block == (upgraded ? 16 : 12) && third.Creature.GetPowerAmount<GeneralBlackAegisPower>() == (upgraded ? 12 : 8), "Aegis creates original block and pending explosion values.");
            await CreatureCmd.Damage(context, third.Creature, third.Creature.Block, ValueProp.Move, enemy, null, null);
            Check(enemy.CurrentHp == 100 - (upgraded ? 12 : 8) && !third.Creature.HasPower<GeneralBlackAegisPower>(), "Exact enemy block break explodes once, including fully blocked hits.");
            await Hook.AfterSideTurnStart(state, CombatSide.Player, state.PlayerCreatures.ToArray());
            Check(enemy.CurrentHp == 100 - (upgraded ? 12 : 8), "Block break cannot explode again at next start.");
        }
        {
            var (state, caster, enemy) = SpellCombatChecks.MakeCombat(); enemy.SetMaxHpInternal(1000); enemy.SetCurrentHpInternal(1000);
            var ally = Add(state, 2); var secondCaster = Add(state, 3);
            await PowerCmd.Apply<GeneralKnowledgePower>(context, caster.Creature, 50, caster.Creature, null);
            await PowerCmd.Apply<StrengthPower>(context, caster.Creature, 100, null, null);
            await PowerCmd.Apply<WeakPower>(context, caster.Creature, 2, null, null);
            await PowerCmd.Apply<VulnerablePower>(context, enemy, 2, null, null);
            var shield = New<GeneralCoverRotation>(state, caster);
            await Cast(shield, ally.Creature); await Cast(shield, ally.Creature);
            await Cast(New<GeneralCoverRotation>(state, secondCaster, true), ally.Creature);
            var pending = ally.Creature.Powers.OfType<GeneralBlackAegisPower>().ToArray();
            Check(pending.Length == 2 && pending.Single(p => p.Applier == caster.Creature).Amount == 16
                && pending.Single(p => p.Applier == secondCaster.Creature).Amount == 12, "Native per-applier instancing stacks same source and separates different sources.");
            await CreatureCmd.LoseBlock(context, ally.Creature, ally.Creature.Block, null);
            await CreatureCmd.Damage(context, ally.Creature, 1, ValueProp.Unpowered | ValueProp.Unblockable, ally.Creature, null, null);
            Check(enemy.CurrentHp == 1000 && ally.Creature.Powers.OfType<GeneralBlackAegisPower>().Count() == 2, "Cleared block and self damage do not explode early.");
            foreach (var power in pending)
            {
                await power.AfterSideTurnStart(CombatSide.Enemy, [ally.Creature], state);
                await power.AfterSideTurnStart(CombatSide.Player, [], state);
                await power.AfterSideTurnStart(CombatSide.Player, [ally.Creature], new CombatState());
            }
            Check(enemy.CurrentHp == 1000, "Aegis respects combat, side and participants.");
            await Hook.AfterSideTurnStart(state, CombatSide.Player, state.PlayerCreatures.ToArray());
            Check(enemy.CurrentHp == 946 && !ally.Creature.HasPower<GeneralBlackAegisPower>(), "Deadline explodes each source once: 16*1.5*1.5 + 12*1.5, ignoring Strength/Weak.");
            await Cast(shield, ally.Creature);
            await CreatureCmd.Damage(context, ally.Creature, 4, ValueProp.Move, enemy, null, null);
            Check(enemy.CurrentHp == 946 && ally.Creature.HasPower<GeneralBlackAegisPower>(), "Partial block depletion leaves explosion pending.");
            ally.Creature.SetCurrentHpInternal(1);
            await CreatureCmd.Damage(context, ally.Creature, 100, ValueProp.Move, enemy, null, null);
            Check(ally.Creature.IsDead && enemy.CurrentHp == 946, "Protected ally's lethal hit does not explode.");
            await Cast(shield, ally.Creature);
            Check(!ally.Creature.HasPower<GeneralBlackAegisPower>(), "Dead allies reject new shielding.");
        }
        foreach (var character in new CharacterModel[] { ModelDb.Character<Ironclad>(), ModelDb.Character<Silent>(), ModelDb.Character<Defect>(), ModelDb.Character<Necrobinder>(), ModelDb.Character<Regent>() })
        {
            var (state, caster, enemy) = SpellCombatChecks.MakeCombat();
            var ally = Add(state, 2, character); var dead = Add(state, 3); dead.Creature.SetCurrentHpInternal(0);
            await PowerCmd.Apply<GeneralFineArmorPower>(context, caster.Creature, 2, caster.Creature, null);
            var oath = New<GeneralBattlefieldCooperation>(state, caster, true);
            await Cast(oath);
            var knight = GeneralSoldierCmd.Active(ally).Single();
            Check(knight.Monster is GeneralKnight && knight.MaxHp == 5 && knight.PetOwner == ally, character.Id + " receives its own unmodified knight.");
            Check(GeneralSoldierCmd.Active(caster).Single().MaxHp == 7 && GeneralSoldierCmd.Active(dead).Count == 0, "Summoning uses recipient upgrades and excludes dead players.");
            Check(oath.EnergyCost.GetWithModifiers(CostModifiers.All) == 1 && !oath.Keywords.Contains(CardKeyword.Exhaust), "Oath upgrade lowers cost only and remains reusable.");
            await CreatureCmd.Damage(context, ally.Creature, 14, ValueProp.Move, enemy, null, null);
            Check(knight.IsDead && ally.Creature.CurrentHp == 66 && caster.Creature.CurrentHp == 75, "Shared knight absorbs for its owner only; overflow returns to that owner.");
            await Cast(oath); knight = GeneralSoldierCmd.Active(ally).Single();
            var hp = enemy.CurrentHp;
            await ((GeneralSoldier)knight.Monster!).BeforeSideTurnEnd(context, CombatSide.Player, [caster.Creature]);
            Check(enemy.CurrentHp == hp, "Shared knight ignores a different owner's end turn.");
            await ((GeneralSoldier)knight.Monster!).BeforeSideTurnEnd(context, CombatSide.Player, [ally.Creature]);
            Check(enemy.CurrentHp == hp - 3, "Shared knight attacks on its owner's end turn.");
            var oldest = knight;
            for (var i = 0; i < 3; i++) await Cast(oath);
            Check(GeneralSoldierCmd.Active(ally).Count == 3 && !GeneralSoldierCmd.Active(ally).Contains(oldest)
                && GeneralSoldierCmd.Active(caster).Count == 3, "Each player caps at three and replaces only its own oldest soldier.");
        }
        {
            var (state, caster, enemy) = SpellCombatChecks.MakeCombat();
            var ally = Add(state, 2, ModelDb.Character<Necrobinder>());
            await OstyCmd.Summon(context, ally, 6, null);
            await Cast(New<GeneralBattlefieldCooperation>(state, caster));
            var knight = GeneralSoldierCmd.Active(ally).Single();
            Check(ally.PlayerCombatState!.Pets.Count == 2 && ally.Osty!.CurrentHp == 6, "Native Osty coexists and does not occupy a soldier slot.");
            await CreatureCmd.Damage(context, ally.Creature, 9, ValueProp.Move, enemy, null, null);
            Check(ally.Osty!.IsDead && knight.CurrentHp == 5 && ally.Creature.CurrentHp == 72, "Native first redirect stays with Osty; overflow returns to owner without a second soldier redirect.");
            await CreatureCmd.Damage(context, ally.Creature, 4, ValueProp.Move, enemy, null, null);
            Check(knight.CurrentHp == 1 && ally.Creature.CurrentHp == 72, "After Osty falls, the earliest living soldier takes subsequent enemy attacks.");
        }
        foreach (var upgraded in new[] { false, true })
        {
            var (state, caster, enemy) = SpellCombatChecks.MakeCombat();
            var players = new[] { caster, Add(state, 2, ModelDb.Character<Ironclad>()), Add(state, 3, ModelDb.Character<Necrobinder>()), Add(state, 4, ModelDb.Character<Regent>()) };
            var choices = new TowerSelector();
            var card = New<GeneralAllianceOath>(state, caster, upgraded);
            using (MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(choices)) await Cast(card);
            Check(choices.Owners.SequenceEqual(players), "Four independent native selection menus are owned by their respective recipients.");
            for (var i = 0; i < players.Length; i++)
            {
                var player = players[i];
                Check(GeneralTowerCmd.Get(player, (GeneralTowerKind)i)?.Level == 1 && player.Creature.GetPowerAmount<GeneralArchitectPower>() == (upgraded ? 3 : 2), "Selected I tower and visible persistent Architect buff are recipient-owned.");
                Check(player.Creature.GetPowerAmount<StrengthPower>() == 0, "Architect grants no Strength.");
            }
            Check(GeneralSoldierCmd.Active(players[1]).Single().Monster is GeneralMilitia, "Ally I barracks immediately summons its own militia.");
            var hp = enemy.CurrentHp;
            await caster.Creature.GetPower<GeneralArcherTowerPower>()!.Act(context);
            Check(enemy.CurrentHp == hp - (upgraded ? 5 : 4), "Architect increases manual archer action damage.");
            var artillery = players[3].Creature.GetPower<GeneralArtilleryTowerPower>()!;
            var aoe = New<GeneralRainOfFire>(state, players[3]);
            Check(artillery.ModifyDamageAdditive(enemy, 14, ValueProp.Move, players[3].Creature, aoe, null) == (upgraded ? 7 : 6), "Artillery contribution receives Architect once.");
            foreach (var player in players)
                foreach (var kind in Enum.GetValues<GeneralTowerKind>())
                    if (GeneralTowerCmd.Get(player, kind) is null) await GeneralTowerCmd.Build(context, player, kind, null);
            using (MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new RejectSelector())) await Cast(card);
            Check(players.All(p => p.Creature.GetPowerAmount<GeneralArchitectPower>() == (upgraded ? 6 : 4))
                && players.All(p => Enum.GetValues<GeneralTowerKind>().All(k => GeneralTowerCmd.Get(p, k)!.Level == 1)), "Full tower slots skip selection/build but stack permanent damage, never upgrade existing towers.");
            foreach (var player in players)
                await player.Creature.GetPower<GeneralArchitectPower>()!.AfterSideTurnEndLate(context, CombatSide.Player, players.Select(p => p.Creature));
            Check(players.All(p => p.Creature.HasPower<GeneralArchitectPower>()), "Architect persists past the current turn.");
        }
        {
            var (state, caster, enemy) = SpellCombatChecks.MakeCombat();
            var ally = Add(state, 2, ModelDb.Character<Defect>()); var dead = Add(state, 3); dead.Creature.SetCurrentHpInternal(0);
            await GeneralTowerCmd.Build(context, caster, GeneralTowerKind.Archers, null);
            await GeneralTowerCmd.Build(context, ally, GeneralTowerKind.Barracks, null);
            using (MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new FirstEmptySelector())) await Cast(New<GeneralAllianceOath>(state, caster));
            Check(caster.Creature.GetPower<GeneralArcherTowerPower>()!.Level == 1 && caster.Creature.HasPower<GeneralBarracksTowerPower>()
                && ally.Creature.HasPower<GeneralArcherTowerPower>() && ally.Creature.GetPower<GeneralBarracksTowerPower>()!.Level == 1,
                "Partly occupied tower menus contain only empty slots; existing I towers stay I.");
            Check(!dead.Creature.HasPower<GeneralArchitectPower>() && GeneralTowerCmd.Get(dead, GeneralTowerKind.Archers) is null,
                "Architect skips dead recipients completely.");
            var archer = ally.Creature.GetPower<GeneralArcherTowerPower>()!;
            var hp = enemy.CurrentHp;
            CardPlay Attack(Player owner) => new() { Card = New<GeneralStrike>(state, owner), Player = owner, Target = enemy,
                Resources = default, ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1, IsAutoPlay = false };
            await archer.AfterCardPlayed(context, Attack(caster));
            Check(enemy.CurrentHp == hp, "Shared arrow tower ignores caster/other players' attacks.");
            await archer.AfterCardPlayed(context, Attack(ally));
            Check(enemy.CurrentHp == hp - 4, "Shared arrow tower naturally responds to its recipient's attacks.");
            await GeneralTowerCmd.Build(context, ally, GeneralTowerKind.Mages, null);
            var mage = ally.Creature.GetPower<GeneralMageTowerPower>()!;
            for (var i = 0; i < 2; i++)
            {
                var skill = New<GeneralDefend>(state, ally);
                var play = new CardPlay { Card = skill, Player = ally, Resources = default, ResultPile = PileType.Discard,
                    PlayIndex = 0, PlayCount = 1, Target = null, IsAutoPlay = false };
                CombatManager.Instance.History.CardPlayFinished(state, play);
                await mage.AfterCardPlayed(context, play);
            }
            Check(enemy.CurrentHp == hp - 10 && enemy.GetPowerAmount<DexterityPower>() == -1,
                "Shared mage tower responds to the recipient's second skill and gains Architect damage.");
            var bonus = ally.Creature.GetPower<GeneralArchitectPower>()!;
            var text = bonus.Description; text.Add("Amount", bonus.Amount);
            Check(bonus.Title.GetFormattedText() == "建筑大师" && text.GetFormattedText().Contains("增加2点"),
                "Architect hover shows its own title and actual cumulative damage.");
            ally.AfterCombatEnd();
            Check(ally.PlayerCombatState!.Pets.Count == 0 && !ally.Creature.HasPower<GeneralArchitectPower>()
                && !ally.Creature.HasPower<GeneralArcherTowerPower>(), "Native combat cleanup removes shared soldiers and tower/Architect buffs.");
        }
        SpellCombatChecks.SetTurnState(null);
        return cases;
    }
    private sealed class TowerSelector : ICardSelector
    {
        public List<Player> Owners { get; } = [];
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect)
        {
            var cards = options.ToArray();
            var player = cards[0].Owner;
            if (cards.Any(c => c.Owner != player)) throw new InvalidOperationException("Mixed tower menu owners.");
            var chosen = cards[Owners.Count % cards.Length]; Owners.Add(player);
            return Task.FromResult<IEnumerable<CardModel>>([chosen]);
        }
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<CardRewardAlternative> alternatives) => throw new NotSupportedException();
    }
    private sealed class RejectSelector : ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect) => throw new InvalidOperationException("Unexpected menu for full towers.");
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<CardRewardAlternative> alternatives) => throw new NotSupportedException();
    }
    private sealed class FirstEmptySelector : ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect)
        {
            var cards = options.ToArray();
            if (cards.Length != 3 || cards.Any(c => !c.Title.EndsWith(" I"))) throw new InvalidOperationException("Occupied slots leaked into an empty-tower menu.");
            return Task.FromResult<IEnumerable<CardModel>>([cards[0]]);
        }
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<CardRewardAlternative> alternatives) => throw new NotSupportedException();
    }
}


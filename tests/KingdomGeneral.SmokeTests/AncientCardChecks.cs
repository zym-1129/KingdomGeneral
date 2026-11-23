using System.Reflection;
using MegaCrit.Sts2.Core.HoverTips;
using BaseLib.Abstracts;
using HarmonyLib;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using KingdomGeneral.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class AncientCardChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); cases++; }
        var nativeTranscendence = ArchaicTooth.TranscendenceCards.ToArray();
        var harmony = new Harmony("KingdomGeneral.HeadlessAncientCards");
        foreach (var name in new[] { "ArchaicToothTranscendenceUpgradesPatch", "DustyTomePatch" })
            harmony.CreateClassProcessor(typeof(ITomeCard).Assembly.GetType("BaseLib.Patches.Content." + name, true)!).Patch();
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon)),
            prefix: new HarmonyMethod(typeof(AncientCardChecks), nameof(NoNativeIcon)) { priority = Priority.First + 1 });
        harmony.Patch(AccessTools.PropertyGetter(typeof(EnchantmentModel), nameof(EnchantmentModel.Icon)),
            prefix: new HarmonyMethod(typeof(AncientCardChecks), nameof(NoNativeIcon)));
        var powers = new PowerModel[] { ModelDb.Power<GeneralGeraldBeyondPower>(), ModelDb.Power<GeneralFatePower>(), ModelDb.Power<GeneralFateSpentPower>() };
        typeof(CustomPowerModel).Assembly.GetType("BaseLib.Patches.Localization.ModelLocPatch", true)!
            .GetMethod("AddModelLoc", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [powers.ToDictionary(p => p.Id, p => (AbstractModel)p)]);
        var originalNetId = LocalContext.NetId;
        var context = new ThrowingPlayerChoiceContext();
        try
        {
            Check(((ITranscendenceCard)ModelDb.Card<GeneralGerald>()).GetTranscendenceTransformedCard() == ModelDb.Card<GeneralKingdomAtlas>(),
                "Gerald exposes the correct BaseLib transcendence mapping.");
            Check(((ITomeCard)ModelDb.Card<GeneralGeneralEpic>()).TomeCharacter is General,
                "Fate has an explicit General-only DustyTome character.");
            Check(ArchaicTooth.TranscendenceCards.Contains(ModelDb.Card<GeneralKingdomAtlas>())
                && !ArchaicTooth.TranscendenceCards.Contains(ModelDb.Card<GeneralGeneralEpic>())
                && ArchaicTooth.TranscendenceCards.ToHashSet().SetEquals(nativeTranscendence.Append(ModelDb.Card<GeneralKingdomAtlas>())), "Native transcendence set preserves every installed vanilla mapping and adds only Gerald.");
            foreach (var upgraded in new[] { false, true })
            {
                var player = SpellCombatChecks.MakePlayer(190);
                var run = GeneralEventChecks.MakeRun(player);
                var card = run.CreateCard<GeneralGerald>(player);
                if (upgraded) CardCmd.Upgrade(card);
                CardCmd.Enchant((Nimble)ModelDb.Enchantment<Nimble>().MutableClone(), card, 2);
                await CardPileCmd.Add(card, PileType.Deck);
                var tooth = (ArchaicTooth)ModelDb.Relic<ArchaicTooth>().ToMutable();
                Check(tooth.SetupForPlayer(player), "Actual tooth setup finds General's starting Gerald.");
                player.AddRelicInternal(tooth); await tooth.AfterObtained();
                var result = player.Deck.Cards.OfType<GeneralKingdomAtlas>().Single();
                Check(!player.Deck.Cards.OfType<GeneralGerald>().Any() && result.IsUpgraded == upgraded
                    && result.Enchantment is Nimble { Amount: 2 }, "Native transformation replaces the card and preserves upgrade/enchantment.");
                var saved = RelicModel.FromSerializable(tooth.ToSerializable());
                Check(saved is ArchaicTooth { StarterCard: not null, AncientCard: not null }, "Native tooth saves both card previews.");
                Check(!((ArchaicTooth)ModelDb.Relic<ArchaicTooth>().ToMutable()).SetupForPlayer(player), "No base Gerald means no tooth offer.");
            }
            {
                var player = SpellCombatChecks.MakePlayer(191); GeneralEventChecks.MakeRun(player);
                var tome = (DustyTome)ModelDb.Relic<DustyTome>().ToMutable();
                tome.SetupForPlayer(player);
                Check(tome.AncientCard == ModelDb.Card<GeneralGeneralEpic>().Id, "Actual BaseLib/native tome setup specifies Fate only.");
                player.AddRelicInternal(tome); await tome.AfterObtained();
                Check(player.Deck.Cards.OfType<GeneralGeneralEpic>().Single().IsUpgraded, "Native tome awards upgraded Fate.");
                Check(((DustyTome)RelicModel.FromSerializable(tome.ToSerializable())).AncientCard == tome.AncientCard,
                    "Native tome selection persists across serialization.");
            }

            foreach (var upgraded in new[] { false, true })
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat(); LocalContext.NetId = player.NetId;
                var card = New<GeneralKingdomAtlas>(state, player, upgraded); await Cast(card);
                Check(card.EnergyCost.GetWithModifiers(CostModifiers.All) == (upgraded ? 0 : 1)
                    && player.Creature.Block == (upgraded ? 15 : 12) && GeneralHeroCmd.Active(player)?.Hero == GeneralHero.GeraldBeyond,
                    $"Transcendent Gerald: upgraded={upgraded}, cost={card.EnergyCost.GetWithModifiers(CostModifiers.All)}, block={player.Creature.Block}, hero={GeneralHeroCmd.Active(player)?.Hero}, base={card.DynamicVars.Block.BaseValue}.");
                await CreatureCmd.Damage(context, player.Creature, 4, ValueProp.Move, enemy, null, null);
                Check(enemy.CurrentHp == 92 && player.Creature.CurrentHp == 75, "Blocked enemy attack reflects twice the blocked amount.");
                await CreatureCmd.Damage(context, player.Creature, 3, ValueProp.Unpowered | ValueProp.Unblockable, null, null, null);
                Check(enemy.CurrentHp == 92, "Self/status loss does not reflect.");
                var first = await GeneralSoldierCmd.Summon(context, player, 1);
                var second = await GeneralSoldierCmd.Summon(context, player, 2);
                var attack = New<GeneralStrike>(state, player);
                await Hook.AfterCardPlayed(state, context, Play(attack));
                Check(new[] { first!, second! }.All(s => s.Block == 1 && s.GetPowerAmount<StrengthPower>() == 1),
                    "Every living soldier gains one block and one Strength per attack card.");
                var replay = Play(attack, 0, 2); await Hook.AfterCardPlayed(state, context, replay);
                Check(first!.Block == 1, "First replay does not count as an additional played card.");
                await Hook.AfterCardPlayed(state, context, Play(attack, 1, 2));
                Check(first.Block == 2 && first.GetPowerAmount<StrengthPower>() == 2, "Final replay grants exactly one more soldier buff.");
                await GeneralHeroCmd.Switch(context, player, GeneralHero.Alleria, null);
                await Hook.AfterCardPlayed(state, context, Play(attack));
                Check(first.Block == 2 && first.GetPowerAmount<StrengthPower>() == 2, "Switched-out Gerald grants no new soldier buffs.");
            }

            foreach (var upgraded in new[] { false, true })
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat(); LocalContext.NetId = player.NetId;
                var card = New<GeneralGeneralEpic>(state, player, upgraded); await Cast(card); await Cast(card);
                var power = player.Creature.GetPower<GeneralFatePower>()!;
                var percent = upgraded ? 70 : 50;
                var library = ModelDb.Card<GeneralGeneralEpic>().ToMutable();
                if (upgraded) { library.UpgradeInternal(); library.FinalizeUpgradeInternal(); }
                foreach (var shown in new CardModel[] { library, card })
                {
                    var tip = shown.HoverTips.OfType<HoverTip>().Single(t => t.Title == "背负宿命之人");
                    Check(System.Text.RegularExpressions.Regex.Replace(tip.Description, @"\[[^\]]*\]", "").Contains(percent + "%"),
                        "Fate card hover must show " + percent + "% in library and combat: " + tip.Description);
                }
                Check(power.HoverTips.OfType<HoverTip>().Single(t => t.Title == "背负宿命之人").Description.Contains(percent + "%"),
                    "Live Fate buff shows actual healing percentage.");
                Check(power.Amount == (upgraded ? 70 : 50) && player.Creature.Powers.OfType<GeneralFatePower>().Count() == 1
                    && card.EnergyCost.GetWithModifiers(CostModifiers.All) == 3, "Repeated Fate neither stacks nor changes three-energy cost.");
                player.Creature.SetCurrentHpInternal(10);
                await CreatureCmd.Damage(context, player.Creature, 2, ValueProp.Move, enemy, null, null);
                Check(player.Creature.CurrentHp == 8 && player.Creature.HasPower<GeneralFatePower>(), "Nonfatal damage does not consume protection.");
                await CreatureCmd.Damage(context, player.Creature, 100, ValueProp.Move, enemy, null, null);
                Check(player.Creature.CurrentHp == (upgraded ? 52 : 37) && !player.Creature.HasPower<GeneralFatePower>()
                    && player.Creature.GetPower<GeneralFateSpentPower>() is { IsVisible: false }, "Fatal damage is prevented; restore exact max-HP fraction and consume visible buff.");
                await Cast(card);
                Check(!player.Creature.HasPower<GeneralFatePower>(), "Replaying Fate cannot rearm it in this combat.");
                await CreatureCmd.Damage(context, player.Creature, 1, ValueProp.Move, enemy, null, null);
                Check(player.Creature.CurrentHp == (upgraded ? 51 : 36), "Later attack segments damage the restored player normally.");
                Check(power.ShouldDieLate(player.Creature), "Consumed detached Fate cannot prevent death again.");
            }
            {
                var (state, player, _) = SpellCombatChecks.MakeCombat(); LocalContext.NetId = player.NetId;
                await Cast(New<GeneralGeneralEpic>(state, player));
                await Cast(New<GeneralGeneralEpic>(state, player, true));
                await Cast(New<GeneralGeneralEpic>(state, player));
                Check(player.Creature.GetPower<GeneralFatePower>()!.Amount == 70, "Upgraded Fate improves the same protection without additive stacking or downgrade.");
                player.Creature.SetCurrentHpInternal(1);
                await CreatureCmd.Damage(context, player.Creature, 2, ValueProp.Unpowered | ValueProp.Unblockable, null, null, null);
                Check(player.Creature.CurrentHp == 52, "Fatal status damage also uses the same one-time protection.");
            }
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat(); LocalContext.NetId = player.NetId;
                await Cast(New<GeneralGeneralEpic>(state, player));
                player.Creature.SetCurrentHpInternal(5);
                await GeneralSoldierCmd.Summon(context, player, 1);
                await CreatureCmd.Damage(context, player.Creature, 6, ValueProp.Move, enemy, null, null);
                Check(player.Creature.CurrentHp == 2 && player.Creature.HasPower<GeneralFatePower>(),
                    "Soldier absorption precedes Fate and does not spend protection.");
                await GeneralSoldierCmd.Summon(context, player, 1);
                await CreatureCmd.Damage(context, player.Creature, 20, ValueProp.Move, enemy, null, null);
                Check(player.Creature.CurrentHp == 37 && player.Creature.HasPower<GeneralFateSpentPower>(),
                    "Fatal overflow after soldier death uses Fate exactly once.");
                player.AfterCombatEnd();
                Check(!player.Creature.HasPower<GeneralFateSpentPower>() && player.Creature.Powers.Count == 0,
                    "Native combat cleanup removes the once-per-combat marker.");
                player.ResetCombatState();
                await Cast(New<GeneralGeneralEpic>(state, player));
                Check(player.Creature.HasPower<GeneralFatePower>(), "Next combat can arm Fate again.");
                player.Creature.SetCurrentHpInternal(1);
                await CreatureCmd.SetCurrentHp(player.Creature, 0);
                Check(player.Creature.CurrentHp == 37 && player.Creature.HasPower<GeneralFateSpentPower>(),
                    "Native zero-HP fallback uses the same one-time protection.");
            }
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat(); LocalContext.NetId = player.NetId;
                var sword = (GeneralElynieSword)ModelDb.Relic<GeneralElynieSword>().ToMutable();
                player.AddRelicInternal(sword);
                await Cast(New<GeneralGeneralEpic>(state, player));
                player.Creature.SetCurrentHpInternal(1);
                await CreatureCmd.Damage(context, player.Creature, 100, ValueProp.Move, enemy, null, null);
                var fateSpent = player.Creature.HasPower<GeneralFateSpentPower>();
                Check(sword.WasUsed != fateSpent, "One fatal hit consumes only one of sword and Fate.");
                Check(player.Creature.CurrentHp == (sword.WasUsed ? 52 : 37), "First protection restores its own percentage.");
                await CreatureCmd.Damage(context, player.Creature, 100, ValueProp.Move, enemy, null, null);
                Check(sword.WasUsed && player.Creature.HasPower<GeneralFateSpentPower>()
                    && player.Creature.CurrentHp == (fateSpent ? 52 : 37), "Next fatal hit consumes the remaining protection.");
            }
            SpellCombatChecks.SetTurnState(null);
            return cases;
        }
        finally { LocalContext.NetId = originalNetId; harmony.UnpatchAll(harmony.Id); SpellCombatChecks.SetTurnState(null); }
    }
    private static bool NoNativeIcon(ref Godot.Texture2D? __result) { __result = null; return false; }
    private static T New<T>(MegaCrit.Sts2.Core.Combat.CombatState state, Player player, bool upgraded = false) where T : CardModel
    {
        var card = (T)state.CreateCard(ModelDb.Card<T>(), player);
        player.PlayerCombatState!.PlayPile.AddInternal(card);
        if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
        return card;
    }
    private static CardPlay Play(CardModel card, int index = 0, int count = 1) => new()
    { Card = card, Player = card.Owner, Target = null, ResultPile = PileType.Discard, PlayIndex = index, PlayCount = count, Resources = default, IsAutoPlay = false };
    private static Task Cast(CardModel card) => (Task)card.GetType().GetMethod("OnPlay", BindingFlags.NonPublic | BindingFlags.Instance)!
        .Invoke(card, [new ThrowingPlayerChoiceContext(), Play(card)])!;
}

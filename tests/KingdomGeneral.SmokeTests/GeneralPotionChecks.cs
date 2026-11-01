using System.Reflection;
using BaseLib.Abstracts;
using HarmonyLib;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using KingdomGeneral.PotionPools;
using KingdomGeneral.Potions;
using KingdomGeneral.Powers;
using KingdomGeneral.Relics;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class GeneralPotionChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        void Check(bool ok, string why) { if (!ok) throw new InvalidOperationException(why); cases++; }
        var pool = ModelDb.PotionPool<GeneralPotionPool>();
        var potions = pool.AllPotions.Cast<GeneralPotion>().ToArray();
        Check(ModelDb.Character<General>().PotionPool == pool && pool.SeenByDefault, "Dedicated visible General potion pool");
        Check(potions.Length == 3 && potions.Select(p => p.Id).Distinct().Count() == 3, "Three unique registered potions");
        Check(potions.Select(p => p.Rarity).Order().SequenceEqual(new[] { PotionRarity.Common, PotionRarity.Uncommon, PotionRarity.Rare }), "One potion per normal rarity");
        var loc = typeof(CustomPotionModel).Assembly.GetType("BaseLib.Patches.Localization.ModelLocPatch", true)!;
        loc.GetMethod("AddModelLoc", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null,
            [potions.ToDictionary(p => p.Id, p => (AbstractModel)p)]);
        var harmony = new Harmony("KingdomGeneral.HeadlessPotionAssets");
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon)),
            prefix: new HarmonyMethod(typeof(GeneralPotionChecks), nameof(NoNativeIcon)) { priority = Priority.First });
        foreach (var name in new[] { "ImagePatch", "OutlinePatch", "LargeImagePatch" })
            harmony.CreateClassProcessor(typeof(CustomPotionModel).GetNestedType(name, BindingFlags.NonPublic)!).Patch();
        foreach (var potion in potions)
        {
            Check(potion.Pool == pool && potion.Usage == PotionUsage.CombatOnly, "Pool and combat-only use: " + potion.Id);
            Check(!potion.PassesCustomUsabilityCheck && !potion.ToMutable().PassesCustomUsabilityCheck, "Unowned previews safely unusable: " + potion.Id);
            Check(!potion.DynamicDescription.GetFormattedText().Contains("???") && !potion.DynamicDescription.GetFormattedText().Contains('{'), "Native localized dynamic description: " + potion.Id);
            // OutlinePath calls native ResourceLoader.Exists; verify its actual patched source getter without a renderer.
            var outlinePath = (string)typeof(PotionModel).GetProperty("PackedOutlinePath", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(potion)!;
            Check(potion.ImagePath == potion.CustomPackedImagePath && outlinePath == potion.CustomPackedOutlinePath
                && potion.LargeImagePath == potion.CustomLargeImagePath, "Actual BaseLib art routes: " + potion.Id);
            Check(potion.ExtraHoverTips.Any(), "Potion mechanism hover tips: " + potion.Id);
            Check(!potion.Title.GetFormattedText().Contains("???"), "Native potion title: " + potion.Id);
            var restored = PotionModel.FromSerializable(potion.ToMutable().ToSerializable(0));
            Check(restored.Id == potion.Id && restored.GetType() == potion.GetType(), "Native potion save/load preserves model: " + potion.Id);
        }
        Check(ModelDb.Potion<GeneralFrozotov>().DynamicDescription.GetFormattedText() ==
            "给予所有敌人[blue]2[/blue]层[gold]虚弱[/gold]。\n获得[blue]8[/blue]点[gold]格挡[/gold]。", "Frozotov uses native potion wording and colors");
        Check(ModelDb.Potion<GeneralCorruptedPotion>().DynamicDescription.GetFormattedText() ==
            "建造或升级所有[gold]防御塔[/gold][blue]1[/blue]级。\n失去[blue]2[/blue]点生命。", "Corruption concise current effect, no old extra action");
        var freeLoadoutPath = Environment.GetEnvironmentVariable("GENERAL_FREELOADOUT_DLL");
        if (!string.IsNullOrEmpty(freeLoadoutPath))
        {
            var assembly = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(freeLoadoutPath));
            var searchKey = assembly.GetType("FreeLoadout.Tabs.AddPotionsTab", true)!
                .GetMethod("SearchKeyOf", BindingFlags.NonPublic | BindingFlags.Static)!;
            var source = ModelDb.AllPotionPools.SelectMany(p => p.AllPotions).ToArray();
            foreach (var potion in potions)
            {
                var title = potion.Title.GetFormattedText();
                var key = (string)searchKey.Invoke(null, [potion, title])!;
                Check(source.Contains(potion) && key.Contains(title.ToLowerInvariant()) && key.Contains(potion.Id.Entry.ToLowerInvariant()),
                    "Actual FreeLoadout potion catalog source/search entry: " + potion.Id);
            }
        }

        var context = new ThrowingPlayerChoiceContext();
        var (state, player, enemy) = SpellCombatChecks.MakeCombat();
        void Reset() { (state, player, enemy) = SpellCombatChecks.MakeCombat(); }
        T Relic<T>() where T : RelicModel
        { var relic = (T)ModelDb.Relic<T>().ToMutable(); player.AddRelicInternal(relic); return relic; }
        T Potion<T>() where T : PotionModel
        {
            var potion = (T)ModelDb.Potion<T>().ToMutable();
            Check(player.AddPotionInternal(potion, silent: true).success, "Native belt accepts " + potion.Id);
            return potion;
        }
        async Task Use(PotionModel potion)
        {
            Check(potion.PassesCustomUsabilityCheck && potion.IsValidTarget(potion.TargetType == TargetType.Self ? player.Creature : null), "Native potion usability");
            var energy = player.PlayerCombatState!.Energy;
            LocalContext.NetId = player.NetId;
            await potion.OnUseWrapper(context, potion.TargetType == TargetType.Self ? player.Creature : null);
            Check(potion.HasBeenRemovedFromState && !player.Potions.Contains(potion), "Native wrapper consumes only current bottle");
            Check(player.PlayerCombatState.Energy >= energy, "Potion consumes no energy");
        }
        var originalLocalId = LocalContext.NetId;
        try
        {
            GeneralFeedbackChecks.InitializeUnlocks(player);
            var options = PotionFactory.GetPotionOptions(player).ToArray();
            Check(potions.All(options.Contains) && options.Any(p => p is not GeneralPotion), "Native reward/shop generation preserves General and shared potions");
            Check(player.UnlockState.Potions.Intersect(potions).Count() == 3, "All potions unlocked in native compendium");
            var elixir = Potion<GeneralElixirOfMight>(); await Use(elixir);
            var troop = GeneralSoldierCmd.Active(player).Single();
            Check(troop.Monster is GeneralFootman && troop.MaxHp == 4 && troop.CurrentHp == 4, "Elixir summons one normal infantry");
            Check(GeneralTowerCmd.Get(player, GeneralTowerKind.Barracks) is null && enemy.CurrentHp == 100, "Elixir needs no barracks and does not command immediate attacks");
            Reset(); await PowerCmd.Apply<GeneralFineArmorPower>(context, player.Creature, 2, player.Creature, null);
            await Use(Potion<GeneralElixirOfMight>());
            Check(GeneralSoldierCmd.Active(player).Single().MaxHp == 6, "Potion infantry receives existing summon technology");

            Reset(); for (var i = 0; i < 3; i++) await GeneralSoldierCmd.Summon(context, player, 1);
            var old = GeneralSoldierCmd.Active(player).ToArray(); await Use(Potion<GeneralElixirOfMight>());
            Check(GeneralSoldierCmd.Active(player).Count == 3 && !GeneralSoldierCmd.Active(player).Contains(old[0])
                && GeneralSoldierCmd.Active(player).Contains(old[1]) && GeneralSoldierCmd.Active(player).Last().Monster is GeneralFootman,
                "Full elixir replaces oldest soldier only");

            Reset(); var enemy2 = SpellCombatChecks.AddEnemy(state);
            await PowerCmd.Apply<ArtifactPower>(context, enemy2, 1, enemy2, null);
            await PowerCmd.Apply<DexterityPower>(context, player.Creature, 10, player.Creature, null);
            await Use(Potion<GeneralFrozotov>());
            Check(enemy.GetPower<WeakPower>()?.Amount == 2 && enemy2.GetPower<WeakPower>() is null && enemy2.GetPower<ArtifactPower>() is null,
                "Frozotov applies weakness to all enemies with native artifact interception");
            Check(player.Creature.Block == 8 && enemy.CurrentHp == 100 && enemy2.CurrentHp == 100, "Unpowered eight block, no invented freeze or damage");

            Reset(); var other = SpellCombatChecks.MakePlayer(2); state.AddPlayer(other); other.ResetCombatState();
            await GeneralSoldierCmd.Summon(context, other, 1);
            await GeneralTowerCmd.Build(context, other, GeneralTowerKind.Archers, null);
            await Use(Potion<GeneralCorruptedPotion>());
            Check(Enum.GetValues<GeneralTowerKind>().All(k => GeneralTowerCmd.Get(player, k)?.Level == 1), "Corruption builds all four empty slots");
            Check(player.Creature.CurrentHp == 73 && GeneralSoldierCmd.Active(player).Single().Monster is GeneralMilitia, "Corruption pays two HP after barracks build summons militia");
            Check(other.Creature.CurrentHp == 75 && GeneralTowerCmd.Get(other, GeneralTowerKind.Archers)?.Level == 1
                && GeneralTowerCmd.Get(other, GeneralTowerKind.Barracks) is null && GeneralSoldierCmd.Active(other).Count == 1, "Potion states isolated by holder");
            Check(enemy.CurrentHp == 92, "Building potion triggers new I cannon construction damage once");

            for (var level = 1; level <= 3; level++)
            {
                Reset();
                foreach (var kind in Enum.GetValues<GeneralTowerKind>())
                    for (var i = 0; i < level; i++) await GeneralTowerCmd.Build(context, player, kind, null);
                var barracks = player.Creature.GetPower<GeneralBarracksTowerPower>()!;
                await barracks.BeforeHandDraw(player, context, state);
                var count = GeneralSoldierCmd.Active(player).Count;
                await Use(Potion<GeneralCorruptedPotion>());
                Check(Enum.GetValues<GeneralTowerKind>().All(k => GeneralTowerCmd.Get(player, k)?.Level == Math.Min(level + 1, 3)), "Corruption honors locked level ceiling from " + level);
                Check(barracks.RecruitmentProgress == 1, "Potion preserves barracks wait progress");
                Check(player.Creature.CurrentHp == 73 && enemy.CurrentHp == (level == 1 ? 76 : 52), "Two HP even at ceiling; only actual cannon upgrades deal construction damage");
                Check(level == 3 ? GeneralSoldierCmd.Active(player).Count == count :
                    GeneralSoldierCmd.Active(player).Last().Monster is GeneralSoldier soldier && soldier.GetType() == (level == 1 ? typeof(GeneralFootman) : typeof(GeneralKnight)),
                    "Only actual barracks upgrade immediately recruits its new tier");
            }

            foreach (var branch in new[] { GeneralTowerBranch.Rangers, GeneralTowerBranch.HolyOrder, GeneralTowerBranch.Sorcerer, GeneralTowerBranch.Tesla })
            {
                Reset(); for (var i = 0; i < 2; i++) await GeneralTowerCmd.Build(context, player, branch.Kind(), null);
                await GeneralTowerCmd.SelectBranch(context, player, branch, null);
                await Use(Potion<GeneralCorruptedPotion>());
                Check(GeneralTowerCmd.Get(player, branch.Kind()) is { Level: 4 } tower && tower.ActiveBranch == branch, "Potion activates selected IV branch: " + branch);
                Check(Enum.GetValues<GeneralTowerKind>().Where(k => k != branch.Kind()).All(k => GeneralTowerCmd.MaxLevel(player, k) == 3), "Potion does not unlock unrelated IV slots");
                if (branch == GeneralTowerBranch.HolyOrder)
                    Check(GeneralSoldierCmd.Active(player).Last().Monster is GeneralPaladin, "IV barracks immediately recruits current branch");
                var soldiers = GeneralSoldierCmd.Active(player).ToArray();
                await Use(Potion<GeneralCorruptedPotion>());
                Check(GeneralTowerCmd.Get(player, branch.Kind()) is { Level: 4 } maxed && maxed.ActiveBranch == branch
                    && player.Creature.CurrentHp == 71, "Already IV tower retains its branch and potion still costs HP");
                if (branch == GeneralTowerBranch.HolyOrder)
                    Check(GeneralSoldierCmd.Active(player).SequenceEqual(soldiers), "Maxed IV barracks does not recruit an extra soldier");
            }

            Reset(); var gem = Relic<GeneralSunGem>(); await gem.AfterEnergyReset(player);
            var beforeEnergy = player.PlayerCombatState!.Energy;
            var hammer = Relic<GeneralAncientHammer>();
            await PowerCmd.Apply<GeneralKnowledgePower>(context, player.Creature, 100, player.Creature, null);
            await GeneralHeroCmd.Switch(context, player, GeneralHero.Dianyun, null);
            var gold = player.Gold; await CreatureCmd.GainBlock(player.Creature, 20, ValueProp.Unpowered, null);
            await Use(Potion<GeneralCorruptedPotion>());
            Check(player.PlayerCombatState.Energy == beforeEnergy + 1, "Four constructions trigger Sun Gem once");
            Check(player.Creature.CurrentHp == 73 && player.Creature.Block == 20 && GeneralSoldierCmd.Active(player).Single().CurrentHp == 3,
                "Self loss ignores block/soldiers and knowledge multiplication");
            Check(player.Gold == gold && hammer.DisplayAmount == 0 && enemy.CurrentHp == 84 && enemy.GetPower<PoisonPower>() is null,
                "Potion self-loss triggers no attack, gold or poison");
            Reset(); player.Creature.SetCurrentHpInternal(1);
            await Use(Potion<GeneralCorruptedPotion>());
            Check(player.Creature.IsDead && player.Creature.CurrentHp == 0, "Two-HP payment has no invented nonlethal floor");
            Reset(); var sword = Relic<GeneralElynieSword>(); player.Creature.SetCurrentHpInternal(1);
            await Use(Potion<GeneralCorruptedPotion>());
            Check(sword.WasUsed && player.Creature.CurrentHp == 52 && Enum.GetValues<GeneralTowerKind>().All(k => GeneralTowerCmd.Get(player, k)?.Level == 1),
                "Low HP allowed; all builds precede native sword protection");
        }
        finally { LocalContext.NetId = originalLocalId; harmony.UnpatchAll(harmony.Id); }
        return cases;
    }
    private static bool NoNativeIcon(ref Godot.Texture2D? __result) { __result = null; return false; }
}

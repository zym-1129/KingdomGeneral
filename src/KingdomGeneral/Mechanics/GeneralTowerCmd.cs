using KingdomGeneral.Cards.Models;
using KingdomGeneral.Cards;
using KingdomGeneral.Localization;
using KingdomGeneral.Powers;
using KingdomGeneral.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

public enum GeneralTowerKind { Archers, Barracks, Mages, Artillery }

public static class GeneralTowerCmd
{
    public static GeneralTowerUnlockPower? Unlock(Player player, GeneralTowerKind kind) => kind switch
    {
        GeneralTowerKind.Archers => player.Creature.GetPower<GeneralArcherUnlockPower>(),
        GeneralTowerKind.Barracks => player.Creature.GetPower<GeneralBarracksUnlockPower>(),
        GeneralTowerKind.Mages => player.Creature.GetPower<GeneralMageUnlockPower>(),
        _ => player.Creature.GetPower<GeneralArtilleryUnlockPower>()
    };
    public static int MaxLevel(Player player, GeneralTowerKind kind) =>
        Unlock(player, kind) is { Branch: not GeneralTowerBranch.None } ? 4 : 3;

    public static async Task SelectBranch(PlayerChoiceContext context, Player player, GeneralTowerBranch branch, CardModel? source)
    {
        if (branch == GeneralTowerBranch.None || !player.Creature.IsAlive || player.Creature.CombatState is null) return;
        var kind = branch.Kind();
        var unlock = Unlock(player, kind);
        if (unlock is null)
        {
            GeneralTowerUnlockPower prototype = kind switch
            {
                GeneralTowerKind.Archers => ModelDb.Power<GeneralArcherUnlockPower>(),
                GeneralTowerKind.Barracks => ModelDb.Power<GeneralBarracksUnlockPower>(),
                GeneralTowerKind.Mages => ModelDb.Power<GeneralMageUnlockPower>(),
                _ => ModelDb.Power<GeneralArtilleryUnlockPower>()
            };
            var mutable = (GeneralTowerUnlockPower)prototype.ToMutable();
            mutable.Select(branch);
            await PowerCmd.Apply(context, mutable, player.Creature, 1, player.Creature, source);
            unlock = Unlock(player, kind);
        }
        unlock?.Select(branch);
        Get(player, kind)?.RefreshBranch();
        await Build(context, player, kind, source);
    }
    public static GeneralTowerPower? Get(Player player, GeneralTowerKind kind) => kind switch
    {
        GeneralTowerKind.Archers => player.Creature.GetPower<GeneralArcherTowerPower>(),
        GeneralTowerKind.Barracks => player.Creature.GetPower<GeneralBarracksTowerPower>(),
        GeneralTowerKind.Mages => player.Creature.GetPower<GeneralMageTowerPower>(),
        _ => player.Creature.GetPower<GeneralArtilleryTowerPower>()
    };
    public static IReadOnlyList<(GeneralTowerKind Kind, CardModel Card)> Choices(Player player)
    {
        (GeneralTowerKind, CardModel)[] options =
        [
            (GeneralTowerKind.Archers, ModelDb.Card<GeneralBuildArchers>()),
            (GeneralTowerKind.Barracks, ModelDb.Card<GeneralBuildBarracks>()),
            (GeneralTowerKind.Mages, ModelDb.Card<GeneralBuildMages>()),
            (GeneralTowerKind.Artillery, ModelDb.Card<GeneralBuildArtillery>())
        ];
        return options.Where(option => (Get(player, option.Item1)?.Level ?? 0) < MaxLevel(player, option.Item1))
            .Select(option =>
            {
                var level = (Get(player, option.Item1)?.Level ?? 0) + 1;
                var card = (GeneralCard)option.Item2.ToMutable();
                card.Owner = player;
                var text = GeneralLocalization.Load("tower_choices", option.Item1.ToString()).ToDictionary(p => p.Item1, p => p.Item2);
                var damage = option.Item1 switch
                {
                    GeneralTowerKind.Archers => new[] { 2, 3, 4, 4 }[level - 1],
                    GeneralTowerKind.Artillery => Math.Min(level, 3) * 3,
                    _ => new[] { 4, 6, 8, 8 }[level - 1]
                };
                if (option.Item1 == GeneralTowerKind.Archers && GeneralHeroCmd.Has(player, GeneralHero.Eridan)) damage += 4;
                var title = text["title"];
                var description = text["description"].Replace("{Damage}", damage.ToString())
                    .Replace("{Soldier}", new[] { "民兵（3生命／1攻击）", "步兵（4生命／2攻击）", "骑士（5生命／3攻击）", "当前分支士兵" }[level - 1]);
                if (level == 4 && Unlock(player, option.Item1) is { } selected)
                {
                    var section = option.Item1 switch { GeneralTowerKind.Archers => "ArcherTower", GeneralTowerKind.Barracks => "BarracksTower", GeneralTowerKind.Mages => "MageTower", _ => "ArtilleryTower" };
                    var branchText = GeneralLocalization.Load("powers", section).ToDictionary(p => p.Item1, p => p.Item2);
                    title = branchText[selected.Branch + ".title"];
                    description = branchText[selected.Branch + ".description"].Replace("{Damage}", damage.ToString()).Replace("{Progress}", "0");
                }
                card.SetConstructionChoice(title + " " + new[] { "I", "II", "III", "IV" }[level - 1], description,
                    level == 4 ? Unlock(player, option.Item1)!.Branch : GeneralTowerBranch.None, level);
                card.SetToFreeThisCombat();
                return (option.Item1, (CardModel)card);
            }).ToArray();
    }
    public static async Task BuildWithAudio(PlayerChoiceContext context, Player player, GeneralTowerKind kind, CardModel? source)
    {
        var before = Get(player, kind)?.Level ?? 0;
        await Build(context, player, kind, source);
        var after = Get(player, kind)?.Level ?? 0;
        if (after > before) GeneralBasicTowerAudio.PlayBuild(player, kind);
    }
    public static async Task Build(PlayerChoiceContext context, Player player, GeneralTowerKind kind, CardModel? source)
    {
        var previousLevel = Get(player, kind)?.Level ?? 0;
        if (!player.Creature.IsAlive || player.Creature.CombatState is null
            || previousLevel >= MaxLevel(player, kind)) return;
        switch (kind)
        {
            case GeneralTowerKind.Archers:
                await PowerCmd.Apply<GeneralArcherTowerPower>(context, player.Creature, 1, player.Creature, source); break;
            case GeneralTowerKind.Barracks:
                await PowerCmd.Apply<GeneralBarracksTowerPower>(context, player.Creature, 1, player.Creature, source);
                await GeneralSoldierCmd.SummonBarracks(context, player);
                await RecordAction(context, player, kind); break;
            case GeneralTowerKind.Mages:
                await PowerCmd.Apply<GeneralMageTowerPower>(context, player.Creature, 1, player.Creature, source); break;
            case GeneralTowerKind.Artillery:
                await PowerCmd.Apply<GeneralArtilleryTowerPower>(context, player.Creature, 1, player.Creature, source);
                await player.Creature.GetPower<GeneralArtilleryTowerPower>()!.Act(context); break;
        }
        if ((Get(player, kind)?.Level ?? 0) > previousLevel && player.GetRelic<GeneralSunGem>() is { } gem)
            await gem.AfterTowerBuilt();
    }
    public static async Task Act(PlayerChoiceContext context, Player player, GeneralTowerKind kind)
    {
        switch (Get(player, kind))
        {
            case GeneralArcherTowerPower arrow: await arrow.Act(context); break;
            case GeneralMageTowerPower mage: await mage.Act(context); break;
            case GeneralArtilleryTowerPower cannon: await cannon.Act(context); break;
            case GeneralBarracksTowerPower:
                if (player.Creature.IsAlive)
                { await GeneralSoldierCmd.SummonBarracks(context, player); await RecordAction(context, player, kind); }
                break;
        }
    }
    public static async Task RecordAction(PlayerChoiceContext context, Player player, GeneralTowerKind kind)
    {
        if (player.Creature.GetPower<GeneralUnitedFrontPower>() is { } united) await united.Record(context, kind);
    }
    public static Creature? RandomEnemy(Creature owner)
    {
        var targets = owner.CombatState?.HittableEnemies;
        return targets is null || targets.Count == 0 ? null
            : owner.CombatState!.RunState.Rng.CombatTargets.NextItem(targets);
    }
}

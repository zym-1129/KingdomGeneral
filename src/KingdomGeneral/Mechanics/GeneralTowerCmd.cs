using KingdomGeneral.Cards.Models;
using KingdomGeneral.Cards;
using KingdomGeneral.Localization;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

public enum GeneralTowerKind { Archers, Barracks, Mages, Artillery }

public static class GeneralTowerCmd
{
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
        return options.Where(option => (Get(player, option.Item1)?.Level ?? 0) < 3)
            .Select(option =>
            {
                var level = (Get(player, option.Item1)?.Level ?? 0) + 1;
                var card = (GeneralCard)option.Item2.ToMutable();
                card.Owner = player;
                var text = GeneralLocalization.Load("tower_choices", option.Item1.ToString()).ToDictionary(p => p.Item1, p => p.Item2);
                var damage = option.Item1 switch
                {
                    GeneralTowerKind.Archers => new[] { 1, 2, 4 }[level - 1],
                    GeneralTowerKind.Artillery => level * 3,
                    _ => new[] { 3, 5, 7 }[level - 1]
                };
                card.SetConstructionChoice(text["title"] + " " + new[] { "I", "II", "III" }[level - 1],
                    text["description"].Replace("{Damage}", damage.ToString())
                        .Replace("{Soldier}", new[] { "民兵（6生命／2攻击）", "步兵（8生命／3攻击）", "骑士（10生命／4攻击）" }[level - 1]));
                card.SetToFreeThisCombat();
                return (option.Item1, (CardModel)card);
            }).ToArray();
    }
    public static async Task Build(PlayerChoiceContext context, Player player, GeneralTowerKind kind, CardModel? source)
    {
        if (!player.Creature.IsAlive || player.Creature.CombatState is null
            || (Get(player, kind)?.Level ?? 0) >= 3) return;
        switch (kind)
        {
            case GeneralTowerKind.Archers:
                await PowerCmd.Apply<GeneralArcherTowerPower>(context, player.Creature, 1, player.Creature, source); break;
            case GeneralTowerKind.Barracks:
                await PowerCmd.Apply<GeneralBarracksTowerPower>(context, player.Creature, 1, player.Creature, source);
                await GeneralSoldierCmd.Summon(context, player, Get(player, kind)!.Level); break;
            case GeneralTowerKind.Mages:
                await PowerCmd.Apply<GeneralMageTowerPower>(context, player.Creature, 1, player.Creature, source); break;
            case GeneralTowerKind.Artillery:
                await PowerCmd.Apply<GeneralArtilleryTowerPower>(context, player.Creature, 1, player.Creature, source); break;
        }
    }
    public static Creature? RandomEnemy(Creature owner)
    {
        var targets = owner.CombatState?.HittableEnemies;
        return targets is null || targets.Count == 0 ? null
            : owner.CombatState!.RunState.Rng.CombatTargets.NextItem(targets);
    }
}

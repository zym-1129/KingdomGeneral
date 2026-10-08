using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

public static class GeneralHeroCmd
{
    public static IReadOnlyList<GeneralHeroPower> All(Player player) => player.Creature.Powers.OfType<GeneralHeroPower>().ToArray();
    public static GeneralHeroPower? Active(Player player) => All(player).FirstOrDefault();
    public static bool Has(Player player, GeneralHero hero) => All(player).Any(p => p.Hero == hero);
    public static GeneralHeroPower Prototype(GeneralHero hero) => hero switch
    {
        GeneralHero.Gerald => ModelDb.Power<GeneralGeraldPower>(),
        GeneralHero.GeraldBeyond => ModelDb.Power<GeneralGeraldBeyondPower>(),
        GeneralHero.Alleria => ModelDb.Power<GeneralAlleriaPower>(),
        GeneralHero.Alric => ModelDb.Power<GeneralAlricPower>(),
        GeneralHero.Eridan => ModelDb.Power<GeneralEridanPower>(),
        GeneralHero.Asra => ModelDb.Power<GeneralAsraPower>(),
        GeneralHero.Elora => ModelDb.Power<GeneralEloraPower>(),
        GeneralHero.Magnus => ModelDb.Power<GeneralMagnusPower>(),
        GeneralHero.Eiskalt => ModelDb.Power<GeneralEiskaltPower>(),
        GeneralHero.Bonehart => ModelDb.Power<GeneralBonehartPower>(),
        GeneralHero.Nyru => ModelDb.Power<GeneralNyruPower>(),
        GeneralHero.Veznan => ModelDb.Power<GeneralVeznanPower>(),
        GeneralHero.Dianyun => ModelDb.Power<GeneralDianyunPower>(),
        GeneralHero.TenShi => ModelDb.Power<GeneralTenShiPower>(),
        GeneralHero.Wilbur => ModelDb.Power<GeneralWilburPower>(),
        GeneralHero.Ashbite => ModelDb.Power<GeneralAshbitePower>(),
        GeneralHero.Nivus => ModelDb.Power<GeneralNivusPower>(),
        GeneralHero.Denas => ModelDb.Power<GeneralDenasPower>(),
        _ => throw new ArgumentOutOfRangeException(nameof(hero))
    };

    public static async Task Switch(PlayerChoiceContext context, Player player, GeneralHero hero, CardModel? source, CardPlay? entryPlay = null)
    {
        if (!player.Creature.IsAlive || player.Creature.CombatState is null) return;
        var active = All(player);
        if (active.Any(p => p.Hero == hero)) return;
        var previous = active.FirstOrDefault();
        var next = (GeneralHeroPower)Prototype(hero).ToMutable();
        next.Initialize(previous?.TurnLedger ?? new(), entryPlay);
        var capacity = player.Creature.HasPower<GeneralDualHeroPower>() ? 2 : 1;
        if (active.Count >= capacity && previous is not null) await PowerCmd.Remove(previous);
        await PowerCmd.Apply(context, next, player.Creature, 1, player.Creature, source);
    }
}

using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

public static class GeneralHeroCmd
{
    public static GeneralHeroPower? Active(Player player) => player.Creature.Powers.OfType<GeneralHeroPower>().SingleOrDefault();
    public static GeneralHeroPower Prototype(GeneralHero hero) => hero switch
    {
        GeneralHero.Gerald => ModelDb.Power<GeneralGeraldPower>(),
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
        var previous = Active(player);
        if (previous?.Hero == hero) return;
        var next = (GeneralHeroPower)Prototype(hero).ToMutable();
        next.Initialize(previous?.TurnLedger ?? new(), entryPlay);
        if (previous is not null) await PowerCmd.Remove(previous);
        await PowerCmd.Apply(context, next, player.Creature, 1, player.Creature, source);
    }
}

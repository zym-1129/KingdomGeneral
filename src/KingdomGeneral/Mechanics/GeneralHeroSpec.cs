namespace KingdomGeneral.Mechanics;

public enum GeneralHero { Gerald, Alleria, Alric, Eridan, Asra, Elora, Magnus, Eiskalt, Bonehart, Nyru, Veznan, Dianyun, TenShi, Wilbur, Ashbite, Nivus, Denas, GeraldBeyond }

// Immutable card numbers. Turn/residence state belongs to the active Power.
public sealed record GeneralHeroSpec(int Damage = 0, int UpDamage = 0, int Hits = 1,
    int Block = 0, int UpBlock = 0, int Draw = 0, int UpDraw = 0,
    int Poison = 0, int UpPoison = 0, int Weak = 0, int UpWeak = 0,
    int Burn = 0, int UpBurn = 0, int Heal = 0, int UpHeal = 0, int Strength = 0, int UpStrength = 0)
{
    public static GeneralHeroSpec For(GeneralHero hero) => hero switch
    {
        GeneralHero.Gerald => new(Block: 8, UpBlock: 10),
        GeneralHero.GeraldBeyond => new(Block: 12, UpBlock: 15),
        GeneralHero.Alleria => new(9, 12),
        GeneralHero.Alric => new(7, 7, Block: 7, UpBlock: 7),
        GeneralHero.Eridan => new(6, 8, Hits: 2),
        GeneralHero.Asra => new(10, 12, Poison: 3, UpPoison: 4),
        GeneralHero.Elora => new(Block: 7, UpBlock: 10, Weak: 1, UpWeak: 2),
        GeneralHero.Magnus => new(Draw: 2, UpDraw: 3),
        GeneralHero.Eiskalt => new(24, 24),
        GeneralHero.Bonehart => new(20, 28),
        GeneralHero.Nyru => new(Block: 10, UpBlock: 12, Draw: 1, UpDraw: 2),
        GeneralHero.Veznan => new(20, 28),
        GeneralHero.Dianyun => new(Block: 7, UpBlock: 10, Heal: 3, UpHeal: 4, Strength: 1, UpStrength: 2),
        GeneralHero.TenShi => new(8, 10, Burn: 4, UpBurn: 5),
        GeneralHero.Wilbur => new(3, 4, Hits: 4),
        GeneralHero.Ashbite => new(12, 16, Burn: 4, UpBurn: 6),
        GeneralHero.Nivus => new(Draw: 2, UpDraw: 3),
        GeneralHero.Denas => new(Block: 12, UpBlock: 16),
        _ => throw new ArgumentOutOfRangeException(nameof(hero))
    };
}

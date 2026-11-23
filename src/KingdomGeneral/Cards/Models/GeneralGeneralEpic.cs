using BaseLib.Abstracts;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
namespace KingdomGeneral.Cards.Models;

public sealed class GeneralGeneralEpic : GeneralCard, ITomeCard
{
    public GeneralGeneralEpic() : base("GENERAL_GENERAL_EPIC") { }
    public CharacterModel TomeCharacter => ModelDb.Character<General>();
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("HealPercent", 50)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<GeneralFatePower>(DynamicVars["HealPercent"].IntValue)];
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!Owner.Creature.IsAlive) return;
        GeneralHeroSkillAudio.PlayCast(this, play);
        if (Owner.Creature.HasPower<GeneralFateSpentPower>()) return;
        if (Owner.Creature.GetPower<GeneralFatePower>() is { } existing)
        {
            if (DynamicVars["HealPercent"].IntValue > existing.Amount)
                await PowerCmd.ModifyAmount(context, existing, DynamicVars["HealPercent"].IntValue - existing.Amount, Owner.Creature, this);
            return;
        }
        await PowerCmd.Apply<GeneralFatePower>(context, Owner.Creature, DynamicVars["HealPercent"].BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade()
    {
        base.OnUpgrade();
        DynamicVars["HealPercent"].UpgradeValueBy(20);
    }
}

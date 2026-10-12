using BaseLib.Abstracts;
using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace KingdomGeneral.Monsters;

public abstract class GeneralEventMonster : CustomMonsterModel, ILocalizationProvider
{
    protected abstract string LocalizationSection { get; }
    public string LocTable => "monsters";
    public List<(string, string)> Localization => GeneralLocalization.Load("monsters", LocalizationSection);
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Where(path => path != VisualsPath);
    public override float DeathAnimLengthOverride => GeneralEventMonsterAnimations.DeathDuration(this);
    public override bool HasDeathSfx => false;
    public override NCreatureVisuals CreateCustomVisuals() => GeneralEventMonsterAnimations.CreateVisuals(this);
    public override CreatureAnimator GenerateAnimator(MegaSprite controller) =>
        throw new InvalidOperationException("Event enemies use native raster SpriteFrames, not Spine.");
    protected async Task Attack(int damage, int hits = 1, string clip = "attack", IReadOnlyList<Creature>? visualTargets = null)
    {
        var animation = GeneralEventMonsterAnimations.Begin(Creature, clip);
        await animation.WaitForHit();
        if (this is GeneralOverseer && visualTargets is not null)
            await GeneralCombatEffects.PlayOverseer(Creature, visualTargets, clip);
        await DamageCmd.Attack(damage).FromMonster(this).WithHitCount(hits).Execute(null);
        await animation.Finish();
    }
}

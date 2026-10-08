using BaseLib.Abstracts;
using Godot;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace KingdomGeneral.Monsters;

public abstract class GeneralEventMonster : CustomMonsterModel, ILocalizationProvider
{
    protected abstract string LocalizationSection { get; }
    protected virtual float PlaceholderScale => 1f;
    protected virtual Color PlaceholderColor => Colors.White;
    public string LocTable => "monsters";
    public List<(string, string)> Localization => GeneralLocalization.Load("monsters", LocalizationSection);
    public override string CustomVisualPath => "res://scenes/creature_visuals/twig_slime_s.tscn";
    public override bool HasDeathSfx => false;
    public override NCreatureVisuals CreateCustomVisuals()
    {
        var visuals = ModelDb.Monster<TwigSlimeS>().CreateVisuals();
        visuals.Scale *= PlaceholderScale;
        visuals.Modulate = PlaceholderColor;
        return visuals;
    }
    public override CreatureAnimator GenerateAnimator(MegaSprite controller) =>
        ModelDb.Monster<TwigSlimeS>().GenerateAnimator(controller);
    protected Task Attack(int damage, int hits = 1) => DamageCmd.Attack(damage).FromMonster(this)
        .WithHitCount(hits).WithAttackerAnim("Attack", 0.15f).Execute(null);
}

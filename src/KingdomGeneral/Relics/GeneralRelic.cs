using BaseLib.Abstracts;
using BaseLib.Utils;
using KingdomGeneral.RelicPools;
using KingdomGeneral.Localization;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Relics;

[Pool(typeof(GeneralRelicPool))]
public abstract class GeneralRelic(string designId) : CustomRelicModel
{
    public string DesignId => designId;
    public override List<(string, string)> Localization => GeneralLocalization.Load("relics", designId);
    public override string PackedIconPath => GeneralItemArt.PathFor(DesignId, "small");
    protected override string PackedIconOutlinePath => GeneralItemArt.PathFor(DesignId, "outline");
    protected override string BigIconPath => GeneralItemArt.PathFor(DesignId, "large");
    protected bool InCombat => IsMutable && Owner is { } owner && owner.Creature.IsAlive
        && owner.Creature.CombatState is not null && owner.Relics.Contains(this);
}

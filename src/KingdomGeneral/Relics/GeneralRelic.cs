using BaseLib.Abstracts;
using BaseLib.Utils;
using KingdomGeneral.RelicPools;
using KingdomGeneral.Localization;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Relics;

[Pool(typeof(GeneralRelicPool))]
public abstract class GeneralRelic(string designId, string icon) : CustomRelicModel
{
    public string DesignId => designId;
    public override List<(string, string)> Localization => GeneralLocalization.Load("relics", designId);
    // Native temporary art includes the atlas icon, outline and large preview.
    protected override string IconBaseName => icon;
    protected bool InCombat => IsMutable && Owner is { } owner && owner.Creature.IsAlive
        && owner.Creature.CombatState is not null && owner.Relics.Contains(this);
}

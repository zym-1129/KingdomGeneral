using BaseLib.Abstracts;
using Godot;
using KingdomGeneral.Mechanics;

namespace KingdomGeneral.CardPools;

public sealed class GeneralCardPool : CustomCardPoolModel
{
    public override string Title => "general";
    public override string EnergyColorName => base.EnergyColorName;
    public override string BigEnergyIconPath => GeneralUIAssets.CostPath;
    public override string TextEnergyIconPath => GeneralUIAssets.InlinePath;
    public override bool IsColorless => false;
    public override Color ShaderColor => new("D4AF37");
    public override Color DeckEntryCardColor => ShaderColor;
    public override Color EnergyOutlineColor => new("806A20");
    public override bool SeenByDefault => true;
}

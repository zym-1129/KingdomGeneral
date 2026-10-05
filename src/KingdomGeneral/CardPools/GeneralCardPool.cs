using BaseLib.Abstracts;
using Godot;

namespace KingdomGeneral.CardPools;

public sealed class GeneralCardPool : CustomCardPoolModel
{
    public override string Title => "general";
    public override string EnergyColorName => "ironclad";
    public override bool IsColorless => false;
    public override Color ShaderColor => new("D4AF37");
    public override Color DeckEntryCardColor => ShaderColor;
    public override Color EnergyOutlineColor => new("806A20");
    public override bool SeenByDefault => true;
}

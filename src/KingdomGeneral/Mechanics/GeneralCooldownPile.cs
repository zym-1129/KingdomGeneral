using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace KingdomGeneral.Mechanics;

public sealed class GeneralCooldownPile : CustomPile
{
    public static readonly PileType Cooldown = CustomEnums.GenerateKey<PileType>("KingdomGeneral", "Cooldown");
    public GeneralCooldownPile() : base(Cooldown) { }
    public override bool CardShouldBeVisible(CardModel card) => false;
    public override Vector2 GetTargetPosition(CardModel model, Vector2 size) => Vector2.Zero;

    public static void Register()
    {
        if (!CustomPiles.IsCustomPile(Cooldown))
            CustomPiles.RegisterCustomPile(Cooldown, () => new GeneralCooldownPile());
    }

    public static GeneralCooldownPile? For(Player player) =>
        CustomPiles.GetCustomPile(player.PlayerCombatState, Cooldown) as GeneralCooldownPile;
}

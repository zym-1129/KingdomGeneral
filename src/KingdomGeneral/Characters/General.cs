using BaseLib.Abstracts;
using Godot;
using KingdomGeneral.Localization;
using KingdomGeneral.CardPools;
using KingdomGeneral.RelicPools;
using KingdomGeneral.Relics;
using KingdomGeneral.PotionPools;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace KingdomGeneral.Characters;

/// <summary>Playable General with dedicated pools, selection art and seven frame animations.</summary>
public sealed class General : PlaceholderCharacterModel
{
    // Keep the model identity separate from the character whose assets we reuse.
    public override string PlaceholderID => "kingdomgeneral-general";
    public override List<(string, string)> Localization => GeneralLocalization.Load();
    public override bool IsPlayable => true;
    public override CharacterGender Gender => CharacterGender.Masculine;
    public override Color NameColor => new("D4AF37");
    public override int StartingHp => 75;
    public override int StartingGold => 99;

    // Dedicated gameplay pools; native shared rewards remain available.
    public override CardPoolModel CardPool => ModelDb.CardPool<GeneralCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<GeneralRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<GeneralPotionPool>();
    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<GeneralStrike>(), ModelDb.Card<GeneralStrike>(),
        ModelDb.Card<GeneralStrike>(), ModelDb.Card<GeneralStrike>(),
        ModelDb.Card<GeneralDefend>(), ModelDb.Card<GeneralDefend>(),
        ModelDb.Card<GeneralDefend>(), ModelDb.Card<GeneralDefend>(),
        ModelDb.Card<GeneralEstablishLine>(), ModelDb.Card<GeneralGerald>()
    ];
    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<GeneralElynieTear>()];
    public override NCreatureVisuals CreateCustomVisuals() => GeneralCharacterAnimations.CreateVisuals();
    public override float AttackAnimDelay => 0.30f;
    public override float CastAnimDelay => 0.25f;
    public override float DeathAnimTime => 1.20f;
    public override Control CustomIcon => GeneralUIAssets.CreateSmallIcon();
    public override CustomEnergyCounter? CustomEnergyCounter => new CustomEnergyCounter(
        layer => layer == 1 ? GeneralUIAssets.CounterPath : GeneralUIAssets.BlankPath,
        new Color("806A20"), new Color("448CFF"));

    public override Color EnergyLabelOutlineColor => new("806A20");
    public override Color DialogueColor => new("806A20");
    public override VfxColor SpeechBubbleColor => VfxColor.Orange;
    public override Color MapDrawingColor => NameColor;
    public override Color RemoteTargetingLineColor => NameColor;
    public override Color RemoteTargetingLineOutline => EnergyLabelOutlineColor;

    // Explicit paths avoid deriving nonexistent resources from the unique General ID.
    // Valid native preload/failure fallback; BaseLib uses CreateCustomVisuals for the actual body.
    public override string CustomVisualPath => "res://scenes/creature_visuals/ironclad.tscn";
    public override string CustomTrailPath => "res://scenes/vfx/card_trail_ironclad.tscn";
    public override string CustomMapMarkerPath => "res://images/packed/map/icons/map_marker_ironclad.png";
    public override string CustomIconPath => "res://scenes/ui/character_icons/ironclad_icon.tscn";
    public override string CustomIconTexturePath => GeneralUIAssets.SmallPath;
    public override string CustomIconOutlineTexturePath => GeneralUIAssets.SmallOutlinePath;
    public override string CustomEnergyCounterPath => "res://scenes/combat/energy_counters/ironclad_energy_counter.tscn";
    public override string CustomRestSiteAnimPath => "res://scenes/rest_site/characters/ironclad_rest_site.tscn";
    public override string CustomMerchantAnimPath => "res://scenes/merchant/characters/ironclad_merchant.tscn";
    public override string CustomArmPointingTexturePath => "res://images/ui/hands/multiplayer_hand_ironclad_point.png";
    public override string CustomArmRockTexturePath => "res://images/ui/hands/multiplayer_hand_ironclad_rock.png";
    public override string CustomArmPaperTexturePath => "res://images/ui/hands/multiplayer_hand_ironclad_paper.png";
    public override string CustomArmScissorsTexturePath => "res://images/ui/hands/multiplayer_hand_ironclad_scissors.png";
    // Keep a valid native preload/failure fallback. GeneralSelectionPoster replaces the instantiated
    // background after native selection (including random selection and multiplayer loading).
    public override string CustomCharacterSelectBg => "res://scenes/screens/char_select/char_select_bg_ironclad.tscn";
    public override string CustomCharacterSelectTransitionPath => "res://materials/transitions/ironclad_transition_mat.tres";
    public override string CustomCharacterSelectIconPath => "res://images/packed/character_select/char_select_ironclad.png";
    public override string CustomCharacterSelectLockedIconPath => "res://images/packed/character_select/char_select_ironclad_locked.png";

    public override string CharacterSelectSfx => "event:/sfx/characters/ironclad/ironclad_select";
    public override string CharacterTransitionSfx => "event:/sfx/ui/wipe_ironclad";
    public override string CustomAttackSfx => "event:/sfx/characters/ironclad/ironclad_attack";
    public override string CustomCastSfx => "event:/sfx/characters/ironclad/ironclad_cast";
    public override string CustomDeathSfx => "event:/sfx/characters/ironclad/ironclad_die";
}

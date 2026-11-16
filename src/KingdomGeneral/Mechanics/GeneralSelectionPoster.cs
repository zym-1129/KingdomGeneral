using System.Reflection;
using Godot;
using HarmonyLib;
using KingdomGeneral.Characters;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;

namespace KingdomGeneral.Mechanics;

/// <summary>Approved static character-select art; native selection and lobby logic stay in charge.</summary>
public static class GeneralSelectionPoster
{
    public const string ResourceName = "KingdomGeneral.Assets.CharacterArt.GeneralSelectionPoster.png";
    private static Texture2D? _texture; // Immutable presentation asset only.

    public static byte[] ImageBytes()
    {
        using var stream = typeof(GeneralSelectionPoster).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException("Missing General selection poster.");
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static Texture2D Texture()
    {
        if (_texture is not null) return _texture;
        using var image = new Image();
        var error = image.LoadPngFromBuffer(ImageBytes());
        if (error != Error.Ok) throw new InvalidOperationException($"Invalid General selection poster: {error}");
        return _texture = ImageTexture.CreateFromImage(image);
    }

    private static void ReplaceBackground(Control container, string entry, bool requireNamed = true)
    {
        // Native code creates and names this last child for the character actually selected.
        // Check it even in the load screen, so other characters and locked/random entries are untouched.
        if (container.GetChildren().LastOrDefault() is not Control previous
            || requireNamed && previous.Name != entry + "_bg" || previous.HasMeta("GeneralSelectionPoster")) return;
        try
        {
            var texture = Texture(); // Decode before touching the existing fallback.
            var poster = new TextureRect
            {
                Name = entry + "_bg",
                Texture = texture,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            poster.SetMeta("GeneralSelectionPoster", true);
            var index = previous.GetIndex();
            container.RemoveChildSafely(previous);
            previous.QueueFreeSafely();
            container.AddChildSafely(poster);
            container.MoveChild(poster, index);
            poster.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        catch (Exception error)
        {
            GD.PushWarning("[KingdomGeneral] Selection poster: " + error.Message);
        }
    }

    public static void Register()
    {
        var harmony = new Harmony("KingdomGeneral.SelectionPoster");
        harmony.CreateClassProcessor(typeof(SelectionChanged)).Patch();
        harmony.CreateClassProcessor(typeof(RandomSelectionChanged)).Patch();
        harmony.CreateClassProcessor(typeof(MultiplayerLoaded)).Patch();
        harmony.CreateClassProcessor(typeof(BlitzSelectionChanged)).Patch();
        harmony.CreateClassProcessor(typeof(BlitzRandomSelectionChanged)).Patch();
        harmony.CreateClassProcessor(typeof(DreadSelectionChanged)).Patch();
    }

    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
    private static class SelectionChanged
    {
        private static void Postfix(NCharacterSelectButton charSelectButton, Control ____bgContainer)
        {
            if (charSelectButton.Character is General character) ReplaceBackground(____bgContainer, character.Id.Entry);
        }
    }

    [HarmonyPatch(typeof(NCharacterSelectScreen), "DoRandomCharacterChange")]
    private static class RandomSelectionChanged
    {
        // The native async method adds its unnamed background before its first
        // wait. Resolve the actual randomized player, not the random button.
        private static void Postfix(Player player, Control ____bgContainer)
        {
            if (player.Character is General character) ReplaceBackground(____bgContainer, character.Id.Entry, requireNamed: false);
        }
    }

    [HarmonyPatch(typeof(NMultiplayerLoadGameScreen), "AfterMultiplayerStarted")]
    private static class MultiplayerLoaded
    {
        private static void Postfix(Control ____bgContainer) =>
            ReplaceBackground(____bgContainer, ModelDb.Character<General>().Id.Entry);
    }

    [HarmonyPatch(typeof(NBlitzScreen), nameof(NBlitzScreen.SelectCharacter))]
    private static class BlitzSelectionChanged
    {
        private static void Postfix(NCharacterSelectButton charSelectButton, Control ____bgContainer)
        {
            if (charSelectButton.Character is General character) ReplaceBackground(____bgContainer, character.Id.Entry);
        }
    }

    [HarmonyPatch(typeof(NBlitzScreen), "DoRandomCharacterChange")]
    private static class BlitzRandomSelectionChanged
    {
        private static void Postfix(Player player, Control ____bgContainer)
        {
            if (player.Character is General character) ReplaceBackground(____bgContainer, character.Id.Entry, requireNamed: false);
        }
    }

    [HarmonyPatch(typeof(NDreadScreen), "SetSelectedCharacterVisuals")]
    private static class DreadSelectionChanged
    {
        private static void Postfix(CharacterModel characterModel, Control ____bgContainer,
            CharacterModel? ____rotatingDisplayCharacterOverride, CharacterModel? ____rotatingCharacter)
        {
            // Match the native rotation's display priority, including its intermediate animation.
            // Dread does not name its background child; retain the parent shader and name banner.
            var displayed = characterModel is RotatingCharacter
                ? ____rotatingDisplayCharacterOverride ?? ____rotatingCharacter ?? characterModel
                : characterModel;
            if (displayed is General character) ReplaceBackground(____bgContainer, character.Id.Entry, requireNamed: false);
        }
    }
}

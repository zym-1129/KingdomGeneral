using System.Runtime.CompilerServices;
using System.Text.Json;
using BaseLib.Audio;
using Godot;
using KingdomGeneral.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

public static class GeneralHeroSkillAudio
{
    private const string ResourcePrefix = "KingdomGeneral.Assets.HeroSkillAudio.";
    private static readonly Dictionary<string, HeroSkillSound> Sounds = [];
    private static readonly Dictionary<string, Clip[][]> Voices = LoadVoices();
    // Only cosmetic positions; native per-player combat lifetime and no gameplay RNG.
    private static readonly ConditionalWeakTable<PlayerCombatState, VoiceProgress> Progress = new();
    private sealed class VoiceProgress { public Dictionary<string, int> Next { get; } = []; }
    private sealed record Clip(string File, float Volume);

    private sealed record HeroSkillSound(string AssetFile) : ModSound("kingdomgeneral_hero_skill_" + AssetFile)
    {
        private AudioStream? _stream;
        public override AudioStream? GetOrLoadStream()
        {
            if (_stream is not null) return _stream;
            using var source = typeof(GeneralHeroSkillAudio).Assembly.GetManifestResourceStream(ResourcePrefix + AssetFile)
                ?? throw new InvalidOperationException("Missing hero skill audio: " + AssetFile);
            using var bytes = new MemoryStream();
            source.CopyTo(bytes);
            var stream = AudioStreamOggVorbis.LoadFromBuffer(bytes.ToArray());
            if (stream is not null) stream.Loop = false;
            _stream = stream;
            return _stream;
        }
    }

    public static int VariantCount(string cardId) => Voices[cardId].Length;
    public static string ResourceName(string cardId, int variant, int layer = 0) => ResourcePrefix + Voices[cardId][variant][layer].File;
    public static float Volume(string cardId, int variant, int layer = 0) => Voices[cardId][variant][layer].Volume;

    public static void PlayCast(GeneralCard card, CardPlay play)
    {
        if (!play.IsFirstInSeries || card.Owner.PlayerCombatState is not { } combat
            || !card.Owner.Creature.IsAlive || card.CombatState is null
            || CombatManager.Instance.IsEnding || !Voices.TryGetValue(card.DesignId, out var variants)) return;
        var next = Progress.GetOrCreateValue(combat).Next;
        var index = next.GetValueOrDefault(card.DesignId);
        next[card.DesignId] = (index + 1) % variants.Length;
        foreach (var clip in variants[index]) PlayClip(clip);
    }

    private static void PlayClip(Clip clip)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || CombatManager.Instance.IsEnding) return;
        try
        {
            if (!Sounds.TryGetValue(clip.File, out var sound)) Sounds.Add(clip.File, sound = new HeroSkillSound(clip.File));
            ModAudio.PlaySound(sound, volumeMult: clip.Volume);
        }
        catch (Exception error)
        {
            // Presentation failure must never interrupt damage, summons or cooldown.
            GD.PushWarning($"[KingdomGeneral] Hero skill audio {clip.File}: {error.Message}");
        }
    }

    private static Dictionary<string, Clip[][]> LoadVoices()
    {
        using var source = typeof(GeneralHeroSkillAudio).Assembly.GetManifestResourceStream(ResourcePrefix + "sources.json")
            ?? throw new InvalidOperationException("Missing hero skill audio manifest.");
        using var document = JsonDocument.Parse(source);
        return document.RootElement.EnumerateArray().ToDictionary(
            entry => entry.GetProperty("card_id").GetString()!,
            entry => entry.GetProperty("variants").EnumerateArray().Select(variant => variant.EnumerateArray()
                .Select(clip => new Clip(clip.GetProperty("resource_file").GetString()!, clip.GetProperty("volume").GetSingle())).ToArray()).ToArray());
    }
}

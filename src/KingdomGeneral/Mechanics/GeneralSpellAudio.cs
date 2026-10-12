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

public static class GeneralSpellAudio
{
    private const string ResourcePrefix = "KingdomGeneral.Assets.SpellAudio.";
    private static readonly Dictionary<string, SpellSound> Sounds = [];
    private static readonly Dictionary<string, Clip[]> Voices = LoadVoices();
    // Only cosmetic positions; native per-player combat lifetime and no gameplay RNG.
    private static readonly ConditionalWeakTable<PlayerCombatState, VoiceProgress> Progress = new();
    private sealed class VoiceProgress { public Dictionary<string, int> Next { get; } = []; }
    private sealed record Clip(string File, float Volume);

    private sealed record SpellSound(string AssetFile) : ModSound("kingdomgeneral_spell_" + AssetFile)
    {
        private AudioStream? _stream;
        public override AudioStream? GetOrLoadStream()
        {
            if (_stream is not null) return _stream;
            using var source = typeof(GeneralSpellAudio).Assembly.GetManifestResourceStream(ResourcePrefix + AssetFile)
                ?? throw new InvalidOperationException("Missing spell audio: " + AssetFile);
            using var bytes = new MemoryStream();
            source.CopyTo(bytes);
            if (AssetFile.EndsWith(".wav", StringComparison.Ordinal))
            {
                var stream = AudioStreamWav.LoadFromBuffer(bytes.ToArray());
                if (stream is not null) stream.LoopMode = AudioStreamWav.LoopModeEnum.Disabled;
                _stream = stream;
            }
            else
            {
                var stream = AudioStreamOggVorbis.LoadFromBuffer(bytes.ToArray());
                if (stream is not null) stream.Loop = false;
                _stream = stream;
            }
            return _stream;
        }
    }

    public static int VariantCount(string cardId) => Voices[cardId].Length;
    public static string ResourceName(string cardId, int variant) => ResourcePrefix + Voices[cardId][variant].File;
    public static float Volume(string cardId, int variant) => Voices[cardId][variant].Volume;

    public static void PlayCast(GeneralCard card, CardPlay play)
    {
        if (!play.IsFirstInSeries || card.Owner.PlayerCombatState is not { } combat
            || !card.Owner.Creature.IsAlive || card.CombatState is null
            || CombatManager.Instance.IsEnding || !Voices.TryGetValue(card.DesignId, out var variants)) return;
        var next = Progress.GetOrCreateValue(combat).Next;
        var index = next.GetValueOrDefault(card.DesignId);
        next[card.DesignId] = (index + 1) % variants.Length;
        PlayClip(variants[index]);
    }

    private static void PlayClip(Clip clip)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || CombatManager.Instance.IsEnding) return;
        try
        {
            if (!Sounds.TryGetValue(clip.File, out var sound)) Sounds.Add(clip.File, sound = new SpellSound(clip.File));
            ModAudio.PlaySound(sound, volumeMult: clip.Volume);
        }
        catch (Exception error)
        {
            // Presentation failure must never interrupt damage, summons or cooldown.
            GD.PushWarning($"[KingdomGeneral] Spell audio {clip.File}: {error.Message}");
        }
    }

    private static Dictionary<string, Clip[]> LoadVoices()
    {
        using var source = typeof(GeneralSpellAudio).Assembly.GetManifestResourceStream(ResourcePrefix + "sources.json")
            ?? throw new InvalidOperationException("Missing spell audio manifest.");
        using var document = JsonDocument.Parse(source);
        return document.RootElement.EnumerateArray().ToDictionary(
            entry => entry.GetProperty("card_id").GetString()!,
            entry => entry.GetProperty("variants").EnumerateArray().Select(variant =>
            {
                var clip = variant.EnumerateArray().Single();
                return new Clip(clip.GetProperty("resource_file").GetString()!, clip.GetProperty("volume").GetSingle());
            }).ToArray());
    }
}

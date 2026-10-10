using System.Text.Json;
using System.Runtime.CompilerServices;
using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Entities.Players;

namespace KingdomGeneral.Mechanics;

public static class GeneralHeroAudio
{
    private static readonly Dictionary<string, HeroSound> Sounds = [];
    private static readonly Dictionary<GeneralHero, VoiceSet> Voices = LoadVoices();
    // Cosmetic progress is weakly attached to the native per-player combat lifetime.
    // No gameplay state, RNG, save fields or references back to the player are retained.
    private static readonly ConditionalWeakTable<PlayerCombatState, VoiceProgress> Progress = new();
    private sealed class VoiceProgress { public Dictionary<GeneralHero, int> Next { get; } = []; }
    private sealed record Clip(string File, float Volume);
    private sealed record VoiceSet(Clip Selection, Clip[] Taunts);

    // File is inherited from ModSound and contains the namespaced playback ID.
    // Keep the embedded asset filename separate from that identifier.
    private sealed record HeroSound(string AssetFile) : ModSound("kingdomgeneral_hero_" + AssetFile)
    {
        private AudioStreamOggVorbis? _stream;
        public override AudioStream? GetOrLoadStream()
        {
            if (_stream is not null) return _stream;
            using var source = typeof(GeneralHeroAudio).Assembly.GetManifestResourceStream(ResourcePrefix + AssetFile)
                ?? throw new InvalidOperationException("Missing hero audio: " + AssetFile);
            using var bytes = new MemoryStream();
            source.CopyTo(bytes);
            _stream = AudioStreamOggVorbis.LoadFromBuffer(bytes.ToArray());
            if (_stream is not null) _stream.Loop = false;
            return _stream;
        }
    }

    private const string ResourcePrefix = "KingdomGeneral.Assets.HeroSelectionAudio.";
    private static VoiceSet Voice(GeneralHero hero) => Voices[GeneralHeroPortraits.PortraitSource(hero)];
    public static string ResourceName(GeneralHero hero) => ResourcePrefix + Voice(hero).Selection.File;
    public static int TauntCount(GeneralHero hero) => Voice(hero).Taunts.Length;
    public static string TauntResourceName(GeneralHero hero, int index) => ResourcePrefix + Voice(hero).Taunts[index].File;
    public static float Volume(GeneralHero hero, int index = -1) =>
        (index < 0 ? Voice(hero).Selection : Voice(hero).Taunts[index]).Volume;

    public static void PlayTaunt(Player player, GeneralHero hero)
    {
        if (player.PlayerCombatState is not { } combat || !player.Creature.IsAlive
            || player.Creature.CombatState is null || CombatManager.Instance.IsEnding) return;
        var next = Progress.GetOrCreateValue(combat).Next;
        var index = next.GetValueOrDefault(hero);
        next[hero] = (index + 1) % TauntCount(hero);
        Play(hero, index);
    }

    // index=-1 is the acquisition line; selection never advances the taunt group.
    public static void Play(GeneralHero hero, int index = -1)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || CombatManager.Instance.IsEnding) return;
        try
        {
            var clip = index < 0 ? Voice(hero).Selection : Voice(hero).Taunts[index];
            if (!Sounds.TryGetValue(clip.File, out var sound)) Sounds.Add(clip.File, sound = new HeroSound(clip.File));
            // BaseLib owns the SFX bus, player lifetime, volume settings and cleanup.
            ModAudio.PlaySound(sound, volumeMult: clip.Volume);
        }
        catch (Exception error)
        {
            // A cosmetic audio failure must not interrupt card resolution.
            GD.PushWarning($"[KingdomGeneral] Hero audio {hero}: {error.Message}");
        }
    }

    private static Dictionary<GeneralHero, VoiceSet> LoadVoices()
    {
        using var source = typeof(GeneralHeroAudio).Assembly.GetManifestResourceStream(
            "KingdomGeneral.Assets.HeroSelectionAudio.sources.json")
            ?? throw new InvalidOperationException("Missing hero selection audio manifest.");
        using var document = JsonDocument.Parse(source);
        return document.RootElement.EnumerateArray().ToDictionary(
            entry => Enum.Parse<GeneralHero>(entry.GetProperty("hero").GetString()!),
            entry => new VoiceSet(ReadClip(entry), entry.GetProperty("taunts").EnumerateArray().Select(ReadClip).ToArray()));
    }

    private static Clip ReadClip(JsonElement entry) =>
        new(entry.GetProperty("resource_file").GetString()!, entry.GetProperty("volume").GetSingle());
}

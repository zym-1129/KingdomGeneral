using System.Runtime.CompilerServices;
using System.Text.Json;
using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

public static class GeneralBasicTowerAudio
{
    private const string ResourcePrefix = "KingdomGeneral.Assets.BasicTowerAudio.";
    private static readonly Dictionary<string, BasicTowerSound> Sounds = [];
    private static readonly Dictionary<GeneralTowerKind, Clip[][]> Voices = LoadVoices();
    // Cosmetic sequence positions follow the player's native combat lifetime.
    private static readonly ConditionalWeakTable<PlayerCombatState, VoiceProgress> Progress = new();
    private sealed class VoiceProgress { public Dictionary<GeneralTowerKind, int> Next { get; } = []; }
    private sealed record Clip(string File, float Volume);

    // ModSound.File is a playback ID; AssetFile must remain an independent name.
    private sealed record BasicTowerSound(string AssetFile) : ModSound("kingdomgeneral_basic_tower_" + AssetFile)
    {
        private AudioStreamOggVorbis? _stream;
        public override AudioStream? GetOrLoadStream()
        {
            if (_stream is not null) return _stream;
            using var source = typeof(GeneralBasicTowerAudio).Assembly.GetManifestResourceStream(ResourcePrefix + AssetFile)
                ?? throw new InvalidOperationException("Missing tower audio: " + AssetFile);
            using var bytes = new MemoryStream();
            source.CopyTo(bytes);
            _stream = AudioStreamOggVorbis.LoadFromBuffer(bytes.ToArray());
            if (_stream is not null) _stream.Loop = false;
            return _stream;
        }
    }

    public static int VariantCount(GeneralTowerKind branch) => Voices[branch].Length;
    public static string ResourceName(GeneralTowerKind branch, int variant, int layer) => ResourcePrefix + Voices[branch][variant][layer].File;
    public static float Volume(GeneralTowerKind branch, int variant, int layer) => Voices[branch][variant][layer].Volume;

    public static void PlayBuild(Player player, GeneralTowerKind branch)
    {
        if (player.PlayerCombatState is not { } combat || !player.Creature.IsAlive
            || player.Creature.CombatState is null || CombatManager.Instance.IsEnding
            || !Voices.TryGetValue(branch, out var variants)) return;
        var next = Progress.GetOrCreateValue(combat).Next;
        var index = next.GetValueOrDefault(branch);
        next[branch] = (index + 1) % variants.Length;
        // KR1 I-III inherit the same tower insert event; confirmed choices share this sequence.
        foreach (var clip in variants[index]) PlayClip(clip);
    }

    private static void PlayClip(Clip clip)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || CombatManager.Instance.IsEnding) return;
        try
        {
            if (!Sounds.TryGetValue(clip.File, out var sound)) Sounds.Add(clip.File, sound = new BasicTowerSound(clip.File));
            ModAudio.PlaySound(sound, volumeMult: clip.Volume);
        }
        catch (Exception error)
        {
            // A cosmetic failure must not interrupt tower construction.
            GD.PushWarning($"[KingdomGeneral] Basic tower audio {clip.File}: {error.Message}");
        }
    }

    private static Dictionary<GeneralTowerKind, Clip[][]> LoadVoices()
    {
        using var source = typeof(GeneralBasicTowerAudio).Assembly.GetManifestResourceStream(ResourcePrefix + "sources.json")
            ?? throw new InvalidOperationException("Missing basic tower build audio manifest.");
        using var document = JsonDocument.Parse(source);
        return document.RootElement.EnumerateArray().ToDictionary(
            entry => Enum.Parse<GeneralTowerKind>(entry.GetProperty("kind").GetString()!),
            entry => entry.GetProperty("variants").EnumerateArray().Select(variant => variant.EnumerateArray()
                .Select(clip => new Clip(clip.GetProperty("resource_file").GetString()!, clip.GetProperty("volume").GetSingle())).ToArray()).ToArray());
    }
}

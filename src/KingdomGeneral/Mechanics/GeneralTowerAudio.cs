using System.Runtime.CompilerServices;
using System.Text.Json;
using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

public static class GeneralTowerAudio
{
    private const string ResourcePrefix = "KingdomGeneral.Assets.TowerBuildAudio.";
    private static readonly Dictionary<string, TowerSound> Sounds = [];
    private static readonly Dictionary<GeneralTowerBranch, Clip[][]> Voices = LoadVoices();
    // Cosmetic sequence positions follow the player's native combat lifetime.
    private static readonly ConditionalWeakTable<PlayerCombatState, VoiceProgress> Progress = new();
    private sealed class VoiceProgress { public Dictionary<GeneralTowerBranch, int> Next { get; } = []; }
    private sealed record Clip(string File, float Volume);

    // ModSound.File is a playback ID; AssetFile must remain an independent name.
    private sealed record TowerSound(string AssetFile) : ModSound("kingdomgeneral_tower_" + AssetFile)
    {
        private AudioStreamOggVorbis? _stream;
        public override AudioStream? GetOrLoadStream()
        {
            if (_stream is not null) return _stream;
            using var source = typeof(GeneralTowerAudio).Assembly.GetManifestResourceStream(ResourcePrefix + AssetFile)
                ?? throw new InvalidOperationException("Missing tower audio: " + AssetFile);
            using var bytes = new MemoryStream();
            source.CopyTo(bytes);
            _stream = AudioStreamOggVorbis.LoadFromBuffer(bytes.ToArray());
            if (_stream is not null) _stream.Loop = false;
            return _stream;
        }
    }

    public static int VariantCount(GeneralTowerBranch branch) => Voices[branch].Length;
    public static string ResourceName(GeneralTowerBranch branch, int variant, int layer) => ResourcePrefix + Voices[branch][variant][layer].File;
    public static float Volume(GeneralTowerBranch branch, int variant, int layer) => Voices[branch][variant][layer].Volume;

    public static void PlayBuild(Player player, GeneralTowerBranch branch)
    {
        if (player.PlayerCombatState is not { } combat || !player.Creature.IsAlive
            || player.Creature.CombatState is null || CombatManager.Instance.IsEnding
            || !Voices.TryGetValue(branch, out var variants)) return;
        var next = Progress.GetOrCreateValue(combat).Next;
        var index = next.GetValueOrDefault(branch);
        next[branch] = (index + 1) % variants.Length;
        // T200's original insert event contains Ready and Spawn concurrently.
        foreach (var clip in variants[index]) PlayClip(clip);
    }

    private static void PlayClip(Clip clip)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || CombatManager.Instance.IsEnding) return;
        try
        {
            if (!Sounds.TryGetValue(clip.File, out var sound)) Sounds.Add(clip.File, sound = new TowerSound(clip.File));
            ModAudio.PlaySound(sound, volumeMult: clip.Volume);
        }
        catch (Exception error)
        {
            // A cosmetic failure must not interrupt tower construction.
            GD.PushWarning($"[KingdomGeneral] Tower audio {clip.File}: {error.Message}");
        }
    }

    private static Dictionary<GeneralTowerBranch, Clip[][]> LoadVoices()
    {
        using var source = typeof(GeneralTowerAudio).Assembly.GetManifestResourceStream(ResourcePrefix + "sources.json")
            ?? throw new InvalidOperationException("Missing tower build audio manifest.");
        using var document = JsonDocument.Parse(source);
        return document.RootElement.EnumerateArray().ToDictionary(
            entry => Enum.Parse<GeneralTowerBranch>(entry.GetProperty("branch").GetString()!),
            entry => entry.GetProperty("variants").EnumerateArray().Select(variant => variant.EnumerateArray()
                .Select(clip => new Clip(clip.GetProperty("resource_file").GetString()!, clip.GetProperty("volume").GetSingle())).ToArray()).ToArray());
    }
}

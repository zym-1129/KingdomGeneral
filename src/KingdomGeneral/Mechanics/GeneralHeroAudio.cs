using System.Text.Json;
using BaseLib.Audio;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

public static class GeneralHeroAudio
{
    // Asset caches only; sequence identity is supplied by the native CardPlay.
    private static readonly Dictionary<GeneralHero, SelectionSound> Sounds = [];
    private static readonly Dictionary<GeneralHero, float> Volumes = LoadVolumes();

    private sealed record SelectionSound(GeneralHero Hero) : ModSound("kingdomgeneral_hero_" + Hero)
    {
        private AudioStreamOggVorbis? _stream;
        public override AudioStream? GetOrLoadStream()
        {
            if (_stream is not null) return _stream;
            using var source = typeof(GeneralHeroAudio).Assembly.GetManifestResourceStream(ResourceName(Hero))
                ?? throw new InvalidOperationException("Missing hero selection audio: " + Hero);
            using var bytes = new MemoryStream();
            source.CopyTo(bytes);
            _stream = AudioStreamOggVorbis.LoadFromBuffer(bytes.ToArray());
            if (_stream is not null) _stream.Loop = false;
            return _stream;
        }
    }

    public static string ResourceName(GeneralHero hero) =>
        $"KingdomGeneral.Assets.HeroSelectionAudio.{GeneralHeroPortraits.PortraitSource(hero)}.ogg";

    public static void Play(GeneralHero hero)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || CombatManager.Instance.IsEnding) return;
        try
        {
            var source = GeneralHeroPortraits.PortraitSource(hero);
            if (!Sounds.TryGetValue(source, out var sound)) Sounds.Add(source, sound = new SelectionSound(source));
            // BaseLib owns the SFX bus, player lifetime, volume settings and cleanup.
            ModAudio.PlaySound(sound, volumeMult: Volumes[source]);
        }
        catch (Exception error)
        {
            // A cosmetic audio failure must not interrupt card resolution.
            GD.PushWarning($"[KingdomGeneral] Hero audio {hero}: {error.Message}");
        }
    }

    private static Dictionary<GeneralHero, float> LoadVolumes()
    {
        using var source = typeof(GeneralHeroAudio).Assembly.GetManifestResourceStream(
            "KingdomGeneral.Assets.HeroSelectionAudio.sources.json")
            ?? throw new InvalidOperationException("Missing hero selection audio manifest.");
        using var document = JsonDocument.Parse(source);
        return document.RootElement.EnumerateArray().ToDictionary(
            entry => Enum.Parse<GeneralHero>(entry.GetProperty("hero").GetString()!),
            entry => entry.GetProperty("volume").GetSingle());
    }
}

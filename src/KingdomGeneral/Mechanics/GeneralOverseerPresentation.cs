using System.Runtime.CompilerServices;
using BaseLib.Audio;
using Godot;
using HarmonyLib;
using KingdomGeneral.Encounters;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

public static class GeneralOverseerPresentation
{
    public const string MusicId = "kingdomgeneral_overseer_stage16";
    public const string MusicFile = "kr5_bgmusic_t3_boss2_v1.ogg";
    public const float MusicGain = 0.4f;
    private const string ResourcePrefix = "KingdomGeneral.Assets.OverseerMusic.";
    // Logical slots and enemy turn order remain unchanged; only their markers move.
    public static Vector2 SlotPosition(string slot) => slot switch
    {
        "first" => new Vector2(1400, 720),
        "second" => new Vector2(1040, 760),
        "third" => new Vector2(1770, 760),
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    public static byte[] MusicBytes()
    {
        using var source = typeof(GeneralOverseerPresentation).Assembly.GetManifestResourceStream(ResourcePrefix + MusicFile)
            ?? throw new InvalidOperationException("Missing Overseer music.");
        using var buffer = new MemoryStream(); source.CopyTo(buffer); return buffer.ToArray();
    }

    private sealed record OverseerSound() : ModSound(MusicId, ModAudio.SoundType.Music)
    {
        private AudioStreamOggVorbis? _stream;
        public override AudioStream? GetOrLoadStream()
        {
            if (_stream is not null) return _stream;
            var stream = AudioStreamOggVorbis.LoadFromBuffer(MusicBytes());
            if (stream is not null) { stream.Loop = true; stream.LoopOffset = 0; }
            return _stream = stream;
        }
    }

    private sealed record Session(AudioStreamPlayer Player);
    private static readonly ConditionalWeakTable<NRunMusicController, Session> Sessions = new();
    private static readonly Lazy<OverseerSound> Sound = new(() => new OverseerSound());

    private static void Start(NRunMusicController controller)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || NCombatRoom.Instance is not { } room
            || Sessions.TryGetValue(controller, out _)) return;
        try
        {
            var player = ModAudio.PlaySound(Sound.Value, volumeMult: MusicGain, targetNode: room);
            if (player is null) return; // Keep native music if audio could not start.
            var session = new Session(player); Sessions.Add(controller, session);
            controller.GetNode<Node>("Proxy").Call("stop_music");
            room.TreeExiting += () =>
            {
                if (Sessions.TryGetValue(controller, out var current) && current == session
                    && GodotObject.IsInstanceValid(controller) && controller.IsInsideTree())
                    controller.StopCustomMusic();
            };
        }
        catch (Exception error)
        {
            Stop(controller);
            controller.StopCustomMusic();
            GD.PushWarning("[KingdomGeneral] Overseer music: " + error.Message);
        }
    }

    private static void Stop(NRunMusicController controller)
    {
        if (!Sessions.TryGetValue(controller, out var session)) return;
        Sessions.Remove(controller);
        var player = session.Player;
        if (!GodotObject.IsInstanceValid(player)) return;
        player.Stop();
        player.GetParent()?.RemoveChildSafely(player); // BaseLib returns it to its pool on TreeExited.
    }

    public static void Register(Harmony harmony)
    {
        foreach (var type in new[] { typeof(CenterSlots), typeof(CustomMusic), typeof(StopCustom), typeof(StopAll), typeof(CombatEnd) })
            harmony.CreateClassProcessor(type).Patch();
    }

    [HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.CreateScene))]
    private static class CenterSlots
    {
        private static void Postfix(EncounterModel __instance, Control __result)
        {
            if (__instance is not GeneralOverseerEncounter || TestMode.IsOn) return;
            foreach (var slot in __instance.Slots) __result.GetNode<Marker2D>(slot).Position = SlotPosition(slot);
        }
    }

    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.PlayCustomMusic))]
    private static class CustomMusic
    {
        private static bool Prefix(NRunMusicController __instance, string customMusic)
        {
            if (customMusic != MusicId) { Stop(__instance); return true; }
            Start(__instance); return false; // An embedded Ogg is not an FMOD event path.
        }
    }
    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.StopCustomMusic))]
    private static class StopCustom
    {
        private static void Prefix(NRunMusicController __instance) => Stop(__instance);
    }
    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.StopMusic))]
    private static class StopAll
    {
        private static void Prefix(NRunMusicController __instance) => Stop(__instance);
    }
    [HarmonyPatch(typeof(NRunMusicController), nameof(NRunMusicController.UpdateTrack), new Type[] { })]
    private static class CombatEnd
    {
        private static void Postfix(NRunMusicController __instance)
        {
            if (Sessions.TryGetValue(__instance, out _) && !CombatManager.Instance.IsInProgress)
                __instance.StopCustomMusic(); // Native track/Progress is restored by its own controller.
        }
    }
}

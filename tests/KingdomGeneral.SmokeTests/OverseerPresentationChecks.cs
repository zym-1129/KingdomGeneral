using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using BaseLib.Audio;
using Godot;
using HarmonyLib;
using KingdomGeneral.Encounters;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Audio;

internal static class OverseerPresentationChecks
{
    private static byte[]? DecoderBytes;
    public static int Run()
    {
        var count=0;
        void Check(bool ok,string why) { count++; if(!ok) throw new InvalidOperationException(why); }
        var encounter = ModelDb.Encounter<GeneralOverseerEncounter>();
        Check(encounter.HasBgm && encounter.CustomBgm == GeneralOverseerPresentation.MusicId, "Only this encounter requests its original music through native encounter lifecycle.");
        var boss=GeneralOverseerPresentation.SlotPosition("first");
        var left=GeneralOverseerPresentation.SlotPosition("second");
        var right=GeneralOverseerPresentation.SlotPosition("third");
        Check(left.X < boss.X && boss.X < right.X && Math.Abs((left.X+right.X)/2-boss.X)<10, "Boss occupies center of enemy formation, guards flank it.");
        Check(boss.Y < left.Y && left.Y == right.Y, "Boss slightly behind front line, stable ground anchors.");
        Check(boss.X-left.X>=340 && right.X-boss.X>=340, "Enlarged body has room beside both minions.");
        Check(Math.Abs(GeneralEventMonsterAnimations.Assets["Overseer"].DisplayScale-1.451852f)<.000001f, "Original 280px idle body enlarged by 40% to 392px.");
        var assembly=typeof(GeneralOverseerPresentation).Assembly;
        using var manifest=assembly.GetManifestResourceStream("KingdomGeneral.Assets.OverseerMusic.sources.json")!;
        using var json=JsonDocument.Parse(manifest);var entry=json.RootElement;
        var bytes=GeneralOverseerPresentation.MusicBytes();
        Check(bytes.AsSpan(0,4).SequenceEqual("OggS"u8) && bytes.Length==entry.GetProperty("bytes").GetInt32(), "Original music Ogg embedded in DLL.");
        Check(Convert.ToHexString(SHA256.HashData(bytes)).Equals(entry.GetProperty("sha256").GetString(),StringComparison.OrdinalIgnoreCase), "Music bytes match original source hash.");
        Check(entry.GetProperty("stage").GetInt32()==16 && entry.GetProperty("event").GetString()=="MusicBossFight_16" && entry.GetProperty("loop").GetBoolean(), "Stage-16 boss music, not generic terrain music.");
        Check(GeneralOverseerPresentation.MusicGain==entry.GetProperty("gain").GetSingle(), "Original gain preserved.");
        Check(assembly.GetManifestResourceNames().Count(n=>n.StartsWith("KingdomGeneral.Assets.OverseerMusic.")&&n.EndsWith(".ogg"))==1, "Exactly one original track, no external game files required at runtime.");
        var harmony=new Harmony("KingdomGeneral.HeadlessOverseerMusic");
        var simplify=AccessTools.Method(typeof(StringExtensions),nameof(StringExtensions.SimplifyPath),[typeof(string)]);
        var decode=AccessTools.Method(typeof(AudioStreamOggVorbis),nameof(AudioStreamOggVorbis.LoadFromBuffer),[typeof(byte[])]);
        harmony.Patch(simplify,prefix:new HarmonyMethod(typeof(OverseerPresentationChecks),nameof(FlatPath)));
        harmony.Patch(decode,prefix:new HarmonyMethod(typeof(OverseerPresentationChecks),nameof(CaptureDecode)));
        try
        {
            var type=typeof(GeneralOverseerPresentation).GetNestedType("OverseerSound",BindingFlags.NonPublic)!;
            var sound=(ModSound)Activator.CreateInstance(type)!;
            Check(sound.SoundType==ModAudio.SoundType.Music && sound.File==GeneralOverseerPresentation.MusicId, "BaseLib Music path respects BGM volume, independent resource lookup.");
            sound.GetOrLoadStream();
            Check(DecoderBytes is not null && DecoderBytes.SequenceEqual(bytes), "Actual music constructor reads exact original bytes to the native Vorbis decoder.");
        }
        finally { harmony.UnpatchAll(harmony.Id); }
        GeneralOverseerPresentation.Register(harmony);
        foreach(var method in new[] { AccessTools.Method(typeof(EncounterModel),nameof(EncounterModel.CreateScene)),
            AccessTools.Method(typeof(NRunMusicController),nameof(NRunMusicController.PlayCustomMusic)),
            AccessTools.Method(typeof(NRunMusicController),nameof(NRunMusicController.StopCustomMusic)),
            AccessTools.Method(typeof(NRunMusicController),nameof(NRunMusicController.StopMusic)),
            AccessTools.Method(typeof(NRunMusicController),nameof(NRunMusicController.UpdateTrack),Type.EmptyTypes) })
            Check(Harmony.GetPatchInfo(method)?.Owners.Contains(harmony.Id)==true,"Installed native lifecycle hook exists: "+method.Name);
        harmony.UnpatchAll(harmony.Id);
        return count;
    }
    private static bool FlatPath(string __0,ref string __result) { __result=__0;return false; }
    private static bool CaptureDecode(byte[] __0,ref AudioStreamOggVorbis? __result) { DecoderBytes=__0;__result=null;return false; }
}

using System.Buffers.Binary;
using System.Security.Cryptography;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Monsters;
using MegaCrit.Sts2.Core.Models;

internal static class EventMonsterAnimationChecks
{
    public static int Run()
    {
        var cases = 0;
        void Check(bool value, string why) { cases++; if (!value) throw new InvalidOperationException(why); }
        var assets = GeneralEventMonsterAnimations.Assets;
        Check(assets.Count == 3, "Three event enemies have independent original bodies.");
        foreach (var (key, a) in assets)
        {
            Check(a.Game == 5 && a.Fps == 30 && a.DisplayScale > 0 && a.Origin.Length == 2, "KR5 original timing and stable body origin: " + key);
            foreach (var file in a.Files)
            {
                var bytes = GeneralEventMonsterAnimations.ReadResource(file.File);
                Check(bytes.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}), "Embedded PNG: " + file.File);
                Check(Convert.ToHexString(SHA256.HashData(bytes)).Equals(file.Sha256,StringComparison.OrdinalIgnoreCase), "Embedded page hash: " + file.File);
                Check(BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4))==file.Size[0]
                    && BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4))==file.Size[1]
                    && file.Size.All(n => n > 0 && n <= 4096), "Bounded native GPU texture page: " + file.File);
            }
            foreach (var f in a.Frames)
            {
                var sheet = a.Files.Single(s => s.File == f.File);
                Check(f.Rect is [>=0,>=0,>0,>0] r && r[0]+r[2]<=sheet.Size[0] && r[1]+r[3]<=sheet.Size[1]
                    && r[2]==a.Canvas[0] && r[3]==a.Canvas[1], "Frame uses the common restored canvas: " + key);
            }
            foreach (var (name, clip) in a.Animations)
            {
                Check(clip.Indices.Length>0 && clip.Indices.All(i => i>=0 && i<a.Frames.Length), "All original clip frames embedded: " + key + name);
                Check(clip.Loop == (name=="idle"), "Only idle loops: " + key + name);
            }
        }
        foreach (var m in new GeneralEventMonster[] { ModelDb.Monster<GeneralOverseer>(), ModelDb.Monster<GeneralAcolyte>(), ModelDb.Monster<GeneralAcolyteTentacle>() })
        {
            Check(m.CustomVisualPath is null && !m.AssetPaths.Any(p => p.Contains("creature_visuals/")), "No TwigSlime/missing scene preload: " + m.Id);
            Check(m.HasDeathAnimLengthOverride && m.DeathAnimLengthOverride == assets[GeneralEventMonsterAnimations.Key(m)].Animations["death"].Indices.Length/30f,
                "Native death fade waits for the correct original sequence: " + m.Id);
        }
        Check(assets["Acolyte"].Animations["sacrifice"].Indices.Length==52, "Original sacrifice 120-171.");
        Check(assets["AcolyteTentacle"].Animations["raise"].Indices.Length==21 && assets["AcolyteTentacle"].Animations["attack2"].Indices.Length==22, "Original emergence and second attack retained.");
        Check(assets["Overseer"].Animations["summon"].Indices.Length==109 && assets["Overseer"].Animations["death"].Indices.Length==157, "Original composite boss sequences retained.");
        return cases;
    }
}

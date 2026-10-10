using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

internal static class TowerAudioChecks
{
    private static readonly List<(string File, float Volume)> Requests = [];
    private static byte[]? _decoderInput;

    public static async Task<int> Run()
    {
        var cases = 0;
        var assembly = typeof(GeneralTowerAudio).Assembly;
        using var source = assembly.GetManifestResourceStream("KingdomGeneral.Assets.TowerBuildAudio.sources.json")!;
        using var document = JsonDocument.Parse(source);
        var entries = document.RootElement.EnumerateArray().ToArray();
        Check(entries.Length == 12 && entries.Select(e => e.GetProperty("branch").GetString()).Order().SequenceEqual(
            Enum.GetValues<GeneralTowerBranch>().Where(b => b != GeneralTowerBranch.None).Select(b => b.ToString()).Order()), "Every IV branch has original build audio");
        Check(entries.Sum(e => e.GetProperty("variants").GetArrayLength()) == 27, "27 original build variants");
        Check(assembly.GetManifestResourceNames().Count(n => n.StartsWith("KingdomGeneral.Assets.TowerBuildAudio.") && n.EndsWith(".ogg")) == 28, "28 original Ogg files");

        var loader = new Harmony("KingdomGeneral.HeadlessTowerStreamChecks");
        var decoder = AccessTools.Method(typeof(AudioStreamOggVorbis), nameof(AudioStreamOggVorbis.LoadFromBuffer), [typeof(byte[])]);
        var simplify = AccessTools.Method(typeof(StringExtensions), nameof(StringExtensions.SimplifyPath), [typeof(string)]);
        loader.Patch(simplify, prefix: new HarmonyMethod(typeof(TowerAudioChecks), nameof(FlatPath)));
        loader.Patch(decoder, prefix: new HarmonyMethod(typeof(TowerAudioChecks), nameof(CaptureDecoder)));
        try
        {
            var type = typeof(GeneralTowerAudio).GetNestedType("TowerSound", BindingFlags.NonPublic)!;
            foreach (var entry in entries)
            {
                var branch = Enum.Parse<GeneralTowerBranch>(entry.GetProperty("branch").GetString()!);
                var variants = entry.GetProperty("variants").EnumerateArray().ToArray();
                Check(GeneralTowerAudio.VariantCount(branch) == variants.Length, "Complete original group: " + branch);
                Check(entry.GetProperty("binding").GetString() == (entry.GetProperty("game").GetInt32() == 4 ? "level4.build_taunt" : "sound_events.insert"), "Verified build event provenance");
                for (var i = 0; i < variants.Length; i++)
                {
                    var clips = variants[i].EnumerateArray().ToArray();
                    Check(clips.Length == (branch == GeneralTowerBranch.BattleMecha ? 2 : 1), "T200 keeps both simultaneous original build layers");
                    for (var j = 0; j < clips.Length; j++)
                    {
                        var clip = clips[j]; var filename = clip.GetProperty("resource_file").GetString()!;
                        var sound = (BaseLib.Audio.ModSound)Activator.CreateInstance(type, filename)!;
                        _decoderInput = null;
                        sound.GetOrLoadStream();
                        Check(_decoderInput is not null && Convert.ToHexString(SHA256.HashData(_decoderInput)).ToLowerInvariant() == clip.GetProperty("sha256").GetString(), "Real ModSound constructor and loader deliver original bytes to decoder");
                        Check(sound.File == "kingdomgeneral_tower_" + filename, "Playback ID is separate from embedded filename");
                        Check(_decoderInput!.AsSpan(0, 4).SequenceEqual("OggS"u8) && _decoderInput.AsSpan().IndexOf("\u0001vorbis"u8) >= 0, "Original Vorbis codec");
                        Check(GeneralTowerAudio.ResourceName(branch, i, j) == "KingdomGeneral.Assets.TowerBuildAudio." + filename, "Correct resource route");
                        Check(GeneralTowerAudio.Volume(branch, i, j) == clip.GetProperty("volume").GetSingle(), "Original gain retained");
                        Check(clip.GetProperty("duration_seconds").GetDouble() is > 0 and < 30, "Finite one-shot");
                    }
                }
                if (branch is GeneralTowerBranch.BlazingGem or GeneralTowerBranch.Mausoleum)
                    Check(variants.Single()[0].GetProperty("sound_key").GetString()!.EndsWith("_4"), "KR4 uses explicit IV build voice");
            }
        }
        finally
        {
            loader.Unpatch(decoder, HarmonyPatchType.All, loader.Id);
            loader.Unpatch(simplify, HarmonyPatchType.All, loader.Id);
        }

        var prior = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = 1;
        var harmony = new Harmony("KingdomGeneral.HeadlessTowerAudioChecks");
        var play = AccessTools.Method(typeof(GeneralTowerAudio), "PlayClip");
        harmony.Patch(play, prefix: new HarmonyMethod(typeof(TowerAudioChecks), nameof(Capture)));
        try
        {
            var models = ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().AllCards.OfType<GeneralTowerCard>().ToArray();
            Check(models.Select(m => m.DesignId).Order().SequenceEqual(entries.Select(e => e.GetProperty("card_id").GetString()).Order()), "All 12 actual tower cards covered");
            foreach (var model in models)
            foreach (var upgraded in new[] { false, true })
            foreach (var automatic in new[] { false, true })
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                var card = (GeneralTowerCard)state.CreateCard(model, player);
                player.PlayerCombatState!.PlayPile.AddInternal(card);
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                var entry = entries.Single(e => e.GetProperty("branch").GetString() == card.Branch.ToString());
                var variants = entry.GetProperty("variants").EnumerateArray().ToArray();
                for (var i = 0; i < variants.Length+1; i++)
                {
                    Requests.Clear();
                    await Cast(0);
                    Check(Requests.SequenceEqual(Expected(variants[i % variants.Length])), $"Actual OnPlay, upgrade={upgraded}, auto={automatic}, ordered build voice: {card.DesignId}");
                    var count = Requests.Count;
                    await Cast(1);
                    Check(Requests.Count == count, "Repeated resolution in one play series does not replay audio");
                    Check(GeneralTowerCmd.Get(player, card.Branch.Kind()) is not null, "Audio routing preserves construction");
                }
                // A second copy continues the same player's branch sequence.
                var copy = (GeneralTowerCard)state.CreateCard(model, player);
                player.PlayerCombatState.PlayPile.AddInternal(copy);
                Requests.Clear(); await Cast(0, copy);
                Check(Requests.SequenceEqual(Expected(variants[1 % variants.Length])), "Copies share cosmetic sequence position");

                Task Cast(int index, GeneralTowerCard? current = null)
                {
                    current ??= card;
                    return (Task)current.GetType().GetMethod("OnPlay", BindingFlags.NonPublic | BindingFlags.Instance)!
                        .Invoke(current, [new ThrowingPlayerChoiceContext(), new CardPlay { Card = current, Player = player,
                            Target = enemy, Resources = default, IsAutoPlay = automatic, ResultPile = PileType.Discard, PlayIndex = index, PlayCount = 2 }])!;
                }
            }
            var (battle, owner, _) = SpellCombatChecks.MakeCombat();
            var context = new ThrowingPlayerChoiceContext();
            Requests.Clear();
            await GeneralTowerCmd.SelectBranch(context, owner, GeneralTowerBranch.Rangers, null);
            await GeneralTowerCmd.Build(context, owner, GeneralTowerKind.Archers, null);
            Check(Requests.Count == 0, "Direct construction/selection without a tower card does not request audio");
            GeneralTowerAudio.PlayBuild(owner, GeneralTowerBranch.Rangers);
            var first = Requests.Single();
            Requests.Clear(); GeneralTowerAudio.PlayBuild(owner, GeneralTowerBranch.Rangers);
            Check(Requests.Single() != first, "A repeated play advances original sequence");
            var ally = SpellCombatChecks.MakePlayer(2); battle.AddPlayer(ally); ally.ResetCombatState();
            Requests.Clear(); GeneralTowerAudio.PlayBuild(ally, GeneralTowerBranch.Rangers);
            Check(Requests.Single() == first, "Multiplayer recipients have independent cosmetic positions");
            owner.ResetCombatState();
            Requests.Clear(); GeneralTowerAudio.PlayBuild(owner, GeneralTowerBranch.Rangers);
            Check(Requests.Single() == first, "New native combat lifetime resets sequence");
            Requests.Clear();
            owner.Creature.SetCurrentHpInternal(0);
            GeneralTowerAudio.PlayBuild(owner, GeneralTowerBranch.Rangers);
            GeneralTowerAudio.PlayBuild(ally, GeneralTowerBranch.None);
            Check(Requests.Count == 0, "Dead owners and invalid branches do not request audio");
        }
        finally
        {
            harmony.Unpatch(play, HarmonyPatchType.All, harmony.Id);
            MegaCrit.Sts2.Core.Context.LocalContext.NetId = prior;
            SpellCombatChecks.SetTurnState(null);
        }
        var (_, headless, _) = SpellCombatChecks.MakeCombat();
        GeneralTowerAudio.PlayBuild(headless, GeneralTowerBranch.BattleMecha);
        Check(((System.Collections.IDictionary)AccessTools.Field(typeof(GeneralTowerAudio), "Sounds").GetValue(null)!).Count == 0, "Headless execution does not create native audio players");
        SpellCombatChecks.SetTurnState(null);
        return cases;

        void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); cases++; }
    }

    private static IEnumerable<(string, float)> Expected(JsonElement variant) => variant.EnumerateArray()
        .Select(c => (c.GetProperty("resource_file").GetString()!, c.GetProperty("volume").GetSingle()));
    private static bool Capture(object __0)
    {
        Requests.Add(((string)__0.GetType().GetProperty("File")!.GetValue(__0)!, (float)__0.GetType().GetProperty("Volume")!.GetValue(__0)!));
        return false;
    }
    private static bool CaptureDecoder(byte[] __0, ref AudioStreamOggVorbis? __result)
    { _decoderInput = __0; __result = null; return false; }
    private static bool FlatPath(string __0, ref string __result)
    { if (__0.Contains('/') || __0.Contains('\\')) throw new InvalidOperationException("Only flat audio IDs expected"); __result = __0; return false; }
}

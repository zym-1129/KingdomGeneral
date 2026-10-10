using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using HarmonyLib;
using Godot;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

internal static class HeroAudioChecks
{
    private static int _requests;
    private static GeneralHero? _hero;
    private static int _index;
    private static Player? _player;
    private static bool _active;
    private static byte[]? _decoderInput;

    public static async Task<int> Run()
    {
        var cases = 0;
        var assembly = typeof(GeneralHeroAudio).Assembly;
        using var source = assembly.GetManifestResourceStream("KingdomGeneral.Assets.HeroSelectionAudio.sources.json")!;
        using var document = JsonDocument.Parse(source);
        var entries = document.RootElement.EnumerateArray().ToArray();
        // Reach the real ModSound object and embedded-resource loader. Only the
        // native Godot decoder is replaced in this headless process; routing-only
        // tests cannot catch an inherited record property changing the file name.
        var loaderHarmony = new Harmony("KingdomGeneral.HeadlessHeroStreamLoaderChecks");
        var decoder = AccessTools.Method(typeof(AudioStreamOggVorbis), nameof(AudioStreamOggVorbis.LoadFromBuffer), [typeof(byte[])]);
        var simplify = AccessTools.Method(typeof(StringExtensions), nameof(StringExtensions.SimplifyPath), [typeof(string)]);
        // ModSound normalizes its identifier through a native Godot helper.
        // These flat identifiers need no normalization; keep the real constructor.
        loaderHarmony.Patch(simplify, prefix: new HarmonyMethod(typeof(HeroAudioChecks), nameof(FlatPath)));
        loaderHarmony.Patch(decoder, prefix: new HarmonyMethod(typeof(HeroAudioChecks), nameof(CaptureDecoder)));
        try
        {
            var soundType = typeof(GeneralHeroAudio).GetNestedType("HeroSound", BindingFlags.NonPublic)!;
            foreach (var clip in entries.SelectMany(e => new[] { e }.Concat(e.GetProperty("taunts").EnumerateArray()))
                .DistinctBy(e => e.GetProperty("resource_file").GetString()))
            {
                var filename = clip.GetProperty("resource_file").GetString()!;
                var sound = (BaseLib.Audio.ModSound)Activator.CreateInstance(soundType, filename)!;
                _decoderInput = null;
                sound.GetOrLoadStream();
                Check(_decoderInput is not null && Convert.ToHexString(SHA256.HashData(_decoderInput)).ToLowerInvariant()
                    == clip.GetProperty("sha256").GetString(), "Actual sound loader reaches decoder with original bytes: " + filename);
                Check(sound.File == "kingdomgeneral_hero_" + filename, "Playback ID remains namespaced separately from resource filename");
            }
        }
        finally
        {
            loaderHarmony.Unpatch(decoder, HarmonyPatchType.All, loaderHarmony.Id);
            loaderHarmony.Unpatch(simplify, HarmonyPatchType.All, loaderHarmony.Id);
        }
        Check(entries.Length == 17, "17 distinct original selection voices");
        Check(entries.Select(e => e.GetProperty("hero").GetString()).Order().SequenceEqual(
            Enum.GetValues<GeneralHero>().Select(GeneralHeroPortraits.PortraitSource).Distinct().Select(h => h.ToString()).Order()),
            "Every current hero and the ancient alias have an audio source");
        Check(entries.Sum(e => e.GetProperty("taunts").GetArrayLength()) == 69, "69 original group slots");
        Check(assembly.GetManifestResourceNames().Count(n => n.StartsWith("KingdomGeneral.Assets.HeroSelectionAudio.") && n.EndsWith(".ogg")) == 67, "67 deduplicated original Oggs");
        foreach (var entry in entries)
        {
            var hero = Enum.Parse<GeneralHero>(entry.GetProperty("hero").GetString()!);
            using var stream = assembly.GetManifestResourceStream(GeneralHeroAudio.ResourceName(hero))!;
            using var bytes = new MemoryStream(); stream.CopyTo(bytes); var raw = bytes.ToArray();
            Check(Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant() == entry.GetProperty("sha256").GetString(),
                "Embedded audio equals the extracted original: " + hero);
            Check(raw.AsSpan(0, 4).SequenceEqual("OggS"u8) && raw.AsSpan().IndexOf("\u0001vorbis"u8) >= 0,
                "Original Ogg/Vorbis codec: " + hero);
            Check(GeneralHeroAudio.Volume(hero) == entry.GetProperty("volume").GetSingle(), "Original per-voice gain retained: " + hero);
            Check(entry.GetProperty("duration_seconds").GetDouble() is > 0 and < 30, "Finite one-shot duration: " + hero);
            Check(entry.GetProperty("binding").GetString() == (hero is GeneralHero.Asra or GeneralHero.Eiskalt or GeneralHero.Dianyun
                ? "first_line_of_rotating_taunt_group" : "explicit_select_event"), "Honest Select versus KR4 group provenance");
            Check(entry.GetProperty("original_taunt_mode").GetString() == (hero == GeneralHero.TenShi ? "random"
                : hero is GeneralHero.Asra or GeneralHero.Eiskalt or GeneralHero.Dianyun ? "iterate" : "sequence"), "Original group mode retained");
            var clips = entry.GetProperty("taunts").EnumerateArray().ToArray();
            Check(GeneralHeroAudio.TauntCount(hero) == clips.Length, "Complete rotation group");
            for (var i = 0; i < clips.Length; i++)
            {
                Check(clips[i].GetProperty("slot").GetInt32() == i + 1, "Original slot order");
                using var clipStream = assembly.GetManifestResourceStream(GeneralHeroAudio.TauntResourceName(hero, i))!;
                using var clipBytes = new MemoryStream(); clipStream.CopyTo(clipBytes);
                Check(Convert.ToHexString(SHA256.HashData(clipBytes.ToArray())).ToLowerInvariant() == clips[i].GetProperty("sha256").GetString(), "Taunt matches original");
                Check(GeneralHeroAudio.Volume(hero, i) == clips[i].GetProperty("volume").GetSingle(), "Taunt original gain");
                Check(clips[i].GetProperty("duration_seconds").GetDouble() is > 0 and < 30, "Finite taunt duration");
            }
        }
        Check(GeneralHeroAudio.ResourceName(GeneralHero.GeraldBeyond) == GeneralHeroAudio.ResourceName(GeneralHero.Gerald),
            "Ancient Gerald shares ordinary Gerald's selection voice");

        var previous = MegaCrit.Sts2.Core.Context.LocalContext.NetId;
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = 1;
        var harmony = new Harmony("KingdomGeneral.HeadlessHeroAudioChecks");
        var method = AccessTools.Method(typeof(GeneralHeroAudio), nameof(GeneralHeroAudio.Play));
        harmony.Patch(method, prefix: new HarmonyMethod(typeof(HeroAudioChecks), nameof(Capture)));
        try
        {
            var models = ModelDb.CardPool<KingdomGeneral.CardPools.GeneralCardPool>().AllCards.OfType<GeneralHeroCard>().ToArray();
            foreach (var model in models)
            foreach (var upgraded in new[] { false, true })
            foreach (var automatic in new[] { false, true })
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                _player = player;
                enemy.SetMaxHpInternal(10000); enemy.SetCurrentHpInternal(10000);
                var card = (GeneralHeroCard)state.CreateCard(model, player);
                player.PlayerCombatState!.PlayPile.AddInternal(card);
                for (var i = 0; i < 30; i++) player.PlayerCombatState!.DrawPile.AddInternal(state.CreateCard(ModelDb.Card<GeneralStrike>(), player));
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                _requests = 0; _hero = null;
                await Cast(0);
                Check(_requests == 1 && _hero == card.Hero && _index == -1 && _active,
                    $"Selection after actual Power acquisition: {card.DesignId}, upgraded={upgraded}, auto={automatic}");
                await Cast(1);
                Check(_requests == 1, "Acquisition replay never adds a taunt");
                await Cast(0); await Cast(1);
                Check(_requests == 2 && _hero == card.Hero && _index == 0 && _active, "Active card plays first taunt only once per series");
                var copy = (GeneralHeroCard)state.CreateCard(model, player);
                player.PlayerCombatState.PlayPile.AddInternal(copy);
                await Cast(0, copy);
                Check(_requests == 3 && _index == 1, "Different card copy shares hero progress");
                for (var i = 2; i < GeneralHeroAudio.TauntCount(card.Hero) + 2; i++)
                {
                    GeneralHeroAudio.PlayTaunt(player, card.Hero);
                    Check(_index == i % GeneralHeroAudio.TauntCount(card.Hero), "Original ordered rotation wraps");
                }

                Task Cast(int index, GeneralHeroCard? current = null)
                {
                    current ??= card;
                    foreach (var drawn in player.PlayerCombatState.Hand.Cards.ToArray())
                    {
                        player.PlayerCombatState.Hand.RemoveInternal(drawn);
                        player.PlayerCombatState.DiscardPile.AddInternal(drawn);
                    }
                    return (Task)current.GetType().GetMethod("OnPlay", BindingFlags.NonPublic | BindingFlags.Instance)!
                        .Invoke(current, [new ThrowingPlayerChoiceContext(), new CardPlay { Card = current, Player = player,
                            Target = enemy, Resources = default, IsAutoPlay = automatic, ResultPile = PileType.Discard, PlayIndex = index, PlayCount = 2 }])!;
                }
            }
            var (battle, owner, _) = SpellCombatChecks.MakeCombat();
            _player = owner; _requests = 0;
            var context = new ThrowingPlayerChoiceContext();
            await GeneralHeroCmd.Switch(context, owner, GeneralHero.Gerald, null);
            Check(_requests == 1 && _index == -1 && _active, "Non-card acquisition uses native AfterApplied");
            await GeneralHeroCmd.Switch(context, owner, GeneralHero.Gerald, null);
            Check(_requests == 1, "Same-name switch does not reacquire");
            GeneralHeroAudio.PlayTaunt(owner, GeneralHero.Gerald);
            await GeneralHeroCmd.Switch(context, owner, GeneralHero.Alleria, null);
            await GeneralHeroCmd.Switch(context, owner, GeneralHero.Gerald, null);
            Check(_index == -1 && _active, "Returning hero plays selection");
            GeneralHeroAudio.PlayTaunt(owner, GeneralHero.Gerald);
            Check(_index == 1, "Returning hero retains taunt position");
            await GeneralHeroCmd.Active(owner)!.BeforeSideTurnStart(context, CombatSide.Player, [owner.Creature], battle);
            GeneralHeroAudio.PlayTaunt(owner, GeneralHero.Gerald);
            Check(_index == 2, "New turn does not reset audio");
            await PowerCmd.Remove(GeneralHeroCmd.Active(owner)!);
            await GeneralHeroCmd.Switch(context, owner, GeneralHero.Gerald, null);
            GeneralHeroAudio.PlayTaunt(owner, GeneralHero.Gerald);
            Check(_index == 3, "Removing all heroes retains combat progress");
            await PowerCmd.Apply<GeneralDualHeroPower>(context, owner.Creature, 1, owner.Creature, null);
            await GeneralHeroCmd.Switch(context, owner, GeneralHero.GeraldBeyond, null);
            GeneralHeroAudio.PlayTaunt(owner, GeneralHero.GeraldBeyond);
            Check(_index == 0, "Ancient hero has independent progress");
            GeneralHeroAudio.PlayTaunt(owner, GeneralHero.Gerald);
            Check(_index == 0, "Dual heroes keep independent positions");
            Check(Enumerable.Range(0, GeneralHeroAudio.TauntCount(GeneralHero.Gerald)).All(i => GeneralHeroAudio.TauntResourceName(GeneralHero.Gerald, i)
                == GeneralHeroAudio.TauntResourceName(GeneralHero.GeraldBeyond, i)), "Ancient Gerald shares all original audio assets");
            var ally = SpellCombatChecks.MakePlayer(2); battle.AddPlayer(ally); ally.ResetCombatState(); _player = ally;
            await GeneralHeroCmd.Switch(context, ally, GeneralHero.Gerald, null);
            GeneralHeroAudio.PlayTaunt(ally, GeneralHero.Gerald);
            Check(_index == 0, "Second player starts independently");
            _player = owner; var oldCombat = owner.PlayerCombatState;
            owner.ResetCombatState();
            Check(!ReferenceEquals(oldCombat, owner.PlayerCombatState), "Native reset creates new combat lifetime");
            GeneralHeroAudio.PlayTaunt(owner, GeneralHero.Gerald);
            Check(_index == 0, "Same player in new combat starts at first line");
            var (deadState, deadPlayer, deadEnemy) = SpellCombatChecks.MakeCombat();
            var deadCard = deadState.CreateCard(ModelDb.Card<GeneralGerald>(), deadPlayer);
            deadPlayer.PlayerCombatState!.PlayPile.AddInternal(deadCard);
            deadPlayer.Creature.SetCurrentHpInternal(0);
            _requests = 0;
            await (Task)deadCard.GetType().GetMethod("OnPlay", BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(deadCard, [new ThrowingPlayerChoiceContext(), new CardPlay { Card = deadCard, Player = deadPlayer,
                    Target = deadEnemy, Resources = default, IsAutoPlay = false, ResultPile = PileType.Discard, PlayIndex = 0, PlayCount = 1 }])!;
            Check(_requests == 0, "Invalid/dead-owner resolution does not request a voice");
        }
        finally
        {
            harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id);
            MegaCrit.Sts2.Core.Context.LocalContext.NetId = previous;
            SpellCombatChecks.SetTurnState(null);
            _player = null;
        }
        GeneralHeroAudio.Play(GeneralHero.Gerald);
        GeneralHeroAudio.Play(GeneralHero.Gerald, 0);
        Check(GeneralHeroAudio.Volume(GeneralHero.Nyru) == .8f && GeneralHeroAudio.Volume(GeneralHero.Nyru, 0) == .7f,
            "Selection and taunt keep distinct original gains even for shared file");
        Check(((System.Collections.IDictionary)AccessTools.Field(typeof(GeneralHeroAudio), "Sounds").GetValue(null)!).Count == 0,
            "Headless tests do not allocate audio streams or players");
        return cases;

        void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); cases++; }
    }

    private static bool Capture(GeneralHero hero, int index)
    { _requests++; _hero = hero; _index = index; _active = _player is not null && GeneralHeroCmd.Has(_player, hero); return false; }

    private static bool CaptureDecoder(byte[] __0, ref AudioStreamOggVorbis? __result)
    { _decoderInput = __0; __result = null; return false; }
    private static bool FlatPath(string __0, ref string __result)
    { if (__0.Contains('/') || __0.Contains('\\')) throw new InvalidOperationException("Only flat audio IDs expected"); __result = __0; return false; }
}

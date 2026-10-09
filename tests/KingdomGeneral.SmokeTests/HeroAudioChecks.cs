using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

internal static class HeroAudioChecks
{
    private static int _requests;
    private static GeneralHero? _hero;

    public static async Task<int> Run()
    {
        var cases = 0;
        var assembly = typeof(GeneralHeroAudio).Assembly;
        using var source = assembly.GetManifestResourceStream("KingdomGeneral.Assets.HeroSelectionAudio.sources.json")!;
        using var document = JsonDocument.Parse(source);
        var entries = document.RootElement.EnumerateArray().ToArray();
        Check(entries.Length == 17, "17 distinct original selection voices");
        Check(entries.Select(e => e.GetProperty("hero").GetString()).Order().SequenceEqual(
            Enum.GetValues<GeneralHero>().Select(GeneralHeroPortraits.PortraitSource).Distinct().Select(h => h.ToString()).Order()),
            "Every current hero and the ancient alias have an audio source");
        var volumes = (Dictionary<GeneralHero, float>)AccessTools.Field(typeof(GeneralHeroAudio), "Volumes").GetValue(null)!;
        foreach (var entry in entries)
        {
            var hero = Enum.Parse<GeneralHero>(entry.GetProperty("hero").GetString()!);
            using var stream = assembly.GetManifestResourceStream(GeneralHeroAudio.ResourceName(hero))!;
            using var bytes = new MemoryStream(); stream.CopyTo(bytes); var raw = bytes.ToArray();
            Check(Convert.ToHexString(SHA256.HashData(raw)).ToLowerInvariant() == entry.GetProperty("sha256").GetString(),
                "Embedded audio equals the extracted original: " + hero);
            Check(raw.AsSpan(0, 4).SequenceEqual("OggS"u8) && raw.AsSpan().IndexOf("\u0001vorbis"u8) >= 0,
                "Original Ogg/Vorbis codec: " + hero);
            Check(volumes[hero] == entry.GetProperty("volume").GetSingle(), "Original per-voice gain retained: " + hero);
            Check(entry.GetProperty("duration_seconds").GetDouble() is > 0 and < 30, "Finite one-shot duration: " + hero);
            Check(entry.GetProperty("binding").GetString() == (hero is GeneralHero.Asra or GeneralHero.Eiskalt or GeneralHero.Dianyun
                ? "first_line_of_rotating_taunt_group" : "explicit_select_event"), "Honest Select versus KR4 group provenance");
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
            foreach (var (index, automatic) in new[] { (0, false), (1, false), (0, true) })
            {
                var (state, player, enemy) = SpellCombatChecks.MakeCombat();
                var card = (GeneralHeroCard)state.CreateCard(model, player);
                player.PlayerCombatState!.PlayPile.AddInternal(card);
                for (var i = 0; i < 6; i++) player.PlayerCombatState!.DrawPile.AddInternal(state.CreateCard(ModelDb.Card<GeneralStrike>(), player));
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                var play = new CardPlay { Card = card, Player = player, Target = enemy, Resources = default,
                    IsAutoPlay = automatic, ResultPile = PileType.Discard, PlayIndex = index, PlayCount = 2 };
                _requests = 0; _hero = null;
                await (Task)card.GetType().GetMethod("OnPlay", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(card, [new ThrowingPlayerChoiceContext(), play])!;
                Check(_requests == (index == 0 ? 1 : 0), $"One voice per series, including multi-hit and auto-play: {card.DesignId}, upgraded={upgraded}, index={index}, auto={automatic}, requests={_requests}");
                Check(_hero == (index == 0 ? card.Hero : null), "Selection voice belongs to the card's hero");
            }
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
        }
        GeneralHeroAudio.Play(GeneralHero.Gerald);
        Check(((System.Collections.IDictionary)AccessTools.Field(typeof(GeneralHeroAudio), "Sounds").GetValue(null)!).Count == 0,
            "Headless tests do not allocate audio streams or players");
        return cases;

        void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); cases++; }
    }

    private static bool Capture(GeneralHero hero) { _requests++; _hero = hero; return false; }
}

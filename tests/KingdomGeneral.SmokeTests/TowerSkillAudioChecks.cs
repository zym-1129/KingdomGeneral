using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.CardPools;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

internal static class TowerSkillAudioChecks
{
    private static readonly List<(string File, float Volume)> Requests = [];
    private static byte[]? DecoderInput;

    public static async Task<int> Run()
    {
        var count = 0;
        using var selector = MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new Selector());
        var assembly = typeof(GeneralTowerSkillAudio).Assembly;
        using var source = assembly.GetManifestResourceStream("KingdomGeneral.Assets.TowerSkillAudio.sources.json")!;
        using var document = JsonDocument.Parse(source);
        var entries = document.RootElement.EnumerateArray().ToArray();
        Check(entries.Length == 18 && entries.Sum(e => e.GetProperty("variants").GetArrayLength()) == 18, "Eighteen original tower skill identities and upgrade sounds");
        Check(assembly.GetManifestResourceNames().Count(n => n.StartsWith("KingdomGeneral.Assets.TowerSkillAudio.") && n.EndsWith(".ogg")) == 18, "Eighteen embedded original Ogg files");
        Check(assembly.GetManifestResourceNames().Count(n => n.StartsWith("KingdomGeneral.Assets.TowerSkillAudio.") && n.EndsWith(".wav")) == 0, "No transcoded or substituted WAV files");
        var loader = new Harmony("KingdomGeneral.HeadlessTowerSkillStreams");
        var ogg = AccessTools.Method(typeof(AudioStreamOggVorbis), nameof(AudioStreamOggVorbis.LoadFromBuffer), [typeof(byte[])]);
        var simplify = AccessTools.Method(typeof(StringExtensions), nameof(StringExtensions.SimplifyPath), [typeof(string)]);
        loader.Patch(simplify, prefix: new HarmonyMethod(typeof(TowerSkillAudioChecks), nameof(FlatPath)));
        loader.Patch(ogg, prefix: new HarmonyMethod(typeof(TowerSkillAudioChecks), nameof(CaptureOgg)));
        try
        {
            var type = typeof(GeneralTowerSkillAudio).GetNestedType("SkillSound", BindingFlags.NonPublic)!;
            foreach (var entry in entries)
            {
                var id = entry.GetProperty("card_id").GetString()!;
                var variants = entry.GetProperty("variants").EnumerateArray().ToArray();
                Check(GeneralTowerSkillAudio.VariantCount(id) == variants.Length, "Complete sound group " + id);
                for (var i = 0; i < variants.Length; i++)
                {
                    var clip = variants[i][0]; var file = clip.GetProperty("resource_file").GetString()!;
                    var sound = (BaseLib.Audio.ModSound)Activator.CreateInstance(type, file)!;
                    DecoderInput = null; sound.GetOrLoadStream();
                    Check(DecoderInput is not null && Convert.ToHexString(SHA256.HashData(DecoderInput)).ToLowerInvariant() == clip.GetProperty("sha256").GetString(), "Actual constructor and embedded reader send original bytes to correct decoder");
                    Check(sound.File == "kingdomgeneral_tower_skill_" + file, "Independent AssetFile avoids playback ID resource lookup bug");
                    Check(DecoderInput!.AsSpan(0,4).SequenceEqual(file.EndsWith(".wav") ? "RIFF"u8 : "OggS"u8), "Correct original format header");
                    Check(GeneralTowerSkillAudio.ResourceName(id,i) == "KingdomGeneral.Assets.TowerSkillAudio."+file && GeneralTowerSkillAudio.Volume(id,i) == clip.GetProperty("volume").GetSingle(), "Original resource/volume route");
                }
            }
        }
        finally
        {
            loader.Unpatch(ogg,HarmonyPatchType.All,loader.Id);
            loader.Unpatch(simplify,HarmonyPatchType.All,loader.Id);
        }

        var harmony = new Harmony("KingdomGeneral.HeadlessTowerSkillAudio");
        var hook = AccessTools.Method(typeof(GeneralTowerSkillAudio), "PlayClip");
        harmony.Patch(hook, prefix: new HarmonyMethod(typeof(TowerSkillAudioChecks), nameof(Capture)));
        try
        {
            foreach (var entry in entries)
            {
                var id = entry.GetProperty("card_id").GetString()!;
                var model = ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralCard>().Single(c => c.DesignId == id);
                var variants = entry.GetProperty("variants").EnumerateArray().ToArray();
                foreach (var upgraded in new[] {false,true})
                foreach (var automatic in new[] {false,true})
                {
                    var (state,player,enemy) = SpellCombatChecks.MakeCombat();
                    enemy.SetMaxHpInternal(10000);enemy.SetCurrentHpInternal(10000);
                    var other = SpellCombatChecks.AddEnemy(state,10000);
                    await GeneralSoldierCmd.Summon(new ThrowingPlayerChoiceContext(),player,1);
                    await GeneralTowerCmd.Build(new ThrowingPlayerChoiceContext(),player,GeneralTowerKind.Archers,null);
                    var card = (GeneralCard)state.CreateCard(model,player); player.PlayerCombatState!.PlayPile.AddInternal(card);
                    for (var i = 0; i < 9; i++) player.PlayerCombatState.DrawPile.AddInternal(state.CreateCard(ModelDb.Card<GeneralStrike>(),player));
                    if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                    Requests.Clear(); _ = card.Description; _ = card.Title;
                    Check(Requests.Count == 0, "Descriptions/previews stay silent");
                    await Cast(card,enemy,automatic);
                    Check(Requests.SequenceEqual(Expected(variants[0])), "Real OnPlay once for manual/automatic base/upgrade " + id);
                    if (card.Type == CardType.Attack)
                        Check(enemy.CurrentHp+other.CurrentHp < 20000, "Attack damage still resolves");
                    if (id == "GENERAL_SWORD_THRUST") Check(enemy.GetPowerAmount<GeneralBleedPower>() == (upgraded?4:3), "Bleed effect unchanged");
                    if (id == "GENERAL_ROYAL_ARSENAL") Check(player.Creature.GetPowerAmount<GeneralKnowledgePower>() == (upgraded?100:50), "Knowledge effect unchanged");
                    Requests.Clear();await Cast(card,enemy,automatic,index:1);
                    Check(Requests.Count == 0, "Repeated resolution/multi-hit does not replay sound");
                    for (var i = 1; i <= variants.Length; i++)
                    {
                        Requests.Clear();GeneralTowerSkillAudio.PlayUpgrade(card,Play(card,enemy));
                        Check(Requests.SequenceEqual(Expected(variants[i%variants.Length])), "Listed sound variants loop, replays do not advance position");
                    }
                    // A new battle has new combat piles and card instances.
                    player.ResetCombatState();
                    var nextBattleCard = (GeneralCard)state.CreateCard(model,player);
                    player.PlayerCombatState!.PlayPile.AddInternal(nextBattleCard);
                    Requests.Clear();GeneralTowerSkillAudio.PlayUpgrade(nextBattleCard,Play(nextBattleCard,enemy));
                    Check(Requests.SequenceEqual(Expected(variants[0])), "New native combat resets presentation position");
                    var ally = SpellCombatChecks.MakePlayer(2); state.AddPlayer(ally);ally.ResetCombatState();
                    var allyCard = (GeneralCard)state.CreateCard(model,ally);ally.PlayerCombatState!.PlayPile.AddInternal(allyCard);
                    Requests.Clear();GeneralTowerSkillAudio.PlayUpgrade(allyCard,Play(allyCard,enemy));
                    Check(Requests.SequenceEqual(Expected(variants[0])), "Other player gets independent sequence");
                    player.Creature.SetCurrentHpInternal(0); Requests.Clear();GeneralTowerSkillAudio.PlayUpgrade(nextBattleCard,Play(nextBattleCard,enemy));
                    Check(Requests.Count == 0, "Dead owner stays silent");
                }
            }
            {
                var (state,player,enemy) = SpellCombatChecks.MakeCombat();
                foreach (var model in ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralCard>().Where(c => c.DesignId is "GENERAL_RAIN_OF_FIRE" or "GENERAL_GERALD" or "GENERAL_FROZEN_FRONT" or "GENERAL_BUILD_ARCHERS"))
                {
                    var card = (GeneralCard)state.CreateCard(model,player);player.PlayerCombatState!.PlayPile.AddInternal(card);
                    Requests.Clear();GeneralTowerSkillAudio.PlayUpgrade(card,Play(card,enemy));
                    Check(Requests.Count == 0, "Spells/heroes/towers outside skill-name scope stay silent");
                }
            }
        }
        finally { harmony.Unpatch(hook,HarmonyPatchType.All,harmony.Id);SpellCombatChecks.SetTurnState(null); }
        return count;
        void Check(bool passed,string reason) { if (!passed) throw new InvalidOperationException(reason); count++; }
    }
    private static CardPlay Play(GeneralCard card,Creature? target,bool automatic=false,int index=0) => new()
    {Card=card,Player=card.Owner,Target=target,Resources=default,IsAutoPlay=automatic,ResultPile=PileType.Discard,PlayIndex=index,PlayCount=2};
    private static Task Cast(GeneralCard card,Creature? target,bool automatic=false,int index=0) =>
        (Task)card.GetType().GetMethod("OnPlay",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(card,[new ThrowingPlayerChoiceContext(),Play(card,target,automatic,index)])!;
    private static IEnumerable<(string,float)> Expected(JsonElement variant) => variant.EnumerateArray().Select(c => (c.GetProperty("resource_file").GetString()!,c.GetProperty("volume").GetSingle()));
    private sealed class Selector : ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int minSelect, int maxSelect) => Task.FromResult(options.Take(maxSelect));
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options, IReadOnlyList<CardRewardAlternative> alternatives) => throw new NotSupportedException();
    }
    private static bool Capture(object __0) { Requests.Add(((string)__0.GetType().GetProperty("File")!.GetValue(__0)!, (float)__0.GetType().GetProperty("Volume")!.GetValue(__0)!)); return false; }
    private static bool CaptureOgg(byte[] __0,ref AudioStreamOggVorbis? __result) { DecoderInput=__0;__result=null;return false; }
    private static bool FlatPath(string __0,ref string __result) { __result=__0;return false; }
}

using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.CardPools;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Relics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.TestSupport;

internal static class BasicTowerAudioChecks
{
    private static readonly List<(string File, float Volume)> Requests = [];
    private static byte[]? DecoderInput;

    public static async Task<int> Run()
    {
        var count = 0;
        var assembly = typeof(GeneralBasicTowerAudio).Assembly;
        using var source = assembly.GetManifestResourceStream("KingdomGeneral.Assets.BasicTowerAudio.sources.json")!;
        using var document = JsonDocument.Parse(source);
        var entries = document.RootElement.EnumerateArray().ToArray();
        Check(entries.Length == 4 && entries.Sum(e => e.GetProperty("variants").GetArrayLength()) == 13, "Four original groups with thirteen voices");
        Check(assembly.GetManifestResourceNames().Count(n => n.StartsWith("KingdomGeneral.Assets.BasicTowerAudio.") && n.EndsWith(".ogg")) == 13, "Thirteen embedded original Oggs");
        var loader = new Harmony("KingdomGeneral.HeadlessBasicTowerStreams");
        var decoder = AccessTools.Method(typeof(AudioStreamOggVorbis), nameof(AudioStreamOggVorbis.LoadFromBuffer), [typeof(byte[])]);
        var simplify = AccessTools.Method(typeof(StringExtensions), nameof(StringExtensions.SimplifyPath), [typeof(string)]);
        loader.Patch(simplify, prefix: new HarmonyMethod(typeof(BasicTowerAudioChecks), nameof(FlatPath)));
        loader.Patch(decoder, prefix: new HarmonyMethod(typeof(BasicTowerAudioChecks), nameof(CaptureDecoder)));
        try
        {
            var type = typeof(GeneralBasicTowerAudio).GetNestedType("BasicTowerSound", BindingFlags.NonPublic)!;
            foreach (var entry in entries)
            {
                var kind = Enum.Parse<GeneralTowerKind>(entry.GetProperty("kind").GetString()!);
                var variants = entry.GetProperty("variants").EnumerateArray().ToArray();
                Check(GeneralBasicTowerAudio.VariantCount(kind) == variants.Length, "Complete original sequence");
                Check(entry.GetProperty("binding").GetString() == "sound_events.insert" && entry.GetProperty("inherited_levels").GetArrayLength() == 2, "II and III inherit verified I insert event");
                for (var i = 0; i < variants.Length; i++)
                {
                    var clip = variants[i][0]; var file = clip.GetProperty("resource_file").GetString()!;
                    var sound = (BaseLib.Audio.ModSound)Activator.CreateInstance(type, file)!;
                    DecoderInput = null; sound.GetOrLoadStream();
                    Check(DecoderInput is not null && Convert.ToHexString(SHA256.HashData(DecoderInput)).ToLowerInvariant() == clip.GetProperty("sha256").GetString(), "Actual constructor/loader sends exact embedded bytes to Vorbis decoder");
                    Check(sound.File == "kingdomgeneral_basic_tower_" + file, "Playback ID independent from AssetFile");
                    Check(DecoderInput!.AsSpan(0,4).SequenceEqual("OggS"u8) && DecoderInput.AsSpan().IndexOf("\u0001vorbis"u8) >= 0, "Original Vorbis header");
                    Check(GeneralBasicTowerAudio.ResourceName(kind,i,0) == "KingdomGeneral.Assets.BasicTowerAudio."+file && GeneralBasicTowerAudio.Volume(kind,i,0) == clip.GetProperty("volume").GetSingle(), "Resource and original volume route");
                }
            }
        }
        finally { loader.Unpatch(decoder,HarmonyPatchType.All,loader.Id); loader.Unpatch(simplify,HarmonyPatchType.All,loader.Id); }

        var harmony = new Harmony("KingdomGeneral.HeadlessBasicTowerAudio");
        var hook = AccessTools.Method(typeof(GeneralBasicTowerAudio), "PlayClip");
        harmony.Patch(hook, prefix: new HarmonyMethod(typeof(BasicTowerAudioChecks), nameof(Capture)));
        var context = new ThrowingPlayerChoiceContext();
        try
        {
            foreach (var entry in entries)
            {
                var kind = Enum.Parse<GeneralTowerKind>(entry.GetProperty("kind").GetString()!);
                var model = ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralActionCard>().Single(c => c.DesignId == entry.GetProperty("card_id").GetString());
                var variants = entry.GetProperty("variants").EnumerateArray().ToArray();
                foreach (var upgraded in new[] {false,true})
                foreach (var automatic in new[] {false,true})
                {
                    var (state,player,enemy) = SpellCombatChecks.MakeCombat();
                    var card = state.CreateCard(model,player); player.PlayerCombatState!.PlayPile.AddInternal(card);
                    for (var i = 0; i < 6; i++) player.PlayerCombatState.DrawPile.AddInternal(state.CreateCard(ModelDb.Card<GeneralStrike>(),player));
                    if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                    for (var level = 1; level <= 3; level++)
                    {
                        Requests.Clear(); await Cast(card,enemy,automatic);
                        Check(Requests.SequenceEqual(Expected(variants[level-1])), "Actual ordinary card construction/upgrade sound " + kind + level);
                        Check(GeneralTowerCmd.Get(player,kind)?.Level == level, "Card effects still build exactly one level");
                    }
                    Requests.Clear(); await Cast(card,enemy,automatic);
                    Check(Requests.Count == 0, "Capped tower does not emit false build sound");
                }
                // Repeated resolution still builds, but does not replay one card's sound.
                {
                    var (state,player,enemy) = SpellCombatChecks.MakeCombat();
                    var card = state.CreateCard(model,player); player.PlayerCombatState!.PlayPile.AddInternal(card);
                    for (var i = 0; i < 6; i++) player.PlayerCombatState.DrawPile.AddInternal(state.CreateCard(ModelDb.Card<GeneralStrike>(),player));
                    Requests.Clear(); await Cast(card,enemy); await Cast(card,enemy,index:1);
                    Check(Requests.Count == 1 && GeneralTowerCmd.Get(player,kind)?.Level == 2, "Replay keeps effects and suppresses duplicate audio");
                    var construction = state.CreateCard(ModelDb.Card<GeneralEstablishLine>(),player);
                    player.PlayerCombatState.PlayPile.AddInternal(construction);
                    using (MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new Selector(kind))) await Cast(construction,null);
                    Check(Requests.SequenceEqual(Expected(variants[0]).Concat(Expected(variants[1]))), "Confirmed III choice continues ordinary-card sequence, plays once");
                }
                {
                    var (state,player,_) = SpellCombatChecks.MakeCombat();
                    var construction = state.CreateCard(ModelDb.Card<GeneralEstablishLine>(),player);
                    player.PlayerCombatState!.PlayPile.AddInternal(construction);
                    for (var level = 1; level <= 3; level++)
                    {
                        Requests.Clear(); var choices = GeneralTowerCmd.Choices(player);
                        _ = choices.Single(c => c.Kind == kind).Card.Title;
                        Check(Requests.Count == 0, "Opening/inspecting choice cards stays silent");
                        using (MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new Selector(kind))) await Cast(construction,null);
                        Check(Requests.SequenceEqual(Expected(variants[level-1])) && GeneralTowerCmd.Get(player,kind)?.Level == level, "Actual I-III selector sound on confirmed construction");
                    }
                }
                {
                    var (state,player,_) = SpellCombatChecks.MakeCombat();
                    var relic = (GeneralElynieTear)ModelDb.Relic<GeneralElynieTear>().ToMutable(); player.AddRelicInternal(relic);
                    Requests.Clear();
                    using (MegaCrit.Sts2.Core.CardSelection.CardSelectorStack.SetTestSelector(new Selector(kind)))
                        await relic.BeforeSideTurnStart(context,CombatSide.Player,[player.Creature],state);
                    Check(Requests.SequenceEqual(Expected(variants[0])), "Starter's actual I choice plays the same original event");
                }
                {
                    var (state,player,enemy) = SpellCombatChecks.MakeCombat();
                    var branch = kind switch { GeneralTowerKind.Archers => GeneralTowerBranch.Rangers,
                        GeneralTowerKind.Barracks => GeneralTowerBranch.HolyOrder, GeneralTowerKind.Mages => GeneralTowerBranch.Sorcerer,
                        _ => GeneralTowerBranch.Tesla };
                    await GeneralTowerCmd.SelectBranch(context,player,branch,null);
                    await GeneralTowerCmd.Build(context,player,kind,null);
                    await GeneralTowerCmd.Build(context,player,kind,null);
                    var card = state.CreateCard(model,player); player.PlayerCombatState!.PlayPile.AddInternal(card);
                    player.PlayerCombatState.DrawPile.AddInternal(state.CreateCard(ModelDb.Card<GeneralStrike>(),player));
                    Requests.Clear(); await Cast(card,enemy);
                    Check(GeneralTowerCmd.Get(player,kind)?.Level == 4 && Requests.SequenceEqual(Expected(variants[0])), "Ordinary card retains its original basic-tower sound when upgrading an unlocked IV");
                }
                {
                    var (state,player,_) = SpellCombatChecks.MakeCombat();
                    var ally = SpellCombatChecks.MakePlayer(2);state.AddPlayer(ally);ally.ResetCombatState();
                    Requests.Clear(); GeneralBasicTowerAudio.PlayBuild(player,kind);
                    var first = Requests.Single();
                    for (var i = 1; i <= variants.Length; i++)
                    { Requests.Clear(); GeneralBasicTowerAudio.PlayBuild(player,kind); Check(Requests.SequenceEqual(Expected(variants[i%variants.Length])), "Original listed sequence loops"); }
                    Requests.Clear(); GeneralBasicTowerAudio.PlayBuild(ally,kind);
                    Check(Requests.Single() == first, "Other player has independent position");
                    player.ResetCombatState();Requests.Clear();GeneralBasicTowerAudio.PlayBuild(player,kind);
                    Check(Requests.Single() == first, "New native combat resets position");
                    player.Creature.SetCurrentHpInternal(0);Requests.Clear();GeneralBasicTowerAudio.PlayBuild(player,kind);
                    Check(Requests.Count == 0, "Dead player cannot emit construction audio");
                }
            }
            var (_,owner,_) = SpellCombatChecks.MakeCombat();
            Requests.Clear(); await GeneralTowerCmd.Build(context,owner,GeneralTowerKind.Archers,null);
            Check(Requests.Count == 0, "Direct construction such as a potion does not duplicate card/choice sound");
        }
        finally { harmony.Unpatch(hook,HarmonyPatchType.All,harmony.Id); SpellCombatChecks.SetTurnState(null); }
        return count;
        void Check(bool passed,string reason) { if (!passed) throw new InvalidOperationException(reason); count++; }
    }
    private static Task Cast(CardModel card, Creature? target, bool automatic = false, int index = 0) =>
        (Task)card.GetType().GetMethod("OnPlay",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(card,
            [new ThrowingPlayerChoiceContext(),new CardPlay { Card=card,Player=card.Owner,Target=target,Resources=default,
                IsAutoPlay=automatic,ResultPile=PileType.Discard,PlayIndex=index,PlayCount=2 }])!;
    private static IEnumerable<(string,float)> Expected(JsonElement variant) => variant.EnumerateArray().Select(c => (c.GetProperty("resource_file").GetString()!,c.GetProperty("volume").GetSingle()));
    private static bool Capture(object __0) { Requests.Add(((string)__0.GetType().GetProperty("File")!.GetValue(__0)!, (float)__0.GetType().GetProperty("Volume")!.GetValue(__0)!)); return false; }
    private static bool CaptureDecoder(byte[] __0,ref AudioStreamOggVorbis? __result) { DecoderInput=__0;__result=null;return false; }
    private static bool FlatPath(string __0,ref string __result) { __result=__0;return false; }
    private sealed class Selector(GeneralTowerKind kind) : ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options,int minSelect,int maxSelect) => Task.FromResult<IEnumerable<CardModel>>([options.Single(c => ((GeneralCard)c).DesignId == "GENERAL_BUILD_" + (kind switch {GeneralTowerKind.Archers => "ARCHERS",GeneralTowerKind.Barracks => "BARRACKS",GeneralTowerKind.Mages => "MAGES",_ => "ARTILLERY"}))]);
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options,IReadOnlyList<CardRewardAlternative> alternatives) => throw new NotSupportedException();
    }
}

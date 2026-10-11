using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using BaseLib.Abstracts;
using Godot;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.CardPools;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

internal static class BasicTowerPortraitChecks
{
    public static async Task<int> Run()
    {
        var assembly = typeof(GeneralBasicTowerPortraits).Assembly;
        using var manifest = assembly.GetManifestResourceStream("KingdomGeneral.Assets.BasicTowerPortraits.sources.json")!;
        using var data = JsonDocument.Parse(manifest);
        var entries = data.RootElement.EnumerateArray().ToArray();
        var cache = (Dictionary<string, Texture2D>)AccessTools.Field(typeof(GeneralBasicTowerPortraits), "Textures").GetValue(null)!;
        var ivCache = (Dictionary<string, Texture2D>)AccessTools.Field(typeof(GeneralTowerPortraits), "Textures").GetValue(null)!;
        var getter = AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.Portrait));
        var harmony = new Harmony("KingdomGeneral.HeadlessBasicTowerPortraits");
        harmony.CreateClassProcessor(typeof(CustomCardModel).Assembly.GetType("BaseLib.Abstracts.CustomCardPortrait", true)!).Patch();
        var checks = 0;
        try
        {
            Check(entries.Length == 12 && entries.Select(e => e.GetProperty("card_id").GetString()).Distinct().Count() == 4,
                "Twelve images cover four ordinary construction cards, not twelve extra catalog cards");
            foreach (var entry in entries)
            {
                var asset = entry.GetProperty("asset_id").GetString()!;
                using var stream = assembly.GetManifestResourceStream("KingdomGeneral.Assets.BasicTowerPortraits." + entry.GetProperty("file").GetString())!;
                using var memory = new MemoryStream(); stream.CopyTo(memory); var bytes = memory.ToArray();
                var size = entry.GetProperty("size").EnumerateArray().Select(x => x.GetInt32()).ToArray();
                Check(bytes.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})
                    && BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4)) == size[0]
                    && BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4)) == size[1]
                    && Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant() == entry.GetProperty("sha256").GetString(),
                    "Embedded PNG matches original encyclopedia crop " + asset);
                cache.Add(asset, Dummy());
            }
            var cards = ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralCard>().ToArray();
            var builders = cards.Where(c => GeneralBasicTowerPortraits.HasPortrait(c.DesignId)).ToArray();
            Check(cards.Length == 99 && builders.Length == 4, "Catalog count and artwork whitelist");
            foreach (var canonical in builders)
            foreach (var upgraded in new[] { false, true })
            {
                var card = (GeneralCard)canonical.ToMutable();
                if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                var asset = card.DesignId["GENERAL_BUILD_".Length..] + "_1";
                Check(card.ConstructionChoiceLevel == 0 && ReferenceEquals(card.CustomPortrait, cache[asset]), "Ordinary base/upgrade uses I " + card.DesignId);
                Check(ReferenceEquals(getter.Invoke(card, null), cache[asset]), "BaseLib native portrait uses I");
            }
            var context = new ThrowingPlayerChoiceContext();
            foreach (var kind in Enum.GetValues<GeneralTowerKind>())
            {
                var (_,player,_) = SpellCombatChecks.MakeCombat();
                for (var level = 1; level <= 3; level++)
                {
                    var choice = (GeneralCard)GeneralTowerCmd.Choices(player).Single(c => c.Kind == kind).Card;
                    var asset = choice.DesignId["GENERAL_BUILD_".Length..] + "_" + level;
                    Check(choice.ConstructionChoiceLevel == level && ReferenceEquals(choice.CustomPortrait, cache[asset]), "Actual choices route tower/target level " + kind + level);
                    Check(ReferenceEquals(getter.Invoke(choice, null), cache[asset]), "Native choice portrait follows level");
                    Check(GeneralTechnologyPortraits.NeedsBackdrop(choice), "Construction illustration retains backing");
                    await GeneralTowerCmd.Build(context,player,kind,null);
                }
                Check(!GeneralTowerCmd.Choices(player).Any(c => c.Kind == kind), "Max III remains unavailable without unlock");
            }
            foreach (var branchCard in cards.OfType<GeneralTowerCard>())
            {
                ivCache.Add(branchCard.DesignId, Dummy());
                var (_,player,_) = SpellCombatChecks.MakeCombat();
                await GeneralTowerCmd.SelectBranch(context,player,branchCard.Branch,null);
                while (GeneralTowerCmd.Get(player,branchCard.Branch.Kind())!.Level < 3)
                    await GeneralTowerCmd.Build(context,player,branchCard.Branch.Kind(),null);
                var choice = (GeneralCard)GeneralTowerCmd.Choices(player).Single(c => c.Kind == branchCard.Branch.Kind()).Card;
                Check(choice.ConstructionChoiceLevel == 4 && ReferenceEquals(choice.CustomPortrait,ivCache[branchCard.DesignId]), "IV choice reuses selected branch " + branchCard.DesignId);
                Check(ReferenceEquals(getter.Invoke(choice,null),ivCache[branchCard.DesignId]), "Native IV route");
            }
            Check(builders.All(c => c.ConstructionChoiceLevel == 0), "Choices never mutate canonical card art level");
        }
        finally
        {
            cache.Clear(); ivCache.Clear(); harmony.Unpatch(getter,HarmonyPatchType.All,harmony.Id);
            SpellCombatChecks.SetTurnState(null);
        }
        return checks;
        void Check(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); checks++; }
    }
    private static ImageTexture Dummy()
    { var value = (ImageTexture)RuntimeHelpers.GetUninitializedObject(typeof(ImageTexture)); GC.SuppressFinalize(value); return value; }
}

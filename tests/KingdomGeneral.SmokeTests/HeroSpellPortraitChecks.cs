using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using System.Runtime.CompilerServices;
using BaseLib.Abstracts;
using Godot;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.CardPools;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

internal static class HeroSpellPortraitChecks
{
    public static int Run()
    {
        var assembly = typeof(GeneralHeroSpellPortraits).Assembly;
        using var manifest = assembly.GetManifestResourceStream("KingdomGeneral.Assets.HeroSpellPortraits.sources.json")!;
        using var data = JsonDocument.Parse(manifest);
        var entries = data.RootElement.EnumerateArray().ToDictionary(e => e.GetProperty("card_id").GetString()!);
        if (entries.Count != 14 || entries.Values.Select(e => e.GetProperty("game").GetInt32()).Distinct().Count() != 5)
            throw new InvalidOperationException("Hero skill/spell artwork coverage changed without updating the source audit.");
        var cache = (Dictionary<string, Texture2D>)AccessTools.Field(typeof(GeneralHeroSpellPortraits), "Textures").GetValue(null)!;
        var harmony = new Harmony("KingdomGeneral.HeadlessHeroSpellPortraits");
        var getter = AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.Portrait));
        harmony.CreateClassProcessor(typeof(CustomCardModel).Assembly.GetType("BaseLib.Abstracts.CustomCardPortrait", true)!).Patch();
        var checks = 0;
        try
        {
            foreach (var (id, entry) in entries)
            {
                using var stream = assembly.GetManifestResourceStream("KingdomGeneral.Assets.HeroSpellPortraits." + entry.GetProperty("file").GetString())
                    ?? throw new InvalidOperationException("Missing hero skill/spell image: " + id);
                using var buffer = new MemoryStream(); stream.CopyTo(buffer); var bytes = buffer.ToArray();
                var size = entry.GetProperty("size").EnumerateArray().Select(n => n.GetInt32()).ToArray();
                if (!bytes.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})
                    || BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4)) != size[0]
                    || BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4)) != size[1]
                    || Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant() != entry.GetProperty("sha256").GetString())
                    throw new InvalidOperationException("Tower skill image differs from original atlas crop: " + id);
                var dummy = (ImageTexture)RuntimeHelpers.GetUninitializedObject(typeof(ImageTexture));
                GC.SuppressFinalize(dummy); cache.Add(id,dummy); checks++;
            }
            var cards = ModelDb.CardPool<GeneralCardPool>().AllCards.OfType<GeneralCard>().ToArray();
            if (cards.Length != 99) throw new InvalidOperationException("Unexpected General catalog size.");
            foreach (var canonical in cards)
            {
                if (GeneralHeroSpellPortraits.HasPortrait(canonical.DesignId) != entries.ContainsKey(canonical.DesignId))
                    throw new InvalidOperationException("Artwork manifest/route mismatch: " + canonical.DesignId);
                foreach (var upgraded in new[] { false, true })
                {
                    var card = (GeneralCard)canonical.ToMutable();
                    if (upgraded) { card.UpgradeInternal(); card.FinalizeUpgradeInternal(); }
                    if (entries.ContainsKey(card.DesignId))
                    {
                        if (!ReferenceEquals(card.CustomPortrait, cache[card.DesignId])
                            || !ReferenceEquals(getter.Invoke(card,null),cache[card.DesignId]))
                            throw new InvalidOperationException("Native/BaseLib portrait did not reach hero skill/spell image: " + card.DesignId);
                        checks += 2;
                    }
                    else if (card is not GeneralHeroCard && !GeneralTechnologyPortraits.HasPortrait(card.DesignId) && !GeneralTowerSkillPortraits.HasPortrait(card.DesignId) && !GeneralTowerPortraits.HasPortrait(card.DesignId) && !GeneralBasicTowerPortraits.HasPortrait(card.DesignId) && !GeneralSupplementalPortraits.HasPortrait(card.DesignId) && card.CustomPortrait != null)
                        throw new InvalidOperationException("Unrelated card received hero skill/spell artwork: " + card.DesignId);
                    checks++;
                }
            }
            if (!Harmony.GetPatchInfo(AccessTools.Method(typeof(NCard),"UpdatePortrait")).Postfixes
                .Any(p => p.PatchMethod.DeclaringType == typeof(GeneralTechnologyPortraits)))
                throw new InvalidOperationException("Hero skill/spell artwork aspect fitting is not registered.");
            checks++;
        }
        finally { cache.Clear(); harmony.Unpatch(getter,HarmonyPatchType.All,harmony.Id); }
        return checks;
    }
}

using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Soldiers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

internal static class SoldierAnimationChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        void Check(bool value, string why) { cases++; if (!value) throw new InvalidOperationException(why); }
        var species = new[] { typeof(GeneralMilitia), typeof(GeneralFootman), typeof(GeneralKnight), typeof(GeneralPaladin),
            typeof(GeneralBarbarian), typeof(GeneralBladeSinger), typeof(GeneralDesertWarrior), typeof(GeneralGargoyle) };
        Check(GeneralSoldierAnimations.Assets.Count == 9, "Eight original bodies and one holy strike effect.");
        foreach (var (key, asset) in GeneralSoldierAnimations.Assets)
        {
            var bytes = GeneralSoldierAnimations.ReadResource(asset.File);
            Check(bytes.AsSpan(0,8).SequenceEqual(new byte[] { 137,80,78,71,13,10,26,10 }), "Real embedded PNG: " + key);
            Check(Convert.ToHexString(SHA256.HashData(bytes)).Equals(asset.Sha256, StringComparison.OrdinalIgnoreCase), "Embedded sheet matches source hash: " + key);
            var w = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4)); var h = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4));
            Check(asset.Fps == 30 && asset.DisplayScale > 0, "Original frame rate/readable body size: " + key);
            foreach (var frame in asset.Frames)
                Check(frame.Rect is [>=0,>=0,>0,>0] r && r[0]+r[2]<=w && r[1]+r[3]<=h && r[2]==asset.Canvas[0] && r[3]==asset.Canvas[1], "Restored frame canvas is in sheet: " + key);
            foreach (var (name, clip) in asset.Animations)
            {
                Check(clip.Indices.Length > 0 && clip.Indices.All(i => i>=0 && i<asset.Frames.Length), "Every clip frame is present: " + key + name);
                Check(clip.Loop == (name == "idle"), "Only idle loops: " + key + name);
            }
        }
        Check(GeneralSoldierAnimations.Assets["Paladin"].Animations["holystrike"].Indices.Length == 29, "Original holystrike 31-59, not normal sword swing.");
        Check(GeneralSoldierAnimations.Assets["HolyStrike"].Animations["effect"].Indices.Length == 12, "Original holystrike ground decal 1-12.");
        Check(GeneralSoldierAnimations.AttackClip("Paladin",0)=="attack" && GeneralSoldierAnimations.AttackClip("Paladin",1)=="attack2" && GeneralSoldierAnimations.AttackClip("Paladin",2)=="attack", "Paladin original normal attacks rotate without RNG.");
        Check(GeneralSoldierAnimations.AttackClip("BladeSinger",2)=="attack3", "Blade singer third original sword animation included.");
        var summon = typeof(GeneralSoldierCmd).GetMethod("SummonSpecies", BindingFlags.Static|BindingFlags.NonPublic)!;
        foreach (var type in species)
        {
            var (_, player, enemy) = SpellCombatChecks.MakeCombat();
            var context = new ThrowingPlayerChoiceContext();
            var soldier = await (Task<Creature?>)summon.MakeGenericMethod(type).Invoke(null, new object[] { context, player })!;
            var model = (GeneralSoldier)soldier!.Monster!;var key = GeneralSoldierAnimations.Key(model);
            Check(model.CustomVisualPath is null, "No Ironclad scene remains: " + key);
            Check(!model.AssetPaths.Any(path => path.Contains("creature_visuals/")), "Runtime bodies do not preload missing default scenes: " + key);
            Check(model.HasDeathAnimLengthOverride && model.DeathAnimLengthOverride > 0, "Native no-Spine death waits for original clip: " + key);
            var hp = enemy.CurrentHp;
            await GeneralSoldierCmd.Attack(context,soldier,enemy);
            Check(hp-enemy.CurrentHp == model.AttackDamage*model.AttackHits, "Actual command retains one/two damage events in no-render mode: " + key);
            Check(soldier.PetOwner==player, "Artwork does not change pet ownership: " + key);
        }
        return cases;
    }
}

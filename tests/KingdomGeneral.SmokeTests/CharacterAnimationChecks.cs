using System.Buffers.Binary;
using System.Security.Cryptography;
using BaseLib.Abstracts;
using HarmonyLib;
using KingdomGeneral.Characters;
using KingdomGeneral.Mechanics;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

public static class CharacterAnimationChecks
{
    public static int Run()
    {
        var cases = 0;
        void Check(bool value, string reason)
        {
            if (!value) throw new InvalidOperationException("General character animation: " + reason);
            cases++;
        }
        var data = GeneralCharacterAnimations.Assets;
        Check(data.MasterSha256 == "ee31f81f2720e32c21ed1fdfae9646aeac78f404c6c0f9f2f63303c8661e92ee", "approved master identity");
        Check(data.Entries.Length == 7 && data.DisplayScale == 0.9f, "seven sequences, constant display scale");
        var expected = new Dictionary<string, (float Fps, bool Loop)>
        {
            ["idle_loop"] = (12, true), ["low_health_loop"] = (10, true), ["attack"] = (20, false),
            ["cast"] = (16, false), ["hurt"] = (24, false), ["die"] = (10, false), ["relaxed_loop"] = (12, true)
        };
        foreach (var clip in data.Entries)
        {
            var raw = GeneralCharacterAnimations.ReadResource(clip.File);
            Check(Convert.ToHexStringLower(SHA256.HashData(raw)) == clip.Sha256, "actual embedded atlas hash: " + clip.Id);
            Check(BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(16, 4)) == 2560
                && BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(20, 4)) == 1536, "real atlas dimensions: " + clip.Id);
            Check(clip.Rects.Length == 12 && clip.Pivot.SequenceEqual(new[] { 320, 464 }), "complete registered sequence: " + clip.Id);
            Check((clip.Fps, clip.Loop) == expected[clip.Id], "approved speed/loop: " + clip.Id);
            for (var i = 0; i < 12; i++)
                Check(clip.Rects[i].SequenceEqual(new[] { i % 4 * 640, i / 4 * 512, 640, 512 }), "frame order: " + clip.Id + i);
        }
        var model = ModelDb.Character<General>();
        Check(model.AttackAnimDelay == data.Entries.Single(c => c.Id == "attack").ImpactFrame / 20f, "damage aligned to downstroke frame");
        Check(model.CastAnimDelay == data.Entries.Single(c => c.Id == "cast").ImpactFrame / 16f, "cast aligned to command frame");
        Check(model.DeathAnimTime == data.Entries.Single(c => c.Id == "die").Duration, "BaseLib waits full death clip");
        Check(typeof(General).GetMethod(nameof(CustomCharacterModel.CreateCustomVisuals))!.DeclaringType == typeof(General), "actual BaseLib visual factory override");
        var state = new GeneralCharacterAnimationState();
        Check(state.Trigger("Idle", 75, 75) && state.Clip == "idle_loop", "normal initial idle");
        Check(state.RefreshHealth(18, 75) && state.Clip == "low_health_loop", "HP falls below25%");
        Check(state.RefreshHealth(19, 75) && state.Clip == "idle_loop", "healing exits low idle");
        Check(state.Trigger("Idle", 25, 100) && state.Clip == "low_health_loop", "exact25% boundary");
        foreach (var trigger in new[] { "Attack", "Cast", "PowerUp", "Hit" })
        {
            Check(state.Trigger(trigger, 75, 75), "native trigger: " + trigger);
            Check(!state.RefreshHealth(10, 75), "HP change does not interrupt one-shot: " + trigger);
            Check(state.Finish(10, 75) && state.Clip == "low_health_loop", "one-shot returns according to current HP: " + trigger);
        }
        Check(state.Trigger("Attack", 75, 75) && state.Trigger("Hit", 75, 75) && state.Clip == "hurt", "hit interrupts attack");
        Check(state.Trigger("Cast", 75, 75) && state.Trigger("Attack", 75, 75) && state.Clip == "attack", "next card interrupts cast recovery");
        Check(state.Trigger("Dead", 0, 75) && state.Dead && !state.Finish(0, 75), "death terminal, no idle at finish");
        foreach (var trigger in new[] { "Attack", "Hit", "Cast", "PowerUp", "Relaxed", "Idle", "Revive" })
            Check(!state.Trigger(trigger, 0, 75) && state.Dead, "dead body cannot resume: " + trigger);
        Check(state.Trigger("Revive", 50, 75) && state.Clip == "idle_loop", "revive fade callback restores idle");
        Check(state.Trigger("Relaxed", 50, 75) && state.Clip == "relaxed_loop" && !state.Finish(50, 75), "relaxed loops without premature idle");
        Check(state.Trigger("Idle", 50, 75) && state.Clip == "idle_loop", "leaving relaxed state");
        Check(!state.Trigger("unknown_other_character_trigger", 50, 75), "unknown triggers do not guess or crash");
        var harmony = new Harmony("KingdomGeneral.CharacterAnimationChecks");
        GeneralCharacterAnimations.Register(harmony);
        foreach (var (type, method) in new[]
        {
            (typeof(NCreature), "_Ready"), (typeof(NCreature), "SetAnimationTrigger"), (typeof(NCreature), "StartDeathAnim"),
            (typeof(NCreature), "ImmediatelySetIdle"), (typeof(NCreature), "AnimTempRevive"), (typeof(NCreature), "GetCurrentAnimationLength"),
            (typeof(NCreature), "GetCurrentAnimationTimeRemaining"), (typeof(NCreatureVisuals), "IsPlayingHurtAnimation"),
            (typeof(NCreatureVisuals), "IsPlayingIdleAnimation"), (typeof(Hook), "BeforeCardPlayed"), (typeof(NCreature), "OnCombatEnded")
        })
            Check(Harmony.GetPatchInfo(AccessTools.Method(type, method))!.Owners.Contains(harmony.Id), "actual installed adapter: " + method);
        var dependencyPatch = typeof(CustomCharacterModel).Assembly.GetType("BaseLib.Patches.UI.CustomAnimationPatch", true)!;
        harmony.CreateClassProcessor(dependencyPatch).Patch();
        Check(Harmony.GetPatchInfo(AccessTools.Method(typeof(NCreature), "StartDeathAnim"))!.Postfixes.Any(p => p.PatchMethod.DeclaringType == dependencyPatch), "dependency death duration adapter");
        foreach (var name in new[] { "SetAnimationTrigger", "AnimTempRevive" })
        {
            var prefixes = Harmony.GetPatchInfo(AccessTools.Method(typeof(NCreature), name))!.Prefixes;
            var own = prefixes.Single(p => p.owner == harmony.Id && p.PatchMethod.DeclaringType!.DeclaringType == typeof(GeneralCharacterAnimations));
            Check(own.priority == Priority.First && prefixes.Any(p => p.PatchMethod.DeclaringType == dependencyPatch && p.priority < own.priority), "General adapter precedes generic dependency handler: " + name);
        }
        harmony.UnpatchAll(harmony.Id);
        return cases;
    }
}

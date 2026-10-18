using System.Buffers.Binary;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using HarmonyLib;
using KingdomGeneral.Cards;
using KingdomGeneral.Cards.Models;
using KingdomGeneral.Mechanics;
using KingdomGeneral.Monsters;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

internal static class CombatEffectChecks
{
    public static async Task<int> Run()
    {
        var cases = 0;
        void Check(bool condition, string why) { cases++; if (!condition) throw new InvalidOperationException(why); }
        Check(GeneralCombatEffects.Routes.Count == 21, "21 unique active skill/spell cards; overlapping cards resolve only once.");
        Check(GeneralCombatEffects.Assets.Count == 99, "99 decoded effect assets including source-correct eagle, Elora and DWAARP layers.");
        Check(GeneralCombatEffects.Routes["GENERAL_CLEAR_STRAGGLERS"].Target == "enemies", "Shrapnel is an all-enemy attack.");
        Check(GeneralCombatEffects.Routes["GENERAL_DRAGON_BREATH"].Target == "enemies" && GeneralCombatEffects.Routes["GENERAL_ICE_LANCE"].Target == "selected", "Storm targets every enemy; winter keeps its selected enemy.");
        Check(GeneralCombatEffects.Routes["GENERAL_THUNDER_STRIKE"].Target == "resolved", "Random lightning waits for the native resolved target; no extra RNG.");
        foreach (var excluded in new[] { "GENERAL_SHIELD_BASH", "GENERAL_SCOUT_REPORT", "GENERAL_ROYAL_ARSENAL", "GENERAL_TACTICAL_RETREAT", "GENERAL_REINFORCEMENTS" })
            Check(!GeneralCombatEffects.Routes.ContainsKey(excluded) && GeneralCombatEffects.Excluded.ContainsKey(excluded), "User exclusion: " + excluded);
        foreach (var (id, route) in GeneralCombatEffects.Routes)
        {
            Check(route.Effects.All(GeneralCombatEffects.Assets.ContainsKey), "All card routes load real embedded animation: " + id);
            Check(route.Sequence.Length is >0 and <=600 && route.Repeat is >=1 and <=5 && route.Gap is >=0 and <=.3f, "Bounded card sequence: " + id);
        }
        var rain=GeneralCombatEffects.Routes["GENERAL_RAIN_OF_FIRE"];
        var rainPlan=GeneralCombatEffects.Plan(rain,1);
        Check(rain.Target=="enemyArea" && rainPlan.Count(e=>e.Cue.Effect=="Fireball")==10, "Rain emits a complete ten-meteor cast independent of enemy count.");
        Check(rainPlan.Where(e=>e.Cue.Effect=="FireballHit").Max(e=>e.At)>1 && GeneralCombatEffects.CardWait(rain,1)<3,"Rain speeds up but retains ten landings before lethal gameplay resolution.");
        foreach(var cue in rain.Sequence.Where(c=>c.Effect is "Fireball" or "FireballTrail"))
        {
            var point=new Godot.Vector2(1530,780);
            var start=GeneralCombatEffects.ProjectileStart(cue,point,point,null,rain.VisualScale);
            Check(cue.Origin=="verticalSky" && start.X==point.X && start.Y<point.Y && cue.Arc==0,"Rain meteors and trails descend vertically to the shared landing point.");
        }
        Check(rain.Sequence.All(c=>c.SourceScale==2.2f),"All rain layers retain KR1 relative proportions.");
        Check(rain.Sequence.Count(c=>c.Effect=="FireballTrail")==290,"Continuous 60Hz source particles.");
        var falling=rain.Sequence.First(c=>c.Effect=="Fireball");
        Check(GeneralCombatEffects.TravelFraction(falling,0)==0 && GeneralCombatEffects.TravelFraction(falling,1)==1,"Native flight normalized endpoints.");
        Check(GeneralCombatEffects.TravelFraction(falling,.1f)<.1f,"Native acceleration replaces uniform fall.");
        var firstStep=GeneralCombatEffects.TravelFraction(falling,1f/15)*215;
        Check(Math.Abs(firstStep-11)<.001f,"Rain must travel 11 source pixels in its first 30Hz step; no arbitrary normalized 0.8s path.");
        var center=new Godot.Vector2(1500,600);var feet=new Godot.Vector2(1500,850);
        foreach(var c in GeneralCombatEffects.Routes["GENERAL_RUNE_SHIELD"].Sequence.Where(c=>c.Effect!="RoyalConfettiRun"))
            Check(GeneralCombatEffects.EffectPoint(c,center,feet,1.5f,120,[]).Y==feet.Y,"King, rug and buff share the actual foot point.");
        var soulRoute=GeneralCombatEffects.Routes["GENERAL_SOUL_IMPACT"];
        foreach(var c in soulRoute.Sequence.Where(c=>c.Effect=="SoulFall"))
            Check(GeneralCombatEffects.EffectPoint(c,center,feet,2,120,[]).Y==feet.Y,"Soul beam endpoint is ground, not creature center.");
        Check(soulRoute.Controller=="kr4SoulImpact","Actual runtime uses the inspected native-controller port.");
        var soulPlan=GeneralSoulImpactEffects.Plan(17);
        Check(soulPlan.Where(s=>!s.Echo).Select(s=>s.At).OrderBy(x=>x).SequenceEqual(new[]{0f,.8f,.8f,1.2f,1.6f,2.4f}),"Four original main rays and two single-ray storms.");
        foreach(var echo in soulPlan.Where(s=>s.Echo))
            Check(Math.Abs(echo.At-soulPlan.Single(s=>!s.Echo && s.PositionKey==echo.PositionKey).At-1)<.0001f,"Echo repeats the same position one second later, without recursive echo.");
        Check(soulPlan.SequenceEqual(GeneralSoulImpactEffects.Plan(17)),"Cosmetic schedule is reproducible without gameplay RNG.");
        var echoCount=Enumerable.Range(0,256).Sum(seed=>GeneralSoulImpactEffects.Plan(seed).Count(s=>s.Echo));
        Check(echoCount is >300 and <470,"Native independent 25% echo chance, not a guaranteed additional barrage.");
        Check(GeneralCombatEffects.Assets["SoulSpiritTrail"].Frames.Length==1,"Native static bolt particle, not an unrelated animated particle.");
        foreach(var sign in new[]{-1,1})
        foreach(var jitter in new[]{-100f,0f,100f})
        foreach(var target in new[]{new Godot.Vector2(20,-20),new Godot.Vector2(150,-60),new Godot.Vector2(-150,-60)})
        {
            var motion=new GeneralSoulImpactEffects.Motion(Godot.Vector2.Zero,target,sign,jitter);
            Check(motion.Impulse.Y<=0,"Native always_up survives Cocos/Godot coordinate conversion.");
            for(var tick=0;tick<360 && !motion.Arrived;tick++)
            {
                motion.Step();
                Check(motion.Velocity.Length()<=5.0001f && float.IsFinite(motion.Position.X) && float.IsFinite(motion.Position.Y),"Force integration remains finite and respects original speed cap.");
            }
            Check(motion.Arrived && motion.Position==target,"Native steering reaches the existing target without a fixed .22s path.");
        }
        Check(!GeneralCombatEffects.Routes["GENERAL_RUNE_SHIELD"].Sequence.Any(c=>c.Effect=="RoyalConfettiRun"),"No royal cannon confetti after user request.");
        Check(falling.TravelTime==.3f && rain.PlaybackRate==1,"Only meteor travel is faster; spell clips and wave clock remain original rate.");
        var crossbow=GeneralCombatEffects.Routes["GENERAL_REPEATING_CROSSBOW"];
        foreach(var distance in new[]{180f,600f,1200f})
        {
            var end=new Godot.Vector2(distance,0);
            var plan=GeneralCombatEffects.ResolvePlan(crossbow,2,end,end,Godot.Vector2.Zero,120,[]);
            var bolt=plan.First(s=>s.Cue.Effect=="CrossbowBolt");
            var hit=plan.First(s=>s.Cue.Effect=="BulletHit");
            Check(Math.Abs(bolt.Cue.TravelTime-distance/(600*crossbow.VisualScale))<.0001f,"Original crossbow speed, not fixed arbitrary flight duration.");
            Check(Math.Abs(hit.At-bolt.Cue.TravelTime)<.0001f,"Hit callback follows actual arrival.");
            Check(crossbow.Sequence[0].TravelTime==16f/30,"Resolving cast geometry cannot mutate shared route.");
        }
        var column=GeneralCombatEffects.Routes["GENERAL_HELLFIRE_PILLAR"];
        Check(column.Sequence.Count(c=>c.LineFraction>=0)==6 && column.Sequence.Where(c=>c.LineFraction>=0).All(c=>c.TravelTime==0 && c.Ground),"Six stationary ground torches, no invented flying particle.");
        Check(GeneralCombatEffects.Routes.Values.All(r=>r.OriginalSpeed && r.PlaybackRate==1),"Source clocks remain uncompressed across all active routes.");
        Check(Math.Abs(GeneralSoulImpactEffects.BeamWidth(.2f)-.5f)<.001f && Math.Abs(GeneralSoulImpactEffects.BeamWidth(.4f)-1.6f)<.001f,"Native beam width keyframes retain .2-second source action speed.");
        foreach(var (id,route) in GeneralCombatEffects.Routes)
        {
            var plan=GeneralCombatEffects.Plan(route,2);
            Check(plan.Length==route.Sequence.Length*2,"Repeated cards retain all phases: "+id);
            foreach(var e in plan)
                Check(e.At>=0 && GeneralCombatEffects.Lifetime(e.Cue,e.Rate)>0 && (route.OriginalSpeed || e.At+GeneralCombatEffects.Lifetime(e.Cue,e.Rate)<=2.501f),
                    "All presentation phases are finite: "+id+"/"+e.Cue.Effect);
        }
        foreach(var (id,route) in GeneralCombatEffects.Routes)
        {
            Check(route.VisualScale>=(id=="GENERAL_SOUL_IMPACT" ? 2 : 1.5f),"User requested larger card effects: "+id);
            foreach(var repeats in new[]{1,4,6,9})
            {
                var plan=GeneralCombatEffects.Plan(route,repeats);
                Check((route.OriginalSpeed ? plan.All(e=>e.Rate==1) : plan.All(e=>e.At+GeneralCombatEffects.Lifetime(e.Cue,e.Rate)<=2.501f)),"Complete dynamic volley capped at 2.5 seconds: "+id);
                Check((route.OriginalSpeed || GeneralCombatEffects.CardWait(route,repeats)<=2.5f),"No overlong card wait: "+id);
            }
        }
        var soul=GeneralCombatEffects.Routes["GENERAL_SOUL_IMPACT"];
        Check(GeneralCombatEffects.Plan(soul,1).Where(e=>e.Cue.Effect=="SoulHit").Max(e=>e.At)==2.4f,"Max-level main rays keep .8-second intervals; storms do not extend the main interval.");
        foreach (var (id, a) in GeneralCombatEffects.Assets)
        {
            Check(a.Game is >=1 and <=6 && a.Fps==30 && a.Frames.Length>0 && a.DisplayScale>0 && a.Origin.Length==2, "Restored original animation timing: " + id);
            foreach (var p in a.Files)
            {
                var bytes=GeneralCombatEffects.ReadResource(p.File);
                Check(Convert.ToHexString(SHA256.HashData(bytes)).Equals(p.Sha256,StringComparison.OrdinalIgnoreCase), "Real embedded effect hash: " + p.File);
                Check(BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4))==p.Size[0] && BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4))==p.Size[1]
                    && p.Size.All(n=>n>0 && n<=4096), "PNG header and GPU page bounds: " + p.File);
            }
            foreach (var f in a.Frames)
            {
                var page=a.Files.Single(p=>p.File==f.File);var r=f.Rect;
                Check(r is [>=0,>=0,>0,>0] && r[0]+r[2]<=page.Size[0] && r[1]+r[3]<=page.Size[1]
                    && r[2]==a.Canvas[0] && r[3]==a.Canvas[1], "Stable frame bounds and no clipping: " + id);
            }
        }
        // Verify the actual async state machines retain the runtime entry point;
        // special cards cannot silently miss the shared GeneralActionCard hook.
        foreach (var t in new[] { typeof(GeneralActionCard), typeof(GeneralSwordThrust), typeof(GeneralRainOfFire) })
        {
            var play=t.GetMethod("OnPlay",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)!;
            var body=play.GetCustomAttribute<AsyncStateMachineAttribute>()!.StateMachineType.GetMethod("MoveNext",BindingFlags.Instance|BindingFlags.NonPublic)!;
            var calls=PatchProcessor.GetCurrentInstructions(body).Select(i=>i.operand).OfType<MethodInfo>().ToArray();
            Check(calls.Count(m=>m.DeclaringType==typeof(GeneralCombatEffects) && m.Name=="PlayCard")==1, "One shared awaited FX route in actual OnPlay: " + t.Name);
        }
        var attack=typeof(GeneralEventMonster).GetMethod("Attack",BindingFlags.Instance|BindingFlags.NonPublic)!;
        var attackBody=attack.GetCustomAttribute<AsyncStateMachineAttribute>()!.StateMachineType.GetMethod("MoveNext",BindingFlags.Instance|BindingFlags.NonPublic)!;
        Check(PatchProcessor.GetCurrentInstructions(attackBody).Any(i=>i.operand is MethodInfo m && m.DeclaringType==typeof(GeneralCombatEffects) && m.Name=="PlayOverseer"), "Boss attack uses shared original FX.");
        // TestMode must return before any native Godot or Owner calls, even for
        // ownerless compendium models. Existing combat regressions then exercise
        // damage/status/cooldown with these same hooks installed.
        await GeneralCombatEffects.PlayCard(ModelDb.Card<GeneralRainOfFire>(), null!);
        Check(true,"No native API needed for TestMode animation bypass.");
        return cases;
    }
}

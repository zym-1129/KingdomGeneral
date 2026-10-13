using System.Reflection;
using System.Text.Json;
using Godot;
using KingdomGeneral.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace KingdomGeneral.Mechanics;

// Presentation only: no random selection, DamageCmd, powers, cooldown or saves.
public static class GeneralCombatEffects
{
    public sealed class Frame { public string File { get; set; } = ""; public int[] Rect { get; set; } = []; }
    public sealed class Sheet { public string File { get; set; } = ""; public string Sha256 { get; set; } = ""; public int[] Size { get; set; } = []; }
    public sealed class Asset
    {
        public string Id { get; set; } = "";
        public int Game { get; set; }
        public int Fps { get; set; }
        public int[] Canvas { get; set; } = [];
        public float[] Origin { get; set; } = [];
        public float DisplayScale { get; set; }
        public Sheet[] Files { get; set; } = [];
        public Frame[] Frames { get; set; } = [];
    }
    public sealed class Cue
    {
        public string Effect { get; set; } = "";
        public float At { get; set; }
        public float Duration { get; set; }
        public float TravelTime { get; set; }
        public string Origin { get; set; } = "";
        public bool Loop { get; set; }
        public bool Ground { get; set; }
        public int Z { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Lane { get; set; }
        public float StartX { get; set; }
        public float StartY { get; set; }
        public float Arc { get; set; }
        public float SourceScale { get; set; }
        public float Size { get; set; } = 1;
        public float FadeIn { get; set; }
        public string Motion { get; set; } = "";
        public int TargetIndex { get; set; } = -1;
        public float PathFraction { get; set; }
        public float Opacity { get; set; } = 1;
        public float Fade { get; set; } = .1f;
        public float Grow { get; set; } = 1;
        public bool Pulse { get; set; }
        public float DriftX { get; set; }
        public float DriftY { get; set; }
        public float Spin { get; set; }
        public string Beam { get; set; } = "";
        public float BeamWidth { get; set; }
        public float Speed { get; set; }
        public float Gravity { get; set; }
        public string AfterFlight { get; set; } = "";
        public string Face { get; set; } = "";
        public float LineFraction { get; set; } = -1;
        public bool ExactDuration { get; set; }
        public bool HoldLastFrame { get; set; }
        public float Bob { get; set; }
        public float BobPeriod { get; set; } = 1;
        public float Rotation { get; set; }
        public bool FixedRotation { get; set; }
        public Cue Copy() => (Cue)MemberwiseClone();
    }
    public sealed record Scheduled(Cue Cue, float At, float Rate, float VisualScale);
    // Include dynamically counted volleys in the cap, not just the first shot.
    public static float Rate(Route route, int repeats) => route.OriginalSpeed ? route.PlaybackRate : Math.Max(route.PlaybackRate,
        (route.Sequence.Max(c => c.At + Lifetime(c)) + Math.Max(0, repeats-1)*route.Gap)/2.5f);
    public static Scheduled[] Plan(Route route, int repeats)
    {
        var rate=Rate(route,repeats);
        return Enumerable.Range(0,Math.Max(0,repeats))
            .SelectMany(i=>route.Sequence.Select(c=>new Scheduled(c,(c.At+i*route.Gap)/rate,rate,route.VisualScale))).ToArray();
    }
    public static float CardWait(Route route,int repeats) => (route.ImpactDelay+Math.Max(0,repeats-1)*route.Gap)/Rate(route,repeats);
    public static float Lifetime(Cue cue, float rate=1) => (cue.Loop || cue.ExactDuration || cue.HoldLastFrame ? Math.Max(.01f,cue.Duration) :
        Math.Max(cue.Duration,(Assets[cue.Effect].Frames.Length==1 ? (cue.Duration>0 ? 0 : 10f) : Assets[cue.Effect].Frames.Length)/Assets[cue.Effect].Fps))/rate;
    public sealed class Route
    {
        public string CardId { get; set; } = "";
        public string[] Effects { get; set; } = [];
        public Cue[] Sequence { get; set; } = [];
        public string Target { get; set; } = "selected";
        public int Repeat { get; set; } = 1;
        public float Gap { get; set; }
        public bool Travel { get; set; }
        public float ImpactDelay { get; set; }
        public float VisualScale { get; set; } = 1;
        public float PlaybackRate { get; set; } = 1;
        public bool OriginalSpeed { get; set; }
        public string Controller { get; set; } = "";
    }
    private sealed class Catalog
    {
        public Asset[] Entries { get; set; } = [];
        public Route[] Cards { get; set; } = [];
        public Dictionary<string, string> Excluded { get; set; } = [];
    }
    private static readonly Lazy<Catalog> Data = new(() => JsonSerializer.Deserialize<Catalog>(ReadResource("sources.json"),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!);
    private static readonly Lazy<IReadOnlyDictionary<string, Asset>> AssetData = new(() => Data.Value.Entries.ToDictionary(e => e.Id));
    private static readonly Lazy<IReadOnlyDictionary<string, Route>> RouteData = new(() => Data.Value.Cards.ToDictionary(e => e.CardId));
    private static readonly Dictionary<string, SpriteFrames> FrameCache = [];
    public static IReadOnlyDictionary<string, Asset> Assets => AssetData.Value;
    public static IReadOnlyDictionary<string, Route> Routes => RouteData.Value;
    public static IReadOnlyDictionary<string, string> Excluded => Data.Value.Excluded;
    public static byte[] ReadResource(string file)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("KingdomGeneral.Assets.CombatEffects." + file)
            ?? throw new InvalidDataException("Missing combat effect: " + file);
        using var buffer = new MemoryStream(); stream.CopyTo(buffer); return buffer.ToArray();
    }
    internal static SpriteFrames Frames(string key, bool loop = false)
    {
        var cacheKey = key + (loop ? ":loop" : ":once");
        if (FrameCache.TryGetValue(cacheKey, out var cached)) return cached;
        var a = Assets[key]; var textures = new Dictionary<string, ImageTexture>();
        foreach (var page in a.Files)
        {
            using var image = new Image();
            if (image.LoadPngFromBuffer(ReadResource(page.File)) != Error.Ok) throw new InvalidDataException(page.File);
            textures.Add(page.File, ImageTexture.CreateFromImage(image));
        }
        var frames = new SpriteFrames(); frames.RemoveAnimation("default");
        frames.AddAnimation("effect"); frames.SetAnimationLoop("effect", loop); frames.SetAnimationSpeed("effect", a.Fps);
        foreach (var f in a.Frames)
        {
            var r = f.Rect;
            var texture = new AtlasTexture { Atlas = textures[f.File], Region = new Rect2(r[0], r[1], r[2], r[3]) };
            frames.AddFrame("effect", texture, a.Frames.Length == 1 ? 10 : 1);
        }
        FrameCache[cacheKey] = frames; return frames;
    }
    private static bool Enabled => !TestMode.IsOn && !NonInteractiveMode.IsActive && NCombatRoom.Instance is not null;
    private static Vector2? Center(Creature c) => c.GetCreatureNode()?.VfxSpawnPosition;
    private static Vector2? Feet(Creature c) => c.GetCreatureNode()?.GlobalPosition;
    private static bool Ground(string key) => key is "LavaGround" or "LavaSmoke" or "FrostSpikes" or "FireColumn" or "SoulHit" or "ThunderHit" or "OverseerCrater";

    // One finite native tween owns start delay, movement/fade and cleanup. It is
    // bound to the effect root, so room exit/disposal cancels it automatically.
    private static bool Spawn(string key, Vector2 position, float delay = 0, Vector2? from = null, Vector2? beamStart = null)
    {
        var room = NCombatRoom.Instance;
        if (room is null || !GodotObject.IsInstanceValid(room)) return false;
        Node2D? root = null;
        try
        {
            var a = Assets[key]; var duration = Math.Max(10f / a.Fps, a.Frames.Length / (float)a.Fps);
            root = new Node2D { Name = "GeneralEffect" + key, Visible = false };
            var sprite = new AnimatedSprite2D
            {
                SpriteFrames = Frames(key), Centered = false,
                Position = -new Vector2(a.Origin[0], a.Origin[1]) * a.DisplayScale,
                Scale = Vector2.One * a.DisplayScale, TextureFilter = CanvasItem.TextureFilterEnum.Linear
            };
            root.AddChild(sprite); room.CombatVfxContainer.AddChild(root);
            root.GlobalPosition = from ?? position;
            if (from is { } origin) root.Rotation = (position - origin).Angle();
            if (beamStart is { } start)
            {
                var delta = position - start;
                root.GlobalPosition = (position + start) / 2;
                // The original ray's long texture axis follows source→target.
                var vertical = a.Canvas[1] > a.Canvas[0];
                var scale = key == "OverseerRay" ? 100f / Math.Min(a.Canvas[0], a.Canvas[1]) : a.DisplayScale;
                sprite.Scale = vertical ? new Vector2(scale, delta.Length() / a.Canvas[1]) : new Vector2(delta.Length() / a.Canvas[0], scale);
                sprite.Position = -new Vector2(a.Canvas[0], a.Canvas[1]) * sprite.Scale / 2;
                root.Rotation = delta.Angle() - (vertical ? MathF.PI / 2 : 0);
            }
            var ownedRoot = root;
            var tween = root.CreateTween();
            if (delay > 0) tween.TweenInterval(delay);
            tween.TweenCallback(Callable.From(() => { ownedRoot.Visible = true; sprite.Play("effect"); }));
            if (from is not null)
            {
                tween.TweenProperty(root, "global_position", position, .22);
                duration = Math.Max(.23f, duration);
                tween.TweenInterval(Math.Max(0, duration - .22f));
            }
            else tween.TweenInterval(duration);
            tween.TweenProperty(root, "modulate:a", 0f, .10);
            tween.TweenCallback(Callable.From(ownedRoot.QueueFree));
            return true;
        }
        catch (Exception error)
        {
            if (root is not null && GodotObject.IsInstanceValid(root)) root.QueueFree();
            GD.PushWarning($"[KingdomGeneral] Combat effect {key}: {error.Message}");
            return false; // Art cannot interrupt a card or enemy turn.
        }
    }
    // Card cues retain original phases. Every node owns one finite tween;
    // particles are deterministic presentation samples, never gameplay events.
    private static Vector2 PathPoint(Vector2 start, Vector2 end, float arc, float t) =>
        start.Lerp(end, t) + new Vector2(0, -4 * arc * t * (1 - t));
    // KR1 power_fireball: 300 initial speed, +30 per source tick, cap450.
    // A 215-source-pixel fall takes 15 ticks; display scale applies to distance
    // as well as speed. Do not stretch the native movement to an arbitrary .8s.
    public static float TravelFraction(Cue cue,float t)
    {
        if(cue.Motion!="kr1Fireball") return t;
        t=Math.Clamp(t,0,1)*15;
        var n=(int)t; var k=Math.Min(n,5);
        var distance=10*k+k*(k+1)/2f+15*Math.Max(0,n-5);
        return (distance+(t-n)*Math.Min(15,11+n))/215;
    }
    public static Vector2 ProjectileStart(Cue cue, Vector2 point, Vector2 center, Vector2? owner, float scale, Vector2? feet=null, float spread=120) => cue.Origin switch
    {
        "verticalSky" => point+new Vector2(0,cue.StartY!=0 ? cue.StartY*cue.SourceScale : -450)*scale,
        "impact" => (feet ?? center)+new Vector2(cue.Lane*spread,0),
        "sky" => point+new Vector2(-100,-450)*scale,
        "owner" => owner ?? point,
        "local" => point+new Vector2(cue.StartX,cue.StartY)*scale,
        "split" => (feet ?? center)+new Vector2(0,-85)*scale,
        _ => point
    };
    public static Vector2 ProjectilePosition(Cue cue,Vector2 start,Vector2 end,float scale,float t)
    {
        t=Math.Clamp(t,0,1);
        var arc=cue.Gravity>0 ? cue.Gravity*cue.TravelTime*cue.TravelTime/8 : cue.Arc;
        return PathPoint(start,end,arc*scale,TravelFraction(cue,t));
    }
    private static Vector2 ProjectileDirection(Cue cue,Vector2 start,Vector2 end,float scale,float t)
    {
        var arc=cue.Gravity>0 ? cue.Gravity*cue.TravelTime*cue.TravelTime/8 : cue.Arc;
        return end-start+new Vector2(0,-4*arc*scale*(1-2*t));
    }
    public static Vector2 EffectPoint(Cue cue,Vector2 center,Vector2 feet,float scale,float spread,Vector2[] enemies) =>
        cue.TargetIndex>=0 && enemies.Length>0 ? enemies[cue.TargetIndex%enemies.Length] :
        (cue.Ground ? feet : center)+new Vector2(cue.X*scale+cue.Lane*spread,cue.Y*scale);
    // Resolve distance-dependent original shotgun speed once per existing target.
    // Cues are copied: cached recipes remain immutable across casts/players.
    public static Scheduled[] ResolvePlan(Route route,int repeats,Vector2 center,Vector2 feet,Vector2? owner,float spread,Vector2[] enemies)
    {
        var plan=Plan(route,repeats);
        for(var i=0;i<plan.Length;i++)
        {
            var s=plan[i];var c=s.Cue;
            if(c.Speed<=0)continue;
            var copy=c.Copy();var end=EffectPoint(c,center,feet,s.VisualScale,spread,enemies);
            var start=ProjectileStart(c,end,center,owner,s.VisualScale,feet,spread);
            copy.TravelTime=Math.Max(1f/30,start.DistanceTo(end)/(c.Speed*s.VisualScale));
            copy.Duration=copy.TravelTime;
            plan[i]=s with { Cue=copy };
            var groupStart=i/route.Sequence.Length*route.Sequence.Length;
            for(var j=groupStart;j<groupStart+route.Sequence.Length;j++)
                if(plan[j].Cue.AfterFlight==c.Effect)
                    plan[j]=plan[j] with { At=plan[j].At+(copy.TravelTime-c.TravelTime)/s.Rate };
        }
        return plan;
    }
    private static bool SpawnCue(Scheduled scheduled, Vector2 center, Vector2 feet, Vector2? owner, float spread,Vector2[] enemies,Vector2? ownerFeet=null)
    {
        var room = NCombatRoom.Instance;
        if (room is null || !GodotObject.IsInstanceValid(room)) return false;
        Node2D? root = null;
        var c = scheduled.Cue;
        try
        {
            var a = Assets[c.Effect]; var duration = Lifetime(c,scheduled.Rate);
            var scale=scheduled.VisualScale; var pixels=(c.SourceScale>0 ? c.SourceScale : a.DisplayScale)*scale*c.Size;
            var point=EffectPoint(c,center,feet,scale,spread,enemies);
            if(c.Origin=="ownerPoint")point=owner ?? point;
            if(c.LineFraction>=0)point=(ownerFeet ?? owner ?? point).Lerp(point,c.LineFraction);
            var start=ProjectileStart(c,point,center,owner,scale,feet,spread);
            root = new Node2D { Name = "GeneralEffect" + c.Effect, Visible = false, ZIndex = 10 + c.Z,
                Modulate = new Color(1, 1, 1, c.Opacity) };
            var sprite = new AnimatedSprite2D { SpriteFrames = Frames(c.Effect, c.Loop), Centered = false,
                Position = -new Vector2(a.Origin[0],a.Origin[1])*pixels,
                Scale = Vector2.One*pixels, SpeedScale=scheduled.Rate, TextureFilter = CanvasItem.TextureFilterEnum.Linear };
            root.AddChild(sprite); room.CombatVfxContainer.AddChild(root);
            root.GlobalPosition = c.PathFraction > 0 ? ProjectilePosition(c,start,point,scale,c.PathFraction) : c.TravelTime > 0 ? start : point;
            root.Rotation=c.Rotation;
            if(c.Face!="" && owner is {} facing)
                root.Rotation=(c.Face=="source" ? facing-point : (c.Origin=="ownerPoint" ? center : point)-facing).Angle();
            if(c.PathFraction>0) root.Rotation=ProjectileDirection(c,start,point,scale,c.PathFraction).Angle();
            if (c.Beam != "")
            {
                var beamStart = c.Beam == "cloud" ? feet + new Vector2(0,-130)*scale : owner ?? point;
                var delta = point - beamStart; var vertical = a.Canvas[1] > a.Canvas[0];
                root.GlobalPosition = (point + beamStart)/2;
                sprite.Scale = vertical ? new Vector2(pixels,delta.Length()/a.Canvas[1]) : new Vector2(delta.Length()/(c.BeamWidth>0 ? c.BeamWidth : a.Canvas[0]),pixels);
                sprite.Position = -new Vector2(a.Canvas[0],a.Canvas[1])*sprite.Scale/2;
                root.Rotation = delta.Angle() - (vertical ? MathF.PI/2 : 0);
            }
            var owned = root; var initial = root.GlobalPosition;
            var tween = root.CreateTween();
            if (scheduled.At > 0) tween.TweenInterval(scheduled.At);
            tween.TweenCallback(Callable.From(() => { owned.Visible=true; sprite.Play("effect"); }));
            tween.TweenMethod(Callable.From<float>(t =>
            {
                if (c.TravelTime > 0)
                {
                    var u = Math.Min(1, t*duration*scheduled.Rate/c.TravelTime);
                    owned.GlobalPosition = ProjectilePosition(c,start,point,scale,u);
                    var tangent = ProjectileDirection(c,start,point,scale,u);
                    if(!c.FixedRotation)owned.Rotation = tangent.Angle();
                }
                else if (c.DriftX != 0 || c.DriftY != 0) owned.GlobalPosition=initial+new Vector2(c.DriftX,c.DriftY)*scale*t;
                if (c.Grow != 1) owned.Scale=Vector2.One*Mathf.Lerp(1,c.Grow,t);
                if (c.Spin != 0) owned.Rotation=c.Spin*t*duration*scheduled.Rate;
                if(c.Bob!=0)owned.GlobalPosition=initial+new Vector2(0,c.Bob*scale*MathF.Sin(t*duration*scheduled.Rate*MathF.Tau/c.BobPeriod));
                var alpha=c.Opacity;
                if (c.Pulse) alpha*=1-Math.Abs((t*duration*scheduled.Rate%1)*2-1);
                if (c.FadeIn>0) alpha*=Math.Min(1,t*duration*scheduled.Rate/c.FadeIn);
                var fade=c.Fade/scheduled.Rate;
                if (fade>0 && t*duration>duration-fade) alpha*=Math.Clamp((1-t)*duration/fade,0,1);
                owned.Modulate=new Color(1,1,1,alpha);
            }),0f,1f,duration);
            tween.TweenCallback(Callable.From(owned.QueueFree));
            return true;
        }
        catch (Exception error)
        {
            if (root is not null && GodotObject.IsInstanceValid(root)) root.QueueFree();
            GD.PushWarning($"[KingdomGeneral] Combat cue {c.Effect}: {error.Message}");
            return false;
        }
    }
    private static bool Sequence(Route route, Vector2 center, Vector2 feet, Vector2? source, int repeats, out float wait, float spread=120,Vector2[]? enemies=null,Vector2? sourceFeet=null)
    {
        var played=false;
        var plan=ResolvePlan(route,repeats,center,feet,source,spread,enemies ?? []);
        wait=CardWait(route,repeats);
        for(var i=0;i<plan.Length;i++)
        {
            var s=plan[i];
            if(s.Cue.Speed>0)wait=Math.Max(wait,s.At+s.Cue.TravelTime/s.Rate);
            played |= SpawnCue(s,center,feet,source,spread,enemies ?? [],sourceFeet);
        }
        return played;
    }
    public static int Repeats(GeneralCard card, Route route) => card.DesignId switch
    {
        "GENERAL_REPEATING_CROSSBOW" => card.IsUpgraded ? 6 : 5,
        "GENERAL_BRAVE_CHARGE" => GeneralSoldierCmd.Active(card.Owner).Count() * (card.IsUpgraded ? 3 : 2),
        "GENERAL_RAIN_OF_ARROWS" => card.Owner.Creature.GetPower<Powers.GeneralArcherTowerPower>()?.Level ?? 0,
        _ => route.Repeat
    };
    public static async Task PlayCard(GeneralCard card, CardPlay play)
    {
        if (!Enabled || card.CombatState is null || !card.Owner.Creature.IsAlive || !Routes.TryGetValue(card.DesignId, out var route) || route.Target == "resolved") return;
        if (card.DesignId == "GENERAL_FINISHING_FIRE" && card.Owner.Creature.GetPower<Powers.GeneralArcherTowerPower>() is null) return;
        var targets = route.Target switch
        {
            "owner" => new[] { card.Owner.Creature },
            "allies" => new[] { card.Owner.Creature }.Concat(GeneralSoldierCmd.Active(card.Owner)).ToArray(),
            "enemies" or "enemyArea" => GeneralTowerDamage.Enemies(card.Owner.Creature),
            _ => play.Target is { IsAlive: true } target ? new[] { target } : []
        };
        var repeats = Repeats(card, route); var played = false;var wait=CardWait(route,repeats);
        var area = targets.Select(Center).OfType<Vector2>().ToArray();
        if (route.Controller == "kr4SoulImpact")
        {
            var pairs = targets.Where(c => c.IsAlive).Select(c => (Center: Center(c), Feet: Feet(c)))
                .Where(p => p.Center is not null && p.Feet is not null).ToArray();
            played = GeneralSoulImpactEffects.Play(pairs.Select(p => p.Center!.Value).ToArray(),
                pairs.Select(p => p.Feet!.Value).ToArray(), route.VisualScale, unchecked((int)Time.GetTicksUsec()));
        }
        else if (route.Target == "enemyArea" && area.Length > 0)
        {
            var center = area.Aggregate(Vector2.Zero, (v, p) => v + p) / area.Length;
            var footPoints=targets.Select(Feet).OfType<Vector2>().ToArray();
            var feet=footPoints.Length>0 ? footPoints.Aggregate(Vector2.Zero,(v,p)=>v+p)/footPoints.Length : center;
            var spread=Math.Max(card.DesignId=="GENERAL_RAIN_OF_FIRE" ? 220 : 120, (area.Max(p=>p.X)-area.Min(p=>p.X))/2);
            played |= Sequence(route,center,feet,Center(card.Owner.Creature),repeats,out var areaWait,spread,area,Feet(card.Owner.Creature));
            wait=Math.Max(wait,areaWait);
        }
        else foreach(var target in targets.Where(c=>c.IsAlive))
            if(Center(target) is {} center)
            {
                played |= Sequence(route,center,Feet(target) ?? center,Center(card.Owner.Creature),repeats,out var targetWait,sourceFeet:Feet(card.Owner.Creature));
                wait=Math.Max(wait,targetWait);
            }
        if (played)
        {
            await Cmd.CustomScaledWait(wait,wait);
        }
    }
    public static async Task PlayResolvedTarget(GeneralCard card, Creature target)
    {
        // The native attack has already chosen this target. Never make a second
        // random selection or imply that a random attack hits every enemy.
        if (!Enabled || !target.IsAlive || !Routes.TryGetValue(card.DesignId, out var route) || route.Target != "resolved" || Center(target) is not { } center) return;
        var played=Sequence(route,center,Feet(target) ?? center,Center(card.Owner.Creature),1,out var wait,sourceFeet:Feet(card.Owner.Creature));
        if (played)
        {
            await Cmd.CustomScaledWait(wait,wait);
        }
    }
    public static async Task PlayOverseer(Creature source, IEnumerable<Creature> targets, string clip)
    {
        if (!Enabled || !source.IsAlive || Center(source) is not { } eye) return;
        var played = false;
        foreach (var target in targets.Where(c => c.IsAlive))
        {
            if (Center(target) is not { } center) continue;
            if (clip == "slam")
            {
                for (var i = 0; i < 2; i++)
                {
                    played |= Spawn("OverseerCrater", Feet(target) ?? center, i * .18f);
                    played |= Spawn("OverseerHit", center, i * .18f);
                }
            }
            else
            {
                played |= Spawn("OverseerRay", center, beamStart: eye);
                played |= Spawn("OverseerHit", center, .1f);
            }
        }
        if (played) await Cmd.CustomScaledWait(.12f, .12f);
    }
}

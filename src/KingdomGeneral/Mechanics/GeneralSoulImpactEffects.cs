using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace KingdomGeneral.Mechanics;

// A presentation-only port of the inspected KR4 controller subset. Evidence and
// RVA hashes: docs/reference/kr4-soul-impact-native.json. Never deals damage,
// applies modifiers, touches card state, or draws from a gameplay random stream.
public static class GeneralSoulImpactEffects
{
    public const float ImpactTime = .566f;
    public const float Tick = 1f / 60;
    public sealed record Shot(float At, int PositionKey, bool Echo);

    public static Shot[] Plan(int seed)
    {
        var rng = new Random(seed);
        var result = new List<Shot>();
        // Native extra_impacts replaces 3 with 4. Soul Storm launches two
        // separate one-effect rain controllers, not two additional full rains.
        var times = new[] { 0f, .8f, 1.6f, 2.4f, .8f, 1.2f };
        for (var i = 0; i < times.Length; i++)
        {
            result.Add(new Shot(times[i], i, false));
            if (rng.NextDouble() < .25) result.Add(new Shot(times[i] + 1, i, true));
        }
        return result.OrderBy(s => s.At).ThenBy(s => s.PositionKey).ToArray();
    }

    public sealed class Motion
    {
        public Vector2 Position { get; private set; }
        public Vector2 Velocity { get; private set; }
        public Vector2 Target { get; }
        public Vector2 Impulse { get; }
        public float Age { get; private set; }
        public bool Arrived { get; private set; }
        public Motion(Vector2 start, Vector2 target, int sign, float jitter)
        {
            Position = start; Target = target;
            var direction = (target - start).Normalized().Rotated(sign * Mathf.Pi / 4);
            // Cocos y-up -> Godot y-down; native always_up applies after rotation.
            direction.Y = -Math.Abs(direction.Y);
            Impulse = direction * new Vector2(200 + jitter, 300 + jitter);
        }
        public void Step()
        {
            if (Arrived) return;
            Age += Tick;
            var delta = Target - Position;
            if (delta.Length() <= 2) { Position = Target; Arrived = true; return; }
            // Native 193740 / 193440 / 1934e0, in original world units:
            // steer=(desired-v)*10, clamp120; decaying impulse; v+=force*dt,
            // clamp5; position+=v. No arbitrary fixed flight or turn duration.
            var steer = (delta.Normalized() * 5 - Velocity) * 10;
            steer = steer.LimitLength(120);
            var force = steer + Impulse * Math.Max(0, 1 - Age / .5f);
            Velocity = (Velocity + force * Tick).LimitLength(5);
            var next = Position + Velocity;
            // Preserve native contact tolerance without skipping a target when
            // a fixed visual step crosses it. This is collision, not easing.
            var segment = next - Position;
            var fraction = segment.LengthSquared() > 0 ? Math.Clamp((Target - Position).Dot(segment) / segment.LengthSquared(), 0, 1) : 0;
            if ((Position + segment * fraction).DistanceTo(Target) <= 2)
            { Position = Target; Arrived = true; }
            else Position = next;
        }
    }

    public static float BeamWidth(float age)
    {
        var t = age % .6f;
        return t < .2f ? Mathf.Lerp(1, .5f, t / .2f) :
            t < .4f ? Mathf.Lerp(.5f, 1.6f, (t - .2f) / .2f) :
            Mathf.Lerp(1.6f, 1, (t - .4f) / .2f);
    }

    private sealed class Visual
    {
        public required AnimatedSprite2D Sprite;
        public required string Key;
        public float Born, Duration, Rotation;
        public Vector2 Point, Scale, Pivot;
        public bool Loop, Beam, Tile, Trail;
    }
    private sealed class Spirit
    {
        public required Motion Motion;
        public required Visual Visual;
        public float Born, NextTrail;
    }

    // A single room-owned root/tween owns all callbacks, clips and projectiles.
    // Exiting combat destroys it and cancels the tween. Mutable state is local
    // to this cast; only immutable SpriteFrames are shared with the FX catalog.
    public static bool Play(Vector2[] centers, Vector2[] feet, float pixelScale, int seed)
    {
        var room = NCombatRoom.Instance;
        if (room is null || centers.Length == 0 || centers.Length != feet.Length) return false;
        Node2D? root = null;
        try
        {
            root = new Node2D { Name = "GeneralSoulImpactController", ZIndex = 10 };
            room.CombatVfxContainer.AddChild(root);
            root.GlobalPosition = Vector2.Zero;
            var owned = root;
            // HD source art has two pixels per native Cocos world unit. Keep
            // this ratio for beam tiles, impulses, targets and every layer.
            var worldScale = pixelScale * 2;
            var plan = Plan(seed);
            var rng = new Random(seed ^ 0x51830);
            var points = Enumerable.Range(0, 6).Select(i => feet[i % feet.Length] +
                new Vector2((float)(rng.NextDouble() * 80 - 40) * worldScale, 0)).ToArray();
            var visuals = new List<Visual>();
            var spirits = new List<Spirit>();
            var impacts = new Queue<Shot>();
            var nextShot = 0;
            var clock = 0f;

            Visual Add(string key, Vector2 point, float born, float duration, bool loop = false)
            {
                var sprite = new AnimatedSprite2D { Name = key, Centered = false,
                    SpriteFrames = GeneralCombatEffects.Frames(key, loop), Animation = "effect",
                    ZIndex = key == "SoulCrater" ? -2 : key == "SoulSpiritTrail" ? -1 : 0,
                    TextureFilter = CanvasItem.TextureFilterEnum.Linear };
                owned.AddChild(sprite);
                var v = new Visual { Sprite = sprite, Key = key, Born = born, Duration = duration,
                    Point = point, Pivot = point, Scale = Vector2.One * pixelScale, Loop = loop };
                visuals.Add(v); return v;
            }
            void Shoot(Shot shot)
            {
                var point = points[shot.PositionKey];
                var ray = Add("SoulRay", point, shot.At, ImpactTime + .766f, true);
                ray.Beam = true; ray.Scale.Y *= 400;
                // Original loop container has seven copies, starting at zero,
                // spaced 306 native units. No stretched particle animation.
                for (var tile = 0; tile < 7; tile++)
                {
                    var v = Add("SoulFall", point, shot.At, ImpactTime + .766f, true);
                    v.Point.Y -= tile * 306 * worldScale; v.Tile = true;
                }
                Add("SoulHit", point, shot.At, 39f / 30);
                Add("SoulCrater", point, shot.At + .6f, 2);
                impacts.Enqueue(shot);
            }
            void Emit(Shot shot)
            {
                // KR4 chooses distinct eligible units, then creates all bolts
                // in one callback. A lone enemy gets one bolt, not four clones.
                var targets = Enumerable.Range(0, centers.Length).OrderBy(_ => rng.Next()).Take(4);
                foreach (var target in targets)
                {
                    var at = shot.At + ImpactTime;
                    var motion = new Motion(points[shot.PositionKey] / worldScale, centers[target] / worldScale,
                        rng.Next(2) == 0 ? -1 : 1, (float)(rng.NextDouble() * 200 - 100));
                    var v = Add("SoulSpirit", points[shot.PositionKey], at, 6, true);
                    spirits.Add(new Spirit { Motion = motion, Visual = v, Born = at, NextTrail = .03f });
                }
            }
            void Advance(float elapsed)
            {
                // Fixed substeps make low rendering FPS preserve all callbacks
                // and the same visual trajectory; never speed up source clips.
                while (clock + Tick <= elapsed + .00001f)
                {
                    clock += Tick;
                    while (nextShot < plan.Length && plan[nextShot].At <= clock) Shoot(plan[nextShot++]);
                    while (impacts.Count > 0 && impacts.Peek().At + ImpactTime <= clock) Emit(impacts.Dequeue());
                    foreach (var s in spirits.ToArray())
                    {
                        s.Motion.Step();
                        s.Visual.Point = s.Motion.Position * worldScale;
                        s.Visual.Rotation = s.Motion.Velocity.Angle();
                        while (s.NextTrail <= s.Motion.Age && !s.Motion.Arrived)
                        {
                            var trail = Add("SoulSpiritTrail", s.Visual.Point, clock, .25f);
                            trail.Trail = true; trail.Rotation = s.Visual.Rotation;
                            s.NextTrail += .03f;
                        }
                        if (s.Motion.Arrived || s.Motion.Age > 6)
                        {
                            s.Visual.Duration = clock - s.Born;
                            if (s.Motion.Arrived) Add("SoulSpiritHit", s.Visual.Point, clock,
                                GeneralCombatEffects.Assets["SoulSpiritHit"].Frames.Length / 30f);
                            spirits.Remove(s);
                        }
                    }
                }
                foreach (var v in visuals.ToArray())
                {
                    var age = elapsed - v.Born;
                    if (age >= v.Duration) { v.Sprite.QueueFree(); visuals.Remove(v); continue; }
                    v.Sprite.Visible = age >= 0;
                    if (age < 0) continue;
                    var asset = GeneralCombatEffects.Assets[v.Key];
                    var scale = v.Scale; var point = v.Point; var alpha = 1f;
                    if (v.Beam || v.Tile)
                    {
                        var shrink = age < ImpactTime ? 1 : 1 - MathF.Pow(Math.Min(1, (age - ImpactTime) / .766f), 3);
                        scale *= shrink;
                        if (v.Beam)
                        {
                            v.Sprite.Visible = age % .183f < .15f; // Delay .15 -> Hide -> Delay .033 -> Show.
                            scale.X *= BeamWidth(age);
                            var t = age % .6f;
                            alpha = t < .3f ? Mathf.Lerp(1, 200f / 255, t / .3f) : Mathf.Lerp(200f / 255, 1, (t - .3f) / .3f);
                        }
                        else
                        {
                            // Native tile container shrinks about the foot pivot.
                            point = v.Pivot + (v.Point - v.Pivot) * shrink;
                        }
                    }
                    if (v.Trail) { scale.Y *= Mathf.Lerp(1, .1f, age / .25f); alpha = Mathf.Lerp(1, 12f / 255, age / .25f); }
                    if (v.Key == "SoulCrater") alpha = Math.Min(1, (v.Duration - age) / .3f);
                    var frame = (int)(age * asset.Fps);
                    v.Sprite.Frame = v.Loop ? frame % asset.Frames.Length : Math.Min(frame, asset.Frames.Length - 1);
                    v.Sprite.Scale = scale;
                    v.Sprite.Position = point;
                    v.Sprite.Offset = -new Vector2(asset.Origin[0], asset.Origin[1]);
                    v.Sprite.Rotation = v.Rotation;
                    v.Sprite.Modulate = new Color(1, 1, 1, alpha);
                }
                if (nextShot == plan.Length && impacts.Count == 0 && spirits.Count == 0 && visuals.Count == 0) owned.QueueFree();
            }
            // Up to 3.4s for last echo + impact + six-second safety lifetime.
            // Normal bolts arrive much sooner. Empty room exit cancels everything.
            var end = plan.Max(s => s.At) + ImpactTime + 6.5f;
            var tween = owned.CreateTween();
            tween.TweenMethod(Callable.From<float>(Advance), 0f, end, end);
            tween.TweenCallback(Callable.From(owned.QueueFree));
            return true;
        }
        catch (Exception error)
        {
            if (root is not null && GodotObject.IsInstanceValid(root)) root.QueueFree();
            GD.PushWarning($"[KingdomGeneral] Soul Impact controller: {error.Message}");
            return false;
        }
    }
}

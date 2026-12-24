using System;
using System.Linq;

namespace Game.Core
{
    // The void devourer as a whale of the void: it swims round the isle its prey stands on and never over
    // its heart but to strike; its tail comes over the rim from the void beyond (BeatFrom.Rim); the stars of its own sky go out
    // one after another along the lines between them, and the last is a hole (BeatFrom.Stars); and a star it spits that
    // comes down in a hole lies there a while to be stood on.
    public sealed partial class World
    {
        const string TailLash = "tail_lash", StarSky = "star_ring";

        // ---- How it swims ----

        // How far past an isle's rim its middle keeps (its belly lies over the edge, so a blade reaches it), how fast it goes round and how fast it comes back from afar, and how fast it
        // throws itself out beyond the rim for its tail to reach in (tiles a second).
        public const float SwimOff = -1.2f;
        const float SwimSpeed = 2.2f, ReturnSpeed = 14, DiveSpeed = 34, HeartOfIsle = 1.5f;

        // Every tick between its blows, and through its tail's and its sky's.
        void Swim(Boss boss)
        {
            if (!OnIsles(boss)) return;
            if (Lashes(boss))
            {
                var rim = RimSpot(boss, boss.Score);
                var out_ = (rim - boss.Home).Normalized;
                Glide(boss, rim + out_ * TailBack, DiveSpeed);
                boss.Facing = out_;
                boss.BodyWay = SwingBody(boss.BodyWay, out_, 12 * TickSeconds);
                return;
            }
            // Its sky goes out by itself while it swims on.
            bool sky = boss.Attack?.Id == StarSky && boss.State == BossState.Telegraph;
            if (!sky && (boss.State != BossState.Recover || boss.Score != null && boss.Score.Due.Count > 0 && boss.Score.Attack.Id != StarSky || SweepsOf(boss).Any(Turning))) return;
            var target = FindPlayer(boss.TargetId);
            if (target == null || target.IsDead) return;
            var goal = SwimGoal(boss, target.Position);
            var isle = IsleOf(boss, target.Position);
            bool afar = Math.Abs(Vec2.Distance(boss.Position, isle.At) - isle.Radius - SwimOff) > 1.5f;
            Glide(boss, goal, (afar ? ReturnSpeed : SwimSpeed) * SlowFactor(boss));
        }

        // Round the isle that one stands on, along its rim: to the side of it they are on, or slowly on where they
        // stand at its heart.
        Vec2 SwimGoal(Boss boss, Vec2 prey)
        {
            var isle = IsleOf(boss, prey);
            Vec2 off = boss.Position - isle.At, side = prey - isle.At;
            float angle = off.LengthSquared > 0.01f ? off.Angle : side.Angle, on = 0.16f;
            if (side.Length > HeartOfIsle)
            {
                on = side.Angle - angle;
                on = Math.Clamp(on - MathF.Round(on / (2 * MathF.PI)) * 2 * MathF.PI, -0.4f, 0.4f);
            }
            return isle.At + Vec2.FromAngle(angle + on) * (isle.Radius + SwimOff);
        }

        void Glide(Boss boss, Vec2 goal, float speed)
        {
            var way = goal - boss.Position;
            float step = speed * TickSeconds;
            if (way.Length < 0.02f) return;
            boss.Facing = way.Normalized;
            boss.Position = way.Length <= step ? goal : boss.Position + way.Normalized * step;
        }

        // ---- Its tail over the rim ----

        // Where its tail comes over from: out over the void between two outer isles, near enough to be cut from the rim.
        public const float RimReach = 8.4f;

        static bool Lashes(Boss boss) => boss.Score != null && boss.Attack?.Id == TailLash && boss.Score.Attack == boss.Attack && (boss.State == BossState.Telegraph || boss.State == BossState.Recover) && boss.Score.Due.Count > 0;

        static Vec2 RimSpot(Boss boss, BeatScore score) => boss.Home + Vec2.FromAngle(MathF.PI / 4 + (int)(score.Any / 90) * MathF.PI / 2) * RimReach;

        // ---- The sky it swam through ----

        // The whale among the stars from its mouth to its tail, about the isle of the one it is after.
        static readonly Vec2[] WhaleStars = { new Vec2(-5.6f, -1.4f), new Vec2(-2.9f, 3.9f), new Vec2(0.8f, 0.3f), new Vec2(-0.7f, -4.6f), new Vec2(4.6f, -2.6f), new Vec2(3.0f, 2.4f) };
        public static int StarsOfIt => WhaleStars.Length;

        Vec2 StarOf(Boss boss, BeatScore score, Player target, int star)
        {
            if (score.Stars == null)
            {
                var isle = IsleOf(boss, target.Position);
                if (isle.Radius <= 0) isle = (boss.Home, MiddleIsle);
                float turn = score.Any * MathF.PI / 180, scale = isle.Radius < MiddleIsle ? 0.75f : 1;
                score.Stars = WhaleStars.Select(s => isle.At + (Vec2.FromAngle(turn) * s.X + Vec2.FromAngle(turn + MathF.PI / 2) * (s.Y * score.Side)) * scale).ToArray();
            }
            return score.Stars[Math.Clamp(star, 0, score.Stars.Length - 1)];
        }

        // ---- A star to stand on ----

        // How long one lies in a hole before it sinks, and for how much of that it is seen sinking.
        public const float FootingSeconds = 6, FootingSinks = 1.4f;

        static bool IsSpatStar(BossBeat beat) => beat.Id.StartsWith("rain", StringComparison.Ordinal) || beat.Id.StartsWith("core", StringComparison.Ordinal);

        // A star came down on the edge of a hole or in it.
        void PlugUnder(Boss boss, Hazard hazard)
        {
            var hole = boss.Holes.Where(h => Vec2.Distance(h.At, hazard.Position) < h.Radius + hazard.Size * 0.4f).OrderBy(h => Vec2.Distance(h.At, hazard.Position)).FirstOrDefault();
            if (hole == null) return;
            hole.Footing = Tick + Ticks(FootingSeconds);
            PaintHoles(boss);
        }

        // As it starts to sink and as it is gone the ground is told so.
        void WorkFootings(Boss boss)
        {
            if (boss.Holes.Any(h => h.Footing == Tick || h.Footing == Tick + Ticks(FootingSinks))) PaintHoles(boss);
        }

        byte GroundIn(DevouredGround hole) => hole.Footing <= Tick ? BossFloor.Swallowed : hole.Footing <= Tick + Ticks(FootingSinks) ? BossFloor.Sinking : BossFloor.Starry;
    }
}

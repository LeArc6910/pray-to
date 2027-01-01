using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How the crown wraith gets from one picture to the next (Docs/BossMotion.md): what it does between its blows is in
    // CrownWraithArt.Acts.cs, its joints in CrownWraithArt.Joints.cs. The frames between two poses
    // that do not follow on are pictures of their own, numbered from JointBase up, so whatever draws it by pose and frame
    // (its images too, WorldView.Mirror.cs) draws them as well.
    static partial class CrownWraithArt
    {
        const float Turn = 2 * (float)Math.PI;

        static float Sin(float turns) => (float)Math.Sin(turns * Turn);
        static float Cos(float turns) => (float)Math.Cos(turns * Turn);

        // ---- What every pose takes: the hem behind the body, and the tail's sway running on by time. ----

        // A pose's frame as it is laid out, with the hem's own motion in it.
        static Pose PoseOf(CrownWraithPose pose, int frame)
        {
            if (frame >= JointBase) return JointPose(frame);
            int count = FramesOf(pose), f = ((frame % count) + count) % count;
            switch (pose)
            {
                case CrownWraithPose.Walk: return Waltz(f);
                case CrownWraithPose.Idle: return Conducts(f);
                case CrownWraithPose.Flinch: return Flinches(f);
                case CrownWraithPose.Sink: return Sinks(f);
                case CrownWraithPose.Stun: return Lies(f);
                case CrownWraithPose.Wake: return Wakes(f);
                case CrownWraithPose.Wheel: return Wheels(f);
                case CrownWraithPose.Enter: return Enters(f);
                case CrownWraithPose.Die: return Falls(f);
            }
            var p = Shaped(pose, f);
            // How far the hem is behind: it comes after where the body has been, a moment late.
            bool blow = StagesOf(pose) != null;
            float behind = Shaped(pose, 0).Lean, at = 0;
            for (int k = 0; k <= f; k++)
            {
                float lasts = blow ? FrameSeconds(pose, k) : 0.9f / count;
                behind += (Shaped(pose, k).Lean - behind) * (1 - (float)Math.Exp(-lasts / 0.14f));
                at += lasts;
            }
            p.Drag = Math.Max(-5, Math.Min(5, 0.6f * (behind - p.Lean)));
            p.Flow = 5.5f * at;
            return p;
        }

        // The last fifth of a wind-up is held, and held it trembles.
        static Pose Tense(Pose p, float t, int f)
        {
            if (t < 0.78f) return p;
            float shiver = (f & 1) == 0 ? 1 : -1;
            p.Swing += 2.5f * shiver;
            p.Spread += 1.5f * shiver;
            p.Rise += 0.5f * shiver;
            return p;
        }

        // The first thing in a wind-up: its weight goes the other way, low over the tail.
        static Pose Gathers(float lean) => P(lean, -1.6f, -0.045f, 10, 12, 4, glow: 0.45f, writhe: 1.4f);

        // ---- The frames between two poses. ----

        public const int JointBase = 1000;

        static readonly Dictionary<(CrownWraithPose, int, CrownWraithPose, int, int, int), int> JointFrames = new Dictionary<(CrownWraithPose, int, CrownWraithPose, int, int, int), int>();
        static readonly List<(CrownWraithPose From, int At, CrownWraithPose To, int Then, int Step, int Steps)> JointList = new List<(CrownWraithPose, int, CrownWraithPose, int, int, int)>();

        // The number of the frame a step of the way from one pose's frame to another's.
        public static int JointFrame(CrownWraithPose from, int at, CrownWraithPose to, int then, int step, int steps)
        {
            var key = (from, at, to, then, step, steps);
            if (JointFrames.TryGetValue(key, out int frame)) return frame;
            JointFrames[key] = frame = JointBase + JointList.Count;
            JointList.Add(key);
            return frame;
        }

        // How many frames the way between takes: the further the arms and the body have to go, the more.
        public static int JointsBetween(CrownWraithPose from, int at, CrownWraithPose to, int then)
        {
            var (a, b) = (PoseOf(from, at), PoseOf(to, then));
            float far = Math.Max(Math.Max(Math.Abs(a.Swing - b.Swing), Math.Abs(a.Spread - b.Spread)) / 26, Math.Max(Math.Abs(a.Lean - b.Lean) / 2.5f, Math.Max(Math.Abs(a.Rise - b.Rise) / 2,
                Math.Max(Math.Abs(a.Side - b.Side) / 2.5f, Math.Max(Math.Abs(a.Squash - b.Squash) / 0.04f, Math.Max(Math.Abs(a.Drift - b.Drift) / 3, Math.Abs(a.Drag - b.Drag) / 3))))));
            var (bent, bends) = (a.Bend, b.Bend);
            far = Math.Max(far, Math.Max(Math.Max(Math.Abs(bent.Nod - bends.Nod) / 9, Math.Abs(bent.Tip - bends.Tip) / 9), Math.Max(Math.Max(Math.Abs(bent.Limp - bends.Limp), Math.Abs(bent.Heart - bends.Heart)) / 0.25f,
                Math.Max(Math.Abs(bent.Pool - bends.Pool) / 0.25f, Math.Max(Math.Abs(bent.Slump - bends.Slump), Math.Abs(bent.Twist - bends.Twist)) / 2))));
            if (far <= 1) return 0;
            // Coming to a stand it takes its time: the chest up, the hands after it, the hem gathering last.
            bool stops = Stops(from, to), lies = to == CrownWraithPose.Stun || from == CrownWraithPose.Stun;
            return Math.Min(stops ? 8 : lies ? 7 : 5, Math.Max(stops ? 7 : 1, (int)Math.Ceiling(far) - 1));
        }

        static bool Stops(CrownWraithPose from, CrownWraithPose to) => from == CrownWraithPose.Walk && to == CrownWraithPose.Idle;

        // How its light flickers in such a frame: on from the one it left.
        static int JointTick(int frame)
        {
            if (frame - JointBase >= JointList.Count) return 0;
            var joint = JointList[frame - JointBase];
            return (joint.At < JointBase ? joint.At : 0) + joint.Step;
        }

        static Pose JointPose(int frame)
        {
            if (frame - JointBase >= JointList.Count) return Rest;
            var (from, at, to, then, step, steps) = JointList[frame - JointBase];
            var (a, b) = (PoseOf(from, at), PoseOf(to, then));
            // What was in its hands or shook it is gone at once.
            a.Shake = b.Shake = a.Spear = 0;
            float u = step / (float)(steps + 1);
            bool stops = Stops(from, to), sets = to == CrownWraithPose.Walk && from == CrownWraithPose.Idle;
            // The share of the way a part has gone that starts and ends so far into it.
            float Gone(float starts, float ends) => Smooth(Math.Max(0, Math.Min(1, (u - starts) / (ends - starts))));
            // The body first, the arms after it, the wrists after them, the hem last.
            float trunk = Gone(0, stops ? 0.6f : 1), head = Gone(0, stops ? 0.5f : 0.7f), arms = stops ? Gone(0.15f, 0.85f) : sets ? Gone(0.2f, 1) : Smooth(u * u * 0.4f + u * 0.6f), wrists = Gone(0.35f, 1), hem = Gone(stops ? 0.4f : 0.25f, 1);
            float M(float x, float y, float gone) => x + (y - x) * gone;
            var p = Lerp(a, b, Smooth(u));
            (p.Lean, p.Rise, p.Squash) = (M(a.Lean, b.Lean, trunk), M(a.Rise, b.Rise, trunk), M(a.Squash, b.Squash, trunk));
            (p.Swing, p.Spread, p.Splay) = (M(a.Swing, b.Swing, arms), M(a.Spread, b.Spread, arms), M(a.Splay, b.Splay, arms));
            p.Drift = M(a.Drift, b.Drift, hem);
            p.Drag = M(a.Drag, b.Drag, hem) - 0.35f * (b.Lean - a.Lean) * (float)Math.Sin(Math.PI * u);
            var (bent, bends) = (a.Bend, b.Bend);
            (p.Bend.Nod, p.Bend.Tip) = (M(bent.Nod, bends.Nod, head), M(bent.Tip, bends.Tip, head));
            (p.Bend.Heart, p.Bend.Uneven, p.Bend.Limp) = (M(bent.Heart, bends.Heart, arms), M(bent.Uneven, bends.Uneven, arms), M(bent.Limp, bends.Limp, arms));
            (p.Bend.Wrist, p.Bend.Claw, p.Bend.Trail) = (M(bent.Wrist, bends.Wrist, wrists), M(bent.Claw, bends.Claw, wrists), M(bent.Trail, bends.Trail, wrists));
            (p.Bend.Hem, p.Bend.Pool) = (M(bent.Hem, bends.Hem, hem), M(bent.Pool, bends.Pool, hem));
            if (stops)
            {
                // Its chest comes up a little past upright, and the hem, still coming, runs on ahead under it and gathers.
                p.Lean -= 1.4f * (float)Math.Sin(Math.PI * Gone(0.25f, 1));
                p.Drag += 4 * (float)Math.Sin(Math.PI * Gone(0.35f, 1));
                p.Bend.Hem += 0.08f * (float)Math.Sin(Math.PI * Gone(0.5f, 1));
            }
            return p;
        }

        // ---- The streak its hand leaves in a blow. ----

        // The pose just before this one in a blow going down, or none.
        static Pose? StreakFrom(CrownWraithPose pose, int frame) =>
            frame > 0 && frame < JointBase && pose != CrownWraithPose.Enter && pose != CrownWraithPose.Die && pose != CrownWraithPose.Rush && Swinging(pose, frame) ? PoseOf(pose, frame - 1) : (Pose?)null;
    }
}

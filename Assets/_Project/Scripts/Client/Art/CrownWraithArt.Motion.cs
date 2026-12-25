using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How the crown wraith gets from one picture to the next (Docs/BossMotion.md): it never stops dancing. It waltzes over
    // the floor in bars of one long glide and two short ones, its arms round a partner who is not there, and the hem of
    // it swings half a beat behind the rest. Standing, one hand keeps the time for its crown. The frames between two poses
    // that do not follow on are pictures of their own, numbered from JointBase up, so whatever draws it by pose and frame
    // (its images too, WorldView.Mirror.cs) draws them as well.
    static partial class CrownWraithArt
    {
        // Two bars, the second swaying the other way; the floor one covers (tiles), and the frame each beat begins on.
        public const int BarFrames = 12, WalkFrames = 2 * BarFrames, IdleFrames = 18, FlinchFrames = 3, SinkFrames = 10;
        public const float BarTiles = 2;
        public const float SinkSeconds = 0.05f;

        const float Turn = 2 * (float)Math.PI;

        static float Sin(float turns) => (float)Math.Sin(turns * Turn);
        static float Cos(float turns) => (float)Math.Cos(turns * Turn);

        // How far through the bar's sway it is (0 to 1): most of it in the long glide, the rest in the two short ones.
        static float Glide(float bar)
        {
            bar -= (float)Math.Floor(bar);
            if (bar < 0.5f) return 0.66f * Smooth(bar * 2);
            return bar < 0.75f ? 0.66f + 0.17f * Smooth(bar * 4 - 2) : 0.83f + 0.17f * Smooth(bar * 4 - 3);
        }

        // From one side to the other in one bar, and back in the next (-1 to 1).
        static float Swayed(float bars)
        {
            float over = 2 * Glide(bars) - 1;
            return ((int)Math.Floor(bars) & 1) == 0 ? over : -over;
        }

        // One frame of the waltz: down into the long glide, up on its toes for the two short ones, never off the floor.
        static Pose Waltz(int f)
        {
            float bars = f / (float)BarFrames, bar = bars - (float)Math.Floor(bars);
            // The long beat pushes it on; the short ones only lift it.
            float push = bar < 0.5f ? Sin(bar) : 0.25f * Math.Abs(Sin(bar * 2));
            float up = -Cos(bar - 0.12f);
            var p = P(3 + 2.2f * push, 0.4f + 0.9f * up, 0.025f * up, 40 + 7 * push, 46 + 6 * up, 15 + 3 * up, 0.3f, glow: 0.35f, writhe: 1.5f);
            p.Side = 3.2f * Swayed(bars);
            // Half a beat behind: the hem is still going the old way as the shoulders come back.
            p.Drift = -4.6f * Swayed(bars - 0.17f);
            p.Drag = -1.5f - 2.2f * (bar < 0.6f ? Sin(Math.Max(0, bar - 0.1f)) : 0);
            p.Flow = Turn * 3 * f / WalkFrames;
            return p;
        }

        // Standing: one breath, and its hand beating the bar for the crown: down on the long one, two small flicks.
        static Pose Conducts(int f)
        {
            float u = f / (float)IdleFrames, breath = Sin(u - 0.2f);
            float beat = u < 0.5f ? Sin(u) : 0.45f * Math.Abs(Sin(u * 2));
            var p = P(0.6f * breath, 0.5f + 0.7f * breath, 0.018f * breath, 2 + 20 * beat, 7 + 3 * breath, 13 * beat, 0.4f * (1 + breath), spark: f == 5 ? 0.35f : 0, glow: 0.3f + 0.1f * breath, writhe: 1.3f);
            p.Side = 1.1f * Sin(u);
            p.Drift = -1.8f * Sin(u - 0.12f);
            p.Flow = Turn * 2 * u;
            return p;
        }

        // A blow felt: the chest knocked back a little, the hem left where it was.
        static Pose Flinches(int f)
        {
            var p = f == 0 ? P(-2.2f, 0, -0.03f, -6, 14, 6, glow: 0.8f) : f == 1 ? P(-1.4f, 0.3f, -0.015f, -3, 11, 4, glow: 0.6f) : P(-0.5f, 0.4f, 0, 0, 8, 2, glow: 0.45f);
            p.Drag = f == 0 ? 2 : f == 1 ? 1.2f : 0.3f;
            return p;
        }

        // Struck open: thrown upright, then all of it let go at once, sinking past where it comes to lie over its tail.
        static Pose Sinks(int f)
        {
            float t = (f + 1) / (float)SinkFrames;
            var low = PoseOf(CrownWraithPose.Stun, 0);
            var past = low;
            (past.Lean, past.Rise, past.Squash, past.Swing) = (low.Lean + 1.6f, low.Rise - 1.2f, low.Squash - 0.03f, low.Swing + 14);
            var p = Keys(t, (0, P(-3, 2, 0.03f, -20, 40, 20, glow: 0.9f, writhe: 2)), (0.2f, P(-4, 3, 0.04f, -28, 48, 24, glow: 1, writhe: 2)), (0.7f, past), (1, low));
            p.Drag = t < 0.2f ? 1.5f : -4 * (float)Math.Sin(Math.PI * (t - 0.2f) / 0.8f);
            p.Flow = low.Flow - (1 - t) * 2;
            return p;
        }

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
            }
            var p = Shaped(pose, f);
            if (pose == CrownWraithPose.Stun)
            {
                p.Flow = Turn * f / count;
                return p;
            }
            // How far the hem is behind: it comes after where the body has been, a moment late.
            bool blow = StagesOf(pose) != null;
            float behind = Shaped(pose, 0).Lean, at = 0;
            for (int k = 0; k <= f; k++)
            {
                // The fall is played at twice the pace its stages are counted in (WorldView.CrownWraith.cs).
                float lasts = !blow ? 0.9f / count : pose == CrownWraithPose.Die ? FrameSeconds(pose, k) / 2 : FrameSeconds(pose, k);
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
            return far <= 1 ? 0 : Math.Min(to == CrownWraithPose.Stun || from == CrownWraithPose.Stun ? 7 : 5, (int)Math.Ceiling(far) - 1);
        }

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
            float u = step / (float)(steps + 1), late = Math.Max(0, (u - 0.25f) / 0.75f);
            var p = Lerp(a, b, Smooth(u));
            // The body first, the arms after it, the hem last.
            float arms = Smooth(u * u * 0.4f + u * 0.6f);
            p.Swing = a.Swing + (b.Swing - a.Swing) * arms;
            p.Spread = a.Spread + (b.Spread - a.Spread) * arms;
            p.Drift = a.Drift + (b.Drift - a.Drift) * Smooth(late);
            p.Drag = a.Drag + (b.Drag - a.Drag) * Smooth(late) - 0.35f * (b.Lean - a.Lean) * (float)Math.Sin(Math.PI * u);
            return p;
        }

        // ---- The streak its hand leaves in a blow. ----

        // The pose just before this one in a blow going down, or none.
        static Pose? StreakFrom(CrownWraithPose pose, int frame) =>
            frame > 0 && frame < JointBase && pose != CrownWraithPose.Enter && pose != CrownWraithPose.Die && pose != CrownWraithPose.Rush && Swinging(pose, frame) ? PoseOf(pose, frame - 1) : (Pose?)null;
    }
}

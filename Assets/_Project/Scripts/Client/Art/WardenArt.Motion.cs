using System;

namespace Game.Client
{
    // How the cave warden's weight moves (Docs/BossMotion.md): the shoulder goes first and the arms come after it, a
    // blow that follows another is hauled up out of the floor where the last one ended, and every step lands with all of
    // it. When a blow lands is not told here.
    static partial class WardenArt
    {
        // The floor one stride (both feet) covers, and a frame of its run (tiles).
        public const float StrideTiles = 1.25f, RunTiles = 0.75f;
        public const int FlinchFrames = 5;
        // Of a wind-up's frames, how many still carry the pose of the blow before it.
        public const int LinkFrames = 8;
        // A wind-up's last two frames are its fullest pose, shaking under the strain for the last part of it.
        const float Strained = 0.8f, StrainRate = 22;

        public static bool StepsDown(int frame) => frame == 1 || frame == 9;

        // A wind-up's frame for how far through it is (0..1).
        public static int WindFrame(WardenPose pose, float progress, float now)
        {
            int rises = FramesOf(pose) - 2;
            return progress >= Strained ? rises + (int)(now * StrainRate) % 2 : Math.Max(0, Math.Min(rises - 1, (int)(progress / Strained * rises)));
        }

        // A pose and the blow it comes out of (none: from its feet), as one number.
        public static int Linked(WardenPose pose, int frame, WardenPose? after) => (int)pose + (after is WardenPose blow && frame < LinkFrames ? 32 * (int)blow : 0);

        public static WardenPose PoseIn(int what) => (WardenPose)(what & 31);

        // The pose of a blow while its fists are still down.
        static Pose HeldOf(WardenPose blow)
        {
            var (frames, stages) = BlowOf(blow).Value;
            return frames[Math.Max(0, Array.LastIndexOf(stages, Stage.Held))];
        }

        // How long after it lands a blow is still down.
        static float HeldSeconds(WardenPose blow)
        {
            var stages = StagesOf(blow);
            float seconds = 0;
            for (int f = StrikeFrame(blow); f <= Array.LastIndexOf(stages, Stage.Held); f++) seconds += StageSeconds(stages[f]);
            return seconds;
        }

        static Pose PoseOf(int what, int frame)
        {
            var pose = PoseOf(PoseIn(what), frame);
            if (what < 32) return pose;
            // What is left of the blow before goes out of it slowly, as weight does.
            float u = Math.Min(1, frame / (float)LinkFrames), left = 1 - u * u * (3 - 2 * u);
            return Sum((pose, 1), (HeldOf((WardenPose)(what >> 5)), left), (Rest, -left));
        }

        // How long each frame of its fall is shown: staggering, the core guttering, hanging a moment on its knees and on its
        // fists, and quick where it drops.
        static float DieFrameSeconds(int frame) => frame < 4 ? 0.055f : frame < 9 ? 0.085f : frame < 11 ? 0.06f : frame < DieKnees ? 0.036f : frame == DieKnees ? 0.05f : frame < 18 ? 0.055f
            : frame == 18 ? 0.32f : frame < 24 ? 0.036f : frame < 25 ? 0.06f : frame == 25 ? 0.24f : 0.055f;

        public static float DieSeconds => DieFrom(FramesOf(WardenPose.Die));

        static float DieFrom(int frame)
        {
            float seconds = 0;
            for (int f = 0; f < frame; f++) seconds += DieFrameSeconds(f);
            return seconds;
        }

        public static int DieFrameAt(float seconds)
        {
            int last = FramesOf(WardenPose.Die) - 1;
            for (int f = 0; f < last; f++)
            {
                seconds -= DieFrameSeconds(f);
                if (seconds < 0) return f;
            }
            return last;
        }

        // ---- Adding poses. ----

        const int Values = 22;

        static float[] Of(Pose p) => new[]
        {
            p.RaiseA, p.AheadA, p.InA, p.RaiseB, p.AheadB, p.InB, p.StepA, p.LiftA, p.StepB, p.LiftB, p.Lean, p.Stretch, p.Lift, p.Shove, p.Drop, p.Glow, p.Eyes,
            p.Crumble, p.Bare, p.Shed, p.Roll, 0,
        };

        static Pose Made(float[] v) => new Pose
        {
            RaiseA = v[0], AheadA = v[1], InA = v[2], RaiseB = v[3], AheadB = v[4], InB = v[5], StepA = v[6], LiftA = Math.Max(0, v[7]), StepB = v[8], LiftB = Math.Max(0, v[9]),
            Lean = v[10], Stretch = v[11], Lift = Math.Max(0, v[12]), Shove = v[13], Drop = Math.Max(0, v[14]), Glow = Math.Max(0, v[15]), Eyes = Math.Max(0, v[16]),
            Crumble = Math.Max(0, v[17]), Bare = Math.Max(0, v[18]), Shed = Math.Max(0, v[19]), Roll = v[20],
        };

        static Pose Sum(params (Pose Pose, float By)[] parts)
        {
            var sum = new float[Values];
            foreach (var (pose, by) in parts)
            {
                var v = Of(pose);
                for (int i = 0; i < Values; i++) sum[i] += v[i] * by;
            }
            return Made(sum);
        }

        // Through key poses without stopping at each: still at the first and the last only.
        static Pose Through(float t, params (float At, Pose Pose)[] keys)
        {
            int last = keys.Length - 1;
            if (t <= keys[0].At) return keys[0].Pose;
            if (t >= keys[last].At) return keys[last].Pose;
            int i = 1;
            while (t > keys[i].At) i++;
            float span = keys[i].At - keys[i - 1].At, u = (t - keys[i - 1].At) / span;
            float h00 = (1 + 2 * u) * (1 - u) * (1 - u), h10 = u * (1 - u) * (1 - u), h01 = u * u * (3 - 2 * u), h11 = u * u * (u - 1);
            var a = Of(keys[i - 1].Pose);
            var b = Of(keys[i].Pose);
            var before = i >= 2 ? Of(keys[i - 2].Pose) : null;
            var after = i < last ? Of(keys[i + 1].Pose) : null;
            var sum = new float[Values];
            for (int k = 0; k < Values; k++)
            {
                float into = before == null ? 0 : (b[k] - before[k]) / (keys[i].At - keys[i - 2].At), outOf = after == null ? 0 : (after[k] - a[k]) / (keys[i + 1].At - keys[i - 1].At);
                sum[k] = h00 * a[k] + h10 * span * into + h01 * b[k] + h11 * span * outOf;
            }
            return Made(sum);
        }

        // ---- The wind-ups. ----

        // The way up of each: its key poses, the last its fullest.
        static (float At, Pose Pose)[] WayUp(WardenPose pose) => pose switch
        {
            // Both fists hauled up from its sides, tall, leaning back.
            WardenPose.Raise => new[]
            {
                (0, Rest), (0.38f, P(8, -1, 0.2f, lean: 1, stretch: -0.03f, drop: 1, glow: 1.1f)),
                (0.72f, P(23, -3, 0.5f, lean: -2, stretch: 0.04f, stepA: 1, stepB: -1, glow: 1.2f)), (1, RaiseTop),
            },
            WardenPose.Wind => new[] { (0, Rest), (0.45f, P(lean: -2, stretch: 0.01f, stepA: -2, stepB: 1, glow: 1.1f).A(7, -9, -0.4f).B(3, 4, 0.2f)), (1, WindBack) },
            WardenPose.Hunch => new[] { (0, Rest), (0.5f, P(5, 3, 0.5f, lean: 1, stretch: -0.05f, drop: 1, glow: 1.3f)), (1, Hunched) },
            // Its weight over the other foot first, then the foot up.
            WardenPose.Lift => new[] { (0, Rest), (0.4f, Rolled(P(2, 0, -0.1f, lean: -1, stretch: -0.02f, stepA: 1, liftA: 2, glow: 1.05f), 3)), (1, Rolled(Lifted, 3)) },
            WardenPose.Coil => new[] { (0, Rest), (0.45f, P(lean: 0, stretch: 0, stepB: -1, glow: 1.05f).A(11, -3, 0.15f).B(2, 0, -0.1f)), (1, Rolled(Coiled, -2)) },
            WardenPose.Scoop => new[] { (0, Rest), (0.5f, P(lean: 2, stretch: -0.04f, stepB: 1, drop: 1, glow: 1.05f).A(-1, -7, -0.1f).B(1, 1)), (1, Scooped) },
            WardenPose.Heave => new[] { (0, Rest), (0.5f, P(-1, 2, 0.3f, lean: 2, stretch: -0.08f, drop: 1, glow: 1.1f)), (1, Heaved) },
            // The arms opened wide, then closed round it and the whole chest laid on.
            WardenPose.Clasp => new[] { (0, Rest), (0.48f, P(10, 5, -0.6f, lean: 1, stretch: 0.02f, stepA: 2, stepB: -1, glow: 1.1f)), (1, Clasped) },
            WardenPose.Grip => new[] { (0, Rest), (0.45f, P(7, 7, -0.1f, lean: 4, stretch: 0, stepA: 2, stepB: -1, glow: 1.1f)), (1, Gripped) },
            WardenPose.Gather => new[] { (0, Rest), (0.5f, Spread), (1, GatherTop) },
            _ => new[] { (0, Rest), (0.5f, P(-1, 3, 0.1f, lean: 4, stretch: -0.05f, stepA: 2, stepB: -2, drop: 1, glow: 1.1f)), (1, Braced) },
        };

        static Pose Rolled(Pose p, float roll)
        {
            p.Roll = roll;
            return p;
        }

        static Pose WindUpPose(WardenPose pose, int frame)
        {
            int full = FramesOf(pose) - 2;
            float t = Math.Min(1, frame / (float)full);
            var keys = WayUp(pose);
            // The body is ahead of the arms the whole way.
            var made = Through(Math.Min(1, t * 1.15f), keys);
            var arms = Through(Math.Max(0, (t - 0.1f) / 0.9f), keys);
            made = made.A(arms.RaiseA, arms.AheadA, arms.InA).B(arms.RaiseB, arms.AheadB, arms.InB);
            // First of all it sinks into its knees and drops a shoulder.
            float sink = t < 0.34f ? (float)Math.Pow(Math.Sin(Math.PI * t / 0.34f), 2) : 0;
            made.Drop += 1.6f * sink;
            made.Stretch -= 0.045f * sink;
            made.Lean += 3 * sink;
            made.Roll += 2.5f * sink;
            // Shaking at the top of it.
            if (frame > full)
            {
                made.Lean += made.Lean < 0 ? -0.9f : 0.9f;
                made.RaiseA += 1;
                made.RaiseB -= 1;
                made.Roll += 0.8f;
                made.Glow += 0.2f;
            }
            return made;
        }

        // ---- On its feet. ----

        // The foot's place in the stride, from set down ahead (0) back under it at the pace of the floor, then lifted
        // through (from half way on).
        static (float Step, float Lift) Foot(float at, float far, float high)
        {
            at -= (float)Math.Floor(at);
            const float Down = 0.56f;
            if (at < Down) return (far * (1 - 2 * at / Down), 0);
            float u = (at - Down) / (1 - Down);
            return (far * (2 * u * u * (3 - 2 * u) - 1), high * (float)Math.Sin(Math.PI * Math.Pow(u, 0.8)));
        }

        // Heavy on every foot: it lands, all of it sinks after it, and it is pushed up again over that leg; the shoulder of
        // the leading foot goes in first and the fists hang back.
        static Pose Walking(float at)
        {
            var a = Foot(at, 8, 4);
            var b = Foot(at + 0.5f, 8, 4);
            float two = (at * 2) % 1;
            // Down fast, up slowly.
            float sunk = two < 0.22f ? (float)Math.Sin(Math.PI / 2 * two / 0.22f) : (float)Math.Pow(Math.Cos(Math.PI / 2 * (two - 0.22f) / 0.78f), 2);
            float swing = (float)Math.Cos(2 * Math.PI * (at - 0.07f)), late = (float)Math.Cos(2 * Math.PI * (at - 0.16f));
            var p = P(stepA: a.Step, liftA: a.Lift, stepB: b.Step, liftB: b.Lift, lean: 2.5f + 1.8f * sunk, stretch: 0.025f - 0.065f * sunk, drop: 1.7f * sunk, glow: 0.95f + 0.12f * sunk)
                .A(1.5f - 2 * sunk + 1.2f * Math.Max(0, -late), -4.5f * late).B(1.5f - 2 * sunk + 1.2f * Math.Max(0, late), 4.5f * late);
            p.Roll = -3.2f * swing;
            return p;
        }

        // Two breaths: one with both shoulders, and one in which it hitches the mossy one up and lets it fall.
        static Pose Breathing(float at)
        {
            float breath = (at * 2) % 1;
            float full = breath < 0.4f ? Ease(breath / 0.4f) : 1 - Ease((breath - 0.4f) / 0.6f);
            float hitch = at < 0.5f ? 0 : breath < 0.45f ? Ease(breath / 0.45f) : breath < 0.6f ? 1 : 1 - Ease(Math.Min(1, (breath - 0.6f) / 0.22f));
            var p = P(1.6f * full, 0.4f * full, stretch: 0.035f * full - 0.012f, lean: 1 - 1.6f * full, drop: 0.7f * (1 - full), glow: 0.88f + 0.24f * full);
            p.RaiseA += 3 * hitch;
            p.AheadA -= 1.5f * hitch;
            p.Roll = 2.4f * hitch - 0.6f * full;
            return p;
        }

        static float Ease(float u) => u * u * (3 - 2 * u);

        // Rocked by a blow and back; it does not give more than a little.
        static Pose Flinching(int frame)
        {
            float u = new[] { 0.7f, 1, 0.65f, 0.3f, 0.1f }[Math.Max(0, Math.Min(FlinchFrames - 1, frame))];
            var p = P(1.5f * u, -1.5f * u, -0.08f * u, lean: 1 - 3 * u, stretch: -0.012f - 0.02f * u, drop: 0.7f, shove: -1.4f * u, glow: 0.88f + 0.6f * u);
            p.Roll = 1.8f * u;
            return p;
        }

        // ---- The frames between two poses that do not follow on. ----

        public static int JointsBetween(int from, int fromFrame, int to, int toFrame)
        {
            var a = Of(PoseOf(from, fromFrame));
            var b = Of(PoseOf(to, toFrame));
            // How much of each a frame may bring.
            var step = new[] { 5, 5, 0.28f, 5, 5, 0.28f, 4, 4, 4, 4, 3.5f, 0.05f, 3, 3, 2, 1, 1, 1, 1, 1, 3, 1 };
            float most = 0;
            for (int i = 0; i < Values; i++) most = Math.Max(most, Math.Abs(a[i] - b[i]) / step[i]);
            return most <= 1 ? 0 : Math.Min(5, (int)Math.Ceiling(most) - 1);
        }

        public static PixelImage DrawJoint(BossView view, int from, int fromFrame, int to, int toFrame, int step, int joints, int phase) =>
            Render(view, Lerp(PoseOf(from, fromFrame), PoseOf(to, toFrame), Ease(step / (joints + 1f))), null, phase, out _);

        public static PixelImage Draw(BossView view, int what, int frame, int phase) => what < 32 ? Draw(view, (WardenPose)what, frame, phase) : Render(view, PoseOf(what, frame), null, phase, out _);
    }
}

using System;

namespace Game.Client
{
    // How the lava titan's weight moves (Docs/BossMotion.md): the slowest of them all. It throws itself onto a foot, all of
    // it sinks and rings after it, and it stands there a moment before the next; what it does with its body it does with
    // the fire in it too, swelling hot and burning down. When a blow lands is not told here.
    static partial class LavaTitanArt
    {
        // The floor one stride (both feet) covers, and one of its run (tiles): a stride a little longer than its short legs
        // reach, so a foot drags two pixels before it comes up.
        public const float StrideTiles = (StepPixels + 2) * 2 / 16f, RunTiles = 4;
        const float StepPixels = 16;
        const int WalkFrames = 24, StepFrames = WalkFrames / 2;
        public const int FlinchFrames = 5, FallFrames = 32;
        // Of a wind-up's frames, how many still carry the pose of the blow before it.
        public const int LinkFrames = 10;
        // A wind-up's last two frames are its fullest pose, shaking under the strain for the last part of it.
        const float Strained = 0.8f, StrainRate = 22;
        // How far through a step the foot lands.
        const float Lands = 0.65f;

        public static bool StepsDown(int frame) => frame == 8 || frame == 8 + StepFrames;

        // A wind-up's frame for how far through it is (0..1).
        public static int WindFrame(LavaTitanPose pose, float progress, float now)
        {
            int rises = FramesOf(pose) - 2;
            return progress >= Strained ? rises + (int)(now * StrainRate) % 2 : Math.Max(0, Math.Min(rises - 1, (int)(progress / Strained * rises)));
        }

        // A pose and the blow it comes out of (none: from its feet), as one number.
        public static int Linked(LavaTitanPose pose, int frame, LavaTitanPose? after) => (int)pose + (after is LavaTitanPose blow && frame < LinkFrames ? 32 * (int)blow : 0);

        public static LavaTitanPose PoseIn(int what) => (LavaTitanPose)(what & 31);

        // The pose of a blow while it is still down where it struck.
        static Pose HeldOf(LavaTitanPose blow)
        {
            var (frames, stages) = BlowOf(blow).Value;
            return frames[Math.Max(0, Array.LastIndexOf(stages, Stage.Held))];
        }

        // How long after it lands a blow is still down.
        static float HeldSeconds(LavaTitanPose blow)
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
            float left = 1 - Ease(Math.Min(1, frame / (float)LinkFrames));
            return Sum((pose, 1), (HeldOf((LavaTitanPose)(what >> 5)), left), (Rest, -left));
        }

        // How its flames and the heat in its seams flicker: not at every frame of what runs fast.
        static int NoiseOf(LavaTitanPose pose, int frame) => pose == LavaTitanPose.Walk ? frame / 2 : frame;

        // ---- Adding poses. ----

        const int Values = 23;

        static Pose Stands(this Pose p, float stepA = 0, float stepB = 0, float roll = 0, float drop = 0, float shove = 0)
        {
            (p.StepA, p.StepB, p.Roll, p.Drop, p.Shove) = (stepA, stepB, roll, drop, shove);
            return p;
        }

        static float[] Of(Pose p) => new[]
        {
            p.AFlex, p.AOut, p.BFlex, p.BOut, p.Lean, p.Squash, p.Lift, p.LegA, p.LegB, p.Dip, p.Heat, p.Core, p.Fist, p.Flame, p.Glow, p.Shake, p.Sink, p.Kindle,
            p.StepA, p.StepB, p.Roll, p.Drop, p.Shove,
        };

        static Pose Made(float[] v) => new Pose
        {
            AFlex = v[0], AOut = v[1], BFlex = v[2], BOut = v[3], Lean = v[4], Squash = v[5], Lift = Math.Max(0, v[6]), LegA = Math.Max(0, v[7]), LegB = Math.Max(0, v[8]),
            Dip = v[9], Heat = Math.Max(0, v[10]), Core = Math.Max(0, v[11]), Fist = Math.Max(0, v[12]), Flame = Math.Max(0, v[13]), Glow = Math.Max(0, v[14]),
            Shake = Math.Max(0, v[15]), Sink = Math.Max(0, v[16]), Kindle = Math.Max(0, v[17]), StepA = v[18], StepB = v[19], Roll = v[20], Drop = Math.Max(0, v[21]), Shove = v[22],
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

        static float Ease(float u) => u * u * (3 - 2 * u);

        // Through key poses without stopping at each: still at the first and the last only.
        static Pose Risen(float t, params (float At, Pose Pose)[] keys)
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
        static (float At, Pose Pose)[] WayUp(LavaTitanPose pose) => pose switch
        {
            // Both fists hauled up past its chest, the back straightening under them.
            LavaTitanPose.Heave => new[]
            {
                (0, Rest), (0.32f, P(26, -4, 26, -4, 9, -0.03f, dip: 6, heat: 0.58f, core: 0.4f, fist: 0.4f, glow: 0.5f).Stands(drop: 3)),
                (0.66f, P(98, 10, 98, 10, -3, 0.01f, dip: -2, heat: 0.7f, core: 0.5f, fist: 0.7f, flame: 0.6f, glow: 0.7f).Stands(drop: 0.5f)), (1, Heaved),
            },
            // Its weight over the far foot, the arm drawn back behind it, the foot coming up last.
            LavaTitanPose.Wind => new[]
            {
                (0, Rest), (0.3f, P(30, 26, 20, 4, 4, -0.03f, heat: 0.58f, core: 0.4f, fist: 0.4f, glow: 0.5f).Stands(roll: 3, drop: 2.5f)),
                (0.66f, P(134, 46, 42, 18, -14, -0.04f, legA: 2, dip: -3, heat: 0.68f, core: 0.45f, fist: 0.8f, flame: 0.7f, glow: 0.7f).Stands(roll: 4.5f, drop: 0.8f)), (1, Wound),
            },
            LavaTitanPose.Call => new[]
            {
                (0, Rest), (0.36f, P(24, -8, 24, -8, 10, -0.04f, dip: 7, heat: 0.65f, core: 0.6f, fist: 0.3f, flame: 0.5f, glow: 0.6f).Stands(drop: 3)),
                (0.68f, P(92, 26, 92, 26, -5, 0.02f, heat: 0.78f, core: 0.8f, fist: 0.4f, flame: 0.8f, glow: 0.8f)), (1, Called),
            },
            // The arms opened first, then closed round the heart as it swells.
            LavaTitanPose.Swell => new[]
            {
                (0, Rest), (0.42f, P(24, 34, 24, 34, -5, 0.03f, heat: 0.7f, core: 0.6f, flame: 0.55f, glow: 0.6f)), (1, Swollen),
            },
            LavaTitanPose.Brace => new[]
            {
                (0, Rest), (0.4f, P(46, 26, 46, 26, -4, 0.02f, dip: -2, heat: 0.65f, core: 0.6f, glow: 0.6f)), (1, Braced),
            },
            // Down on its near leg, then the one fist up.
            LavaTitanPose.Kneel => new[]
            {
                (0, Rest), (0.34f, P(24, 4, 18, 16, 10, -0.05f, dip: 5, heat: 0.6f, core: 0.4f, fist: 0.4f, glow: 0.5f).Stands(2, -2, 0, 4)),
                (0.68f, P(92, 9, 26, 22, 5, -0.05f, heat: 0.7f, core: 0.5f, fist: 0.8f, glow: 0.7f).Stands(3, -3, 3, 4)), (1, Knelt),
            },
            LavaTitanPose.Stoop => new[]
            {
                (0, Rest), (0.42f, P(22, 14, 4, 6, 2, -0.01f, heat: 0.58f, core: 0.4f, fist: 0.4f, glow: 0.5f).Stands(-1, 2, 3, 1)), (1, Stooped),
            },
            LavaTitanPose.Lift => new[]
            {
                (0, Rest), (0.36f, P(6, 14, 10, 18, 5, -0.035f, dip: 3, heat: 0.6f, glow: 0.5f).Stands(roll: 5, drop: 2.5f)),
                (0.66f, P(12, 24, 14, 26, -3, 0, legA: 5, heat: 0.7f, core: 0.4f, glow: 0.65f).Stands(roll: 6.5f, drop: 0.5f)), (1, Lifted),
            },
            LavaTitanPose.Ignite => new[]
            {
                (0, Rest), (0.35f, P(36, -14, 36, -14, 12, -0.07f, dip: 8, heat: 0.7f, core: 0.8f, fist: 0.4f, flame: 0.5f, glow: 0.7f).Stands(drop: 4.5f)),
                (0.7f, P(94, 38, 94, 38, -5, 0.02f, heat: 0.95f, core: 1, fist: 0.7f, flame: 1, glow: 0.9f)), (1, Ignited),
            },
            // Low, the shoulders down and the arms back, one foot set behind it.
            _ => new[]
            {
                (0, Rest), (0.4f, P(14, 18, 14, 18, -6, 0.02f, dip: -4, heat: 0.65f, core: 0.5f, flame: 0.6f, glow: 0.7f).Stands(2, -3, shove: -2)),
                (1, P(-34, 22, -34, 22, 21, -0.05f, dip: 13, heat: 0.9f, core: 0.8f, fist: 0.4f, flame: 0.9f, glow: 1).Stands(4, -6, 0, 5, -2.5f)),
            },
        };

        static Pose WindUpPose(LavaTitanPose pose, int frame)
        {
            int full = FramesOf(pose) - 2;
            // Moving from its first frame on.
            float t = Math.Min(1, (frame + 0.6f) / (full + 0.6f));
            var keys = WayUp(pose);
            // The body is ahead of the arms the whole way.
            var made = Risen(Math.Min(1, t * 1.15f), keys);
            var arms = Risen(Math.Max(0, (t - 0.1f) / 0.9f), keys);
            (made.AFlex, made.AOut, made.BFlex, made.BOut) = (arms.AFlex, arms.AOut, arms.BFlex, arms.BOut);
            // First of all its weight goes down into its knees.
            float sink = t < 0.3f ? (float)Math.Pow(Math.Sin(Math.PI * t / 0.3f), 2) : 0;
            made.Drop += 1.8f * sink;
            made.Dip += 3 * sink;
            made.Lean += 2 * sink;
            // Shaking at the top of it.
            if (frame > full)
            {
                made.Lean += made.Lean < 0 ? -0.9f : 0.9f;
                made.AFlex += 2;
                made.BFlex -= 2;
                made.Roll += 0.8f;
                made.Core += 0.2f;
                made.Heat += 0.06f;
            }
            return made;
        }

        // ---- On its feet. ----

        // What is left of a footfall so far after it (of a step): down at once, up slowly, past it and still.
        static float Sunk(float after) => after < 0.1f ? (float)Math.Sin(Math.PI / 2 * after / 0.1f) : (float)(Math.Exp(-(after - 0.1f) * 5) * Math.Cos((after - 0.1f) * 6.5f));

        // One heavy step and then the other: it goes over with all of it, the foot lands, everything sinks after it and
        // rings, and it stands on it a moment while the floor still shakes. The picture moves on evenly under it, so what
        // stands still on the floor goes back in it.
        static Pose Walking(int frame)
        {
            float at = frame / (float)WalkFrames, u = (frame % StepFrames) / (float)StepFrames;
            bool first = frame < StepFrames;
            float goes = Ease(Math.Min(1, u / Lands)), shove = StepPixels * (goes - u - 0.175f);
            float w = Math.Max(0, Math.Min(1, (u - 0.04f) / (Lands - 0.04f)));
            float ahead = StepPixels * (2 * Ease(w) - 0.5f - u), planted = StepPixels * (0.5f - u), lift = 5 * (float)Math.Sin(Math.PI * Math.Pow(w, 0.85));
            float after = (u - Lands + 1) % 1, sunk = Sunk(after), nod = Sunk((after + 0.9f) % 1);
            // The arms hang after the body: the one behind while its foot is ahead.
            float swing = (float)Math.Cos(2 * Math.PI * (at - 0.6f));
            var p = P(5 - 13 * swing, 5 + 5 * Math.Max(0, sunk), 5 + 13 * swing, 5 + 5 * Math.Max(0, sunk), 4 + 3.5f * sunk, 0.012f - 0.04f * sunk,
                legA: first ? lift : 0, legB: first ? 0 : lift, dip: 2 + 6 * nod, heat: 0.48f + 0.2f * Math.Max(0, sunk), core: 0.3f + 0.35f * Math.Max(0, nod), flame: 0.42f + 0.3f * Math.Max(0, nod),
                shake: after < 0.3f ? 0.5f * (1 - after / 0.3f) : 0);
            return p.Stands(first ? ahead : planted, first ? planted : ahead, 4 * (float)Math.Sin(2 * Math.PI * (at + 0.05f)), 1 + 3 * sunk, shove);
        }

        // Its shoulders down and its arms trailing, thrown from one foot onto the other.
        static Pose Rushing(float at)
        {
            float a = (float)Math.Cos(2 * Math.PI * at), b = -a, up = (float)Math.Sin(2 * Math.PI * at), hop = Math.Abs(up);
            return P(-38 + 10 * a, 20, -38 - 10 * a, 20, 23 + 2 * hop, -0.045f + 0.05f * hop, lift: 2.5f * hop, legA: 6 * Math.Max(0, -up), legB: 6 * Math.Max(0, up), dip: 14 - 3 * hop,
                heat: 0.95f, core: 0.8f, fist: 0.4f, flame: 0.8f + 0.25f * hop, glow: 1).Stands(9 * a, 9 * b, 3.2f * up, 3.5f * (1 - hop), 2);
        }

        // A bellows: drawn in slowly, the heart swelling white with it, held, and let go all at once, the fire leaping off
        // its shoulders and the head going down after it.
        static Pose Breathing(float at)
        {
            float full = at < 0.5f ? Ease(at / 0.5f) : at < 0.58f ? 1 : 1 - Ease(Math.Min(1, (at - 0.58f) / 0.24f));
            float vents = at > 0.54f && at < 0.92f ? (float)Math.Pow(Math.Sin(Math.PI * (at - 0.54f) / 0.38f), 2) : 0;
            return P(3 * full - 2 * vents, 2 + 7 * full, 3 * full - 2 * vents, 2 + 7 * full, 1.5f - 4 * full + 2.5f * vents, 0.045f * full - 0.012f - 0.012f * vents, dip: 2 - 6 * full + 6 * vents,
                heat: 0.45f + 0.3f * full, core: 0.26f + 0.75f * full, flame: 0.36f + 0.15f * full + 0.75f * vents, glow: 0.32f + 0.4f * full).Stands(drop: 1.2f * (1 - full) + 0.6f * vents);
        }

        // Rocked by a blow and back; sparks of its own heat show through.
        static Pose Flinching(int frame)
        {
            float u = new[] { 0.7f, 1, 0.65f, 0.3f, 0.1f }[Math.Max(0, Math.Min(FlinchFrames - 1, frame))];
            return P(5 * u, 2 + 7 * u, -3 * u, 2 + 4 * u, 1.5f - 4.5f * u, -0.012f - 0.02f * u, dip: 2 + 5 * u, heat: 0.45f + 0.35f * u, core: 0.26f + 0.7f * u, flame: 0.36f + 0.3f * u, glow: 0.32f + 0.6f * u)
                .Stands(0, 0, -2 * u, 1.2f, -1.4f * u);
        }

        // ---- Its fall: the fire goes out of it. Thrown back with the heart flaring, a step to hold itself, down on its
        // knees, then on its fists; the heart beats up once more, and it goes dark from the hands inward, black rock. ----

        public const int FallKnees = 14, FallFists = 20, FallLast = 23;

        static Pose Falling(int frame)
        {
            var hit = P(26, 44, 14, 52, -13, 0.03f, dip: -9, heat: 1.1f, core: 1.3f, flame: 1.2f, glow: 1, shake: 0.4f).Stands(0, 0, -4, 1, -2.5f);
            var reels = P(16, 22, 30, 16, 9, -0.03f, dip: 8, heat: 0.75f, core: 0.3f, flame: 0.4f, glow: 0.7f).Stands(7, -2, 4, 2.5f, 3);
            var knees = P(-6, 24, -4, 28, 3, -0.05f, dip: 9, heat: 0.5f, core: 0.55f, flame: 0.2f, glow: 0.5f).Stands(4, -2, 1, 9.5f, 1.5f);
            var hangs = P(4, 14, 6, 16, 6, -0.03f, dip: 12, heat: 0.45f, core: 0.25f, flame: 0.15f, glow: 0.4f).Stands(4, -2, 1, 8.5f, 1.5f);
            var fists = P(36, 10, 30, 13, 27, -0.09f, dip: 14, heat: 0.4f, core: 0.3f, flame: 0.1f, glow: 0.3f).Stands(4, -2, -2, 9.5f, 3);
            var flares = P(33, 12, 28, 15, 20, -0.05f, dip: 2, heat: 0.75f, core: 1.4f, flame: 0.9f, glow: 1).Stands(4, -2, -1, 8.5f, 2.5f);
            var dark = P(38, 12, 32, 15, 28, -0.11f, dip: 19, heat: 0.05f, core: 0, flame: 0, glow: 0, kindle: 0).Stands(4, -2, -3, 10, 3);
            (int At, Pose Pose)[] keys = { (0, Rest), (3, hit), (9, reels), (FallKnees, knees), (FallKnees + 2, hangs), (FallFists, fists), (FallLast, flares), (FallFrames - 1, dark) };
            for (int i = 1; i < keys.Length; i++)
            {
                if (frame > keys[i].At) continue;
                float u = (frame - keys[i - 1].At) / (float)(keys[i].At - keys[i - 1].At);
                // Its weight falls; the rest it does itself.
                bool drops = i == 3 || i == 5;
                return Lerp(keys[i - 1].Pose, keys[i].Pose, drops ? u * u : i == 1 ? 1 - (1 - u) * (1 - u) : Ease(u));
            }
            return dark;
        }

        public static float FallSeconds(int frame) => frame < 3 ? 0.045f : frame == 3 ? 0.09f : frame < 9 ? 0.075f : frame < FallKnees ? 0.042f : frame == FallKnees ? 0.07f : frame == FallKnees + 1 ? 0.1f
            : frame == FallKnees + 2 ? 0.3f : frame < FallFists ? 0.05f : frame == FallFists ? 0.32f : frame < FallLast ? 0.09f : frame == FallLast ? 0.2f : 0.11f;

        // ---- The frames between two poses that do not follow on. ----

        public static int JointsBetween(int from, int fromFrame, int to, int toFrame)
        {
            var a = Of(PoseOf(from, fromFrame));
            var b = Of(PoseOf(to, toFrame));
            // How much of each a frame may bring.
            var step = new[] { 15, 13, 15, 13, 4, 0.04f, 3, 4, 4, 6, 0.5f, 0.6f, 0.8f, 0.6f, 0.6f, 9, 9, 0.5f, 4, 4, 3.5f, 2, 2.5f };
            float most = 0;
            for (int i = 0; i < Values; i++) most = Math.Max(most, Math.Abs(a[i] - b[i]) / step[i]);
            return most <= 1 ? 0 : Math.Min(5, (int)Math.Ceiling(most) - 1);
        }

        public static PixelImage DrawJoint(BossView view, int from, int fromFrame, int to, int toFrame, int step, int joints, int phase) =>
            Render(view, Lerp(PoseOf(from, fromFrame), PoseOf(to, toFrame), Ease(step / (joints + 1f))), step, toFrame + step, phase, out _);

        public static PixelImage Draw(BossView view, int what, int frame, int phase) => what < 32 ? Draw(view, (LavaTitanPose)what, frame, phase) : Render(view, PoseOf(what, frame), frame, frame, phase, out _);
    }
}

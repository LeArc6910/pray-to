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
        public const int FlinchFrames = 8, FallFrames = 32;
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

        const int Values = 25;

        static Pose Stands(this Pose p, float stepA = 0, float stepB = 0, float roll = 0, float drop = 0, float shove = 0)
        {
            (p.StepA, p.StepB, p.Roll, p.Drop, p.Shove) = (stepA, stepB, roll, drop, shove);
            return p;
        }

        static Pose Stares(this Pose p, float look, float bulge)
        {
            (p.Look, p.Bulge) = (look, bulge);
            return p;
        }

        static float[] Of(Pose p) => new[]
        {
            p.AFlex, p.AOut, p.BFlex, p.BOut, p.Lean, p.Squash, p.Lift, p.LegA, p.LegB, p.Dip, p.Heat, p.Core, p.Fist, p.Flame, p.Glow, p.Shake, p.Sink, p.Kindle,
            p.StepA, p.StepB, p.Roll, p.Drop, p.Shove, p.Look, p.Bulge,
        };

        static Pose Made(float[] v) => new Pose
        {
            AFlex = v[0], AOut = v[1], BFlex = v[2], BOut = v[3], Lean = v[4], Squash = v[5], Lift = Math.Max(0, v[6]), LegA = Math.Max(0, v[7]), LegB = Math.Max(0, v[8]),
            Dip = v[9], Heat = Math.Max(0, v[10]), Core = Math.Max(0, v[11]), Fist = Math.Max(0, v[12]), Flame = Math.Max(0, v[13]), Glow = Math.Max(0, v[14]),
            Shake = Math.Max(0, v[15]), Sink = Math.Max(0, v[16]), Kindle = Math.Max(0, v[17]), StepA = v[18], StepB = v[19], Roll = v[20], Drop = Math.Max(0, v[21]), Shove = v[22], Look = v[23], Bulge = Math.Max(0, v[24]),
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
        static float Sunk(float after) => after < 0.1f ? (float)Math.Sin(Math.PI / 2 * after / 0.1f) : (float)(Math.Exp(-(after - 0.1f) * 3.8f) * Math.Cos((after - 0.1f) * 5.2f));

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
            // Before a foot comes up all of it goes over the other and down into that knee.
            float gives = u < 0.3f ? (float)Math.Pow(Math.Sin(Math.PI * u / 0.3f), 2) : 0, over = (first ? 1 : -1) * (float)Math.Sin(Math.PI * Math.Min(1, (u + 0.12f) / 0.95f));
            // The arms hang after the body: the one behind while its foot is ahead.
            float swing = (float)Math.Cos(2 * Math.PI * (at - 0.6f));
            var p = P(5 - 13 * swing, 5 + 5 * Math.Max(0, sunk), 5 + 13 * swing, 5 + 5 * Math.Max(0, sunk), 4 + 5 * sunk, 0.012f - 0.055f * sunk - 0.012f * gives,
                legA: first ? lift : 0, legB: first ? 0 : lift, dip: 2 + 6 * nod, heat: 0.48f + 0.2f * Math.Max(0, sunk), core: 0.3f + 0.35f * Math.Max(0, nod), flame: 0.42f + 0.3f * Math.Max(0, nod),
                shake: after < 0.3f ? 0.5f * (1 - after / 0.3f) : 0);
            return p.Stands(first ? ahead : planted, first ? planted : ahead, 5 * over, 1 + 3.8f * sunk + 1.8f * gives, shove);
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
            // The fists hang on the ends of long arms: up after the chest, and down after it.
            float late = (at + 1 - 0.09f) % 1, hung = late < 0.5f ? Ease(late / 0.5f) : late < 0.58f ? 1 : 1 - Ease(Math.Min(1, (late - 0.58f) / 0.24f));
            return P(6 * hung - 3 * vents, 2 + 8 * hung, 5 * hung - 3 * vents, 2 + 8 * hung, 1.5f - 4 * full + 2.5f * vents, 0.045f * full - 0.012f - 0.012f * vents, dip: 2 - 6 * full + 6 * vents,
                heat: 0.45f + 0.3f * full, core: 0.26f + 0.75f * full, flame: 0.36f + 0.15f * full + 0.75f * vents, glow: 0.32f + 0.4f * full).Stands(drop: 1.2f * (1 - full) + 0.6f * vents);
        }

        // Rocked by a blow and back: the feet stay, the ribs are driven back over them with the neck drawn in, the shoulders
        // open first on the way up and the fists swing after all of it.
        static Pose Flinching(int frame)
        {
            int f = Math.Max(0, Math.Min(FlinchFrames - 1, frame));
            float u = new[] { 0.65f, 1, 0.85f, 0.5f, 0.2f, 0, -0.08f, 0 }[f], fists = new[] { 0, 0.35f, 0.85f, 1, 0.55f, -0.1f, -0.3f, -0.1f }[f], opens = new[] { 0, 0, 0.3f, 1, 0.8f, 0.4f, 0.15f, 0 }[f];
            float heat = Math.Max(0, u);
            return P(14 * fists, 2 + 5 * u + 10 * opens, 9 * fists, 2 + 4 * u + 9 * opens, 1.5f - 5.5f * u, -0.012f - 0.035f * u, dip: 2 + 9 * u - 5 * opens, heat: 0.45f + 0.35f * heat, core: 0.26f + 0.7f * heat, flame: 0.36f + 0.3f * heat, glow: 0.32f + 0.6f * heat)
                .Stands(0, 0, -2.5f * u, 1.2f + 0.8f * heat, -2.6f * u);
        }

        // ---- Coming round: the head is there before the body, the feet go round under it, the outer one is set down again at
        // the end, and the far fist is the last to stop. ----

        // Of the frames of one way round, how many are the turning itself; the rest are its end.
        public const int TurnSteps = 6, TurnWay = TurnSteps + 7;

        static Pose Turning(int f, int way)
        {
            if (f < TurnSteps)
            {
                float a = (float)Math.Cos(2 * Math.PI * f / TurnSteps), b = -a, up = (float)Math.Sin(2 * Math.PI * f / TurnSteps);
                return P(4 + 5 * a, 9, 4 + 5 * b, 9, 5, -0.02f, legA: 3 * Math.Max(0, up), legB: 3 * Math.Max(0, -up), dip: 3, heat: 0.5f, core: 0.35f, flame: 0.45f, glow: 0.4f).Stands(2 * a, 2 * b, 2 * way, 2, 0.5f).Stares(2 * way, 0);
            }
            float t = (f - TurnSteps + 1) / (float)(TurnWay - TurnSteps), foot = t < 0.45f ? (float)Math.Sin(Math.PI * t / 0.45f) : 0, lands = t < 0.45f ? 0 : (float)(Math.Exp(-(t - 0.45f) * 5) * Math.Cos((t - 0.45f) * 5));
            // It swings on past the body and comes back.
            float swings = (float)(Math.Exp(-2.2f * t) * Math.Cos(t * 5.2f)), left = 1 - Ease(t);
            float near = way > 0 ? 4 * left : 16 * swings, far = way > 0 ? 16 * swings : 4 * left;
            return P(near, 2 + 5 * Math.Abs(way > 0 ? left : swings), far, 2 + 5 * Math.Abs(way > 0 ? swings : left), 1.5f + 2.5f * lands, -0.012f - 0.03f * Math.Max(0, lands), legA: way > 0 ? 0 : 3.5f * foot, legB: way > 0 ? 3.5f * foot : 0,
                dip: 2 + 3 * lands, heat: 0.45f, core: 0.26f, flame: 0.36f, glow: 0.32f).Stands(0, 0, -2.5f * way * left, 1.2f + 2 * Math.Max(0, lands)).Stares(way * left * 0.8f, 0);
        }

        // ---- Up again after it was spent: the heart takes first, while it is still down; then the knees; then the back. ----

        public const int RiseFrames = 12;
        public const float RiseSeconds = 0.55f;

        static Pose Rising(float t)
        {
            var lit = Spent;
            (lit.Core, lit.Glow, lit.Heat, lit.Dip) = (1.3f, 0.7f, 0.45f, 4);
            var knees = P(38, 14, 6, 13, 17, -0.05f, dip: 4, heat: 0.6f, core: 1.1f, flame: 0.3f, glow: 0.8f).Stands(3, -2, 2, 2.5f, 1);
            return Keys(t, (0, Spent), (0.38f, lit), (0.7f, knees), (1, P(12, 14, 6, 12, 5, -0.02f, dip: 0, heat: 0.6f, core: 0.8f, flame: 0.6f, glow: 0.7f).Stands(1, 0, 0, 1)));
        }

        // ---- Its fall: the fire goes out of it. Thrown back with the heart flaring, a step to hold itself, down on its
        // knees, then on its fists; the heart beats up once more, and it goes dark from the hands inward, black rock. ----

        public const int FallKnees = 14, FallFists = 20, FallLast = 23, FallRibs = 27;

        // Its balance gone, one knee, the one hand, the other; the heart once more; and then the whole of it down on its ribs,
        // wide and flat and dark, a heap where a titan was.
        static Pose Falling(int frame)
        {
            var hit = P(26, 44, 14, 52, -13, 0.03f, dip: -9, heat: 1.1f, core: 1.3f, flame: 1.2f, glow: 1, shake: 0.4f).Stands(0, 0, -4, 1, -2.5f);
            var reels = P(22, 34, 34, 30, 9, -0.02f, legA: 2, dip: 4, heat: 0.75f, core: 0.3f, flame: 0.4f, glow: 0.7f).Stands(8, -3, 7, 2, 4);
            var knees = P(6, 26, -4, 28, 6, -0.06f, dip: 9, heat: 0.5f, core: 0.55f, flame: 0.2f, glow: 0.5f).Stands(7, -4, 6, 8, 2);
            var hangs = P(20, 18, 2, 20, 9, -0.05f, dip: 12, heat: 0.45f, core: 0.25f, flame: 0.15f, glow: 0.4f).Stands(7, -4, 6, 8, 2);
            var fists = P(50, 14, 22, 18, 25, -0.09f, dip: 13, heat: 0.4f, core: 0.3f, flame: 0.1f, glow: 0.3f).Stands(7, -4, 5, 10, 3);
            var flares = P(46, 16, 30, 20, 17, -0.06f, dip: 2, heat: 0.75f, core: 1.4f, flame: 0.9f, glow: 1).Stands(7, -4, 3, 9, 3);
            var ribs = P(58, 40, 50, 46, 38, -0.2f, dip: 20, heat: 0.4f, core: 0.5f, flame: 0.2f, glow: 0.5f).Stands(8, -6, 0, 17, 4);
            var dark = P(56, 44, 48, 50, 36, -0.19f, dip: 24, heat: 0.05f, core: 0, flame: 0, glow: 0, kindle: 0).Stands(8, -6, 0, 17, 4);
            (int At, Pose Pose)[] keys = { (0, Rest), (3, hit), (9, reels), (FallKnees, knees), (FallKnees + 2, hangs), (FallFists, fists), (FallLast, flares), (FallRibs, ribs), (FallFrames - 1, dark) };
            for (int i = 1; i < keys.Length; i++)
            {
                if (frame > keys[i].At) continue;
                float u = (frame - keys[i - 1].At) / (float)(keys[i].At - keys[i - 1].At);
                // Its weight falls; the rest it does itself.
                bool drops = i == 3 || i == 5 || i == 7;
                return Lerp(keys[i - 1].Pose, keys[i].Pose, i == 7 ? (float)Math.Pow(u, 1.7f) : drops ? u * u : i == 1 ? 1 - (1 - u) * (1 - u) : Ease(u));
            }
            return dark;
        }

        public static float FallSeconds(int frame) => frame < 3 ? 0.045f : frame == 3 ? 0.09f : frame < 9 ? 0.07f : frame == 9 ? 0.22f : frame < FallKnees ? 0.042f : frame == FallKnees ? 0.07f : frame == FallKnees + 1 ? 0.1f
            : frame == FallKnees + 2 ? 0.2f : frame < FallFists ? 0.05f : frame == FallFists ? 0.24f : frame < FallLast ? 0.09f : frame == FallLast ? 0.24f : frame < FallRibs ? 0.045f : frame == FallRibs ? 0.2f : 0.11f;

        // How long after the last blow it is down for good.
        public static float FallsFor()
        {
            float seconds = 0;
            for (int f = 0; f < FallRibs; f++) seconds += FallSeconds(f);
            return seconds;
        }

        // ---- The frames between two poses that do not follow on. ----

        public static int JointsBetween(int from, int fromFrame, int to, int toFrame)
        {
            var a = Of(PoseOf(from, fromFrame));
            var b = Of(PoseOf(to, toFrame));
            // How much of each a frame may bring.
            var step = new[] { 15, 13, 15, 13, 4, 0.04f, 3, 4, 4, 6, 0.5f, 0.6f, 0.8f, 0.6f, 0.6f, 9, 9, 0.5f, 4, 4, 3.5f, 2, 2.5f, 2, 1 };
            float most = 0;
            for (int i = 0; i < Values; i++) most = Math.Max(most, Math.Abs(a[i] - b[i]) / step[i]);
            return most <= 1 ? 0 : Math.Min(5, (int)Math.Ceiling(most) - 1);
        }

        public static PixelImage DrawJoint(BossView view, int from, int fromFrame, int to, int toFrame, int step, int joints, int phase) =>
            Render(view, Lerp(PoseOf(from, fromFrame), PoseOf(to, toFrame), Ease(step / (joints + 1f))), step, toFrame + step, phase, out _);

        public static PixelImage Draw(BossView view, int what, int frame, int phase) => what < 32 ? Draw(view, (LavaTitanPose)what, frame, phase) : Render(view, PoseOf(what, frame), frame, frame, phase, out _);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Client
{
    // The samurai between her cuts (Docs/BossMotion.md): her breath and the thumb she cannot keep off the guard, her walk,
    // a blow felt, the blade taken home slowly, her end, and the frames drawn between two poses that do not follow on by
    // themselves.
    static partial class SamuraiArt
    {
        // ---- At rest: the breast sinks first, the sleeves and the trunk after it, the hat last; it stays down the longer
        // part of a breath, and comes up as little as it went. ----

        const int IdleFrames = 12;

        static SPose IdlePose(int f) => P(chest: f == 1 ? 1 : f == 10 ? -1 : 0, drop: f >= 2 && f <= 10 ? 1 : 0, nod: f >= 4 && f <= 11 ? 1 : 0);

        // Every so many breaths her fingers go to the hilt, no more than that: she stands as she stood, her weight where it
        // was (sinking over the hilt is for the draw alone). The thumb tries the guard; the wrist comes loose, and then the
        // arm falls.
        const int HabitFrames = 20;

        static SPose HabitPose(int f)
        {
            var held = P(drop: 1, grip: 1, glint: 1);
            var eased = held;
            eased.Glint = 2;
            eased.Nod = 1;
            return Keys(f / (float)(HabitFrames - 1), (0, Rest), (0.3f, held), (0.42f, eased), (0.58f, eased), (0.68f, held), (0.8f, P(drop: 1, grip: 0.82f)), (1, Rest));
        }

        // ---- Her walk: low in the hips under a level trunk, one foot and then the other slipped past a finger over the
        // floor. A foot on the floor goes back as fast as she goes on, so it does not slide; the other first comes up on its
        // toes where it stood, and only then goes forward. She sinks a pixel onto each foot as it lands. ----

        const int WalkFrames = 16;
        const float Stride = 6;
        // The floor a whole round of it covers: two strides, each foot from its farthest ahead to its farthest behind.
        public const float StrideTiles = 4 * Stride / 16;

        static SPose WalkPose(int f)
        {
            float u = f / (float)WalkFrames;
            var (a, liftA) = Treads(u);
            var (b, liftB) = Treads((u + 0.5f) % 1);
            // How long ago a foot landed, of the half a round till the next does.
            float landed = u % 0.5f * 2;
            return P(lean: 4, shove: landed < 0.3f ? 0 : 0.6f, drop: landed < 0.13f ? 3 : landed < 0.4f ? 4 : landed < 0.75f ? 3 : 2, stepA: a, stepB: b, liftA: liftA, liftB: liftB,
                nod: landed >= 0.13f && landed < 0.5f ? 2 : 1, head: 1);
        }

        static (float Step, float Lift) Treads(float u)
        {
            if (u < 0.5f) return (Stride - 4 * Stride * u, 0);
            float v = (u - 0.5f) * 2;
            // The heel up first, the toes still where they were; then through low.
            const float heel = 0.25f;
            if (v < heel) return (-Stride, 1.6f * v / heel);
            float w = (v - heel) / (1 - heel);
            return (-Stride + 2 * Stride * Ease(w), 1.6f * (1 - w * w));
        }

        // The frames a foot comes down on.
        public static bool StepsDown(int frame) => frame == 0 || frame == WalkFrames / 2;

        // ---- She stops: the foot in front half a step further, her weight caught on it with the trunk already upright, and
        // the other drawn up to it in one. The first half of the frames is for the one foot in front, the rest for the other. ----

        public const int HaltFrames = 8;
        public const float HaltSeconds = 0.05f;
        // Which half, by how far into the round of her walk she stopped (0 to 1).
        public static int HaltOf(float round) => round < 0.3f || round >= 0.8f ? 0 : HaltFrames;

        static SPose HaltPose(int f)
        {
            var pose = Keys(f % HaltFrames / (float)(HaltFrames - 1), (0, P(lean: 2, shove: 1, drop: 3, stepA: 7, stepB: -4, nod: 1)),
                (0.25f, P(lean: -1, shove: 1, drop: 4, stepA: 7, stepB: -4, nod: 2)), (0.5f, P(lean: -1, shove: 1, drop: 3, stepA: 6, stepB: -4, liftB: 1, nod: 1)),
                (0.8f, P(drop: 2, stepA: 1, stepB: 0)), (1, P(drop: 1)));
            if (f >= HaltFrames) (pose.StepA, pose.StepB, pose.LiftA, pose.LiftB) = (pose.StepB, pose.StepA, pose.LiftB, pose.LiftA);
            return pose;
        }

        // ---- Round on the spot, the knees bent: the head goes first (to the next view already), the body a step after it
        // with one foot the pivot and the other carried round; come round, the foot that stands stays and the other is set
        // by it in one, the hips giving and coming up. ----

        // The head gone first, and two for each view gone round, to her left and to her right; then the end of it.
        public const int TurnLeads = 1, TurnSteps = 4, TurnWays = TurnLeads + TurnSteps, TurnSettles = 5;
        const int TurnFrames = 2 * TurnWays + TurnSettles;
        public const float SettleSeconds = 0.045f;

        static SPose TurnPose(int f)
        {
            if (f >= 2 * TurnWays)
                return Keys((f - 2 * TurnWays) / (float)(TurnSettles - 1), (0, P(lean: 1, drop: 4, stepA: 3, stepB: -3, liftB: 1, nod: 1, saya: 2)),
                    (0.4f, P(lean: 1, drop: 4, stepA: 2, stepB: 0, nod: 2, saya: 1)), (1, P(drop: 1, stepA: 0, nod: 1)));
            int look = f < TurnWays ? 1 : -1, k = f % TurnWays;
            if (k < TurnLeads) return P(chest: 1, drop: 1, look: look);
            k -= TurnLeads;
            // The pivot under her, the other foot wide and round it.
            return P(lean: 1, drop: k % 2 == 0 ? 3 : 4, stepA: k < 2 ? 0 : 3, stepB: k < 2 ? -3 : 0, liftA: k == 2 ? 2 : 0, liftB: k == 0 ? 2 : 0, nod: 1, look: look, saya: 2);
        }

        // ---- A blow felt while she stands: her head and shoulders thrown back at once over feet that stay, a heel put down
        // behind her and the knees taking it; the hat aslant, the shoulders up, the sword arm clamped to her side. Held so a
        // moment; then the hips come back first, and the hat and the hand after them, a little past where they were. ----

        public const int FlinchFrames = 13;
        // Where she hangs at the end of being held, in seconds: a blow on top of it throws her back to just after the start.
        public const float FlinchBack = 0.03f;
        static readonly float[] FlinchTimes = { 0.03f, 0.05f, 0.06f, 0.06f, 0.04f, 0.04f, 0.04f, 0.04f, 0.045f, 0.045f, 0.045f, 0.05f, 0.05f };
        public static readonly float FlinchSeconds = FlinchTimes.Sum();

        public static int FlinchAt(float since)
        {
            int f = 0;
            for (; f < FlinchFrames - 1 && since >= FlinchTimes[f]; f++) since -= FlinchTimes[f];
            return f;
        }

        static SPose FlinchPose(int f)
        {
            var thrown = P(lean: -6, shove: -2, drop: 2, stepB: -4, head: -2, duck: 2, tilt: 3, grip: 0.7f);
            var caught = P(lean: -5, shove: -2, drop: 4, stepB: -4, head: -1, duck: 2, tilt: 3, grip: 0.7f);
            return f switch
            {
                0 => P(lean: -3, shove: -1, drop: 1, stepB: -3, head: -2, duck: 1, tilt: 2, grip: 0.5f),
                1 => thrown,
                2 => caught,
                3 => P(lean: -5, shove: -2, drop: 4, stepB: -4, head: -1, duck: 2, tilt: 2, grip: 0.7f),
                _ => Keys((f - 3) / (float)(FlinchFrames - 4), (0, P(lean: -5, shove: -2, drop: 4, stepB: -4, head: -1, duck: 2, tilt: 2, grip: 0.7f)),
                    (0.45f, P(lean: -1, shove: -1, drop: 3, stepB: -4, head: -1, duck: 1, tilt: 1, grip: 0.6f)), (0.75f, P(lean: 2, drop: 2, stepB: -3, nod: 2, grip: 0.3f)), (1, P(drop: 1, stepB: -1, nod: 1))),
            };
        }

        // ---- The blade home as slowly as she ever takes it there, over the whole of a warning. ----

        const int HomingTurn = 9, HomingSlide = 13;

        // Swung round in front of her, up and over to the scabbard. (Made when first asked for: it starts from poses of the
        // other file.)
        static SPose[] HomingFrames => _homing ??= Tween(Snapped, Turned, 5).Concat(Tween(Turned, Drawn, HomingTurn - 5)).Concat(Tween(Drawn, Home, HomingSlide)).ToArray();
        static SPose[] _homing;
        static SPose Turned => P(lean: 4, shove: 6, drop: 2, stepA: 6, stepB: -3, nod: 1, grip: 1, ahead: 5, side: 2, up: 5, yaw: 30, pitch: 82, scabbard: 0, outOf: 1);

        // The point at the mouth of the scabbard, the hand as far out as the blade is long. (Its free angle is kept as it was, or the
        // blade would swing back the other way as it comes to lie along the scabbard.)
        static SPose Drawn => P(lean: 3, shove: 6, drop: 2, stepA: 5, stepB: -3, nod: 1, grip: 1, yaw: 30, pitch: 82, outOf: 0.8f);

        // ---- Her end: thrown back by the last blow, she catches herself on the blade, on her feet yet, the knees bent and a
        // shoulder down; and there she does what she has done after every fight: the elbow comes back, the back of the
        // blade is laid to the scabbard's mouth, slid home, and the guard clicks. The hand comes off the hilt, the hat goes
        // down; and then the one knee gives, the hips after it, and the trunk last. ----

        public const int FallFrames = 36;
        // The frames she hangs on the blade, the guard clicks, her knee comes down, and her head falls on.
        public const int FallCatches = 8, FallClicks = 21, FallKneels = 28, FallBows = 32;

        public static float FallSeconds(int f) => f == FallCatches ? 0.3f : f == FallClicks ? 0.38f : f < FallCatches ? 0.05f : f < FallClicks ? 0.058f : f < FallKneels ? 0.05f : f == FallKneels ? 0.12f : 0.06f;

        static SPose FallPose(int f)
        {
            var hangs = P(lean: 8, shove: 1, drop: 6, stepA: 6, stepB: -5, nod: 3, head: 2, grip: 1, ahead: 8, side: 2, up: 10.5f, yaw: -8, pitch: -74, scabbard: 0, outOf: 0.8f);
            var raised = P(lean: 6, shove: 1, drop: 6, stepA: 6, stepB: -5, nod: 3, head: 1, chest: 1, grip: 1, ahead: 6, side: 4, up: 7, yaw: 20, pitch: 85, scabbard: 0, outOf: 1);
            // The elbow drawn back, the blade's back on the mouth.
            var laid = P(lean: 4, shove: 0, drop: 6, stepA: 5, stepB: -5, nod: 3, chest: 1, grip: 1, yaw: 20, pitch: 85, outOf: 0.8f, saya: 2);
            var home = P(lean: 5, drop: 7, stepA: 5, stepB: -5, nod: 4, duck: 1, grip: 1, glint: 3);
            var off = P(lean: 6, drop: 7, stepA: 5, stepB: -5, nod: 5, duck: 2, head: 1);
            var knee = P(lean: 5, drop: 10, stepA: 6, stepB: -3, nod: 5, duck: 2, head: 2, kneel: 1);
            var hips = P(lean: 6, drop: 12, stepA: 5, stepB: -3, nod: 5, duck: 2, head: 2, kneel: 1);
            var bowed = P(lean: 11, shove: 1, drop: 13, stepA: 4, stepB: -3, nod: 6, duck: 3, head: 5, kneel: 1, chest: 1);
            if (f <= FallCatches) return Keys(f / (float)FallCatches, (0, Rest), (0.375f, Thrown), (0.7f, P(lean: 2, shove: -1, drop: 4, stepA: 6, stepB: -5, nod: 1, head: 1, grip: 1, ahead: 7, side: 4, up: 11, yaw: -16, pitch: -40, scabbard: 0, outOf: 0.9f)), (1, hangs));
            if (f <= FallClicks) return Keys((f - FallCatches) / (float)(FallClicks - FallCatches), (0, hangs), (0.35f, raised), (0.58f, laid), (0.7f, laid), (1, home));
            if (f <= FallKneels) return Keys((f - FallClicks) / (float)(FallKneels - FallClicks), (0, home), (0.55f, off), (1, knee));
            return Keys((f - FallKneels) / (float)(FallFrames - 1 - FallKneels), (0, knee), (0.35f, hips), (1, bowed));
        }

        // ---- Between two poses that do not follow on: how many frames it takes, by how far the hand, the blade and the
        // body have to go, and each of them. ----

        public static int JointsBetween(SamuraiPose from, int at, SamuraiPose to, int then)
        {
            var (a, b) = Ends(from, at, to, then);
            float far = 0;
            void Far(float x, float y, float frame) => far = Math.Max(far, Math.Abs(x - y) / frame);
            Far(a.Lean, b.Lean, 2.5f);
            Far(a.Shove, b.Shove, 3);
            Far(a.Drop, b.Drop, 2);
            Far(a.StepA, b.StepA, 3);
            Far(a.StepB, b.StepB, 3);
            Far(a.Nod, b.Nod, 2);
            Far(a.Kneel, b.Kneel, 0.4f);
            Far(a.Duck, b.Duck, 2);
            Far(a.Grip, b.Grip, 0.3f);
            Far(a.Out, b.Out, 0.25f);
            Far(a.Ahead, b.Ahead, 4);
            Far(a.Side, b.Side, 4);
            Far(a.Up, b.Up, 4);
            if (Math.Min(a.Scabbard, b.Scabbard) < 0.5f && Math.Min(a.Grip, b.Grip) > 0.5f)
            {
                Far(a.Yaw, b.Yaw, 40);
                Far(a.Pitch, b.Pitch, 35);
                Far(a.Scabbard, b.Scabbard, 0.3f);
            }
            if (GoesHome(a, b)) far = Math.Max(far, 5);
            // Setting out, the knees give first.
            if (SetsOut(from, to)) far = Math.Max(far, 4);
            return far <= 1 ? 0 : Math.Min(5, (int)Math.Ceiling(far) - 1);
        }

        static bool SetsOut(SamuraiPose from, SamuraiPose to) => to == SamuraiPose.Walk && from == SamuraiPose.Idle;

        // The bare blade laid to the scabbard: on every way there it goes up and over, never down through her legs.
        static bool GoesHome(SPose a, SPose b) => a.Scabbard < 0.5f && a.Grip > 0.5f && b.Scabbard > 0.5f && b.Grip > 0.5f && b.Out > 0.05f;

        static (SPose From, SPose To) Ends(SamuraiPose from, int at, SamuraiPose to, int then)
        {
            var a = PoseOf(from, at);
            var b = PoseOf(to, then);
            a.Smear = b.Smear = 0;
            a.Flick = b.Flick = 0;
            while (b.Yaw - a.Yaw > 180) b.Yaw -= 360;
            while (b.Yaw - a.Yaw < -180) b.Yaw += 360;
            return (a, b);
        }

        public static PixelImage DrawJoint(BossView view, SamuraiPose from, int at, SamuraiPose to, int then, int step, int steps, int phase, int aim)
        {
            var (a, b) = Ends(from, at, to, then);
            float t = step / (float)(steps + 1);
            if (!GoesHome(a, b))
            {
                var mid = Lerp(a, b, Ease(t));
                if (SetsOut(from, to)) (mid.Drop, mid.Nod) = (mid.Drop + 2.5f * (float)Math.Sin(Math.PI * t), mid.Nod + 1);
                return Render(view, mid, phase, aim, out _);
            }
            var over = Lerp(a, b, 0.5f);
            (over.Yaw, over.Pitch, over.Scabbard, over.Out) = (30, 82, 0, 1);
            (b.Yaw, b.Pitch) = (over.Yaw, over.Pitch);
            return Render(view, t < 0.5f ? Lerp(a, over, t * 2) : Lerp(over, b, t * 2 - 1), phase, aim, out _);
        }
    }
}

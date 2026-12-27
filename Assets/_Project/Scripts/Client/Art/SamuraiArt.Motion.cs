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
        // ---- At rest: the trunk sinks with the breath and the hat follows it, a moment late. ----

        const int IdleFrames = 8;

        static SPose IdlePose(int f) => P(drop: f >= 2 && f <= 5 ? 1 : 0, nod: f >= 3 && f <= 6 ? 1 : 0);

        // Every so many breaths her hand goes to the hilt, the thumb eases the guard, and she lets it be.
        const int HabitFrames = 20;

        static SPose HabitPose(int f)
        {
            var held = P(lean: 1, drop: 1, stepB: -1, nod: 1, grip: 1, glint: 1);
            var eased = held;
            eased.Glint = 3;
            eased.Nod = 2;
            return Keys(f / (float)(HabitFrames - 1), (0, Rest), (0.32f, held), (0.45f, eased), (0.6f, eased), (0.68f, held), (1, Rest));
        }

        // ---- Her walk: heel and toe under a level trunk. A foot on the floor goes back as fast as she goes on, so it does
        // not slide; the other comes through low and quick. The hat stays behind a pixel as the weight comes over. ----

        const int WalkFrames = 12;
        const float Stride = 5;
        // The floor a whole round of it covers: two strides, each foot from its farthest ahead to its farthest behind.
        public const float StrideTiles = 4 * Stride / 16;

        static SPose WalkPose(int f)
        {
            float u = f / (float)WalkFrames;
            var (a, liftA) = Treads(u);
            var (b, liftB) = Treads((u + 0.5f) % 1);
            // Lowest with the feet apart, carried over the one that stands between.
            float apart = Math.Abs(a - b) / (2 * Stride);
            return P(lean: 2, shove: apart > 0.7f ? 0 : 0.6f, drop: apart > 0.7f ? 1 : 0, stepA: a, stepB: b, liftA: liftA, liftB: liftB, nod: apart > 0.85f ? 1 : 0);
        }

        static (float Step, float Lift) Treads(float u)
        {
            if (u < 0.5f) return (Stride - 4 * Stride * u, 0);
            float v = (u - 0.5f) * 2;
            return (-Stride + 2 * Stride * Ease(v), 3 * (float)Math.Sin(Math.PI * v));
        }

        // The frames a foot comes down on.
        public static bool StepsDown(int frame) => frame == 0 || frame == WalkFrames / 2;

        // ---- A blow felt while she stands: the hat knocked back, a heel put down behind her, and up again. ----

        public const int FlinchFrames = 5;

        static SPose FlinchPose(int f) => Keys((f + 1) / (float)FlinchFrames, (0, Rest),
            (0.4f, P(lean: -3, shove: -2, stepA: 1, stepB: -3, head: -1)),
            (0.7f, P(lean: 1, shove: -1, drop: 2, stepA: 1, stepB: -2, nod: 2)),
            (1, Rest));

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

        // ---- Her end: thrown back by the last blow, she plants the blade and goes down on a knee over it; and there she
        // does what she has done after every fight, draws it up, slides it home, and the guard clicks. Then the hand
        // comes off the hilt and the hat goes down. ----

        public const int FallFrames = 30;
        // The frames her knee comes down, the guard clicks and her head falls on.
        public const int FallKneels = 9, FallClicks = 22, FallBows = 28;

        public static float FallSeconds(int f) => f == FallKneels ? 0.38f : f == FallClicks ? 0.5f : f < FallKneels ? 0.055f : f < FallClicks ? 0.06f : 0.08f;

        static SPose FallPose(int f)
        {
            var raised = P(lean: 4, shove: 2, drop: 10, stepA: 6, stepB: -6, nod: 2, grip: 1, ahead: 6, side: 4, up: 9, yaw: 20, pitch: 85, scabbard: 0, outOf: 1);
            var laid = P(lean: 4, shove: 1, drop: 10, stepA: 5, stepB: -5, nod: 2, grip: 1, yaw: 20, pitch: 85, outOf: 0.8f);
            var home = P(lean: 5, shove: 1, drop: 11, stepA: 4, stepB: -4, nod: 3, grip: 1, glint: 3);
            var bowed = P(lean: 8, shove: 1, drop: 13, stepA: 3, stepB: -3, nod: 6, head: 4);
            if (f <= FallKneels) return Keys(f / (float)FallKneels, (0, Rest), (0.3f, Thrown), (0.6f, P(lean: 2, shove: -1, drop: 4, stepA: 5, stepB: -4, nod: 2, head: 1, grip: 1, ahead: 6, side: 4, up: 11, yaw: -16, pitch: -20, scabbard: 0, outOf: 1)), (1, Fallen));
            if (f <= FallClicks) return Keys((f - FallKneels) / (float)(FallClicks - FallKneels), (0, Fallen), (0.38f, raised), (0.62f, laid), (1, home));
            return Keys((f - FallClicks) / (float)(FallFrames - 1 - FallClicks), (0, home), (0.45f, P(lean: 5, shove: 1, drop: 11, stepA: 4, stepB: -4, nod: 3)), (1, bowed));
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
            return far <= 1 ? 0 : Math.Min(5, (int)Math.Ceiling(far) - 1);
        }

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
            if (!GoesHome(a, b)) return Render(view, Lerp(a, b, Ease(t)), phase, aim, out _);
            var over = Lerp(a, b, 0.5f);
            (over.Yaw, over.Pitch, over.Scabbard, over.Out) = (30, 82, 0, 1);
            (b.Yaw, b.Pitch) = (over.Yaw, over.Pitch);
            return Render(view, t < 0.5f ? Lerp(a, over, t * 2) : Lerp(over, b, t * 2 - 1), phase, aim, out _);
        }
    }
}

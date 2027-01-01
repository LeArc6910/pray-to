using System;

namespace Game.Client
{
    // How the silk mother carries herself outside her attacks (Docs/EffectReview/silk_mother.md 모션 반영): her front
    // legs folded before her while she waits, her steps one leg after another, her turns from the head back, a blow taken on
    // the side it came from, and how she goes down and gets up. Methods only, as in SpiderArt.Motion.cs.
    static partial class SpiderArt
    {
        // A turn's frames, for each way round: setting out on it, two turns of one view (one half of her legs steps in the
        // one, the other half in the other), and coming to rest from it.
        public const int TurnSets = 3, TurnSteps = 4, TurnStops = 6, TurnFrames = TurnSets + TurnSteps * 2 + TurnStops;
        // A flinch's frames, for each side it is taken on.
        public const int FlinchFrames = 12;
        // How many of her walk's frames she takes to set off.
        public const int SetOffFrames = 6;

        static float Eased(float u)
        {
            u = Math.Clamp(u, 0, 1);
            return u * u * (3 - 2 * u);
        }

        // Up and down again over a part of the way.
        static float Hump(float t, float from, float to) => t <= from || t >= to ? 0 : (float)Math.Sin((t - from) / (to - from) * Math.PI);

        // The same for her other side.
        static Pose Mirrored(Pose p)
        {
            var m = Lerp(p, p, 0);
            (m.Side, m.Roll, m.Yaw, m.AbTurn, m.AbRoll) = (-p.Side, -p.Roll, -p.Yaw, -p.AbTurn, -p.AbRoll);
            for (int i = 0; i < 8; i++) (m.F[i], m.O[i], m.U[i], m.T[i], m.C[i]) = (p.F[i ^ 4], p.O[i ^ 4], p.U[i ^ 4], p.T[i ^ 4], p.C[i ^ 4]);
            return m;
        }

        // At rest: on six feet, the front pair folded in front of her and off the floor.
        static Pose Waiting() => P(p0: (-3, -4, 10), p1: (1, 1, 0));

        // Two breaths. The abdomen is let down, the hind legs bending under it, lies there a moment and is slowly lifted
        // again; no foot moves but one of the folded front ones, feeling the air.
        static Pose Resting(float cycle)
        {
            float breath = cycle * 2 % 1, low = breath < 0.3f ? Eased(breath / 0.3f) : breath < 0.48f ? 1 : 1 - Eased((breath - 0.48f) / 0.52f);
            var p = Waiting();
            (p.Up, p.Pitch, p.AbUp, p.Swell, p.Fang) = (-1.5f * low, 6 * low, -2.2f * low, 0.05f * low, 0.3f * low);
            int leg = cycle < 0.5f ? 0 : 4;
            float feels = Math.Max(Hump(breath, 0.33f, 0.56f), Hump(breath, 0.56f, 0.79f));
            p.U[leg] += 6 * feels;
            p.F[leg] += 4 * feels;
            return p;
        }

        // Scuttling: a stride each way per loop. The two sets of four take turns, and in each the legs come one after
        // another from the front back, each longer on the floor than off it. Carried low in front with the front legs
        // reaching past her head; pushed on as the hind legs straighten, and the abdomen sinks as the next feet come down.
        static Pose Walking(float cycle)
        {
            const float stands = 0.65f, stride = 6.5f;
            float push = (float)Math.Cos((cycle - 0.22f) * 4 * Math.PI), sinks = (float)Math.Cos((cycle - 0.4f) * 4 * Math.PI);
            var p = P(fwd: 3.5f + 1.4f * push, up: 0.3f - 0.9f * sinks, pitch: -4 + 2.5f * sinks, abUp: 0.6f - 1.6f * sinks, abFwd: -0.7f * push, fang: 0.2f);
            p.AbTurn = 5 * (float)Math.Sin(cycle * 2 * Math.PI);
            for (int leg = 0; leg < 8; leg++)
            {
                int pair = leg % 4;
                float at = (cycle + (FirstSet(leg) ? 0 : 0.5f) + pair * 0.08f) % 1, swings = at / (1 - stands);
                if (swings < 1)
                {
                    p.F[leg] = -stride + 2 * stride * Eased(swings);
                    p.U[leg] = (pair == 0 ? 7 : 5) * (float)Math.Sin(swings * Math.PI);
                }
                else p.F[leg] = stride - 2 * stride * (at - (1 - stands)) / stands;
                (p.F[leg], p.O[leg]) = pair switch { 0 => (p.F[leg] + 5, -4), 1 => (p.F[leg] + 2, 0), 2 => (p.F[leg], -1), _ => (p.F[leg] - 2, -1) };
            }
            return p;
        }

        // Into the walk: the head down and forward and one front leg put out first, then the rest as they are needed.
        static Pose SettingOff(int frame)
        {
            float u = (frame + 1f) / (SetOffFrames + 1);
            Pose from = Waiting(), to = Walking(SetOffFrames / (float)FramesOf(SpiderPose.Walk));
            var p = Lerp(from, to, Eased(u));
            p.Pitch -= 5 * Hump(u, 0, 1);
            p.Fwd += 1.5f * Hump(u, 0, 0.8f);
            for (int leg = 0; leg < 8; leg++)
            {
                // Those that end behind where they stood are only left there; the others step.
                if (to.F[leg] < from.F[leg] + 1 && leg % 4 != 0)
                {
                    p.F[leg] = from.F[leg] + (to.F[leg] - from.F[leg]) * u;
                    continue;
                }
                float starts = leg == 4 ? 0 : leg == 0 ? 0.25f : 0.35f, ends = leg == 4 ? 0.5f : 0.95f, goes = Eased((u - starts) / (ends - starts));
                (p.F[leg], p.O[leg]) = (from.F[leg] + (to.F[leg] - from.F[leg]) * goes, from.O[leg] + (to.O[leg] - from.O[leg]) * goes);
                p.U[leg] = from.U[leg] * (1 - goes) + to.U[leg] * goes + 6 * Hump(u, starts, ends);
            }
            return p;
        }

        // And out of it: stopped by the front feet, the weight run on over them, the hind legs brought up after her one at
        // a time and the front pair folded again.
        static Pose Halting(float t)
        {
            var p = Through(t, new[]
            {
                (0, P(fwd: 6, up: -1, pitch: -8, abUp: 2.5f, abFwd: 1.5f, p0: (5, -1, 0), p1: (4, 1, 0), p2: (-3, 0, 0), p3: (-8, 0, 0))),
                (0.35f, P(fwd: 3.5f, up: -1.5f, pitch: 3, abUp: -2.5f, abFwd: 1, p0: (4, -1, 0), p1: (3, 1, 0), p2: (-1.5f, 0, 0), p3: (-8, 0, 0))),
                (0.65f, P(fwd: 0.5f, up: 0, pitch: 4, abUp: -1, p0: (-1, -2, 7), p1: (2, 1, 0), p3: (-8, 0, 0))),
                (1, Waiting()),
            });
            for (int leg = 3; leg < 8; leg += 4)
            {
                float starts = leg == 3 ? 0.1f : 0.5f, goes = Eased((t - starts) / 0.4f);
                p.F[leg] = -8 * (1 - goes);
                p.U[leg] = 5.5f * Hump(t, starts, starts + 0.4f);
            }
            return p;
        }

        // Turning to her right where she stands, and to her left.
        static Pose Turning(int frame) => frame < TurnFrames ? TurningRight(frame) : Mirrored(TurningRight(frame - TurnFrames));

        // The picture changes to the next view in the middle of each of the two turns: the body is ahead of the view before
        // and behind it after, and the feet stand where they stood.
        static Pose TurningRight(int frame)
        {
            const float view = 45, reach = 15, trails = -24;
            Pose p;
            if (frame < TurnSets)
            {
                // The head and the front leg on that side go first; the abdomen has not heard yet.
                float u = (frame + 1f) / TurnSets;
                p = Waiting();
                (p.Yaw, p.AbTurn, p.Up, p.Pitch, p.Roll) = (11 * u, -13 * u, -1.2f * u, -3 * u, 4 * u);
                (p.F[4], p.O[4], p.U[4]) = (-3 + 3 * u, -4 + 12 * u, 10 - 2 * u);
                return p;
            }
            frame -= TurnSets;
            if (frame < TurnSteps * 2)
            {
                bool second = frame >= TurnSteps;
                float u = (frame % TurnSteps + 1f) / TurnSteps;
                float gone = view * u, yaw = u > 0.5f ? gone - view : gone;
                p = P(up: -1.6f, pitch: -3, abUp: 0.8f);
                (p.Yaw, p.AbTurn, p.Roll) = (yaw, trails, 5);
                for (int leg = 0; leg < 8; leg++)
                {
                    bool inner = leg >= 4;
                    int pair = leg % 4;
                    bool steps = (pair + (inner ? 1 : 0)) % 2 == 0 != second;
                    float round = steps ? -reach + 2 * reach * Eased(u) : reach - 2 * reach * u;
                    Round(p, leg, round + yaw, inner ? pair == 0 ? 2 : -1 : 2.5f);
                    // Round the middle feet on the inside, which hardly leave the floor.
                    if (steps && u < 1) p.U[leg] = (!inner ? 6.5f : pair == 0 ? 6 : pair == 3 ? 3 : 0.6f) * (float)Math.Sin(u * Math.PI);
                }
                return p;
            }
            frame -= TurnSteps * 2;
            // There: the front foot on that side is set down first, the far side comes in under her, and the abdomen
            // swings past and back before it hangs still.
            float t = (frame + 1f) / TurnStops;
            Pose ends = TurningRight(TurnSets + TurnSteps - 1), rests = Waiting();
            p = Lerp(ends, rests, Eased(t));
            (p.Yaw, p.Roll) = (5 * Hump(t, 0, 0.7f), 5 - 5 * Eased(t * 1.6f));
            p.AbTurn = Along(t, trails, (0.34f, 2), (0.55f, 13), (0.8f, -4), (1, 0));
            p.Up = Along(t, -1.6f, (0.34f, -3), (1, 0));
            p.AbUp = Along(t, 0.8f, (0.4f, -2), (1, 0));
            for (int leg = 0; leg < 8; leg++)
            {
                float starts = leg == 4 ? 0.45f : leg == 0 ? 0.5f : leg < 4 ? 0.2f : 0.1f, goes = Eased((t - starts) / (leg % 4 == 0 ? 0.5f : 0.4f));
                (p.F[leg], p.O[leg]) = (ends.F[leg] + (rests.F[leg] - ends.F[leg]) * goes, ends.O[leg] + (rests.O[leg] - ends.O[leg]) * goes);
                p.U[leg] = rests.U[leg] * goes + (leg % 4 == 0 ? 3 : 2.5f) * Hump(goes, 0, 1);
            }
            if (t < 0.5f) (p.F[4], p.O[4]) = (p.F[4] + 2, p.O[4] + 4);
            return p;
        }

        // A foot round about her middle from where it rests, and so much farther out.
        static void Round(Pose p, int leg, float degrees, float wider)
        {
            int pair = leg % 4, side = leg < 4 ? -1 : 1;
            double at = FootAngle[pair] * Math.PI / 180;
            float f = FootOut[pair] * (float)Math.Cos(at), r = FootOut[pair] * (float)Math.Sin(at);
            var (toF, toR) = Turned(ChestAhead + f, side * (r + wider), degrees);
            (p.F[leg], p.O[leg]) = (toF - ChestAhead - f, side * toR - r);
        }

        // One number along its keys, from what it is at the beginning.
        static float Along(float t, float from, params (float At, float Value)[] keys)
        {
            float since = 0;
            foreach (var (at, value) in keys)
            {
                if (t <= at) return from + (value - from) * Eased((t - since) / (at - since));
                (since, from) = (at, value);
            }
            return from;
        }

        // A blow taken on her right, and on her left.
        static Pose Flinching(int frame) => frame < FlinchFrames ? FlinchingRight(frame) : Mirrored(FlinchingRight(frame - FlinchFrames));

        // Pressed down and away from it at once on her middle legs, the front leg on that side snatched in under her and
        // the head pulled back; the abdomen thrown over to the far side after it. Let go slowly: the head comes back first,
        // the abdomen swings still, and the front leg is the last to be put out again.
        static Pose FlinchingRight(int frame)
        {
            float t = frame / (float)(FlinchFrames - 1);
            var p = P();
            p.Fwd = Along(t, -5, (0.1f, -7), (0.2f, -6.5f), (0.55f, 0.6f), (0.8f, 0));
            p.Up = Along(t, -3, (0.1f, -4.5f), (0.25f, -4), (0.75f, 0));
            p.Pitch = Along(t, 8, (0.1f, 17), (0.2f, 15), (0.5f, -3), (0.75f, 0));
            p.Side = Along(t, -2.5f, (0.1f, -4), (0.25f, -3.5f), (0.7f, 0));
            p.Roll = Along(t, -10, (0.1f, -17), (0.25f, -14), (0.65f, 2), (0.85f, 0));
            p.Yaw = Along(t, -6, (0.1f, -14), (0.2f, -12), (0.5f, 2), (0.7f, 0));
            p.AbTurn = Along(t, 4, (0.1f, 16), (0.3f, 36), (0.55f, -14), (0.78f, 7), (1, 0));
            p.AbRoll = Along(t, 0, (0.3f, -14), (0.55f, 6), (0.8f, 0));
            p.AbUp = Along(t, 1, (0.3f, -1.5f), (0.6f, 0.5f), (0.9f, 0));
            p.Fang = Along(t, 0.8f, (0.3f, 0.8f), (0.7f, 0));
            float braced = 1 - Eased((t - 0.35f) / 0.45f), held = 1 - Eased((t - 0.68f) / 0.32f), far = 1 - Eased((t - 0.3f) / 0.35f);
            for (int leg = 0; leg < 8; leg++)
                (p.F[leg], p.O[leg], p.U[leg]) = (leg % 4) switch
                {
                    1 => (1 + 2 * braced, 1 + 3.5f * braced, 0),
                    2 => (-1.5f * braced, 3.5f * braced, 0),
                    3 => (-2 * braced, 0, 0),
                    _ => leg == 4 ? (-3 - 12 * held, -4 - 8 * held, 10 - 3 * held) : (-3 + 4 * far, -4 + 9 * far, 10 * (1 - far)),
                };
            return p;
        }

        // Stunned: her front legs give way and the chest goes down on them, then the abdomen after it, spreading the
        // middle pairs, and once up off the floor again and still.
        static Pose Breaking(float t) => Through(t, new[]
        {
            (0, P(fwd: -4, up: 3.5f, pitch: 17, abUp: 1, swell: 0.05f, fang: 1, glow: 0.5f, p0: (-8, 6, 20), p1: (0, 3, 5), p2: (0, 1, 0), p3: (-1, 1, 0))),
            (0.32f, P(fwd: 5, up: -4.5f, pitch: -19, abUp: 2, swell: 0, fang: 1, p0: (3, 6, 0), p1: (2, 2, 0), p2: (0, 1, 0), p3: (-1, 1, 0))),
            (0.56f, P(fwd: 3.5f, up: -6, pitch: 2, abUp: -4.5f, swell: 0.1f, fang: 0.9f, p0: (8, 4, 1), p1: (2, 7, 0), p2: (-1, 7, 0), p3: (-2, 2, 0))),
            (0.76f, P(fwd: 3, up: -4.5f, pitch: 0, abUp: -1, swell: 0, fang: 0.8f, p0: (9, 2, 0), p1: (1, 2, 0), p2: (0, 2, 0), p3: (0, -1, 0))),
            (1, Lying(0)),
        });

        // Down on her belly with the six hind legs drawn in and bent, holding her there, and only the front pair lying slack
        // before her. A little trembling.
        static Pose Lying(int beat)
        {
            var p = P(fwd: 3, up: -5.5f, pitch: 2, abUp: -4.2f, swell: 0.02f, fang: 0.7f, p1: (0, -5, 0), p2: (1, -6, 0), p3: (3, -5, 0), l0: (11, -2, 0), r0: (6, -9, 0));
            p.AbRoll = 6;
            p.Swell += 0.015f * (beat < 3 ? beat : 6 - beat);
            p.AbUp += beat % 2 == 0 ? 0 : 0.6f;
            if (beat == 2) (p.U[0], p.F[0]) = (2, p.F[0] - 1.5f);
            if (beat == 5) p.U[4] = 2;
            return p;
        }

        // And up again: the front feet planted, the head lifted on them, and then the hind legs heave the abdomen up.
        static Pose GettingUp(float t)
        {
            var p = Through(t, new[]
            {
                (0, Lying(0)),
                (0.28f, P(fwd: 2, up: -5, pitch: 3, abUp: -4, fang: 0.5f, p0: (1, 1, 0), p1: (0, -4, 0), p2: (1, -5, 0), p3: (2, -4, 0))),
                (0.52f, P(fwd: 0, up: -1.5f, pitch: 17, abUp: -3.5f, fang: 0.4f, p0: (0, 1, 0), p1: (1, 0, 0), p2: (1, -3, 0), p3: (1, -3, 0))),
                (0.8f, P(fwd: 1, up: 2, pitch: -7, abUp: 1.5f, fang: 0.2f, p0: (-1, 0, 0), p1: (2, 1, 0), p2: (0, 0, 0), p3: (-1, 0, 0))),
                (1, Waiting()),
            });
            p.U[0] += 7 * Hump(t, 0.02f, 0.2f);
            p.U[4] += 7 * Hump(t, 0.1f, 0.28f);
            p.U[3] += 3 * Hump(t, 0.5f, 0.66f);
            p.U[7] += 3 * Hump(t, 0.58f, 0.74f);
            return p;
        }

        // She tips over onto her right, the front leg there holding her until it gives; the chest lands first, the
        // abdomen rolls down after it, rocks and is still; then the legs close over her, from that front leg round to the
        // hind leg on the far side. Two of them never quite close.
        static Pose Dying(float t)
        {
            var p = Through(t, new[]
            {
                (0, Waiting()),
                (0.13f, Tipped(P(fwd: -2, up: 3, pitch: 10, swell: 0.04f, fang: 1, glow: 0.4f, l0: (-4, 4, 14), r0: (2, 3, 0), p1: (1, 2, 0)), 9, 0)),
                (0.25f, Tipped(P(fwd: 0, up: 1.5f, pitch: 3, abUp: 1, fang: 1, l0: (-2, 2, 13), r0: (3, 3, 0), l1: (1, 0, 6), r1: (2, 4, 0), p2: (0, 2, 0)), 24, 4)),
                (0.33f, Tipped(P(fwd: 3, up: -6, pitch: -17, abUp: 3, fang: 0.9f, l0: (0, 2, 10), r0: (-4, 1, 0), l1: (0, 0, 8), r1: (2, 6, 0), p2: (-1, 3, 2), p3: (-2, 2, 0)), 31, 0)),
                (0.44f, Tipped(P(fwd: 2, up: -6, pitch: 2, abUp: -5, swell: 0.07f, fang: 0.6f, l0: (0, 2, 9), r0: (-6, -2, 3), l1: (0, 0, 9), r1: (1, 5, 2), p2: (-1, 3, 5), p3: (-2, 2, 2)), 38, 20)),
                (0.52f, Tipped(P(fwd: 2, up: -5.5f, pitch: 1, abUp: -2.5f, swell: -0.03f, fang: 0.5f, l0: (0, 2, 8), r0: (-7, -3, 4), l1: (0, 0, 8), r1: (0, 4, 3), p2: (-1, 3, 4), p3: (-2, 2, 2)), 33, 4)),
                (0.62f, Tipped(P(fwd: 2, up: -6, pitch: 2, abUp: -4.5f, swell: -0.05f, fang: 0.4f, l0: (0, 1, 8), r0: (-7, -3, 4), l1: (0, 0, 8), r1: (0, 3, 3), p2: (-1, 2, 4), p3: (-2, 2, 2)), 42, 14)),
                (1, Tipped(P(fwd: 2, up: -6, pitch: 2, abUp: -4.5f, swell: -0.12f, fang: 0.3f, l0: (0, 1, 8), r0: (-7, -3, 4), l1: (0, 0, 8), r1: (0, 3, 3), p2: (-1, 2, 4), p3: (-2, 2, 2)), 46, 12)),
            });
            for (int i = 0; i < 8; i++)
            {
                int leg = i switch { 0 => 4, 1 => 0, 2 => 5, 3 => 1, 4 => 6, 5 => 2, 6 => 7, _ => 3 };
                p.C[leg] = Eased((t - 0.4f - i * 0.055f) / 0.18f) * (leg == 1 ? 0.72f : leg == 6 ? 0.78f : 1);
            }
            return p;
        }

        static Pose Tipped(Pose p, float roll, float abdomen)
        {
            (p.Roll, p.AbRoll, p.Side) = (roll, abdomen, roll * 0.08f);
            return p;
        }

        // Down her thread at an even pace, the front legs put out first, long and lower than her head, and the hind ones
        // kept in by the abdomen. The feet meet the floor, the body comes down between them and the abdomen a little
        // further after it, and they are slowly taken up again. Up on her hind legs with the fangs open; and the front legs
        // folded, then the hind ones drawn in, with the middle ones holding her all the while.
        static Pose Descending(float t) => Through(t, new[]
        {
            (0, Hauled),
            (0.3f, Legs(P(up: 48, pitch: -26, abUp: 4, abFwd: 2, tuck: 0.95f, thread: 1, p0: (2, -6, 0)), -0.25f, 0, 0.05f)),
            (0.44f, Legs(P(up: 21, pitch: -30, abUp: 5, abFwd: 2, tuck: 0.8f, thread: 1, p0: (4, -7, 0)), -0.62f, -0.08f, 0.15f)),
            (0.54f, Legs(P(up: 8, pitch: -25, abUp: 5, abFwd: 1, tuck: 0.55f, thread: 1, p0: (5, -5, 0), p1: (1, 2, 1), p2: (0, 3, 2)), -0.5f, -0.2f, 0.35f)),
            (0.6f, Legs(P(up: 2, pitch: -14, abUp: 4, tuck: 0.2f, thread: 0.8f, p0: (5, 1, 0), p1: (1, 5, 0), p2: (0, 5, 1), p3: (-3, 2, 2)), -0.2f, -0.2f, 0.35f)),
            (0.66f, Legs(P(up: -3, pitch: -5, abUp: 3, thread: 0.3f, p0: (4, 6, 0), p1: (0, 7, 0), p2: (0, 7, 0), p3: (-4, 5, 0)), 0, 0, 0)),
            (0.72f, P(up: -4.5f, pitch: 5, abUp: -4, swell: 0.08f, p0: (4, 7, 0), p1: (0, 8, 0), p2: (0, 8, 0), p3: (-4, 6, 0))),
            (0.78f, P(fwd: -1, up: -1, pitch: 9, abUp: -2, swell: 0.02f, fang: 0.5f, p0: (-1, 7, 5), p1: (0, 6, 0), p2: (0, 5, 0), p3: (-4, 4, 0))),
            (0.84f, P(fwd: -3, up: 6, pitch: 22, fang: 1, glow: 0.4f, p0: (-10, 7, 22), p1: (-3, 5, 7), p2: (0, 3, 0), p3: (-4, 3, 0))),
            (0.88f, P(fwd: -3, up: 6.3f, pitch: 23, fang: 1, glow: 0.5f, p0: (-10.5f, 7.5f, 23), p1: (-3, 5, 7.5f), p2: (0, 3, 0), p3: (-4, 3, 0))),
            (0.94f, P(fwd: -1, up: 1, pitch: 8, abUp: -1, fang: 0.5f, p0: (-7, 0, 12), p1: (2, 4, 0), p2: (0, 3, 0), p3: (-4, 3, 0))),
            (1, Waiting()),
        });

        // How much more the front, the middle and the hind legs are tucked in than she is as a whole.
        static Pose Legs(Pose p, float front, float middle, float hind)
        {
            for (int i = 0; i < 8; i++) p.T[i] = (i % 4) switch { 0 => front, 3 => hind, _ => middle };
            return p;
        }
    }
}

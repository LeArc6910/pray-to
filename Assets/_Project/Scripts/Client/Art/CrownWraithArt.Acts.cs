using System;

namespace Game.Client
{
    // What the crown wraith does between its blows, joint by joint (Docs/EffectReview/crown_wraith.md, the motion remarks):
    // it gathers under its crown, stands beating time, glides leant into its way, turns shoulder first, is knocked back,
    // comes apart when struck open and pulls itself together again, and falls with one shoulder giving way. In each the
    // parts go one after another: what moves it first, then what hangs on that, and the hem of its cape last of all.
    static partial class CrownWraithArt
    {
        // Two bars, the second swaying the other way; the floor one covers (tiles), and the frame each beat begins on.
        public const int BarFrames = 12, WalkFrames = 2 * BarFrames, IdleFrames = 18, FlinchFrames = 8, SinkFrames = 14, WakeFrames = 11;
        public const float BarTiles = 2;
        public const float SinkSeconds = 0.05f, WakeSeconds = 0.05f;
        // A turn: the head looks there, the body goes through the views between, the cape and the far hand come after; the
        // same again the other way on the screen, and both once more gliding.
        public const int WheelLooks = 2, WheelGoes = 3, WheelSettles = 5, WheelFrames = WheelLooks + WheelGoes + WheelSettles;

        // A value over the frames of an act, eased in and out from each time to the next.
        static float Track(float f, params (float At, float Value)[] keys)
        {
            if (f <= keys[0].At) return keys[0].Value;
            for (int i = 1; i < keys.Length; i++)
                if (f <= keys[i].At) return keys[i - 1].Value + (keys[i].Value - keys[i - 1].Value) * Smooth((f - keys[i - 1].At) / Math.Max(0.001f, keys[i].At - keys[i - 1].At));
            return keys[keys.Length - 1].Value;
        }

        // The same falling: slow to begin with, and the faster the longer it has been falling.
        static float Dropped(float f, float from, float to)
        {
            float u = Clamped((f - from) / (to - from));
            return u * u;
        }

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

        // One frame of the waltz: leant into its way with the head ahead of the chest, one arm round a partner who is not
        // there and the other trailing, down into the long glide, up for the two short ones, the whole cape drawn out behind.
        static Pose Waltz(int f)
        {
            float bars = f / (float)BarFrames, bar = bars - (float)Math.Floor(bars);
            // The long beat pushes it on; the short ones only lift it.
            float push = bar < 0.5f ? Sin(bar) : 0.25f * Math.Abs(Sin(bar * 2)), late = bar < 0.62f ? Sin(Math.Max(0, bar - 0.12f)) : 0;
            float up = -Cos(bar - 0.12f);
            var p = P(5.5f + 1.8f * push, 0.6f + 0.9f * up, 0.02f * up, 20 + 7 * push, 30 + 5 * up, 30 + 4 * push, 0.3f, glow: 0.35f, writhe: 1.5f);
            // Half a beat behind: the hem is still going the old way as the shoulders come back.
            return With(p, J(nod: 9 + 3 * push, wrist: -16 * late, hem: -0.1f), drag: -4.4f - 2.2f * late, side: 2.2f * Swayed(bars), drift: -4.2f * Swayed(bars - 0.17f), flow: Turn * 3 * f / WalkFrames);
        }

        // Standing: upright, looking down at what stands before it, the far arm hanging and the near hand before its chest
        // beating the bar for its crown. It rises on a breath, hangs there a moment, and comes down; the wrist comes after
        // the elbow, and the hem never stops.
        static Pose Conducts(int f)
        {
            float u = f / (float)IdleFrames;
            float Breath(float at) => Track(at - (float)Math.Floor(at), (0, 0), (0.36f, 1), (0.62f, 1), (1, 0));
            float breath = Breath(u), elbow = Breath(u - 0.07f), hand = Breath(u - 0.16f);
            var p = P(-1.2f - 0.5f * breath, 0.1f + 1.9f * breath, 0.022f * breath, -4 + 8 * elbow, 7 + 5 * elbow, 4, 0.5f * breath, spark: f == 5 ? 0.35f : 0, glow: 0.3f + 0.12f * breath, writhe: 1.5f);
            return With(p, J(nod: 9 - 6 * breath, wrist: 40 * (elbow - hand), heart: 0.5f + 0.24f * elbow, uneven: 5 * elbow), drag: 0.8f - 1.6f * hand, side: 0.9f * Sin(u), drift: -2.4f * Sin(u - 0.14f),
                flow: Turn * 2 * u);
        }

        // ---- A turn. ----

        // step: 0 to WheelFrames, then the same the other way on the screen, and both again gliding.
        static Pose Wheels(int f)
        {
            bool glides = f >= 2 * WheelFrames;
            int step = f % WheelFrames, way = f / WheelFrames % 2 == 0 ? 1 : -1;
            var p = glides ? Waltz(0) : Conducts(0);
            float goes = WheelLooks, there = WheelLooks + WheelGoes, over = WheelFrames;
            // The face first, then the near shoulder dips into it and the chest comes round narrow; the far arm is still
            // where it was, and as the shoulders stop it swings on past, the cape after it.
            p.Bend.Tip += way * Track(step, (-1, 0), (1, 9), (there - 1, 7), (there + 1, 0));
            p.Bend.Twist += way * Track(step, (0, 0), (goes, 2.5f), (there - 1, 6), (there + 1, 2), (over, 0));
            p.Bend.Slump += way * Track(step, (0, 0), (goes, 2), (there, 4.5f), (there + 2, 1), (over, 0));
            p.Bend.Girth -= Track(step, (0, 0), (goes, 0.06f), (there - 1, 0.16f), (there + 2, 0));
            p.Bend.Trail -= way * Track(step, (0, 0), (goes, 8), (there, 26), (there + 2, -12), (over, 0));
            p.Bend.Uneven += Track(step, (0, 0), (goes, 6), (there, 20), (there + 2, 14), (over, 0));
            p.Bend.Heart *= 1 - 0.7f * Track(step, (0, 0), (goes, 1), (there, 1), (over, 0));
            p.Side += way * Track(step, (0, 0), (goes, 1), (there, 1.6f), (over, 0));
            p.Drift -= way * Track(step, (0, 0), (goes, 3), (there, 8), (there + 2, -4), (over, 0));
            p.Rise += Track(step, (0, 0), (goes, -0.8f), (there, 1), (over, 0));
            p.Flow += 0.5f * step;
            return p;
        }

        // ---- A blow felt. ----

        // The frame of the flinch so long after the blow (FlinchFrames once over): knocked back at once, slow to come back.
        public static int FlinchFrameAt(float seconds) => seconds < 0.08f ? (int)(Math.Max(0, seconds) / 0.04f) : Math.Min(FlinchFrames, 2 + (int)((seconds - 0.08f) / 0.065f));

        // The struck shoulder is knocked back and the other drops, the head goes the other way, the hand snaps to its chest;
        // then the trunk comes back, after it the hand, and the crown rights itself last.
        static Pose Flinches(int f)
        {
            float last = FlinchFrames;
            var p = P(Track(f, (0, -5), (1, -7.5f), (2, -6.5f), (5, -0.6f), (last, -1.2f)), Track(f, (0, 1.5f), (1, 1), (4, -0.8f), (last, 0.1f)), Track(f, (0, -0.04f), (4, 0.01f), (last, 0)),
                Track(f, (0, -34), (1, -40), (3, -26), (last, -4)), Track(f, (0, 34), (1, 40), (last, 7)), Track(f, (0, 0), (last, 4)), glow: Track(f, (0, 1), (2, 0.8f), (last, 0.3f)), writhe: 2);
            return With(p, J(nod: Track(f, (0, 30), (1, 24), (3, -12), (5, 4), (last, 9)), tip: Track(f, (0, 9), (1, 12), (4, 0)), tilt: Track(f, (0, -6), (1, -14), (2, -18), (4, 9), (6, -6), (last, 0)),
                slide: Track(f, (0, -1), (2, -2), (5, 1), (last, 0)), twist: Track(f, (0, -6), (1, -7), (3, -5), (5, 0)), slump: Track(f, (0, 4), (1, 6), (3, 5), (6, 0)),
                heart: Track(f, (0, 0.7f), (1, 0.95f), (4, 0.9f), (last, 0.5f)), wrist: Track(f, (0, -20), (1, 12), (3, 8), (last, 0))),
                drag: Track(f, (0, 4), (1, 5), (3, 4), (5, -2.5f), (last, 0.8f)), drift: Track(f, (0, 0), (3, -3), (6, 2), (last, 0)), flow: 0.7f * f);
        }

        // ---- Struck open, lying open, and up again. ----

        // Lying open: folded at the waist over its own heaped cape, the chin on its chest, the arms hanging from the
        // shoulders with the hands on the floor. Only its breath left to it, and now and then an eye that comes back.
        static Pose Lies(int f)
        {
            float u = f / (float)FramesOf(CrownWraithPose.Stun), breath = 0.5f - 0.5f * Cos(u), late = 0.5f - 0.5f * Cos(u - 0.14f);
            var p = P(8.5f - 0.5f * breath, -11.5f + 0.7f * breath, -0.05f + 0.015f * breath, 0, 0, 0, glow: f == 10 || f == 11 ? 0.3f : 0.04f, fade: 0.1f, writhe: 0.4f);
            return With(p, J(nod: 58 - 4 * late, tilt: 7, slide: 1, limp: 1, trail: 2 - 4 * late, slump: 2.5f, girth: -0.05f + 0.03f * breath, hem: 0.3f, pool: 1), flow: Turn * u);
        }

        // Thrown upright, then the waist gives first, the head after it onto the chest, the arms last, hanging; it goes past
        // where it will lie, and settles once more, slower.
        static Pose Sinks(int f)
        {
            var low = Lies(0);
            float end = SinkFrames - 1;
            float Falls(float from, float to) => Dropped(f, from, to);
            float waist = f < 2 ? 0 : Falls(2, 7), head = Falls(3.5f, 8.5f), arms = Falls(4, 9.5f), past = Track(f, (6, 0), (8, 1), (10, -0.45f), (end, 0)), nods = Track(f, (7.5f, 0), (9, 1), (11, -0.5f), (end, 0));
            float thrown = Track(f, (-1, 0), (1, 1), (2, 1), (5, 0));
            var p = Lerp(P(-1, 1, 0, -20, 34, 14, glow: 1, writhe: 2), low, waist);
            p.Lean += -5 * thrown + 1.8f * past;
            p.Rise += 2.5f * thrown - 1.6f * past;
            p.Squash -= 0.05f * past;
            p.Glow = Track(f, (0, 1), (4, 0.8f), (9, 0.04f));
            p.Fade = 0.1f * waist;
            (p.Swing, p.Spread, p.Splay) = (-20 - 26 * thrown, 34 + 24 * thrown, 14);
            p.Bend = Joint.Lerp(J(tilt: -6 * thrown), low.Bend, waist);
            p.Bend.Nod = -26 * thrown * (1 - head) + low.Bend.Nod * head + 12 * nods;
            p.Bend.Limp = arms;
            p.Bend.Trail = low.Bend.Trail * arms + 16 * nods;
            p.Bend.Wrist = -30 * thrown + 26 * (arms - head);
            p.Bend.Pool = waist;
            p.Drag = 2 * thrown - 4 * (float)Math.Sin(Math.PI * Clamped((f - 3) / 6f));
            p.Flow = low.Flow - (end - f) * 0.2f;
            return p;
        }

        // Up again: the head lifts first, looking, then the chest comes up off the floor, the arms drag after it and the near
        // hand finds its place; the cape is let out last.
        static Pose Wakes(int f)
        {
            var (low, up) = (Lies(0), Conducts(0));
            float end = WakeFrames - 1;
            float head = Track(f, (0, 0.12f), (4, 1)), chest = Track(f, (1.5f, 0), (7, 1)), arms = Track(f, (4, 0), (end, 1)), hem = Track(f, (4, 0), (end, 1));
            var p = Lerp(low, up, chest);
            p.Lean -= 1.6f * (float)Math.Sin(Math.PI * Clamped((f - 4) / 6f));
            p.Glow = Track(f, (0, 0.1f), (2, 0.9f), (end, 0.3f));
            p.Bend.Nod = low.Bend.Nod + (up.Bend.Nod - low.Bend.Nod) * head - 10 * (float)Math.Sin(Math.PI * Clamped((f - 2) / 6f));
            p.Bend.Limp = 1 - arms;
            p.Bend.Heart = up.Bend.Heart * arms;
            p.Bend.Wrist = -24 * (float)Math.Sin(Math.PI * arms);
            (p.Bend.Hem, p.Bend.Pool) = (low.Bend.Hem * (1 - hem), 1 - chest);
            p.Drag = up.Drag * hem + 3 * (float)Math.Sin(Math.PI * Clamped((f - 3) / 7f));
            return p;
        }

        // ---- The entrance, from the lightning on. ----

        // What is laid out for the entrance (Entrance) moves the crown up off the floor and says when it is what; here is how
        // the body comes: the crown hangs at its highest first, the body rises late under it with the shoulders drawn in and
        // the hands at the chest, and both sink once as the crown comes to sit. The eyes light as the face lifts; the chest
        // opens, then the arms, then the cape. Coming down the elbows go before the hands.
        static Pose Enters(int f)
        {
            var p = EnterFrames[f];
            float struck = EnterStrike, g = f - struck;
            p.Crown = Track(f, (EnterLift + 2, 0), (struck - 2, 7), (struck + 5, 8), (struck + 9, 0), (struck + 11, 1.2f), (struck + 13, 0)) + Track(g, (16, 0), (24, 3), (36, 3), (44, 0));
            p.Flow = 0.47f * f;
            if (g < 0) return p;
            // The crown stays where it hung while the body comes up to it.
            p.Crown += Track(g, (0, 12), (2, 12), (8.5f, 0));
            p.Rise = Track(g, (0, -5), (2, -5), (8.5f, 5.5f), (12, 0.5f), (14, 1.5f), (17, 0), (24, 7), (27, 6), (36, 6), (46, 0.1f));
            p.Squash = Track(g, (0, -0.06f), (8, 0.04f), (12, -0.05f), (16, -0.03f), (24, 0.06f), (36, 0.06f), (45, 0));
            p.Lean = Track(g, (0, 3), (10, 3.5f), (14, 2), (19, -4), (26, -3), (36, -3), (43, -0.5f), (48, -1.2f));
            p.Swing = Track(g, (10, 22), (14, 16), (18, 40), (25, 124), (36, 122), (43, 20), (48, -4));
            p.Spread = Track(g, (10, -16), (14, -14), (18, 26), (25, 128), (36, 124), (43, 22), (48, 7));
            p.Splay = Track(g, (12, 0), (24, 30), (36, 30), (46, 4));
            p.Spark = Track(g, (15, 0), (27, 1), (36, 1), (42, 0));
            p.Writhe = Track(g, (0, 1), (10, 2), (27, 2.5f), (36, 2.5f), (48, 1.5f));
            p.Shake = g >= 24 && g <= 35 ? 1 : 0;
            p.Bend = J(nod: Track(g, (0, 34), (10, 34), (14, 4), (16, 8), (22, -14), (36, -14), (42, 4), (48, 9)), heart: Track(g, (0, 1), (13, 1), (17, 0), (40, 0), (48, 0.5f)),
                girth: Track(g, (0, -0.34f), (11, -0.3f), (15, -0.26f), (19, 0.12f), (36, 0.1f), (46, 0)), hem: Track(g, (0, -0.5f), (16, -0.42f), (25, 0.2f), (36, 0.16f), (48, 0)),
                wrist: Track(g, (14, 0), (19, -58), (23, -34), (27, 14), (36, 14), (40, 64), (48, 0)), tilt: Track(g, (8, 0), (10, -7), (12, 4), (14, 0)));
            p.Drag = Track(g, (4, 0), (9, -2), (13, 2), (20, 4), (26, -1), (38, -1), (43, -4), (48, 0.8f));
            return p;
        }

        // ---- The fall. ----

        // The frames where its body and its crown come down on the floor.
        public const int FallCrownDown = 31, FallBodyDown = 38;

        // The chest thrown back and the arms flung, held a moment; one shoulder gives way and twists the trunk after it, and
        // the crown slips off and is down before the body is. The head hangs and the arms are dead before it drops, faster and
        // faster, the hem on the floor first; it lies heaped a moment and goes to mist, and only the crown is left.
        static Pose Falls(int f)
        {
            float drops = Dropped(f, 24, FallBodyDown), off = Dropped(f, 19, FallCrownDown), going = Track(f, (43, 0), (57, 1));
            float shakes = f >= 1 && f < 9 ? 0.6f : 0;
            var p = P(Track(f, (0, -6), (3, -10), (10, -10.5f), (17, -3), (24, 3), (FallBodyDown, 7.5f), (44, 7)), Track(f, (0, 2), (3, 5), (10, 5.5f), (18, 3), (24, 2.5f)) - 17.5f * drops + Track(f, (38, 0), (41, 1.4f), (45, 0)),
                Track(f, (0, 0.03f), (10, 0.05f), (20, 0), (36, 0.03f), (39, -0.16f), (42, -0.06f), (46, -0.1f)), Track(f, (0, -40), (3, -66), (10, -58), (18, -20)), Track(f, (0, 50), (3, 78), (10, 70), (18, 30)),
                Track(f, (0, 20), (10, 24), (18, 0)), Track(f, (0, 1), (4, 2), (14, 1), (18, 0)) + Track(f, (FallCrownDown, 0), (FallCrownDown + 2, 3.4f), (FallCrownDown + 4, 0)),
                crownSpark: Track(f, (0, 1), (8, 0.6f), (16, 0)), glow: f < 12 ? (f % 4 == 3 ? 0.4f : 1) : Track(f, (12, 0.9f), (20, 0.1f), (30, 0)), fade: 1.2f * going * (1 - going), form: 1 - going,
                writhe: Track(f, (0, 3), (12, 2), (24, 1), (36, 0.4f)), shake: shakes, fallen: off);
            return With(p, J(nod: Track(f, (0, -18), (3, -34), (10, -30), (16, 6), (23, 56), (37, 58), (40, 70), (45, 62)), tip: Track(f, (10, 0), (16, 14), (26, 7)), tilt: Track(f, (0, -5), (4, -14), (11, -18), (17, 24), (20, 38)),
                slide: Track(f, (4, -1), (11, -2), (19, 6)), rolls: 7 * off + Track(f, (FallCrownDown, 0), (FallCrownDown + 7, 4)), wrist: Track(f, (0, -20), (3, -40), (10, -20), (17, 10), (24, 0)),
                limp: Track(f, (10, 0), (21, 1)), trail: Track(f, (12, 0), (18, -14), (24, 9), (30, -5), (38, 0), (40, 12), (46, 0)), slump: Track(f, (9, 0), (16, 9), (24, 7), (40, 5)),
                twist: Track(f, (0, -4), (3, -7), (10, -6), (17, 6), (28, 3)), girth: Track(f, (0, 0.03f), (3, 0.1f), (10, 0.08f), (18, -0.06f)), hem: Track(f, (20, 0), (FallBodyDown, 0.3f), (45, 0.42f)),
                pool: Track(f, (18, 0), (24, 1))),
                drag: Track(f, (0, 3), (4, 6), (12, 4), (21, -5), (32, -4), (42, 0)), drift: Track(f, (10, 0), (19, -6), (28, 4), (38, 0)), flow: 0.24f * f);
        }
    }
}

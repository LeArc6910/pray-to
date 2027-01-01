using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How the gate twins move between their blows (Docs/BossMotion.md 4절): how each goes, stands, gathers itself before
    // a blow, and the frames between two poses that do not follow on. Frost is short and clean: it slides, checks itself
    // on its toes, stands straight. Ember is heavy: it leaps, lands on its heel and sinks into it, heaves for breath.
    static partial class GateTwinsArt
    {
        // A step of either foot: the frames it covers floor in, then those it comes to rest in (only when it stops).
        public const int StepFrames = 10, StepGoes = 7, WalkFrames = StepFrames * 2;
        public const float SettleSeconds = 0.075f;
        // One breath (drawn twice over), then its habit.
        public const int IdleFrames = 20, BreathFrames = 8;
        public const int WinceFrames = 8;
        public const float WinceSeconds = 0.05f;
        // A turn on the spot: the same stages with the helm on the way nearer the eye, level with the body, and further.
        public const int TurnStages = 6, TurnFrames = TurnStages * 3;

        static float Sin(double v) => (float)Math.Sin(v);
        static float Cos(double v) => (float)Math.Cos(v);
        static float Smooth(float u) => u * u * (3 - 2 * u);

        // The legs by the frames of a step, the foot that goes ahead first and the other: ahead, off the floor, heel up,
        // knee ahead. A foot that is down stays where it is on the floor, so it goes back under the body by as much as the
        // body goes on: some five pixels and a half a frame.
        static readonly (float Step, float Lift, float Heel, float Knee)[] FrostLeads =
        {
            (1, 3, 1, 4), (7, 2.5f, 0, 4), (9, 0, 0, 1), (3.5f, 0, 0, 2.5f), (-2, 0, 0, 2.5f), (-7.5f, 0, 4, 0), (-8, 0, 5, 1), (-5, 0.5f, 4, 2), (-2, 2, 1, 2), (0, 0, 0, 0),
        };
        static readonly (float Step, float Lift, float Heel, float Knee)[] FrostFollows =
        {
            (-2, 0, 0.5f, 0), (-6.5f, 0, 3, 0), (-9.5f, 1, 5.5f, 1), (-5, 3.5f, 4, 4), (3, 4, 1, 5), (9, 0, 0, 1), (4, 0, 0, 2.5f), (1, 0, 0, 1), (0.5f, 0, 0, 0), (0, 0, 0, 0),
        };
        static readonly (float Step, float Lift, float Heel, float Knee)[] EmberLeads =
        {
            (1, 2, 0, 3), (6, 4, 0, 5), (10, 4, 0, 5), (11.5f, 3, 0, 3), (10, 0, 0, 1), (5, 0, 0, 3.5f), (1, 0, 0, 3.5f), (0.5f, 0, 0, 2), (0, 0, 0, 1), (0, 0, 0, 0),
        };
        static readonly (float Step, float Lift, float Heel, float Knee)[] EmberFollows =
        {
            (-1.5f, 0, 1, 0), (-5.5f, 0, 3.5f, 0), (-9.5f, 0, 6, 0), (-10, 2, 6, 0), (-9, 2, 5, 2), (-7.5f, 1, 4.5f, 3), (-6, 0, 4, 3), (-5, 0, 3.5f, 2), (-3, 2, 1, 2), (-1.5f, 0, 0, 0),
        };
        // How deep the legs give in each frame of a step, and how far the back bends over them.
        static readonly (float Kneel, float Fold)[] FrostGives = { (0.14f, 9), (0.1f, 10), (0.18f, 9), (0.3f, 13), (0.24f, 12), (0.16f, 9), (0.32f, 14), (0.16f, 5), (0.04f, -3), (0, 0) };
        static readonly (float Kneel, float Fold)[] EmberGives = { (0.34f, 14), (0.2f, 12), (0.04f, 8), (0, 6), (0.16f, 10), (0.42f, 20), (0.5f, 23), (0.36f, 15), (0.18f, 7), (0.06f, 2) };

        static Pose WalkPose(int f, bool ember)
        {
            int k = f % StepFrames;
            // Which foot goes ahead in this step.
            bool first = f < StepFrames;
            var lead = (ember ? EmberLeads : FrostLeads)[k];
            var follow = (ember ? EmberFollows : FrostFollows)[k];
            var (kneel, fold) = (ember ? EmberGives : FrostGives)[k];
            bool goes = k < StepGoes;
            Pose p;
            if (!ember)
            {
                // The sword kept low before it and the shoulders level: what moves is under them. It is checked with the
                // weight on its toes and comes up straight.
                float settles = goes ? 0 : (k - StepGoes + 1) / 3f;
                p = P(goes ? 1.5f : 0.6f - 1.4f * Sin(Math.PI * settles), goes ? -0.4f : 1.4f * Sin(Math.PI * settles), 0, kneel, 0.4f, hand: (2.4f + 1.4f * settles, 3, -10.5f + 1.2f * settles),
                    blade: (0.78f, 0.25f, -0.58f - 0.1f * settles), cape: goes ? 4 + 0.5f * k : 3 - 4.5f * settles + 1.5f * settles * settles, glow: 0.3f, light: 0.7f, aura: goes ? 0.45f : 0.2f);
                p = With(p, fold, nod: -fold * 0.6f, elbow: (-3.5f, 1.5f, 0));
            }
            else
            {
                // Off one foot with all it has, through the air, and down on the other's heel: the legs give, then the
                // back, and the sword comes down last.
                float air = k == 2 ? 2.2f : k == 3 ? 3.4f : k == 4 ? 0.4f : 0, lag = k switch { 4 => 1.5f, 5 => 0, 6 => -1.5f, 7 => -1.2f, _ => 0 };
                p = P(goes ? 2.2f : 0.8f, 0, 0, kneel, 0.6f, hand: (1.5f, 4, -10 + lag), blade: (0.72f, 0.35f, -0.5f + 0.16f * lag), cape: k < 5 ? 3 + 1.2f * k : 3 - 2 * (k - 4), glow: 0.3f, light: 0.75f,
                    aura: 0.3f, lift: air);
                p = With(p, fold, roll: k >= 4 && k < 8 ? 4 : 0, nod: -fold * 0.45f, elbow: (-3, 3.5f, 0.5f));
            }
            (float, float, float, float, float) Leg((float Step, float Lift, float Heel, float Knee) leg) => (leg.Step, leg.Lift, leg.Heel, leg.Knee, 0);
            return first ? Legs(p, Leg(lead), Leg(follow)) : Legs(p, Leg(follow), Leg(lead));
        }

        // The frame of the idle a share (0 to 1) of the way round: two slow breaths with the sword low, then its habit, held
        // still at its end for longer than the way there and back takes.
        public static int IdleAt(float share, bool ember)
        {
            share -= (float)Math.Floor(share);
            float breaths = ember ? 0.62f : 0.66f;
            if (share < breaths) return Math.Min(BreathFrames - 1, (int)(share / breaths * 2 * BreathFrames) % BreathFrames);
            float u = (share - breaths) / (1 - breaths);
            // Up in four frames, held in two, down in six.
            if (u < 0.24f) return BreathFrames + (int)(u / 0.06f);
            if (u < 0.6f) return BreathFrames + 4 + (u < 0.42f ? 0 : 1);
            return Math.Min(IdleFrames - 1, BreathFrames + 6 + (int)((u - 0.6f) / 0.4f * 6));
        }

        static Pose IdlePose(int f, bool ember)
        {
            float round = f < BreathFrames ? f / (float)BreathFrames : 0;
            float breath = 0.5f - 0.5f * Cos(round * 2 * Math.PI), late = 0.5f - 0.5f * Cos((round - 0.14f) * 2 * Math.PI);
            Pose low, up;
            if (!ember)
            {
                // Hardly breathing, the elbow drawn back from the waist and the sword low beside the leg; then, its eyes up,
                // the wrist turned to lay the blade across before it, no higher than its breast.
                low = With(P(-0.3f, 0.3f + 1.3f * breath, 0.012f * breath, hand: (6.2f, 2.6f, -8 + 0.8f * late), blade: (0.62f, 0.12f, -0.76f + 0.05f * late), cape: 0.5f + 1.2f * late, glow: 0.2f + 0.1f * breath,
                    light: 0.55f + 0.15f * breath), fold: 2 - 3 * breath, nod: 3 - 3 * late, elbow: (-6.5f, 0.5f, -0.5f));
                up = With(P(-0.8f, 1.2f, 0.015f, hand: (5.2f, 1, -6.5f), blade: (0.72f, -0.12f, 0.52f), cape: 1.2f, glow: 0.5f, light: 0.8f), fold: -2, nod: -5, elbow: (-5, 1.5f, -1.5f));
            }
            else
            {
                // Heaving, its weight on one leg; then the sword heaved back against its hip, the whole side after it.
                low = Legs(With(P(0.8f + 0.6f * breath, -1 + 2.2f * breath, -0.01f + 0.025f * breath, 0.16f - 0.1f * breath, 0.6f - 0.8f * late, hand: (3, 3.5f, -9.6f + 1.4f * late),
                    blade: (0.7f, 0.25f, -0.7f + 0.08f * late), cape: 0.4f + 1.8f * late, glow: 0.22f + 0.14f * breath, light: 0.55f + 0.25f * breath), fold: 9 - 7 * breath, roll: 3, nod: 2 - 6 * late, elbow: (-4, 2.5f, -0.5f)),
                    (2.5f, 0, 0, 1, 0), (-2.5f, 0, 0, 0, 0));
                up = Legs(With(P(-1, 0.2f, 0, 0.06f, 0, hand: (1.5f, 5, -7.5f), blade: (-0.72f, 0.35f, 0.5f), cape: 1.6f, glow: 0.5f, light: 0.9f), fold: -4, roll: 7, nod: 3, tilt: -7, elbow: (-4, 3, -1.5f)),
                    (3.5f, 0, 0, 2, 0), (-2.5f, 0, 0, 0, 0));
            }
            if (f < BreathFrames) return low;
            int k = f - BreathFrames;
            // The body and the elbow go first and the hand and the blade after them, both ways; the point comes a little too
            // far and back, last of all.
            float body = k < 4 ? Smooth((k + 1) / 4f) : k < 6 ? 1 : 1 - Smooth(Math.Min(1, (k - 5) / 3f));
            float hand = k < 4 ? Smooth((k + 0.6f) / 4f) : k < 6 ? 1 : 1 - Smooth(Math.Min(1, (k - 5) / 4f));
            float blade = k < 4 ? Smooth((k + 0.2f) / 4f) : k == 4 ? 0.94f : k == 5 ? 1 : k switch { 6 => 0.9f, 7 => 0.6f, 8 => 0.25f, 9 => -0.07f, 10 => -0.1f, _ => -0.03f };
            var p = Lerp(low, up, body);
            (p.HandF, p.HandR, p.HandU) = (low.HandF + (up.HandF - low.HandF) * hand, low.HandR + (up.HandR - low.HandR) * hand, low.HandU + (up.HandU - low.HandU) * hand);
            (p.BladeF, p.BladeR, p.BladeU) = BladeBetween(low, up, Math.Max(0, blade));
            if (blade < 0) (p.BladeF, p.BladeU) = (p.BladeF + 2.6f * blade, p.BladeU + 1.2f * blade);
            // The weight of it caught in the legs as it comes down.
            if (k >= 8) (p.Kneel, p.HandU) = (p.Kneel + (ember ? 0.16f : 0.07f) * (k == 8 ? 1 : k == 9 ? 0.8f : k == 10 ? 0.4f : 0), p.HandU - (k == 9 ? 0.8f : k == 10 ? 0.5f : 0));
            return p;
        }

        // A turn on the spot, by how far the helm is ahead of the body (-1 a view nearer the eye, 0, 1) and the stage of the
        // step under it: the helm first, a heel pushed up, that foot round and off the floor, reaching, down with the weight
        // shared out again, and the sword and the cape coming to rest after.
        public static int TurnFrame(int look, int stage) => (look + 1) * TurnStages + stage;

        static Pose TurnPose(int f, bool ember)
        {
            int look = f / TurnStages - 1, stage = f % TurnStages;
            float heavy = ember ? 1.5f : 1;
            // The sword stays low and across before it, so that the foot and the helm are seen first.
            var hand = ember ? (3f, 3f, -11f) : (4f, 0.5f, -10f);
            var blade = ember ? (0.55f, 0.3f, -0.8f) : (0.45f, -0.25f, -0.85f);
            var p = stage switch
            {
                0 => With(P(0, 0.5f, 0, 0.03f * heavy, hand: hand, blade: blade, cape: 0.5f), nod: 2, elbow: (-3.5f, 1.5f, 0)),
                1 => Legs(With(P(0.3f, 0, 0, 0.1f * heavy, hand: hand, blade: blade, cape: -1), fold: 4 * heavy, roll: -3, nod: 0, elbow: (-3.5f, 2, 0)), (1, 0, 0, 1, 0), (-2, 0, 3.5f, 1.5f, 0)),
                2 => Legs(With(P(0, -0.4f, 0, 0.14f * heavy, hand: hand, blade: blade, cape: -3.5f), fold: 5 * heavy, roll: -5 * heavy, elbow: (-3, 2.5f, 0)), (0, 0, 0, 2, 0), (1, 4, 1, 4.5f, 0)),
                3 => Legs(With(P(0.6f, -0.2f, 0, 0.1f * heavy, hand: hand, blade: blade, cape: -5), fold: 5 * heavy, roll: 2, elbow: (-3, 2.5f, 0)), (-2.5f, 0, 1.5f, 1, 0), (7, 1.8f, 0, 3, 0)),
                4 => Legs(With(P(0.8f, -0.8f, 0, 0.24f * heavy, hand: (3, 3.5f, -11), blade: (0.72f, 0.6f, -0.62f), cape: 4), fold: 8 * heavy, roll: 5 * heavy, nod: 4, elbow: (-3.5f, 2.5f, 0)), (-4, 0, 0, 1, 0),
                    (5.5f, 0, 0, 3, 0)),
                _ => Legs(With(P(0, 0.4f, 0, 0.08f * heavy, hand: (3.6f, 3, -10), blade: (0.62f, 0.3f, -0.74f), cape: 2.2f), fold: 3 * heavy, roll: 2, nod: 1, elbow: (-4, 1.5f, 0)), (-2, 0, 0, 0.5f, 0), (3, 0, 0, 1, 0)),
            };
            (p.Glow, p.Light) = (0.25f, 0.6f);
            p.Bones.Look = look;
            return p;
        }

        // Felt: the shoulder of its sword arm driven back and the waist twisted after it, the helm thrown and then the chin
        // drawn in, the weight taken on the leg behind, the sword arm folded to its breast and the point let drop; the
        // shoulder back first, the helm and the sword later. Its feet stay. Ember gives less and sinks deeper.
        static Pose WincePose(int f, bool ember)
        {
            Pose At(float shove, float roll, float fold, float nod, float tilt, float kneel, float hips, (float, float, float) hand, (float, float, float) blade, (float, float, float) elbow, float cape, float light)
            {
                float deep = ember ? 1.45f : 1, thrown = ember ? 0.75f : 1;
                var p = With(P(0, kneel > 0.2f ? -0.6f : 0, 0, kneel * deep, hand: hand, blade: blade, cape: cape, glow: 0.25f, light: light), fold * thrown + (ember ? 4 : 0), roll * (ember ? 1.2f : 1), shove * thrown, hips, nod, tilt, elbow);
                float back = Math.Min(1, kneel * 4);
                return Legs(p, (3.5f, 0, 0, 1 + back, 0), (-3.5f, 0, 0, 2.5f * back, 0));
            }
            return f switch
            {
                0 => At(-4.5f, -9, -9, -14, -5, 0.05f, 1, (1, 4.5f, -8), (0.8f, 0.45f, -0.1f), (-2, 4, 1), -3.5f, 1),
                1 => At(-6, -12, -7, 4, 4, 0.16f, -1, (2.5f, 2, -6), (0.72f, 0.1f, -0.35f), (-3, 4, -2), -2, 1),
                2 => At(-5.5f, -11, -2, 22, 8, 0.3f, -2.5f, (4, -0.5f, -5), (0.5f, -0.1f, -0.85f), (-2.5f, 4, -3.5f), 1.5f, 0.95f),
                3 => At(-4.5f, -9, 1, 25, 8, 0.32f, -2.5f, (4, -0.5f, -6), (0.2f, -0.1f, -1), (-2.5f, 4, -3.5f), 2.5f, 0.9f),
                4 => At(-1.8f, -4, 2, 22, 6, 0.24f, -1.8f, (4, 0, -6.5f), (0.15f, -0.05f, -1), (-3, 3.5f, -3), 1.5f, 0.8f),
                5 => At(0.5f, 1.5f, 2, 15, 4, 0.14f, -0.8f, (4, 0.8f, -7.5f), (0.3f, 0, -0.95f), (-3.5f, 2.5f, -2), 0, 0.75f),
                6 => At(0.3f, 1, 1, 8, 2, 0.06f, 0, (4, 1.6f, -8.3f), (0.45f, 0.05f, -0.88f), (-4, 1.5f, -1), -0.5f, 0.7f),
                _ => At(0, 0, 1, 3, 0, 0, 0, (4.1f, 2.2f, -8.8f), (0.56f, 0.1f, -0.8f), (-4.3f, 0.8f, -0.6f), 0.3f, 0.65f),
            };
        }

        // Behind the point of its sword in a rush, the cape whipping.
        static Pose SlidePose(int f)
        {
            var p = BlowOf(GateTwinsPose.RushSlide).Value.Frames[StrikeFrame(GateTwinsPose.RushSlide)];
            float s = Sin(f / 4f * 2 * Math.PI), c = Cos(f / 4f * 2 * Math.PI);
            p.Cape += 2.2f * s;
            p.Rise += 0.6f * c;
            p.HandU += 0.8f * s;
            p.Trail = 0;
            p.Shake = 0;
            return p;
        }

        // The vow's guard, back to back and round: the swords stay crossed over it while its feet go.
        static Pose VowTurnPose(int f, bool ember)
        {
            var p = VowCrossed;
            float s = Sin(f / 8f * 2 * Math.PI), c = Math.Abs(Cos(f / 8f * 2 * Math.PI));
            p.Stride = (ember ? 0.75f : 0.45f) * s;
            p.Rise += (ember ? -1.4f : 0.7f) * c;
            p.Kneel += ember ? 0.1f * c : 0;
            p.Cape = 1.5f + 1.2f * s;
            p.HandU += (f & 1) == 0 ? 0.5f : -0.5f;
            p.Shake = 0;
            p.Pulse = 0.75f + 0.25f * (f & 1);
            return p;
        }

        // The first thing in a wind-up: its weight goes the other way, down into its legs. Ember deeper than Frost.
        static Pose Gathers(float lean, bool ember) => ember
            ? P(lean * 1.3f, -1.5f, -0.045f, 0.22f, 1.2f, hand: (3.5f, 2.5f, -12.6f), blade: (0.85f, 0.2f, -0.6f), cape: -1.6f, stride: 0.25f, glow: 0.35f, light: 0.75f, plant: 1)
            : P(lean, -0.8f, -0.03f, 0.12f, 0.6f, hand: (3.5f, 2.2f, -12.2f), blade: (0.88f, 0.15f, -0.48f), cape: -1.2f, stride: 0.12f, glow: 0.35f, light: 0.75f, plant: 1);

        // A wind-up as each of the two holds it: the last fifth is kept, trembling (Frost) or heaving (Ember).
        static Pose Tense(Pose p, float t, int f, bool ember)
        {
            float held = Math.Max(0, Math.Min(1, (t - 0.3f) / 0.5f));
            if (ember)
            {
                p.Lean *= 1 + 0.2f * held;
                p.Kneel += 0.05f * held;
            }
            if (t < 0.78f) return p;
            float shiver = (f & 1) == 0 ? 1 : -1;
            p.HandU += (ember ? 0.5f : 0.4f) * shiver;
            p.BladeU += 0.035f * shiver;
            p.Rise += (ember ? 0.35f : 0.3f) * shiver;
            p.Glow = Math.Min(1, p.Glow + 0.1f * shiver);
            return p;
        }

        // Between two poses with the blade turned round the shorter way instead of drawn through the hand.
        static Pose Mix(in Pose a, in Pose b, float u)
        {
            var p = Lerp(a, b, u);
            (p.BladeF, p.BladeR, p.BladeU) = BladeBetween(a, b, u);
            return p;
        }

        static float BladeAngle(in Pose a, in Pose b)
        {
            double la = Math.Sqrt(a.BladeF * a.BladeF + a.BladeR * a.BladeR + a.BladeU * a.BladeU), lb = Math.Sqrt(b.BladeF * b.BladeF + b.BladeR * b.BladeR + b.BladeU * b.BladeU);
            double dot = (a.BladeF * b.BladeF + a.BladeR * b.BladeR + a.BladeU * b.BladeU) / Math.Max(0.0001, la * lb);
            return (float)Math.Acos(Math.Max(-1, Math.Min(1, dot)));
        }

        static (float F, float R, float U) BladeBetween(in Pose a, in Pose b, float u)
        {
            float angle = BladeAngle(a, b), sine = Sin(angle);
            if (angle < 0.05f) return (b.BladeF, b.BladeR, b.BladeU);
            if (sine < 0.2f)
            {
                // Opposite ways: round by its right side.
                var side = P(blade: (0, 1, 0.15f));
                return u < 0.5f ? BladeBetween(a, side, u * 2) : BladeBetween(side, b, u * 2 - 1);
            }
            float la = (float)Math.Sqrt(a.BladeF * a.BladeF + a.BladeR * a.BladeR + a.BladeU * a.BladeU), lb = (float)Math.Sqrt(b.BladeF * b.BladeF + b.BladeR * b.BladeR + b.BladeU * b.BladeU);
            float wa = Sin((1 - u) * angle) / sine / la, wb = Sin(u * angle) / sine / lb;
            return (a.BladeF * wa + b.BladeF * wb, a.BladeR * wa + b.BladeR * wb, a.BladeU * wa + b.BladeU * wb);
        }

        // ---- The frames between two poses. ----

        public const int JointBase = 1000;

        static readonly Dictionary<(GateTwinsPose, int, GateTwinsPose, int, int, int), int> JointFrames = new Dictionary<(GateTwinsPose, int, GateTwinsPose, int, int, int), int>();
        static readonly List<(GateTwinsPose From, int At, GateTwinsPose To, int Then, int Step, int Steps)> JointList = new List<(GateTwinsPose, int, GateTwinsPose, int, int, int)>();

        // The number of the frame a step of the way from one pose's frame to another's.
        public static int JointFrame(GateTwinsPose from, int at, GateTwinsPose to, int then, int step, int steps)
        {
            var key = (from, at, to, then, step, steps);
            if (JointFrames.TryGetValue(key, out int frame)) return frame;
            JointFrames[key] = frame = JointBase + JointList.Count;
            JointList.Add(key);
            return frame;
        }

        // How many frames the way between takes: the further the sword and the body have to go, the more.
        public static int JointsBetween(GateTwinsPose from, int at, GateTwinsPose to, int then, bool ember)
        {
            var (a, b) = (PoseOf(from, at, ember), PoseOf(to, then, ember));
            float hand = (float)Math.Sqrt((a.HandF - b.HandF) * (a.HandF - b.HandF) + (a.HandR - b.HandR) * (a.HandR - b.HandR) + (a.HandU - b.HandU) * (a.HandU - b.HandU));
            float far = hand / 4.5f;
            void Far(float apart, float each) => far = Math.Max(far, Math.Abs(apart) / each);
            Far(BladeAngle(a, b), 0.6f);
            Far(a.Lean - b.Lean, 2.5f);
            Far(a.Rise - b.Rise, 2);
            Far(a.Lift - b.Lift, 1.8f);
            Far(a.Squash - b.Squash, 0.045f);
            Far(a.Kneel - b.Kneel, 0.16f);
            Far(a.Stride - b.Stride, 0.45f);
            Far(a.Cape - b.Cape, 4.5f);
            Far(a.Bones.Fold - b.Bones.Fold, 9);
            Far(a.Bones.Roll - b.Bones.Roll, 7);
            Far(a.Bones.Shove - b.Bones.Shove, 2.5f);
            Far(a.Bones.Nod - b.Bones.Nod, 14);
            Far(a.Bones.StepA - b.Bones.StepA, 5);
            Far(a.Bones.StepB - b.Bones.StepB, 5);
            bool slow = from == GateTwinsPose.Broken || to == GateTwinsPose.Broken || from == GateTwinsPose.Downed || to == GateTwinsPose.Downed;
            return far <= 1 ? 0 : Math.Min(slow ? 7 : 5, (int)Math.Ceiling(far) - 1);
        }

        // How its light flickers and its cape stirs in such a frame: on from the one it left.
        static int JointTick(int frame)
        {
            if (frame < JointBase) return frame;
            if (frame - JointBase >= JointList.Count) return 0;
            var joint = JointList[frame - JointBase];
            return (joint.At < JointBase ? joint.At : 0) + joint.Step;
        }

        static Pose JointPose(int frame, bool ember)
        {
            if (frame - JointBase >= JointList.Count) return Rest;
            var (from, at, to, then, step, steps) = JointList[frame - JointBase];
            var (a, b) = (PoseOf(from, at, ember), PoseOf(to, then, ember));
            // What shook it or flew off it is gone at once.
            a.Shake = b.Shake = a.Trail = b.Trail = 0;
            a.Burst = b.Burst = 1;
            // A turn once round is no turn.
            a.Spin -= 360 * (float)Math.Round((a.Spin - b.Spin) / 360);
            float u = step / (float)(steps + 1), late = Math.Max(0, (u - 0.25f) / 0.75f);
            var p = Lerp(a, b, Smooth(u));
            // The body first, the arm after it, the blade after that and the cape last.
            float arm = Smooth(u * u * 0.35f + u * 0.65f), blade = Smooth(u * u * 0.6f + u * 0.4f);
            p.HandF = a.HandF + (b.HandF - a.HandF) * arm;
            p.HandR = a.HandR + (b.HandR - a.HandR) * arm;
            p.HandU = a.HandU + (b.HandU - a.HandU) * arm;
            (p.BladeF, p.BladeR, p.BladeU) = BladeBetween(a, b, blade);
            p.Cape = a.Cape + (b.Cape - a.Cape) * Smooth(late) + 0.4f * (b.Lean - a.Lean) * Sin(Math.PI * u);
            return p;
        }
    }
}

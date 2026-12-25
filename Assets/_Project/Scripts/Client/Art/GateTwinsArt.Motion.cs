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
        // Two breaths, and in the second its habit.
        public const int IdleFrames = 20;
        public const int WinceFrames = 3;

        static float Sin(double v) => (float)Math.Sin(v);
        static float Cos(double v) => (float)Math.Cos(v);
        static float Smooth(float u) => u * u * (3 - 2 * u);

        static Pose WalkPose(int f, bool ember)
        {
            int k = f % StepFrames;
            // The foot that goes ahead in this step.
            float foot = f < StepFrames ? 1 : -1;
            if (k < StepGoes)
            {
                float g = (k + 0.5f) / StepGoes, s = -Cos(Math.PI * g) * foot, over = Sin(Math.PI * g);
                if (!ember)
                    // Pushed off and sliding, low, the sword trailing behind.
                    return P(2.5f + 1.8f * over, -0.4f - 0.9f * over, -0.02f * over, 0.05f + 0.11f * over, 0.6f, hand: (-4 - 1.5f * over, 4, -8 + over), blade: (-0.85f, 0.25f, -0.3f + 0.1f * over),
                        cape: 4 + 3.5f * over, stride: 0.85f * s, glow: 0.3f, light: 0.7f, aura: 0.45f);
                // Off the floor from one foot to the other, the sword swung against the legs.
                return P(4.5f - 1.2f * over, -0.6f + 0.8f * over, 0.02f * over, 0.14f * (1 - over), 0.8f * (1 - over), hand: (3 - 4.5f * s, 3, -10.5f + over), blade: (0.8f, 0.25f, -0.42f - 0.16f * s),
                    cape: 3.5f + 3.5f * over, stride: 1.45f * s, glow: 0.3f, light: 0.7f, aura: 0.35f, lift: 3.6f * over);
            }
            if (!ember)
                return k switch
                {
                    // Checked: leant back over its toes, up, and straight.
                    StepGoes => P(0.4f, 0.3f, 0.005f, hand: (-2.5f, 4.4f, -9.4f), blade: (-0.55f, 0.4f, -0.73f), cape: 2.2f, stride: 0.5f * foot, glow: 0.3f, aura: 0.3f, plant: 1),
                    StepGoes + 1 => P(-1.5f, 2.2f, 0.035f, hand: (0.8f, 3.8f, -10.6f), blade: (0.15f, 0.38f, -0.9f), cape: -1.8f, stride: 0.22f * foot, glow: 0.25f, aura: 0.15f, plant: 1),
                    _ => P(-0.6f, 1.6f, 0.02f, hand: (2.4f, 2.7f, -11.6f), blade: (0.65f, 0.24f, -0.7f), cape: -1.2f, stride: 0.07f * foot, glow: 0.25f, plant: 1),
                };
            return k switch
            {
                // Down on its heel, and all its weight after it.
                StepGoes => P(3.4f, -1.2f, -0.03f, 0.17f, 1.2f, hand: (3 - 3 * foot, 3, -12), blade: (0.8f, 0.25f, -0.62f), cape: 0.5f, stride: 1.15f * foot, glow: 0.35f, light: 0.8f, aura: 0.35f, plant: 1),
                StepGoes + 1 => P(1.6f, -1.6f, -0.04f, 0.26f, 1.4f, hand: (3 - 1.5f * foot, 2.5f, -12.5f), blade: (0.83f, 0.2f, -0.6f), cape: -2.6f, stride: 0.75f * foot, glow: 0.3f, aura: 0.2f, plant: 1),
                _ => P(0.6f, -0.4f, -0.015f, 0.1f, 0.6f, blade: (0.85f, 0.17f, -0.55f), cape: -1.2f, stride: 0.35f * foot, glow: 0.25f, plant: 1),
            };
        }

        static Pose IdlePose(int f, bool ember)
        {
            float breath = 0.5f - 0.5f * Cos(f / (IdleFrames / 2f) * 2 * Math.PI), late = 0.5f - 0.5f * Cos((f / (IdleFrames / 2f) - 0.12f) * 2 * Math.PI);
            // The habit: up in the second breath and down again.
            float u = (f - IdleFrames / 2 + 1) / (IdleFrames / 2f), habit = u <= 0 ? 0 : Smooth(Math.Min(1, Math.Min(u, 1.1f - u) / 0.38f));
            if (!ember)
            {
                // Hardly breathing, straight as its sword; then the blade brought up before its helm and let down.
                var still = P(-0.2f, 0.4f + 1.1f * breath, 0.006f * breath, hand: (3, 2, -12 + 0.9f * late), blade: (0.85f, 0.15f, -0.52f + 0.05f * late), cape: 0.4f + 0.8f * late, glow: 0.2f + 0.1f * breath,
                    light: 0.55f + 0.15f * breath);
                var salute = P(-0.8f, 1.6f, 0.02f, bow: -0.6f, hand: (6, -1.5f, -5), blade: (0.12f, -0.05f, 1), cape: 1.2f, glow: 0.6f, light: 0.8f);
                return Mix(still, salute, habit);
            }
            // Heaving, its weight on one leg; then the sword heaved up on its shoulder and dropped.
            var heavy = P(0.6f + 0.9f * breath, -0.8f + 2f * breath, -0.015f + 0.02f * breath, 0.08f - 0.06f * breath, 0.8f - 1.1f * late, hand: (3 + 0.6f * late, 2.4f, -12.6f + 1.4f * late),
                blade: (0.85f, 0.2f, -0.58f + 0.08f * late), cape: 0.4f + 1.4f * late, stride: 0.22f, glow: 0.22f + 0.14f * breath, light: 0.55f + 0.25f * breath, plant: 1);
            var shouldered = P(-1.4f, 0.4f, 0, 0.04f, -0.8f, hand: (3, 4, -4.5f), blade: (-0.55f, 0.3f, 0.75f), cape: 1.6f, stride: 0.3f, glow: 0.5f, light: 0.9f, plant: 1);
            return Mix(heavy, shouldered, habit);
        }

        // Felt, not thrown: a knock back of a pixel or two and out of it at once.
        static Pose WincePose(int f, bool ember)
        {
            float u = f == 0 ? 1 : f == 1 ? 0.65f : 0.25f;
            return Lerp(P(rise: 0.6f), ember ? P(-1.3f, -0.8f, -0.02f, 0.08f, 1, hand: (2.4f, 3, -12.5f), cape: -1, light: 0.9f, plant: 1) : P(-1.8f, 0.6f, 0, bow: -0.6f, hand: (1.8f, 3.2f, -11), cape: -1.6f, light: 0.9f), u);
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

using System.Collections.Generic;

namespace Game.Client
{
    // How Kyle gets from one pose to the next (Docs/BossMotion.md). His body is a skeleton, so what lies between two poses
    // is a pose of its own: the feet and the trunk go first, the arms after them and the sword last, the hands round the
    // chest and not through it. Here too: his walk on planted feet, the side step, the small steps he turns on, the roll
    // over his shoulder, and what he does with himself while he waits.
    static partial class HeroKyleArt
    {
        // ---- Between two poses ----

        // The most frames drawn between two poses.
        public const int MostJoints = 6;

        // How many frames it takes from one pose to the other: by how far the sword and the body have to go.
        public static int JointsBetween(KylePose from, int fromFrame, KylePose to, int toFrame)
        {
            float far = Apart(PoseOf(from, fromFrame), PoseOf(to, toFrame));
            return far < 2.5f ? 0 : System.Math.Max(1, System.Math.Min(MostJoints, Round(far / 7.5f)));
        }

        // How far apart two poses are (pixels): the farthest any of him has to go; the point of the sword counts for less, as
        // it is thin.
        static float Apart(in Pose a, in Pose b)
        {
            var (from, to) = (RigOf(a), RigOf(b));
            float tip = (from.Sword.Hand + from.Sword.Dir * SwordLength - to.Sword.Hand - to.Sword.Dir * SwordLength).Length * 0.55f;
            float feet = System.Math.Max(new V3(a.RightF - b.RightF, a.RightR - b.RightR, a.RightU - b.RightU).Length, new V3(a.LeftF - b.LeftF, a.LeftR - b.LeftR, a.LeftU - b.LeftU).Length);
            float head = (from.Head - to.Head).Length * 1.6f, hand = (from.Hand - to.Hand).Length;
            float tumbled = System.Math.Abs(a.Over - b.Over) / 360 * 60;
            return System.Math.Max(System.Math.Max(System.Math.Max(tip, feet), System.Math.Max(head, hand)), tumbled);
        }

        // The step-th of so many frames between two poses.
        static Pose Between(in Pose a, in Pose b, int step, int joints)
        {
            float t = step / (joints + 1f);
            // The body is ahead of the way and the sword behind it.
            float body = Eased(Clamp01(t * 1.2f)), arms = Eased(t), sword = Eased(Clamp01(t * 1.2f - 0.12f));
            var p = Lerp(a, b, body);
            var arm = Lerp(a, b, arms);
            (p.HandF, p.HandR, p.HandU, p.Off, p.Turn, p.Lend, p.Free, p.Swing, p.Wrap) = (arm.HandF, arm.HandR, arm.HandU, arm.Off, arm.Turn, arm.Lend, arm.Free, arm.Swing, arm.Wrap);
            // From one side of him to the other the hands go round in front.
            float across = System.Math.Abs(a.HandR - b.HandR);
            if (across > 8) p.HandF += (across - 8) * 0.45f * 4 * arms * (1 - arms);
            (p.BladeF, p.BladeR, p.BladeU) = Swept((a.BladeF, a.BladeR, a.BladeU), (b.BladeF, b.BladeR, b.BladeU), sword);
            // A foot that changes its place is lifted to it: the left first, then the right.
            p.LeftU += Lifted(a.LeftF, a.LeftR, b.LeftF, b.LeftR, Clamp01(t * 1.6f));
            p.RightU += Lifted(a.RightF, a.RightR, b.RightF, b.RightR, Clamp01(t * 1.6f - 0.6f));
            (p.LeftF, p.LeftR) = (Along(a.LeftF, b.LeftF, t * 1.6f), Along(a.LeftR, b.LeftR, t * 1.6f));
            (p.RightF, p.RightR) = (Along(a.RightF, b.RightF, t * 1.6f - 0.6f), Along(a.RightR, b.RightR, t * 1.6f - 0.6f));
            p.Sheath = t < 0.5f ? a.Sheath : b.Sheath;
            p.Eye = t < 0.4f ? a.Eye : b.Eye;
            p.Cape = Lerp(a, b, arms).Cape - 1.5f * (b.Lean - a.Lean) * 0.2f * arms * (1 - arms) * 4;
            p.Trail = p.Shake = p.Pulse = 0;
            return p;
        }

        static float Eased(float u) => u * u * (3 - 2 * u);

        static float Along(float a, float b, float u) => a + (b - a) * Eased(Clamp01(u));

        // How high a foot is on its way: a short one hardly leaves the ground.
        static float Lifted(float f0, float r0, float f1, float r1, float u)
        {
            float far = (float)System.Math.Sqrt((f1 - f0) * (f1 - f0) + (r1 - r0) * (r1 - r0));
            return far < 1.5f ? 0 : System.Math.Min(3, far * 0.35f) * (float)System.Math.Sin(System.Math.PI * u);
        }

        // The way the blade points, swung round from one way to the other; when they are opposite, over in front of him.
        static (float, float, float) Swept((float F, float R, float U) from, (float F, float R, float U) to, float u)
        {
            V3 a = new V3(from.F, from.R, from.U), b = new V3(to.F, to.R, to.U);
            a *= 1 / System.Math.Max(0.01f, a.Length);
            b *= 1 / System.Math.Max(0.01f, b.Length);
            float dot = a.F * b.F + a.R * b.R + a.U * b.U;
            if (dot < -0.75f)
            {
                var middle = new V3((a.F + b.F) / 2 + 0.8f, (a.R + b.R) / 2, (a.U + b.U) / 2 + 0.6f);
                middle *= 1 / middle.Length;
                return u < 0.5f ? Swept(from, (middle.F, middle.R, middle.U), u * 2) : Swept((middle.F, middle.R, middle.U), to, u * 2 - 1);
            }
            double angle = System.Math.Acos(System.Math.Max(-1, System.Math.Min(1, dot)));
            if (angle < 0.05) return (a.F + (b.F - a.F) * u, a.R + (b.R - a.R) * u, a.U + (b.U - a.U) * u);
            float ka = (float)(System.Math.Sin((1 - u) * angle) / System.Math.Sin(angle)), kb = (float)(System.Math.Sin(u * angle) / System.Math.Sin(angle));
            var at = a * ka + b * kb;
            return (at.F, at.R, at.U);
        }

        // A frame between two poses, drawn. No light trails it: nothing is struck on the way.
        public static PixelImage DrawBetween(BossView view, KylePose from, int fromFrame, KylePose to, int toFrame, int step, int joints, int phase) =>
            Render(view, Between(PoseOf(from, fromFrame), PoseOf(to, toFrame), step, joints), KylePose.Idle, step * 2 > joints ? TintOf(to) : TintOf(from), step, phase, out _);

        // Where his head, his hands and his sword are on a frame, kept: asked for on every new picture.
        static readonly Dictionary<int, Joints> KeptJoints = new Dictionary<int, Joints>();

        public static Joints JointsKept(BossView view, KylePose pose, int frame)
        {
            int key = ((int)pose * 8 + (int)view) * 64 + frame;
            if (!KeptJoints.TryGetValue(key, out var joints)) KeptJoints[key] = joints = PlacesOf(view, PoseOf(pose, frame));
            return joints;
        }

        public static Joints PlacesBetween(BossView view, KylePose from, int fromFrame, KylePose to, int toFrame, int step, int joints) =>
            PlacesOf(view, Between(PoseOf(from, fromFrame), PoseOf(to, toFrame), step, joints));

        static Joints PlacesOf(BossView view, in Pose p)
        {
            // Turned over he is a ball on the ground.
            if (p.Over > 1) return new Joints { HandX = 0, HandY = 10, TipX = 0, TipY = 12, HeadX = 0, HeadY = 14, SheathX = 0, SheathY = 10 };
            return PlacesOf(new Sheet(view), RigOf(p));
        }

        static Joints PlacesOf(Sheet s, in Rig rig)
        {
            var (hx, hy, _) = s.At(rig.Hand);
            var seen = Seen(s, rig.Sword, SwordLength);
            var (ex, ey, _) = s.At(rig.Head);
            var (mx, my, _) = s.At(rig.Mouth);
            return new Joints
            {
                HandX = hx - Width / 2, HandY = GroundRow - hy, TipX = seen.X0 + seen.DX - Width / 2, TipY = GroundRow - (seen.Y0 + seen.DY), HeadX = ex - Width / 2, HeadY = GroundRow - ey,
                SheathX = mx - Width / 2, SheathY = GroundRow - my,
            };
        }

        // ---- After a blow: back to his guard. The weight comes up first and the rear foot under it, the sword is brought
        // round after it, a little past its mark, and settles. ----

        static Pose Settled(in Pose from, float t)
        {
            float body = Eased(Clamp01(t * 1.5f)), arms = Eased(Clamp01(t * 1.35f - 0.1f)), sword = Eased(Clamp01(t * 1.3f - 0.12f));
            // How far past: a push that dies away.
            float past = t > 0.6f ? (float)System.Math.Sin((t - 0.6f) / 0.4f * System.Math.PI) : 0;
            var p = Lerp(from, Rest, body);
            var arm = Lerp(from, Rest, arms);
            (p.HandF, p.HandR, p.HandU, p.Off, p.Cape) = (arm.HandF, arm.HandR, arm.HandU, arm.Off, arm.Cape + 1.5f * (float)System.Math.Sin(t * System.Math.PI));
            float across = System.Math.Abs(from.HandR - Rest.HandR);
            if (across > 8) p.HandF += (across - 8) * 0.45f * 4 * arms * (1 - arms);
            (p.BladeF, p.BladeR, p.BladeU) = Swept((from.BladeF, from.BladeR, from.BladeU), (Rest.BladeF, Rest.BladeR, Rest.BladeU), sword);
            // Past his guard: the point drops under its mark, the knees give.
            p.BladeU -= 0.22f * past;
            p.HandU -= 1.1f * past;
            p.Drop += 1.3f * past;
            p.Lean += 0.8f * past;
            // The front foot is drawn in, then the rear one takes its place.
            p.LeftU += Lifted(from.LeftF, from.LeftR, Rest.LeftF, Rest.LeftR, Clamp01(t * 2.2f - 0.1f));
            p.RightU += Lifted(from.RightF, from.RightR, Rest.RightF, Rest.RightR, Clamp01(t * 2.2f - 0.9f));
            (p.LeftF, p.LeftR) = (Along(from.LeftF, Rest.LeftF, t * 2.2f - 0.1f), Along(from.LeftR, Rest.LeftR, t * 2.2f - 0.1f));
            (p.RightF, p.RightR) = (Along(from.RightF, Rest.RightF, t * 2.2f - 0.9f), Along(from.RightR, Rest.RightR, t * 2.2f - 0.9f));
            return p;
        }

        // Held after a blow he is not a statue: the breath goes out of him and the point sinks. share: how far through.
        static Pose Let(Pose p, float share)
        {
            float u = (float)System.Math.Sin(share * System.Math.PI);
            p.Drop += 0.9f * u;
            p.Lean += 0.7f * u;
            p.HandU -= 0.9f * u;
            p.BladeU -= 0.09f * u;
            p.Cape += 0.9f * (float)System.Math.Sin(share * System.Math.PI * 2);
            return p;
        }

        // The end of a wind-up (the last quarter): wound no further, but strung, sinking a hair with the sword drawn on.
        static Pose Strung(Pose p, float t, int frame)
        {
            float u = Clamp01((t - 0.72f) / 0.28f);
            if (u <= 0) return p;
            p.Drop += 0.9f * u;
            p.HandF -= 0.7f * u;
            p.Lean -= 0.6f * u;
            p.BladeU += (frame & 1) == 0 ? 0.035f * u : -0.035f * u;
            p.Cape += (frame & 1) == 0 ? 0.6f * u : -0.6f * u;
            return p;
        }

        // ---- On his feet ----

        // How far a foot goes back under him while it stands (half of it, pixels), and the floor one round of both feet
        // covers seen from the side (tiles). Toward the eye or away the floor is seen shorter, and so are the steps.
        const float StrideReach = 8, SideReach = 5;

        public static float StrideTiles(BossView view, bool aside)
        {
            float seen = view switch { BossView.Side => 1f, BossView.FrontSide or BossView.BackSide => 0.85f, _ => 0.7f };
            // Going aside it is the other way about.
            if (aside) seen = view switch { BossView.Side => 0.75f, BossView.FrontSide or BossView.BackSide => 0.85f, _ => 1f };
            return 4 * (aside ? SideReach : StrideReach) * seen / 16;
        }

        // A foot at a share of its round: planted while the body goes over it, then lifted and set down ahead.
        static (float Along, float Up) FootAt(float round, float reach, float high)
        {
            round -= (float)System.Math.Floor(round);
            if (round < 0.5f) return (reach - 4 * reach * round, 0);
            float u = (round - 0.5f) * 2;
            return (-reach + 2 * reach * Eased(u), high * (float)System.Math.Sin(System.Math.PI * u));
        }

        // The frames of one round of the walk; there are three of them, the chest further ahead in each: how he sets off.
        public const int WalkFrames = 12;

        static Pose Walking(float round, float setsOff)
        {
            var (right, rightUp) = FootAt(round, StrideReach, 3.6f);
            var (left, leftUp) = FootAt(round + 0.5f, StrideReach, 3.6f);
            // Low as a foot comes down and up over the standing one; the hips over that one, the shoulders against them.
            float bob = (float)System.Math.Cos(round * 4 * System.Math.PI), sway = (float)System.Math.Cos(round * 2 * System.Math.PI), over = (float)System.Math.Sin((round + 0.07f) * 2 * System.Math.PI);
            float dip = System.Math.Max(0, bob) * System.Math.Max(0, bob);
            var p = P(2.6f + 3.2f * setsOff + 0.6f * dip, -0.5f * over, drop: 1.6f + 0.8f * bob + 0.9f * dip, twist: -10 + 9 * sway, right: (right, 3.8f, rightUp), left: (left, -3.8f, leftUp), hand: (7 - 0.9f * sway, -3, -9 + 0.5f * bob - 0.6f * dip),
                blade: (0.8f, 0.02f - 0.04f * sway, 0.5f + 0.05f * bob), cape: 4.6f + 1.3f * over, bow: 0.8f * setsOff);
            p.Hips = 1.5f * over;
            // Up with the heel that comes off the ground (late on the floor, and while it goes through).
            p.Lift = System.Math.Max(rightUp, 0) / 3.6f - System.Math.Max(leftUp, 0) / 3.6f;
            // The empty hand goes against the leg of its own side.
            (p.Free, p.Swing) = (1, sway);
            return p;
        }

        // Stopped: the front knee takes it, then the rear foot is drawn up under him and the hand finds the grip.
        public const int HaltFrames = 7;
        public const float HaltSeconds = 0.045f;

        static Pose Halting(int f)
        {
            Pose taken = P(4.2f, drop: 4.8f, twist: -4, right: (-9, 4, 0.6f), left: (7.5f, -4, 0), hand: (7.5f, -4, -10), blade: (0.85f, -0.05f, 0.35f), off: 0.2f, cape: -1.5f, bow: 0.6f);
            Pose drawn = P(1.6f, drop: 2.8f, twist: -10, right: (-7, 4.3f, 2.2f), left: (6.8f, -4, 0), hand: (7.2f, -5, -9.4f), blade: (0.8f, -0.1f, 0.5f), off: 0.9f, cape: 0);
            return Keys(f / (float)HaltFrames, (0, Lerp(Walking(0.5f, 0), taken, 0.5f)), (0.35f, taken), (0.72f, drawn), (1, Rest));
        }

        // Round you, his front to you: one foot out, the other after it.
        static Pose Sidling(float round)
        {
            var (right, rightUp) = FootAt(round, SideReach, 2.6f);
            var (left, leftUp) = FootAt(round + 0.5f, SideReach, 2.6f);
            float bob = (float)System.Math.Cos(round * 4 * System.Math.PI), sway = (float)System.Math.Cos(round * 2 * System.Math.PI);
            return P(1.8f, 1.1f + 0.4f * sway, drop: 3 + 0.7f * bob, twist: -12, right: (-5, 5 + right * 0.9f, rightUp), left: (5.5f, -4.5f + left * 0.9f, leftUp), hand: (7, -5 - 0.4f * sway, -9 + 0.3f * bob),
                cape: 2.4f + 0.8f * sway);
        }

        // Turning on the spot, which way he turns and whether the head can show it: to his right, to his left (the head a view
        // ahead of him), and to his right and his left with the head where it was (out of the views from the front and the back).
        public const int StepFrames = 4;

        // One foot keeps its toe on the floor and the other opens to the new way, then it comes after; the hands are left
        // behind at the hip and come round before his belly, and the end of the cape last of all.
        static Pose Stepping(int f)
        {
            int kind = f / StepFrames;
            float way = (kind & 1) == 0 ? 1 : -1;
            f %= StepFrames;
            var p = Rest;
            p.Drop = f == 0 ? 2.4f : f == 1 ? 3.6f : f == 2 ? 2.6f : 3.1f;
            if (way > 0)
            {
                // Round to his right on the left toe.
                (p.LeftF, p.LeftR) = (5.5f, -3);
                if (f == 0) (p.RightF, p.RightR, p.RightU) = (-5, 7, 2.6f);
                else if (f == 1) (p.RightF, p.RightR) = (-3.5f, 8.5f);
                else if (f == 2) (p.LeftF, p.LeftR, p.LeftU) = (6, -3.5f, 2);
            }
            else
            {
                (p.RightF, p.RightR) = (-5, 3.5f);
                if (f == 0) (p.LeftF, p.LeftR, p.LeftU) = (6, -6.5f, 2.6f);
                else if (f == 1) (p.LeftF, p.LeftR) = (4.5f, -8);
                else if (f == 2) (p.RightF, p.RightR, p.RightU) = (-5.5f, 4, 2);
            }
            p.Hips = f < 2 ? -0.9f * way : 0.7f * way;
            if (kind < 2) p.Turn = f < 3 ? way : 0;
            float late = f == 0 ? 1 : f == 1 ? 0.75f : f == 2 ? 0.4f : 0.15f;
            p.Spin = -24 * way * late;
            p.HandF -= 2.2f * late;
            p.HandU -= 0.8f * late;
            p.BladeU -= 0.12f * late;
            p.Wrap = -46 * way * (f == 0 ? 0.7f : f == 1 ? 1 : f == 2 ? 0.8f : 0.45f);
            p.Cape = 1.6f + 1.6f * late;
            return p;
        }

        // ---- The roll: down over his front knee, over on his shoulder with the sword laid along his arm, and up on the
        // other foot. Over is how far he has turned (degrees); WorldView goes through it by the floor he covers. ----

        static readonly Pose RollDown = P(7, drop: 7.5f, twist: 6, right: (-9, 4, 0), left: (8, -3.5f, 0), hand: (3, -4, -9), blade: (-0.72f, -0.55f, 0.3f), off: 0.4f, cape: 5, bow: 3.5f);
        static readonly Pose RollBall = Tucked(P(5, drop: 10, twist: 6, right: (2, 3, 0), left: (4, -3, 0.5f), hand: (4, -4, -5), blade: (-0.2f, -0.97f, 0.1f), off: 0.7f, cape: -2, bow: 3, eye: -1));

        static Pose Tucked(Pose p)
        {
            p.Tuck = 1;
            return p;
        }

        static readonly Pose RollUp = P(6, drop: 8.5f, twist: -6, right: (-6, 4.5f, 0), left: (8, -4, 0), hand: (6, -5, -9), blade: (0.3f, -0.75f, -0.1f), off: 0.7f, cape: 4, bow: 2);

        public const int RollFrames = 16;
        // The frames he is still on his feet for before he goes over, and from which he is on them again.
        public const int RollGoes = 3, RollLands = 13;

        static Pose Rolling(int f)
        {
            float t = f / (float)(RollFrames - 1);
            var p = Keys(t, (0, Lerp(Rest, RollDown, 0.45f)), (0.16f, RollDown), (0.34f, RollBall), (0.7f, RollBall), (0.88f, RollUp), (1, Lerp(RollUp, Rest, 0.4f)));
            float over = Clamp01((t - 0.12f) / 0.74f);
            p.Over = 360 * (0.35f * Eased(over) + 0.65f * over);
            if (p.Over >= 359) p.Over = 0;
            return p;
        }

        // ---- Waiting ----

        // Two breaths, the weight on the one foot and then on the other, so that no two that follow are the same.
        public const int BreathFrames = 10;

        static Pose Waits(int f)
        {
            float round = f / (float)BreathFrames, s = (float)System.Math.Sin(round * 2 * System.Math.PI), c = (float)System.Math.Cos(round * 2 * System.Math.PI), half = (float)System.Math.Sin(round * System.Math.PI);
            float drift = (float)System.Math.Sin(round * System.Math.PI + 0.6f) - 0.56f;
            // On the balls of his feet: the knees give and rise, the shoulders a beat after them, the point draws a small circle.
            // (The wrist after the shoulder: it is still on its way down when that comes up.)
            float wrist = (float)System.Math.Sin(round * 2 * System.Math.PI - 1.5f);
            return P(1 + 0.4f * s, -0.9f * half, drop: 2.2f + 0.8f * s, twist: -12 + 2.2f * drift, hand: (7 + 0.5f * c, -5, -9 + 0.9f * wrist),
                blade: (0.78f, -0.12f + 0.06f * c, 0.6f + 0.05f * wrist), cape: 1.2f + 0.9f * (float)System.Math.Cos(round * 2 * System.Math.PI - 0.5f));
        }

        // His habit: he changes his grip. The left hand opens and goes to the scabbard's mouth, the sword turns over once
        // in the right, the front foot is lifted and set down again, and the hand comes back to the hilt.
        public const int HabitFrames = 16;
        public const float HabitSeconds = 1.15f;

        static Pose Regrips(int f)
        {
            float t = f / (float)(HabitFrames - 1);
            // (The point never down to where a thrust would start from, and the back of the hand comes round softly.)
            Pose loose = P(0.4f, 0.6f, drop: 1.4f, twist: -4, left: (6, -4, 0), hand: (7.5f, -1.5f, -8), blade: (0.74f, 0.12f, 0.55f), off: 0.25f, cape: 1.6f);
            Pose low = P(0, 0.9f, drop: 1.3f, twist: 1, left: (4.5f, -4, 2.2f), hand: (7.6f, 0.5f, -8.4f), blade: (0.8f, 0.34f, 0.26f), off: 0, cape: 2, bow: 0.8f);
            Pose round = P(0.4f, 0.7f, drop: 1.6f, twist: -1, left: (5.5f, -4, 1), hand: (7.2f, 0.5f, -7.6f), blade: (0.62f, 0.44f, 0.42f), off: 0, cape: 1.8f, bow: 0.6f);
            Pose up = P(1.2f, drop: 2.4f, twist: -7, hand: (7, -2.5f, -7.8f), blade: (0.6f, 0.08f, 0.8f), off: 0.35f, cape: 1.2f);
            Pose taken = P(1.6f, drop: 2.9f, twist: -13, hand: (7.3f, -5, -9.7f), blade: (0.82f, -0.12f, 0.5f), cape: 0.8f);
            var p = Keys(t, (0, Rest), (0.18f, loose), (0.38f, low), (0.54f, round), (0.7f, up), (0.85f, taken), (1, Rest));
            // His chest goes on breathing all through it, into the breath that follows.
            float breath = (float)System.Math.Sin((t - 1) * 0.6f * 2 * System.Math.PI);
            p.Drop += 0.7f * breath;
            p.Lean += 0.35f * breath;
            return p;
        }

        // A blow felt: the struck shoulder folds and the elbow gives, the sword goes down after them with his weight on the
        // rear leg; then the trunk is up again, and the wrist a beat after it.
        public const int JoltFrames = 9;
        public const float JoltSeconds = 0.045f;

        static Pose Jolted(int f)
        {
            Pose hit = P(-3, 1.4f, drop: 3, twist: 10, right: (-7.5f, 5, 0), left: (6.5f, -4, 1), hand: (5.5f, -3.5f, -9.5f), blade: (0.8f, 0, 0.35f), off: 0.7f, cape: -2.2f, bow: -1, eye: -1, grit: 1);
            Pose folded = P(-2.4f, 1.8f, drop: 5, twist: 14, right: (-7.5f, 5, 0), left: (6.5f, -4, 0), hand: (5, -3, -12), blade: (0.85f, 0, -0.3f), off: 0.4f, cape: -0.5f, bow: 1.8f, eye: -1, grit: 1).Wrist(0.8f, 0);
            Pose kept = P(-1.4f, 1.2f, drop: 4.4f, twist: 6, right: (-7.5f, 5, 0), hand: (5.5f, -3.5f, -12), blade: (0.85f, 0, -0.34f), off: 0.5f, cape: 1, bow: 1, grit: 1).Wrist(0.6f, 0);
            Pose stood = P(1, 0.2f, drop: 2.4f, twist: -9, right: (-6.5f, 4.5f, 0), hand: (6.6f, -4.5f, -11.4f), blade: (0.85f, -0.05f, -0.16f), off: 0.8f, cape: 1.4f);
            return Keys(f / (float)JoltFrames, (0, hit), (0.24f, folded), (0.5f, kept), (0.76f, stood), (1, Rest));
        }

        // ---- Stunned: in, and out of it again ----

        public const int ReelFrames = 9, RallyFrames = 10;
        public const float ReelSeconds = 0.045f, RallySeconds = 0.05f;

        static Pose Reeling(int f)
        {
            Pose thrown = P(-3, 1, drop: 2.5f, twist: 16, right: (-8, 5.5f, 0), left: (4.5f, -5, 1.6f), hand: (7, -1, -5), blade: (0.7f, 0, -0.35f), off: 0.2f, cape: -2, bow: -1, eye: -1, grit: 1);
            // The point meets the floor at the end of a straight arm; the wrist gives, and the elbow.
            Pose meets = Planted(P(1, 0.5f, drop: 2.2f, twist: 4, right: (-7.5f, 6, 0), left: (6, -6, 0), hand: (11, -4, -4), off: 0.4f, cape: 1.5f, bow: 0.5f, eye: -1, grit: 1), SpentAhead, SpentRight);
            Pose wrist = Planted(P(3.5f, 0.3f, drop: 3, twist: -2, right: (-7, 6, 0), left: (6, -6, 0), hand: (10, -5, -5.5f), off: 0.8f, cape: 1, bow: 1.5f, eye: -1).Wrist(0.2f, 0), SpentAhead, SpentRight);
            Pose folds = Planted(P(6, drop: 5.6f, twist: -4, right: (-7, 6, 0), left: (6, -6, 0), hand: (8, -5.5f, -4), cape: 0, bow: 4, eye: -1).Wrist(1, 0), SpentAhead, SpentRight);
            return Keys(f / (float)ReelFrames, (0, thrown), (0.34f, meets), (0.58f, wrist), (0.84f, folds), (1, SpentPose.Wrist(0.8f, 0)));
        }

        static Pose Rallying(int f)
        {
            // The head first; then off the rear foot, the sword still in the floor; then that.
            Pose looks = Planted(P(4.4f, drop: 4.2f, twist: -4, right: (-7, 6, 0), left: (6, -6, 0), hand: (9, -5.5f, -5), cape: 0, bow: -0.8f).Wrist(0.6f, 0), SpentAhead, SpentRight);
            Pose pushes = Planted(P(4.5f, drop: 5.4f, twist: -8, right: (-8.5f, 5.5f, 0.8f), left: (6.5f, -5, 0), hand: (9, -5.5f, -4), cape: 1.5f, bow: -0.5f, grit: 1).Wrist(0.3f, 0), SpentAhead, SpentRight);
            Pose stands = Planted(P(2.5f, drop: 1.8f, twist: -12, right: (-7, 5, 0), left: (6.5f, -4.5f, 0), hand: (9.5f, -5.5f, -6), cape: 2.5f), SpentAhead, SpentRight);
            return Keys((f + 1) / (float)RallyFrames, (0, SpentPose.Wrist(0.8f, 0)), (0.3f, looks), (0.52f, pushes), (0.74f, stands), (1, Rest));
        }

        // A picture turned over by so many degrees (head first, to where he faces) about his middle, resting on the ground.
        static PixelImage Turned(PixelImage image, float degrees)
        {
            double turn = degrees * System.Math.PI / 180, c = System.Math.Cos(turn), n = System.Math.Sin(turn);
            // The middle of what there is of him, and how low he reaches when turned: he rolls on that.
            double sx = 0, sy = 0;
            int count = 0;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (image.IsSet(x, y))
                    {
                        sx += x;
                        sy += y;
                        count++;
                    }
            if (count == 0) return image;
            double cx = sx / count, cy = sy / count;
            var lows = new List<double>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (image.IsSet(x, y)) lows.Add((x - cx) * n + (y - cy) * c);
            // (Not on the last pixel of the cape's hem.)
            lows.Sort();
            double low = lows[(int)(lows.Count * 0.97)];
            // (As it leaves his feet and as it comes back to them, from where he stands.)
            double away = System.Math.Min(1, System.Math.Min(degrees, 360 - degrees) / 75);
            double toX = cx + (Width / 2.0 - cx) * away, toY = cy + (GroundRow - low - cy) * away;
            var turned = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    double dx = x - toX, dy = y - toY;
                    int fx = (int)System.Math.Floor(cx + dx * c + dy * n + 0.5), fy = (int)System.Math.Floor(cy - dx * n + dy * c + 0.5);
                    if (fx >= 0 && fy >= 0 && fx < Width && fy < Height && image.IsSet(fx, fy)) turned[x, y] = image[fx, fy];
                }
            return turned;
        }
    }
}

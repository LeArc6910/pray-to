using System;

namespace Game.Client
{
    // How the old demon king moves (Docs/BossMotion.md). He was a king and does not exert himself: the body barely stirs,
    // and what he orders goes out by the wrist. The trunk goes first, the hands after it, the cloak and the fires last;
    // while he waits to strike only the fire at his fingers trembles. A glide begins with his shadow sent ahead by a palm
    // turned to the floor, and ends with the cloak coming on past him. The poses themselves are in OldDemonKingArt.
    static partial class OldDemonKingArt
    {
        // How long each frame of these is shown.
        public const float IdleSeconds = 0.12f, TicSeconds = 0.08f, HaltSeconds = 0.045f, BeckonSeconds = 0.04f, HurtSeconds = 0.045f, StunSeconds = 0.06f, StunSways = 0.16f;
        const int IdleFrames = 20, TicFrames = 20, BeckonFrames = 6;
        // Stunned: going limp, swaying so, and up again.
        public const int StunFall = 12, StunLoop = 10, StunRise = 8;
        // The cloth and the fires come round again in this many frames.
        const int Beat = 10;

        static float Smooth(float v)
        {
            v = Clamp01(v);
            return v * v * (3 - 2 * v);
        }

        // Off at once and slower and slower.
        static float Out(float v) => 1 - (float)Math.Pow(1 - Clamp01(v), 1.7);

        // A little past where it goes, and back.
        static float Settle(float v)
        {
            v = Clamp01(v);
            return v < 0.62f ? 1.08f * Smooth(v / 0.62f) : 1.08f - 0.08f * Smooth((v - 0.62f) / 0.38f);
        }

        // Between two poses, the body, the hands and what hangs on him or burns each as far as it has come.
        static Pose Parts(in Pose a, in Pose b, float body, float hands, float cloth)
        {
            var p = Lerp(a, b, body);
            var h = Lerp(a, b, hands);
            var c = Lerp(a, b, cloth);
            (p.RF, p.RO, p.RU, p.LF, p.LO, p.LU, p.WristR, p.WristL) = (h.RF, h.RO, h.RU, h.LF, h.LO, h.LU, h.WristR, h.WristL);
            (p.Stream, p.Spread, p.FireR, p.FireL, p.Crown, p.Pulse, p.Smoke) = (c.Stream, c.Spread, c.FireR, c.FireL, c.Crown, c.Pulse, c.Smoke);
            // The head and the shoulders with the hands; what trails off him later than the rest of the cloth.
            float end = cloth * cloth * (1.6f - 0.6f * cloth);
            var e = Lerp(a, b, end);
            (p.Nod, p.Tilt) = (h.Nod, h.Tilt);
            (p.Tress, p.Train, p.Swing, p.Hem) = (e.Tress, e.Train, e.Swing, e.Hem);
            return p;
        }

        // Key poses at times 0..1: within each stretch the body is there first, the cloth last.
        static Pose Stepped(float t, params (float At, Pose Pose)[] keys)
        {
            for (int i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].At && i < keys.Length - 1) continue;
                float v = Clamp01((t - keys[i - 1].At) / Math.Max(0.001f, keys[i].At - keys[i - 1].At));
                return Parts(keys[i - 1].Pose, keys[i].Pose, Out(v / 0.8f), Smooth((v - 0.06f) / 0.86f), Smooth((v - 0.16f) / 0.84f));
            }
            return keys[keys.Length - 1].Pose;
        }

        // Carried on the way it was going, by a share of that way.
        static Pose Beyond(Pose p, in Pose from, in Pose to, float share)
        {
            p.Lean += (to.Lean - from.Lean) * share;
            p.Side += (to.Side - from.Side) * share;
            p.Rise += (to.Rise - from.Rise) * share;
            p.Drop += (to.Drop - from.Drop) * share;
            p.Twist += (to.Twist - from.Twist) * share;
            p.RF += (to.RF - from.RF) * share;
            p.RO += (to.RO - from.RO) * share;
            p.RU += (to.RU - from.RU) * share;
            p.LF += (to.LF - from.LF) * share;
            p.LO += (to.LO - from.LO) * share;
            p.LU += (to.LU - from.LU) * share;
            p.Stream += (to.Stream - from.Stream) * share;
            p.Nod += (to.Nod - from.Nod) * share;
            p.Tilt += (to.Tilt - from.Tilt) * share;
            return p;
        }

        // A sign: through its keys, then held at the last of them, drawn a little further all the while. The body is quite
        // still there; the fires tremble at the fingers.
        static Pose Wind(DemonKingPose pose, int frame, params (float At, Pose Pose)[] keys)
        {
            float t = (frame + 1) / (float)FramesOf(pose);
            var (at, aim) = keys[keys.Length - 1];
            if (t <= at) return Stepped(t, keys);
            float held = (t - at) / (1 - at), tremble = (frame & 1) == 0 ? 1 : -1;
            var p = Beyond(aim, keys[keys.Length - 2].Pose, aim, 0.05f * held);
            if (aim.FireR > 0.1f) p.FireR += 0.14f * tremble;
            if (aim.FireL > 0.1f) p.FireL -= 0.14f * tremble;
            p.WristR += 7 * tremble;
            p.WristL -= 7 * tremble;
            return p;
        }

        // Breath: in over the first part, out over the rest; what hangs from the chest comes after it.
        static float Breath(float at)
        {
            at -= (float)Math.Floor(at);
            return at < 0.44f ? Smooth(at / 0.44f) : 1 - Smooth((at - 0.44f) / 0.5f);
        }

        static Pose Breathing(int frame)
        {
            float at = frame / (float)IdleFrames, chest = Breath(at), hands = Breath(at - 0.08f), head = Breath(at - 0.05f), round = at * 4 * (float)Math.PI;
            var p = Rest;
            // The end of the breath before is still in the hands as the next begins, so the first frame is as he rests.
            p.Rise += 1.7f * chest;
            p.Lean -= 0.5f * chest;
            p.RU += 0.9f * hands;
            p.LU += 0.9f * hands;
            p.RO += 0.5f * hands;
            p.LO += 0.5f * hands;
            p.WristR += 16 * hands;
            p.WristL += 16 * hands;
            p.Bow -= 0.6f * head;
            p.Spread += 0.12f * chest;
            p.Stream += 0.5f * (float)Math.Sin(round);
            p.FireR += 0.16f * hands;
            p.FireL += 0.16f * hands;
            return p;
        }

        // The habit: the fire looked at in his own palm, shut out in his fist, and let burn again. The hand stays under his
        // breast: lifted to the face it would be the beginning of a sign.
        static readonly Pose TicHeld = P(0.5f, rise: 1.4f, twist: 5, right: (10, 3, -7.5f), bow: 3, fireR: 1.05f, fireL: 0.6f, crown: 0.6f, eye: 0.3f, wristR: 64, nod: 9);
        static readonly Pose TicShut = P(0, rise: 1.2f, twist: 5, right: (9, 3, -9), bow: 2, fireR: 0, fireL: 0.5f, crown: 0.5f, eye: 0, smoke: 0.15f, wristR: 8, nod: 7);
        static readonly Pose TicLit = P(-0.5f, rise: 1.6f, twist: 2, right: (10, 4, -7.5f), bow: 0.2f, fireR: 1.2f, crown: 0.9f, eye: 0.5f, wristR: 55);

        static Pose Tic(int frame) => Stepped((frame + 1) / (float)TicFrames, (0, Rest), (0.32f, TicHeld), (0.44f, TicHeld), (0.52f, TicShut), (0.64f, TicShut), (0.74f, TicLit), (1, Rest));

        // Still at once, thrown back a little against the way he came, and the crown sinks as he takes his weight. The cloak
        // folds from the waist down and its gold end drags on along the floor; the hair strikes his back; the hem is pushed
        // on ahead of him, and lies down.
        static readonly Pose[] Halting =
        {
            P(2.4f, rise: 1.7f, right: (4, 7.4f, -11), left: (4, 7.4f, -11), stream: 7.4f, spread: 0.3f, bow: 1, crown: 0.9f, nod: 8, tress: 3, train: 4),
            P(-0.8f, rise: 1.2f, right: (6, 7.2f, -10.8f), left: (6, 7.2f, -10.8f), stream: 5.2f, spread: 0.3f, bow: 1.5f, nod: 12, tress: 4, train: 6, hem: 0.05f),
            P(-1.9f, rise: 0.7f, right: (7.5f, 7, -10.8f), left: (7.5f, 7, -10.8f), stream: 3, spread: 0.32f, bow: 1.5f, wristR: 14, wristL: 14, nod: 11, tress: 3, train: 7, hem: 0.12f),
            P(-1.6f, rise: 0.4f, right: (7.6f, 6.9f, -11), left: (7.6f, 6.9f, -11), stream: 1, spread: 0.33f, bow: 1.1f, wristR: 12, wristL: 12, nod: 7, tress: 0.5f, train: 6.8f, hem: 0.18f),
            P(-1, rise: 0.4f, right: (7.2f, 6.7f, -11.2f), left: (7.2f, 6.7f, -11.2f), stream: -0.8f, spread: 0.3f, bow: 0.6f, wristR: 8, wristL: 8, nod: 3, tress: -1.6f, train: 5.6f, hem: 0.22f),
            P(-0.3f, rise: 0.6f, right: (6.8f, 6.6f, -11.2f), left: (6.8f, 6.6f, -11.2f), stream: -2, spread: 0.24f, bow: 0.3f, nod: 0, tress: -2.2f, train: 3.6f, hem: 0.22f),
            P(0.2f, rise: 0.8f, right: (6.5f, 6.5f, -11.1f), left: (6.5f, 6.5f, -11.1f), stream: -2.2f, spread: 0.18f, nod: -1, tress: -1.2f, train: 1.2f, hem: 0.18f),
            P(0.2f, rise: 0.9f, right: (6.3f, 6.5f, -11), left: (6.3f, 6.5f, -11), stream: -1.7f, spread: 0.12f, tress: 0.4f, train: -0.6f, hem: 0.12f),
            P(0.1f, rise: 0.95f, stream: -1, spread: 0.06f, tress: 0.6f, train: -0.8f, hem: 0.06f),
            P(0, rise: 1, stream: -0.4f, spread: 0.02f, tress: 0.2f, train: -0.3f),
        };

        // ---- Stunned. Nothing in it may be taken for a sign: the hands hang open below his waist, no fire on him, the
        // crown over on one side. ----

        static readonly Pose StunStruck = P(-4, rise: 0.8f, twist: 10, right: (1, 10, -9), left: (3, 10, -9), stream: -1, spread: 0.4f, bow: -1, fireR: 0.3f, fireL: 0.3f, crown: 0.4f, eye: -0.5f, smoke: 0.3f, nod: -15, tilt: -4);
        static readonly Pose StunSunk = P(5, 1.5f, drop: 7, twist: -4, right: (4.5f, 6, -15), left: (4, 5.5f, -15), stream: -1, spread: 0.35f, bow: 4.5f, fireR: 0, fireL: 0, crown: 0, eye: -1, smoke: 0.25f, wristR: -55, wristL: -55,
            nod: 31, tilt: 8, tress: -1, hem: 0.6f, slump: 2.5f);
        static readonly Pose StunHangs = P(4, 1.3f, drop: 5.4f, twist: -4, right: (3.6f, 5.5f, -17), left: (3, 5, -17), stream: -0.6f, spread: 0.25f, bow: 4, fireR: 0, fireL: 0, crown: 0, eye: -1, smoke: 0.2f, wristR: -65, wristL: -65,
            nod: 23, tilt: 9, tress: -1.5f, hem: 0.4f, slump: 2.5f);
        // The head first; then the hands clear of him; the fires when they are there.
        static readonly Pose StunWakes = P(1, 0.6f, drop: 3, right: (4, 7, -16), left: (4, 7, -16), spread: 0.15f, bow: 0.5f, fireR: 0, fireL: 0, crown: 0.15f, eye: 0, wristR: -45, wristL: -45, nod: -5, tilt: 3, tress: 1.5f, hem: 0.2f, slump: 1);
        static readonly Pose StunStands = P(-0.6f, rise: 1, right: (7, 9, -12), left: (7, 9, -12), spread: 0.15f, fireR: 0.1f, fireL: 0.1f, crown: 0.4f, eye: 0.3f, wristR: 10, wristL: 10, nod: -2);

        static Pose Dazed(int f)
        {
            // He goes limp: the gown gives under him first, then the crown bows once more past where it stays.
            if (f < StunFall) return Stepped((f + 1) / (float)StunFall, (0, StunStruck), (0.2f, StunStruck), (0.66f, StunSunk), (1, StunHangs));
            f -= StunFall;
            if (f < StunLoop)
            {
                float round = f / (float)StunLoop * 2 * (float)Math.PI, s = (float)Math.Sin(round), c = (float)Math.Cos(round);
                var set = StunHangs;
                set.Drop += 0.9f * s;
                set.Lean += 0.9f * (float)Math.Sin(round - 0.5f);
                set.Side += 0.5f * c - 0.5f;
                set.Tilt += 6 * c - 6;
                set.Nod += 6 * s;
                set.Bow += 0.4f * s;
                set.RF += 0.9f * (float)Math.Sin(round - 1);
                set.LF += 0.9f * (float)Math.Sin(round - 1.4f);
                set.Tress += 1.2f * (float)Math.Sin(round - 1.2f);
                set.Swing += 1.2f * (float)Math.Sin(round + 0.4f);
                return set;
            }
            return Stepped((f - StunLoop + 1) / (float)StunRise, (0, StunHangs), (0.45f, StunWakes), (0.8f, StunStands), (1, Rest));
        }

        // ---- Turning to another side. The picture of the new side comes at once (the head is round), and the shoulders,
        // then the cloak and the hair, come round after it. ----

        public const int TurnSteps = 7;
        public const float TurnStepSeconds = 0.05f;
        static readonly float[] TurnShoulders = { 34, 24, 13, 4, -3, -3, -1 }, TurnCloth = { 7, 8, 6.5f, 4.2f, 2, 0.4f, -0.8f };

        // right: he turned to his right. on: he is not there yet, and his eyes are already on the next side.
        public static PixelImage DrawTurn(BossView view, DemonKingPose pose, int frame, bool right, bool on, int step)
        {
            var p = PoseOf(pose, frame);
            int way = right ? 1 : -1, at = Math.Max(0, Math.Min(TurnSteps - 1, step));
            p.Twist -= way * TurnShoulders[at];
            p.Swing -= way * TurnCloth[at];
            p.Hem += 0.02f * TurnCloth[at];
            p.Tilt += way * 0.12f * TurnShoulders[at];
            if (on) p.Turn = way;
            return Render(view, p, frame, frame, false);
        }

        static readonly Pose Beckoning = P(-2.6f, rise: 1, drop: 1.8f, twist: -10, right: (4, 7, -11.5f), left: (12, 3.5f, -12), stream: -1.8f, spread: -0.05f, bow: 1.4f, fireR: 0.5f, fireL: 1.2f, crown: 0.9f, eye: 0.35f, wristL: -45);

        // ---- The frames between two poses that do not follow on. ----

        public static bool WindsUp(DemonKingPose pose) => pose is DemonKingPose.FireAim or DemonKingPose.GestureAim or DemonKingPose.SpearAim or DemonKingPose.SpiralAim or DemonKingPose.ShadeAim
            or DemonKingPose.CrownRaise or DemonKingPose.LouAim or DemonKingPose.StepsAim or DemonKingPose.DawnRaise;

        public static bool Follows(DemonKingPose from, DemonKingPose to) =>
            from == to || WindsUp(from) && StrikeFrame(to) >= 0 && WindUpOf(to) == from || from == DemonKingPose.Glide && to == DemonKingPose.Halt || from == DemonKingPose.Asleep && to == DemonKingPose.Enter;

        // How many frames the way takes: by how far his hands, his head and his cloak have to go.
        public static int JointsBetween(DemonKingPose from, int fromFrame, DemonKingPose to, int toFrame)
        {
            Pose a = PoseOf(from, fromFrame), b = PoseOf(to, toFrame);
            Rig one = RigOf(a), other = RigOf(b);
            float far = Math.Max(Math.Max((other.HandR - one.HandR).Length, (other.HandL - one.HandL).Length), (other.Head - one.Head).Length);
            far = Math.Max(far, Math.Max(Math.Abs(b.Stream - a.Stream) * 1.4f, Math.Abs(b.Spread - a.Spread) * 9));
            far = Math.Max(far, Math.Abs(b.Size - a.Size) * 40);
            if (far < 1) return 0;
            int most = to is DemonKingPose.Idle or DemonKingPose.Glide ? 6 : WindsUp(to) || to == DemonKingPose.Fall ? 5 : 4;
            return Math.Max(2, Math.Min(most, (int)Math.Ceiling(far / 2.2f)));
        }

        public static PixelImage DrawJoint(BossView view, DemonKingPose from, int fromFrame, DemonKingPose to, int toFrame, int step, int of)
        {
            float u = step / (of + 1f);
            var p = Parts(PoseOf(from, fromFrame), PoseOf(to, toFrame), Smooth(u * 1.12f), Smooth(u), Smooth(u * 0.96f));
            p.Shake = 0;
            // The cloth goes on from where it was, the shorter way round.
            float beat = fromFrame % Beat, by = toFrame % Beat - beat;
            if (by > Beat / 2) by -= Beat;
            if (by < -Beat / 2) by += Beat;
            return Render(view, p, beat + by * u, toFrame, false);
        }
    }
}

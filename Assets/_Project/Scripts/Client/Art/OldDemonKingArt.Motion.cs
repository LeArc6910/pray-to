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
        public const float IdleSeconds = 0.12f, TicSeconds = 0.08f, HaltSeconds = 0.045f, BeckonSeconds = 0.04f, HurtSeconds = 0.04f;
        const int IdleFrames = 20, TicFrames = 20, BeckonFrames = 6;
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

        // The habit: the fire looked at in his own palm, shut out in his fist, and let burn again.
        static readonly Pose TicHeld = P(0.5f, rise: 1.4f, twist: 5, right: (10, 1.5f, -1), bow: 1.8f, fireR: 1.25f, fireL: 0.6f, crown: 0.6f, eye: 0.3f, wristR: 70);
        static readonly Pose TicShut = P(0, rise: 1.2f, twist: 5, right: (9, 2, -2.5f), bow: 1.2f, fireR: 0, fireL: 0.5f, crown: 0.5f, eye: 0, smoke: 0.15f, wristR: 8);
        static readonly Pose TicLit = P(-0.5f, rise: 1.6f, twist: 2, right: (10, 4, -1), bow: -0.4f, fireR: 1.5f, crown: 0.9f, eye: 0.5f, wristR: 60);

        static Pose Tic(int frame) => Stepped((frame + 1) / (float)TicFrames, (0, Rest), (0.32f, TicHeld), (0.44f, TicHeld), (0.52f, TicShut), (0.64f, TicShut), (0.74f, TicLit), (1, Rest));

        // Still at once, thrown back a little against the way he came; the cloak and the gown come on past him.
        static readonly Pose[] Halting =
        {
            P(2.2f, rise: 1.9f, right: (4, 7.4f, -11), left: (4, 7.4f, -11), stream: 9, spread: 0.3f, bow: 0.8f, crown: 0.9f),
            P(-1.2f, rise: 1.5f, right: (6, 7.2f, -10.6f), left: (6, 7.2f, -10.6f), stream: 5.5f, spread: 0.3f, bow: 1.1f),
            P(-1.9f, rise: 1.1f, right: (7.5f, 7, -10.4f), left: (7.5f, 7, -10.4f), stream: 0.5f, spread: 0.35f, bow: 0.8f, wristR: 14, wristL: 14),
            P(-1, rise: 0.8f, right: (7.4f, 6.8f, -10.6f), left: (7.4f, 6.8f, -10.6f), stream: -3.2f, spread: 0.3f, bow: 0.3f, wristR: 10, wristL: 10),
            P(0.2f, rise: 0.8f, right: (6.6f, 6.6f, -11), left: (6.6f, 6.6f, -11), stream: -2.2f, spread: 0.15f),
            P(0.2f, rise: 0.95f, stream: -0.8f, spread: 0.05f),
        };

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

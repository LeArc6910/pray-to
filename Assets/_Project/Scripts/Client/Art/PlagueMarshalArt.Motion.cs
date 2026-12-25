using System;

namespace Game.Client
{
    // How the plague marshal goes from one pose to the next (Docs/BossMotion.md): the weight of the armour goes first,
    // the arms after it, the spear, the cape and the beak last, for what moves them is only rats. It comes apart into
    // them and is built again from the floor up: rats up one another, the greaves round them, the helm last.
    static partial class PlagueMarshalArt
    {
        // A round of its walk, both feet, in tiles, and how far ahead of it (and behind) a foot is set down, in pixels.
        public const float WalkTiles = 2.25f;
        const float WalkReach = 9;

        static float Smooth(float u) => u * u * (3 - 2 * u);

        enum Goes : byte
        {
            Body,
            Right,
            Left,
            Arm,
            Edge,
            // What must not go past where it ends.
            Whole,
        }

        static Goes GoesOf(J j) => j switch
        {
            J.Lean or J.Side or J.Rise or J.Drop or J.Twist or J.Knee => Goes.Body,
            J.RightF or J.RightR or J.RightU => Goes.Right,
            J.LeftF or J.LeftR or J.LeftU => Goes.Left,
            J.HandF or J.HandR or J.HandU or J.FreeF or J.FreeR or J.FreeU or J.Bow or J.Look => Goes.Arm,
            J.BladeF or J.BladeR or J.BladeU or J.Cape => Goes.Edge,
            _ => Goes.Whole,
        };

        // From one pose to another, each of its parts a share of its own of the way there. A foot that has far to go is
        // lifted for it; a spear that has to turn right over goes round by the front.
        static Pose Stepped(Pose a, Pose b, float body, float right, float left, float arm, float edge, float lift = 3.2f)
        {
            var p = new Pose();
            for (int i = 0; i < p.At.Length; i++)
            {
                float u = GoesOf((J)i) switch { Goes.Body => body, Goes.Right => right, Goes.Left => left, Goes.Arm => arm, Goes.Edge => edge, _ => Clamp01(arm) };
                p.At[i] = a.At[i] + (b.At[i] - a.At[i]) * u;
            }
            float Lifted(J f, J r, float u)
            {
                float far = Math.Abs(b[f] - a[f]) + Math.Abs(b[r] - a[r]);
                return far < 3 ? 0 : Math.Min(lift, far * 0.3f) * Sin(Clamp01(u) * 3.1416f);
            }
            p[J.RightU] += Lifted(J.RightF, J.RightR, right);
            p[J.LeftU] += Lifted(J.LeftF, J.LeftR, left);
            var (from, to) = (BladeOf(a), BladeOf(b));
            if (from.F * to.F + from.R * to.R + from.U * to.U < 0.2f) p[J.BladeF] += 0.8f * Sin(Clamp01(edge) * 3.1416f);
            return p;
        }

        static V3 BladeOf(Pose p) => new V3(p[J.BladeF], p[J.BladeR], p[J.BladeU]).One;

        // The lunge of a blow: the body first, the arms flung after it, the spear last of all.
        static Pose Flung(Pose a, Pose b, float u) => Stepped(a, b, Smooth(Math.Min(1, u * 1.2f)), Smooth(Math.Min(1, u * 1.2f)), Smooth(Math.Min(1, u * 1.2f)), u * u, u * u * u, 1);

        // Drawn back to a pose with time to spare: past it a little, and back; one foot and then the other.
        static Pose Settled(Pose a, Pose b, float u)
        {
            float Past(float v) => v <= 0 ? 0 : v >= 1 ? 1 : v < 0.62f ? 1.08f * Smooth(v / 0.62f) : 1.08f - 0.08f * Smooth((v - 0.62f) / 0.38f);
            return Stepped(a, b, Past(u * 1.2f), Smooth(Clamp01(u / 0.55f)), Smooth(Clamp01((u - 0.38f) / 0.55f)), Past(Clamp01((u - 0.06f) / 0.9f)), Past(Clamp01((u - 0.14f) / 0.86f)));
        }

        // A wind-up: the weight goes back at once, the hands draw the spear after it, the cape and the point come to rest
        // last; the last of it is held as far back as it goes, the plates trembling on the rats and drawn a little further.
        static Pose Wound(Pose aim, int frame)
        {
            int rises = AimFrames - AimHeld;
            if (frame >= rises)
            {
                int held = frame - rises + 1;
                var p = Lerp(Rest, aim, 1 + 0.018f * held);
                for (int i = 0; i < p.At.Length; i++) if (GoesOf((J)i) == Goes.Whole) p.At[i] = aim.At[i];
                p[J.Shake] = Math.Max(0.5f, aim[J.Shake]);
                p[J.HandU] += (held & 1) == 0 ? 0.4f : -0.4f;
                p[J.Bow] += (held & 1) == 0 ? 0.5f : -0.5f;
                return p;
            }
            float t = (frame + 1) / (float)rises;
            float Out(float from, float to)
            {
                float v = 1 - Clamp01((t - from) / (to - from));
                return 1 - (float)Math.Pow(v, 1.5);
            }
            var wound = Stepped(Rest, aim, Out(0, 0.88f), Smooth(Clamp01(t / 0.45f)), Smooth(Clamp01((t - 0.22f) / 0.5f)), Smooth(Clamp01((t - 0.08f) / 0.84f)), Smooth(Clamp01((t - 0.18f) / 0.82f)));
            wound[J.Shake] = 0;
            return wound;
        }

        // The rats settle and push it up again: the chest first, the arms after it, the helm and the cape last.
        static Pose Breath(float round)
        {
            float At(float late) => Sin(round - late);
            return P(2 + Cos(round) * 0.6f, drop: 2.6f - At(0) * 1.4f, twist: 6 + Cos(round) * 2, hand: (13, -14, -9 + At(0.7f) * 0.9f), free: (1, 5 + At(2) * 0.6f, -25 + At(0.9f) * 0.7f), cape: 1 + At(1.4f) * 1.2f, bow: 0.5f + At(1.1f) * 0.9f, writhe: 1.3f);
        }

        // The rat on its shoulders: the frames it runs from one to the other, and the helm after it. It snaps, late.
        const int TicRuns = 2, TicGone = 9;

        static Pose Chased(int frame)
        {
            float[] looks = { -10, -26, -34, -34, -22, -4, 16, 34, 42, 44, 42, 40, 24, 8 };
            float jaw = frame == 8 || frame == 10 ? 1.1f : frame == 7 || frame == 9 ? 0.45f : 0;
            float runs = Clamp01((frame - TicRuns) / (float)(TicGone - TicRuns)), on = frame >= TicRuns && frame < TicGone ? 1 : 0;
            return P(2.4f, side: (runs - 0.5f) * 2 * on, drop: 2.6f + 0.6f * on, twist: 6 + looks[frame] * 0.1f, bow: jaw > 1 ? 2.5f : 0.8f, jaw: jaw, look: looks[frame], writhe: 1.3f);
        }

        // Where the rat is: up out of one armpit, behind the cowl and down into the other.
        static void Climber(PixelImage image, Sheet s, Frame b, int frame)
        {
            if (frame < TicRuns || frame >= TicGone) return;
            float u = (frame - TicRuns + 0.5f) / (TicGone - TicRuns), side = u * 2 - 1, over = 1 - side * side;
            var at = b.Chest + new V3(-1 - 5 * over, side * 16, 5 + 5 * over - (Math.Abs(side) > 0.8f ? 4 : 0));
            var (x, y, z) = s.At(at);
            var rat = SmallRat(frame, s.XOf(new V3(0, 1, 0)) < 0);
            for (int ry = 0; ry < rat.Height; ry++)
                for (int rx = 0; rx < rat.Width; rx++)
                {
                    if (!rat.IsSet(rx, ry)) continue;
                    int px = (int)x - rat.Width / 2 + rx, py = (int)y - rat.Height + ry;
                    if (!image.Inside(px, py)) continue;
                    byte part = s.Part[py * Width + px];
                    if ((part == HeadPart || part == BeakPart || part == EyePart || part == CowlPart) && s.Near[py * Width + px] > z) continue;
                    image[px, py] = rat[rx, ry];
                }
        }

        static Pose Flinched(int frame)
        {
            float back = frame == 0 ? 1 : frame == 1 ? 0.8f : frame == 2 ? 0.25f : -0.15f;
            return P(2 - 2.2f * back, drop: 2.6f + 0.8f * back, twist: 6 + 4 * back, bow: 0.5f - 1.6f * back, jaw: 0.5f * Math.Max(0, back), hand: (13 - back, -14, -9 - 0.8f * back), cape: 1 + 2 * back, writhe: 1.3f + back);
        }

        // Built again from the floor up: first the rats come together on the spot, then they climb and it with them.
        static Pose Stacked(float u, Pose goal)
        {
            float up = Smooth(Clamp01((u - 0.3f) / 0.7f));
            var p = Stepped(Collapsed, goal, up, up, up, Smooth(Clamp01((u - 0.45f) / 0.55f)), Smooth(Clamp01((u - 0.5f) / 0.5f)), 0);
            p[J.Apart] = u >= 0.98f ? 0 : 1 - Clamp01((u - 0.12f) / 0.8f);
            p[J.Gone] = 1 - Clamp01(u / 0.26f);
            p[J.Writhe] = goal[J.Writhe] + (5 - goal[J.Writhe]) * (1 - up);
            p[J.Shake] = goal[J.Shake];
            p[J.Trail] = 0;
            return p;
        }

        static bool Stacks(MarshalPose pose) => pose is MarshalPose.Build or MarshalPose.Rise or MarshalPose.Gather or MarshalPose.Enter;

        // How much of it still lies there when each part has come to its place: the greaves first, the helm last.
        static float StackOf(byte part) => part switch
        {
            LegFar => 0.42f,
            LegNear => 0.4f,
            BodyPart => 0.3f,
            CapePart => 0.2f,
            ArmRight => 0.16f,
            ArmLeft => 0.14f,
            PadRight => 0.12f,
            PadLeft => 0.1f,
            CowlPart => 0.06f,
            SpearPart or FlagPart => 0.04f,
            _ => 0,
        };

        // What the plates close round: rats up one another in the shape of it, higher than the plates have come.
        static void Climbs(PixelImage image, Sheet s, float apart, int frame)
        {
            float high = Clamp01((1 - apart) * 1.35f) * (BodyHeight + 4);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    byte part = s.Part[y * Width + x];
                    if (part == 0 || part == SpearPart || part == FlagPart || part == BeakPart || part == EyePart) continue;
                    float n = PixelNoise.Value(x / 3, y / 3 + frame, 87);
                    if (GroundRow - y > high - n * 9) continue;
                    if (part == CapePart && n > 0.45f) continue;
                    image[x, y] = FurAt(x * 0.45f, y * 0.5f + frame, 0.36f + 0.3f * PixelNoise.Value(x / 2, y / 2, 88), 89 + frame);
                }
        }

        // What lies there turning to rats: fur along the edge of what is gone.
        static void Eaten(PixelImage image, float gone, int frame)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (!image.IsSet(x, y)) continue;
                    // From the ends of the heap in.
                    float n = PixelNoise.Value(x / 3, y / 2, 97) * 0.7f + 0.3f * (1 - Clamp01(Math.Abs(x - Width / 2) / 46f));
                    if (n < gone) image[x, y] = new Rgba(0, 0, 0, 0);
                    else if (n < gone + 0.16f) image[x, y] = FurAt(x * 0.5f, y * 0.5f, 0.42f, 98 + frame);
                }
        }

        // How far round the ripple of its cape and the wave of the rats in it are. What goes round comes round exactly.
        static float BeatOf(MarshalPose pose, int frame) => pose switch
        {
            MarshalPose.Idle => frame * 6.2832f / FramesOf(pose),
            MarshalPose.Stun or MarshalPose.Herd => frame * 0.7854f,
            MarshalPose.Charge => frame * 1.5708f,
            MarshalPose.Walk => frame * 12.5664f / FramesOf(pose),
            MarshalPose.Roar => frame * 1.5708f,
            // Held, it hardly moves; a blow throws it.
            MarshalPose.Tic => frame * 6.2832f / FramesOf(pose),
            _ when AimOf(pose) != null => frame * 0.45f,
            _ => frame * 0.6f,
        };

        // How far apart two frames are, in frames between them.
        public static int JointsBetween(MarshalPose from, int fromFrame, MarshalPose to, int toFrame)
        {
            var (a, b) = (PoseOf(from, fromFrame), PoseOf(to, toFrame));
            float most = 0;
            void Far(J j, float scale) => most = Math.Max(most, Math.Abs(a[j] - b[j]) * scale);
            for (int i = 0; i < (int)J.BladeF; i++) Far((J)i, i <= (int)J.Drop ? 1 : (J)i == J.Twist ? 0.25f : i <= (int)J.LeftU ? 0.6f : 0.8f);
            most = Math.Max(most, (BladeOf(a) - BladeOf(b)).Length * 14);
            Far(J.Hold, 12);
            Far(J.Bow, 1);
            Far(J.Cape, 0.6f);
            Far(J.Look, 0.16f);
            Far(J.Apart, 30);
            Far(J.Flag, 10);
            float free = 1 - Clamp01(Math.Max(a[J.Hold], b[J.Hold]) * 1.6f);
            Far(J.FreeF, free * 0.7f);
            Far(J.FreeU, free * 0.7f);
            // Nothing hurries it back to rest.
            return Math.Min(to is MarshalPose.Idle or MarshalPose.Walk ? 6 : AimOf(to) != null ? 5 : 4, (int)(most / 2.2f));
        }

        // One of the frames between two poses.
        public static PixelImage DrawJoint(BossView view, MarshalPose from, int fromFrame, MarshalPose to, int toFrame, int step, int joints, int phase)
        {
            float u = step / (float)(joints + 1);
            var (a, b) = (PoseOf(from, fromFrame), PoseOf(to, toFrame));
            bool slow = joints > 3;
            var p = Stepped(a, b, Smooth(Math.Min(1, u * 1.15f)), Smooth(slow ? Clamp01(u / 0.6f) : u), Smooth(slow ? Clamp01((u - 0.35f) / 0.6f) : u), Smooth(u), u * u * (2 - u));
            p[J.Trail] = 0;
            float beat = BeatOf(from, fromFrame), by = (BeatOf(to, toFrame) - beat) % 6.2832f;
            if (by > 3.1416f) by -= 6.2832f;
            if (by < -3.1416f) by += 6.2832f;
            float walks = (from == MarshalPose.Walk ? 1 - u : 0) + (to == MarshalPose.Walk ? u : 0);
            return Paint(view, p, beat + by * u, to == MarshalPose.Tic ? MarshalPose.Idle : to, toFrame, phase, walks, out _);
        }

        // Which frames follow on by themselves, so nothing is drawn between.
        public static bool Follows(MarshalPose from, MarshalPose to) =>
            from == to || AimOf(from) != null && BlowOf(to) != null && !(to is MarshalPose.Order or MarshalPose.Drive) || from == MarshalPose.Build && to == MarshalPose.Gather || from == MarshalPose.Broken && to == MarshalPose.Stun
            || from == MarshalPose.Asleep && to == MarshalPose.Enter || to is MarshalPose.Build or MarshalPose.Rise;

        public static bool WindsUp(MarshalPose pose) => AimOf(pose) != null;

        // Whether its blow is over by this frame and it only comes back to rest.
        public static bool Rests(MarshalPose blow, int frame) => BlowOf(blow) is var (_, stages) && stages[Math.Min(stages.Length - 1, frame)] == Stage.Recover && frame > 0 && stages[frame - 1] == Stage.Recover;
    }
}

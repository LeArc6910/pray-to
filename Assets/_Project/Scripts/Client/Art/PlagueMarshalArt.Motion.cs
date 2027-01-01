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
            J.HandF or J.HandR or J.HandU or J.FreeF or J.FreeR or J.FreeU or J.Bow or J.Look or J.Hold or J.Above or J.Elbow or J.Sag or J.Fold => Goes.Arm,
            J.BladeF or J.BladeR or J.BladeU or J.Cape or J.Heel or J.Wrap => Goes.Edge,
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
            // The hand on the spear comes to rest well after the shoulders; the boots and the butt of the shaft stay where they are.
            return P(2 + Cos(round) * 0.6f, drop: 2.6f - At(0) * 1.4f, twist: 6 + Cos(round) * 2, hand: (13, -14, -9 - At(0) * 0.5f + At(1.3f) * 1.3f), free: (1, 6 + At(2) * 0.6f, -25 + At(0.9f) * 0.7f), cape: 1 + At(1.6f) * 1.5f, bow: 0.5f + At(1.1f) * 0.9f, writhe: 1.3f, elbow: 1 + At(0.4f) * 0.15f, sag: -At(0.5f) * 0.5f);
        }

        // The rat on its shoulders: the frames it runs from one to the other, and the helm after it. It snaps, late.
        const int TicRuns = 2, TicGone = 9;

        static Pose Chased(int frame)
        {
            float[] looks = { -10, -26, -34, -34, -22, -4, 16, 34, 42, 44, 42, 40, 24, 8 };
            float jaw = frame == 8 || frame == 10 ? 1.1f : frame == 7 || frame == 9 ? 0.45f : 0;
            float runs = Clamp01((frame - TicRuns) / (float)(TicGone - TicRuns)), on = frame >= TicRuns && frame < TicGone ? 1 : 0;
            // The back bends before the neck does, and is straight again before the beak comes up.
            float[] leans = { 2.4f, 2.4f, 2.4f, 2.6f, 3.2f, 4.4f, 5.8f, 6.6f, 6.8f, 6.4f, 5.6f, 4.2f, 3, 2.4f };
            float[] bows = { 0.8f, 0.8f, 0.8f, 0.8f, 0.8f, 1, 1.4f, 2, 3, 2.6f, 3, 2.7f, 2, 1.2f };
            return P(leans[frame], side: (runs - 0.5f) * 2 * on, drop: 2.6f + 0.6f * on, twist: 6 + looks[frame] * 0.1f, hand: (13 - (leans[frame] - 2.4f) * 0.7f, -14, -9), free: (1, 6, -25), bow: bows[frame], jaw: jaw, look: looks[frame], writhe: 1.3f, elbow: 1);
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

        const int FlinchFrames = 10;

        // Struck: the shoulder driven in and the other hand clapped to the shaft; the boots stay. The heavy helm swings
        // once, late; the elbows are still bent when the rest of it is over, and only then let go.
        static Pose Flinched(int frame)
        {
            float[] hit = { 0.8f, 1, 0.9f, 0.7f, 0.5f, 0.32f, 0.2f, 0.1f, 0.03f, 0 };
            float[] arms = { 0.7f, 1, 1, 1, 0.95f, 0.88f, 0.75f, 0.5f, 0.24f, 0.06f };
            float[] nods = { -1.5f, -2.6f, -1, 2.4f, 4.6f, 3.6f, 1.4f, 0, -0.4f, 0 };
            float h = hit[frame], a = arms[frame];
            return P(2 - 5 * h, side: -2.5f * h, drop: 2.6f + 4 * h, twist: 6 - 26 * h, hand: (13 - 6 * a, -14 + 5 * a, -9 + 3 * a), hold: 0.63f * a, free: (1, 6, -25), bow: 0.5f + nods[frame] * 1.3f, jaw: 0.7f * h, cape: 1 + 4 * h, writhe: 1.3f + h, elbow: 1 + 0.9f * a, sag: 2.2f * h, fold: 1.3f * h);
        }

        // Going down on one knee: the legs and hips so far, the rest of it so far behind them.
        static Pose Buckled(float legs, float rest) => Stepped(RoarTop, Kneeling, legs, legs, legs, rest, rest * rest, 1);

        // Turning where it stands. cross: how far the hand with the spear has come over before its chest (0 to 1: between two
        // views that show it on different sides); wound: how far the cape is still behind the turn (-1 to 1).
        static Pose Turning(MarshalPose pose, int frame, float cross, float wound)
        {
            var p = With(PoseOf(pose, frame), (J.Wrap, wound * 38));
            p[J.HandR] += (1 - p[J.HandR]) * cross;
            p[J.HandF] += 2 * cross;
            p[J.HandU] += 2.5f * cross;
            // The point comes after the hand.
            p[J.BladeR] += 0.34f * cross;
            p[J.Elbow] += 0.5f * cross;
            if (pose != MarshalPose.Walk)
            {
                // Round on the toe of one boot, the other lifted after it.
                float steps = Math.Max(cross, Math.Abs(wound) * 0.7f);
                p[J.RightU] += 3.2f * steps;
                p[J.RightF] += 3 * steps;
                p[J.RightR] -= 2 * steps;
                p[J.Heel] = Math.Max(p[J.Heel], steps);
            }
            return p;
        }

        // In steps few enough to keep: cross in thirds, wound in halves.
        public static PixelImage DrawTurn(BossView view, MarshalPose pose, int frame, int thirds, int halves, int phase)
        {
            var p = Turning(pose, frame, thirds / 3f, halves / 2f);
            Levels(p, view, 1);
            return Paint(view, p, BeatOf(pose, frame), pose, frame, phase, pose == MarshalPose.Walk ? 1 : 0, out _);
        }

        // From the front the hand on the spear would hang lower than from any other side.
        static bool Easy(MarshalPose pose) => pose is MarshalPose.Idle or MarshalPose.Tic or MarshalPose.Flinch or MarshalPose.Walk;

        static void Levels(Pose p, BossView view, float share)
        {
            if (view == BossView.Front) p[J.HandU] += 4 * share;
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
        static float StackOf(byte part, bool enters) => part switch
        {
            // Coming in, it is out of the heap on its elbows first, and the helm after them.
            ArmLeft or ArmRight when enters => 0.4f,
            PadLeft or PadRight when enters => 0.34f,
            SpearPart when enters => 0.3f,
            CowlPart when enters => 0.12f,
            HeadPart or BeakPart or EyePart when enters => 0.08f,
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
            // Even before the first of them climb, what lies there is bedded in them.
            float high = Math.Max(13, Clamp01((1 - apart) * 1.35f) * (BodyHeight + 4));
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
            Far(J.Above, 0.3f);
            float free = 1 - Clamp01(Math.Max(a[J.Hold], b[J.Hold]) * 1.6f);
            Far(J.FreeF, free * 0.7f);
            Far(J.FreeU, free * 0.7f);
            // The last step of a walk is stood on, the cape and the spear coming after; up off the knee it takes its time.
            if (to == MarshalPose.Idle && from is MarshalPose.Walk or MarshalPose.Stun) return 9;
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
            if (from == MarshalPose.Walk && to == MarshalPose.Idle)
            {
                // The foot set down last stays where it is until all else has come to it.
                float stands = Smooth(Clamp01((u - 0.62f) / 0.38f)), comes = Smooth(Clamp01(u / 0.5f));
                bool left = a[J.LeftF] > a[J.RightF];
                p = Stepped(a, b, Smooth(Clamp01(u / 0.45f)), left ? comes : stands, left ? stands : comes, Smooth(Clamp01((u - 0.1f) / 0.6f)), Smooth(Clamp01((u - 0.3f) / 0.7f)), 2);
            }
            if (from == MarshalPose.Stun && to == MarshalPose.Idle)
            {
                // A new hold higher up the spear, and then the back and the knees.
                float back = Smooth(Clamp01((u - 0.32f) / 0.68f)), lets = Smooth(Clamp01((u - 0.7f) / 0.3f));
                p = Stepped(a, b, back, back, Smooth(Clamp01((u - 0.5f) / 0.5f)), back, back);
                p[J.HandU] += 6 * Sin(Clamp01(u / 0.8f) * 3.1416f);
                (p[J.Hold], p[J.Above]) = (a[J.Hold] * (1 - lets), a[J.Above]);
                p[J.Bow] = a[J.Bow] + (b[J.Bow] - a[J.Bow]) * Smooth(u);
            }
            p[J.Trail] = 0;
            Levels(p, view, (Easy(from) ? 1 - u : 0) + (Easy(to) ? u : 0));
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

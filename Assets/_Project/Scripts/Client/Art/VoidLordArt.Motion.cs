using System;

namespace Game.Client
{
    // How the void lord goes from one pose to the next (Docs/BossMotion.md): he never takes a step. What he is not using
    // stays in the door; he slides out of it hand first and is drawn back into it whole; every wind-up starts with his
    // weight the other way and ends held, trembling; and at the last a door of his own folds him up.
    static partial class VoidLordArt
    {
        // His weight the other way (dip), through the keys between, a little past the goal, and held there, trembling.
        static Pose Wound(int f, int count, float tremble, Pose dip, Pose goal, params (float At, Pose Pose)[] between)
        {
            int held = Math.Max(3, (int)Math.Round(count * 0.24f)), last = count - held;
            if (f >= last) return Tremble(f == last ? Lerp(Rest, goal, 1.03f) : goal, (f - last) % 2 == 0 ? tremble : -tremble);
            var keys = new (float At, Pose Pose)[between.Length + 3];
            keys[0] = (0, Lerp(Rest, dip, 0.45f));
            keys[1] = (0.16f, dip);
            between.CopyTo(keys, 2);
            keys[keys.Length - 1] = (1, Lerp(Rest, goal, 1.05f));
            return Keys(f / (float)last, keys);
        }

        // The arms shake, the one against the other, and the hem with them; the head is still.
        static Pose Tremble(Pose of, float by)
        {
            of.ArmUp += by;
            of.OffUp -= by;
            of.Spread += by * 0.03f;
            of.Orb += by * 0.08f;
            return of;
        }

        // Hanging there: he rises first, the orb after him, the hem last.
        static Pose Breath(float cycle)
        {
            float At(float late) => 0.5f - 0.5f * (float)Math.Cos((cycle - late) * 2 * Math.PI);
            float b = At(0), after = At(0.14f) - At(-0.14f), last = At(0.26f);
            return P(lift: 1.6f * b, armUp: 0.9f * after, offUp: 0.6f * after, orb: 1 + 0.12f * b, glow: 0.3f + 0.12f * b, spread: 0.03f * last * b, fray: 0.1f * b);
        }

        // The habit of his: the orb drawn up before his face, and he looks into it until it shrinks from him; let go, it
        // swells again.
        static Pose Gazed(float t) => Keys(t,
            (0, Rest),
            (0.24f, P(lift: 0.4f, lean: 0.8f, armUp: 5, armAhead: -1, armOut: -2, orb: 1.15f, glow: 0.4f)),
            (0.42f, P(lift: -0.6f, lean: 2.4f, armUp: 6, armAhead: -1, armOut: -3, orb: 0.75f, glow: 0.65f)),
            (0.62f, P(lift: -0.6f, lean: 2.6f, armUp: 6, armAhead: -1, armOut: -3, orb: 0.5f, glow: 0.7f)),
            (0.78f, P(lift: 0.6f, lean: -0.8f, armUp: 4, armAhead: 1, armOut: -1, orb: 1.4f, glow: 0.8f)),
            (1, Rest));

        static Pose Flinched(int f) => Lerp(P(lift: -0.8f, lean: -2.2f, armUp: -1, offUp: 1.5f, orb: 0.75f, glow: 0.7f), Rest, f < 2 ? f * 0.15f : f * 0.3f);

        // The lunge of a blow: the body goes first and the arms are flung after it.
        static Pose Flung(Pose a, Pose b, float u)
        {
            var body = Lerp(a, b, Smooth(Math.Min(1, u * 1.25f)));
            var arms = Lerp(a, b, u * u);
            (body.ArmUp, body.ArmAhead, body.ArmOut) = (arms.ArmUp, arms.ArmAhead, arms.ArmOut);
            (body.OffUp, body.OffAhead, body.OffOut) = (arms.OffUp, arms.OffAhead, arms.OffOut);
            (body.Claw, body.Rake, body.Orb) = (arms.Claw, arms.Rake, arms.Orb);
            return body;
        }

        // Back to rest: a little past it, and back.
        static float Settled(float u) => u < 0.62f ? 1.08f * Smooth(u / 0.62f) : 1.08f - 0.08f * Smooth((u - 0.62f) / 0.38f);

        // How far round what turns about him is: the stars, the orb's ring, the wave down his hem. Over a breath it comes
        // round exactly once, so nothing gives away where one ends.
        static float Flow(VoidLordPose pose, int frame) => pose switch
        {
            VoidLordPose.Idle => frame / (float)FramesOf(pose) * 2 * (float)Math.PI,
            VoidLordPose.Walk => frame / (float)FramesOf(pose) * 2 * (float)Math.PI,
            _ => frame * (float)Math.PI / 10,
        };

        // How far apart two frames are, in frames of the game.
        public static int JointsBetween(VoidLordPose from, int fromFrame, VoidLordPose to, int toFrame)
        {
            var (a, b) = (PoseOf(from, fromFrame), PoseOf(to, toFrame));
            float most = 0;
            void Far(float x, float y, float scale) => most = Math.Max(most, Math.Abs(x - y) * scale);
            Far(a.Lift, b.Lift, 1.2f);
            Far(a.Lean, b.Lean, 1.2f);
            Far(a.ArmUp, b.ArmUp, 1);
            Far(a.ArmAhead, b.ArmAhead, 1);
            Far(a.ArmOut, b.ArmOut, 1);
            Far(a.OffUp, b.OffUp, 1);
            Far(a.OffAhead, b.OffAhead, 1);
            Far(a.OffOut, b.OffOut, 1);
            Far(a.Spread, b.Spread, 24);
            Far(a.Squash, b.Squash, 60);
            Far(a.Fade, b.Fade, 14);
            Far(a.Orb, b.Orb, 4);
            Far(a.Claw, b.Claw, 14);
            // Nothing hurries him back to rest.
            return Math.Min(to == VoidLordPose.Idle ? 6 : 4, (int)(most / 2.2f));
        }

        // One of the frames between two poses: eased out of the one and into the other.
        public static PixelImage DrawJoint(BossView view, VoidLordPose from, int fromFrame, VoidLordPose to, int toFrame, int step, int joints, int phase, int door, int depth)
        {
            float u = step / (float)(joints + 1);
            var (a, b) = (PoseOf(from, fromFrame), PoseOf(to, toFrame));
            // A hand of the void that is only in one of them grows or goes where it is.
            if (a.Claw < 0.05f) a.Rake = b.Rake;
            if (b.Claw < 0.05f) b.Rake = a.Rake;
            return Cut(Render(view, Lerp(a, b, Smooth(u)), toFrame, Flow(to, toFrame), phase, Kept(door), out _), view, door, depth, toFrame);
        }

        // Which frames follow on by themselves, so nothing is drawn between.
        public static bool Follows(VoidLordPose from, VoidLordPose to) => from == to || from != VoidLordPose.Idle && StrikeFrame(to) > 0 && WindUpOf(to) == from;

        // A wind-up, which he passes through to what comes after.
        public static bool WindsUp(VoidLordPose pose) => pose is VoidLordPose.Reach or VoidLordPose.Gather or VoidLordPose.Exalt or VoidLordPose.Spread or VoidLordPose.Fade or VoidLordPose.Clench or VoidLordPose.Raise;

        // ---- How much of him the door has. Door 0: it cuts him in half; DoorSteps: it has let go of him. Depth 0: he
        // has come out as far as he does; DepthSteps: all but the tips of his fingers still in there. ----

        public const int DoorSteps = 4, DepthSteps = 5;
        static readonly float[] Depths = { 0, 0.1f, 0.26f, 0.46f, 0.68f, 0.88f };

        static float Kept(int door) => 1 - door / (float)DoorSteps;

        public static PixelImage Draw(BossView view, VoidLordPose pose, int frame, int phase, int door, int depth) =>
            Cut(Render(view, PoseOf(pose, frame), frame, Flow(pose, frame), phase, Kept(door), out _), view, door, depth, frame);

        // How high over the floor a door cuts him seen from before or behind (his hem never comes out of it), and how far
        // ahead of the door he leans seen from the side, so that it is his face and his shoulder that are out.
        const int CutAt = 25, LeansOut = 6;

        // From the side the door is a line down his back and he slides out from behind it; from before or behind it is a
        // square about his chest that he fills as he comes. Its edge is straight but for a step here and there, and stays
        // where it is: only the light runs along it.
        static PixelImage Cut(PixelImage image, BossView view, int door, int depth, int frame)
        {
            if (door >= DoorSteps && depth <= 0) return image;
            float open = door / (float)DoorSteps, deep = Depths[Math.Max(0, Math.Min(DepthSteps, depth))];
            float ax = Math.Abs(ViewOf(view).AheadX);
            bool side = view == BossView.Side;
            float back = side ? Width / 2f - 5 : ax > 0.1f ? Width / 2f - 15 : -99;
            back -= open * 45;
            float under = Height - Floor - (side ? 7 : CutAt) + open * (CutAt + 6);
            int aside = R(ax * (LeansOut * (1 - open) * (side ? 1 : 0.4f) - deep * (side ? 46 : 30))), down = R((1 - ax) * deep * 5);
            // The square he comes through.
            float wide = Width / 2f + (6 + 14 * ax - Width / 2f) * deep, tall = Height * 0.6f + (8 + 14 * ax - Height * 0.6f) * deep;
            if (side || depth <= 0) (wide, tall) = (999, 999);
            float cx = (Width - 1) / 2f + ax * 6, cy = Height - Floor - 46;
            var cut = new PixelImage(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int fromX = x - aside, fromY = y + down;
                    if (!image.Inside(fromX, fromY)) continue;
                    var c = image[fromX, fromY];
                    if (c.A == 0) continue;
                    int step = (int)(3 * PixelNoise.Value(x >> 2, 5, 41)), stepped = (int)(3 * PixelNoise.Value(y >> 2, 5, 43));
                    float d = Math.Min(under + step - y, x - back - stepped);
                    d = Math.Min(d, Math.Min(wide - Math.Abs(x - cx), tall - Math.Abs(y - cy)));
                    if (d < 0) continue;
                    bool runs = ((x + y - frame) & 15) < 5;
                    cut[x, y] = d < 1 ? (runs ? FrostHot : Frost) : d < 2 ? (runs ? Frost : c.Mix(Frost, 0.7f)) : d < 4 ? c.Mix(Frost, runs ? 0.55f : 0.35f) : c;
                }
            return cut;
        }

        // ---- His fall: thrown back, the orb bursts; a door opens behind him that is not his to command, folds him up as
        // small as a hand and shuts to a line; the line breaks, and goes out piece by piece. ----

        const int FallOpens = 5, FallFolds = 9, FallShuts = 18, FallBreaks = 22;
        public const int FallFrames = 27;
        public static int FallBursts => FallOpens;
        public static int FallFolding => FallFolds;
        public static int FallShut => FallBreaks;

        public static float FallSeconds(int f) => f < FallOpens ? 0.05f : f < FallFolds ? 0.055f : f < FallShuts ? 0.05f : f < FallBreaks ? 0.034f : 0.13f;

        static Pose Falling(int f) => Keys(Math.Min(1, f / 14f),
            (0, P(lift: 1, lean: -3, armUp: 2, armOut: 2, offUp: 2, offOut: 2, spread: 0.1f, orb: 1.4f, glow: 0.9f)),
            (0.22f, P(lift: 4, lean: -7, armUp: 5, armOut: 5, offUp: 5, offOut: 5, spread: 0.3f, fray: 0.6f, orb: 1.9f, glow: 1, squash: 0.05f)),
            (0.36f, P(lift: 4, lean: -6, armUp: 3, armOut: 5, offUp: 3, offOut: 5, spread: 0.26f, fray: 0.8f, orb: 0, glow: 0.5f, squash: 0.03f)),
            (0.62f, P(lift: 3, lean: -1, armUp: -4, armOut: 1, offUp: -4, offOut: 1, spread: 0.05f, fray: 1, orb: 0, glow: 0.1f)),
            (1, P(lift: 3, lean: 4, armUp: -4, offUp: -4, spread: -0.1f, fray: 1, orb: 0, glow: 0)));

        public static PixelImage DrawFall(BossView view, int f, int phase, int door)
        {
            var body = Cut(Render(view, PoseOf(VoidLordPose.Fall, f), f, Flow(VoidLordPose.Fall, f), phase, Kept(door), out _), view, door, 0, f);
            if (f < FallOpens) return body;
            var image = new PixelImage(Width, Height);
            float cx = Width / 2f, cy = Height - Floor - 40;
            float Went(int from, int to) => Smooth((f - from + 1) / (float)(to - from));
            float shut = Went(FallShuts, FallBreaks);
            float wide = 30 * Went(FallOpens, FallFolds + 1), tall = 36 * Went(FallOpens, FallFolds);
            if (f >= FallShuts) (wide, tall) = (30 * (1 - shut), 36 + 4 * shut);
            if (f >= FallBreaks)
            {
                // What is left of it: a broken line, each piece a little out of its place.
                int late = f - FallBreaks;
                for (int y = R(cy - 40); y <= R(cy + 40); y++)
                {
                    int piece = (y + 400) / 9;
                    float lasts = PixelNoise.Value(piece, 3, 47);
                    if (late > 0 && ((y + 400) % 9 >= 9 - late || lasts < late * 0.2f)) continue;
                    int x = R(cx) + (late == 0 ? 0 : (int)(PixelNoise.Value(piece, 8, 48) * 3) - 1);
                    if (!image.Inside(x, y)) continue;
                    image[x, y] = late == 0 ? FrostHot : late < 3 ? VoidLight : VoidMain;
                    if (late == 0) image[x + 1, y] = Frost;
                }
                return image;
            }
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float left = wide - Math.Abs(x + 0.5f - cx), over = tall - Math.Abs(y + 0.5f - cy), edge = Math.Min(left, over);
                    if (edge < 0) continue;
                    // Squares going down into it, one within the other.
                    float d = Math.Max(Math.Abs(x + 0.5f - cx) / Math.Max(1, wide), Math.Abs(y + 0.5f - cy) / Math.Max(1, tall));
                    float wave = (float)(2.4 * Math.Sqrt(d) + f * 0.11f) % 1;
                    image[x, y] = edge < 1 ? FrostHot : edge < 2.2f ? VoidLight : wave < 0.14f && d > 0.25f ? VoidMain : wave < 0.3f && d > 0.25f ? VoidDark : VoidDeep;
                }
            // Folded across first, then down, darker as he goes.
            float u = f < FallFolds ? 0 : (f - FallFolds + 1) / (float)(FallShuts - FallFolds);
            if (f >= FallShuts) return image;
            float sx = 1 - 0.97f * Smooth(u * 1.25f), sy = 1 - 0.95f * Smooth(u * 1.35f - 0.35f);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int fromX = R(cx + (x - cx) / sx), fromY = R(cy + (y - cy) / sy);
                    if (!body.Inside(fromX, fromY)) continue;
                    var c = body[fromX, fromY];
                    if (c.A > 0) image[x, y] = u > 0 ? c.Mix(VoidMain, 0.45f * u) : c;
                }
            return image;
        }
    }
}

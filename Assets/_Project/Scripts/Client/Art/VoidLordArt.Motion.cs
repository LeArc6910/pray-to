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
            // Up, a while at the top, and down; the same way at the end of it as at its beginning. The tips of the hem are only
            // lifted once he is on his way down.
            float b = cycle < 0.42f ? Smooth(cycle / 0.42f) : cycle < 0.56f ? 1 : 1 - Smooth((cycle - 0.56f) / 0.44f), after = At(0.14f) - At(-0.14f), last = At(0.26f);
            float tips = cycle < 0.6f ? -0.8f * (float)Math.Sin(Math.PI * cycle / 0.6f) : 2.6f * (float)Math.Sin(Math.PI * (cycle - 0.6f) / 0.4f);
            return P(lift: 1.6f * b, armUp: 0.9f * after, offUp: 0.6f * after, orb: 1 + 0.12f * b, glow: 0.3f + 0.12f * b, spread: 0.03f * last * b, fray: 0.1f * b).Cloth(flop: tips);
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

        // A blow felt, whatever its strength: he is hardly moved, the shoulder it struck folds and the head goes after it; back
        // slower than he went, the shoulder still a little low when the white is off him, the orb the last to be where it was.
        // Struck from before or from behind, and both again while he glides.
        public const int FlinchFrames = 12;

        static Pose Flinched(int f)
        {
            int kind = f / FlinchFrames, at = f % FlinchFrames;
            float t = at / (float)(FlinchFrames - 1);
            float folds = at == 0 ? 0.75f : 1 - Smooth((t - 0.1f) / 0.75f), head = at == 0 ? 0.3f : at == 1 ? 0.9f : 1 - Smooth((t - 0.2f) / 0.65f), hand = at == 0 ? 0.4f : 1 - Smooth((t - 0.3f) / 0.7f);
            bool before = (kind & 1) == 0;
            var from = kind >= 2 ? PoseOf(VoidLordPose.Walk, 0) : Rest;
            var p = from;
            p.Lift -= 0.8f * folds;
            p.Lean += (before ? -2.4f : 1.6f) * folds;
            p.Slump += 2.6f * folds;
            p.Tilt += (before ? 2.6f : -2.6f) * folds;
            p.Bow += (before ? 2.2f : -1.6f) * head;
            p.ArmUp -= 2.5f * hand;
            p.ArmOut -= 1.5f * hand;
            p.OffUp += 1.5f * hand;
            p.Orb -= 0.2f * hand;
            p.Glow += 0.35f * hand;
            p.Trail += (before ? 1.6f : -1.6f) * hand;
            return p;
        }

        // Coming round: the body at once, the orb with his hand low before his chest, the hem wound in; there, the one half of
        // the hem opens and then the other, and the hand comes out to its place, a little past it and back.
        public const int TurnSteps = 3, TurnFrames = TurnSteps + 10;
        public const float TurnFrame = 0.04f;
        static readonly Pose Wrapped = P(lift: -0.3f, lean: 0.6f, armUp: -5, armOut: -5, offUp: -2, offOut: -2, spread: -0.1f, orb: 0.9f, glow: 0.4f).Neck(1);

        static Pose Turning(int f)
        {
            if (f < TurnSteps) return Lerp(Rest, Wrapped, f == 0 ? 0.55f : f == 1 ? 0.9f : 1);
            float t = (f - TurnSteps + 1) / (float)(TurnFrames - TurnSteps);
            float hand = Settled(Math.Min(1, t * 1.15f));
            var p = Lerp(Wrapped, Rest, hand);
            float Opens(float from) => t < from ? 0 : (float)(Math.Sin(Math.PI * Math.Min(1, (t - from) / 0.6f)) * 0.24f);
            p.Spread = -0.1f * (1 - Smooth(t / 0.5f));
            return p.Cloth(0, 1.5f * (float)Math.Sin(Math.PI * t), Opens(0), Opens(0.36f)).Neck(1 - Smooth(t * 2));
        }

        // What he had begun is broken: the hand lets go first and the hoop with it, then the head falls; down on the floor his
        // hem comes up once and lies down.
        static Pose Breaking(float t) => Keys(t,
            (0, P(lift: 2, lean: -2, armUp: 3, armOut: 2, offUp: 3, offOut: 2, spread: 0.12f, fray: 0.7f, orb: 0.6f, glow: 1, shake: 1)),
            (0.27f, P(lift: 1, lean: -1, armUp: -6, armAhead: 1, offUp: -4, spread: 0.12f, fray: 0.8f, orb: 0, glow: 0.5f).Neck(1, 1).Lights(1)),
            (0.5f, P(lift: -2.5f, lean: 3, armUp: -7, armAhead: 1, offUp: -5, offAhead: 1, spread: 0.12f, fray: 0.8f, orb: 0, glow: 0.1f, squash: -0.04f).Neck(4.5f, 3).Cloth(flop: 2).Lights(1)),
            (0.7f, P(lift: -Hover, lean: 5, armUp: -7, armAhead: 1, offUp: -5, offAhead: 1, spread: 0.26f, fray: 0.9f, orb: 0, glow: 0, squash: -0.23f).Neck(4, 4.5f).Cloth(flop: 7).Lights(1)),
            (1, Fallen));

        // Lying there: hardly a breath.
        static Pose Down(float cycle)
        {
            float breath = 0.5f - 0.5f * (float)Math.Cos(cycle * 2 * Math.PI);
            var down = Fallen;
            down.Squash += 0.012f * breath;
            down.Slump -= 0.8f * breath;
            return down;
        }

        // Up again: the hoop closes, the head, the shoulders, and the hem after them all.
        static Pose RisingUp(float t)
        {
            var closed = P(lift: -Hover, lean: 4, armUp: -5, armAhead: 1, offUp: -5, offAhead: 1, spread: 0.24f, fray: 0.6f, orb: 1, glow: 0.75f, squash: -0.18f).Neck(3.5f, 4);
            var looks = P(lift: -Hover, lean: 3, armUp: -4, armAhead: 1, offUp: -4, offAhead: 1, spread: 0.24f, fray: 0.5f, orb: 1.1f, glow: 0.8f, squash: -0.14f).Neck(-0.5f, 3.6f);
            var stands = P(lift: -1, lean: 0.5f, armUp: -1, offUp: -1, spread: 0.12f, fray: 0.4f, orb: 1.1f, glow: 0.6f).Cloth(flop: -3);
            return Keys(t, (0, Fallen), (0.28f, closed), (0.48f, looks), (0.82f, stands), (0.93f, P(lift: 0.5f, glow: 0.45f, spread: 0.05f).Cloth(flop: 1)), (1, Rest));
        }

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
            Far(a.Trail, b.Trail, 1);
            Far(a.Flop, b.Flop, 1);
            Far(a.Bow, b.Bow, 1.2f);
            Far(a.Slump, b.Slump, 1.2f);
            // Setting out and stopping, what hangs on him has the time it needs.
            if (Glides(from, to)) return from == VoidLordPose.Walk ? 11 : 8;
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
            return Cut(Render(view, Glides(from, to) ? Gliding(a, b, u, to == VoidLordPose.Walk) : Lerp(a, b, Smooth(u)), toFrame, Flow(to, toFrame), phase, Kept(door), out _), view, door, depth, toFrame);
        }

        static bool Glides(VoidLordPose from, VoidLordPose to) => from == VoidLordPose.Walk && to == VoidLordPose.Idle || from == VoidLordPose.Idle && to == VoidLordPose.Walk;

        // Setting out, the head and the chest go first, the orb after them and the hem last; stopping, the shoulders are up
        // first, the orb swings on past its place and comes back, and the hem swings under him and hangs still.
        static Pose Gliding(Pose a, Pose b, float u, bool sets)
        {
            float first = Smooth(u * 2), hand = Smooth(u * 1.4f - 0.25f), last = Smooth(u * 1.5f - 0.5f);
            var p = Lerp(a, b, first);
            float past = sets ? 0 : (float)Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (u - 0.2f) / 0.7f)));
            (p.ArmUp, p.ArmAhead, p.ArmOut) = (a.ArmUp + (b.ArmUp - a.ArmUp) * hand, a.ArmAhead + (b.ArmAhead - a.ArmAhead) * hand + 2.6f * past, a.ArmOut + (b.ArmOut - a.ArmOut) * hand);
            float wave = sets ? 0 : (float)Math.Sin(Math.PI * Math.Max(0, Math.Min(1, (u - 0.45f) / 0.55f)));
            (p.Trail, p.Flop) = (a.Trail + (b.Trail - a.Trail) * last - 2.4f * wave, a.Flop + (b.Flop - a.Flop) * last + 1.2f * wave);
            if (sets) p.Lean += 1.2f * (float)Math.Sin(Math.PI * Math.Min(1, u * 1.3f));
            return p;
        }

        // Which frames follow on by themselves, so nothing is drawn between.
        public static bool Follows(VoidLordPose from, VoidLordPose to) => from == to || from != VoidLordPose.Idle && StrikeFrame(to) > 0 && WindUpOf(to) == from
            || to == VoidLordPose.Flinch && from is VoidLordPose.Idle or VoidLordPose.Walk || from == VoidLordPose.Flinch && to is VoidLordPose.Idle or VoidLordPose.Walk
            || to == VoidLordPose.Turn && from == VoidLordPose.Idle || from == VoidLordPose.Turn && to == VoidLordPose.Idle;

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

        public static float FallSeconds(int f) => f < FallOpens ? 0.05f : f < FallFolds ? 0.08f : f < FallShuts ? 0.05f : f < FallBreaks ? 0.034f : 0.13f;

        // Struck, his head falls first and the orb's hoop breaks out of his hand; his shoulders go down while its light spreads,
        // and the crown goes out before the door has him.
        static Pose Falling(int f) => Keys(Math.Min(1, f / 14f),
            (0, P(lift: 1, lean: -3, armUp: 1, armOut: 2, offUp: 2, offOut: 2, spread: 0.1f, orb: 1.4f, glow: 0.9f).Neck(1)),
            (0.2f, P(lift: 3, lean: -5, armUp: 3, armOut: 4, offUp: 3, offOut: 4, spread: 0.26f, fray: 0.6f, orb: 1.9f, glow: 1, squash: 0.03f).Neck(4.5f, 1)),
            (0.36f, P(lift: 2, lean: -3, armUp: -3, armOut: 3, offUp: -2, offOut: 3, spread: 0.22f, fray: 0.8f, orb: 0, glow: 0.6f).Neck(5.5f, 4).Lights(1)),
            (0.62f, P(lift: 1, lean: 0, armUp: -7, offUp: -6, spread: 0.12f, fray: 0.9f, orb: 0, glow: 0.2f, squash: -0.06f).Neck(6, 9).Lights(1.7f, 0.75f)),
            (1, P(lift: 1, lean: 3, armUp: -8, offUp: -7, spread: 0.1f, fray: 1, orb: 0, glow: 0, squash: -0.08f).Neck(6, 11).Lights(2.2f, 1)));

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
                // What is left of it: all its light in one line; it breaks once, in the middle, and goes out where it is.
                int late = f - FallBreaks;
                float half = 40 - 5 * late, gap = late == 0 ? 0 : 2 + 2 * late;
                for (int y = R(cy - half); y <= R(cy + half); y++)
                {
                    if (Math.Abs(y - cy) < gap) continue;
                    int x = R(cx) + (late > 0 && y > cy ? 1 : 0);
                    if (!image.Inside(x, y)) continue;
                    image[x, y] = late == 0 ? FrostHot : late == 1 ? Frost : late < 4 ? VoidLight : VoidMain;
                    if (late == 0) image[x - 1, y] = image[x + 1, y] = Frost;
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
            // Row by row, the head first and the ends of his hem last.
            float Late(float y) => u <= 0 ? 0 : Math.Max(0, Math.Min(1, u * 1.7f - 0.7f * Math.Max(0, Math.Min(1, (y - 12) / (Height - Floor - 12f)))));
            int Down(float y) => R(cy + (y - cy) * (1 - 0.95f * Smooth(Late(y) * 1.25f - 0.2f)));
            for (int y = 0; y < Height; y++)
            {
                float gone = Late(y), sx = 1 - 0.96f * Smooth(gone * 1.2f);
                int from = Down(y), to = Math.Max(from + 1, Down(y + 1));
                for (int x = 0; x < Width; x++)
                {
                    int fromX = R(cx + (x - cx) / sx);
                    if (!body.Inside(fromX, y)) continue;
                    var c = body[fromX, y];
                    if (c.A == 0) continue;
                    for (int row = from; row < to; row++)
                        if (image.Inside(x, row)) image[x, row] = gone > 0 ? c.Mix(VoidMain, 0.45f * gone) : c;
                }
            }
            return image;
        }
    }
}

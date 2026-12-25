using System;

namespace Game.Client
{
    // The mad general's body in motion (Docs/BossMotion.md): his arms and legs bent out of the picture's own instead of
    // drawn anew, and the frames between his poses.
    static partial class GeneralArt
    {
        // ---- His arm: the picture's own, in two pieces turned about the shoulder and the elbow, so nothing about it changes
        // as it begins to move. The elbow falls behind and below him from the side, out from the body seen from ahead or
        // behind; where it cannot, the arm points along the line of sight and is only shorter. The box lies at "at" from its
        // place in the picture, and the hand is carried "to" from there. Seen half from ahead the far arm shows only below the
        // elbow in the picture: the rest of it ("behind", drawn before the body) comes out from behind his chest. ----

        static void DrawArm(PixelImage canvas, PixelImage image, Part[,] parts, Part part, Box box, BossView view, bool sword, (int X, int Y) at, (int X, int Y) to, float dim, bool behind = false)
        {
            if (box.Empty) return;
            bool hidden = view == BossView.FrontSide && !sword;
            if (behind && (!hidden || to.X == 0 && to.Y == 0)) return;
            Rgba Of(int x, int y) => dim < 1 ? image[x, y].Scale(dim) : image[x, y];
            bool Has(int x, int y) => box.Holds(x, y) && parts[x, y] == part && image[x, y].A > 0;
            if (to.X == 0 && to.Y == 0)
            {
                for (int y = box.Y0; y <= box.Y1; y++)
                    for (int x = box.X0; x <= box.X1; x++)
                        if (Has(x, y) && canvas.Inside(x + Margin + at.X, y + Headroom + at.Y)) canvas[x + Margin + at.X, y + Headroom + at.Y] = Of(x, y);
                return;
            }
            var fist = box.Fist;
            float middle = (box.X0 + box.X1) / 2f;
            // In the picture: the shoulder, the elbow, the hand.
            (float X, float Y) s0 = hidden ? (35f, 26f) : (middle, box.Y0 + 1f), f0 = (fist.X, fist.Y), e0 = hidden ? (middle - 1, box.Y0 + 1f) : ((s0.X + f0.X) / 2, (s0.Y + f0.Y) / 2);
            float upper = Far(s0, e0), fore = Far(e0, f0);
            // Raised over his head the shoulder comes up with it.
            float raised = Math.Max(0, Math.Min(1, (-to.Y - 6) / 18f));
            (float X, float Y) s1 = (s0.X, s0.Y - 3 * raised), f1 = (f0.X + to.X, f0.Y + to.Y);
            float reach = Math.Max(0.01f, Far(s1, f1)), whole = upper + fore;
            (float X, float Y) d = ((f1.X - s1.X) / reach, (f1.Y - s1.Y) / reach), n = (-d.Y, d.X);
            var bend = view == BossView.Side || view == BossView.FrontSide || view == BossView.BackSide ? (X: -0.5f, Y: 1f) : (X: sword ? -1f : 1f, Y: 0.35f);
            float toward = Math.Max(-1, Math.Min(1, (n.X * bend.X + n.Y * bend.Y) * 2.2f));
            float high = reach >= whole ? 0 : (float)Math.Sqrt(whole * whole - reach * reach) / 2 * toward;
            (float X, float Y) e1 = ((s1.X + f1.X) / 2 + n.X * high, (s1.Y + f1.Y) / 2 + n.Y * high);
            if (hidden)
            {
                e1 = (s1.X + (f1.X - s1.X) * upper / whole + n.X * high, s1.Y + (f1.Y - s1.Y) * upper / whole + n.Y * high);
                if (behind)
                {
                    Hidden(s1, e1);
                    return;
                }
            }
            else Bone(s0, e0, s1, e1, float.NegativeInfinity, 3);
            Bone(e0, f0, e1, f1, -2.5f, float.PositiveInfinity);

            float Far((float X, float Y) p, (float X, float Y) q) => (float)Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y));

            // The part of an arm the picture does not have: skin, darker below, an ink line round it.
            void Hidden((float X, float Y) a, (float X, float Y) b)
            {
                float l = Math.Max(0.01f, Far(a, b)), ux = (b.X - a.X) / l, uy = (b.Y - a.Y) / l;
                for (int y = (int)Math.Min(a.Y, b.Y) - 4; y <= Math.Max(a.Y, b.Y) + 4; y++)
                    for (int x = (int)Math.Min(a.X, b.X) - 4; x <= Math.Max(a.X, b.X) + 4; x++)
                    {
                        float along = Math.Max(0, Math.Min(l, (x - a.X) * ux + (y - a.Y) * uy));
                        float off = Far((x, y), (a.X + ux * along, a.Y + uy * along));
                        if (off > 3.1f || !canvas.Inside(x + Margin, y + Headroom)) continue;
                        canvas[x + Margin, y + Headroom] = off > 2.2f ? Ink : y < a.Y + uy * along - 0.6f ? SkinLight : y > a.Y + uy * along + 0.8f ? SkinDark : Skin;
                    }
            }

            // One piece of the arm carried from where it lies in the picture to where it goes: along it stretched as the
            // piece is, across it as it was. "from" and "past" are how far before its start and past its end it is drawn.
            void Bone((float X, float Y) a0, (float X, float Y) b0, (float X, float Y) a1, (float X, float Y) b1, float from, float past)
            {
                float l0 = Math.Max(0.01f, Far(a0, b0)), l1 = Math.Max(0.01f, Far(a1, b1));
                (float X, float Y) u0 = ((b0.X - a0.X) / l0, (b0.Y - a0.Y) / l0), u1 = ((b1.X - a1.X) / l1, (b1.Y - a1.Y) / l1);
                float scale = l1 / l0;
                int room = (box.X1 - box.X0) / 2 + 6;
                int x0 = (int)Math.Min(a1.X, b1.X) - room, x1 = (int)Math.Max(a1.X, b1.X) + room, y0 = (int)Math.Min(a1.Y, b1.Y) - room, y1 = (int)Math.Max(a1.Y, b1.Y) + room;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float along = (x - a1.X) * u1.X + (y - a1.Y) * u1.Y, across = -(x - a1.X) * u1.Y + (y - a1.Y) * u1.X;
                        // The ends keep their length; what is between them is stretched.
                        float back = along < 0 ? along : along > l1 ? l0 + along - l1 : along / scale;
                        if (back < from || back > l0 + past) continue;
                        int px = R(a0.X + u0.X * back - u0.Y * across), py = R(a0.Y + u0.Y * back + u0.X * across);
                        int cx = x + Margin + at.X, cy = y + Headroom + at.Y;
                        if (Has(px, py) && canvas.Inside(cx, cy)) canvas[cx, cy] = Of(px, py);
                    }
            }
        }

        // His leg below the skirt: the foot carried ahead and up (or down), the shin leaning from where it comes out.
        static void DrawLeg(PixelImage canvas, PixelImage image, Part[,] parts, Part part, Box box, float step, float rise, float dim)
        {
            if (box.Empty) return;
            const int Foot = 3;
            int down = R(rise), shin = box.Y1 - Foot - box.Y0;
            for (int y = box.Y0; y <= box.Y1 + down; y++)
            {
                // The foot whole, the shin above it longer or shorter.
                bool foot = y > box.Y1 + down - Foot;
                float u = foot ? 1 : (y - box.Y0) / (float)Math.Max(1, shin + down);
                int from = foot ? y - down : box.Y0 + R(u * shin);
                int over = R(step * Math.Min(1, u * 1.15f));
                for (int x = box.X0; x <= box.X1; x++)
                    if (from >= box.Y0 && from <= box.Y1 && parts[x, from] == part && image[x, from].A > 0 && canvas.Inside(x + Margin + over, y + Headroom))
                        canvas[x + Margin + over, y + Headroom] = dim < 1 ? image[x, from].Scale(dim) : image[x, from];
            }
        }

        // How far along its wave the banner's cloth is: round once or twice in a pose that repeats, so it does not start again.
        static float WaveOf(GeneralPose pose, int frame)
        {
            const float Round = 2 * (float)Math.PI;
            switch (pose)
            {
                case GeneralPose.Idle:
                case GeneralPose.Walk:
                case GeneralPose.Charge: return frame / (float)FramesOf(pose) * Round;
                case GeneralPose.Hold: return frame % HoldFrames / (float)HoldFrames * Round;
                case GeneralPose.Habit: return frame % HabitFrames / (float)HabitFrames * 2 * Round;
                case GeneralPose.Broken: return Math.Max(0, frame - BrokenFall) / (float)BrokenHold * Round;
                case GeneralPose.Rally: return Math.Max(0, frame - RallyRise) / (float)RallyWave * Round;
                case GeneralPose.Roar: return Math.Max(0, frame - RoarRise) / (float)RoarShake * Round;
                default: return frame * 0.55f;
            }
        }

        // ---- After a blow: the banner on his back is left behind by the swing and comes over after it, and he does not
        // freeze where the blow ended: he sinks into it, and breathes. ----

        static Pose Trails(Pose p, Stage stage, float u)
        {
            float flag = stage == Stage.Swing ? -7 * u : stage == Stage.Strike ? -12 : stage == Stage.Rebound ? 2 : 0;
            p.Flag += flag * (1 - p.Banner);
            return p;
        }

        static Pose Settles(Pose at, Pose to, float u)
        {
            float sunk = (float)Math.Sin(Math.PI * u);
            var p = Lerp(at, to, Math.Min(1, u * 2));
            p.Stretch -= 0.022f * sunk;
            p.RaiseA -= 1.6f * sunk;
            p.RaiseB -= 1.2f * sunk * (1 - p.Banner);
            p.Sword -= 4 * sunk;
            p.Flag += 9 * (float)Math.Cos(Math.PI * 1.7 * u) * (1 - u) * (1 - p.Banner);
            return p;
        }

        // ---- Standing, walking. ----

        // A breath: the shoulders heave, the sword's point stirs after them, and the banner over him after that.
        static Pose BreathPose(float u)
        {
            float turn = u * 2 * (float)Math.PI, b = 0.5f - 0.5f * (float)Math.Cos(turn), late = 0.5f - 0.5f * (float)Math.Cos(turn - 0.9f);
            return P(-55 + 4 * late, lean: -0.8f * b, stretch: 0.03f * b).A(1.4f * b, 2).B(1.4f * b, 0.6f * late).Flies(1.5f - 3 * late);
        }

        // The floor one stride of two steps covers (tiles), walking and running: a foot down goes back under him as fast as
        // he goes ahead.
        public const float StrideTiles = Stride * 4 / 16, RunTiles = 2.2f;
        const float Stride = 5;

        // A long stride, stiff in the back: the sword arm hardly swings, the banner rocks over each step.
        static Pose StridePose(float u)
        {
            (float Step, float Lift) Foot(float at)
            {
                at -= (float)Math.Floor(at);
                if (at < 0.5f) return (Stride - 4 * Stride * at, 0);
                float v = (at - 0.5f) * 2;
                return (-Stride + 2 * Stride * v * v * (3 - 2 * v), 3 * (float)Math.Sin(Math.PI * v));
            }
            var (a, la) = Foot(u);
            var (b, lb) = Foot(u + 0.5f);
            // Lowest just after a foot comes down, highest as the other goes by it.
            float dip = 0.5f + 0.5f * (float)Math.Cos(u * 4 * Math.PI - 0.7f), sway = (float)Math.Sin(u * 2 * Math.PI);
            var p = P(-50 + 5 * sway, lean: 2.5f, stretch: 0.015f - 0.03f * dip, stepA: a, stepB: b, liftA: la, liftB: lb, drop: dip)
                .A(1 - dip, 2 - 0.35f * a).B(1.2f - dip, 0.8f - 0.55f * b).Flies(-2 + 4 * (float)Math.Cos(u * 4 * Math.PI - 1.8f));
            p.Tread = 0.85f;
            return p;
        }

        // The feet that come down on these frames of the walk.
        public static bool StepsDown(int frame) => frame == 0 || frame == 6;

        // The banner waved over his head: his whole arm goes with it, the pole's top after the hand.
        static Pose WavePose(float u)
        {
            float turn = u * 2 * (float)Math.PI, s = (float)Math.Sin(turn), late = (float)Math.Sin(turn - 0.8f);
            var p = P(-60 - 4 * s, lean: -4 + 2 * s, stretch: 0.08f - 0.02f * Math.Abs(s), stepA: 2, stepB: -2, banner: 1).B(30 - 2 * Math.Abs(s), 7 * s, 0.1f - 0.2f * s);
            return p.Flies(16 * late);
        }

        // Shouting, the sword shaking at the sky.
        static Pose ShoutPose(float u)
        {
            float turn = u * 2 * (float)Math.PI, s = (float)Math.Sin(turn), c = (float)Math.Cos(turn);
            return P(85 + 5 * s, lean: -5 - 0.8f * c, stretch: 0.09f + 0.012f * c, stepA: 2, stepB: -2).A(26 + 1.2f * c, 0.8f * s, -0.3f).B(14 - 1.2f * c, -2, -0.8f - 0.05f * s).Flies(4 * s);
        }

        // ---- The top of each wind-up: straining to hold it there, a breath held and the arm trembling. ----

        public const int HoldFrames = 6;
        const int HoldKinds = 7;

        static int KindOf(GeneralPose pose) => pose switch
        {
            GeneralPose.Wind or GeneralPose.Cleave => 0,
            GeneralPose.Order or GeneralPose.Command => 1,
            GeneralPose.Heft or GeneralPose.Stab => 2,
            GeneralPose.Hoist or GeneralPose.Plant => 3,
            GeneralPose.Coil or GeneralPose.Spin => 4,
            GeneralPose.Lift or GeneralPose.Stamp => 5,
            _ => 6,
        };

        static Pose TopOf(int kind) => kind switch
        {
            0 => WindTop,
            1 => OrderTop,
            2 => HeftTop,
            3 => HoistTop,
            4 => CoilTop,
            5 => LiftTop,
            _ => CrossTop,
        };

        // The first frame of the hold at the top of a wind-up; the other HoldFrames - 1 follow and go round.
        public static int HoldOf(GeneralPose windUp) => KindOf(windUp) * HoldFrames;

        static Pose HoldPose(int frame)
        {
            var p = TopOf(frame / HoldFrames);
            int k = frame % HoldFrames;
            float turn = k / (float)HoldFrames * 2 * (float)Math.PI, b = 0.5f - 0.5f * (float)Math.Cos(turn), shake = k % 2 == 0 ? 0 : k == 3 ? 1 : -1;
            p.Stretch += 0.014f * b;
            p.Lean -= 0.9f * b;
            p.RaiseA += (p.RaiseA > 6 ? 1 : 0.4f) * b;
            if (p.RaiseB > 6) p.RaiseB += b;
            p.Sword += 1.8f * shake + 2 * b;
            p.Flag += -3 * b + shake;
            return p;
        }

        // ---- The next order of a row: his arm brought round from where the last one left it to the top of the next, never by
        // way of rest; the free hand by way of his shoulder where it has the banner to take or to put back. ----

        public const int AgainFrames = 8;

        // The first frame of the way from the last blow to the next one's wind-up.
        public static int AgainOf(GeneralPose last, GeneralPose windUp) => (KindOf(last) * HoldKinds + KindOf(windUp)) * AgainFrames;

        // The frame from which a blow is on its way back to rest.
        public static int LeavesFrame(GeneralPose blow)
        {
            var stages = StagesOf(blow);
            for (int f = StrikeFrame(blow) + 1; f < stages.Length; f++)
                if (stages[f] == Stage.Haul || stages[f] == Stage.Return) return f;
            return stages.Length;
        }

        static Pose LeftAt(int kind) => kind switch
        {
            0 => CleaveHit,
            1 => CommandHit,
            2 => StabHit,
            3 => PlantHit,
            4 => SpinOut,
            5 => StampHit,
            _ => AboutHit,
        };

        static Pose AgainPose(int frame)
        {
            int kinds = frame / AgainFrames;
            float t = (frame % AgainFrames + 1) / (float)AgainFrames;
            var from = LeftAt(kinds / HoldKinds);
            var to = TopOf(kinds % HoldKinds);
            // First his weight goes down and back over the hind foot, the arm drawn in; then up.
            var gathers = Lerp(from, to, 0.3f);
            gathers.Drop += 1.5f;
            gathers.Stretch -= 0.05f;
            gathers.AheadA = gathers.AheadA * 0.6f + 1;
            gathers.Flag = 6 * (1 - gathers.Banner);
            var rises = Lerp(from, to, 0.75f);
            rises.Flag = -5 * (1 - rises.Banner);
            if (Math.Abs(from.Banner - to.Banner) > 0.5f)
            {
                gathers = gathers.B(ToPole.RaiseB, ToPole.AheadB, ToPole.InB);
                gathers.Banner = from.Banner;
                rises = rises.B(OffPole.RaiseB, OffPole.AheadB, OffPole.InB);
                rises.Banner = to.Banner;
            }
            return Keys(t, (0, from), (0.4f, gathers), (0.75f, rises), (1, to));
        }

        // ---- A blow felt while he stands: his chest knocked back, the banner whipping over, and stiff again. ----

        public const int FlinchFrames = 5;

        static Pose FlinchPose(int frame) => Keys((frame + 1) / (float)FlinchFrames,
            (0, Rest),
            (0.4f, P(-46, lean: -3.5f, stretch: -0.015f, stepB: -1.5f, shove: -1.5f).A(3, 0).B(4, 2).Flies(9)),
            (0.7f, P(-57, lean: 1, stretch: -0.03f, stepB: -1, drop: 1).A(0, 3).B(0, 1).Flies(-5)),
            (1, Rest));

        // ---- What he does standing about: the sword's point rapped twice on the floor, calling a rank to order; or a wave of
        // the free hand to bring up men who are not there, held out a while for them, and let fall. ----

        public const int HabitFrames = 22;

        static Pose HabitPose(int frame)
        {
            float t = (frame % HabitFrames) / (float)(HabitFrames - 1);
            return frame < HabitFrames
                ? Keys(t, (0, Rest),
                    (0.2f, P(-34, lean: -1, stretch: 0.02f).A(5, 4).B(1, 0)),
                    (0.3f, P(-63, lean: 1.5f, stretch: -0.015f).A(-1, 3).Flies(3)),
                    (0.45f, P(-42, stretch: 0.01f).A(3, 4)),
                    (0.55f, P(-63, lean: 1.5f, stretch: -0.015f).A(-1, 3).Flies(3)),
                    (0.8f, P(-60, lean: 1).A(-0.5f, 3)),
                    (1, Rest))
                : Keys(t, (0, Rest),
                    (0.2f, P(-57, lean: 1).A(0, 2).B(15, 9, -0.6f)),
                    (0.3f, P(-56, lean: -1.5f, stretch: 0.015f).A(1, 1).B(21, 2, -0.1f).Flies(-3)),
                    (0.42f, P(-57, lean: 1).A(0, 2).B(15, 9, -0.6f)),
                    (0.52f, P(-56, lean: -1.5f, stretch: 0.015f).A(1, 1).B(21, 2, -0.1f).Flies(-3)),
                    (0.62f, P(-57, lean: 1.5f).A(0, 2).B(13, 10, -0.5f)),
                    (0.8f, P(-58, lean: 2, stretch: -0.01f).A(0, 2).B(11, 9, -0.5f)),
                    (1, Rest));
        }

        // ---- The end: knocked back, he catches himself and gives one last order, the sword dragged up shaking and brought
        // down to point. Nobody answers. The arm sinks, his knees go, and he falls on his face, the banner coming down over
        // him. ----

        public const int FallFrames = 36;
        // The frames the last order points on, his knees come down on, he starts over on, and comes down on his face.
        public const int FallPoints = 17, FallKneels = 25, FallGoes = 28, FallSlumps = 33;

        public static float FallSeconds(int frame) => frame >= FallPoints && frame < FallPoints + 5 ? 0.11f : frame >= FallKneels && frame < FallGoes ? 0.12f : 0.06f;

        static Pose FallPose(int frame)
        {
            var kneels = P(-68, lean: 6, stretch: -0.27f, stepA: 4, stepB: -4, drop: 8).A(-3, 7, 0.1f).B(-2, 3, 0.2f);
            // Let go of as he goes over: the sword stays with its point ahead of him while he turns about his knees.
            var over = P(96, lean: 3, stretch: -0.12f, stepA: 3, stepB: -3, drop: 5).A(3, 5, 0.2f).B(6, 7, 0.1f);
            // The arm shakes with the sword's weight on the way up.
            var p = Keys(frame,
                (0, Rest),
                (3, P(-15, lean: -8, stretch: 0.01f, stepA: -2, stepB: -5, shove: -4).A(7, -3).B(10, -5, 0.2f).Flies(16)),
                (7, P(-62, lean: 5, stretch: -0.1f, stepA: 3, stepB: -4, drop: 3).A(-1, 5).B(1, 5, 0.4f).Flies(-10)),
                (14, P(72, lean: -2, stretch: -0.02f, stepA: 3, stepB: -3, drop: 1).A(22, 4).B(2, 3, 0.4f).Flies(4)),
                (FallPoints, P(2, lean: 4, stretch: -0.03f, stepA: 3, stepB: -3, drop: 1, shove: 1).A(10, 14).B(1, 3, 0.4f).Flies(-6)),
                (FallPoints + 4, P(-9, lean: 4, stretch: -0.07f, stepA: 3, stepB: -3, drop: 2, shove: 1).A(7, 13).B(1, 3, 0.4f).Flies(3)),
                (FallKneels, kneels.Flies(-8)),
                (FallGoes - 1, kneels.Flies(6)),
                (FallSlumps, over.Flies(-10)),
                (FallFrames - 1, over.Flies(14)));
            if (frame > 8 && frame < FallPoints - 2) p.Sword += frame % 2 == 0 ? 4 : -3;
            return p;
        }

        // How far he has gone over about his knees (degrees): slowly at first, then all his weight, and once off the floor.
        static float Topples(int frame)
        {
            if (frame < FallGoes) return 0;
            if (frame == FallSlumps) return 88;
            if (frame > FallSlumps) return 84;
            float u = (frame - FallGoes + 1) / (float)(FallSlumps - FallGoes + 1);
            return 88 * u * u;
        }

        // Seen from the front or from behind he sinks to the side of his sword, so the way he falls is seen.
        static PixelImage DrawFall(BossView view, int frame, int phase)
        {
            bool turns = frame >= FallKneels - 2 && (view == BossView.Front || view == BossView.Back);
            var seen = !turns ? view : view == BossView.Front ? BossView.FrontSide : BossView.BackSide;
            var image = Toppled(Render(seen, GeneralPose.Fall, frame, phase, out _), frame);
            return turns ? image.FlippedX() : image;
        }

        static PixelImage Toppled(PixelImage up, int frame)
        {
            float turned = Topples(frame);
            if (turned <= 0) return up;
            var down = new PixelImage(up.Width, up.Height);
            float a = turned * (float)Math.PI / 180, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            // About the front of his knees, which slide back a little under him.
            // What stands up off him as he lands (his hair, the banner's cloth) comes down after him.
            const float Lies = 17;
            float limp = frame <= FallSlumps ? 1 : frame == FallFrames - 1 ? 0.3f : 0.6f;
            float px = up.Width / 2f + 7, py = up.Height - Floor, slide = 14 * turned / 88;
            for (int y = 0; y < up.Height; y++)
                for (int x = 0; x < up.Width; x++)
                {
                    float dx = x + 0.5f - px + slide, dy = y + 0.5f - py;
                    if (-dy > Lies) dy = -Lies + (dy + Lies) / limp;
                    int fx = (int)Math.Floor(px + c * dx + s * dy), fy = (int)Math.Floor(py - s * dx + c * dy);
                    if (fx < 0 || fy < 0 || fx >= up.Width || fy >= up.Height) continue;
                    var pixel = up[fx, fy];
                    if (pixel.A > 0) down[x, y] = pixel;
                }
            return down;
        }

        // ---- Between two poses that do not follow on: how many frames it takes, by how far the sword, the arms and the body
        // have to go, and each of them. ----

        public static int JointsBetween(GeneralPose from, int at, GeneralPose to, int then)
        {
            var a = PoseOf(from, at);
            var b = PoseOf(to, then);
            float far = 0;
            void By(float x, float y, float step) => far = Math.Max(far, Math.Abs(x - y) / step);
            By(a.Sword, b.Sword, 30);
            By(a.RaiseA, b.RaiseA, 6);
            By(a.RaiseB, b.RaiseB, 6);
            By(a.AheadA, b.AheadA, 5);
            By(a.AheadB, b.AheadB, 5);
            By(a.Stretch, b.Stretch, 0.06f);
            By(a.Lean, b.Lean, 4);
            By(a.StepA, b.StepA, 4);
            By(a.StepB, b.StepB, 4);
            By(a.Banner, b.Banner, 0.2f);
            return far <= 1 ? 0 : Math.Min(from == GeneralPose.Broken ? 8 : 5, (int)Math.Ceiling(far) - 1);
        }

        public static PixelImage DrawJoint(BossView view, GeneralPose from, int at, GeneralPose to, int then, int step, int steps, int phase)
        {
            float u = step / (float)(steps + 1);
            float wave = WaveOf(from, at) + (WaveOf(to, then) - WaveOf(from, at)) * u;
            return Render(view, Lerp(PoseOf(from, at), PoseOf(to, then), u * u * (3 - 2 * u)), step, wave, phase, null, out _);
        }
    }
}

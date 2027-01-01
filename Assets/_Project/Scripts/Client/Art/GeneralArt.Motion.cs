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
        // elbow in the picture: the rest of it ("behind", drawn before the body) comes out from behind his chest. "joined": in the
        // other views too, what is between the shoulder plate and the arm in the picture is filled behind him. ----

        static void DrawArm(PixelImage canvas, PixelImage image, Part[,] parts, Part part, Box box, BossView view, bool sword, (int X, int Y) at, (int X, int Y) to, float dim, bool behind = false, bool joined = false)
        {
            if (box.Empty) return;
            bool hidden = view == BossView.FrontSide && !sword;
            if (behind && (!hidden && !joined || to.X == 0 && to.Y == 0)) return;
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
            if (behind && !hidden)
            {
                // From under the plate to the elbow.
                Hidden((s1.X + (s1.X < 32 ? 3 : -3), s1.Y - 4), (e1.X - (e1.X - s1.X) * 0.15f, e1.Y - (e1.Y - s1.Y) * 0.15f));
                return;
            }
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
                (a, b) = ((a.X + at.X, a.Y + at.Y), (b.X + at.X, b.Y + at.Y));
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

        // His leg below the skirt: the foot carried ahead and up (or down), the shin leaning from where it comes out. hem: how
        // much of the step the thigh under the apron goes along with; the knee pushed ahead, and the heel (or the toe, under
        // nothing) off the floor.
        static void DrawLeg(PixelImage canvas, PixelImage image, Part[,] parts, Part part, Box box, float step, float rise, float dim, float hem = 0, float knee = 0, float heel = 0)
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
                int over = R(step * (hem + (1 - hem) * Math.Min(1, u * 1.15f)) + (foot ? 0 : knee * (float)Math.Sin(Math.PI * Math.Min(1, 0.2f + 0.8f * u))));
                for (int x = box.X0; x <= box.X1; x++)
                {
                    int tips = !foot || heel == 0 ? 0 : R(heel > 0 ? heel * Math.Max(0, 1 - (x - box.X0) / 7f) : -heel * Math.Max(0, (x - box.X0 - 2) / 7f));
                    if (from >= box.Y0 && from <= box.Y1 && parts[x, from] == part && image[x, from].A > 0 && canvas.Inside(x + Margin + over, y + Headroom - tips))
                        canvas[x + Margin + over, y + Headroom - tips] = dim < 1 ? image[x, from].Scale(dim) : image[x, from];
                }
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
                case GeneralPose.Broken: return Math.Max(0, Math.Min(BrokenHold, frame - BrokenFall)) / (float)BrokenHold * Round;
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

        // How he stands between his blows: one foot ahead of the other and his weight between them, the sword's point just off
        // the floor and, seen from ahead, out from his side. The blows start from Rest and come back to it as they always did.
        static Pose Stand => StandAt(0);

        static Pose StandAt(float bend)
        {
            var p = P().A(0, 2, -0.35f).B(0, 0.5f).Steps(3, -3).Blade(-57, 0.5f).Bends(bend);
            (p.Hem, p.Tread) = (0.3f, 0.5f);
            return p;
        }

        // A breath: the chest and the shoulders heave, his wrist keeps the sword's point where it is under them, and the ends
        // of his mane and the banner over him come down after it all.
        static Pose BreathPose(float u)
        {
            float Wave(float behind) => 0.5f - 0.5f * (float)Math.Cos(u * 2 * Math.PI - behind);
            float b = Wave(0), late = Wave(0.9f), last = Wave(1.5f);
            var p = Stand.A(1.3f * b, 2, -0.35f).B(1.2f * b, 0.5f + 0.5f * late).Blade(-57 - 4.2f * b, 0.5f).Bends(-1.1f * b, -0.9f * b);
            p.Stretch = 0.025f * b;
            return p.Heads(-2 * late).Hairs(0.8f * (b - last), 1.8f * last - 0.4f).Flies(1.5f - 3 * late);
        }

        // The floor one stride of two steps covers (tiles), walking and running: a foot down goes back under him as fast as
        // he goes ahead.
        public const float StrideTiles = Stride * 4 / 16, RunTiles = 2.2f;
        public const int WalkFrames = 16;
        const float Stride = 8;

        // A long stride. The heel of the foot behind comes up first, its knee leads it past the other shin, and the toes are up
        // as it reaches the floor; then his weight comes down on it, and he is up again as the other goes by. His chest is ahead
        // of his belt, the free arm swings against the leg on its side, and the sword hardly moves.
        static Pose StridePose(float u)
        {
            (float Step, float Lift, float Knee, float Heel) Foot(float at)
            {
                at -= (float)Math.Floor(at);
                if (at < 0.5f) return (Stride - 4 * Stride * at, 0, 0, at > 0.34f ? 3 * (at - 0.34f) / 0.16f : at < 0.03f ? -1 : 0);
                float v = (at - 0.5f) * 2;
                return (-Stride + 2 * Stride * v * v * (3 - 2 * v), 4 * (float)Math.Sin(Math.PI * Math.Min(1, v * 1.05f)), 5 * (float)Math.Sin(Math.PI * Math.Min(1, 0.15f + v)), v < 0.55f ? 3 * (1 - v / 0.55f) : -2 * (v - 0.55f) / 0.45f);
            }
            var (a, la, ka, ha) = Foot(u);
            var (b, lb, kb, hb) = Foot(u + 0.5f);
            float h = u * 2 - (float)Math.Floor(u * 2), dip = h < 0.2f ? Ease(0.35f + 0.65f * h / 0.2f) : 1 - Ease((h - 0.2f) / 0.5f) + (h > 0.85f ? 0.28f * (h - 0.85f) / 0.15f : 0);
            float sway = (float)Math.Sin(u * 2 * Math.PI), after = (float)Math.Cos(u * 4 * Math.PI - 1.8f);
            var p = P(lean: 2.5f, stretch: 0.02f - 0.03f * dip).Steps(a, b, la, lb).Legs(ka, ha, kb, hb)
                .A(0.8f - dip, 2 - 0.3f * a, -0.25f).B(1.2f - dip, 0.5f - 0.85f * b).Blade(-50 + 3 * sway + 4 * dip, 0.5f)
                .Bends(2.6f + 0.9f * dip, 0.5f * dip, 2.8f * dip).Heads(-3 + 4 * dip).Hairs(-1 + after, 1.2f - 1.4f * after).Flies(-3 + 5 * after);
            (p.Hem, p.Tread) = (0.4f, 0.5f);
            return p;
        }

        // The feet that come down on these frames of the walk.
        public static bool StepsDown(int frame) => frame == 0 || frame == WalkFrames / 2;

        // ---- Coming to a stand out of a walk: one last foot set down long, his chest carried on over it and come back past his
        // heels, and only then the other foot drawn up under him. Once for each foot ahead. ----

        public const int HaltFrames = 9;
        public const float HaltSeconds = 0.055f;

        // The first frame of the halt out of this far through a stride.
        public static int HaltOf(float stride) => stride >= 0.5f || stride < 0.06f ? 0 : HaltFrames;

        static Pose HaltPose(int frame)
        {
            bool near = frame < HaltFrames;
            float t = (frame % HaltFrames + 1) / (float)HaltFrames;
            // The feet: ahead and behind, whichever they are; at the end the near one is ahead.
            Pose Feet(Pose p, float ahead, float behind, float liftAhead = 0, float liftBehind = 0, float heel = 0)
            {
                p = near ? p.Steps(ahead, behind, liftAhead, liftBehind).Legs(0, 0, 0, heel) : p.Steps(behind, ahead, liftBehind, liftAhead).Legs(0, heel, 0, 0);
                p.Hem = 0.4f;
                return p;
            }
            var down = P(lean: 3).A(-1, 1, -0.3f).B(0, near ? 5 : -5).Blade(-46, 0.5f).Bends(4.5f, 1, 2.8f).Heads(3).Hairs(2, 1).Flies(8);
            var back = P(lean: -1).A(1, 3, -0.35f).B(1, near ? -2 : 2).Blade(-64, 0.5f).Bends(-3, -0.5f, 0.8f).Heads(2).Hairs(-2, 0).Flies(-6);
            return Keys(t,
                (0, StridePose(near ? 0.94f : 0.44f)),
                (0.25f, Feet(down, 8, -6, heel: 2.5f)),
                (0.55f, Feet(back, near ? 6 : 5, near ? -5 : 0, liftBehind: near ? 1.5f : 3)),
                (0.8f, near ? StandAt(1).Steps(4, -3).Flies(3).Hairs(1, 0) : StandAt(1).Steps(3, 1, 0, 2).Flies(3).Hairs(1, 0)),
                (1, Stand));
        }

        // ---- Turning where he stands. His eyes go first; then his waist, one foot the pivot and the other lifted round it, and
        // so on in turn as he goes from view to view, with the sword and the tail of his mane still pointing where he was; then
        // his weight comes down on the foot he has set the new way, the sword's point swings past and comes back. Once toward
        // his back as he is drawn, and once toward his face. ----

        public const int TurnSteps = 4, TurnSettles = 6, TurnWays = 1 + TurnSteps + TurnSettles;
        public const float SettleSeconds = 0.05f;

        static Pose TurnPose(int frame)
        {
            int way = frame < TurnWays ? 1 : -1, k = frame % TurnWays;
            if (k == 0) return StandAt(0.5f).Heads(2, 0, way);
            if (k <= TurnSteps)
            {
                // Lifted and carried round, set down; then the other.
                bool far = k <= 2, up = k % 2 == 1;
                float lift = up ? 3.2f : 0.6f;
                var p = Stand.A(1, 3, -0.3f).B(0.5f, -2 * way).Steps(far ? 2 : up ? 1 : 3, far ? up ? -0.5f : -3 : -2, far ? 0 : lift, far ? lift : 0)
                    .Legs(far || !up ? 0 : 2.5f, 0, far && up ? 2.5f : 0, 0).Blade(-44, 0.3f, -0.9f * way).Bends(1.5f, 0.6f, up ? 0.5f : 1.6f);
                return p.Heads(3, 0, 0.45f * way).Hairs(0, 1.5f, -1.1f * way).Flies(up ? 5 : 2);
            }
            float t = (k - TurnSteps) / (float)TurnSettles;
            return Keys(t,
                (0, Stand.Blade(-46, 0.3f, -0.8f * way).Hairs(0, 1.5f, -1 * way).Bends(1.5f, 0.6f, 1)),
                (0.3f, Stand.A(-1, 2, -0.35f).Blade(-50, 0.5f, 0.35f * way).Hairs(0, 0.5f, -0.45f * way).Bends(2.5f, 1, 2.8f).Heads(4).Flies(-7)),
                (0.6f, Stand.A(0, 2, -0.35f).Blade(-60, 0.6f, 0.45f * way).Hairs(0.5f, -0.5f, 0.2f * way).Bends(0.5f, 0, 1).Flies(4)),
                (1, Stand));
        }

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

        // ---- A blow felt while he stands: his chest knocked back over his heels with the shoulder it landed on folded in and his
        // chin pulled down, his feet where they were and his knees straight; stopped there a moment; then the weight of the
        // sword comes down late and pulls its point under his hand, and he is stiff again. ----

        static readonly float[] FlinchTimes = { 0.03f, 0.05f, 0.06f, 0.05f, 0.05f, 0.05f, 0.05f, 0.06f };
        public static int FlinchFrames => FlinchTimes.Length;
        // All of it, and how far into it he is thrown back: felt again on his way up he goes back to there.
        public const float FlinchSeconds = 0.4f, FlinchBack = 0.06f;

        public static int FlinchAt(float since)
        {
            for (int f = 0; f < FlinchTimes.Length; f++)
                if ((since -= FlinchTimes[f]) < 0) return f;
            return FlinchTimes.Length - 1;
        }

        static Pose FlinchPose(int frame)
        {
            Pose Back(float bend, float fold, float nod, float cock, float raise, float ahead, float sword) =>
                Stand.A(raise, ahead, -0.9f).B(raise + 1, 2, -0.3f).Blade(sword, 1).Bends(bend, fold).Heads(nod, cock);
            switch (frame)
            {
                case 0: return Back(-5, 2, 10, -5, 2, 5, -42).Hairs(3.5f, 1).Flies(8);
                case 1: return Back(-8, 3.2f, 18, -9, 4, 8, -30).Hairs(4, 2).Flies(13);
                case 2: return Back(-8, 3.2f, 18, -9, 4, 8, -34).Hairs(1, 2).Flies(9);
                case 3: return Back(-7, 2.8f, 16, -8, 2, 7, -58).Hairs(-2, 1).Flies(1);
                case 4: return Back(-4.5f, 2, 11, -5, 0, 5, -78).Hairs(-3, 0).Flies(-6);
                case 5: return Back(-1.5f, 1, 6, -2, -0.5f, 3, -72).Hairs(-1.5f, -0.5f).Flies(-5);
                case 6: return StandAt(1).A(0, 2, -0.5f).Blade(-50, 0.6f).Heads(3).Hairs(1, 0).Flies(3);
                default: return StandAt(0.5f).Blade(-60, 0.5f).Heads(1).Hairs(0.5f, 0).Flies(1);
            }
        }

        // ---- What he does standing about: the sword's point rapped twice on the floor, calling a rank to order; a wave of the
        // free hand to bring up men who are not there, held out a while for them, and let fall from the elbow; or his head
        // jerked to a side to glare at somebody, and again further. ----

        public const int HabitFrames = 22, HabitKinds = 3;

        static Pose HabitPose(int frame)
        {
            float t = (frame % HabitFrames) / (float)(HabitFrames - 1);
            switch (frame / HabitFrames)
            {
                case 0:
                {
                    var up = StandAt(-1).A(5, 4, -0.35f).B(1, 0.5f).Blade(-36, 0.5f).Heads(-2).Hairs(0, -0.5f);
                    var raps = StandAt(2).A(-1, 3, -0.35f).B(0, 0.5f).Blade(-64, 0.5f).Heads(5).Hairs(1, 1).Flies(3);
                    return Keys(t, (0, Stand), (0.2f, up), (0.3f, raps), (0.45f, up.A(3, 4, -0.35f).Blade(-44, 0.5f)), (0.55f, raps),
                        (0.8f, StandAt(1).A(-0.5f, 3, -0.35f).Blade(-61, 0.5f).Heads(4)), (1, Stand));
                }
                case 1:
                {
                    var out_ = StandAt(1).B(15, 9, -0.6f).Hairs(-0.5f, 0);
                    var calls = StandAt(-1.5f).B(21, 2, -0.1f).Heads(-5).Hairs(1, 1).Flies(-3);
                    // The elbow comes down to his side with the hand still up before it, then the hand.
                    return Keys(t, (0, Stand), (0.2f, out_), (0.3f, calls), (0.42f, out_), (0.52f, calls),
                        (0.62f, StandAt(1.5f).B(13, 10, -0.5f).Heads(2)),
                        (0.74f, StandAt(1.5f).B(9, 7, -0.3f).Heads(4)),
                        (0.84f, StandAt(1).B(4, 6, -0.1f).Heads(3)),
                        (0.93f, StandAt(0.3f).B(-1, -0.5f).Heads(1)),
                        (1, Stand));
                }
                default:
                {
                    // Quick there, and still: only the grip on the sword tightens.
                    var glares = StandAt(1.5f).Heads(6, 11).Hairs(-2, 1);
                    var further = StandAt(2.5f).Heads(8, 19).A(1, 3, -0.4f).Blade(-50, 0.6f).Hairs(-2, 1).Flies(2);
                    return Keys(t, (0, Stand), (0.1f, glares), (0.17f, glares.Hairs(1, 0)), (0.38f, glares.Hairs(0, 0)), (0.45f, further), (0.52f, further.Hairs(1.5f, 0)),
                        (0.78f, further.Hairs(0, 0)), (0.92f, StandAt(0.5f).Heads(1, -2).Hairs(1, 1)), (1, Stand));
                }
            }
        }

        // ---- The end: knocked back, he catches himself and would give one last order. His knees shake under the sword before it
        // is up to his belt, and before the arm is out straight the wrist gives and the point drops. Nobody answers. His knees
        // go, the banner leans over on his back, the sword is out of his hand and the hand gropes along the floor for it; it
        // slides from under him, the elbow and the shoulder go after it, and he falls on his face, his hair and the banner
        // coming down over him. ----

        public const int FallFrames = 39;
        // The frames the last order is as far up as it gets, his knees come down on, he starts over on, and comes down on his face.
        public const int FallPoints = 15, FallKneels = 23, FallGoes = 28, FallSlumps = 34;
        // The frame the sword is out of his hand.
        const int FallDrops = 22;

        public static float FallSeconds(int frame) => frame >= FallPoints && frame < FallPoints + 3 ? 0.09f : frame >= FallKneels && frame < FallGoes ? 0.085f : 0.06f;

        static Pose FallPose(int frame)
        {
            Pose Feet(Pose p, float a, float b)
            {
                p = p.Steps(a, b);
                (p.Hem, p.Dropped) = (0.3f, frame >= FallDrops);
                return p;
            }
            Pose Kneels(float bend, float nod, float fold) => Feet(P(-60, lean: 6, stretch: -0.24f, drop: 8).Bends(bend, fold).Heads(nod), 4, -4);
            var p = Keys(frame,
                (0, Rest),
                (3, Feet(P(-25, lean: -5, shove: -3).A(6, 2).B(9, -3, 0.2f).Bends(-6, 2).Heads(8).Hairs(3, 1).Flies(16), -1, -5)),
                (7, Feet(P(-64, lean: 3, stretch: -0.05f).A(-1, 5).B(1, 5, 0.3f).Bends(4, 1, 3).Heads(12).Hairs(-2, 0).Flies(-10), 3, -4)),
                // The arm drags the sword up as far as it will go.
                (12, Feet(P(-22, lean: 1, stretch: -0.02f).A(8, 8).B(1, 3, 0.4f).Bends(2, 1, 2).Heads(2).Flies(3), 3, -4)),
                (FallPoints, Feet(P(-14, lean: 2, stretch: -0.03f).A(9, 10).B(1, 3, 0.4f).Bends(3, 1, 2.5f).Heads(4).Flies(-4), 3, -4)),
                (FallPoints + 2, Feet(P(-58, lean: 3, stretch: -0.05f).A(6, 11).B(0, 3, 0.3f).Bends(4, 2, 3).Heads(10).Flies(-7), 3, -4)),
                (FallPoints + 5, Feet(P(-72, lean: 4, stretch: -0.08f).A(0, 9).B(-1, 3, 0.2f).Bends(5, 2, 4).Heads(16).Flies(-14), 3, -4)),
                // Down on his knees, the hand on the floor where the sword was; lifted, and put down further off.
                (FallKneels, Kneels(4, 18, 2).A(-7, 9).B(-3, 4).Hairs(-2, 2).Flies(-30)),
                (FallKneels + 1.5f, Kneels(5, 22, 3).A(-3, 12).B(-5, 3).Hairs(1, 0).Flies(-24)),
                (FallKneels + 3, Kneels(6, 22, 3).A(-7, 15).B(-5, 3).Flies(-27)),
                // The hand slides away, the elbow after it, and the shoulder.
                (FallGoes, Kneels(7, 24, 2).A(-7, 19).B(-5, 2).Flies(-27)),
                (FallGoes + 3, Feet(P(-60, lean: 4, stretch: -0.16f, drop: 6).A(2, 15).B(2, 6).Bends(3, 10, 3).Heads(6).Hairs(-3, 2).Flies(-24), 3, -3)),
                (FallSlumps, Feet(P(-60, lean: 3, stretch: -0.1f, drop: 5).A(10, 8, 0.2f).B(6, 7, 0.1f).Bends(5, 1).Heads(14).Hairs(-4, 2).Flies(-16), 3, -3)),
                (FallSlumps + 2, Feet(P(-60, lean: 3, stretch: -0.12f, drop: 5).A(10, 8, 0.2f).B(6, 7, 0.1f).Bends(3, 1).Heads(8).Hairs(3, -1).Flies(4), 3, -3)),
                (FallFrames - 1, Feet(P(-60, lean: 3, stretch: -0.12f, drop: 5).A(10, 8, 0.2f).B(6, 7, 0.1f).Bends(3, 1).Heads(8).Flies(12), 3, -3)));
            p.Dropped = frame >= FallDrops;
            // His knees shake under it, and the point with them.
            if (frame > 7 && frame < FallPoints + 2)
            {
                bool even = frame % 2 == 0;
                p.Sink += even ? 1 : 0;
                p.KneeA += even ? 2 : -1;
                p.KneeB += even ? -1 : 2;
                p.Sword += even ? 3 : -3;
            }
            return p;
        }

        // How far he has gone over about his knees (degrees): his hips begin it, then all the weight of his shoulders and head,
        // and once off the floor.
        static float Topples(int frame)
        {
            if (frame < FallGoes) return 0;
            if (frame == FallSlumps) return 88;
            if (frame > FallSlumps) return 84;
            float u = (frame - FallGoes + 1) / (float)(FallSlumps - FallGoes + 1);
            return 88 * (float)Math.Pow(u, 2.4);
        }

        // Seen from the front or from behind he sinks to the side of his sword, so the way he falls is seen.
        static PixelImage DrawFall(BossView view, int frame, int phase)
        {
            bool turns = frame >= FallKneels - 2 && (view == BossView.Front || view == BossView.Back);
            var seen = !turns ? view : view == BossView.Front ? BossView.FrontSide : BossView.BackSide;
            var image = Toppled(Render(seen, GeneralPose.Fall, frame, phase, out _), frame);
            if (frame >= FallDrops) DrawDropped(image, frame, phase == 3, Math.Min(1, (frame - FallDrops + 1) / 3f));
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
            float limp = frame <= FallSlumps ? 1 : Math.Max(0.3f, 1 - 0.25f * (frame - FallSlumps));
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
            // Back into how he stands his feet are not seen to jump.
            float foot = to == GeneralPose.Idle || to == GeneralPose.Habit ? 1.6f : 4;
            By(a.StepA, b.StepA, foot);
            By(a.StepB, b.StepB, foot);
            By(a.Bend, b.Bend, 3);
            By(a.Nod, b.Nod, 9);
            By(a.Sink, b.Sink, 2);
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

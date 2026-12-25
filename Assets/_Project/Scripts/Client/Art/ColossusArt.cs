using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What the royal colossus is doing (EB3, Docs/EndgameBosses.md 2.4, Docs/EndgameBossConcepts.md E2). Each attack is
    // a wind-up of the whole body (named first) and the blow out of it (named second).
    enum ColossusPose
    {
        // The arms go round with the hands on the floor, a tick at a time.
        Idle,
        Hurt,
        Roar,
        // Before the fight: head hung, arms hanging, the clock stopped.
        Chained,
        // The entrance: the eyes light, the head comes up, the arms are torn loose and set on the clock.
        Enter,
        // The hour bell: drawn in with the arms together, then the whole body rings.
        BellGather,
        BellRing,
        // The arm slam: one arm lifted high and tipped over, then brought down along the mark.
        SlamRaise,
        SlamDrop,
        // The cog shot: the chest drawn back with its gears racing, then thrust out.
        CogAim,
        CogShoot,
        // Winding back: the hands tremble and the key strains, then everything runs the other way.
        WindTremble,
        WindTurn,
        // The bell of noon: both arms brought up to twelve, then six strokes of the bell.
        NoonGather,
        NoonToll,
        // The time stop: wound slowly back in the grey, then the hands let go, and the steam after.
        StopWind,
        StopSweep,
        // The spring runs out: the arms sag to six, the eyes go out.
        Die,
        // One of its two finishers turned against it: run down in a lurch, and hanging there heaving steam.
        Broken,
    }

    // The royal colossus (2026-12-22): the trunk, head and shoulder plates of the picture (ColossusArt.Rows.cs) stood in
    // a collar of cogs in the floor, with what turns drawn by the code: the clock in its chest, the key in its back, and
    // the arms, which are the hands of the clock. An arm is its own picture for each of 48 ways round and its lift, so
    // that WorldView can turn it with the hand on the floor without a new picture of the body. Seen only from the front.
    static partial class ColossusArt
    {
        public const int Width = 160;
        public const int Height = 132;
        // Rows under the middle of the collar; WorldView stands the picture on this row.
        public const int Floor = 30;
        public const int BodyHeight = 92;
        public const int ArmSize = 176;
        public const int Turns = 48;
        // The dial in the chest and the shoulders, on the drawing's dots.
        const float DialX = 83.5f, DialY = 58.5f;
        const int OffX = 4, OffY = 20;
        const int Base = Height - Floor;

        static readonly Rgba Black = new Rgba(0, 0, 12);
        static readonly Rgba Navy = new Rgba(24, 34, 48);
        static readonly Rgba[] Bronze =
        {
            new Rgba(10, 12, 26), new Rgba(30, 34, 46), new Rgba(92, 44, 38), new Rgba(142, 68, 46), new Rgba(210, 122, 66), new Rgba(252, 224, 138),
        };
        static readonly Rgba[] Brass =
        {
            new Rgba(38, 24, 26), new Rgba(84, 54, 34), new Rgba(138, 96, 44), new Rgba(201, 162, 74), new Rgba(240, 208, 120), new Rgba(255, 246, 200),
        };
        static readonly Rgba Patina = new Rgba(79, 143, 126);
        static readonly Rgba Gold = new Rgba(255, 214, 96);
        static readonly Rgba Eye = new Rgba(110, 226, 255);
        static readonly Rgba Steel = new Rgba(86, 110, 136);

        // Where an arm points: round from the east (degrees), up from the floor, how much of that is its own rather than
        // the hand's on the floor, and whether the round is measured from the way it faces.
        public struct Reach
        {
            public float Turn, Lift, Own;
            public bool Aimed;
        }

        struct Pose
        {
            public float Rise, Lean, Bow, Eyes, Heat, Shake, Key, Gear, Steam, Pads, Dim;
            public Reach Left, Right;
        }

        static Reach Own(float turn, float lift, float own = 1, bool aimed = false) => new Reach { Turn = turn, Lift = lift, Own = own, Aimed = aimed };

        static Pose P(float rise = 0, float lean = 0, float bow = 0, float eyes = 0.8f, float heat = 0, float shake = 0, float key = 0, float gear = 0, float steam = 0,
            float pads = 0, float dim = 0, Reach left = default, Reach right = default) => new Pose
            {
                Rise = rise, Lean = lean, Bow = bow, Eyes = eyes, Heat = heat, Shake = shake, Key = key, Gear = gear, Steam = steam, Pads = pads, Dim = dim, Left = left, Right = right,
            };

        static float L(float a, float b, float u) => a + (b - a) * u;

        static Reach Lerp(Reach a, Reach b, float u) => new Reach
        {
            // An arm that was following its hand starts its own way from where that way ends.
            Turn = a.Own <= 0 ? b.Turn : b.Own <= 0 ? a.Turn : L(a.Turn, b.Turn, u), Lift = L(a.Lift, b.Lift, u), Own = L(a.Own, b.Own, u), Aimed = a.Own > b.Own ? a.Aimed : b.Aimed,
        };

        static Pose Lerp(Pose a, Pose b, float u) => new Pose
        {
            Rise = L(a.Rise, b.Rise, u), Lean = L(a.Lean, b.Lean, u), Bow = L(a.Bow, b.Bow, u), Eyes = L(a.Eyes, b.Eyes, u), Heat = L(a.Heat, b.Heat, u), Shake = L(a.Shake, b.Shake, u),
            Key = L(a.Key, b.Key, u), Gear = L(a.Gear, b.Gear, u), Steam = L(a.Steam, b.Steam, u), Pads = L(a.Pads, b.Pads, u), Dim = L(a.Dim, b.Dim, u),
            Left = Lerp(a.Left, b.Left, u), Right = Lerp(a.Right, b.Right, u),
        };

        // A movement: how long each frame is shown, the frame the blow lands on, and the stages, each so many frames
        // from the last pose to its own (hard: gathering speed, for what falls).
        sealed class Motion
        {
            public Pose[] Frames;
            public float Seconds;
            public int Strike;
        }

        static Motion Make(float seconds, int strike, Pose from, params (int Frames, bool Hard, Pose To)[] stages)
        {
            var frames = new List<Pose>();
            foreach (var (count, hard, to) in stages)
            {
                for (int i = 1; i <= count; i++)
                {
                    float u = i / (float)count;
                    frames.Add(Lerp(from, to, hard ? u * u : u * u * (3 - 2 * u)));
                }
                from = to;
            }
            return new Motion { Frames = frames.ToArray(), Seconds = seconds, Strike = strike };
        }

        static readonly Pose Rest = P();
        static readonly Pose Hung = P(-5, 0, 9, eyes: 0, pads: -3, dim: 0.35f, left: Own(262, -30), right: Own(278, -30));
        static readonly Pose Drawn = P(-3, 0, 3, eyes: 1, heat: 0.6f, pads: 3, left: Own(300, 20, 0.6f), right: Own(240, 20, 0.6f));
        static readonly Pose Raised = P(3, -3, -1, eyes: 1, heat: 0.3f, pads: 2, right: Own(0, 82, 1, true));
        static readonly Pose Slammed = P(-5, 3, 5, eyes: 1, heat: 0.3f, steam: 0.4f, pads: -2, right: Own(0, -12, 1, true));
        static readonly Pose Aiming = P(2, -4, 1, eyes: 1, heat: 0.9f, gear: 0.8f, pads: 1);
        static readonly Pose Shot = P(-1, 5, -1, eyes: 1, heat: 1, gear: 1.1f, steam: 0.5f, pads: -1);
        static readonly Pose Strained = P(-2, 0, 4, eyes: 1, heat: 0.4f, shake: 1, key: -0.15f, gear: 0.1f, pads: 3);
        static readonly Pose Noon = P(5, 0, -3, eyes: 1, heat: 1, gear: 0.5f, pads: 5, left: Own(90, 58), right: Own(90, 66));
        static readonly Pose Struck = P(1, 0, 1, eyes: 1, heat: 1, shake: 1, gear: 0.5f, pads: 2, left: Own(90, 52), right: Own(90, 60));
        static readonly Pose Wound = P(-3, 0, 5, eyes: 0.25f, heat: 0.15f, shake: 0.5f, key: -1.2f, gear: -0.7f, pads: 2, dim: 0.4f);
        static readonly Pose Slumped = P(-8, 0, 10, eyes: 0.25f, steam: 0.5f, pads: -4, key: 0.4f, gear: 0.6f, dim: 0.2f, left: Own(266, -34), right: Own(274, -34));
        static readonly Pose Vent = P(-6, 0, 7, eyes: 0.4f, steam: 1, pads: -3, key: -1f, gear: 1);

        static readonly Dictionary<ColossusPose, Motion> Motions = new Dictionary<ColossusPose, Motion>
        {
            [ColossusPose.Idle] = Make(0.25f, 0, Rest, (4, false, P(1, 0, 0, key: 0.25f, gear: 0.25f)), (4, false, P(0, 0, 0, key: 0.5f, gear: 0.5f))),
            [ColossusPose.Hurt] = Make(0.06f, 0, P(-2, -4, 3, eyes: 0.2f, shake: 1), (5, false, Rest)),
            [ColossusPose.Roar] = Make(0.07f, 6, Rest, (6, false, P(-4, 0, 6, eyes: 1, heat: 0.4f, pads: 3, left: Own(235, 0), right: Own(305, 0))),
                (4, true, P(5, 0, -4, eyes: 1, heat: 1, shake: 1, steam: 0.6f, pads: 5, left: Own(160, 42), right: Own(20, 42))),
                (6, false, P(4, 0, -4, eyes: 1, heat: 1, shake: 1, steam: 1, gear: 1.5f, pads: 5, left: Own(155, 45), right: Own(25, 45)))),
            [ColossusPose.Chained] = Make(0.3f, 0, Hung, (3, false, P(-4, 0, 9, eyes: 0, pads: -3, dim: 0.35f, left: Own(262, -30), right: Own(278, -30))), (3, false, Hung)),
            [ColossusPose.Enter] = Make(0.09f, 9, Hung,
                (4, false, P(-5, 0, 9, eyes: 0.9f, shake: 0.4f, pads: -3, dim: 0.2f, left: Own(262, -30), right: Own(278, -30))),
                (6, false, P(-1, 0, 1, eyes: 1, heat: 0.3f, shake: 1, key: 0.3f, gear: 0.2f, pads: 1, left: Own(230, -5), right: Own(310, -5))),
                (4, true, P(5, 0, -4, eyes: 1, heat: 1, shake: 1, key: 1, gear: 0.8f, steam: 0.8f, pads: 5, left: Own(165, 45), right: Own(15, 45))),
                (4, false, P(3, 0, -3, eyes: 1, heat: 0.7f, key: 1.5f, gear: 1.2f, steam: 0.6f, pads: 3, left: Own(165, 40), right: Own(15, 40))),
                (6, false, P(0, 0, 0, key: 2, gear: 1.5f))),
            [ColossusPose.BellGather] = Make(0.1f, 0, Rest, (8, false, Drawn)),
            [ColossusPose.BellRing] = Make(0.07f, 1, Drawn, (2, true, P(4, 0, -3, eyes: 1, heat: 1, shake: 1, pads: 4, left: Own(200, 10, 0.5f), right: Own(340, 10, 0.5f))),
                (4, false, P(2, 0, -1, eyes: 1, heat: 0.7f, shake: 1, pads: 2)), (5, false, Rest)),
            [ColossusPose.SlamRaise] = Make(0.1f, 0, Rest, (8, false, Raised)),
            [ColossusPose.SlamDrop] = Make(0.05f, 2, Raised, (3, true, Slammed), (5, false, P(-4, 2, 4, eyes: 1, steam: 0.7f, pads: -1, right: Own(0, -10, 1, true))),
                (5, false, P(right: Own(0, 20, 0.5f, true))), (4, false, Rest)),
            [ColossusPose.CogAim] = Make(0.1f, 0, Rest, (8, false, Aiming)),
            [ColossusPose.CogShoot] = Make(0.05f, 1, Aiming, (2, true, Shot), (5, false, P(-1, 4, 0, eyes: 1, heat: 0.7f, gear: 1.4f, steam: 0.8f)), (5, false, P(gear: 1.5f))),
            [ColossusPose.WindTremble] = Make(0.09f, 0, Rest, (10, false, Strained)),
            [ColossusPose.WindTurn] = Make(0.06f, 1, Strained, (3, true, P(3, 0, -2, eyes: 1, heat: 0.8f, key: -0.8f, gear: -0.6f, steam: 0.7f, pads: 2)), (8, false, P(key: -2, gear: -1.5f))),
            [ColossusPose.NoonGather] = Make(0.12f, 0, Rest, (6, false, P(-3, 0, 4, eyes: 1, heat: 0.3f, pads: 1, left: Own(110, 0), right: Own(70, 0))), (12, false, Noon)),
            // One stroke of the bell; WorldView shows it again for each.
            [ColossusPose.NoonToll] = Make(0.06f, 1, Noon, (2, true, Struck), (6, false, Noon)),
            [ColossusPose.StopWind] = Make(0.14f, 0, Rest, (18, false, Wound)),
            [ColossusPose.StopSweep] = Make(0.06f, 1, Wound, (2, true, P(6, 0, -4, eyes: 1, heat: 1, shake: 1, key: 0, gear: 0.6f, pads: 5)), (5, false, P(5, 0, -3, eyes: 1, heat: 1, shake: 1, key: 1, gear: 1.2f, pads: 4)),
                (4, true, Vent), (7, false, Vent), (6, false, Rest)),
            [ColossusPose.Die] = Make(0.11f, 0, P(2, -3, -2, eyes: 1, heat: 1, shake: 1, left: Own(170, 25), right: Own(10, 25)),
                (6, false, P(1, 2, -1, eyes: 0.6f, heat: 0.8f, shake: 1, key: 1, gear: 1.5f, steam: 0.7f, left: Own(200, 10), right: Own(340, 10))),
                (8, false, P(-3, 0, 4, eyes: 0.8f, heat: 0.5f, shake: 0.5f, key: 1.6f, gear: 2.4f, steam: 1, pads: -2, left: Own(235, -10), right: Own(305, -10))),
                (8, false, P(-8, 0, 11, eyes: 0.3f, heat: 0.2f, key: 1.8f, gear: 2.7f, steam: 0.5f, pads: -5, dim: 0.2f, left: Own(268, -35), right: Own(272, -35))),
                (4, false, P(-9, 0, 12, eyes: 0, key: 1.8f, gear: 2.7f, pads: -5, dim: 0.45f, left: Own(269, -36), right: Own(271, -36)))),
            [ColossusPose.Broken] = Make(0.09f, 0, P(2, -3, -2, eyes: 1, heat: 0.8f, shake: 1, left: Own(190, 20), right: Own(350, 20)),
                (3, true, P(-6, 3, 7, eyes: 0.6f, heat: 0.4f, shake: 1, steam: 0.8f, pads: -4, gear: 0.3f, left: Own(240, -20), right: Own(300, -20))), (4, true, Slumped),
                // From BrokenFall on over and over: a breath of steam, and its head down again.
                (5, false, P(-6, 0, 8, eyes: 0.4f, steam: 1, pads: -2, key: 0.4f, gear: 0.6f, dim: 0.12f, left: Own(264, -32), right: Own(276, -32))), (9, false, Slumped)),
        };
        public const int BrokenFall = 7;

        public static int FramesOf(ColossusPose pose) => Motions[pose].Frames.Length;
        public static float FrameSeconds(ColossusPose pose) => Motions[pose].Seconds;
        public static int StrikeFrame(ColossusPose pose) => Motions[pose].Strike;
        public static float LengthOf(ColossusPose pose) => FramesOf(pose) * FrameSeconds(pose);
        public static int FrameAt(ColossusPose pose, float progress) => Math.Max(0, Math.Min(FramesOf(pose) - 1, (int)(progress * FramesOf(pose))));

        // The wind-up and blow of its attacks by their names on the sheet; false for the hands, which only turn.
        public static bool PosesOf(string attack, out ColossusPose windUp, out ColossusPose blow)
        {
            (windUp, blow) = attack switch
            {
                "hour_bell" => (ColossusPose.BellGather, ColossusPose.BellRing),
                "arm_slam" => (ColossusPose.SlamRaise, ColossusPose.SlamDrop),
                "cog_shot" => (ColossusPose.CogAim, ColossusPose.CogShoot),
                "wind_back" => (ColossusPose.WindTremble, ColossusPose.WindTurn),
                "noon_bell" => (ColossusPose.NoonGather, ColossusPose.NoonToll),
                "time_stop" => (ColossusPose.StopWind, ColossusPose.StopSweep),
                _ => (ColossusPose.Idle, ColossusPose.Idle),
            };
            return blow != ColossusPose.Idle;
        }

        public static Reach ArmOf(ColossusPose pose, int frame, bool right) => right ? PoseOf(pose, frame).Right : PoseOf(pose, frame).Left;

        static Pose PoseOf(ColossusPose pose, int frame)
        {
            var frames = Motions[pose].Frames;
            return frames[Math.Max(0, Math.Min(frames.Length - 1, frame))];
        }

        static int Jolt(Pose p, int frame) => p.Shake > 0.3f ? (frame % 2 == 0 ? 1 : -1) : 0;

        // Where a shoulder stands from the foot of the picture (dots, up is plus): 0 the hour arm (its right shoulder, on
        // the left of the screen), 1 the minute arm, 2 the second hand behind the back.
        public static (int X, int Y) Shoulder(ColossusPose pose, int frame, int hand)
        {
            var p = PoseOf(pose, frame);
            int x = OffX + (int)Math.Round(p.Lean) + Jolt(p, frame), y = OffY - (int)Math.Round(p.Rise);
            var (sx, sy) = hand == 0 ? (45, 48) : hand == 1 ? (110, 43) : (79, 34);
            if (hand < 2) y -= (int)Math.Round(p.Pads);
            return (x + sx - Width / 2, Base - (y + sy));
        }

        // ---- The body. ----

        static readonly Dictionary<string, PixelImage> Pieces = new Dictionary<string, PixelImage>();

        static PixelImage Piece(string name)
        {
            if (Pieces.TryGetValue(name, out var known)) return known;
            var image = PixelImage.FromRows(Palette, name switch { "Torso" => TorsoRows, "Head" => HeadRows, "PadL" => PadLRows, _ => PadRRows });
            // Verdigris where the wet has stood: a few patches along the lower edges, only on the lit bronze.
            int salt = name.Length * 7 + name[name.Length - 1];
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0 || c.R < c.B + 20) continue;
                    if (Green(x, y, salt, 0.66f) && c.R < 200) image[x, y] = c.Mix(Patina.Scale(0.45f + c.R / 420f), 0.7f);
                }
            Pieces[name] = image;
            return image;
        }

        // Verdigris grows in soft-edged patches: smooth noise over a few dots, ragged by a little of its own at the edge.
        static bool Green(float x, float y, int salt, float from, float size = 6)
        {
            float u = x / size + 50, v = y / (size * 0.75f) + 50;
            int i = (int)u, j = (int)v;
            float fx = u - i, fy = v - j;
            float N(int a, int b) => PixelNoise.Value(a, b, salt);
            float smooth = L(L(N(i, j), N(i + 1, j), fx), L(N(i, j + 1), N(i + 1, j + 1), fx), fy);
            return smooth + (PixelNoise.Value((int)x + 200, (int)y + 200, salt + 1) - 0.5f) * 0.12f > from;
        }

        // The phase as drawn: 1 the clock whole, 2 its seams lit, 3 the glass broken over the spring, 4 the spring beating.
        public static PixelImage Draw(ColossusPose pose, int frame, int phase)
        {
            var p = PoseOf(pose, frame);
            var image = new PixelImage(Width, Height);
            int x = OffX + (int)Math.Round(p.Lean) + Jolt(p, frame), y = OffY - (int)Math.Round(p.Rise);
            int pads = (int)Math.Round(p.Pads), bow = (int)Math.Round(p.Bow);
            Collar(image, false, p.Gear);
            Key(image, x + 78, y + 27, p.Key);
            Put(image, Piece("Torso"), x + TorsoX, y + TorsoY);
            Dial(image, x + DialX, y + DialY, p, phase);
            Put(image, Piece("PadL"), x + PadLX, y + PadLY - pads);
            Put(image, Piece("PadR"), x + PadRX, y + PadRY - pads);
            Put(image, Piece("Head"), x + HeadX, y + HeadY + bow);
            Crown(image, x + 78, y + 16 + bow);
            Eyes(image, x, y + bow, p.Eyes, phase);
            if (phase >= 2) Seams(image, x, y, pads, phase);
            Collar(image, true, p.Gear);
            if (p.Dim > 0.02f) Dim(image, p.Dim);
            if (p.Steam > 0.05f) Steam(image, x, y - pads, p.Steam, frame);
            return image;
        }

        // What goes into the floor is cut off at the collar's front lip.
        static void Put(PixelImage image, PixelImage piece, int atX, int atY)
        {
            for (int y = 0; y < piece.Height; y++)
                for (int x = 0; x < piece.Width; x++)
                {
                    if (piece[x, y].A == 0 || !image.Inside(atX + x, atY + y)) continue;
                    float dx = (atX + x - Width / 2) / 46f;
                    if (atY + y > Base + 13 * Math.Sqrt(Math.Max(0, 1 - dx * dx))) continue;
                    image[atX + x, atY + y] = piece[x, y];
                }
        }

        // The cogs it stands in, one ring inside another, turning against each other: the far half drawn before the body,
        // the near half over its waist.
        static void Collar(PixelImage image, bool near, float gear)
        {
            for (int y = Base - 24; y < Math.Min(Height, Base + 28); y++)
                for (int x = 0; x < Width; x++)
                {
                    float dx = x - Width / 2 + 0.5f, dy = (y - Base) / 0.36f;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > 66 || (y >= Base) != near && r > 27) continue;
                    if (r <= 27)
                    {
                        // The dark below.
                        if (!near) image[x, y] = r > 24 ? Brass[0] : Black;
                        continue;
                    }
                    float round = (float)(Math.Atan2(dy, dx) / (Math.PI * 2));
                    float light = -dx * 0.012f - dy * (near ? -0.003f : 0.003f) + 0.5f;
                    Rgba c;
                    if (r < 43)
                    {
                        float a = round * 18 - gear * 5;
                        bool tooth = a - Math.Floor(a) < 0.55f;
                        int tone = r < 29 ? 4 : r > 38 && !tooth ? 0 : r > 41.5f ? 0 : r > 32 && r < 34 ? 1 : light > 0.8f ? 4 : light > 0.4f ? 3 : 2;
                        c = Bronze[tone];
                    }
                    else
                    {
                        float a = round * 26 + gear * 4;
                        bool tooth = a - Math.Floor(a) < 0.55f;
                        if (r > 60 && !tooth) continue;
                        float rivet = round * 12 + gear * 4 * 12 / 26f;
                        rivet = Math.Abs(rivet - (float)Math.Round(rivet));
                        int tone = r < 44.5f ? 0 : r < 47 ? 4 : r > 57 && r < 58.6f ? 1 : light > 0.95f ? 4 : light > 0.3f ? 3 : 2;
                        if (r > 50 && r < 54 && rivet < 0.05f) tone = 5;
                        c = Brass[tone];
                    }
                    if (Green(x + 300 * (near ? 1 : 0), dy, 91, 0.7f, 9)) c = c.Mix(Patina.Scale(0.8f), 0.5f);
                    image[x, y] = c;
                }
            if (!near) return;
            // The thickness of its near edge.
            for (int x = 0; x < Width; x++)
                for (int y = Height - 5; y > Base; y--)
                {
                    if (image[x, y].A == 0) continue;
                    for (int d = 1; d <= 4 && y + d < Height; d++) image[x, y + d] = d == 4 ? Black : Brass[d == 1 ? 2 : 1];
                    break;
                }
        }

        // The great key in its back, its two flat loops standing out behind the neck and over the shoulders, turning (seen
        // edge on, then flat). Darker than the body, so it stays behind it.
        static void Key(PixelImage image, int cx, int cy, float turns)
        {
            float wide = Math.Max(0.14f, Math.Abs((float)Math.Cos(turns * Math.PI * 2)));
            float half = 19 * wide;
            for (int side = -1; side <= 1; side += 2)
                for (int y = -16; y <= 16; y++)
                    for (int x = -48; x <= 48; x++)
                    {
                        float dx = (x - side * (half + 6 * wide)) / half, dy = y / (13f - 3f * Math.Min(1, Math.Abs(x) / 44f));
                        float r = (float)Math.Sqrt(dx * dx + dy * dy);
                        float hx = (x - side * (half + 11 * wide)) / (half * 0.42f), hy = dy / 0.42f;
                        float h = half < 6 ? 9 : (float)Math.Sqrt(hx * hx + hy * hy);
                        if (r > 1 || h < 1) continue;
                        int tone = r > 0.9f || h < 1.25f ? 0 : dy < -0.5f ? 4 : dy < -0.1f ? 3 : dy > 0.55f ? 1 : 2;
                        var c = Bronze[Math.Max(0, tone)].Mix(Brass[Math.Max(0, tone)], 0.35f);
                        if (tone > 0 && Green(x, y, 17, 0.66f)) c = c.Mix(Patina.Scale(0.6f), 0.6f);
                        if (image.Inside(cx + x, cy + y)) image[cx + x, cy + y] = c.Scale(0.62f);
                    }
        }

        // The rusted crown of the old kingdom, riveted round the helm: its band bows down before the brow, five points up.
        static void Crown(PixelImage image, int cx, int y)
        {
            for (int x = -10; x <= 10; x++)
            {
                int curve = -(int)(x * x / 34f);
                int off = Math.Abs(((x + 10) % 5 + 5) % 5 > 2 ? ((x + 10) % 5) - 5 : (x + 10) % 5);
                int spike = off == 0 ? (x == 0 ? 6 : 5) : off == 1 ? 3 : 1;
                for (int k = -spike - 1; k <= 4; k++)
                {
                    bool edge = k == -spike - 1 || k == 4 || Math.Abs(x) == 10;
                    var c = edge ? Black : k == 0 ? Brass[4] : k < 0 ? Brass[x < 0 ? 4 : 3] : k == 3 ? Brass[1] : Brass[2];
                    if (!edge && Green(x, k, 5, 0.58f, 4)) c = c.Mix(new Rgba(122, 60, 36), 0.6f);
                    if (k == 2 && off == 0 && !edge) c = x == 0 ? Eye : new Rgba(178, 46, 50);
                    image[cx + x, y + k + curve] = c;
                }
            }
        }

        // The light behind the eye slit and the grille of the mouth: blue, gold once the spring is bared.
        static void Eyes(PixelImage image, int x, int y, float light, int phase)
        {
            var glow = phase >= 3 ? Gold : Eye;
            foreach (var (ex, ey, core) in new[] { (75, 26, false), (76, 26, true), (77, 26, true), (78, 26, true), (79, 25, false), (83, 26, false), (84, 26, true), (85, 26, true), (86, 25, false), (76, 27, false), (77, 27, false), (85, 27, false) })
                image[x + ex, y + ey] = Black.Mix(core && light > 0.7f ? glow.Mix(Rgba.White, 0.55f) : glow, Math.Min(1, light * (core ? 1.2f : 0.75f)));
            if (light > 0.85f)
                foreach (var (ex, ey) in new[] { (73, 25), (74, 26), (80, 26), (82, 25), (87, 26), (77, 24), (85, 24) }) image.Blend(x + ex, y + ey, glow.WithAlpha(110));
            for (int mx = 73; mx <= 86; mx++)
                for (int my = 31; my <= 34; my++)
                {
                    var c = image[x + mx, y + my];
                    if (c.B > 90 || c.R > 200) image[x + mx, y + my] = c.Mix(light < 0.3f ? Navy : glow, light < 0.3f ? 0.6f * (1 - light) : 0.35f * light);
                }
        }

        // The clock in the chest: twelve old letters round a steel ring, a gear turning under the glass, two small hands.
        static void Dial(PixelImage image, float cx, float cy, Pose p, int phase)
        {
            float heat = Math.Max(p.Heat, phase >= 4 ? 1 : 0);
            const float rx = 13.6f, ry = 14.2f;
            bool open = phase >= 3;
            for (int y = (int)(cy - 16); y <= cy + 16; y++)
                for (int x = (int)(cx - 16); x <= cx + 16; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    float r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > 1) continue;
                    float a = (float)Math.Atan2(dy, dx);
                    float hour = (float)(a / (Math.PI * 2) * 12);
                    Rgba c;
                    if (r > 0.94f) c = Black;
                    else if (r > 0.64f)
                    {
                        float off = Math.Abs(hour - (float)Math.Round(hour));
                        bool mark = r > 0.7f && r < 0.9f && off < 0.17f;
                        c = mark ? new Rgba(236, 240, 240).Mix(Gold, heat) : Steel.Scale(dy < -0.2f ? 1.12f : 0.8f).Mix(Gold.Scale(0.6f), heat * 0.6f);
                    }
                    else if (r > 0.58f) c = Black;
                    else if (open)
                    {
                        // The mainspring, a bright coil in the dark.
                        float coil = r * 5.2f - (float)(a / (Math.PI * 2)) + p.Gear * 2;
                        coil -= (float)Math.Floor(coil);
                        c = coil < 0.5f ? Gold.Mix(Rgba.White, 0.25f + 0.5f * heat) : new Rgba(120, 62, 24).Mix(Gold, 0.15f + heat * 0.35f);
                        if (r < 0.12f) c = Rgba.White;
                    }
                    else
                    {
                        float tooth = (float)(a / (Math.PI * 2)) * 9 + p.Gear * 9;
                        tooth -= (float)Math.Floor(tooth);
                        float rim = tooth < 0.55f ? 0.52f : 0.43f;
                        float spoke = (float)(a / (Math.PI * 2)) * 4 + p.Gear * 4;
                        spoke -= (float)Math.Floor(spoke);
                        c = r > rim ? new Rgba(56, 44, 44) : r > 0.33f || spoke < 0.32f || r < 0.14f ? Brass[dy < 0 ? 4 : 3] : new Rgba(56, 44, 44);
                        c = c.Mix(Gold, heat * 0.4f);
                    }
                    image[x, y] = c;
                }
            if (!open)
            {
                Hand(image, cx, cy, -0.9f + p.Gear * 0.6f, 7, Black);
                Hand(image, cx, cy, 0.25f + p.Gear * 2.5f, 10, Black);
                // The light across the glass.
                for (int i = 0; i < 7; i++)
                {
                    image.Blend((int)cx + 4 + i, (int)cy + 9 - i, new Rgba(120, 226, 255, 190));
                    image.Blend((int)cx + 5 + i, (int)cy + 9 - i, new Rgba(120, 226, 255, 110));
                    if (i < 5) image.Blend((int)cx - 9 + i, (int)cy - 5 - i, new Rgba(255, 255, 255, 120));
                }
                if (phase == 2)
                    foreach (var (x, y) in new[] { (-2, -9), (-1, -8), (-1, -7), (0, -6), (1, -5), (1, -4), (2, -3), (3, -3), (4, -2), (-1, -4), (-2, -3), (-3, -2), (5, -1), (6, -1) })
                        image[(int)cx + x, (int)cy + y] = new Rgba(226, 246, 255);
            }
            else
            {
                // What is left of the glass: teeth of it round the edge.
                for (int i = 0; i < 11; i++)
                {
                    float a = i * 0.571f + 0.2f;
                    for (int k = 0; k < 3 + i % 3; k++)
                        image[(int)(cx + Math.Cos(a) * (rx * 0.92f - k)), (int)(cy + Math.Sin(a) * (ry * 0.92f - k))] = k == 0 ? Rgba.White : new Rgba(150, 206, 226);
                }
            }
            if (heat > 0.3f)
                for (int y = -19; y <= 19; y++)
                    for (int x = -19; x <= 19; x++)
                    {
                        float r = (float)Math.Sqrt(x * x + y * y);
                        if (r < 14 || r > 19) continue;
                        int px = (int)cx + x, py = (int)cy + y;
                        if (image.IsSet(px, py)) image.Blend(px, py, Gold.WithAlpha((int)(120 * heat * (1 - (r - 14) / 5))));
                    }
        }

        static void Hand(PixelImage image, float cx, float cy, float angle, int length, Rgba color)
        {
            for (float i = 0; i <= length; i += 0.5f)
                image[(int)(cx + Math.Cos(angle) * i), (int)(cy + Math.Sin(angle) * i)] = color;
        }

        // The seams of the plates lit from inside as it is worn down.
        static void Seams(PixelImage image, int x, int y, int pads, int phase)
        {
            var glow = phase >= 3 ? Gold : new Rgba(255, 150, 70);
            foreach (var (sx, sy, pad) in new[]
                { (40, 36, 1), (41, 37, 1), (41, 38, 1), (42, 39, 1), (42, 40, 1), (43, 41, 1), (42, 42, 1), (41, 43, 1), (44, 42, 1), (45, 43, 1), (108, 40, 1), (109, 41, 1), (110, 42, 1), (109, 43, 1), (110, 44, 1), (111, 43, 1),
                  (66, 74, 0), (67, 75, 0), (68, 75, 0), (69, 76, 0), (70, 77, 0), (90, 78, 0), (91, 77, 0), (92, 76, 0), (92, 75, 0), (84, 19, 2), (85, 20, 2), (85, 21, 2), (86, 22, 2) })
            {
                if (pad == 2) continue;
                image[x + sx, y + sy - (pad == 1 ? pads : 0)] = glow;
                image.Blend(x + sx + 1, y + sy - (pad == 1 ? pads : 0), glow.WithAlpha(120));
            }
        }

        static void Dim(PixelImage image, float by)
        {
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (image[x, y].A > 0 && y < Base - 4) image[x, y] = image[x, y].Mix(new Rgba(20, 24, 38), by);
        }

        // Steam let out behind the shoulder plates and from under the collar.
        static void Steam(PixelImage image, int x, int y, float much, int frame)
        {
            for (int i = 0; i < 14; i++)
            {
                float age = (PixelNoise.Value(i, 3, 41) + frame * 0.085f) % 1f;
                bool left = i % 2 == 0;
                float px = x + (left ? 36 : 114) + (left ? -1 : 1) * (age * 22 + PixelNoise.Value(i, 5, 43) * 8);
                float py = y + 32 - age * 26 + PixelNoise.Value(i, 7, 47) * 8;
                float size = 2.5f + age * 6 * much;
                int alpha = (int)(190 * much * (1 - age));
                for (int dy = -9; dy <= 9; dy++)
                    for (int dx = -9; dx <= 9; dx++)
                    {
                        float r = dx * dx + dy * dy;
                        if (r > size * size) continue;
                        image.Blend((int)px + dx, (int)py + dy, (dy < -size * 0.2f ? new Rgba(236, 242, 246) : new Rgba(170, 184, 198)).WithAlpha(alpha));
                    }
            }
        }

        // ---- The arms, the hands of the clock. ----

        // One arm for a way round (0..Turns-1 from the east against the clock), a lift in tenths of a right angle and the
        // arm (0 hour, short and thick with a spade's end; 1 minute, long with a ring and a point; 2 the thin second
        // hand). The shoulder is at the middle of the picture. hot: lit gold as it is about to strike. The arm in front of
        // the body carries its shoulder plate over its root.
        public static PixelImage Arm(int hand, int turn, int lift, bool hot)
        {
            var image = new PixelImage(ArmSize, ArmSize);
            double a = turn * Math.PI * 2 / Turns, e = lift * Math.PI / 20;
            double sx = Math.Cos(a) * Math.Cos(e), sy = -(Math.Sin(a) * Math.Cos(e) * 0.86 + Math.Sin(e) * 0.95);
            float length = hand == 0 ? 56 : hand == 1 ? 70 : 78;
            float seen = (float)Math.Sqrt(sx * sx + sy * sy);
            float reach = Math.Max(14, length * seen);
            double ux = seen < 0.02 ? 0 : sx / seen, uy = seen < 0.02 ? 1 : sy / seen;
            const int c = ArmSize / 2;
            var ramp = hand == 2 ? Brass : Bronze;
            for (int y = 0; y < ArmSize; y++)
                for (int x = 0; x < ArmSize; x++)
                {
                    double dx = x + 0.5 - c, dy = y + 0.5 - c;
                    float along = (float)(dx * ux + dy * uy), side = (float)(-dx * uy + dy * ux);
                    float t = along / reach;
                    if (t < -0.12f || t > 1.02f) continue;
                    float half = Half(hand, t, length);
                    if (half <= 0 || Math.Abs(side) > half) continue;
                    if (hand == 1 && Math.Abs(t - 0.62f) < 0.05f && Math.Abs(side) < half * 0.42f) continue;
                    float n = side / half;
                    // Lit from the upper left, round like a pipe.
                    float normalX = (float)(-uy * n), normalY = (float)(ux * n);
                    float light = 0.42f + 0.46f * (-normalX * 0.55f - normalY * 0.83f) + 0.2f * (float)Math.Sqrt(Math.Max(0, 1 - n * n)) + (PixelNoise.Value((int)(along + 90) / 3, (int)(side + 40) / 2, 11 + hand) - 0.5f) * 0.1f;
                    int tone = light > 0.95f ? 5 : light > 0.76f ? 4 : light > 0.52f ? 3 : light > 0.3f ? 2 : light > 0.12f ? 1 : 0;
                    var color = ramp[tone];
                    if (hand < 2)
                    {
                        // Bands riveted round it, one dark line and one bright.
                        float band = along % 17;
                        if (t > 0.2f && t < 0.86f && band >= 0 && band < 1.2f) color = Black;
                        else if (t > 0.2f && t < 0.86f && band >= 1.2f && band < 3.4f) color = Brass[Math.Min(5, tone + 1)];
                        else if (tone > 1 && tone < 5 && Green(along + 90, side + 40, 23 + hand, 0.68f)) color = color.Mix(Patina.Scale(0.75f), 0.6f);
                        if (t > 0.8f) color = Brass[tone].Mix(ramp[tone], 0.2f);
                    }
                    if (hot) color = color.Mix(Gold, t > 0.72f ? 0.75f : 0.3f);
                    image[x, y] = color;
                }
            image = image.Outlined(Black);
            if (hand == 2) return image;
            // The lens at the root of the arm, as on the drawing.
            int lx = (int)(c + ux * reach * 0.36), ly = (int)(c + uy * reach * 0.36);
            for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float r = x * x + y * y;
                    if (r > 18) continue;
                    image[lx + x, ly + y] = r > 12 ? Black : r > 8 ? Steel : x < 1 && y < 1 && r < 5 ? Rgba.White : hot ? Gold : Eye.Scale(y > 1 ? 0.55f : 0.9f);
                }
            if (InFront(turn, lift))
            {
                var pad = Piece(hand == 0 ? "PadL" : "PadR");
                image.Draw(pad, c + (hand == 0 ? PadLX - 45 : PadRX - 110), c + (hand == 0 ? PadLY - 48 : PadRY - 43));
            }
            return image;
        }

        // Whether an arm passes in front of the body: pointing toward the eye, and not lifted over the head.
        public static bool InFront(int turn, int lift) => (turn > Turns / 2 || turn == 0 || turn == Turns / 2) && lift < 5 || lift < -1;

        static float Half(int hand, float t, float length)
        {
            if (hand == 2) return t < 0 ? 3.5f : t > 0.93f ? 0.9f : t > 0.8f ? 2.6f : 1.4f;
            if (t < 0) return hand == 0 ? 9 : 8;
            if (hand == 0)
            {
                if (t < 0.66f) return 8.5f - t * 2.5f;
                // The spade: out to its shoulders, then in to the point.
                return t < 0.7f ? 6.9f + (t - 0.66f) / 0.04f * 6.6f : 13.5f * (float)Math.Pow(Math.Max(0, (1.02f - t) / 0.32f), 1.35) + 0.5f;
            }
            if (t < 0.54f) return 7.2f - t * 3f;
            if (t < 0.7f) return 5.2f + 5f * (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow((t - 0.62f) / 0.08f, 2)));
            return 6.4f * (1.02f - t) / 0.32f + 0.6f;
        }

        // The whole of it on one picture (for the previews and the bestiary), its hands standing at two ways round.
        public const int WholeWidth = 260;
        public const int WholeHeight = 230;
        public const int WholeFloor = 80;

        public static PixelImage Whole(ColossusPose pose, int frame, int phase, float hourTurn, float minuteTurn, float secondTurn, float facing = 270)
        {
            var image = new PixelImage(WholeWidth, WholeHeight);
            var arms = new (PixelImage Image, int X, int Y, bool Front)[3];
            for (int hand = 0; hand < 3; hand++)
            {
                if (hand == 2 && phase < 3) continue;
                var reach = hand == 2 ? default : ArmOf(pose, frame, hand == 1);
                var (turn, lift) = Bins(reach, hand == 0 ? hourTurn : hand == 1 ? minuteTurn : secondTurn, facing);
                var (sx, sy) = Shoulder(pose, frame, hand);
                bool front = hand < 2 && InFront(turn, lift);
                arms[hand] = (Arm(hand, turn, lift, PoseOf(pose, frame).Heat > 0.85f && hand < 2), WholeWidth / 2 + sx - ArmSize / 2, WholeHeight - WholeFloor - sy - ArmSize / 2, front);
            }
            foreach (var arm in arms) if (arm.Image != null && !arm.Front) image.Draw(arm.Image, arm.X, arm.Y);
            image.Draw(Draw(pose, frame, phase), (WholeWidth - Width) / 2, WholeHeight - WholeFloor - Base);
            foreach (var arm in arms) if (arm.Image != null && arm.Front) image.Draw(arm.Image, arm.X, arm.Y);
            return image;
        }

        // The arm's picture for where it should point: its own way mixed with the hand on the floor.
        public static (int Turn, int Lift) Bins(Reach reach, float hand, float facing)
        {
            float own = reach.Aimed ? reach.Turn + facing : reach.Turn;
            float apart = ((own - hand) % 360 + 540) % 360 - 180;
            float turn = ((hand + apart * reach.Own) % 360 + 360) % 360;
            int bin = (int)Math.Round(turn / 360 * Turns) % Turns;
            return (bin, Math.Max(-5, Math.Min(10, (int)Math.Round(reach.Lift * reach.Own / 9))));
        }
    }
}

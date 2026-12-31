using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The warden's rock (Docs/BossLook.md). What is read out of its pictures is not their colours but what lies at each
    // dot: which way its stone faces, how light a stone it is, whether moss grows there. Its arms are then turned about
    // their shoulders and drawn out, whole, and only when all of it stands is it lit, as one body: the light comes from
    // over its left shoulder wherever a fist has been carried, and what is nearer throws its shadow on what is behind.
    static partial class WardenArt
    {
        // What its look is made of, each for itself. With none of it, it is drawn as it was, dot for dot.
        [Flags]
        public enum Trait
        {
            None = 0,
            // Its arms turned about the shoulder and drawn out as one stone limb, not cut and put elsewhere.
            Joined = 1,
            // Lit as one body, with shadows thrown by head and arms, cold in the shade and warm in the light.
            Light = 2,
            // The outline: stones of all sizes standing out of it, moss growing over it.
            Rough = 4,
            // Cracks, pits and worn faces, moss in tufts; and its eyes narrowed under the brow.
            Grain = 8,
            All = Joined | Light | Rough | Grain,
        }

        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        enum Rock : byte
        {
            Nothing,
            Line,
            Stone,
            Moss,
            Amber,
        }

        // Who stands nearer than whom, for the shadows.
        const byte FarArm = 1, Leg0 = 2, Trunk = 3, NearArm = 4, Head0 = 5;

        struct Dot
        {
            public Rock Rock;
            public byte Near;
            // Which way it faces (right, down), how light its stone is of itself, and its own colour in the picture.
            public float X, Y, Tone;
            public Rgba Own;
        }

        sealed class Carved
        {
            public Dot[,] Dots;
            public bool[,] Head;
            // What each dot is of: the picture's own parts, and the stones added to them.
            public Part[,] Parts;
        }

        static readonly Dictionary<(BossView, Trait), Carved> Carvings = new Dictionary<(BossView, Trait), Carved>();

        // Where its head lies in each view's picture, and a dot inside it: it is all that the outline shuts in there.
        static (Box Box, int X, int Y) HeadOf(BossView view) => view switch
        {
            BossView.Front => (new Box(26, 12, 40, 28), 33, 15),
            BossView.FrontSide => (new Box(26, 10, 43, 28), 34, 15),
            BossView.Side => (new Box(29, 9, 46, 25), 36, 14),
            BossView.BackSide => (new Box(28, 8, 43, 19), 35, 13),
            _ => (new Box(25, 9, 41, 18), 32, 14),
        };

        // The stones broken out of its outline and the clods on it: where, which way they stand out, how far.
        static (int X, int Y, int DX, int DY, int Size)[] SpursOf(BossView view) => view switch
        {
            BossView.Front => new[] { (13, 19, -1, -1, 3), (52, 20, 1, -1, 2), (7, 34, -1, 0, 2), (56, 33, 1, 0, 3), (57, 40, 1, 0, 1), (8, 42, -1, 0, 1), (22, 17, 0, -1, 1) },
            BossView.FrontSide => new[] { (15, 19, -1, -1, 3), (11, 36, -1, 0, 2), (12, 42, -1, 0, 1), (49, 24, 1, -1, 2) },
            BossView.Side => new[] { (22, 17, -1, -1, 3), (19, 26, -1, 0, 1), (20, 37, -1, 0, 2), (25, 48, -1, 0, 1) },
            BossView.BackSide => new[] { (16, 20, -1, -1, 2), (22, 15, -1, -1, 3), (12, 33, -1, 0, 1), (51, 32, 1, 0, 3), (48, 20, 1, -1, 2), (54, 40, 1, 0, 1) },
            _ => new[] { (12, 20, -1, -1, 3), (51, 20, 1, -1, 2), (8, 33, -1, 0, 1), (55, 32, 1, 0, 2), (20, 17, 0, -1, 1), (44, 18, 0, -1, 2) },
        };

        static Carved CarvedOf(BossView view)
        {
            var key = (view, Traits);
            if (Carvings.TryGetValue(key, out var known)) return known;
            var image = ViewOf(view);
            int w = image.Width, h = image.Height;
            var dots = new Dot[w, h];
            var carved = new Carved { Dots = dots, Head = HeadMask(image, view), Parts = (Part[,])PartsOf(view).Clone() };
            bool In(int x, int y) => x >= 0 && y >= 0 && x < w && y < h;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0) continue;
                    float bright = Luminance(c);
                    dots[x, y] = new Dot
                    {
                        Rock = IsAmber(c) ? Rock.Amber : bright < 22 ? Rock.Line : c.G > c.R + 12 && c.G > c.B + 30 ? Rock.Moss : Rock.Stone,
                        Own = c,
                        Tone = bright,
                    };
                }
            Mend(dots, carved.Parts, w, h);
            if (Is(Trait.Rough)) Roughen(dots, carved.Parts, w, h, view);
            // From the side its near arm hangs against its trunk: a gap of dark down the inside of the elbow keeps them two.
            if (view == BossView.Side)
                for (int y = 28; y <= 38; y++)
                    for (int x = 31; x <= (y >= 30 && y <= 36 ? 32 : 31); x++)
                        if (In(x, y) && dots[x, y].Rock != Rock.Nothing) dots[x, y] = new Dot { Rock = Rock.Line, Own = Ink, Tone = 12 };
            // How high the rock stands at a dot: its faces over the seams between them, moss a little over the stone.
            var high = new float[w, h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    high[x, y] = dots[x, y].Rock switch { Rock.Nothing => -0.2f, Rock.Line => 0, Rock.Moss => 1.05f, Rock.Amber => 0.9f, _ => Math.Min(1, dots[x, y].Tone / 84) };
            float High(int x, int y) => In(x, y) ? high[x, y] : -0.2f;
            // Which stone a dot belongs to: the faces shut in by seams.
            var stone = Stones(dots, high, w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    ref var d = ref dots[x, y];
                    if (d.Rock == Rock.Nothing) continue;
                    // Its own small bevel, and the round of the whole limb it is on.
                    float bx = High(x - 1, y) - High(x + 1, y) + 0.5f * (High(x - 2, y) - High(x + 2, y));
                    float by = High(x, y - 1) - High(x, y + 1) + 0.5f * (High(x, y - 2) - High(x, y + 2));
                    int l = x, r = x, u = y, b = y;
                    bool Whole(int i, int j) => In(i, j) && dots[i, j].Rock != Rock.Nothing && dots[i, j].Rock != Rock.Line && carved.Head[i, j] == carved.Head[x, y];
                    while (x - l < 12 && Whole(l - 1, y)) l--;
                    while (r - x < 12 && Whole(r + 1, y)) r++;
                    while (y - u < 12 && Whole(x, u - 1)) u--;
                    while (b - y < 12 && Whole(x, b + 1)) b++;
                    float mx = r > l ? (2f * x - l - r) / (r - l + 1) : 0, my = b > u ? (2f * y - u - b) / (b - u + 1) : 0;
                    // The slope of the height is where it falls away to.
                    d.X = Math.Max(-0.95f, Math.Min(0.95f, -bx * -0.42f + mx * 0.5f));
                    d.Y = Math.Max(-0.95f, Math.Min(0.95f, by * 0.42f + my * 0.42f));
                    // From the picture's own light: 0 the darkest seam, 0.55 its broad faces.
                    d.Tone = d.Rock == Rock.Moss ? 0.5f : Math.Min(0.62f, d.Tone / 86 * 0.55f);
                    if (d.Rock == Rock.Stone && stone[x, y] > 0) d.Tone += (PixelNoise.Value(stone[x, y], (int)view, 61) - 0.5f) * 0.11f;
                }
            if (Is(Trait.Grain)) Narrow(dots, view);
            if (Is(Trait.Grain)) Weather(dots, stone, w, h, view);
            // What grew over the top of its head afterwards (Roughen) goes where the head goes.
            var (crown, _, brow) = HeadOf(view);
            for (int round = 0; round < 6; round++)
                for (int y = 0; y < brow; y++)
                    for (int x = Math.Max(1, crown.X0 - 2); x <= Math.Min(w - 2, crown.X1 + 2); x++)
                    {
                        if (carved.Head[x, y] || dots[x, y].Rock == Rock.Nothing) continue;
                        for (int k = 0; k < 9; k++)
                            if (y + k / 3 - 1 >= 0 && y + k / 3 - 1 < h && carved.Head[x + k % 3 - 1, y + k / 3 - 1]) carved.Head[x, y] = true;
                    }
            // The outline down its sides goes with it too, or a line of it is left standing where it was.
            for (int y = 0; y < brow; y++)
                for (int x = 1; x < w - 1; x++)
                    if (!carved.Head[x, y] && dots[x, y].Rock == Rock.Line && (carved.Head[x - 1, y] && dots[x + 1, y].Rock == Rock.Nothing || carved.Head[x + 1, y] && dots[x - 1, y].Rock == Rock.Nothing))
                        carved.Head[x, y] = true;
            Carvings[key] = carved;
            return carved;
        }

        // Slivers of the hip and the legs that the picture's map gives to an arm go back to what they are of: anything of
        // an arm that its own lines shut off from the rest of it and that is no bigger than a chip.
        static void Mend(Dot[,] dots, Part[,] parts, int w, int h)
        {
            var seen = new bool[w, h];
            var next = new Stack<(int X, int Y)>();
            var chip = new List<(int X, int Y)>();
            for (int y0 = 0; y0 < h; y0++)
                for (int x0 = 0; x0 < w; x0++)
                {
                    var part = parts[x0, y0];
                    if (seen[x0, y0] || part != Part.ArmA && part != Part.ArmB || dots[x0, y0].Rock == Rock.Nothing || dots[x0, y0].Rock == Rock.Line) continue;
                    chip.Clear();
                    Part? beside = null;
                    next.Push((x0, y0));
                    while (next.Count > 0)
                    {
                        var (x, y) = next.Pop();
                        if (x < 0 || y < 0 || x >= w || y >= h || seen[x, y] || dots[x, y].Rock == Rock.Nothing || dots[x, y].Rock == Rock.Line) continue;
                        if (parts[x, y] != part)
                        {
                            if (parts[x, y] != Part.ArmA && parts[x, y] != Part.ArmB) beside = parts[x, y];
                            continue;
                        }
                        seen[x, y] = true;
                        chip.Add((x, y));
                        next.Push((x + 1, y));
                        next.Push((x - 1, y));
                        next.Push((x, y + 1));
                        next.Push((x, y - 1));
                    }
                    if (chip.Count > 24 || beside is not Part of) continue;
                    foreach (var (x, y) in chip)
                    {
                        parts[x, y] = of;
                        foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                            if (x + i >= 0 && x + i < w && y + j >= 0 && y + j < h && dots[x + i, y + j].Rock == Rock.Line && parts[x + i, y + j] == part) parts[x + i, y + j] = of;
                    }
                }
        }

        static bool[,] HeadMask(PixelImage image, BossView view)
        {
            var (box, sx, sy) = HeadOf(view);
            var mask = new bool[image.Width, image.Height];
            var next = new Stack<(int X, int Y)>();
            next.Push((sx, sy));
            while (next.Count > 0)
            {
                var (x, y) = next.Pop();
                if (!box.Holds(x, y) || mask[x, y] || image[x, y].A == 0) continue;
                mask[x, y] = true;
                if (Luminance(image[x, y]) < 22) continue;
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                        if (Luminance(image[x + i, y + j]) < 22 || i == 0 || j == 0) next.Push((x + i, y + j));
            }
            return mask;
        }

        static int[,] Stones(Dot[,] dots, float[,] high, int w, int h)
        {
            var stone = new int[w, h];
            var next = new Stack<(int X, int Y)>();
            int count = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (stone[x, y] != 0 || high[x, y] < 0.72f || dots[x, y].Rock == Rock.Amber) continue;
                    count++;
                    next.Push((x, y));
                    while (next.Count > 0)
                    {
                        var (i, j) = next.Pop();
                        if (i < 0 || j < 0 || i >= w || j >= h || stone[i, j] != 0 || high[i, j] < 0.72f || dots[i, j].Rock == Rock.Amber) continue;
                        stone[i, j] = count;
                        next.Push((i + 1, j));
                        next.Push((i - 1, j));
                        next.Push((i, j + 1));
                        next.Push((i, j - 1));
                    }
                }
            return stone;
        }

        // Stones standing out of the outline, corners knocked off it, and moss grown over its edge.
        static void Roughen(Dot[,] dots, Part[,] parts, int w, int h, BossView view)
        {
            bool Bare(int x, int y) => x < 0 || y < 0 || x >= w || y >= h || dots[x, y].Rock == Rock.Nothing;
            void Lay(int x, int y, Rock rock, float bright, Part part)
            {
                if (x < 1 || y < 1 || x >= w - 1 || y >= h - 1) return;
                if (Bare(x, y)) parts[x, y] = part;
                dots[x, y] = new Dot { Rock = rock, Tone = bright, Own = rock == Rock.Moss ? Moss : rock == Rock.Line ? Ink : Stone };
            }
            foreach (var (fx, fy, dx, dy, size) in SpursOf(view))
            {
                // From near there, in to the outline.
                int x = fx - 4 * dx, y = fy - 4 * dy;
                int guard = 0;
                while (!Bare(x, y) && guard++ < 12) (x, y) = (x + dx, y + dy);
                (x, y) = (x - dx, y - dy);
                if (Bare(x, y)) continue;
                var of = parts[x, y];
                // A lump: wide at its foot, a step narrower every other row, leaning; then its own line round it.
                bool level = dy == 0;
                var lump = new List<(int X, int Y)>();
                for (int k = -1; k < size; k++)
                    for (int o = 0; o <= size - (k + 1) / 2; o++)
                    {
                        int along = o + (k > 0 ? k / 2 : 0) - size / 2;
                        lump.Add(level ? (x + dx * k, y + along) : (x + along + (k + 1) * dx / 2, y + dy * k));
                    }
                foreach (var (px, py) in lump) if (Bare(px, py) || dots[px, py].Rock == Rock.Line) Lay(px, py, Rock.Stone, 86, of);
                foreach (var (px, py) in lump)
                    foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        if (Bare(px + ox, py + oy)) Lay(px + ox, py + oy, Rock.Line, 0, of);
            }
            // Moss under the outline's top grows over it, here and there.
            for (int x = 1; x < w - 1; x++)
                for (int y = 2; y < h - 1; y++)
                {
                    if (dots[x, y].Rock != Rock.Line || dots[x, y + 1].Rock != Rock.Moss || !Bare(x, y - 1)) continue;
                    if (PixelNoise.Value(x / 2, y / 3, 62) < 0.35f) continue;
                    Lay(x, y, Rock.Moss, 80, parts[x, y]);
                    if (Bare(x, y - 1)) Lay(x, y - 1, Rock.Line, 0, parts[x, y]);
                }
        }

        // Its eyes: two embers slanting down and in under the brow, each three dots, the stone over them in the dark.
        static void Narrow(Dot[,] dots, BossView view)
        {
            var (lit, dark) = view switch
            {
                BossView.Front => (new[] { (29, 16), (30, 17), (31, 17), (36, 16), (35, 17), (34, 17) },
                    new[] { (28, 15), (29, 15), (30, 16), (31, 16), (32, 16), (37, 15), (36, 15), (35, 16), (34, 16), (33, 16), (29, 17), (36, 17), (32, 17), (33, 17) }),
                BossView.FrontSide => (new[] { (34, 16), (35, 17), (36, 17), (40, 15), (39, 16) },
                    new[] { (33, 15), (34, 15), (35, 16), (36, 16), (37, 16), (34, 17), (40, 14), (39, 15), (38, 16), (38, 17), (37, 17) }),
                BossView.Side => (new[] { (38, 14), (39, 15), (40, 15) }, new[] { (37, 13), (38, 13), (39, 14), (40, 14), (38, 15), (37, 14), (36, 14) }),
                _ => (Array.Empty<(int, int)>(), Array.Empty<(int, int)>()),
            };
            for (int k = 0; k < lit.Length; k++)
            {
                var (x, y) = lit[k];
                dots[x, y].Rock = Rock.Amber;
                dots[x, y].Own = k % 3 == 0 ? Palette['u'] : Palette['w'];
            }
            foreach (var (x, y) in dark)
            {
                ref var d = ref dots[x, y];
                d = new Dot { Rock = Rock.Stone, Own = StoneDark, Tone = 0.13f, X = d.X, Y = d.Y };
            }
        }

        // The rock worn: a crack or two in some of the big faces, pits in others, some left smooth; moss in clumps with its
        // threads hanging over the edges; the eyes narrowed under the brow.
        static void Weather(Dot[,] dots, int[,] stone, int w, int h, BossView view)
        {
            var size = new Dictionary<int, int>();
            var corner = new Dictionary<int, (int X, int Y)>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int s = stone[x, y];
                    if (s == 0) continue;
                    size[s] = size.TryGetValue(s, out int n) ? n + 1 : 1;
                    if (!corner.ContainsKey(s) || PixelNoise.Value(x, y, 63) > PixelNoise.Value(corner[s].X, corner[s].Y, 63)) corner[s] = (x, y);
                }
            foreach (var pair in size)
            {
                float kind = PixelNoise.Value(pair.Key, (int)view, 64);
                if (pair.Value < 26 || kind < 0.3f) continue;
                // From the face's edge down across it, turning: a dark line, the light on its lower lip.
                var (x, y) = corner[pair.Key];
                int way = PixelNoise.Value(pair.Key, 1, 65) < 0.5f ? -1 : 1, long0 = 3 + (int)(4 * PixelNoise.Value(pair.Key, 2, 65));
                for (int k = 0; k < long0; k++)
                {
                    if (x < 1 || y < 1 || x >= w - 1 || y >= h - 1 || dots[x, y].Rock != Rock.Stone || stone[x, y] != pair.Key) break;
                    dots[x, y].Tone -= k < long0 - 1 ? 0.3f : 0.17f;
                    if (dots[x + 1, y].Rock == Rock.Stone && k < long0 - 1) dots[x + 1, y].Tone += 0.1f;
                    float turn = PixelNoise.Value(pair.Key * 7 + k, 3, 65);
                    if (turn < 0.62f) x += way;
                    if (turn > 0.3f) y++;
                }
            }
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    ref var d = ref dots[x, y];
                    if (d.Rock == Rock.Stone && stone[x, y] > 0)
                    {
                        // Worn in patches, not all over; more of it on the stones that have it.
                        float worn = PixelNoise.Value(stone[x, y], (int)view, 66);
                        float patch = PixelNoise.Value(x / 3, y / 2, 67);
                        if (patch > 0.72f) d.Tone += 0.055f;
                        else if (patch < 0.2f) d.Tone -= 0.05f;
                        if (worn > 0.45f && PixelNoise.Value(x, y, 68) > 0.95f) d.Tone -= 0.2f;
                    }
                    else if (d.Rock == Rock.Moss)
                    {
                        float clump = PixelNoise.Value((x + y / 2) / 2, y / 2, 69);
                        d.Tone += (clump - 0.45f) * 0.34f;
                        // Its lower edge hangs in the dark, its upper stands in the light.
                        if (dots[x, y + 1].Rock != Rock.Moss) d.Tone -= 0.16f;
                        else if (dots[x, y - 1].Rock != Rock.Moss) d.Tone += 0.12f;
                    }
                }
            // Threads of moss over the edge under it, of all lengths.
            for (int x = 1; x < w - 1; x++)
                for (int y = h - 5; y > 0; y--)
                {
                    if (dots[x, y].Rock != Rock.Moss || dots[x, y + 1].Rock == Rock.Moss || dots[x, y + 1].Rock == Rock.Nothing || dots[x, y + 1].Rock == Rock.Amber) continue;
                    float at = PixelNoise.Value(x, y, 70);
                    int hang = at > 0.86f ? 3 : at > 0.66f ? 2 : at > 0.45f ? 1 : 0;
                    for (int k = 1; k <= hang; k++)
                    {
                        ref var d = ref dots[x, y + k];
                        if (d.Rock != Rock.Stone && d.Rock != Rock.Line || dots[x, y + k + 1].Rock == Rock.Nothing) break;
                        d.Rock = Rock.Moss;
                        d.Tone = 0.4f - 0.08f * k;
                    }
                }
        }

        // ---- The parts put in their places, whole, and lit. ----

        static readonly Rgba[] StoneRamp =
        {
            new Rgba(23, 17, 22), new Rgba(40, 30, 34), new Rgba(58, 46, 46), new Rgba(77, 66, 60), new Rgba(94, 85, 71), new Rgba(114, 105, 83), new Rgba(139, 129, 98), new Rgba(170, 159, 119),
        };

        static readonly Rgba[] MossRamp =
        {
            new Rgba(12, 34, 27), new Rgba(17, 54, 30), new Rgba(24, 76, 30), new Rgba(33, 99, 31), new Rgba(54, 124, 34), new Rgba(88, 150, 42), new Rgba(134, 178, 62),
        };

        // How far a stone added to a limb may stand out of the limb's own box.
        const int Spill = 5;

        // The stone round the heart of its chest, in that heart's light: (x, y) from its middle, `round` its size.
        static Rgba Warmed(Rgba c, float x, float y, float round, float glow, int phase)
        {
            float far = (float)Math.Sqrt(x * x + y * y) - round;
            if (far > 5 || glow <= 0 || Luminance(c) < 24) return c;
            // In three steps, as the rest of it is drawn.
            float step = far < 1.2f ? 1 : far < 3 ? 0.6f : 0.3f;
            return c.Mix(phase >= 3 ? CoreRim.Mix(Ember, 0.6f) : CoreRim, Math.Min(0.5f, 0.24f * glow + 0.06f) * step);
        }

        // Where its head goes for a pose: ahead from the side, to a side from the front or behind, less from between.
        static (int X, int Y) HeadShift(BossView view, Pose pose)
        {
            float bowed = view == BossView.Back ? 0.7f : 1;
            return (R(pose.HeadX * (view == BossView.Side ? 1 : 0.8f)), R(pose.HeadY * bowed));
        }

        static PixelImage ComposeRock(BossView view, Pose pose, out (float X, float Y) fistA, out (float X, float Y) fistB)
        {
            var image = ViewOf(view);
            var carved = CarvedOf(view);
            var parts = carved.Parts;
            var from = carved.Dots;
            var (armA, armB, legA, legB) = BoxesOf(view);
            int w = image.Width, h = image.Height, cw = w + 2 * Margin, ch = h + Headroom;
            bool side = view != BossView.Front && view != BossView.Back;
            var (ax, ay) = ArmShift(view, armA, pose.RaiseA, pose.AheadA, pose.InA);
            var farBox = armB.Empty ? armA : armB;
            var (bx, by) = ArmShift(view, farBox, pose.RaiseB, pose.AheadB, pose.InB);
            float stepScale = view == BossView.Side ? 1 : view == BossView.FrontSide ? 0.65f : side ? 0.5f : 0;
            float liftScale = view == BossView.BackSide ? 0.5f : 1;
            int la = R(pose.StepA * stepScale), lb = R(pose.StepB * stepScale);
            int lay = R(-pose.LiftA * liftScale - (side ? 0 : Math.Max(0, pose.StepA) * 0.5f));
            int lby = R(-pose.LiftB * liftScale - (side ? 0 : Math.Max(0, pose.StepB) * 0.5f));
            fistA = (Margin + armA.Fist.X + ax, Headroom + armA.Fist.Y + ay);
            fistB = armB.Empty ? (Margin + armA.Fist.X + bx - 4, Headroom + armA.Fist.Y + by - 1) : (Margin + armB.Fist.X + bx, Headroom + armB.Fist.Y + by);

            var (hx, hy) = HeadShift(view, pose);
            var on = new Dot[cw, ch];
            var trunk = TrunkOf(view);
            void Lay(int x, int y, in Dot d, byte near)
            {
                if (x < 0 || y < 0 || x >= cw || y >= ch || d.Rock == Rock.Nothing) return;
                on[x, y] = d;
                on[x, y].Near = near;
            }
            bool Moved(Part part) => part == Part.ArmA ? ax != 0 || ay != 0 : part == Part.ArmB ? bx != 0 || by != 0 : part == Part.LegA ? la != 0 || lay != 0 : part == Part.LegB ? lb != 0 || lby != 0 : false;

            if (armB.Empty && (bx != 0 || by != 0))
            {
                float clear = Math.Min(1, (Math.Abs(bx) + Math.Abs(by)) / 8f);
                Arm(Part.ArmA, armA, bx - R(4 * clear), by - R(clear), FarArm);
            }
            for (int y = 0; y < h; y++)
            {
                bool Body(int x) => x >= 0 && x < w && from[x, y].Rock != Rock.Nothing && parts[x, y] == Part.Body;
                for (int x = 0; x < w; x++)
                {
                    ref var d = ref from[x, y];
                    if (d.Rock == Rock.Nothing) continue;
                    if (carved.Head[x, y] && (hx != 0 || hy != 0))
                    {
                        // Its neck, where the head was: in the head's own shade, between the shoulders only.
                        bool Neck(int i, int j) => i >= 0 && i < w && j < h && from[i, j].Rock != Rock.Nothing && !carved.Head[i, j];
                        bool left = false, right = false, under = false;
                        for (int k = 1; k <= 14; k++) (left, right) = (left || Neck(x - k, y), right || Neck(x + k, y));
                        for (int k = 1; k <= 4; k++) under |= Neck(x, y + k);
                        // Thrust out ahead from the side, it leaves no stump over the shoulder: only what holds it from below.
                        if (view == BossView.Side && hx > 0)
                        {
                            right = left && y >= 17 && from[Math.Max(0, x - 1 - hx), y].Rock != Rock.Nothing;
                            left = true;
                            under &= y >= 15;
                        }
                        if (left && right || under) Lay(x + Margin, y + Headroom, new Dot { Rock = Rock.Stone, Own = StoneDark, Tone = 0.1f }, Leg0);
                        continue;
                    }
                    if (parts[x, y] == Part.Body || !Moved(parts[x, y]))
                    {
                        var part = parts[x, y];
                        Lay(x + Margin, y + Headroom, d, carved.Head[x, y] ? Head0 : part == Part.Body ? Trunk : part == Part.ArmA || part == Part.ArmB ? NearArm : Leg0);
                        continue;
                    }
                    int before = -1, after = -1;
                    for (int k = x - 1; k >= 0 && before < 0; k--) if (Body(k)) before = k;
                    for (int k = x + 1; k < w && after < 0; k++) if (Body(k)) after = k;
                    if (before >= 0 && after >= 0 || trunk.Holds(x, y) && (before >= 0 || after >= 0))
                    {
                        // The trunk behind it: its own stones, turned over at its edge.
                        int edge = before < 0 ? after : after < 0 ? before : x - before <= after - x ? before : after;
                        int over = 2 * edge - x;
                        int step = Math.Sign(edge - x);
                        while (over != edge && (!Body(over) || from[over, y].Rock == Rock.Amber)) over -= step;
                        var filled = from[over, y];
                        if (filled.Rock == Rock.Line || filled.Rock == Rock.Amber) filled = new Dot { Rock = Rock.Stone, Own = StoneDark };
                        filled.X = -filled.X;
                        filled.Tone = Math.Max(0.12f, filled.Tone - 0.14f);
                        Lay(x + Margin, y + Headroom, filled, Leg0);
                    }
                }
            }
            void Head()
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (carved.Head[x, y]) Lay(x + Margin + hx, y + Headroom + hy, from[x, y], Head0);
            }
            // Seen from behind it goes down behind the shoulders.
            bool behind = view == BossView.Back || view == BossView.BackSide;
            if (hx != 0 || hy != 0)
            {
                Head();
                if (behind && hy > 0)
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                            if (!carved.Head[x, y] && from[x, y].Rock != Rock.Nothing && parts[x, y] == Part.Body && on[x + Margin, y + Headroom].Near == Head0) Lay(x + Margin, y + Headroom, from[x, y], Trunk);
            }
            void Leg(Part part, Box box, int dx, int dy, byte near)
            {
                const int Foot = 5;
                int shin = Math.Max(1, box.Y1 - Foot - box.Y0);
                for (int to = Math.Min(box.Y0, box.Y1 + dy - Foot + 1); to <= box.Y1 + dy; to++)
                {
                    bool foot = to > box.Y1 + dy - Foot;
                    float down = foot ? 1 : (to - box.Y0) / (float)Math.Max(1, shin + dy);
                    int y = foot ? to - dy : Math.Min(box.Y1 - Foot, box.Y0 + R(down * shin));
                    int over = R(dx * Math.Min(1, down));
                    for (int x = Math.Max(0, box.X0 - Spill); x <= Math.Min(w - 1, box.X1 + Spill); x++)
                        if (parts[x, y] == part) Lay(x + Margin + over, to + Headroom, from[x, y], near);
                }
            }
            // The arm of the picture itself, turned about its shoulder toward where the fist is and drawn out (or in)
            // between the two; the shoulder and the fist keep their size. Its root runs into the shoulder's stone.
            void Arm(Part part, Box box, int dx, int dy, byte near)
            {
                if (box.Empty) return;
                int capX = R(Math.Max(-4, Math.Min(4, dx * 0.3f))), capY = R(Math.Max(-4, Math.Min(0, dy * 0.25f)));
                if (Math.Abs(dx) < 5 && Math.Abs(dy) < 5)
                {
                    int hand = box.Y1 - 11, upper = Math.Max(1, hand - box.Y0);
                    for (int to = box.Y0 + capY; to <= box.Y1 + dy; to++)
                    {
                        float down = Math.Min(1, (to - box.Y0 - capY) / (float)Math.Max(1, upper + dy - capY));
                        int y = down < 1 ? box.Y0 + R(down * upper) : to - dy, over = R(capX + (dx - capX) * down);
                        for (int x = Math.Max(0, box.X0 - Spill); x <= Math.Min(w - 1, box.X1 + Spill); x++)
                            if (parts[x, y] == part) Lay(x + Margin + over, to + Headroom, from[x, y], near);
                    }
                    return;
                }
                var fist = box.Fist;
                float cx = (box.X0 + box.X1) / 2f, top = box.Y0 + 2, natural = fist.Y - top;
                float ex = fist.X + dx, ey = fist.Y + dy;
                // Raised, the shoulder comes up with it.
                float raised = Math.Max(0, Math.Min(1, (top + 2 - ey) / 12f));
                float sx = cx + capX, sy = top + capY - 2 * raised;
                float length = (float)Math.Sqrt((ex - sx) * (ex - sx) + (ey - sy) * (ey - sy));
                float ux = (ex - sx) / Math.Max(0.01f, length), uy = (ey - sy) / Math.Max(0.01f, length);
                if (length < 6)
                {
                    // Held out at the viewer: it hangs, more and more.
                    float hold = length / 6;
                    ux *= hold;
                    uy = uy * hold + 1 - hold;
                    float unit = (float)Math.Sqrt(ux * ux + uy * uy);
                    (ux, uy) = unit < 0.2f ? (0, 1) : (ux / unit, uy / unit);
                }
                float vx = uy, vy = -ux;
                const float Keep = 6;
                float mid = Math.Max(0.5f, length - Keep), has = natural - Keep;
                float half = (box.X1 - box.X0) / 2f + Spill;
                int reach = (int)(length + 12 + half);
                for (int y = R(sy) - reach; y <= R(sy) + reach; y++)
                    for (int x = R(sx) - reach; x <= R(sx) + reach; x++)
                    {
                        float px = x - sx, py = y - sy;
                        float d = px * ux + py * uy, o = px * vx + py * vy;
                        if (o < -half || o > half || d < -4 || d > length + 8) continue;
                        float a = d <= 0 ? d : d < mid ? d * has / mid : has + d - mid;
                        int fx = R(cx + o), fy = R(top + a);
                        if (fx < box.X0 - Spill || fx > box.X1 + Spill || fx < 0 || fx >= w || fy < Math.Max(0, box.Y0 - 3) || fy > box.Y1 || parts[fx, fy] != part) continue;
                        var dot = from[fx, fy];
                        if (dot.Rock == Rock.Nothing) continue;
                        int tx = x + Margin, ty = y + Headroom;
                        if (tx < 0 || ty < 0 || tx >= cw || ty >= ch) continue;
                        // Its root has no line of its own where it lies on the shoulder.
                        if (dot.Rock == Rock.Line && d < 7 && near != FarArm && on[tx, ty].Rock != Rock.Nothing && on[tx, ty].Near != Head0) continue;
                        (dot.X, dot.Y) = (dot.X * vx + dot.Y * ux, dot.X * vy + dot.Y * uy);
                        Lay(tx, ty, dot, near);
                    }
                if (near == FarArm) return;
                // The round of the shoulder over it.
                for (int y = box.Y0; y < box.Y0 + 7; y++)
                    for (int x = box.X0; x <= box.X1; x++)
                    {
                        if (parts[x, y] != part || from[x, y].Rock == Rock.Nothing) continue;
                        float rx = (x - cx) / half, ry = (y - box.Y0 + 1) / (raised > 0.5f ? 5f : 6.5f);
                        if (rx * rx + ry * ry > 1) continue;
                        int tx = x + Margin + capX, ty = y + Headroom + capY;
                        if (from[x, y].Rock == Rock.Line && on[tx, ty].Rock != Rock.Nothing) continue;
                        Lay(tx, ty, from[x, y], near);
                    }
            }
            if (Moved(Part.LegB) && view == BossView.Side)
            {
                Leg(Part.LegA, legA, lb + 5, lby - 1, FarArm);
                for (int y = legB.Y0; y < legB.Y0 + 4; y++)
                    for (int x = legB.X0; x <= legB.X1; x++)
                        if (parts[x, y] == Part.LegB) Lay(x + Margin, y + Headroom, from[x, y], Leg0);
            }
            else Leg(Part.LegB, legB, lb, lby, Leg0);
            Leg(Part.LegA, legA, la, lay, Leg0);
            if (!armB.Empty && (bx != 0 || by != 0)) Arm(Part.ArmB, armB, bx, by, NearArm);
            if (ax != 0 || ay != 0) Arm(Part.ArmA, armA, ax, ay, NearArm);
            // Fists hauled up over its head are up behind it: the face stays to be read.
            if (view != BossView.Side && (ay < -12 || by < -12))
                Head();
            return Lit(on, cw, ch);
        }

        // The whole of it lit at once.
        static PixelImage Lit(Dot[,] on, int w, int h)
        {
            var result = new PixelImage(w, h);
            bool light = Is(Trait.Light);
            bool Bare(int x, int y) => x < 0 || y < 0 || x >= w || y >= h || on[x, y].Rock == Rock.Nothing;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    ref var d = ref on[x, y];
                    if (d.Rock == Rock.Nothing)
                    {
                        // Broken stone is never without its line.
                        if (y < h - 1 && (Rocky(x - 1, y) || Rocky(x + 1, y) || Rocky(x, y - 1) || Rocky(x, y + 1))) result[x, y] = LineRim;
                        continue;
                    }
                    if (d.Rock == Rock.Amber)
                    {
                        result[x, y] = d.Own;
                        continue;
                    }
                    if (d.Rock == Rock.Line)
                    {
                        bool rim = Bare(x - 1, y) || Bare(x + 1, y) || Bare(x, y - 1) || Bare(x, y + 1);
                        if (rim)
                        {
                            // A shred of a line with nothing in it is dust.
                            bool holds = false;
                            for (int j = -1; j <= 1 && !holds; j++)
                                for (int i = -1; i <= 1 && !holds; i++) holds = Rocky(x + i, y + j) || !Bare(x + i, y + j) && on[x + i, y + j].Rock == Rock.Amber;
                            if (!holds) continue;
                            // The line itself catches a little light on the lit side.
                            result[x, y] = light && Bare(x, y - 1) && !Bare(x, y + 1) || light && Bare(x - 1, y) && !Bare(x + 1, y) ? LineLit : LineRim;
                            continue;
                        }
                        // Inside: black only between things that are apart, a deep brown seam between its own stones.
                        byte least = d.Near, most = d.Near;
                        for (int j = -1; j <= 1; j++)
                            for (int i = -1; i <= 1; i++)
                            {
                                byte near = on[x + i, y + j].Near;
                                if (near < least) least = near;
                                if (near > most) most = near;
                            }
                        result[x, y] = light && most == least ? StoneRamp[1] : LineRim;
                        continue;
                    }
                    if (!light)
                    {
                        result[x, y] = d.Own.Scale(d.Near == FarArm ? 0.55f : 1);
                        continue;
                    }
                    float z = (float)Math.Sqrt(Math.Max(0.05f, 1 - d.X * d.X - d.Y * d.Y));
                    float lit = d.Tone + 0.34f * (-0.52f * d.X - 0.72f * d.Y + 0.46f * z - 0.4f);
                    // High up in the light, its feet in its own shade.
                    lit += (h - 34 - y) * 0.0026f;
                    // What stands nearer, up toward the light, throws its shadow here.
                    for (int k = 1; k <= 5; k++)
                    {
                        int sx = x - (k + 1) / 2, sy = y - k;
                        if (sx < 0 || sy < 0) break;
                        if (on[sx, sy].Rock == Rock.Nothing || on[sx, sy].Near <= d.Near || on[sx, sy].Near == NearArm && d.Near == Trunk && k > 4) continue;
                        lit -= k <= 2 ? 0.2f : k <= 4 ? 0.13f : 0.06f;
                        break;
                    }
                    if (d.Near == FarArm) lit = lit * 0.62f - 0.02f;
                    var ramp = d.Rock == Rock.Moss ? MossRamp : StoneRamp;
                    int at = (int)(lit * 9.2f + (d.Rock == Rock.Moss ? -0.6f : 0));
                    result[x, y] = ramp[at < 0 ? 0 : at >= ramp.Length ? ramp.Length - 1 : at];
                }
            return result;
            bool Rocky(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && (on[x, y].Rock == Rock.Stone || on[x, y].Rock == Rock.Moss);
        }

        static readonly Rgba LineRim = new Rgba(9, 6, 10);
        static readonly Rgba LineLit = new Rgba(30, 23, 24);
    }
}

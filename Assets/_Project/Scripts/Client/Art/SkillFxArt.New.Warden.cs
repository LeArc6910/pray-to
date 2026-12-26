using System;

namespace Game.Client
{
    // The warden's great shapes (Docs/PlayerMotion.md 4): a gate hung with charms, a tower of many storeys, a charm as tall as
    // a house, a folding screen of wards, a wave with four sides, the seal ruled on the floor, the net and a band of script.
    // Everything is timber, paper and ruled line in squares, and comes apart into slips of paper: no rings, no ice.
    static partial class SkillFxArt
    {
        // Frames: which shape, + how far gone (0 whole to 3) * 16, + how much has not yet risen (0 all up to 15) * 64, + its variant
        // (0 to 7) * 1024. Size is always the width of the picture.
        public const int WardenGate = 0, WardenTower = 1, WardenSlip = 2, WardenScreen = 3, WardenSquare = 4, WardenDiamond = 5, WardenSeal = 6, WardenNet = 7, WardenBand = 8;

        public static int WardenFrame(int kind, int worn = 0, int sunk = 0, int variant = 0) => kind + 16 * Math.Clamp(worn, 0, 3) + 64 * Math.Clamp(sunk, 0, 15) + 1024 * (variant & 7);

        // How tall a shape is at a width, all of it up.
        public static int WardenHeight(int kind, int width)
        {
            float share = kind == WardenGate ? 0.86f : kind == WardenTower ? 1.24f : kind == WardenSlip ? 2.2f : kind == WardenScreen ? 1.6f : 1;
            return kind == WardenBand ? 14 : 2 * (int)(width * share / 2);
        }

        static partial void WardenArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & 15, worn = frame >> 4 & 3, sunk = frame >> 6 & 15, variant = frame >> 10 & 7, tall = WardenHeight(kind, size);
            image = kind == WardenGate ? GateOf(r, size, tall, variant, worn)
                : kind == WardenTower ? TowerOf(r, size, tall, variant, worn)
                : kind == WardenSlip ? SlipOf(r, size, tall, variant, worn)
                : kind == WardenScreen ? ScreenOf(r, size, tall, variant, worn)
                : kind == WardenSquare ? SquareOf(r, size, false, worn)
                : kind == WardenDiamond ? SquareOf(r, size, true, worn)
                : kind == WardenSeal ? SealOf(r, size, variant, worn)
                : kind == WardenNet ? NetOf(r, size, variant, worn)
                : BandOf(r, size, tall, variant, worn);
            if (sunk == 0) return;
            // Coming up out of the floor: only its top is there yet.
            var up = new PixelImage(size, Math.Max(2, 2 * (tall * (16 - sunk) / 32)));
            for (int y = 0; y < up.Height; y++)
                for (int x = 0; x < size; x++) up[x, y] = image[x, y];
            image = up;
        }

        // ---- timber and paper ----

        static void WardenDot(PixelImage image, int x, int y, Rgba colour)
        {
            if (x >= 0 && y >= 0 && x < image.Width && y < image.Height) image[x, y] = colour;
        }

        static void WardenBox(PixelImage image, int x0, int y0, int x1, int y1, Rgba colour)
        {
            for (int y = Math.Max(0, y0); y < Math.Min(image.Height, y1); y++)
                for (int x = Math.Max(0, x0); x < Math.Min(image.Width, x1); x++) image[x, y] = colour;
        }

        // A post or a beam, rounded across.
        static void WardenPost(PixelImage image, Rgba[] r, int x0, int y0, int x1, int y1, float dim = 0, bool lying = false)
        {
            for (int y = Math.Max(0, y0); y < Math.Min(image.Height, y1); y++)
                for (int x = Math.Max(0, x0); x < Math.Min(image.Width, x1); x++)
                {
                    float u = lying ? (y + 0.5f - y0) / (y1 - y0) : (x + 0.5f - x0) / (x1 - x0), grain = Noise(lying ? x / 9 : x / 2, lying ? y / 2 : y / 9, 601) - 0.5f;
                    image[x, y] = Shade5(r, 0.42f + 0.8f * Math.Abs(u - 0.28f) + 0.14f * grain + dim, x, y);
                }
        }

        // Whether letter n of the script has ink at this place in its box of five by five: strokes across and down, no curve.
        static bool WardenInk(int n, int x, int y)
        {
            if (x < 0 || y < 0 || x > 4 || y > 4) return false;
            int a = (int)(Noise(n, 1, 611) * 5), b = (int)(Noise(n, 2, 612) * 5), c = (int)(Noise(n, 3, 613) * 4);
            return y == 0 && c != 1 || y == 2 && a > 1 || y == 4 && b > 1 || x == 2 && c != 2 || x == 0 && y >= 2 && a % 2 == 0 || x == 4 && y <= 2 + a % 3 && b % 2 == 0;
        }

        // The one great letter, on the seal and over the gate: a box shut over a crossing.
        static readonly string[] WardenGlyph = { "#######", "#..#..#", "#.###.#", "...#...", "#######", "..#.#..", "##...##" };

        static bool WardenGreat(int x, int y) => x >= 0 && y >= 0 && x < 7 && y < 7 && WardenGlyph[y][x] == '#';

        // A little charm drawn on another shape.
        static void WardenTag(PixelImage image, int left, int top, int wide, int high, int seed)
        {
            Rgba[] paper = Ramp5(FxRamp.Holy), ink = Ramp5(FxRamp.Violet);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    bool mark = wide >= 5 && x > 0 && x < wide - 1 && y > 1 && y < high - 1 && (x == wide / 2 && y < high - 3 || y % 3 == 0 && Noise(y, seed, 614) > 0.3f);
                    WardenDot(image, left + x, top + y, mark ? ink[3] : paper[y == 0 ? 0 : x == wide - 1 || y == high - 1 ? 3 : 1 + (x + y) % 7 / 6]);
                }
        }

        // A roof seen from the front: steep at the ridge, flat at the eaves, its corners turned up. y is the line of the eaves.
        static void WardenRoof(PixelImage image, Rgba[] r, float cx, int eaves, float half, float ridge, float high, float lift, int thick)
        {
            Rgba[] trim = Ramp5(FxRamp.Holy), live = Ramp5(FxRamp.Spirit);
            for (int x = (int)(cx - half); x < cx + half; x++)
            {
                float off = x + 0.5f - cx, u = Math.Min(1, Math.Abs(off) / half), v = Math.Max(0, (Math.Abs(off) - ridge) / Math.Max(1, half - ridge));
                int turn = (int)Math.Round(lift * u * u * u * u), foot = eaves - turn, top = foot - (int)Math.Round(high * Math.Pow(1 - v, 1.7)) - 1;
                for (int y = top; y < foot; y++)
                {
                    // The rows of tiles spread from the ridge to the eaves.
                    float down = (y - top) / (float)Math.Max(1, foot - top), fan = off / Math.Max(0.3f, 0.45f + 0.55f * down);
                    float rib = Math.Abs(fan % 6) / 6;
                    WardenDot(image, x, y, Shade5(r, 0.46f + 0.24f * down + (rib < 0.3f ? 0.26f : rib > 0.7f ? -0.1f : 0) + (off > 0 ? 0.1f : -0.04f), x, y));
                }
                for (int y = foot; y < foot + thick; y++) WardenDot(image, x, y, y == foot ? trim[u > 0.8f ? 0 : 1] : y == foot + thick - 1 ? r[4] : live[2 + (x / 3 & 1)]);
                if (v <= 0) for (int k = 0; k < Math.Max(2, thick - 1); k++) WardenDot(image, x, top - k, trim[k == Math.Max(2, thick - 1) - 1 ? 1 : 2]);
                else WardenDot(image, x, top, r[1]);
            }
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 2 + thick; k++) WardenDot(image, (int)(cx + side * (half - 1)), eaves - (int)lift - k, trim[0]);
        }

        // A paper window with the light on within.
        static void WardenWindow(PixelImage image, Rgba[] r, int x0, int y0, int x1, int y1, int cell)
        {
            var light = Ramp5(FxRamp.Holy);
            for (int y = Math.Max(0, y0); y < Math.Min(image.Height, y1); y++)
                for (int x = Math.Max(0, x0); x < Math.Min(image.Width, x1); x++)
                {
                    bool bar = (x - x0) % cell == 0 || (y - y0) % cell == 0 || x == x1 - 1 || y == y1 - 1;
                    image[x, y] = bar ? r[4] : Shade5(light, 0.06f + 0.5f * (y - y0) / Math.Max(1, y1 - y0), x, y);
                }
        }

        // The outline catches the light of the wards: cream above, teal at the sides.
        static void WardenEdge(PixelImage image)
        {
            Rgba[] pale = Ramp5(FxRamp.Holy), live = Ramp5(FxRamp.Spirit);
            int w = image.Width, h = image.Height;
            var clear = new bool[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = image[i % w, i / w].A == 0;
            bool Clear(int x, int y) => x < 0 || y < 0 || x >= w || y < h && clear[y * w + x];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (clear[y * w + x]) continue;
                    if (Clear(x, y - 1)) image[x, y] = pale[1];
                    else if (Clear(x - 1, y)) image[x, y] = live[1];
                    else if (Clear(x + 1, y)) image[x, y] = live[2];
                }
        }

        // It comes apart in slips of paper, the top first: seams of light, then slip after slip gone.
        static void WardenPeel(PixelImage image, int worn, int wide = 6, int high = 10)
        {
            if (worn <= 0) return;
            var light = Ramp5(FxRamp.Holy);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (image[x, y].A == 0) continue;
                    int column = x / wide, down = y + (int)(Noise(column, 1, 621) * high), row = down / high;
                    float last = Noise(column, row, 622) * 0.75f + 0.25f * y / image.Height;
                    if (last < worn * 0.24f + 0.02f) image[x, y] = default;
                    else if (last < worn * 0.24f + 0.2f && (x % wide == 0 || down % high == 0)) image[x, y] = light[1];
                }
        }

        static void WardenSink(PixelImage image)
        {
            for (int y = Math.Max(0, image.Height - 6); y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var c = image[x, y];
                    if (c.A > 0) image[x, y] = new Rgba(c.R, c.G, c.B, (byte)(c.A * (image.Height - y) / 7));
                }
        }

        // ---- the gate ----

        // Two pairs of posts under a double roof, a rope across, charms hung in rows. Variant: how far its leaves are open (0 to 3).
        static PixelImage GateOf(Rgba[] r, int w, int h, int open, int worn)
        {
            var image = new PixelImage(w, h);
            float s = w / 160f, cx = w / 2f;
            int I(float v) => (int)Math.Round(v * s);
            Rgba[] light = Ramp5(FxRamp.Holy), live = Ramp5(FxRamp.Spirit);
            open = Math.Clamp(open, 0, 3);
            int top = I(56), inner = I(46);
            // What is behind the leaves: light, whitest in the middle; then the leaves, folded back as far as they are open.
            float leaf = inner * (1 - 0.29f * open);
            for (int y = top; y < h; y++)
                for (int x = (int)cx - inner; x < cx + inner; x++)
                {
                    float off = Math.Abs(x + 0.5f - cx), from = inner - off;
                    if (from >= leaf)
                    {
                        float ray = Noise((int)(Math.Atan2(x - cx, y - top + 30) * 26), 3, 631);
                        WardenDot(image, x, y, Shade5(light, 0.04f + 0.75f * off / inner + 0.2f * ray - 0.1f, x, y));
                        continue;
                    }
                    float along = from / Math.Max(1, leaf), down = (y - top) % Math.Max(6, I(16)) / (float)Math.Max(6, I(16));
                    bool rail = down < 0.14f || along < 0.07f || along > 0.93f, stud = down > 0.42f && down < 0.7f && Math.Abs(along * 4 % 1 - 0.5f) < 0.16f;
                    WardenDot(image, x, y, stud ? light[2] : Shade5(r, (rail ? 0.5f : 0.78f) + 0.12f * along, x, y));
                }
            // On shut leaves one great seal, half on each.
            if (open < 2)
            {
                int half = I(19), sy = top + I(40);
                for (int y = -half; y <= half; y++)
                    for (int x = -half; x <= half; x++)
                    {
                        int far = Math.Max(Math.Abs(x), Math.Abs(y)), slant = Math.Abs(x) + Math.Abs(y), split = open == 0 ? 0 : I(13) * Math.Sign(x);
                        bool line = far > half - Math.Max(2, I(3)) || Math.Abs(slant - half * 0.72f) < Math.Max(1, I(1.6f)) || far < I(4);
                        if (line && (open == 0 || Math.Abs(x) > 1)) WardenDot(image, (int)cx + x + split, sy + y, live[far < I(4) ? 0 : 1]);
                    }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                int a = (int)(cx + side * I(54)), b = (int)(cx + side * I(66));
                WardenPost(image, r, b - I(4), I(60), b + I(4), h, 0.12f);
                WardenPost(image, r, a - I(7), I(46), a + I(7), h);
                for (int k = 0; k < 3; k++) WardenBox(image, a - I(8), I(74 + 6 * k), a + I(8), I(74 + 6 * k) + Math.Max(1, I(3)), light[k == 0 ? 1 : 2]);
                WardenTag(image, a - I(5), I(94), I(10), I(24), 5 + side);
                WardenPost(image, r, a - I(10), h - I(10), a + I(10), h, 0.1f);
            }
            // The beams, the board with its name, the two roofs.
            WardenPost(image, r, I(8), I(50), w - I(8), I(58), 0.05f, true);
            WardenPost(image, r, I(18), I(38), w - I(18), I(46), 0, true);
            for (int k = 0; k < 9; k++) WardenPost(image, r, I(24 + 13.4f * k), I(45), I(24 + 13.4f * k) + Math.Max(2, I(5)), I(51), 0.1f);
            WardenRoof(image, r, cx, I(36), I(78), I(30), I(21), I(9), Math.Max(3, I(4)));
            WardenRoof(image, r, cx, I(16), I(40), I(20), I(11), I(5), Math.Max(2, I(3)));
            WardenBox(image, (int)cx - I(12), I(38), (int)cx + I(12), I(60), light[2]);
            WardenBox(image, (int)cx - I(10), I(40), (int)cx + I(10), I(58), r[4]);
            int dot = Math.Max(1, I(2.1f));
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 7; x++)
                    if (WardenGreat(x, y)) WardenBox(image, (int)cx + (int)((x - 3.5f) * dot), I(49) + (int)((y - 3.5f) * dot), (int)cx + (int)((x - 3.5f) * dot) + dot, I(49) + (int)((y - 3.5f) * dot) + dot, live[0]);
            // The rope between the posts, thick and sagging, and what hangs from it.
            for (int x = (int)cx - inner; x < cx + inner; x++)
            {
                float u = (x + 0.5f - cx) / inner;
                int y0 = I(62) + (int)(I(8) * (1 - u * u));
                for (int k = 0; k < Math.Max(3, I(5)); k++) WardenDot(image, x, y0 + k, light[(x + 2 * k) % 6 < 2 ? 3 : k == 0 ? 0 : 1]);
            }
            for (int k = 0; k < 7; k++)
            {
                float u = (k - 3) / 3.4f;
                int x = (int)(cx + u * inner), y = I(66) + (int)(I(8) * (1 - u * u)), wide = Math.Max(4, I(8)), high = I(15 + 7 * (k % 2) + 4 * Math.Abs(k - 3));
                WardenTag(image, x - wide / 2, y, wide, high, k);
            }
            WardenEdge(image);
            WardenPeel(image, worn);
            WardenSink(image);
            return image;
        }

        // ---- the tower ----

        // Five storeys, each smaller than the one below, a roof on each and a spire. Variant 1: every window dark but for its edge.
        static PixelImage TowerOf(Rgba[] r, int w, int h, int variant, int worn)
        {
            const int Storeys = 5;
            var image = new PixelImage(w, h);
            float s = w / 160f, cx = w / 2f;
            int I(float v) => (int)Math.Round(v * s);
            Rgba[] light = Ramp5(FxRamp.Holy), live = Ramp5(FxRamp.Spirit);
            // The spire: a mast with square plates on it.
            WardenPost(image, light, (int)cx - Math.Max(1, I(1.2f)), I(1), (int)cx + Math.Max(1, I(1.2f)), I(26));
            for (int k = 0; k < 4; k++) WardenBox(image, (int)cx - I(3 + k), I(6 + 4 * k), (int)cx + I(3 + k), I(6 + 4 * k) + Math.Max(1, I(2)), light[k % 2 + 1]);
            float foot = 0;
            // From the lowest up, so each roof lies over the storey above it.
            for (int k = 0; k < Storeys; k++)
            {
                int n = Storeys - 1 - k;                         // 0 is the top one
                float half = 27 + 8.5f * n, body = 17 + 2.4f * n, eaves = 38 + 32 * n + 1.8f * n * n;
                int y0 = I(eaves), y1 = n == Storeys - 1 ? h : I(eaves + body + 14), x0 = (int)(cx - I(half * 0.62f)), x1 = (int)(cx + I(half * 0.62f));
                WardenBox(image, x0, y0, x1, y1, r[4]);
                int bays = 3, post = Math.Max(2, I(4));
                for (int b = 0; b < bays; b++)
                {
                    int left = x0 + (x1 - x0) * b / bays + post / 2, right = x0 + (x1 - x0) * (b + 1) / bays - post / 2;
                    if (b == 1 && n == Storeys - 1)
                    {
                        // The way in, full of light.
                        for (int y = y0 + I(5); y < h; y++)
                            for (int x = left; x < right; x++) WardenDot(image, x, y, Shade5(light, 0.02f + 0.7f * Math.Abs((x + 0.5f - left) / (right - left) - 0.5f), x, y));
                    }
                    else WardenWindow(image, r, left, y0 + I(6), right, Math.Min(y1, y0 + I(6 + body * 0.72f)), Math.Max(3, I(5)));
                }
                for (int b = 0; b <= bays; b++)
                {
                    int x = x0 + (x1 - x0) * b / bays;
                    WardenPost(image, r, x - post / 2, y0, x - post / 2 + post, y1, -0.08f);
                }
                // The rail round it.
                if (n < Storeys - 1)
                {
                    WardenBox(image, x0 - I(5), y0 + I(body + 5), x1 + I(5), y0 + I(body + 5) + Math.Max(1, I(2)), live[2]);
                    for (int x = x0 - I(5); x < x1 + I(5); x += Math.Max(3, I(5))) WardenBox(image, x, y0 + I(body + 5), x + 1, y0 + I(body + 11), live[3]);
                }
                WardenRoof(image, r, cx, y0, I(half), n == 0 ? I(3) : I(half * 0.55f), I(n == 0 ? 17 : 12), I(6 + 0.6f * n), Math.Max(3, I(4)));
                // Charms down from the corners and along the eaves.
                for (int b = -2; b <= 2; b++)
                {
                    if (b == 0) continue;
                    int wide = Math.Max(3, I(5)), x = (int)(cx + b * I(half) * 0.46f) - wide / 2;
                    WardenTag(image, x, y0 + (Math.Abs(b) == 2 ? -I(4) : I(3)), wide, I(Math.Abs(b) == 2 ? 15 : 9), n * 5 + b);
                }
                foot = eaves;
            }
            WardenEdge(image);
            WardenPeel(image, worn);
            WardenSink(image);
            return image;
        }

        // ---- the charm ----

        // One slip of paper, its script down the middle under a seal. Variant: four texts; +4 alight, the ink burning teal.
        static PixelImage SlipOf(Rgba[] r, int w, int h, int variant, int worn)
        {
            var image = new PixelImage(w, h);
            Rgba[] ink = Ramp5(FxRamp.Violet), live = Ramp5(FxRamp.Spirit);
            bool lit = (variant & 4) != 0;
            var pen = lit ? live : ink;
            int rim = Math.Max(2, w / 14), unit = Math.Max(1, w / 11), pitch = 6 * unit, cx = w / 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int edge = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
                    // The corners are cut and the foot is torn.
                    if (x + y < rim || w - 1 - x + y < rim || y > h - 2 - (int)(Noise(x / 2, variant, 641) * 3)) continue;
                    float shade = 0.2f + 0.24f * x / w + 0.14f * y / h + 0.1f * (PixelNoise.Value(x / 2, y / 5, 642) - 0.5f);
                    image[x, y] = edge < 1 ? r[0] : edge >= rim && edge < rim + Math.Max(1, unit / 2) ? pen[2] : Shade5(r, shade, x, y);
                }
            // The seal at its head: a square on its point within a square.
            int half = Math.Max(3, w / 4), sy = rim + half + 2 * unit;
            for (int y = -half; y <= half; y++)
                for (int x = -half; x <= half; x++)
                {
                    int far = Math.Max(Math.Abs(x), Math.Abs(y)), slant = Math.Abs(x) + Math.Abs(y);
                    if (far > half - unit || Math.Abs(slant - half * 0.6f) < unit * 0.8f) WardenDot(image, cx + x, sy + y, pen[lit ? 1 : 3]);
                }
            for (int y = sy + half + 2 * unit, n = 0; y + 5 * unit < h - rim - 2 * unit; y += pitch, n++)
                for (int b = 0; b < 5; b++)
                    for (int a = 0; a < 5; a++)
                        if (WardenInk(variant % 4 * 9 + n, a, b)) WardenBox(image, cx - 5 * unit / 2 + a * unit, y + b * unit, cx - 5 * unit / 2 + (a + 1) * unit, y + (b + 1) * unit, pen[lit ? n % 2 : 3]);
            if (worn > 0)
                // It burns up from the foot, its edge alight.
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (image[x, y].A == 0) continue;
                        float left = 1 - y / (float)h + 0.34f * (PixelNoise.Value(x / 3, y / 3, 643) - 0.5f), line = worn * 0.27f;
                        if (left < line) image[x, y] = default;
                        else if (left < line + 0.05f) image[x, y] = live[0];
                        else if (left < line + 0.1f) image[x, y] = live[2];
                    }
            return image;
        }

        // ---- the screen ----

        // One leaf of the folding screen: a lattice of lit panes and a charm on it. Variant 1 is lit up all over.
        static PixelImage ScreenOf(Rgba[] r, int w, int h, int variant, int worn)
        {
            var image = new PixelImage(w, h);
            Rgba[] line = Ramp5(FxRamp.Violet), pale = Ramp5(FxRamp.Holy);
            bool lit = (variant & 1) != 0;
            int rim = Math.Max(2, w / 12), across = 3, down = 5;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int edge = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
                    if (edge < rim) { image[x, y] = edge == 0 ? pale[lit ? 0 : 1] : line[edge == rim - 1 ? 3 : 1]; continue; }
                    float u = (x - rim) / (float)(w - 2 * rim) * across, v = (y - rim) / (float)(h - 2 * rim) * down;
                    int pane = (int)u + 3 * (int)v;
                    float fu = u - (int)u, fv = v - (int)v, unitU = across / (float)(w - 2 * rim), unitV = down / (float)(h - 2 * rim);
                    if (fu < unitU || fv < unitV) { image[x, y] = line[lit ? 1 : 2]; continue; }
                    // A streak of light slants over all the panes.
                    float slant = Math.Abs((x + y * 0.6f) / w % 1.1f - 0.5f);
                    Soft(image, x, y, r[lit ? (slant < 0.2f ? 0 : 1) : slant < 0.1f ? 0 : slant < 0.2f ? 1 : 2], (lit ? 0.9f : 0.55f) + 0.25f * (Noise(pane, variant, 651) - 0.4f) + (slant < 0.2f ? 0.2f : 0));
                }
            int wide = Math.Max(5, w / 3), high = Math.Max(8, h * 2 / 5);
            var slip = SlipOf(pale, wide, high, 1, 0);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                    if (slip[x, y].A > 0) WardenDot(image, (w - wide) / 2 + x, (h - high) / 2 + y, slip[x, y]);
            WardenPeel(image, worn, Math.Max(4, w / 7), Math.Max(5, h / 9));
            return image;
        }

        // ---- on the floor ----

        // A wave with four straight sides, on its side or on its point: a ruled rim, and behind it a comb of light, its corners strongest.
        static PixelImage SquareOf(Rgba[] r, int size, bool diamond, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, thick = Math.Max(6, R * (0.42f - 0.05f * worn));
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - R, v = y + 0.5f - R, au = Math.Abs(u), av = Math.Abs(v), depth, along;
                    if (diamond) { depth = (R - au - av) * 0.7071f; along = (au - av) * 0.7071f + (u > 0 ? 900 : 0) + (v > 0 ? 1800 : 0); }
                    else { depth = R - Math.Max(au, av); along = (au > av ? v : u) + (au > av ? 900 : 0) + (u + v > 0 ? 1800 : 0); }
                    if (depth < 0 || depth > thick) continue;
                    float corner = diamond ? Math.Max(au, av) / R : Math.Min(au, av) / R;
                    int slice = (int)(along + 4000) / 3;
                    float comb = 0.4f + 0.6f * Noise(slice, size / 32, 661), across = depth / (thick * comb);
                    // Two ruled lines, the inner one broken.
                    if (depth < 2.8f - 0.5f * worn) { if (worn < 2 || Noise(slice / 3, worn, 662) > 0.3f * (worn - 1)) image[x, y] = r[depth < 1.5f ? 0 : 1]; continue; }
                    if (depth > 6 && depth < 7.6f && slice % 6 != 0 && worn < 3) { image[x, y] = r[1]; continue; }
                    if (across > 1) continue;
                    Soft(image, x, y, Shade5(r, 0.16f + across * 0.8f - 0.12f * corner, x, y), (1 - across) * (0.95f - 0.2f * worn) + 0.12f * corner);
                }
            return image;
        }

        // The seal: squares in squares, a band of script between them, a square on its point, a block of bars in each corner
        // and one great letter. Variant: how many of its four corners are drawn (0 for all of them).
        static PixelImage SealOf(Rgba[] r, int size, int drawn, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f;
            Rgba[] pale = Ramp5(FxRamp.Holy), live = Ramp5(FxRamp.Spirit);
            const int cell = 8;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - R, v = y + 0.5f - R, au = Math.Abs(u), av = Math.Abs(v), far = Math.Max(au, av), depth = R - far, slant = (au + av) * 0.7071f;
                    if (drawn > 0 && (Math.Atan2(-v, u) / (Math.PI * 2) + 2.125) % 1 > drawn * 0.25f) continue;
                    if (worn > 0 && PixelNoise.Value(x / 5, y / 5, 671) * 0.75f + 0.25f * Noise(x / 2, y / 2, 672) < worn * 0.26f) continue;
                    float band = R * 0.1f + 3, inner = R - band - cell - 4;
                    // Lines.
                    if (depth < 2 || Math.Abs(far - inner) < 1) { image[x, y] = r[depth < 1 ? 0 : 1]; continue; }
                    if (depth > 4 && depth < 5) { image[x, y] = r[2]; continue; }
                    if (Math.Abs(slant - inner * 0.7071f) < 1.2f) { image[x, y] = live[0]; continue; }
                    if (Math.Abs(slant - inner * 0.7071f + 6) < 0.7f || Math.Abs(far - inner * 0.42f) < 0.8f) { image[x, y] = live[2]; continue; }
                    // Script, all round between the two frames.
                    if (depth > 6 && far > inner + 2)
                    {
                        int row = (int)Math.Floor(far - inner - (R - 6 - inner - 5) / 2), at = au > av ? y : x, n = at / cell + (au > av ? 40 : 0) + (u + v > 0 ? 90 : 0);
                        if (row < 0 || row > 4 || Math.Min(au, av) > inner) { Soft(image, x, y, r[3], 0.35f); continue; }
                        if (WardenInk(n, at % cell - 1, au > av ? row : 4 - row)) image[x, y] = pale[1];
                        else Soft(image, x, y, r[3], 0.35f);
                        continue;
                    }
                    // Three bars in each corner, outside the diamond, some of them broken.
                    float bx = au - inner * 0.76f, by = av - inner * 0.76f, half = inner * 0.15f;
                    if (Math.Abs(bx) < half && Math.Abs(by) < half)
                    {
                        int bar = (int)((by + half) / (2 * half) * 5), key = (u > 0 ? 1 : 0) + (v > 0 ? 2 : 0);
                        if (bar % 2 == 0 && !((bar / 2 + key) % 3 == 0 && Math.Abs(bx) < half * 0.22f)) { image[x, y] = r[0]; continue; }
                    }
                    // The letter in the middle, sunk in the floor so that whoever stands on it is seen; written last of all.
                    float unit = inner * 0.42f / 4.6f;
                    if (drawn == 0 && far < inner * 0.42f - 2 && WardenGreat((int)Math.Floor(u / unit + 3.5f), (int)Math.Floor(v / unit + 3.5f))) { Soft(image, x, y, r[1], 0.5f); continue; }
                    // And the floor within alight, strongest at the lines.
                    Soft(image, x, y, r[slant < inner * 0.7071f ? 3 : 2], slant < inner * 0.7071f ? 0.16f + 0.2f * slant / inner : 0.3f);
                }
            return image;
        }

        // The net: ropes laid slantwise in a square, a knot at each crossing. Variant 1 is drawn tight: every rope burning.
        static PixelImage NetOf(Rgba[] r, int size, int variant, int worn)
        {
            var image = new PixelImage(size, size);
            Rgba[] pale = Ramp5(FxRamp.Holy), live = Ramp5(FxRamp.Spirit);
            bool lit = (variant & 1) != 0;
            float R = size / 2f, pitch = size / 7f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - R, v = y + 0.5f - R, far = Math.Max(Math.Abs(u), Math.Abs(v)), a = (u + v) * 0.7071f, b = (u - v) * 0.7071f;
                    float da = Math.Abs(a - pitch * (float)Math.Round(a / pitch)), db = Math.Abs(b - pitch * (float)Math.Round(b / pitch));
                    if (worn > 0 && Noise((int)Math.Round(a / pitch * 2), (int)Math.Round(b / pitch * 2), 681) < worn * 0.27f) continue;
                    if (R - far < 4)
                    {
                        image[x, y] = pale[(x + y) % 7 < 2 ? 3 : R - far < 1.5f ? 0 : 1];
                        continue;
                    }
                    // A knot is a small square on its side.
                    if (Math.Max(da, db) < 4.6f) { image[x, y] = Math.Max(da, db) > 3.4f ? live[1] : pale[0]; continue; }
                    float rope = Math.Min(da, db);
                    if (rope < 1.8f)
                    {
                        float twist = (da < db ? b : a) + 900;
                        image[x, y] = lit ? pale[(int)twist % 6 < 2 ? 1 : 0] : r[(int)twist % 6 < 2 ? 3 : rope < 0.8f ? 0 : 1];
                        continue;
                    }
                    Soft(image, x, y, lit ? live[1] : r[3], (lit ? 0.62f : 0.4f) - rope / pitch);
                }
            return image;
        }

        // A band of script, two lines and the letters between them; variant 0 to 3 is how far it has run on; +4 burning.
        static PixelImage BandOf(Rgba[] r, int length, int tall, int variant, int worn)
        {
            var image = new PixelImage(length, tall);
            var pale = Ramp5(FxRamp.Holy);
            const int cell = 8;
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < length; x++)
                {
                    int run = x + (variant & 3) * 2, n = run / cell;
                    if (worn > 0 && Noise(n, 1, 691) < worn * 0.27f) continue;
                    if (y < 2 || y >= tall - 2) { image[x, y] = r[y == 0 || y == tall - 1 ? 1 : 0]; continue; }
                    if (WardenInk(n * 5 + 3, run % cell - 1, y - 5 + (tall - 14) / 2 + 1)) image[x, y] = pale[0];
                    else Soft(image, x, y, r[(variant & 4) != 0 ? 2 : 4], 0.75f);
                }
            return image;
        }
    }
}

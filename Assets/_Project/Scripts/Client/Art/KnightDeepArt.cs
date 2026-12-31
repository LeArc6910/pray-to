using System;
using static Game.Client.UltimateArt;

namespace Game.Client
{
    // The place of the black knight's leap (Docs/BossUltimate.md, WorldView.BlackKnight.Ultimates.cs): his hall broken
    // down to the deep under it, dark slabs with a red light between them, the knots where the splits meet, and what is
    // left of the floor when it falls. All in pixels from the middle of the hall, y down.
    static class KnightDeepArt
    {
        // Half the hall across and along.
        public const int HalfWide = 96, HalfLong = 224;
        // Chunks of the floor: two across, four along.
        public const int Across = 2, Along = 4;
        public const int PitWide = 192, PitHigh = 224, KnotSize = 60, RiftLong = 48, RiftHigh = 16, Slabs = 4;

        static readonly Rgba Void = new Rgba(9, 6, 10), Deep = new Rgba(46, 10, 13), Stone = new Rgba(43, 41, 49), StoneLit = new Rgba(74, 70, 80), StoneDark = new Rgba(24, 22, 29);
        static readonly Rgba Ember = new Rgba(104, 18, 18), Red = new Rgba(196, 40, 26), Hot = new Rgba(255, 132, 60), White = new Rgba(255, 232, 190);

        public static readonly Rgba VoidColor = new Rgba(9, 6, 10);

        // Whether the floor is still there: its edge broken off in steps.
        static bool Standing(float x, float y)
        {
            float bite = 1 + 8 * Smooth(y / 19f, x > 0 ? 3 : 7, 401) * Smooth(y / 7f, 1, 402), biteAlong = 1 + 8 * Smooth(x / 19f, y > 0 ? 3 : 7, 403) * Smooth(x / 7f, 1, 404);
            return MathF.Abs(x) < HalfWide - bite && MathF.Abs(y) < HalfLong - biteAlong;
        }

        // The slab a spot is of, how far it is from the split round it, and how the split lies.
        static (int Cell, float Edge, float LeanX, float LeanY) SlabAt(float x, float y)
        {
            const float size = 38;
            float bent = 3.2f * (Smooth(x / 9f, y / 9f, 411) - 0.5f);
            (x, y) = (x + bent, y - bent);
            int cx = (int)MathF.Floor(x / size), cy = (int)MathF.Floor(y / size), best = 0;
            float near = 1e9f, next = 1e9f, nx = 0, ny = 0, sx = 0, sy = 0;
            for (int oy = -2; oy <= 2; oy++)
                for (int ox = -2; ox <= 2; ox++)
                {
                    int ix = cx + ox, iy = cy + oy;
                    float px = (ix + 0.12f + 0.76f * PixelNoise.Value(ix, iy, 412)) * size, py = (iy + 0.12f + 0.76f * PixelNoise.Value(ix, iy, 413)) * size;
                    float d = MathF.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    if (d < near)
                    {
                        (next, sx, sy) = (near, nx, ny);
                        (near, nx, ny, best) = (d, px, py, (int)(PixelNoise.Hash(ix, iy, 414) & 0xFFFF));
                    }
                    else if (d < next) (next, sx, sy) = (d, px, py);
                }
            float wide = MathF.Max(1, MathF.Sqrt((sx - nx) * (sx - nx) + (sy - ny) * (sy - ny)));
            return (best, (next * next - near * near) / (2 * wide), (sx - nx) / wide, (sy - ny) / wide);
        }

        static Rgba Floor(float x, float y, int px, int py)
        {
            var (cell, edge, leanX, leanY) = SlabAt(x, y);
            float gap = 0.8f + 1.5f * Smooth(x / 33f, y / 33f, 421);
            // Dark in section till he comes down: what lights them is the split torn along them (Rift).
            if (edge < gap) return edge < gap - 1.3f ? Ember.Mix(Red, 0.12f) : edge < gap - 0.6f ? Ember.Mix(Void, 0.45f) : Void;
            float low = (cell & 7) / 7f, grain = PixelNoise.Value(px, py, 422);
            var stone = Stone.Mix(StoneDark, 0.15f + 0.45f * low);
            if (Smooth(x / 6f, y / 6f, 423) + 0.25f * grain > 0.86f) stone = stone.Mix(StoneDark, 0.5f);
            else if (grain > 0.93f) stone = stone.Mix(StoneLit, 0.3f);
            // Its upper and left side catches what light there is; the other is in its own shadow.
            float side = leanX * 0.6f + leanY;
            if (edge < gap + 1.6f) stone = side < -0.35f ? stone.Mix(StoneLit, 0.85f) : side > 0.35f ? StoneDark.Mix(Void, 0.4f) : stone.Mix(StoneDark, 0.4f);
            // The red coming up on the stones beside a split, in steps.
            float lit = gap + 5 - edge;
            if (lit > 0 && edge >= gap + 1.6f && ((px + py) & 1) == 0) stone = stone.Mix(Ember, 0.18f);
            // A crack or two of its own that lets nothing through.
            if ((cell & 24) == 8 && MathF.Abs(Smooth(x / 13f, y / 13f, 424) - 0.5f) < 0.022f) stone = StoneDark.Mix(Void, 0.5f);
            return stone;
        }

        // What is seen where the floor is not: its broken side under it, then the deep with a red haze far down.
        static Rgba Under(float x, float y, int px, int py, Func<float, float, bool> floor, bool plainFar)
        {
            for (int k = 1; k <= 15; k++)
                if (floor(x, y - k))
                {
                    if (k == 1) return Red;
                    float course = Smooth(x / 5f, y / 9f, 431);
                    return StoneDark.Mix(Void, k / 16f).Mix(Ember, course > 0.62f ? 0.55f : 0.08f);
                }
            float haze = Smooth(x / 26f, y / 26f, 432) * 0.7f + Smooth(x / 11f, y / 11f, 433) * 0.3f;
            if (plainFar) haze *= Math.Clamp(MathF.Min(124 - MathF.Abs(x), 252 - MathF.Abs(y)) / 14f, 0, 1);
            int bayer = ((px & 1) * 2 ^ (py & 1) * 3) * 4 + ((px >> 1 & 1) * 2 ^ (py >> 1 & 1) * 3);
            float step = haze * 3.4f - 1.1f + (bayer / 16f - 0.5f) * 0.7f;
            return step > 1 ? Deep : step > 0 ? Void.Mix(Deep, 0.5f) : Void;
        }

        public static PixelImage Chunk(int across, int along)
        {
            var image = new PixelImage(ChunkSize, ChunkSize);
            for (int y = 0; y < ChunkSize; y++)
                for (int x = 0; x < ChunkSize; x++)
                {
                    int px = (across - Across / 2) * ChunkSize + x, py = (along - Along / 2) * ChunkSize + y;
                    float fx = px + 0.5f, fy = py + 0.5f;
                    image[x, y] = !Standing(fx, fy) ? Under(fx, fy, px, py, Standing, true) : !Standing(fx + 1.5f, fy) || !Standing(fx - 1.5f, fy) || !Standing(fx, fy - 1.5f) ? StoneLit : Floor(fx, fy, px, py);
                }
            return image;
        }

        // The ground gone round a knot (its place from the middle of the hall), but for what holds the knot itself up.
        public static PixelImage Pit(float knotX, float knotY, float radius)
        {
            var image = new PixelImage(PitWide, PitHigh);
            bool Whole(float x, float y)
            {
                float dx = x - knotX, dy = y - knotY, far = MathF.Sqrt(dx * dx + dy * dy);
                float ragged = 9 * Smooth(x / 13f, y / 13f, 441) + 4 * Smooth(x / 5f, y / 5f, 442);
                return far > radius - ragged || far < 25 + 0.6f * ragged;
            }
            for (int y = 0; y < PitHigh; y++)
                for (int x = 0; x < PitWide; x++)
                {
                    int px = x - PitWide / 2, py = (int)MathF.Round(knotY) + y - PitHigh / 2;
                    float fx = px + 0.5f, fy = py + 0.5f;
                    if (!Standing(fx, fy) || Whole(fx, fy)) continue;
                    image[x, y] = Whole(fx + 1, fy) || Whole(fx - 1, fy) || Whole(fx, fy + 1) ? Hot : Under(fx, fy, px, py, Whole, false);
                }
            return image;
        }

        // A piece of the floor come loose, its broken side under it.
        public static PixelImage Slab(int which)
        {
            int size = 30 + 6 * which;
            var image = new PixelImage(size, size);
            const int thick = 6;
            bool In(float x, float y)
            {
                float dx = x - size / 2f, dy = y - (size - thick) / 2f, angle = MathF.Atan2(dy, dx) / (2 * MathF.PI) + 0.5f;
                int corners = 4 + which % 3, at = (int)(angle * corners);
                // Straight from one corner to the next.
                var (ax, ay) = Corner(at % corners);
                var (bx, by) = Corner((at + 1) % corners);
                return (bx - ax) * (dy - ay) - (by - ay) * (dx - ax) > 0;

                (float X, float Y) Corner(int k)
                {
                    float turn = (k / (float)corners - 0.5f) * 2 * MathF.PI, far = (0.62f + 0.38f * PixelNoise.Value(k, which, 451)) * (size / 2f - 1);
                    return (MathF.Cos(turn) * far, MathF.Sin(turn) * far * 0.86f);
                }
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    if (In(x, y))
                    {
                        float grain = PixelNoise.Value(x, y, 452 + which);
                        image[x, y] = !In(x, y - 1) || !In(x - 1, y) ? StoneLit : Smooth(x / 5f, y / 5f, 453 + which) > 0.66f ? Stone.Mix(StoneDark, 0.6f) : grain > 0.9f ? Stone.Mix(StoneLit, 0.3f) : Stone;
                        continue;
                    }
                    for (int k = 1; k <= thick; k++)
                        if (In(x, y - k))
                        {
                            image[x, y] = k == 1 ? Red : k == thick ? Ember : StoneDark.Mix(Ember, Smooth(x / 3f, y / 4f, 454) > 0.6f ? 0.4f : 0.1f);
                            break;
                        }
                }
            return image;
        }

        // A length of a split torn open, its ends in the middle of the picture's sides so that one follows another.
        public static PixelImage Rift(int which)
        {
            var image = new PixelImage(RiftLong, RiftHigh);
            for (int x = 0; x < RiftLong; x++)
            {
                float u = (x + 0.5f) / RiftLong, ends = MathF.Min(1, 5 * MathF.Min(u, 1 - u));
                float knee = u * 6 + 0.001f;
                int at = (int)knee;
                float a = PixelNoise.Value(at, which, 461) - 0.5f, b = PixelNoise.Value(at + 1, which, 461) - 0.5f;
                float middle = RiftHigh / 2f + 7 * (a + (b - a) * (knee - at)) * ends, half = 1.3f + 1.7f * PixelNoise.Value(x / 5, which, 462);
                for (int y = 0; y < RiftHigh; y++)
                {
                    float off = MathF.Abs(y + 0.5f - middle);
                    if (off < half * 0.45f) image[x, y] = White;
                    else if (off < half) image[x, y] = Hot;
                    else if (off < half + 1.1f) image[x, y] = Red;
                    else if (off < half + 2.2f) image[x, y] = y + 0.5f < middle ? Void : StoneLit.Mix(Ember, 0.5f);
                }
            }
            return image;
        }

        // Where the splits meet. 0 waiting, 1 struck: the stone driven in round it and the light out.
        static readonly string[] Digits =
        {
            "..##. .###. ..##. ..##. ..##. ..##. .####", ".###. ##.## ...## ..##. .##.. ##... #####", ".###. ##.## ...## ..##. ...## ##.## .###.", "...## ..### .#.## ##.## ##### ...## ...##",
        };

        // Which of his landings, 1 to 4, on a stud of black iron; with a way (of sixteen, from the right round against the
        // clock) the point it is seen over the edge of the picture by.
        public static PixelImage Tag(int number, int way)
        {
            const int Side = 33, Mid = Side / 2;
            var image = new PixelImage(Side, Side);
            Rgba gold = Rgba.Hex("#FFD678"), lit = Rgba.Hex("#FFF4D6"), dark = Rgba.Hex("#120D12"), iron = Rgba.Hex("#2A222B");
            double a = way * Math.PI / 8, cos = Math.Cos(a), sin = -Math.Sin(a);
            // How far a pixel is inside the point, below nothing outside of it.
            double Point(int x, int y)
            {
                double along = (x - Mid) * cos + (y - Mid) * sin, off = Math.Abs((y - Mid) * cos - (x - Mid) * sin);
                return way < 0 || along < 9 ? -9 : 15 - along - off * 0.8;
            }
            for (int y = 0; y < Side; y++)
                for (int x = 0; x < Side; x++)
                {
                    double r = Math.Sqrt((x - Mid) * (x - Mid) + (y - Mid) * (y - Mid)), point = Point(x, y);
                    if (r < 9.5) image[x, y] = r > 8.4 ? dark : r > 7 ? gold : r > 6.2 ? dark : iron;
                    else if (point >= 0) image[x, y] = gold;
                    else if (point > -1.7) image[x, y] = dark;
                }
            var rows = Digits[number - 1].Split(' ');
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == '#') image[Mid - 2 + x, Mid - 3 + y] = lit;
            return image;
        }

        // His shadow on its way down.
        public static PixelImage Falls()
        {
            var image = new PixelImage(17, 9);
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 17; x++)
                {
                    float r = (x - 8) * (x - 8) / 64f + (y - 4) * (y - 4) / 16f;
                    if (r <= 1.02f) image[x, y] = r > 0.72f ? new Rgba(214, 92, 70, 235) : new Rgba(18, 10, 14, 235);
                }
            return image;
        }

        public static PixelImage Knot(int struck)
        {
            var image = new PixelImage(KnotSize, KnotSize);
            const float c = KnotSize / 2f;
            const int rays = 7;
            for (int y = 0; y < KnotSize; y++)
                for (int x = 0; x < KnotSize; x++)
                {
                    float dx = x + 0.5f - c, dy = (y + 0.5f - c) * 1.15f, far = MathF.Sqrt(dx * dx + dy * dy);
                    if (far > c - 1) continue;
                    float turn = (MathF.Atan2(dy, dx) / (2 * MathF.PI) + 0.5f) * rays;
                    float best = 99;
                    for (int r = 0; r < rays; r++)
                    {
                        float reach = c * (0.62f + 0.36f * PixelNoise.Value(r, 1, 471));
                        if (far > reach) continue;
                        float bend = r + 0.5f + 0.42f * (PixelNoise.Value(r, (int)(far / 7), 472) * (1 - far % 7 / 7) + PixelNoise.Value(r, (int)(far / 7) + 1, 472) * (far % 7 / 7) - 0.5f);
                        float off = MathF.Abs(turn - bend);
                        off = MathF.Min(off, rays - off) * 2 * MathF.PI / rays * far;
                        best = MathF.Min(best, off - (1 - far / reach) * (struck == 1 ? 2.6f : 1.4f));
                    }
                    if (struck == 1 && far < 9 + 2 * PixelNoise.Value((int)(turn * 3), 2, 473)) image[x, y] = far < 4 ? White : far < 7 ? Hot : Red;
                    else if (best < 0.5f) image[x, y] = struck == 1 ? far < c * 0.55f ? Hot : Red : far < 6 ? Hot : Red;
                    else if (best < 1.5f) image[x, y] = struck == 1 ? Ember : Void;
                }
            return image;
        }

        // ---- the name ----

        // How many pictures the letters take to come down, and after them one with the splits run out.
        public const int NameFrames = 7;

        // The letters dropped into the slab one after another, however many there are, and the splits each knocks out of
        // the stone round it. Nothing is laid over a stroke.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height, count = Math.Max(1, words.Letters);
            var image = new PixelImage(w, h);
            // When a letter lands, in pictures: the last one in the last but one.
            float Lands(int letter) => 1 + (count < 2 ? 0 : letter * (NameFrames - 3f) / (count - 1));
            int Letter(int x, int y) => Math.Min(count - 1, (int)(words.Along(x, y) * count));
            // Whose ground a spot is: the nearest letter's, looked for outwards.
            int Near(int x, int y)
            {
                for (int r = 1; r <= 22; r += 2)
                    for (int k = 0; k < 16; k++)
                    {
                        int nx = x + (int)MathF.Round(r * MathF.Cos(k * MathF.PI / 8)), ny = y + (int)MathF.Round(r * MathF.Sin(k * MathF.PI / 8));
                        if (words[nx, ny]) return Letter(nx, ny);
                    }
                return -1;
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (words[x, y] || words.Out(x, y) > 18) continue;
                    float far = words.Out(x, y);
                    int letter = Near(x, y);
                    float since = letter < 0 ? -1 : frame - Lands(letter);
                    if (since < 0) continue;
                    // Splits off the letter: thin lines of the noise's middle, open near it and closing outward.
                    float reach = since < 1 ? 9 : 17, line = MathF.Min(MathF.Abs(Smooth(x / 10f, y / 8f, 481) - 0.5f), MathF.Abs(Smooth(x / 7f, y / 13f, 482) - 0.5f));
                    float open = 0.05f * (1 - far / reach);
                    if (far > 3.5f && far < reach && line < open) image[x, y] = line < open * 0.4f ? since < 1.5f ? Hot : Red : Ember;
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!words[x, y]) continue;
                    float since = frame - Lands(Letter(x, y));
                    if (since <= -1.6f) continue;
                    int up = since >= 0 ? 0 : (int)(-since * 26);
                    // Its shadow and the hole it made, under and round it.
                    if (since >= 0)
                        for (int oy = -2; oy <= 3; oy++)
                            for (int ox = -2; ox <= 3; ox++)
                                if (ox * ox + oy * oy <= 10 && image.Inside(x + ox, y + oy) && !words[x + ox, y + oy]) image[x + ox, y + oy] = Void;
                    float down = words.Down(y), deep = words.In(x, y);
                    var stone = since >= 0 && since < 1 ? White
                        : deep <= 1.2f && !words[x, y - 1] ? new Rgba(255, 250, 240)
                        : deep <= 1.2f && !words[x, y + 1] ? new Rgba(150, 46, 34)
                        : new Rgba(238, 232, 228).Mix(new Rgba(206, 150, 134), Math.Clamp((down - 0.45f) * 1.8f, 0, 1));
                    if (image.Inside(x, y - up)) image[x, y - up] = stone;
                }
            return image;
        }
    }
}

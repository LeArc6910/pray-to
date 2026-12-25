using System;

namespace Game.Client
{
    // Where the vein eater's two finishers are fought (Docs/BossUltimate.md 5), pixel by pixel from the middle of the hall,
    // y down. His hall is no square: which tiles of it are rock is asked of the map (Rock), so that where one can stand is
    // still to be seen in both.
    //
    // This one is 땅속 습격: the ground cut open like a cake, its layers of earth lying over each other in waves, stones and
    // shells in them, and the ore shining out of the rock that has not been dug.
    static class VeinSectionArt
    {
        // Pictures of UltimateArt.ChunkSize each way.
        public const int Across = 5;
        const int Size = UltimateArt.ChunkSize, Tile = 16;

        public static readonly Rgba Beyond = Rgba.Hex("#140E10");
        static readonly Rgba RockDark = Rgba.Hex("#1A1214"), Rock = Rgba.Hex("#231A1B"), RockLit = Rgba.Hex("#33272A"), Lip = Rgba.Hex("#A07E58"), LipLow = Rgba.Hex("#5C4636");
        static readonly Rgba Ink = Rgba.Hex("#150D0D");
        // The layers, each its own earth, all of them dim: what warns lies over them.
        static readonly Rgba[] Earths = { Rgba.Hex("#46332A"), Rgba.Hex("#564333"), Rgba.Hex("#3B3331"), Rgba.Hex("#4F3A2A"), Rgba.Hex("#443C35") };
        static readonly Rgba[] Ores = { Rgba.Hex("#8FA0B8"), Rgba.Hex("#3FBDB4"), Rgba.Hex("#E0692C") };
        static readonly Rgba[] OresLit = { Rgba.Hex("#DCE6F6"), Rgba.Hex("#B8FFF0"), Rgba.Hex("#FFC27A") };

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);

        // Whether the pixel is of the rock, its edge worn unevenly by a pixel or two. rock: by tiles from the middle's own.
        internal static bool[,] Rocks(int left, int up, int margin, Func<int, int, bool> rock)
        {
            int n = Size + 2 * margin;
            var solid = new bool[n, n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int px = left + x - margin, py = up + y - margin;
                    int wx = px + (int)MathF.Round(3.4f * (Smooth(px / 9f, py / 9f, 7101) - 0.5f)), wy = py + (int)MathF.Round(3.4f * (Smooth(px / 9f, py / 9f, 7102) - 0.5f));
                    solid[x, y] = rock((int)MathF.Floor(wx / (float)Tile), (int)MathF.Floor(wy / (float)Tile));
                }
            return solid;
        }

        // The layer a pixel is of, and how far down in it (0 to 1).
        static (int Layer, float Down) LayerAt(int px, int py)
        {
            float h = py + 15 * Smooth(px / 71f, py / 160f, 7110) + 4 * Smooth(px / 19f, py / 40f, 7111) + 400;
            const float thick = 37;
            int layer = (int)MathF.Floor(h / thick);
            return (layer, h / thick - layer);
        }

        public static PixelImage Floor(int cx, int cy, Func<int, int, bool> rock)
        {
            const int m = 8;
            int left = (int)((cx - Across / 2f) * Size), up = (int)((cy - Across / 2f) * Size);
            var image = new PixelImage(Size, Size);
            var solid = Rocks(left, up, m, rock);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int px = left + x, py = up + y, sx = x + m, sy = y + m;
                    if (solid[sx, sy])
                    {
                        bool below = !solid[sx, sy + 1] || !solid[sx, sy + 2], near = below || !solid[sx - 2, sy] || !solid[sx + 2, sy] || !solid[sx, sy - 2];
                        if (near) { image[x, y] = below ? Lip : LipLow; continue; }
                        bool close = !solid[sx, sy + 6] || !solid[sx - 5, sy] || !solid[sx + 5, sy] || !solid[sx, sy - 5];
                        image[x, y] = Ore(px, py) ?? Stone(px, py, close);
                        continue;
                    }
                    if (solid[sx, sy - 1] || solid[sx, sy - 2]) { image[x, y] = Ink; continue; }
                    bool dark = solid[sx, sy - 5] || solid[sx - 2, sy] || solid[sx + 2, sy] || solid[sx, sy + 1];
                    var c = Earth(px, py);
                    image[x, y] = dark ? c.Mix(Ink, 0.5f) : c;
                }
            return image;
        }

        // Rock in blocks, cracked between them.
        static Rgba Stone(int px, int py, bool close)
        {
            float a = Smooth(px / 13f, py / 9f, 7120), b = Smooth(px / 13f, (py - 1) / 9f, 7120);
            int step = (int)(a * 5), over = (int)(b * 5);
            var c = step < over ? RockLit : step > over ? RockDark : Rock;
            return close ? c.Mix(RockLit, 0.45f) : c.Mix(Beyond, 0.35f);
        }

        // Now and then a vein of ore in the rock, one kind to a place.
        static Rgba? Ore(int px, int py)
        {
            int gx = (int)MathF.Floor(px / 46f), gy = (int)MathF.Floor(py / 38f);
            if (!(OreIn(gx, gy) is (float mx, float my, int kind))) return null;
            for (int i = 0; i < 4; i++)
            {
                float x = mx + (i - 1.5f) * 7, y = my + 7 * (PixelNoise.Value(gx * 5 + i, gy, 7134) - 0.5f) + i * 1.5f, r = 2.4f + 2 * PixelNoise.Value(gx * 5 + i, gy, 7135);
                float dx = MathF.Abs(px - x), dy = MathF.Abs(py - y);
                if (dx + dy > r + 1.2f) continue;
                if (dx + dy > r) return Ink;
                return px < x && py < y ? OresLit[kind] : py > y + r * 0.35f ? Ores[kind].Mix(Ink, 0.45f) : Ores[kind];
            }
            return null;
        }

        // Where a vein lies, by its place in the rock (46 by 38 pixels each), in pixels from the middle; null for none.
        public static (float X, float Y, int Kind)? OreIn(int gx, int gy)
        {
            if (PixelNoise.Value(gx, gy, 7130) > 0.5f) return null;
            return (gx * 46 + 12 + 22 * PixelNoise.Value(gx, gy, 7131), gy * 38 + 10 + 18 * PixelNoise.Value(gx, gy, 7132), (int)(PixelNoise.Hash(gx, gy, 7133) % 3));
        }

        // The light on it: a small star, or a larger.
        public static PixelImage Glint(int kind, int frame)
        {
            var image = new PixelImage(9, 9);
            int reach = frame == 0 ? 2 : 4;
            for (int i = -reach; i <= reach; i++) image[4 + i, 4] = image[4, 4 + i] = Math.Abs(i) == reach ? Ores[kind] : OresLit[kind];
            image[4, 4] = Rgba.White;
            return image;
        }

        static Rgba Earth(int px, int py)
        {
            var (layer, down) = LayerAt(px, py);
            var c = Earths[((layer % Earths.Length) + Earths.Length) % Earths.Length];
            // Where one layer lies on another: a dark line under a light one.
            if (down < 0.028f) return c.Mix(Ink, 0.62f);
            if (down < 0.075f) return c.Mix(Lip, 0.3f);
            // Finer beds within it.
            if (layer % 2 == 0 && ((int)(down * 9) & 1) == 0) c = c.Scale(0.93f);
            int gx = (int)MathF.Floor(px / 15f), gy = (int)MathF.Floor(py / 11f);
            float pick = PixelNoise.Value(gx, gy, 7140);
            if (pick < 0.2f)
            {
                // A stone.
                float x = gx * 15 + 4 + 7 * PixelNoise.Value(gx, gy, 7141), y = gy * 11 + 3 + 5 * PixelNoise.Value(gx, gy, 7142), r = 1.4f + 1.6f * PixelNoise.Value(gx, gy, 7143);
                float dx = (px - x) / 1.5f, dy = py - y, d = MathF.Sqrt(dx * dx + dy * dy);
                if (d < r) return dy < -r * 0.2f ? c.Mix(Lip, 0.34f) : c.Mix(Ink, 0.12f);
                if (d < r + 1 && dy > 0) return c.Mix(Ink, 0.42f);
            }
            int fx = (int)MathF.Floor(px / 83f), fy = (int)MathF.Floor(py / 61f);
            if (PixelNoise.Value(fx, fy, 7150) < 0.34f)
            {
                // A shell, wound up.
                float x = px - fx * 83 - 20 - 40 * PixelNoise.Value(fx, fy, 7151), y = py - fy * 61 - 16 - 26 * PixelNoise.Value(fx, fy, 7152), d = MathF.Sqrt(x * x + y * y);
                if (d < 7.5f)
                {
                    float turn = (MathF.Atan2(y, x) / (2 * MathF.PI) + 1) % 1, wound = (d / 2.6f - turn + 4) % 1;
                    return d > 6.4f || wound < 0.42f ? c.Mix(Ink, 0.45f) : c.Mix(Lip, 0.42f);
                }
            }
            return PixelNoise.Value(px, py, 7160) < 0.035f ? c.Mix(Ink, 0.25f) : c;
        }

        // A layer that has come loose, tall pixels high: one of its pictures, side by side with the next.
        public static PixelImage Slab(int part, int tall)
        {
            var image = new PixelImage(Size, tall);
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < Size; x++)
                {
                    int px = part * Size + x;
                    float top = 2.4f * Smooth(px / 8f, 1, 7170), low = tall - 1 - 2.4f * Smooth(px / 8f, 9, 7171);
                    if (y < top || y > low) continue;
                    var c = Earth(px + 37 * 5, y + 11).Mix(Rgba.Hex("#A9855C"), 0.42f);
                    if (y < top + 2) c = Rgba.Hex("#E0BE8C");
                    else if (y > low - 3) c = Ink;
                    // Torn along its way.
                    else if (Smooth(px / 40f, y / 2.2f, 7172) > 0.77f) c = c.Mix(Ink, 0.4f);
                    image[x, y] = c;
                }
            return image;
        }

        // The floor split eight ways from where he is coming up, the ways the rocks will fly.
        public const int SplitSize = 256;

        public static PixelImage Split(int step)
        {
            var image = new PixelImage(SplitSize, SplitSize);
            float reach = new[] { 62f, 96f, 124f }[step];
            var glow = Rgba.Hex("#FFD58A");
            for (int way = 0; way < 8; way++)
            {
                float turn = way * MathF.PI / 4, cos = MathF.Cos(turn), sin = MathF.Sin(turn);
                for (float d = 12; d < reach; d += 0.5f)
                {
                    float off = 3.4f * (Smooth(d / 7f, way, 7180) - 0.5f), half = 2.3f * (1 - d / reach) + 0.6f;
                    for (float s = -half - 1; s <= half + 1; s += 0.5f)
                    {
                        int x = (int)(SplitSize / 2f + cos * d - sin * (off + s)), y = (int)(SplitSize / 2f + sin * d + cos * (off + s));
                        if (x < 0 || y < 0 || x >= SplitSize || y >= SplitSize) continue;
                        if (MathF.Abs(s) <= half) image[x, y] = glow;
                        else if (image[x, y].A == 0) image[x, y] = Ink.WithAlpha(210);
                    }
                }
            }
            return image;
        }

        // Earth heaved up into a heap, from the first crack over it (0) to its full height (HeapSteps - 1).
        public const int HeapWide = 44, HeapTall = 38, HeapSteps = 4;

        public static PixelImage Heap(int kind, int step, bool mine)
        {
            var image = new PixelImage(HeapWide, HeapTall);
            float high = new[] { 6f, 17f, 27f, 32f }[step], wide = new[] { 13f, 17f, 19f, 20f }[step];
            var pale = mine ? Rgba.Hex("#A79A92") : Rgba.Hex("#C49A6C");
            var lit = mine ? Rgba.Hex("#776C6A") : Rgba.Hex("#8E6A48");
            var mid = mine ? Rgba.Hex("#4B4346") : Rgba.Hex("#604432");
            var dark = mine ? Rgba.Hex("#2A2428") : Rgba.Hex("#38251D");
            // Blocks of it leaning on each other, the farther first.
            for (int i = 0; i < 6; i++)
            {
                float u = (i + 0.5f) / 6, side = (i * 0.382f + kind * 0.31f) % 1 * 2 - 1, foot = HeapTall - 9 + u * 6;
                float cx = HeapWide / 2f + side * wide * 0.66f, up = high * (1 - 0.55f * MathF.Abs(side)) * (0.72f + 0.4f * PixelNoise.Value(i, kind, 7190)), half = 4.2f + 3.4f * PixelNoise.Value(i, kind, 7191);
                float lean = 5 * (PixelNoise.Value(i, kind, 7192) - 0.5f) + side * 4;
                for (int y = (int)(foot - up); y <= foot; y++)
                    for (int x = (int)(cx - half - 6); x <= cx + half + 6; x++)
                    {
                        if (x < 0 || y < 0 || x >= HeapWide || y >= HeapTall) continue;
                        float rise = (foot - y) / MathF.Max(1, up), at = x - cx - lean * rise, w = half * (1 - 0.5f * rise * rise);
                        if (MathF.Abs(at) > w || y < foot - up + MathF.Abs(at) * 0.6f) continue;
                        bool edge = MathF.Abs(at) > w - 1 || y > foot - 1;
                        image[x, y] = edge ? dark : y < foot - up + MathF.Abs(at) * 0.6f + 2 ? pale : at < -w * 0.15f ? lit : at > w * 0.5f ? dark : mid;
                    }
            }
            return image;
        }

        // The name dug out of a wall of earth, letter by letter as it would be written, and the vein lit in what is dug.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float dug = new[] { 0f, 0.3f, 0.58f, 0.84f, 1.1f, 1.1f }[frame];
            var core = Rgba.Hex("#E9FFF8");
            var rim = Rgba.Hex("#4FD6C8");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float away = words.Out(x, y), edge = MathF.Min(MathF.Min(x, w - 1 - x) * 0.5f, MathF.Min(y, h - 1 - y)), broken = 1 + 7 * Smooth(x / 10f, y / 7f, 7201);
                    if (words[x, y] && words.Along(x, y) + 0.12f * (Smooth(x / 5f, y / 5f, 7202) - 0.5f) <= dug)
                    {
                        // Light in it comes with the last picture, and then it is all one colour.
                        image[x, y] = frame < 5 ? words.In(x, y) < 1.6f ? Rgba.Hex("#1E6F70") : Rgba.Hex("#0F2C30") : words.In(x, y) < 1.7f ? rim : core;
                        continue;
                    }
                    if (edge < broken) continue;
                    if (frame >= 4 && away < 2.8f) { image[x, y] = Ink; continue; }
                    var c = Earth(x + 900, y + 60);
                    if (frame >= 5 && away < 6) c = c.Mix(Rgba.Hex("#2E8C88"), 0.34f * (1 - away / 6));
                    image[x, y] = edge < broken + 1.4f ? c.Mix(Lip, 0.5f) : c.Scale(0.8f);
                }
            return image;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The night of the shrine samurai's ougi (Docs/Bosses.md 오의 천섬), which nothing else of hers has: still water under a
    // full moon where the court was, old cherry trees standing round it, and its name cut through before that moon. Drawn
    // for DarkOrder's far side as well as the floor: dim, blue and flat, so that whatever is marked stands out on it.
    static class SamuraiNightArt
    {
        // The water: Chunks by Chunks pictures of ChunkSize pixels about the middle of the court, each cut in two where
        // the last of the ougi runs across it (Slope down for each across), so that the halves can part.
        const int ChunkSize = UltimateArt.ChunkSize, Whole = UltimateArt.Whole;
        public const float Slope = 0.42f;

        static readonly Rgba Deep = new Rgba(13, 17, 38), Water = new Rgba(19, 26, 54), Lit = new Rgba(33, 44, 82);
        static readonly Rgba MoonDim = new Rgba(56, 70, 116), MoonLit = new Rgba(86, 102, 152), MoonEdge = new Rgba(40, 52, 94);
        static readonly Rgba PetalLit = new Rgba(196, 136, 168), PetalDim = new Rgba(116, 78, 116);

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);

        public static PixelImage Floor(int across, int down, int half)
        {
            var image = new PixelImage(ChunkSize, ChunkSize);
            int left = across * ChunkSize - Whole / 2, top = down * ChunkSize - Whole / 2;
            for (int y = 0; y < ChunkSize; y++)
                for (int x = 0; x < ChunkSize; x++)
                {
                    int wx = left + x, wy = top + y;
                    if (UltimateArt.HalfOf(wx + 0.5f, wy + 0.5f, Slope) != half) continue;
                    image[x, y] = WaterAt(wx, wy);
                }
            for (int i = 0; i < 150; i++)
            {
                // Petals lying on it, more of them toward the trees; each on a darker line of its own reflection.
                int px = (int)(PixelNoise.Value(i, 1, 71) * Whole) - Whole / 2, py = (int)(PixelNoise.Value(i, 2, 71) * Whole) - Whole / 2;
                if (MathF.Sqrt(px * px + py * py) < 150 * PixelNoise.Value(i, 3, 71)) continue;
                var color = PixelNoise.Value(i, 4, 71) < 0.4f ? PetalLit : PetalDim;
                bool wide = PixelNoise.Value(i, 5, 71) < 0.5f;
                void Dot(int dx, int dy, Rgba c)
                {
                    int x = px + dx - left, y = py + dy - top;
                    if (image.Inside(x, y) && image.IsSet(x, y)) image[x, y] = c;
                }
                Dot(0, 0, color);
                Dot(1, 0, color);
                Dot(1, 1, color.Scale(0.85f));
                if (wide)
                {
                    Dot(1, -1, color.Mix(Rgba.White, 0.15f));
                    Dot(2, 0, color);
                }
                else Dot(0, 1, color.Scale(0.85f));
                Dot(0, 2, Deep);
                Dot(1, 2, Deep);
            }
            return image;
        }

        static Rgba WaterAt(int x, int y)
        {
            // Flat bands of a slow swell, wider than they are high.
            float swell = Smooth(x / 46f, y / 15f, 61) * 0.65f + Smooth(x / 17f, y / 6f, 62) * 0.35f;
            float far = MathF.Sqrt(x * x + y * y);
            float dither = ((x & 1) * 2 + (x + y & 1)) / 3f * 0.05f;
            var color = swell + dither > 0.63f ? Lit.Mix(Water, 0.45f) : swell + dither > 0.4f ? Water : Deep;
            // The moon lying in it, its rows pushed aside by the swell, broken toward its foot.
            float push = MathF.Sin(y * 0.33f + 2 * Smooth(y / 9f, 3, 63)) * (1.5f + 3.5f * Math.Clamp((y + 70) / 140f, 0, 1));
            float moon = MathF.Sqrt((x + push) * (x + push) + y * y);
            if (moon < 80)
            {
                bool gap = y > 6 && Smooth(x / 30f, y / 2.6f, 64) < 0.2f + 0.3f * (y / 80f);
                if (!gap)
                {
                    float seas = Smooth(x / 21f + 4, y / 17f + 9, 65);
                    color = moon > 77 ? MoonLit : seas > 0.6f ? MoonEdge.Mix(MoonDim, 0.5f) : seas + dither > 0.36f ? MoonDim : MoonDim.Mix(MoonLit, 0.35f);
                }
            }
            else if (moon < 96 && (x + y & 1) == 0 && moon < 84 + 12 * PixelNoise.Value(x, y, 66)) color = color.Mix(MoonDim, 0.4f);
            // Rings going out from where the petals fell.
            for (int i = 0; i < 5; i++)
            {
                float cx = (PixelNoise.Value(i, 7, 72) - 0.5f) * 300, cy = (PixelNoise.Value(i, 8, 72) - 0.5f) * 280;
                float ring = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy) * 2.6f);
                if (ring < 27 && (MathF.Abs(ring - 26) < 0.7f || MathF.Abs(ring - 17) < 0.7f || MathF.Abs(ring - 8) < 0.7f)) color = color.Mix(MoonLit, 0.32f);
            }
            // Darker toward the shore, under the trees.
            return far > 150 ? color.Scale(1 - Math.Min(0.35f, (far - 150) / 160)) : color;
        }

        // The dark round the court.
        public static readonly Rgba Night = new Rgba(9, 10, 26);

        // ---- the trees ----

        static readonly Rgba Bark = new Rgba(32, 24, 42), BarkLit = new Rgba(62, 50, 78), BarkEdge = new Rgba(112, 102, 146);
        static readonly Rgba[] Bloom = { new Rgba(58, 36, 72), new Rgba(98, 60, 104), new Rgba(150, 96, 140), new Rgba(206, 150, 184), new Rgba(248, 214, 230) };

        public const int TreeWidth = 164, TreeHeight = 304, BoughWidth = 256, BoughHeight = 132;

        // One old cherry tree on the left of the court, and the bough that hangs over the top of it; those on the right are
        // the same turned round. Neither reaches in over the floor.
        public static PixelImage Tree() => Grown(new PixelImage(TreeWidth, TreeHeight), false);

        static PixelImage _bough;

        // One of so many upright strips of the blossom overhead, from the left.
        public static PixelImage BoughStrip(int strip, int of)
        {
            _bough ??= Grown(new PixelImage(BoughWidth, BoughHeight), true);
            int wide = BoughWidth / of;
            var image = new PixelImage(wide, BoughHeight);
            for (int y = 0; y < BoughHeight; y++)
                for (int x = 0; x < wide; x++) if (_bough.IsSet(strip * wide + x, y)) image[x, y] = _bough[strip * wide + x, y];
            return image;
        }

        static PixelImage Grown(PixelImage image, bool bough)
        {
            var tufts = new List<(float X, float Y, float R)>();
            void Limb(float x, float y, float way, float thick, float length, int depth, int seed)
            {
                float bend = (PixelNoise.Value(seed, 1, 81) - 0.5f) * 0.05f;
                for (float s = 0; s < length; s++)
                {
                    float t = s / length, r = thick * (1 - 0.6f * t);
                    // The trunk leans and comes back; every limb wanders.
                    if (seed == 5) way = 1.5f + 0.34f * MathF.Sin(s / 26);
                    else way += bend + (PixelNoise.Value(seed, (int)(s / 9), 82) - 0.5f) * 0.09f;
                    x += MathF.Cos(way);
                    y -= MathF.Sin(way);
                    for (int dy = -(int)r - 1; dy <= r + 1; dy++)
                        for (int dx = -(int)r - 1; dx <= r + 1; dx++)
                        {
                            if (dx * dx + dy * dy > r * r) continue;
                            int px = (int)x + dx, py = (int)y + dy;
                            if (!image.Inside(px, py)) continue;
                            // The moon stands over the court, to the right of it.
                            float side = (dx * 0.9f - dy * 0.35f) / Math.Max(1, r);
                            bool groove = PixelNoise.Value(px / 2, py / 5, 83) < 0.3f;
                            image[px, py] = side > 0.72f && !groove ? BarkEdge : side > 0.25f && !groove ? BarkLit : Bark;
                        }
                    if (depth > 0 && s > length * 0.35f && PixelNoise.Value(seed, (int)s, 84) < 0.05f + 0.02f * (3 - depth))
                    {
                        float off = 0.55f + 0.5f * PixelNoise.Value(seed, (int)s, 85);
                        Limb(x, y, way + (((int)s & 1) == 0 ? off : -off), Math.Max(1.2f, r * 0.62f), length * 0.55f, depth - 1, seed * 7 + (int)s + 1);
                    }
                    if (depth <= 1 && seed != 5 && PixelNoise.Value(seed, (int)s, 86) < 0.09f) tufts.Add((x, y, 6 + 9 * PixelNoise.Value(seed, (int)s, 87)));
                }
                if (seed != 5) tufts.Add((x, y, 11 + 6 * PixelNoise.Value(seed, 9, 88)));
            }
            if (bough) Limb(-6, 30, 0.02f, 9, 236, 3, 53);
            else
            {
                Limb(30, TreeHeight + 4, 1.5f, 17, 176, 0, 5);
                Limb(36, 150, 1.02f, 9, 112, 3, 11);
                Limb(30, 172, 0.5f, 8, 96, 2, 23);
                Limb(26, 146, 1.9f, 8, 84, 3, 37);
            }
            tufts.Sort((a, b) => a.Y.CompareTo(b.Y));
            // Each tuft dark first and then lit from over the court, in clumps of a few pixels.
            foreach (var (cx, cy, r) in tufts)
                for (int y = (int)(cy - r); y <= cy + r; y++)
                    for (int x = (int)(cx - r); x <= cx + r; x++)
                    {
                        float dx = (x - cx) / r, dy = (y - cy) / r, d = dx * dx + dy * dy;
                        float ragged = 1 - 0.55f * PixelNoise.Value(x / 3, y / 3, 91);
                        if (d > ragged || !image.Inside(x, y)) continue;
                        float light = 0.42f + 0.34f * dx - 0.42f * dy + 0.4f * (PixelNoise.Value(x / 2, y / 2, 92) - 0.5f) + 0.16f * (PixelNoise.Value(x, y, 93) - 0.5f);
                        image[x, y] = Bloom[light > 0.92f ? 4 : light > 0.7f ? 3 : light > 0.45f ? 2 : light > 0.2f ? 1 : 0];
                    }
            return image;
        }

        // ---- shapes ----

        internal static void Poly(PixelImage image, Rgba color, params float[] at)
        {
            int n = at.Length / 2;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    bool inside = false;
                    float px = x + 0.5f, py = y + 0.5f;
                    for (int i = 0, j = n - 1; i < n; j = i++)
                        if (at[i * 2 + 1] > py != at[j * 2 + 1] > py && px < (at[j * 2] - at[i * 2]) * (py - at[i * 2 + 1]) / (at[j * 2 + 1] - at[i * 2 + 1]) + at[i * 2]) inside = !inside;
                    if (inside) image[x, y] = color;
                }
        }

        internal static void Oval(PixelImage image, Rgba color, float cx, float cy, float rx, float ry)
        {
            for (int y = Math.Max(0, (int)(cy - ry)); y <= Math.Min(image.Height - 1, cy + ry); y++)
                for (int x = Math.Max(0, (int)(cx - rx)); x <= Math.Min(image.Width - 1, cx + rx); x++)
                    if ((x + 0.5f - cx) * (x + 0.5f - cx) / (rx * rx) + (y + 0.5f - cy) * (y + 0.5f - cy) / (ry * ry) <= 1) image[x, y] = color;
        }

        internal static void Stroke(PixelImage image, Rgba color, float x0, float y0, float x1, float y1, float thick)
        {
            int steps = (int)(2 * Math.Max(MathF.Abs(x1 - x0), MathF.Abs(y1 - y0))) + 1;
            for (int i = 0; i <= steps; i++)
            {
                float x = x0 + (x1 - x0) * i / steps, y = y0 + (y1 - y0) * i / steps;
                if (thick <= 1) { if (image.Inside((int)x, (int)y)) image[(int)x, (int)y] = color; }
                else Oval(image, color, x, y, thick / 2, thick / 2);
            }
        }

        // ---- its name ----

        static readonly Rgba Ink = new Rgba(10, 6, 20), Steel = new Rgba(196, 208, 244), Unlit = new Rgba(30, 30, 62), Rim = new Rgba(120, 136, 196);
        static readonly Rgba Blush = new Rgba(244, 158, 198), BlushDeep = new Rgba(150, 66, 116);

        public const int NameFrames = 4;

        // The name of it (boss_attacks.csv) before the moon, the way a blade is shown: dark in the scabbard, only its
        // edge caught by the light (0); drawn, one line through all of it (1); the halves slipped along that line and lit
        // (2); and lying still in it, petals over them (3).
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float cx = w / 2f, cy = h / 2f, round = h * 0.47f, slope = MathF.Min(Slope, 0.8f * h / w);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // The moon, dim enough for the letters to stand on.
                    float far = MathF.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    if (far < round) image[x, y] = far > round - 1.6f ? MoonLit : Smooth(x / 17f, y / 13f, 95) > 0.6f ? MoonEdge : MoonDim;
                }
            int slip = frame < 2 ? 0 : 3;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float line = y + 0.5f - cy - (x + 0.5f - cx) * slope;
                    // Each half a little along the cut from where it was written.
                    int from = line < 0 ? x + slip : x - slip;
                    float parted = MathF.Abs(line);
                    if (words[from, y])
                    {
                        float down = words.Down(y), deep = words.In(from, y);
                        if (frame == 0) image[x, y] = !words[from, y - 1] || !words[from - 1, y] && !words[from - 1, y - 1] ? Rim : Unlit;
                        else if (frame == 1) image[x, y] = Rgba.White;
                        else if (parted < 1.2f) image[x, y] = Ink;
                        else image[x, y] = parted < 3.4f ? Rgba.White : deep <= 1 && !words[from, y + 1] ? Blush : down < 0.46f ? new Rgba(252, 250, 255) : down < 0.72f ? Rgba.White.Mix(Steel, 0.5f + Grain(x, y)) : Steel.Mix(Blush, down > 0.88f ? 0.45f : 0.2f);
                    }
                    else if (words.Out(from, y) <= 2.5f || words.Out(from - 1, y - 2) <= 2.5f) image[x, y] = Ink;
                    else if (frame >= 2 && words.Out(from, y) <= 3.6f) image[x, y] = BlushDeep;
                }
            // The line itself, right across and past the letters.
            if (frame is 1 or 2)
                for (int x = 0; x < w; x++)
                {
                    float at = cy + (x + 0.5f - cx) * slope, ends = MathF.Min(1, 8f * MathF.Min(x + 1, w - x) / w), thick = (frame == 1 ? 3.4f : 1) * ends;
                    for (int y = (int)(at - 5); y <= at + 5; y++)
                    {
                        if (!image.Inside(x, y)) continue;
                        float off = MathF.Abs(y + 0.5f - at);
                        if (off <= thick / 2) image[x, y] = Rgba.White;
                        else if (frame == 1 && off <= thick / 2 + 1.5f) image[x, y] = Blush;
                    }
                }
            if (frame < 2) return image;
            // Petals let go by it, beside the letters rather than over them.
            for (int i = 0; i < 46; i++)
            {
                int x = (int)(PixelNoise.Value(i, 1, 97) * w) + (frame == 3 ? 3 : 0), y = (int)(PixelNoise.Value(i, 2, 97) * h) + (frame == 3 ? 4 : 0);
                if (words.Out(x, y) < 5) continue;
                var color = i % 3 == 0 ? new Rgba(255, 206, 226) : i % 3 == 1 ? Blush : PetalLit;
                foreach (var (dx, dy) in i % 2 == 0 ? new[] { (0, 0), (1, 0), (1, 1), (2, 1) } : new[] { (0, 1), (1, 0), (1, 1) })
                    if (image.Inside(x + dx, y + dy)) image[x + dx, y + dy] = color;
            }
            return image;
        }

        static float Grain(int x, int y) => (((x & 1) * 2 + (x + y & 1)) / 3f - 0.5f) * 0.6f;
    }
}

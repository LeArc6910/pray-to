using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The night of the shrine samurai's ougi (Docs/Bosses.md 오의 천섬), which nothing else of hers has: still water under a
    // full moon where the court was, old cherry trees standing round it, and her face under the hat as she draws. Drawn
    // for DarkOrder's far side as well as the floor: dim, blue and flat, so that whatever is marked stands out on it.
    static class SamuraiNightArt
    {
        // The water: Chunks by Chunks pictures of ChunkSize pixels about the middle of the court, each cut in two where
        // the last of the ougi runs across it (Slope down for each across), so that the halves can part.
        public const int ChunkSize = 128, Chunks = 3;
        public const float Slope = 0.42f;
        const int Whole = ChunkSize * Chunks;

        static readonly Rgba Deep = new Rgba(13, 17, 38), Water = new Rgba(19, 26, 54), Lit = new Rgba(33, 44, 82);
        static readonly Rgba MoonDim = new Rgba(56, 70, 116), MoonLit = new Rgba(86, 102, 152), MoonEdge = new Rgba(40, 52, 94);
        static readonly Rgba PetalLit = new Rgba(196, 136, 168), PetalDim = new Rgba(116, 78, 116);

        static float Smooth(float x, float y, int salt)
        {
            int left = (int)MathF.Floor(x), top = (int)MathF.Floor(y);
            float u = x - left, v = y - top;
            (u, v) = (u * u * (3 - 2 * u), v * v * (3 - 2 * v));
            float a = PixelNoise.Value(left, top, salt), b = PixelNoise.Value(left + 1, top, salt), c = PixelNoise.Value(left, top + 1, salt), d = PixelNoise.Value(left + 1, top + 1, salt);
            return (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v;
        }

        // Which half of the parted water a pixel is of: 0 over the cut, 1 under it (x and y from the middle, y down).
        static int HalfOf(float x, float y) => y < x * Slope ? 0 : 1;

        // Whether any of a chunk is in that half.
        public static bool Holds(int across, int down, int half)
        {
            for (int corner = 0; corner < 4; corner++)
                if (HalfOf((across + (corner & 1)) * ChunkSize - Whole / 2f, (down + (corner >> 1)) * ChunkSize - Whole / 2f) == half) return true;
            return false;
        }

        public static PixelImage Floor(int across, int down, int half)
        {
            var image = new PixelImage(ChunkSize, ChunkSize);
            int left = across * ChunkSize - Whole / 2, top = down * ChunkSize - Whole / 2;
            for (int y = 0; y < ChunkSize; y++)
                for (int x = 0; x < ChunkSize; x++)
                {
                    int wx = left + x, wy = top + y;
                    if (HalfOf(wx + 0.5f, wy + 0.5f) != half) continue;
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

        // The shore of the dark round the court: night at the top of it, let through more and more toward the bottom.
        public static readonly Rgba Night = new Rgba(9, 10, 26);

        public static PixelImage Shore()
        {
            var image = new PixelImage(ChunkSize, 28);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    int bayer = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);
                    if (1 - (y + 0.5f) / image.Height > (bayer + 0.5f) / 16) image[x, y] = Night;
                }
            return image;
        }

        // ---- the trees ----

        static readonly Rgba Bark = new Rgba(32, 24, 42), BarkLit = new Rgba(62, 50, 78), BarkEdge = new Rgba(112, 102, 146);
        static readonly Rgba[] Bloom = { new Rgba(58, 36, 72), new Rgba(98, 60, 104), new Rgba(150, 96, 140), new Rgba(206, 150, 184), new Rgba(248, 214, 230) };

        public const int TreeWidth = 164, TreeHeight = 304, BoughWidth = 256, BoughHeight = 132;

        // One old cherry tree on the left of the court, and the bough that hangs over the top of it; those on the right are
        // the same turned round. Neither reaches in over the floor.
        public static PixelImage Tree() => Grown(new PixelImage(TreeWidth, TreeHeight), false);

        public static PixelImage Bough() => Grown(new PixelImage(BoughWidth, BoughHeight), true);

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

        // ---- her face ----

        public const int FaceWidth = 224, FaceHeight = 112;

        static readonly Rgba Ink = new Rgba(12, 6, 14), Hair = new Rgba(26, 22, 38), HairLit = new Rgba(66, 62, 96);
        static readonly Rgba Skin = new Rgba(226, 188, 150), SkinShade = new Rgba(166, 118, 112), SkinDark = new Rgba(84, 52, 70), SkinDeep = new Rgba(50, 30, 50);
        static readonly Rgba Straw = new Rgba(178, 142, 94), StrawLit = new Rgba(226, 198, 146), StrawShade = new Rgba(122, 88, 60), StrawDark = new Rgba(62, 42, 40);
        static readonly Rgba Cloth = new Rgba(104, 30, 40), ClothLit = new Rgba(158, 58, 66), ClothShade = new Rgba(58, 16, 32);
        static readonly Rgba Gold = new Rgba(212, 170, 72), GoldLit = new Rgba(255, 232, 150), GoldShade = new Rgba(128, 86, 40);
        static readonly Rgba Steel = new Rgba(214, 224, 234), Wrap = new Rgba(118, 88, 60);

        static void Poly(PixelImage image, Rgba color, params float[] at)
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

        static void Oval(PixelImage image, Rgba color, float cx, float cy, float rx, float ry)
        {
            for (int y = Math.Max(0, (int)(cy - ry)); y <= Math.Min(image.Height - 1, cy + ry); y++)
                for (int x = Math.Max(0, (int)(cx - rx)); x <= Math.Min(image.Width - 1, cx + rx); x++)
                    if ((x + 0.5f - cx) * (x + 0.5f - cx) / (rx * rx) + (y + 0.5f - cy) * (y + 0.5f - cy) / (ry * ry) <= 1) image[x, y] = color;
        }

        static void Stroke(PixelImage image, Rgba color, float x0, float y0, float x1, float y1, float thick)
        {
            int steps = (int)(2 * Math.Max(MathF.Abs(x1 - x0), MathF.Abs(y1 - y0))) + 1;
            for (int i = 0; i <= steps; i++)
            {
                float x = x0 + (x1 - x0) * i / steps, y = y0 + (y1 - y0) * i / steps;
                if (thick <= 1) { if (image.Inside((int)x, (int)y)) image[(int)x, (int)y] = color; }
                else Oval(image, color, x, y, thick / 2, thick / 2);
            }
        }

        // The hat low over her eyes and the sword stood before her, her thumb at its guard. Drawn: the guard pushed up
        // from the scabbard, a finger of steel bare, and the light of it in her eyes.
        public static PixelImage Face(bool drawn)
        {
            var image = new PixelImage(FaceWidth, FaceHeight);
            // The moon behind her.
            Oval(image, new Rgba(120, 134, 186), 92, 46, 68, 68);
            Oval(image, new Rgba(198, 208, 236), 92, 46, 64, 64);
            for (int y = 0; y < FaceHeight; y++)
                for (int x = 24; x < 160; x++)
                    if (image[x, y].R == 198 && Smooth(x / 19f, y / 15f, 95) > 0.62f) image[x, y] = new Rgba(172, 184, 220);
            // Her hair, bound behind and blown to the left: one mass of it, a few strands lit.
            Poly(image, Hair, 78, 56, 60, 58, 44, 64, 30, 66, 40, 71, 34, 77, 47, 78, 43, 86, 56, 84, 54, 91, 68, 86, 80, 84);
            for (int i = 0; i < 9; i++)
            {
                float from = 74 + i * 1.5f, to = 24 + i * 3.4f + 7 * PixelNoise.Value(i, 1, 96), high = 66 + i * 3 + 6 * PixelNoise.Value(i, 2, 96);
                Stroke(image, i % 3 == 0 ? HairLit : Hair, from, 60 + i, (from + to) / 2, high - 6, i % 3 == 0 ? 2 : 4);
                Stroke(image, i % 3 == 0 ? HairLit : Hair, (from + to) / 2, high - 6, to, high, i % 3 == 0 ? 2 : 3);
            }
            // Shoulders and the crossed collar.
            Poly(image, Ink, 26, 112, 40, 96, 70, 86, 124, 86, 152, 95, 170, 112);
            Poly(image, Cloth, 28, 112, 42, 98, 71, 88, 123, 88, 151, 97, 167, 112);
            Poly(image, ClothShade, 28, 112, 42, 98, 60, 92, 70, 112);
            Poly(image, ClothLit, 122, 89, 149, 98, 160, 107, 134, 96);
            Poly(image, Ink, 80, 80, 114, 80, 116, 92, 98, 112, 90, 112, 76, 92);
            Poly(image, SkinShade, 82, 78, 112, 78, 113, 90, 98, 108, 92, 106, 80, 90);
            Poly(image, SkinDark, 82, 78, 112, 78, 112, 88, 97, 97, 81, 88);
            Poly(image, new Rgba(226, 222, 232), 73, 90, 79, 88, 104, 112, 92, 112);
            Poly(image, new Rgba(226, 222, 232), 115, 88, 121, 90, 104, 112, 97, 106);
            Poly(image, new Rgba(150, 146, 176), 73, 90, 75, 89, 97, 112, 92, 112);
            // The face, narrow, a little turned to the sword.
            Poly(image, Ink, 71, 40, 125, 40, 125, 68, 119, 82, 107, 93, 99, 93, 84, 85, 73, 70);
            Poly(image, Skin, 73, 40, 123, 40, 123, 67, 117, 80, 106, 91, 100, 91, 86, 83, 75, 69);
            Poly(image, SkinShade, 73, 40, 84, 40, 84, 66, 91, 80, 103, 91, 100, 91, 86, 83, 75, 69);
            // All of it under the brim lies in its shadow.
            Poly(image, SkinShade, 73, 40, 123, 40, 123, 70, 108, 66, 90, 69, 75, 72);
            Poly(image, SkinDark, 73, 40, 123, 40, 123, 63, 108, 60, 90, 63, 75, 66);
            // Nose and mouth.
            Stroke(image, SkinShade, 108, 66, 111, 73, 1);
            Stroke(image, SkinShade, 109, 66, 112, 73, 1);
            Stroke(image, SkinDark, 107, 75, 111, 75, 1);
            Stroke(image, SkinDark, 101, 81, 112, 80, 1);
            Stroke(image, new Rgba(190, 96, 104), 103, 82, 110, 82, 1);
            // The eyes: narrow in the dark of the hat; with the steel bare its light is in them.
            void Eye(float x0, float x1, float y)
            {
                Stroke(image, Ink, x0 - 1, y - 2.2f, x1 + 1, y - 0.6f, 2.4f);
                Stroke(image, drawn ? new Rgba(236, 240, 252) : new Rgba(134, 108, 132), x0 + 1, y, x1 - 1, y + 0.8f, 1);
                Stroke(image, drawn ? new Rgba(236, 240, 252) : new Rgba(104, 78, 106), x0 + 2, y + 1, x1 - 2, y + 1.4f, 1);
                float iris = (x0 + x1) / 2 + 2;
                image.Fill((int)iris - 1, (int)y, 4, 3, drawn ? new Rgba(255, 92, 122) : new Rgba(58, 26, 48));
                image.Fill((int)iris, (int)y, 2, 1, drawn ? Rgba.White : new Rgba(120, 84, 116));
                Stroke(image, SkinDeep, x0 + 1, y + 3, x1 - 1, y + 3.4f, 1);
            }
            Eye(82, 96, 58);
            Eye(105, 118, 58);
            // Locks before the ears.
            Poly(image, Hair, 71, 44, 80, 44, 78, 66, 80, 84, 75, 92, 71, 72);
            Poly(image, Hair, 119, 44, 126, 44, 127, 72, 122, 88, 120, 70);
            Stroke(image, HairLit, 76, 50, 75, 74, 1);
            Stroke(image, HairLit, 123, 50, 124, 72, 1);
            Poly(image, Hair, 95, 44, 104, 44, 101, 63, 98, 54);
            // The hat: a wide low cone of straw, its under side black.
            Poly(image, Ink, 98, -26, 4, 44, 6, 52, 40, 55, 70, 52, 98, 50, 130, 52, 164, 55, 192, 51, 193, 44);
            Poly(image, StrawDark, 98, -24, 8, 45, 10, 50, 40, 53, 70, 50, 98, 48, 130, 50, 162, 53, 188, 49, 189, 45);
            Poly(image, Straw, 98, -24, 8, 44, 40, 48, 70, 45, 98, 43, 130, 45, 162, 48, 189, 44);
            Poly(image, StrawShade, 98, -24, 8, 44, 40, 48, 66, 45);
            Poly(image, StrawLit, 98, -24, 142, 46, 164, 48, 189, 44);
            for (int i = 0; i <= 30; i++)
            {
                // Its straws, from the point down to the brim, and the bands sewn across them.
                float foot = 10 + i * 6;
                for (float t = 0.2f; t < 1; t += 0.006f)
                {
                    float x = 98 + (foot - 98) * t, y = -24 + (69 + 3 * MathF.Sin((foot - 8) / 181 * MathF.PI * 2)) * t;
                    if (!image.Inside((int)x, (int)y) || image[(int)x, (int)y].R < 100) continue;
                    if (PixelNoise.Value(i, (int)(t * 40), 97) < 0.72f) image.Shade((int)x, (int)y, 0.82f);
                }
            }
            for (int band = 0; band < 3; band++)
                for (int x = 0; x < FaceWidth; x++)
                {
                    float t = 0.5f + 0.2f * band, along = (x - 98) / (91f * t);
                    if (MathF.Abs(along) > 1) continue;
                    int y = (int)(-24 + 70 * t + 2 * (1 - along * along));
                    if (image.Inside(x, y) && image[x, y].R > 90) image.Shade(x, y, 0.68f);
                }
            // The sword stood before her, leaning in: hilt up, scabbard down.
            float push = drawn ? 7 : 0;
            Poly(image, Ink, 187, 62, 203, 60, 208, 112, 190, 112);
            Poly(image, new Rgba(38, 24, 44), 189, 63, 201, 62, 206, 112, 192, 112);
            Stroke(image, new Rgba(98, 74, 116), 198, 64, 202, 112, 2);
            if (drawn)
            {
                Poly(image, Ink, 188, 50, 201, 49, 203, 64, 189, 64);
                Poly(image, Steel, 190, 50, 200, 49, 201, 63, 191, 63);
                Stroke(image, Rgba.White, 192, 50, 193, 62, 2);
            }
            Poly(image, Gold, 188, 60, 203, 59, 203, 64, 188, 65);
            Stroke(image, GoldLit, 189, 61, 202, 60, 1);
            // The hilt, its wrapping crossed.
            Poly(image, Ink, 178, -2, 196, -4, 203, 54 - push, 186, 56 - push);
            Poly(image, Wrap, 180, 0, 194, -2, 201, 53 - push, 188, 55 - push);
            for (int i = 0; i < 7; i++)
            {
                float y = 2 + i * 8 - push * 0.5f, x = 181 + i * 1.1f;
                Stroke(image, StrawDark, x, y, x + 13, y + 6, 2);
                Stroke(image, StrawDark, x + 13, y - 1, x, y + 7, 2);
                Poly(image, StrawLit, x + 5, y + 3, x + 7, y + 1, x + 9, y + 3, x + 7, y + 5);
            }
            // The guard, seen a little from over it.
            Oval(image, Ink, 195, 56 - push, 20, 7);
            Oval(image, GoldShade, 195, 57 - push, 18, 5);
            Oval(image, Gold, 195, 55 - push, 18, 4.6f);
            Stroke(image, GoldLit, 181, 53 - push, 206, 52 - push, 1.6f);
            // Her left hand round the mouth of the scabbard, the thumb up against the guard.
            Poly(image, Ink, 172, 112, 170, 92, 176, 70, 186, 66, 212, 68, 216, 78, 214, 96, 208, 112);
            Poly(image, ClothShade, 160, 112, 168, 98, 196, 104, 206, 112);
            Poly(image, Cloth, 163, 112, 170, 100, 190, 105, 198, 112);
            Poly(image, Skin, 173, 94, 178, 72, 187, 69, 210, 70, 213, 78, 211, 96, 200, 103, 180, 101);
            Poly(image, SkinShade, 173, 94, 176, 82, 186, 92, 206, 97, 200, 103, 180, 101);
            for (int i = 0; i < 4; i++)
            {
                // The fingers, one over another.
                float y = 71 + i * 7.4f;
                Oval(image, Ink, 203, y + 3.4f, 12.4f, 4.6f);
                Oval(image, SkinShade, 203, y + 3.4f, 11, 3.6f);
                Oval(image, Skin, 202, y + 2.6f, 10, 2.6f);
            }
            float tip = drawn ? 55 : 61;
            Stroke(image, Ink, 178, 82, 187, tip + 3, 11);
            Stroke(image, Skin, 178, 82, 187, tip + 3, 8.4f);
            Stroke(image, SkinShade, 175, 84, 183, tip + 7, 2);
            Oval(image, new Rgba(250, 222, 200), 187.5f, tip + 1, 2.4f, 2);
            if (drawn)
            {
                // The gleam off the bare steel.
                for (int i = -16; i <= 16; i++)
                {
                    var c = new Rgba(255, 255, 255, 255 - Math.Abs(i) * 13);
                    image.Blend(196 + i, 58, c);
                    if (Math.Abs(i) < 11) image.Blend(196, 58 + i, c);
                }
                Oval(image, Rgba.White, 196.5f, 58.5f, 2.4f, 2.4f);
            }
            return image;
        }
    }
}

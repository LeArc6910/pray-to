using System;

namespace Game.Client
{
    // The place of the silk mother's thread_drop (Docs/BossUltimate.md): a black hole in the rock with no wall to be seen,
    // wet, a little cold light coming down where she hangs from, and dew on everything. Its name comes down on threads, a
    // letter on each.
    static class SilkCaveArt
    {
        static readonly Rgba Black = new Rgba(5, 6, 11), Rock = new Rgba(24, 30, 43), Worn = new Rgba(44, 55, 70), Light = new Rgba(92, 122, 134), Seam = new Rgba(3, 3, 7);
        static readonly Rgba Dew = new Rgba(214, 246, 250), DewLow = new Rgba(92, 150, 166), Silk = new Rgba(206, 214, 222), SilkLow = new Rgba(116, 126, 142);
        // What is round it, for the edges.
        public static readonly Rgba Deep = new Rgba(4, 5, 9);

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);

        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize, W = UltimateArt.Whole;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = across * S + i + 0.5f - W / 2f, y = down * S + j + 0.5f - W / 2f, far = MathF.Sqrt(x * x + y * y * 1.2f) / 16;
                    // Slabs of wet rock, their edges lost in the dark.
                    float lie = 0.55f * Smooth(x / 30, y / 21, 311) + 0.3f * Smooth(x / 11, y / 8, 312) + 0.15f * PixelNoise.Value((int)(x + 999) / 2, (int)(y + 999) / 2, 313);
                    var color = Black.Mix(Rock, Math.Clamp((lie - 0.22f) * 1.5f, 0, 1));
                    float seam = MathF.Abs(Smooth(x / 27, y / 19, 314) - 0.5f), split = MathF.Abs(Smooth(x / 17 + 40, y / 24, 315) - 0.5f);
                    if (seam < 0.012f || split < 0.008f) color = Seam;
                    else if (seam < 0.03f && Smooth(x / 27, (y - 1.6f) / 19, 314) < 0.5f) color = color.Mix(Worn, 0.5f);
                    // The light down the hole she hangs in, in steps, brightest under it.
                    float lit = Math.Clamp(1 - far / 5.2f, 0, 1);
                    lit = MathF.Floor(lit * 5 + 0.8f * PixelNoise.Value((int)(x + 999), (int)(y + 999), 316)) / 5;
                    if (seam >= 0.012f && split >= 0.008f) color = color.Mix(Light, 0.34f * Math.Clamp(lit, 0, 1) * (0.5f + 0.7f * lie));
                    // And a pool of it right under her, so the black body stands out of the black.
                    float under = MathF.Floor(Math.Clamp(1.1f - MathF.Sqrt(x * x + y * y * 1.7f) / 42, 0, 1) * 6 + 0.8f * PixelNoise.Value((int)(x + 999), (int)(y + 999), 319)) / 6;
                    color = color.Mix(Light, 0.5f * Math.Clamp(under, 0, 1));
                    // Old silk, lying where it fell.
                    float strand = MathF.Abs(Smooth(x / 58 + 9, y / 47, 317) - 0.5f);
                    if (strand < 0.0045f && PixelNoise.Value((int)(x + 999) / 5, (int)(y + 999) / 5, 318) > 0.3f) color = color.Mix(SilkLow, 0.6f);
                    image[i, j] = far > 8 ? color.Mix(Black, Math.Clamp((far - 8) / 5, 0, 0.7f)) : color;
                }
            // Dew on it: a bead, its light side and what it throws under it.
            const int cell = 21;
            for (int cy = 0; cy <= S / cell; cy++)
                for (int cx = 0; cx <= S / cell; cx++)
                {
                    int seed = 331 + across * 7 + down * 53;
                    if (PixelNoise.Value(cx, cy, seed) > 0.36f) continue;
                    int px = cx * cell + 2 + (int)(PixelNoise.Value(cx, cy, seed + 1) * (cell - 6)), py = cy * cell + 2 + (int)(PixelNoise.Value(cx, cy, seed + 2) * (cell - 6));
                    bool large = PixelNoise.Value(cx, cy, seed + 3) > 0.7f;
                    if (px + 3 >= S || py + 3 >= S) continue;
                    Bead(image, px, py, large);
                }
            return image;
        }

        static void Bead(PixelImage image, int x, int y, bool large)
        {
            if (!large)
            {
                image[x, y] = Dew;
                image[x + 1, y] = image[x, y + 1] = DewLow;
                return;
            }
            image.Fill(x, y, 3, 3, DewLow);
            image[x, y] = image[x + 1, y] = image[x, y + 1] = Dew;
            image[x + 2, y + 2] = Rock;
        }

        // ---- Threads hung out of the dark, beaded with it ----

        public const int CurtainWidth = 92, CurtainHeight = 128, Curtains = 3;

        public static PixelImage Curtain(int variant)
        {
            var image = new PixelImage(CurtainWidth, CurtainHeight);
            for (int k = 0; k < 9; k++)
            {
                int x = 4 + k * 10 + (int)(6 * PixelNoise.Value(k, variant, 341)), low = (int)(CurtainHeight * (0.3f + 0.66f * PixelNoise.Value(k, variant, 342)));
                bool near = PixelNoise.Value(k, variant, 343) > 0.55f;
                int apart = near ? 9 : 13, from = (int)(apart * PixelNoise.Value(k, variant, 344));
                for (int y = 0; y < low; y++)
                {
                    image[x, y] = near ? SilkLow : new Rgba(56, 64, 80);
                    if ((y + from) % apart != 0) continue;
                    image[x, y] = near ? Dew : DewLow;
                    if (near && y + 1 < low) image[x, y + 1] = DewLow;
                }
                // The drop at the end of it.
                Rgba light = near ? Dew : DewLow, dark = near ? DewLow : new Rgba(48, 78, 92);
                image[x, low] = light;
                image[x - 1, low + 1] = image[x, low + 1] = light;
                image[x + 1, low + 1] = image[x, low + 2] = dark;
            }
            return image;
        }

        // Where the thread down to her is parted to everyone.
        public static PixelImage Knot()
        {
            var image = new PixelImage(11, 15);
            for (int y = 0; y < 15; y++)
                for (int x = 0; x < 11; x++)
                {
                    float dx = (x - 5) / 4.6f, dy = (y - 7) / 6.8f, r = dx * dx + dy * dy;
                    if (r > 1) continue;
                    image[x, y] = r > 0.74f ? new Rgba(40, 46, 60) : (x + 2 * y) % 5 == 0 ? SilkLow : x + y < 9 ? Rgba.White : Silk;
                }
            image[4, 13] = image[5, 14] = Dew;
            return image;
        }

        // ---- Its name ----

        public const int NameFrames = 7;
        // Room over the letters for what they hang by, as a share of the margins over and under them together.
        const float Hung = 0.84f;
        static readonly float[] Fallen = { 0.1f, 0.5f, 0.86f, 1.1f, 0.96f, 1.03f, 1 };

        // Each letter on a thread of its own, let down one lower than the next, swinging, and still at last in a line.
        // Which pixels are which letter's comes from the writing itself, so any word hangs the same way.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height, letters = Math.Max(1, words.Letters);
            var image = new PixelImage(w, h);
            int drop = (int)MathF.Round((h - (words.Bottom - words.Top)) * Hung) - words.Top;
            int LetterAt(int x, int y) => Math.Clamp((int)(words.Along(x, y) * letters), 0, letters - 1);
            var left = new int[letters];
            var right = new int[letters];
            var top = new int[letters];
            var bottom = new int[letters];
            for (int k = 0; k < letters; k++) (left[k], right[k], top[k]) = (w, -1, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!words[x, y]) continue;
                    int k = LetterAt(x, y);
                    (left[k], right[k], top[k], bottom[k]) = (Math.Min(left[k], x), Math.Max(right[k], x), Math.Min(top[k], y), y);
                }
            var dx = new int[letters];
            var dy = new int[letters];
            bool last = frame >= NameFrames - 1;
            for (int k = 0; k < letters; k++)
            {
                float uneven = last ? 0 : PixelNoise.Value(k, 7, 351) - 0.5f, still = 1 - frame / (NameFrames - 1f);
                float down = Math.Min(1.12f, Fallen[Math.Clamp(frame, 0, NameFrames - 1)] + 0.5f * uneven * still);
                // It bounces no lower than the picture is tall, its dark edge (4) included: the feet of a second line were cut off.
                dy[k] = Math.Min(drop - (int)MathF.Round((1 - down) * (top[k] + drop + 30)), Math.Max(drop, h - 5 - bottom[k]));
                dx[k] = last ? 0 : (int)MathF.Round(5 * still * MathF.Sin(frame * 1.9f + k * 2.1f));
            }
            // What they hang by, out of the top of the picture; a line under another hangs by the letters over it too.
            for (int k = 0; k < letters; k++)
            {
                if (right[k] < 0) continue;
                int middle = (left[k] + right[k]) / 2, tied = top[k] + dy[k];
                for (int y = 0; y < tied; y++)
                {
                    int x = middle + (int)MathF.Round(dx[k] * (y / (float)Math.Max(1, tied)));
                    float seen = Math.Clamp(y / 10f, 0.15f, 1);
                    image[x, y] = Silk.WithAlpha((int)(255 * seen));
                    if ((y + k * 5) % 11 == 6)
                    {
                        image[x, y] = Dew;
                        image[x + 1, y] = image[x, y + 1] = DewLow;
                    }
                }
            }
            // Dark close round them, so that they are read on whatever lies behind.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!words[x, y]) continue;
                    int k = LetterAt(x, y);
                    for (int oy = -3; oy <= 4; oy++)
                        for (int ox = -3; ox <= 3; ox++)
                            if (ox * ox + oy * oy <= 12 && image.Inside(x + dx[k] + ox, y + dy[k] + oy)) image[x + dx[k] + ox, y + dy[k] + oy] = Black;
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!words[x, y]) continue;
                    int k = LetterAt(x, y), px = x + dx[k], py = y + dy[k];
                    if (!image.Inside(px, py)) continue;
                    // Bound in silk: wound across on the slant, white where the light from above meets it, wet at the foot.
                    float down = words.Down(y);
                    int turn = ((x + 2 * y) % 6 + 6) % 6;
                    var color = !words[x, y - 1] ? Rgba.White : down < 0.5f ? new Rgba(238, 244, 246) : down < 0.8f ? new Rgba(204, 218, 226) : new Rgba(160, 188, 202);
                    if (turn == 0 && words.In(x, y) > 1) color = color.Mix(SilkLow, 0.4f);
                    if (!words[x, y + 1]) color = DewLow;
                    image[px, py] = color;
                    // Drops let go off the undersides once they have come to rest.
                    if (frame >= NameFrames - 2 && !words[x, y + 1] && PixelNoise.Value(x / 5, y, 352) < 0.16f && x % 5 == 2 && image.Inside(px + 1, py + 4))
                    {
                        image[px, py + 1] = Dew;
                        image[px, py + 2] = Dew;
                        image[px, py + 3] = DewLow;
                    }
                }
            return image;
        }
    }
}

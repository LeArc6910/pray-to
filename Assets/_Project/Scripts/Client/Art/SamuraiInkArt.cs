using System;

namespace Game.Client
{
    // The ink of the shrine samurai's renka (Docs/Bosses.md 연화 삼섬), which nothing else of hers has: the court gone and a
    // pond in its place that is only painted, thin ink on old paper, hills over it and reeds at its sides. Nothing in it
    // has a colour but the lotuses. The paper is kept dull, a good deal darker than white, so that the red of the marks and
    // whoever stands on it are plain to see.
    static class SamuraiInkArt
    {
        public static readonly Rgba Paper = new Rgba(178, 170, 154), Shade = new Rgba(150, 142, 130);
        static readonly Rgba Fibre = new Rgba(188, 181, 166), Thin = new Rgba(152, 146, 138), Wash = new Rgba(124, 119, 116), Ink = new Rgba(38, 34, 42), Black = new Rgba(18, 15, 22);
        static readonly Rgba[] Pink = { new Rgba(120, 40, 74), new Rgba(196, 78, 122), new Rgba(240, 138, 172), new Rgba(255, 200, 218), new Rgba(255, 240, 244) };

        // A thing standing on the sheet, put down in ink: its light is only the paper left bare.
        public static PixelImage Inked(PixelImage image)
        {
            var inked = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (!image.IsSet(x, y)) continue;
                    var c = image[x, y];
                    float light = (0.3f * c.R + 0.59f * c.G + 0.11f * c.B) / 255;
                    var of = light < 0.18f ? Black : light < 0.36f ? Ink : light < 0.52f ? Wash : light < 0.72f ? Thin : Fibre;
                    inked[x, y] = new Rgba(of.R, of.G, of.B, c.A);
                }
            return inked;
        }

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);
        static float Grain(int x, int y) => ((x & 1) * 2 + (x + y & 1)) / 3f - 0.5f;

        // ---- the pond ----

        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize, W = UltimateArt.Whole;
            var image = new PixelImage(S, S);
            int left = across * S - W / 2, top = down * S - W / 2;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++) image[x, y] = PaperAt(left + x, top + y);
            return image;
        }

        static Rgba PaperAt(int x, int y)
        {
            float far = MathF.Sqrt(x * x + y * y), grain = Grain(x, y) * 0.06f;
            var color = PixelNoise.Value(x / 7, y, 201) < 0.045f || PixelNoise.Value(x, y / 6, 202) < 0.03f ? Fibre : Paper;
            // Water: long level strokes of thin ink, broken where the brush ran dry, more of them toward the shore.
            float row = y / 11f + 1.3f * Smooth(x / 70f, y / 40f, 203);
            int line = (int)MathF.Floor(row);
            float within = row - line, dry = Smooth(x / 34f, line * 3.7f, 204) + 0.12f * (PixelNoise.Value(x / 3, y, 205) - 0.5f);
            if (within < 0.2f && dry > 0.74f - 0.2f * Math.Min(1, far / 170)) color = color.Mix(Thin, within < 0.1f ? 0.85f : 0.5f);
            // Wet washes let into the paper, dark at the rim where they dried.
            float wash = Smooth(x / 52f + 9, y / 30f + 4, 206) * 0.7f + Smooth(x / 15f, y / 11f, 207) * 0.3f + grain + 0.16f * Math.Clamp((far - 60) / 120, 0, 1);
            if (wash > 0.7f) color = color.Mix(Wash, wash < 0.722f ? 0.5f : 0.26f);
            // Pads lying on it, out toward the shore: a round of ink with a wedge out of it, its veins left bare.
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.4f, r = 92 + 84 * PixelNoise.Value(i, 1, 208), cx = MathF.Cos(a) * r, cy = MathF.Sin(a) * r, size = 8 + 9 * PixelNoise.Value(i, 2, 208);
                float dx = (x - cx) / size, dy = (y - cy) / (size * 0.62f), d = dx * dx + dy * dy;
                if (d > 1) continue;
                float turn = MathF.Atan2(dy, dx) + 6.283f * PixelNoise.Value(i, 3, 208), fold = turn - 6.283f * MathF.Floor(turn / 6.283f);
                if (fold < 0.5f) continue;
                bool vein = MathF.Abs(fold * 1.6f - MathF.Round(fold * 1.6f)) < 0.09f && d > 0.05f;
                color = d > 0.8f ? color.Mix(Ink, 0.62f) : vein ? color.Mix(Paper, 0.4f) : color.Mix(Wash, 0.75f + grain);
            }
            // The sheet darkens toward its edge.
            return far > 150 ? color.Mix(Shade, Math.Min(0.8f, (far - 150) / 50 + grain)) : color;
        }

        // ---- round it ----

        public const int HillsWidth = 256, HillsHeight = 112, ReedsWidth = 112, ReedsHeight = 208;

        // Hills over the far shore, each row of them paler and higher than the one before, their feet lost in mist; and
        // under them the shore itself, pines along it, laid on the water once more upside down and broken.
        public static PixelImage Hills()
        {
            var image = new PixelImage(HillsWidth, HillsHeight);
            for (int row = 0; row < 2; row++)
                for (int x = 0; x < HillsWidth; x++)
                {
                    float u = x / (float)HillsWidth, edge = 0.5f + 0.5f * MathF.Cos((u * 2 - 1) * 3.14159f);
                    float peaks = 0.55f * Smooth(x / (44f - 8 * row) + 5 * row, row, 211) + 0.3f * Smooth(x / 17f, row + 7, 212) + 0.15f * Smooth(x / 6f, row + 3, 213);
                    int foot = HillsHeight - 26, high = (int)((26 + 22 * (1 - row) + 36 * peaks) * (0.35f + 0.65f * edge));
                    var ink = row == 0 ? Shade.Mix(Wash, 0.65f) : Wash.Mix(Ink, 0.22f);
                    for (int y = Math.Max(0, foot - high); y < foot; y++)
                    {
                        float t = (y - (foot - high)) / (float)high;
                        // Down from the ridge the ink thins, let out in a dither, and the brush leaves its hair in it.
                        if (t > 0.25f && (t - 0.25f) / 0.75f > 0.5f + 0.5f * Smooth(x / 9f, y / 5f, 214) + Grain(x, y) * 0.7f) continue;
                        if (t > 0.1f && PixelNoise.Value(x / 2 + y / 5, row, 215) < 0.16f) continue;
                        image[x, y] = t < 0.05f ? ink.Mix(Black, 0.4f) : ink;
                    }
                }
            int shore = HillsHeight - 20;
            for (int x = 0; x < HillsWidth; x++)
            {
                float bank = Smooth(x / 26f, 1, 216);
                int up = 2 + (int)(5 * bank);
                for (int y = shore - up; y < shore; y++) image[x, y] = y < shore - up + 1 ? Black : Wash.Mix(Ink, 0.7f);
            }
            for (int i = 0; i < 17; i++)
            {
                float x = 8 + 240 * PixelNoise.Value(i, 1, 217), foot = shore - 4, tall = 11 + 15 * PixelNoise.Value(i, 2, 217), lean = 5 * (PixelNoise.Value(i, 3, 217) - 0.5f);
                SamuraiNightArt.Stroke(image, Black, x, foot, x + lean, foot - tall, 1.4f);
                for (int k = 0; k < 4; k++)
                {
                    float up = tall * (0.45f + 0.18f * k), wide = (8 - 1.7f * k) * (0.7f + 0.6f * PixelNoise.Value(i, 4 + k, 217));
                    SamuraiNightArt.Oval(image, k % 2 == 0 ? Black : Ink, x + lean * up / tall + 2.4f * (PixelNoise.Value(i, 9 + k, 217) - 0.5f), foot - up, wide, 1.7f);
                }
            }
            for (int y = shore + 1; y < HillsHeight; y++)
            {
                float down = (y - shore) / (float)(HillsHeight - shore);
                int slip = (int)MathF.Round(2 * MathF.Sin(y * 1.3f));
                for (int x = 0; x < HillsWidth; x++)
                {
                    int over = shore - (int)((y - shore) * 1.5f);
                    if (image.IsSet(x, y) || !image.Inside(x + slip, over) || !image.IsSet(x + slip, over) || y % 3 == 0 || down > 0.55f + Grain(x, y) * 0.8f) continue;
                    image[x, y] = image[x + slip, over].Mix(Paper, 0.35f);
                }
            }
            return image;
        }

        // Reeds and tall lotuses at the left of it, leaning in; those on the right are the same turned round. Two banks, the
        // second further down. Their feet are lost in the water.
        public static PixelImage Reeds(int bank)
        {
            var image = new PixelImage(ReedsWidth, ReedsHeight);
            float Roll(int i, int of) => PixelNoise.Value(i, of, 221 + 7 * bank);
            // Pads far back, out of the picture's edge.
            for (int i = 0; i < 6; i++)
            {
                float x = 6 + 70 * Roll(i, 5), y = ReedsHeight - 16 - 74 * Roll(i, 6), r = 10 + 8 * Roll(i, 7);
                SamuraiNightArt.Oval(image, Ink, x, y, r, r * 0.42f);
                SamuraiNightArt.Oval(image, Wash.Mix(Ink, 0.35f), x + 1, y - 1, r - 1.6f, r * 0.42f - 1.3f);
                for (int k = -2; k <= 2; k++) SamuraiNightArt.Stroke(image, Ink, x, y, x + k * r * 0.4f, y - r * 0.3f, 1);
            }
            for (int i = 0; i < 24; i++)
            {
                float x = 4 + 76 * Roll(i, 1), y = ReedsHeight - 4, tall = 60 + 118 * Roll(i, 2), lean = 0.05f + 0.24f * Roll(i, 3);
                var ink = i % 3 == 0 ? Black : i % 3 == 1 ? Ink : Wash.Mix(Ink, 0.4f);
                for (float s = 0; s < tall; s += 0.5f)
                {
                    float t = s / tall;
                    x += 0.5f * lean * (0.3f + 1.6f * t);
                    y -= 0.5f * (1 - 0.4f * t * t);
                    SamuraiNightArt.Oval(image, ink, x, y, Math.Max(0.6f, 1.7f * (1 - t)), Math.Max(0.6f, 1.3f * (1 - t)));
                    // A blade let fall from it.
                    if (i % 2 == 0 && Math.Abs(t - 0.4f - 0.3f * Roll(i, 4)) < 0.004f) SamuraiNightArt.Poly(image, ink, x, y, x + 13, y - 4, x + 24, y + 9, x + 12, y + 0.5f);
                }
                if (i % 6 == 0) Put(image, Bloom(3), (int)x - BloomWidth / 2, (int)y - BloomHeight / 2 - 2);
                else if (i % 6 == 2) Put(image, Bloom(0), (int)x - BloomWidth / 2, (int)y - BloomHeight / 2);
            }
            for (int y = ReedsHeight - 52; y < ReedsHeight; y++)
                for (int x = 0; x < ReedsWidth; x++)
                    if (image.IsSet(x, y) && (y - (ReedsHeight - 52)) / 48f > 0.5f + Grain(x, y) * 0.9f + 0.3f * (Smooth(x / 8f, y / 3f, 223) - 0.5f)) image[x, y] = Rgba.Clear;
            return image;
        }

        static void Put(PixelImage onto, PixelImage image, int left, int top)
        {
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (image.IsSet(x, y) && onto.Inside(left + x, top + y)) onto[left + x, top + y] = image[x, y];
        }

        // ---- the lotuses ----

        public const int BloomWidth = 26, BloomHeight = 22, BloomFrames = 4;

        // Out of a bud and open, seen a little from over it: the only colour there is.
        public static PixelImage Bloom(int frame)
        {
            var image = new PixelImage(BloomWidth, BloomHeight);
            float open = new[] { 0.12f, 0.42f, 0.76f, 1 }[frame], cx = BloomWidth / 2f, foot = 17;
            void Petal(float way, float length, float wide, int light)
            {
                float dx = MathF.Sin(way), dy = -MathF.Cos(way) * 0.86f, tx = cx + dx * length, ty = foot + dy * length, mx = cx + dx * length * 0.55f, my = foot + dy * length * 0.55f;
                float nx = -dy * wide, ny = dx * wide;
                SamuraiNightArt.Poly(image, Pink[0], cx - nx * 0.4f, foot - ny * 0.4f, mx - nx - dx, my - ny, tx + dx, ty + dy * 1.5f, mx + nx - dx, my + ny, cx + nx * 0.4f, foot + ny * 0.4f);
                nx *= 0.7f;
                ny *= 0.7f;
                SamuraiNightArt.Poly(image, Pink[light], cx - nx * 0.4f, foot - ny * 0.4f, mx - nx, my - ny, tx, ty, mx + nx, my + ny, cx + nx * 0.4f, foot + ny * 0.4f);
                SamuraiNightArt.Stroke(image, Pink[light + 1], mx, my, cx + dx * length * 0.86f, foot + dy * length * 0.86f, 1);
            }
            // The far petals first, then those at the sides, the near ones last.
            foreach (float side in new[] { -1f, 1f }) Petal(side * 1.5f * open, 7 + 5 * open, 2.6f, 1);
            foreach (float side in new[] { -1f, 1f }) Petal(side * 0.95f * open, 10 + 3 * open, 3, 2);
            foreach (float side in new[] { -1f, 1f }) Petal(side * 0.42f * open, 12 + 2 * open, 3.2f, 2);
            Petal(0, 12.5f, 3.2f, 3);
            if (frame == 3)
            {
                image.Fill((int)cx - 2, 14, 5, 2, new Rgba(255, 224, 120));
                image.Fill((int)cx - 1, 13, 3, 1, new Rgba(255, 244, 190));
            }
            return image;
        }

        public const int BlotSize = 64, BlotFrames = 4;

        // What falls where none open: a lotus thrown down in one go, all ink, wet at first and then dry and in rags.
        public static PixelImage Blot(int frame, int variant)
        {
            var image = new PixelImage(BlotSize, BlotSize);
            float grow = new[] { 0.5f, 0.92f, 1, 1 }[frame], dry = new[] { 0, 0.04f, 0.3f, 0.62f }[frame];
            for (int y = 0; y < BlotSize; y++)
                for (int x = 0; x < BlotSize; x++)
                {
                    float dx = (x + 0.5f - BlotSize / 2f) / (BlotSize / 2f), dy = (y + 0.5f - BlotSize / 2f) / (BlotSize / 2f), r = MathF.Sqrt(dx * dx + dy * dy), a = MathF.Atan2(dy, dx) + variant * 0.7f;
                    // Eight petals round, and a smaller eight between them within.
                    float outer = MathF.Abs(MathF.Cos(a * 4)), inner = MathF.Abs(MathF.Sin(a * 4));
                    float edge = grow * (0.4f + 0.54f * MathF.Pow(outer, 0.7f)), within = grow * (0.26f + 0.3f * MathF.Pow(inner, 0.7f));
                    float hair = PixelNoise.Value((int)(a * 14), (int)(r * 5), 231 + variant);
                    if (r > edge)
                    {
                        // Drops flung on past the points of them.
                        if (frame < 3 && outer > 0.93f && r < grow * 1.02f + 0.1f && PixelNoise.Value(x / 2, y / 2, 232 + variant) < 0.35f) image[x, y] = Black;
                        continue;
                    }
                    if (hair < dry * (0.35f + r)) continue;
                    bool rim = r > edge - 0.07f || MathF.Abs(r - within) < 0.045f || outer < 0.13f;
                    image[x, y] = r < 0.13f * grow ? Pink[frame < 2 ? 3 : 2] : r < 0.2f * grow ? Pink[1] : rim ? Black : r < within ? Ink.Mix(Wash, 0.25f) : Ink.Mix(Wash, 0.1f + 0.5f * r);
                }
            return image;
        }

        // ---- its name ----

        public const int NameFrames = 5;

        // Written in the second it is named, on a sheet of its own: the wet sheet first (0), the word (boss_attacks.csv)
        // brushed from its first letter to its last (1, 2), the ink let into the paper round it (3), and the one lotus
        // at the end of it (4).
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float grown = new[] { 0.7f, 0.93f, 1, 1, 1 }[frame], written = new[] { 0, 0.55f, 1, 1, 1 }[frame];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // The sheet, its edge wet and ragged.
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f), r = MathF.Pow(MathF.Pow(MathF.Abs(dx), 5) + MathF.Pow(MathF.Abs(dy), 5), 0.2f);
                    float edge = grown * (0.88f + 0.12f * Smooth(x / 9f, y / 7f, 241)), inward = (edge - r) * h / 2;
                    if (inward < 0) continue;
                    var color = PixelNoise.Value(x / 7, y, 242) < 0.06f ? new Rgba(240, 234, 220) : new Rgba(229, 222, 206);
                    if (inward < 1.6f) color = new Rgba(158, 148, 136);
                    else if (inward < 5) color = color.Mix(Wash, 0.24f);
                    // A grey wash laid across it level, behind the word.
                    float wash = Smooth(x / 34f, y / 9f, 243) + 0.3f * Grain(x, y), level = 1 - MathF.Min(1, MathF.Abs(y - h * 0.56f) / (h * 0.34f));
                    if (inward > 5 && wash > 0.62f) color = color.Mix(Wash, 0.34f * level);
                    // The ink going out into it from the letters.
                    if (frame >= 3)
                    {
                        float bled = words.Out(x, y) - 5.5f * Smooth(x / 5f, y / 5f, 246);
                        if (bled < 0) color = color.Mix(Wash.Mix(Ink, 0.4f), bled < -1.6f ? 0.62f : 0.4f);
                    }
                    if (words[x, y] && words.Along(x, y) <= written + 0.06f * (PixelNoise.Value(x / 2, y / 2, 247) - 0.5f))
                    {
                        // Thinner where the brush ran dry, and wet at the rim.
                        float dry = Smooth(x / 13f, y / 2.2f, 244);
                        color = words.In(x, y) > 1.5f && dry > 0.74f ? Ink.Mix(Wash, 0.4f) : words.In(x, y) > 1.5f && dry > 0.6f ? Ink : Black;
                    }
                    image[x, y] = color;
                }
            if (frame < 2) return image;
            // Ink flung off the brush as it was lifted, clear of the letters.
            for (int i = 0; i < 26; i++)
            {
                float x = w * (0.08f + 0.86f * PixelNoise.Value(i, 1, 251)), y = h * (0.12f + 0.78f * PixelNoise.Value(i, 2, 251)), size = 0.8f + 1.7f * PixelNoise.Value(i, 4, 251);
                if (words.Out((int)x, (int)y) > size + 2 && image.IsSet((int)x, (int)y)) SamuraiNightArt.Oval(image, i % 3 == 0 ? Wash : Black, x, y, size, size * 0.8f);
            }
            if (frame == 4) Put(image, Bloom(3), w - BloomWidth - 2, h - BloomHeight - 3);
            return image;
        }
    }
}

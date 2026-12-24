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

        // ---- her ----

        public const int FaceWidth = 208, FaceHeight = 132, FaceFrames = 4;

        // Painted in the second she is named, on a sheet of her own: the wash first, then she herself in a few strokes, seen
        // from behind her shoulder with the blade out along the whole of the sheet; then the one lotus on the end of it.
        public static PixelImage Face(int frame)
        {
            var image = new PixelImage(FaceWidth, FaceHeight);
            float grown = new[] { 0.62f, 0.9f, 1, 1 }[frame];
            for (int y = 0; y < FaceHeight; y++)
                for (int x = 0; x < FaceWidth; x++)
                {
                    // The sheet, its edge wet and ragged.
                    float dx = (x - FaceWidth / 2f) / (FaceWidth / 2f), dy = (y - FaceHeight / 2f) / (FaceHeight / 2f), r = MathF.Pow(MathF.Pow(MathF.Abs(dx), 3.2f) + MathF.Pow(MathF.Abs(dy), 3.2f), 1 / 3.2f);
                    float edge = grown * (0.84f + 0.16f * Smooth(x / 9f, y / 7f, 241));
                    if (r > edge) continue;
                    var color = PixelNoise.Value(x / 7, y, 242) < 0.06f ? new Rgba(240, 234, 220) : new Rgba(229, 222, 206);
                    if (r > edge - 0.035f) color = new Rgba(158, 148, 136);
                    else if (r > edge - 0.09f) color = color.Mix(Wash, 0.24f);
                    // The wash behind her: a sun that is only left out of the grey.
                    float sun = MathF.Sqrt((x - 128) * (x - 128) + (y - 50) * (y - 50)), wash = Smooth(x / 30f, y / 13f, 243) + 0.3f * Grain(x, y);
                    if (sun > 35 && sun < 90 && r < edge - 0.09f) color = color.Mix(Wash, Math.Clamp((90 - sun) / 55, 0, 1) * (0.2f + 0.5f * wash));
                    image[x, y] = color;
                }
            if (frame == 0) return image;
            // Laid only where there is paper.
            var her = new PixelImage(FaceWidth, FaceHeight);
            void Shape(Rgba color, params float[] at) => SamuraiNightArt.Poly(her, color, at);
            void Line(Rgba color, float x0, float y0, float x1, float y1, float thick) => SamuraiNightArt.Stroke(her, color, x0, y0, x1, y1, thick);
            var skin = new Rgba(222, 196, 170);
            // Hair bound behind her, blown out to the left in a few long strokes.
            for (int i = 0; i < 8; i++)
                for (float t = 0; t < 1; t += 0.01f)
                    SamuraiNightArt.Oval(her, i % 3 == 1 ? Wash.Mix(Ink, 0.5f) : Black, 74 - 66 * t, 50 + i * 1.4f + (4 + 3.4f * i) * t * t - 7 * MathF.Sin(t * 5 + i * 0.4f) * t, 2.6f * (1 - t) + 0.5f, 2 * (1 - t) + 0.5f);
            // Her back and the shoulder toward us, brushed off into nothing below.
            Shape(Ink, 74, 62, 58, 70, 38, 82, 26, 104, 20, 132, 134, 132, 128, 104, 118, 80, 98, 66);
            Shape(Black, 74, 62, 58, 70, 42, 82, 34, 98, 52, 88, 70, 76, 86, 72, 100, 72, 98, 66);
            Shape(Wash.Mix(Ink, 0.45f), 100, 72, 117, 82, 126, 104, 130, 128, 116, 104, 106, 88);
            // The collar, left bare, and the nape in it.
            Shape(new Rgba(236, 230, 216), 72, 63, 80, 59, 100, 66, 104, 74, 88, 70);
            Shape(skin, 78, 50, 98, 52, 97, 65, 82, 62);
            Shape(skin.Mix(Wash, 0.45f), 78, 50, 98, 52, 97, 57, 80, 57);
            // What is seen of her face, turned half away along the blade: cheek, nose and chin, one eye.
            Shape(Black, 84, 34, 119, 36, 120, 46, 125, 53, 120, 55, 120, 60, 114, 67, 104, 65, 90, 56);
            Shape(skin, 88, 36, 117, 37, 118, 46, 122, 52, 118, 54, 118, 59, 113, 65, 105, 63, 92, 55);
            Shape(skin.Mix(Wash, 0.6f), 88, 34, 118, 36, 118, 44, 104, 46, 98, 60, 92, 55);
            Line(Black, 107, 45, 117, 44, 2);
            Line(Black, 109, 48, 116, 47, 1);
            her.Fill(112, 46, 3, 2, Pink[1]);
            her[113, 46] = Pink[4];
            Line(new Rgba(150, 70, 84), 114, 59, 118, 58, 1);
            Shape(Black, 80, 34, 96, 36, 95, 48, 92, 62, 88, 52, 80, 48);
            // The hat: one wide stroke and one narrow, dry at its end.
            Shape(Black, 100, 3, 40, 44, 42, 48, 70, 44, 100, 42, 132, 42, 152, 41, 150, 37);
            Shape(Wash.Mix(Ink, 0.3f), 101, 6, 110, 14, 146, 38, 126, 39, 106, 38);
            for (int i = 0; i < 9; i++) Line(Black, 101, 6, 72 + i * 9, 41, 1);
            // The arm, and the hand far down the hilt.
            Shape(Black, 104, 78, 128, 74, 146, 78, 148, 90, 128, 96, 110, 100);
            Shape(Ink, 108, 82, 128, 78, 142, 81, 142, 88, 126, 92, 112, 96);
            if (frame >= 2)
            {
                // The blade: a single line laid across all of it.
                Line(Black, 138, 89, 160, 79, 4.6f);
                Shape(Black, 158, 74, 163, 72, 166, 83, 161, 85);
                Shape(Black, 162, 76, 201, 58, 203, 59, 164, 82);
                Shape(new Rgba(250, 248, 240), 163, 77, 199, 60, 164, 80);
                // Ink flung off it.
                for (int i = 0; i < 22; i++)
                {
                    float t = PixelNoise.Value(i, 1, 251), x = 128 + 76 * t, y = 92 - 36 * t + 9 + 20 * PixelNoise.Value(i, 2, 251) * PixelNoise.Value(i, 3, 251);
                    SamuraiNightArt.Oval(her, i % 3 == 0 ? Wash : Black, x, y, 0.8f + 1.4f * PixelNoise.Value(i, 4, 251), 0.8f + PixelNoise.Value(i, 5, 251));
                }
            }
            Shape(skin, 139, 80, 147, 79, 151, 84, 148, 91, 141, 92);
            for (int i = 0; i < 3; i++) Line(skin.Mix(Ink, 0.6f), 142 + i * 2.6f, 81 - i * 0.6f, 144 + i * 2.6f, 88 - i, 1);
            for (int y = 0; y < FaceHeight; y++)
                for (int x = 0; x < FaceWidth; x++)
                {
                    if (!her.IsSet(x, y) || !image.IsSet(x, y)) continue;
                    // The brush runs dry down her back.
                    if (y > 92 && her[x, y].R < 140 && Smooth(x / 6f + y / 9f, y / 22f, 244) + 0.2f * (PixelNoise.Value(x, y / 3, 245) - 0.5f) < (y - 92) / 34f) continue;
                    image[x, y] = her[x, y];
                }
            if (frame == 3) Put(image, Bloom(3), 186 - BloomWidth / 2, 42);
            return image;
        }
    }
}

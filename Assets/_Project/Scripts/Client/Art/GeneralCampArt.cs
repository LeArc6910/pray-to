using System;

namespace Game.Client
{
    // The camp the mad general burned his own army in (WorldView.MadGeneral.Ultimates.cs): trodden ash by night, tents and
    // palisade on fire all round, the arrows of his archers and the army's great standard, which burns down as the
    // finisher goes on. And the finisher's name, written on that cloth and left when the cloth has burned away round it.
    static class GeneralCampArt
    {
        const int W = UltimateArt.Whole, S = UltimateArt.ChunkSize;

        static readonly Rgba Ash = new Rgba(38, 32, 38), AshDark = new Rgba(26, 22, 30), AshLit = new Rgba(56, 47, 50), Coal = new Rgba(118, 44, 26), Ember = new Rgba(226, 110, 40);
        public static readonly Rgba Night = new Rgba(20, 11, 16);
        static readonly Rgba Hot = new Rgba(255, 240, 176), Fire = new Rgba(255, 176, 62), FireDeep = new Rgba(226, 92, 32), FireDark = new Rgba(134, 38, 28);

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);
        static float Grain(int x, int y) => (((x & 1) * 2 + (x + y & 1)) / 3f - 0.5f) * 0.6f;

        public static PixelImage Floor(int across, int down)
        {
            var image = new PixelImage(S, S);
            int left = across * S - W / 2, top = down * S - W / 2;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int wx = left + x, wy = top + y;
                    float height = Smooth(wx / 38f, wy / 26f, 401) + 0.35f * Smooth(wx / 9f, wy / 7f, 402) + 0.12f * Grain(wx, wy);
                    var color = height > 0.88f ? AshLit : height < 0.52f ? AshDark : Ash;
                    // Bootprints of those who ran.
                    int cx = (int)MathF.Floor(wx / 8f), cy = (int)MathF.Floor(wy / 9f);
                    if (PixelNoise.Value(cx, cy, 404) < 0.16f)
                    {
                        int px = wx - cx * 8 - (int)(3 * PixelNoise.Value(cx, cy, 405)), py = wy - cy * 9 - 1;
                        if (px >= 0 && px < 3 && (py >= 0 && py < 4 || py == 5)) color = AshDark.Mix(Night, 0.4f);
                    }
                    // What still glows under the ash, in thin seams, and sparks lying about.
                    float seam = MathF.Abs(Smooth(wx / 27f, wy / 21f, 406) - 0.5f), deep = Smooth(wx / 50f, wy / 50f, 407);
                    if (deep > 0.56f && seam < 0.012f) color = seam < 0.005f && deep > 0.64f ? FireDeep : Coal;
                    else if (PixelNoise.Value(wx, wy, 408) < 0.0022f) color = Ember;
                    float far = MathF.Sqrt(wx * wx + wy * wy) + 20 * (Smooth(wx / 22f, wy / 16f, 409) - 0.5f);
                    // The light of the fires all round it, a warm rim before the dark.
                    if (far > 118) color = color.Mix(new Rgba(150, 62, 34), 0.34f * Math.Clamp(MathF.Floor((far - 118) / 34f * 4 + 0.5f + Grain(wx, wy)) / 4, 0, 1));
                    if (far > 158) color = color.Mix(Night, Math.Min(1, MathF.Floor((far - 158) / 32f * 5 + 0.5f + Grain(wx, wy)) / 5));
                    image[x, y] = color;
                }
            return image;
        }

        // Fire standing on a line, as high as that at the most: tongues of it, pale at the root.
        static void Blaze(PixelImage image, float x0, float x1, float foot, float high, int salt)
        {
            for (int x = Math.Max(0, (int)x0); x < Math.Min(image.Width, x1); x++)
            {
                float u = (x - x0) / Math.Max(1, x1 - x0), taper = MathF.Min(1, 4 * MathF.Min(u, 1 - u) + 0.15f);
                float tall = high * taper * (0.25f + 0.95f * Smooth(x / 5f, salt, 421));
                for (int k = 0; k < tall; k++)
                {
                    int y = (int)foot - k;
                    if (!image.Inside(x, y)) continue;
                    float heat = k / tall + 0.5f * (Smooth(x / 4f, (y + salt * 7) / 6f, 422) - 0.5f) + 0.1f * Grain(x, y);
                    if (heat > 1.05f) continue;
                    image[x, y] = heat < 0.24f ? Hot : heat < 0.52f ? Fire : heat < 0.8f ? FireDeep : FireDark;
                }
            }
        }

        // ---- over it ----

        public const int TentsWidth = 256, TentsHeight = 112;

        public static PixelImage Tents()
        {
            var image = new PixelImage(TentsWidth, TentsHeight);
            Rgba sky = new Rgba(16, 10, 20), glow = new Rgba(142, 50, 26), smoke = new Rgba(52, 26, 28), hide = new Rgba(52, 34, 34), hideLit = new Rgba(110, 58, 38), hideDark = new Rgba(28, 18, 24), stake = new Rgba(18, 11, 16);
            for (int y = 0; y < TentsHeight; y++)
                for (int x = 0; x < TentsWidth; x++)
                {
                    float low = Math.Clamp((y - 14) / 72f, 0, 1);
                    var color = sky.Mix(glow, MathF.Floor(low * low * 7 + 0.5f + Grain(x, y)) / 7);
                    float roll = Smooth(x / 30f, y / 13f, 431) + 0.3f * Smooth(x / 9f, y / 6f, 432);
                    if (roll > 0.78f && y < 74) color = color.Mix(smoke, 0.7f);
                    if (y > 86) color = color.Mix(Night, Math.Clamp(MathF.Floor((y - 86) / 26f * 6 + 0.5f + Grain(x, y)) / 6, 0, 1));
                    image[x, y] = color.WithAlpha(y < 12 ? 40 + 17 * y : 255);
                }
            for (int i = 0; i < 6; i++)
            {
                // Tents, near and far, their skins burned through from the top.
                float x = 18 + i * 44 + 10 * PixelNoise.Value(i, 1, 433), foot = 84 + 6 * (i % 2), wide = 19 + 7 * PixelNoise.Value(i, 2, 433), tall = 34 + 14 * PixelNoise.Value(i, 3, 433);
                Blaze(image, x - wide * 0.8f, x + wide * 0.8f, foot - tall * 0.45f, tall * 0.95f, i + 1);
                for (int y = (int)(foot - tall); y < foot; y++)
                {
                    float down = (y - foot + tall) / tall, half = wide * (0.08f + 0.92f * down);
                    for (int px = (int)(x - half); px <= x + half; px++)
                    {
                        if (!image.Inside(px, y)) continue;
                        float hole = Smooth(px / 6f, y / 6f, 434 + i) + 0.55f * (1 - down);
                        if (hole > 0.98f) continue;
                        bool rib = MathF.Abs(px - x) < 1.2f || MathF.Abs(MathF.Abs(px - x) - half * 0.55f) < 0.8f;
                        image[px, y] = hole > 0.92f ? Ember : rib ? hideDark : px < x ? hideLit.Mix(hide, down) : hide.Mix(hideDark, down);
                    }
                }
                Blaze(image, x - wide - 4, x - wide * 0.2f, foot, 16, i + 11);
            }
            // The palisade before them.
            for (int i = 0; i < 43; i++)
            {
                int x = i * 6 + (int)(2 * PixelNoise.Value(i, 5, 435)), tall = 12 + (int)(8 * PixelNoise.Value(i, 6, 435));
                if (PixelNoise.Value(i, 7, 435) < 0.14f) tall = 5;
                for (int y = 0; y < tall; y++)
                    for (int k = 0; k < 4; k++)
                        if (y > 1 || k is 1 or 2) { int px = x + k, py = 98 - tall + y; if (image.Inside(px, py)) image[px, py] = k == 0 ? hideLit.Mix(stake, 0.4f) : stake; }
            }
            Blaze(image, 60, 108, 99, 17, 23);
            Blaze(image, 186, 222, 99, 14, 24);
            return image;
        }

        // ---- beside it ----

        public const int WreckWidth = 112, WreckHeight = 208;

        // A watchtower and a wagon burning at the side of it.
        public static PixelImage Wreck(int which)
        {
            var image = new PixelImage(WreckWidth, WreckHeight);
            Rgba beam = new Rgba(30, 19, 24), lit = new Rgba(126, 60, 36), dark = new Rgba(16, 9, 14);
            void Beam(float x0, float y0, float x1, float y1, float thick)
            {
                GeneralFieldArt.Stroke(image, dark, x0 + 1, y0 + 1, x1 + 1, y1 + 1, thick + 1);
                GeneralFieldArt.Stroke(image, beam, x0, y0, x1, y1, thick);
                GeneralFieldArt.Stroke(image, lit, x0 - thick / 2, y0, x1 - thick / 2, y1, 1);
            }
            if (which == 0)
            {
                Blaze(image, 26, 92, 92, 66, 31);
                Beam(34, 176, 42, 70, 4);
                Beam(88, 178, 78, 66, 4);
                Beam(36, 150, 84, 116, 3);
                Beam(84, 152, 40, 112, 3);
                Beam(28, 100, 92, 96, 5);
                Beam(40, 72, 66, 54, 3);
                Blaze(image, 34, 62, 100, 26, 32);
                Blaze(image, 18, 100, 182, 34, 33);
            }
            else
            {
                Blaze(image, 14, 88, 120, 58, 34);
                Beam(18, 124, 90, 112, 5);
                Beam(20, 110, 92, 98, 3);
                Beam(84, 112, 104, 92, 3);
                foreach (int x in new[] { 34, 78 })
                    for (int a = 0; a < 40; a++)
                    {
                        float turn = a * MathF.PI / 20, r = 14;
                        GeneralFieldArt.Oval(image, beam, x + r * MathF.Cos(turn), 132 - (x - 34) / 6 + r * MathF.Sin(turn), 1.8f, 1.8f);
                        if (a % 7 == 0) Beam(x, 132 - (x - 34) / 6, x + r * MathF.Cos(turn), 132 - (x - 34) / 6 + r * MathF.Sin(turn), 1.5f);
                    }
                Blaze(image, 20, 60, 116, 30, 35);
                Beam(30, 196, 26, 150, 3);
                Beam(84, 200, 92, 158, 3);
                Blaze(image, 18, 40, 156, 22, 36);
            }
            return image;
        }

        // ---- what burns and moves ----

        public const int FlameWidth = 28, FlameHeight = 34, FlameFrames = 4;

        public static PixelImage Flame(int frame)
        {
            var image = new PixelImage(FlameWidth, FlameHeight);
            Blaze(image, 2, FlameWidth - 2, FlameHeight - 2, 26, 51 + frame * 3);
            return image;
        }

        // An arrow of theirs on its way, level, its head alight; and stood in the ground, burning.
        public static PixelImage Shaft()
        {
            var image = new PixelImage(22, 7);
            for (int x = 1; x < 16; x++) image[x, 3] = x < 5 ? new Rgba(196, 214, 206) : new Rgba(92, 58, 44);
            image[1, 2] = image[2, 2] = image[1, 4] = image[2, 4] = new Rgba(150, 214, 190);
            for (int y = 0; y < 7; y++)
                for (int x = 9; x < 22; x++)
                {
                    float dx = (x - 17f) / (x < 17 ? 7.5f : 4), dy = (y - 3f) / 3.3f, r = dx * dx + dy * dy;
                    if (r < 1) image[x, y] = r < 0.25f ? Hot : r < 0.6f ? Fire : FireDeep;
                }
            return image;
        }

        public const int StuckWidth = 14, StuckHeight = 24, StuckFrames = 3;

        public static PixelImage Stuck(int frame, int variant)
        {
            var image = new PixelImage(StuckWidth, StuckHeight);
            float lean = variant == 0 ? 3 : -3;
            GeneralFieldArt.Stroke(image, new Rgba(96, 62, 48), 7, 22, 7 + lean, 6, 1);
            GeneralFieldArt.Stroke(image, new Rgba(176, 224, 204), 7 + lean * 0.85f, 7, 7 + lean, 4, 2);
            Blaze(image, 1, 13, 22, 13, 71 + frame * 5 + variant);
            return image;
        }

        // ---- the standard ----

        public const int StandardWidth = 104, StandardHeight = 120, StandardFrames = 5;

        static readonly Rgba Cloth = new Rgba(142, 34, 42), ClothLit = new Rgba(186, 54, 52), ClothDark = new Rgba(92, 22, 36), Gold = new Rgba(226, 176, 84);

        // Whole; then burned further in from its edges each time; at last only the pole and a rag alight at its foot.
        public static PixelImage Standard(int frame)
        {
            var image = new PixelImage(StandardWidth, StandardHeight);
            Rgba pole = new Rgba(46, 28, 28), poleLit = new Rgba(140, 78, 46);
            GeneralFieldArt.Stroke(image, pole, 52, 118, 52, 4, 4);
            GeneralFieldArt.Stroke(image, poleLit, 50, 118, 50, 4, 1);
            GeneralFieldArt.Stroke(image, pole, 10, 12, 94, 12, 3);
            GeneralFieldArt.Stroke(image, poleLit, 10, 11, 94, 11, 1);
            GeneralFieldArt.Oval(image, Gold, 52, 4, 3, 3);
            if (frame >= StandardFrames - 1)
            {
                for (int x = 22; x < 84; x++)
                    for (int y = 0; y < 9 * Smooth(x / 7f, 1, 441) + 2; y++) image[x, 116 - y] = Smooth(x / 4f, y / 3f, 442) > 0.6f ? Ember : ClothDark.Mix(Night, 0.5f);
                Blaze(image, 24, 82, 114, 17, 61);
                return image;
            }
            float burned = 0.33f * frame;
            for (int y = 14; y < 104; y++)
                for (int x = 14; x < 91; x++)
                {
                    float in_ = MathF.Min(MathF.Min(x - 14, 90 - x) / 38f, MathF.Min((103 - y) / 60f, 1)) + 0.3f * (Smooth(x / 7f, y / 7f, 443) - 0.5f) - 0.03f;
                    if (in_ < burned) { if (in_ > burned - 0.05f && frame > 0) image[x, y] = Smooth(x / 3f, y / 3f, 444) > 0.5f ? Fire : FireDeep; continue; }
                    float fold = MathF.Sin(x * 0.27f + y * 0.03f);
                    var color = fold > 0.55f ? ClothLit : fold < -0.4f ? ClothDark : Cloth;
                    // The army's sign: a horned helm over two crossed blades, in gold thread.
                    int sx = Math.Abs(x - 52), sy = y - 52;
                    bool sign = sx < 9 && sy > -10 && sy < 6 && !(sx is > 2 and < 6 && sy is > -3 and < 1) || sx is >= 9 and < 16 && Math.Abs(sy + 8 + (sx - 9)) < 3 || sy is >= 6 and < 26 && Math.Abs(sx - Math.Abs(sy - 15)) < 2;
                    if (sign) color = fold < -0.4f ? Gold.Scale(0.7f) : Gold;
                    if (in_ < burned + 0.05f && frame > 0) color = Night;
                    image[x, y] = color;
                }
            if (frame > 0) Blaze(image, 16, 88, 104 - 24 * frame, 13 + 3 * frame, 62 + frame);
            return image;
        }

        // ---- its name ----

        static readonly Rgba Char = new Rgba(26, 12, 14), Letter = new Rgba(255, 236, 178), LetterLow = new Rgba(255, 190, 88);

        // Five of them: the cloth whole and the name dark on it; the fire coming in over it from its edges, and each letter
        // it reaches left alight; at the last nothing but the letters.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float burned = new[] { 0.02f, 0.3f, 0.66f, 2, 2 }[frame];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // From the edge inward, along the whole length of it and not only at its ends.
                    float dx = MathF.Min(x, w - 1 - x) / (w * 0.5f), dy = MathF.Min(y, h - 1 - y) / (h * 0.5f);
                    float in_ = MathF.Min(1, 0.5f * MathF.Min(1, dx * 1.6f) + 0.5f * dy) * MathF.Min(1, MathF.Min(dx * 14, dy * 5)) + 0.26f * (Smooth(x / 12f, y / 9f, 451) - 0.5f);
                    bool gone = in_ < burned;
                    if (words[x, y])
                    {
                        // Dark on the cloth, and alight as soon as the fire has been there.
                        image[x, y] = !gone ? Char : words.In(x, y) < 1.5f || words.Down(y) + 0.14f * Grain(x, y) < 0.6f ? Letter : LetterLow;
                        continue;
                    }
                    if (!gone)
                    {
                        float fold = MathF.Sin(x * 0.11f + y * 0.05f + 1) + 0.2f * Grain(x, y);
                        image[x, y] = in_ < burned + 0.05f ? Char : in_ < burned + 0.09f ? FireDark : fold > 0.6f ? ClothLit : fold < -0.4f ? ClothDark : Cloth;
                    }
                    else if (in_ > burned - 0.06f) image[x, y] = Smooth(x / 3f, y / 3f, 452) > 0.45f ? Hot : Fire;
                    else if (words.Out(x, y) < 2.6f) image[x, y] = Char;
                    else if (words.Out(x, y) < 4.2f && Smooth(x / 6f + frame, y / 6f, 453) > 0.36f) image[x, y] = FireDark;
                    else
                    {
                        // Little tongues of it off the tops of the letters.
                        int down = 0;
                        float reach = 3 + 9 * Smooth(x / 4f + frame * 3, 1, 454);
                        while (down <= reach && !words[x, y + down]) down++;
                        if (down <= reach) image[x, y] = down < reach * 0.4f ? Fire : FireDeep;
                        else if (PixelNoise.Value(x / 2 + frame * 31, y / 2, 455) < 0.004f) image[x, y] = Ember;
                    }
                }
            return image;
        }
    }
}

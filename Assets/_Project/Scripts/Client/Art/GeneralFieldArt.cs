using System;

namespace Game.Client
{
    // The field the mad general's ghost cavalry rides over (WorldView.MadGeneral.Ultimates.cs): trodden grass before
    // sunrise, mist lying on it, and along the skyline a rank of lancers waiting. And the finisher's name, which the dust
    // of their hooves lay over and the wind takes off it.
    static class GeneralFieldArt
    {
        const int W = UltimateArt.Whole, S = UltimateArt.ChunkSize;

        static readonly Rgba Turf = new Rgba(52, 66, 62), TurfDark = new Rgba(40, 53, 52), TurfLit = new Rgba(68, 84, 74), Trod = new Rgba(50, 54, 52), Print = new Rgba(32, 41, 43);
        public static readonly Rgba Mist = new Rgba(112, 130, 138);
        static readonly Rgba MistLit = new Rgba(150, 164, 166), MistDim = new Rgba(78, 96, 102);

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);
        static float Grain(int x, int y) => (((x & 1) * 2 + (x + y & 1)) / 3f - 0.5f) * 0.6f;

        // How far off the middle a pixel of the floor is, the ground being seven tiles longer north and south than wide.
        public static float Off(float x, float y)
        {
            float over = Math.Max(0, MathF.Abs(y) - 112);
            return MathF.Sqrt(MathF.Sqrt(x * x * x * x + over * over * over * over));
        }

        public static PixelImage Floor(int across, int down)
        {
            var image = new PixelImage(S, S);
            int left = across * S - W / 2, top = down * S - W / 2;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int wx = left + x, wy = top + y;
                    float height = Smooth(wx / 46f, wy / 34f, 301) + 0.35f * Smooth(wx / 11f, wy / 8f, 302) + 0.12f * Grain(wx, wy);
                    var color = height > 0.86f ? TurfLit : height < 0.5f ? TurfDark : Turf;
                    // Ridden bare in long ways across it.
                    float ridden = Smooth((wx + wy * 0.35f) / 90f, (wy - wx * 0.35f) / 17f, 303) + 0.1f * Grain(wx, wy);
                    if (ridden > 0.66f) color = color.Mix(Trod, 0.75f);
                    // Hoofprints there, pairs of little arcs.
                    int cx = (int)MathF.Floor(wx / 9f), cy = (int)MathF.Floor(wy / 7f);
                    if (ridden > 0.6f && PixelNoise.Value(cx, cy, 304) < 0.55f)
                    {
                        int px = wx - cx * 9 - (int)(3 * PixelNoise.Value(cx, cy, 305)), py = wy - cy * 7 - 1;
                        if (py == 0 && (px == 1 || px == 2) || (py == 1 || py == 2) && (px == 0 || px == 3)) color = Print;
                    }
                    // Tufts standing, their tips caught by what light there is.
                    else if (PixelNoise.Value(wx / 3, wy / 5, 306) < 0.05f && ridden < 0.6f)
                    {
                        int tip = ((wy % 5) + 5) % 5, blade = ((wx % 3) + 3) % 3;
                        if (tip >= 1 + blade % 2) color = tip == 1 + blade % 2 ? TurfLit.Mix(MistLit, 0.35f) : TurfDark;
                    }
                    // The mist lying in drifts, thicker toward the edge until nothing else is left.
                    float drift = Smooth(wx / 60f, wy / 19f, 307) + 0.3f * Smooth(wx / 17f, wy / 7f, 308) + 0.14f * Grain(wx, wy);
                    if (drift > 0.98f) color = color.Mix(MistDim, 0.6f);
                    else if (drift > 0.86f) color = color.Mix(MistDim, 0.34f);
                    float far = Off(wx, wy) + 22 * (Smooth(wx / 24f, wy / 14f, 309) - 0.5f);
                    if (far > 144) color = color.Mix(Mist, Math.Min(1, MathF.Floor((far - 144) / 44f * 5 + 0.5f + Grain(wx, wy)) / 5));
                    image[x, y] = color;
                }
            return image;
        }

        // ---- the skyline ----

        public const int SkylineWidth = 256, SkylineHeight = 112;

        // The sky before sunrise, hills, and on the nearest of them the rank: horse by horse, lances up, a pennant on some.
        public static PixelImage Skyline()
        {
            var image = new PixelImage(SkylineWidth, SkylineHeight);
            Rgba high = new Rgba(58, 74, 98), low = new Rgba(232, 190, 150), hill = new Rgba(86, 98, 114), near = new Rgba(48, 60, 70), man = new Rgba(24, 38, 44), rim = new Rgba(150, 214, 190), red = new Rgba(150, 56, 60);
            for (int x = 0; x < SkylineWidth; x++)
            {
                float far = 50 + 12 * Smooth(x / 40f, 1, 321), ridge = 76 + 5 * Smooth(x / 60f, 2, 322);
                for (int y = 0; y < SkylineHeight; y++)
                {
                    float up = MathF.Floor(Math.Clamp(y / 56f, 0, 1) * 7 + Grain(x, y)) / 7;
                    var color = high.Mix(low, Math.Clamp(up, 0, 1) * Math.Clamp(up, 0, 1));
                    // Long flat cloud, lit from under.
                    float cloud = Smooth(x / 44f, y / 5f, 323);
                    if (y < 46 && cloud > 0.68f) color = color.Mix(cloud > 0.78f ? new Rgba(246, 214, 182) : new Rgba(150, 134, 146), 0.5f);
                    if (y > far) color = hill.Mix(Mist, Math.Clamp(MathF.Floor((y - far) / 4) / 6, 0, 0.8f));
                    if (y > ridge) color = near.Mix(Mist, Math.Clamp(MathF.Floor((y - ridge) / 3 + Grain(x, y)) / 9, 0, 1));
                    int alpha = y < 10 ? 60 + 19 * y : 255;
                    image[x, y] = color.WithAlpha(Math.Min(255, alpha));
                }
            }
            for (int i = 0; i < 17; i++)
            {
                float x = 6 + i * 15.4f + 3 * PixelNoise.Value(i, 1, 324), foot = 78 + 5 * Smooth(x / 60f, 2, 322);
                Rider(image, x, foot, man, rim, i % 3 == 1 ? red : (Rgba?)null, i);
            }
            return image;
        }

        // One of them dark against the light behind him, facing right, so many times the size of those on the skyline.
        static void Rider(PixelImage image, float x, float foot, Rgba man, Rgba rim, Rgba? pennant, int seed, float size = 1)
        {
            void Limb(float x0, float y0, float x1, float y1, float thick) => Stroke(image, man, x + x0 * size, foot + y0 * size, x + x1 * size, foot + y1 * size, Math.Max(1, thick * size));
            void Round(float dx, float dy, float rx, float ry) => Oval(image, man, x + dx * size, foot + dy * size, rx * size, ry * size);
            Limb(5, -8, 5, -36, 1 / size);
            Round(0, -9, 5, 3.4f);
            Limb(3, -10, 6, -15, 2.6f);
            Round(7, -15.5f, 2.6f, 1.6f);
            for (int leg = 0; leg < 4; leg++) Limb(-4 + leg * 2.6f, -7, -4 + leg * 2.6f + (leg % 2), 0, 1);
            Limb(-5, -10, -7, -5, 1.5f);
            Round(-0.5f, -15, 2.6f, 4);
            Round(0, -20.5f, 2, 2);
            // The light behind them on helmet and shoulder.
            foreach (var (dx, dy) in new[] { (0, -23), (1, -22), (-2, -18), (-3, -17) })
                for (int k = 0; k < size; k++)
                {
                    int px = (int)(x + dx * size) + k, py = (int)(foot + dy * size);
                    if (image.Inside(px, py)) image[px, py] = rim;
                }
            int tipX = (int)(x + 5 * size), tipY = (int)(foot - 36 * size);
            for (int k = 0; k < 2 * size; k++) if (image.Inside(tipX, tipY + k)) image[tipX, tipY + k] = rim;
            if (pennant is Rgba cloth)
                for (int k = 0; k < 8 * size; k++)
                    for (int j = 0; j < 4 * size - k / 2; j++)
                    {
                        int px = tipX - 1 - k, py = tipY + (int)(2 * size) + j + (k + seed) % 3 / 2;
                        if (image.Inside(px, py)) image[px, py] = cloth;
                    }
        }

        // ---- beside it ----

        public const int StandWidth = 112, StandHeight = 208;

        // Out in the mist at the field's side: spears stood in the ground, broken ones, a torn standard, and nearest the
        // field a file of lancers waiting for the word.
        public static PixelImage Stand(int which)
        {
            var image = new PixelImage(StandWidth, StandHeight);
            Rgba wood = new Rgba(58, 62, 66), woodLit = new Rgba(92, 100, 102), steel = new Rgba(168, 188, 190), cloth = new Rgba(112, 50, 56), clothDark = new Rgba(76, 38, 46), clothLit = new Rgba(150, 74, 74);
            for (int i = 0; i < 9; i++)
            {
                // Those farther off first, paler.
                float near = i / 8f, x = 8 + 92 * PixelNoise.Value(i, which, 331), foot = 60 + 128 * near, tall = 34 + 26 * PixelNoise.Value(i, which, 332), lean = 14 * (PixelNoise.Value(i, which, 333) - 0.5f);
                float faint = 0.6f * (1 - near);
                bool broken = i % 4 == 1, standard = i == 5 + which || i == 2;
                if (standard) tall += 18;
                Stroke(image, wood.Mix(Mist, faint), x, foot, x + lean, foot - tall, 2);
                Stroke(image, woodLit.Mix(Mist, faint), x - 0.6f, foot, x + lean - 0.6f, foot - tall, 1);
                if (standard)
                {
                    int wide = 24, high = 26;
                    for (int cx = 0; cx < wide; cx++)
                    {
                        float hang = 2.5f * MathF.Sin(cx * 0.55f + i), torn = high * (0.55f + 0.45f * Smooth(cx / 4f, i, 334)) * (1 - 0.25f * cx / wide);
                        for (int cy = 0; cy < torn; cy++)
                        {
                            if (Smooth(cx / 3f, cy / 3f, 335 + i) > 0.82f) continue;
                            int px = (int)(x + lean) + 1 + cx, py = (int)(foot - tall + 3 + cy + hang);
                            float fold = MathF.Sin(cx * 0.55f + i + 1.2f);
                            if (image.Inside(px, py)) image[px, py] = (fold > 0.5f ? clothLit : fold < -0.3f ? clothDark : cloth).Mix(Mist, faint);
                        }
                    }
                }
                else if (!broken)
                {
                    var tip = steel.Mix(Mist, faint);
                    Stroke(image, tip, x + lean, foot - tall, x + lean * 1.14f, foot - tall - 7, 2);
                    Stroke(image, cloth.Mix(Mist, faint), x + lean, foot - tall + 2, x + lean + 3, foot - tall + 7, 1.5f);
                }
            }
            Rgba man = new Rgba(30, 48, 54), rim = new Rgba(176, 234, 212), red = new Rgba(150, 56, 60);
            for (int i = 0; i < 4; i++)
                foreach (float back in new[] { 34f, 0 })
                {
                    float x = 90 - back - 6 * PixelNoise.Value(i, which, back > 0 ? 336 : 337), foot = 48 + i * 52 - back * 0.4f;
                    Rider(image, x, foot, man.Mix(Mist, back > 0 ? 0.5f : 0.12f), rim.Mix(Mist, back > 0 ? 0.55f : 0.1f), (i + which + (back > 0 ? 1 : 0)) % 3 == 0 ? red.Mix(Mist, back > 0 ? 0.5f : 0) : (Rgba?)null, i, 1.3f);
                }
            return image;
        }

        // ---- loose mist, and the dust of the hooves ----

        public const int WispWidth = 80, WispHeight = 26;

        public static PixelImage Wisp(int variant)
        {
            var image = new PixelImage(WispWidth, WispHeight);
            for (int y = 0; y < WispHeight; y++)
                for (int x = 0; x < WispWidth; x++)
                {
                    float dx = (x - WispWidth / 2f) / (WispWidth / 2f), dy = (y - WispHeight / 2f) / (WispHeight / 2f);
                    float thick = 1 - dx * dx - dy * dy + 0.9f * (Smooth(x / 9f, y / 4f, 341 + variant) - 0.5f) + 0.2f * Grain(x, y);
                    if (thick > 0.62f) image[x, y] = MistLit.WithAlpha(190);
                    else if (thick > 0.36f) image[x, y] = Mist.WithAlpha(140);
                    else if (thick > 0.16f) image[x, y] = MistDim.WithAlpha(90);
                }
            return image;
        }

        // ---- its name ----

        // Iron-pale letters; the dust, and what the wind draws out of the ends of the strokes.
        static readonly Rgba Pale = new Rgba(238, 246, 236), Cool = new Rgba(176, 210, 198), Rim = new Rgba(14, 26, 30);
        static readonly Rgba Dust = new Rgba(150, 138, 118), DustLit = new Rgba(196, 184, 158), DustDark = new Rgba(98, 90, 80);

        // Five of them: all under the dust; it goes off them from the left; whole, and only the last of it along the foot.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float cleared = new[] { -0.2f, 0.4f, 1.3f, 1.6f, 1.6f }[frame], left = new[] { 1, 0.9f, 0.55f, 0.3f, 0.16f }[frame];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float at = x / (float)w;
                    if (words[x, y])
                    {
                        float shade = words.Down(y) + 0.12f * Grain(x, y);
                        image[x, y] = words.In(x, y) < 1.5f || shade < 0.62f ? Pale : Cool;
                    }
                    else if (words.Out(x, y) < 2.6f) image[x, y] = Rim;
                    else
                    {
                        // Drawn out thin behind the letters, down the wind.
                        int back = 0;
                        float reach = 5 + 13 * PixelNoise.Value(3, y / 2, 351);
                        while (back <= reach && !words[x - back, y]) back++;
                        if (frame >= 2 && back <= reach && y % 4 < 2 && PixelNoise.Value(5, y / 2, 352) < 0.5f && PixelNoise.Value((x - 3 * frame) / 4, y / 2, 353) > back / (reach + 4)) image[x, y] = Cool.WithAlpha(230 - (int)(150 * back / reach));
                    }
                    // The dust over them: gone where the wind has been, and rolling along the foot to the last.
                    float over = (at - cleared) * 3.2f + 0.8f * (Smooth(x / 11f + frame * 0.8f, y / 7f, 354) - 0.35f);
                    float foot = (y - (words.Bottom - 2)) / (float)Math.Max(1, h - words.Bottom) + 0.9f * Smooth(x / 9f + frame * 1.1f, y / 5f, 355) - 1.1f + left;
                    bool under = foot > 0.5f && !words[x, y];
                    if (over < 0 && !under) continue;
                    float light = Smooth(x / 8f + frame, y / 5f, 356) + 0.2f * Grain(x, y) - 0.25f * y / h;
                    var dust = light > 0.5f ? DustLit : light > 0.3f ? Dust : DustDark;
                    float edge = Edge(x, y, w, h) + 0.25f * (Smooth(x / 7f, y / 6f, 357) - 0.5f);
                    if (edge < 0.06f) continue;
                    image[x, y] = dust;
                }
            return image;
        }

        // 0 at the picture's rim, 1 well inside.
        internal static float Edge(int x, int y, int w, int h) => Math.Min(1, Math.Min(Math.Min(x, w - 1 - x) / 24f, Math.Min(y, h - 1 - y) / 11f));

        // ---- shapes ----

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
    }
}

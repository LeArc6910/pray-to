using System;

namespace Game.Client
{
    // The place of the crystal queen's shard_hail (Docs/BossUltimate.md): a chart of the night. Small stars, thin circles
    // to measure them by and other figures drawn faintly between them; and over it the one she draws now, a thread of
    // light through six stars (Thread, Star), each of which says by its colour how long it has: sky, pink, gold, green.
    static class QueenSkyArt
    {
        static readonly Rgba Night = new Rgba(7, 9, 27), Indigo = new Rgba(17, 20, 52), Plum = new Rgba(30, 20, 54), Chart = new Rgba(40, 50, 98), Faint = new Rgba(78, 94, 152), White = new Rgba(250, 252, 255);
        // As the crystals' own light goes on from turn to turn (BossEffects.QueenBentTo).
        public static readonly Rgba[] Hues = { new Rgba(112, 206, 250), new Rgba(250, 140, 206), new Rgba(255, 210, 92), new Rgba(108, 240, 156) };
        static readonly Rgba[] Deeps = { new Rgba(32, 96, 168), new Rgba(150, 52, 128), new Rgba(168, 104, 28), new Rgba(24, 132, 92) };
        public static readonly Rgba Deep = new Rgba(5, 6, 20);
        // One already burst, or not lit yet.
        public const int Out = 4;

        // Figures on the chart that are not hers: stars (tiles from the middle) and the lines between, by their number.
        static readonly (float X, float Y)[][] Figures =
        {
            new[] { (-9.6f, -7.8f), (-7.9f, -8.6f), (-6.4f, -7.4f), (-6.9f, -5.6f), (-8.6f, -5.2f) },
            new[] { (4.6f, -9.4f), (6.2f, -8.2f), (8.4f, -8.8f), (9.7f, -7.1f) },
            new[] { (8.9f, 3.2f), (10.2f, 4.9f), (8.7f, 6.4f), (9.8f, 8.3f), (7.4f, 9.4f) },
            new[] { (-4.4f, 8.8f), (-6.1f, 9.7f), (-7.8f, 8.5f), (-9.6f, 9.3f) },
            new[] { (-10.6f, -0.9f), (-9.3f, 0.6f), (-10.4f, 2.3f), (-8.6f, 3.4f) },
            new[] { (-2.2f, -3.4f), (-0.6f, -4.3f), (1.3f, -3.5f), (2.4f, -4.6f) },
            new[] { (2.9f, 3.4f), (1.2f, 4.4f), (-0.7f, 3.6f), (-2.3f, 4.5f), (-3.4f, 3.1f) },
        };

        static float Away(float x, float y, float ax, float ay, float bx, float by, out float along)
        {
            float dx = bx - ax, dy = by - ay;
            along = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1);
            float ex = x - ax - dx * along, ey = y - ay - dy * along;
            return MathF.Sqrt(ex * ex + ey * ey);
        }

        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize, W = UltimateArt.Whole;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = across * S + i + 0.5f - W / 2f, y = down * S + j + 0.5f - W / 2f, far = MathF.Sqrt(x * x + y * y);
                    int px = (int)(x + 999), py = (int)(y + 999);
                    float haze = UltimateArt.Smooth(x / 60, y / 48, 431) * 0.65f + UltimateArt.Smooth(x / 19, y / 17, 432) * 0.35f;
                    float level = MathF.Floor(Math.Clamp((haze - 0.32f) * 2, 0, 1) * 5 + 0.8f * PixelNoise.Value(px, py, 433)) / 5;
                    var color = Night.Mix(Indigo, level).Mix(Plum, 0.55f * Math.Clamp((UltimateArt.Smooth(x / 80, y / 70, 434) - 0.5f) * 3, 0, 1));
                    // The chart: circles about the pole, one leaning over them, and its hours.
                    float hour = MathF.Atan2(y, x) / (2 * MathF.PI) * 24, hu = MathF.Abs(hour - MathF.Round(hour)) / 24 * 2 * MathF.PI * far;
                    bool line = MathF.Abs(far - 46) < 0.5f || MathF.Abs(far - 172) < 0.5f || MathF.Abs(far - 177) < 0.5f && (int)(MathF.Abs(hour) * 6) % 2 == 0;
                    line |= hu < 0.5f && (far is > 46 and < 54 || far is > 163 and < 172 || ((int)MathF.Round(hour) + 24) % 6 == 0 && far is > 54 and < 163 && (int)far % 6 < 2);
                    float lx = x * 0.94f + y * 0.34f - 16, ly = (y * 0.94f - x * 0.34f) * 1.35f, lean = MathF.Sqrt(lx * lx + ly * ly);
                    line |= MathF.Abs(lean - 142) < 0.55f && (int)(MathF.Atan2(ly, lx) * 40 + 200) % 3 != 0;
                    if (line) color = Chart;
                    float tx = x / 16, ty = y / 16;
                    foreach (var figure in Figures)
                        for (int k = 0; k < figure.Length; k++)
                        {
                            float sx = tx - figure[k].X, sy = ty - figure[k].Y, star = (MathF.Abs(sx) + MathF.Abs(sy)) * 16;
                            if (star < 1.4f) color = White.Mix(Hues[k % 4], 0.35f);
                            else if (star < 3.2f && MathF.Min(MathF.Abs(sx), MathF.Abs(sy)) * 16 < 0.6f) color = Faint;
                            else if (k > 0 && Away(tx, ty, figure[k - 1].X, figure[k - 1].Y, figure[k].X, figure[k].Y, out float along) * 16 < 0.5f && along is > 0.1f and < 0.9f) color = Faint.Mix(Night, 0.3f);
                        }
                    float speck = PixelNoise.Value(px, py, 435);
                    if (speck < 0.0045f) color = Faint;
                    else if (speck < 0.0062f) color = White.Mix(Indigo, 0.35f);
                    else if (speck < 0.0069f) color = Hues[px % 4].Mix(Night, 0.2f);
                    image[i, j] = color;
                }
            return image;
        }

        // ---- Out beyond the floor: a wide piece of the same sky, laid round it. ----

        public const int FarSize = 128, Fars = 3;

        public static PixelImage Far(int variant)
        {
            var image = new PixelImage(FarSize, FarSize);
            int count = 5 + variant;
            (float X, float Y)[] stars = new (float, float)[count];
            for (int k = 0; k < count; k++) stars[k] = (14 + (FarSize - 28) * (k + 0.5f * PixelNoise.Value(k, variant, 441)) / count, 20 + (FarSize - 40) * PixelNoise.Value(k, variant, 442));
            for (int y = 0; y < FarSize; y++)
                for (int x = 0; x < FarSize; x++)
                {
                    float speck = PixelNoise.Value(x, y, 443 + variant);
                    if (speck < 0.004f) image[x, y] = Faint;
                    else if (speck < 0.006f) image[x, y] = White.Mix(Indigo, 0.3f);
                    for (int k = 0; k < count; k++)
                    {
                        float ax = MathF.Abs(x - MathF.Round(stars[k].X)), ay = MathF.Abs(y - MathF.Round(stars[k].Y));
                        if (ax + ay < 2) image[x, y] = White;
                        else if (ax + ay < 6 && MathF.Min(ax, ay) < 0.5f) image[x, y] = Hues[(k + variant) % 4].WithAlpha(220);
                        else if (k > 0 && !image.IsSet(x, y) && Away(x, y, stars[k - 1].X, stars[k - 1].Y, stars[k].X, stars[k].Y, out float along) < 0.6f && along is > 0.08f and < 0.92f) image[x, y] = Faint.WithAlpha(170);
                    }
                }
            return image;
        }

        // ---- Her thread, from star to star: the four colours run along it. ----

        public const int ThreadHeight = 9, ThreadFrames = 4;

        public static PixelImage Thread(int length, int frame)
        {
            var image = new PixelImage(length, ThreadHeight);
            const int mid = ThreadHeight / 2;
            for (int x = 0; x < length; x++)
            {
                float run = (x / 26f + 4 - frame * 0.25f) % 4;
                var hue = Hues[(int)run].Mix(Hues[((int)run + 1) % 4], MathF.Floor((run - (int)run) * 4) / 4);
                image[x, mid] = (x + frame * 5) % 20 < 6 ? White : hue.Mix(White, 0.45f);
                image[x, mid - 1] = image[x, mid + 1] = hue;
                image[x, mid - 2] = image[x, mid + 2] = hue.WithAlpha(120);
                if ((x + frame * 7) % 3 == 0) image[x, mid - 3] = image[x, mid + 3] = hue.WithAlpha(90);
                if ((x + frame * 5) % 40 == 3) image[x, mid - 3] = image[x, mid + 3] = image[x, mid - 4] = image[x, mid + 4] = White;
            }
            return image;
        }

        // ---- What stands round a star of hers, so that how long it has is told by its shape as well: one circle, two, two
        // and rays, and when it is about to burst all of it alight. ----

        public const int StarSize = 72, StarFrames = 4;

        public static PixelImage Star(int stage, int frame)
        {
            var image = new PixelImage(StarSize, StarSize);
            const float c = StarSize / 2f;
            bool dead = stage >= Out;
            Rgba hue = dead ? Faint : Hues[stage], deep = dead ? Chart : Deeps[stage];
            for (int y = 0; y < StarSize; y++)
                for (int x = 0; x < StarSize; x++)
                {
                    float dx = x + 0.5f - c, dy = (y + 0.5f - c) * 1.25f, r = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Atan2(dy, dx) / (2 * MathF.PI) + 0.5f;
                    bool Circle(float at, float thick) => MathF.Abs(r - at) < thick;
                    if (dead)
                    {
                        if (Circle(15, 0.6f) && (int)(way * 24) % 2 == 0) image[x, y] = hue.WithAlpha(150);
                        continue;
                    }
                    if (r < 14 + 3 * stage) image[x, y] = deep.WithAlpha(stage == 3 ? 200 : 110);
                    if (Circle(15, 1)) image[x, y] = hue;
                    if (stage >= 1 && Circle(20, 0.9f)) image[x, y] = hue.WithAlpha(230);
                    if (stage >= 2)
                    {
                        float ray = (way * 8 + frame * 0.03f) % 1, off = MathF.Min(ray, 1 - ray) / 8 * 2 * MathF.PI * r;
                        if (r is > 21 and < 29 && off < 1.6f * (29 - r) / 8) image[x, y] = hue;
                    }
                    if (stage == 3)
                    {
                        float ray = (way * 16 + frame * 0.5f) % 1, off = MathF.Min(ray, 1 - ray) / 16 * 2 * MathF.PI * r;
                        if (r is > 10 and < 34 && off < 1.5f * (34 - r) / 20) image[x, y] = r < 20 ? White : hue;
                        if (Circle(17.5f, 1.6f)) image[x, y] = White;
                    }
                    // A light that goes round.
                    float lead = (way - frame / (float)StarFrames + 1) % 1;
                    if (Circle(15, 1) && lead < 0.12f) image[x, y] = White;
                }
            return image;
        }

        // Over the crystal itself: a small star of its colour.
        public const int GlintSize = 23;

        public static PixelImage Glint(int stage, int frame)
        {
            var image = new PixelImage(GlintSize, GlintSize);
            var hue = stage >= Out ? Faint : Hues[stage];
            int mid = GlintSize / 2, longer = 5 + (stage >= Out ? 0 : stage) + frame % 2;
            for (int k = -longer; k <= longer; k++)
            {
                var color = Math.Abs(k) < longer / 2 ? White : hue;
                image[mid + k, mid] = image[mid, mid + k] = color;
                if (Math.Abs(k) < longer / 2) image[mid + k, mid + 1] = image[mid + k, mid - 1] = image[mid + 1, mid + k] = image[mid - 1, mid + k] = hue;
                if (stage == 3 && Math.Abs(k) < 4) image[mid + k, mid + k] = image[mid + k, mid - k] = White;
            }
            return image;
        }

        // ---- Its name ----

        public const int NameFrames = 7;

        // A thread of light comes in, bends at a star, draws the letters round and goes on; then the colours fill them, one
        // after another.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, NameFrames - 1);
            float drawn = new[] { 0.12f, 0.5f, 1.01f, 1.01f, 1.01f, 1.01f, 1.01f }[frame];
            int filled = frame - 2;
            // The thread, behind the word: a few stars with straight runs between, over it and under it by turns.
            int bends = Math.Clamp(words.Letters + 1, 3, 9);
            (float X, float Y) Bend(int k) => (w * (k + 0.5f) / (bends + 1), k % 2 == 0 ? h - 8 - 5 * PixelNoise.Value(k, 1, 451) : 7 + 5 * PixelNoise.Value(k, 2, 451));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float near = words.Out(x, y);
                    if (near < 8) image[x, y] = Night.WithAlpha((int)(240 * Math.Clamp((8 - near) / 3, 0, 1)));
                }
            for (int k = 0; k <= bends; k++)
            {
                var (ax, ay) = Bend(k);
                if ((k + 0.5f) / (bends + 1) > drawn + 0.02f) break;
                if (k < bends)
                {
                    var (bx, by) = Bend(k + 1);
                    float long_ = MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                    for (float s = 0; s < long_; s += 0.5f)
                    {
                        int x = (int)(ax + (bx - ax) * s / long_), y = (int)(ay + (by - ay) * s / long_);
                        if (x / (float)w > drawn) break;
                        if (words.Out(x, y) < 3 || words[x, y]) continue;
                        var hue = Hues[(int)(x * 4f / w) % 4];
                        image[x, y] = hue.Mix(White, 0.5f);
                        if (image.Inside(x, y + 1)) image.Blend(x, y + 1, hue.WithAlpha(130));
                    }
                }
                for (int d = -5; d <= 5; d++)
                {
                    var color = Math.Abs(d) < 3 ? White : Hues[k % 4];
                    if (image.Inside((int)ax + d, (int)ay)) image[(int)ax + d, (int)ay] = color;
                    if (image.Inside((int)ax, (int)ay + d)) image[(int)ax, (int)ay + d] = color;
                    if (Math.Abs(d) < 2 && image.Inside((int)ax + d, (int)ay + 1)) image[(int)ax + d, (int)ay + 1] = image[(int)ax + d, (int)ay - 1] = White;
                }
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float near = words.Out(x, y), along = words.Along(x, y);
                    if (!words[x, y])
                    {
                        // The glow that stands round it once it is whole.
                        if (filled >= 4 && near <= 1.5f) image[x, y] = Deeps[Math.Clamp((int)(4 * Slant(x, y, w, h)), 0, 3)];
                        continue;
                    }
                    if (along > drawn) continue;
                    float rim = words.In(x, y), at = 4 * Slant(x, y, w, h) + 0.35f * (PixelNoise.Value(x, y, 452) - 0.5f);
                    int hue = Math.Clamp((int)at, 0, 3);
                    if (rim <= 1.2f) image[x, y] = filled >= 4 ? !words[x, y - 1] || !words[x - 1, y] ? White : Hues[hue].Mix(White, 0.35f) : White;
                    else if (hue < filled)
                    {
                        var color = Hues[hue].Mix(White, words.Down(y) < 0.3f ? 0.55f : words.Down(y) < 0.62f ? 0.22f : 0);
                        // Just come, it is brighter.
                        image[x, y] = hue == filled - 1 && filled < 4 ? color.Mix(White, 0.5f) : color;
                        if (PixelNoise.Value(x / 2, y / 2, 453) < 0.02f) image[x, y] = White;
                    }
                    else image[x, y] = Indigo;
                }
            // Where the light is as it draws.
            if (frame < 2)
            {
                int x = (int)(w * drawn), y = h / 2;
                for (int d = -14; d <= 14; d++)
                {
                    if (image.Inside(x + d, y)) image[x + d, y] = White;
                    if (image.Inside(x, y + d)) image[x, y + d] = White;
                    if (Math.Abs(d) < 7 && image.Inside(x + d, y + 1)) image[x + d, y + 1] = image[x + d, y - 1] = Hues[0];
                }
            }
            return image;
        }

        // Across the word a little downhill: which of the four colours lies there (0 to 1).
        static float Slant(int x, int y, int w, int h) => Math.Clamp((x - w * 0.06f + (y - h / 2f) * 0.5f) / (w * 0.88f), 0, 0.999f);
    }
}

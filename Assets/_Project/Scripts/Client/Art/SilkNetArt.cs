using System;

namespace Game.Client
{
    // The place of the silk mother's web_burst (Docs/BossUltimate.md): nothing but black and dew, and over it one net of
    // silver from wall to wall, eight ways round, she in the middle of it. The net is laid by the way (Way): each of its
    // eight is a picture of its own, so that one can be torn out, one hang slack and one shake.
    static class SilkNetArt
    {
        static readonly Rgba Black = new Rgba(4, 5, 10), Haze = new Rgba(17, 21, 33), Silver = new Rgba(158, 172, 190), Low = new Rgba(92, 104, 124), White = new Rgba(246, 252, 255), Dew = new Rgba(206, 240, 250);
        public static readonly Rgba Deep = new Rgba(3, 4, 8);

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);

        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize, W = UltimateArt.Whole;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = across * S + i + 0.5f - W / 2f, y = down * S + j + 0.5f - W / 2f, far = MathF.Sqrt(x * x + y * y) / 16;
                    // Breath in the dark, thicker toward her; and far below, as faint as stars, dew on nets under this one.
                    float haze = Smooth(x / 44, y / 30, 361) * 0.7f + Smooth(x / 15, y / 11, 362) * 0.3f;
                    var color = Black.Mix(Haze, Math.Clamp((haze - 0.3f) * 1.8f, 0, 1) * Math.Clamp(1.15f - far / 14, 0.3f, 1));
                    // A little light under her, in steps, so the black body stands out of the black.
                    float under = MathF.Floor(Math.Clamp(1.1f - MathF.Sqrt(x * x + y * y * 1.7f) / 46, 0, 1) * 6 + 0.8f * PixelNoise.Value((int)(x + 999), (int)(y + 999), 364)) / 6;
                    color = color.Mix(Low, 0.8f * Math.Clamp(under, 0, 1));
                    float speck = PixelNoise.Value((int)(x + 999), (int)(y + 999), 363);
                    if (speck < 0.0022f) color = Low;
                    else if (speck < 0.003f) color = Dew.Mix(Black, 0.35f);
                    image[i, j] = color;
                }
            return image;
        }

        // ---- One way of the net, its point at her and lying to the right ----

        // As far out as it strikes (boss_beats.csv, 20 tiles): to the corners of her hall and out by its door.
        public const int WayLength = 324, WayHeight = 268;
        public const int Whole = 0, Lit = 1, Torn = 2, Looks = 3;
        const float Half = MathF.PI / 8, Between = 15, Widens = 228;

        public static PixelImage Way(int look)
        {
            var image = new PixelImage(WayLength, WayHeight);
            Rgba thread = look == Lit ? White : Silver, fine = look == Lit ? Silver : Low, wet = look == Lit ? Rgba.White : Dew;
            for (int j = 0; j < WayHeight; j++)
                for (int i = 0; i < WayLength; i++)
                {
                    float x = i + 0.5f, y = WayHeight / 2f - j - 0.5f, r = MathF.Sqrt(x * x + y * y), way = MathF.Atan2(y, x);
                    if (MathF.Abs(way) > Half || r > WayLength - 2 || r < 10) continue;
                    // Its edges are the great strands, shared with the ways beside it; two finer ones run between.
                    float edge = (Half - MathF.Abs(way)) * r;
                    if (edge < (look == Lit ? 1.6f : 1.05f))
                    {
                        image[i, j] = thread;
                        continue;
                    }
                    // Torn, only ends are left, hanging in from the great strands.
                    float inward = edge / 8 + 0.6f * PixelNoise.Value((int)(r / Between), way > 0 ? 1 : 0, 371);
                    if (look == Torn && inward > 1.5f) continue;
                    float third = Half * 2 / 3, part = (way + Half) / third, u = part - MathF.Floor(part);
                    if (look != Torn && MathF.Min(u, 1 - u) * third * r < 0.55f)
                    {
                        image[i, j] = fine;
                        continue;
                    }
                    // Across, each a little nearer to her in the middle of its span; closer together near her.
                    float sag = 1 - 0.075f * 4 * u * (1 - u), ring = MathF.Pow(r / sag / Widens, 0.86f) * Widens / Between, off = MathF.Abs(ring - MathF.Round(ring)) * Between;
                    if (off < (look == Lit ? 0.95f : 0.5f)) image[i, j] = look == Lit ? White : (int)MathF.Round(ring) % 3 == 0 ? thread : fine;
                }
            if (look == Torn) return image;
            // Dew where they cross.
            for (int k = 1; k * Between < WayLength; k++)
            {
                float r = MathF.Pow(k * Between / Widens, 1 / 0.86f) * Widens;
                for (int s = 0; s <= 3; s++)
                {
                    if (r < 14 || r > WayLength - 6 || PixelNoise.Value(k, s % 3, 372) < 0.3f) continue;
                    float way = -Half + s * Half * 2 / 3;
                    int x = (int)(r * MathF.Cos(way)), y = (int)(WayHeight / 2f - r * MathF.Sin(way));
                    image[x, y] = image[x + 1, y] = image[x, y + 1] = wet;
                    image[x + 1, y + 1] = look == Lit ? White : Silver;
                }
            }
            return image;
        }

        // ---- Its name ----

        public const int NameFrames = 6;

        // The net close to, dew gathering on it, and the beads that lie where the word is take light, from the left.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float lit = new[] { -0.1f, 0.3f, 0.62f, 1.1f, 1.1f, 1.1f }[Math.Clamp(frame, 0, NameFrames - 1)], cx = w / 2f, cy = h * 1.9f;
            bool flash = frame == NameFrames - 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Out toward the edges there is less and less of it.
                    float ex = MathF.Abs(x + 0.5f - w / 2f) / (w / 2f), ey = MathF.Abs(y + 0.5f - h / 2f) / (h / 2f), seen = Math.Clamp((1 - MathF.Max(ex, ey)) * 5, 0, 1);
                    float near = words.Out(x, y);
                    // Dark close round the word.
                    if (near < 7) image[x, y] = Black.WithAlpha((int)(235 * Math.Clamp((7 - near) / 3, 0, 1)));
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, r = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Atan2(dx, -dy) / 0.16f, u = way - MathF.Floor(way);
                    float ring = r * (1 + 0.03f * 4 * u * (1 - u)) / 13, off = MathF.Abs(ring - MathF.Round(ring)) * 13, across = MathF.Min(u, 1 - u) * 0.16f * r;
                    if (off < 0.55f || across < 0.55f) image.Blend(x, y, Silver.WithAlpha((int)(seen * (near < 5 ? 90 : 175))));
                    if (off < 1.4f && across < 1.4f) image.Blend(x, y, Dew.WithAlpha((int)(seen * 230)));
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!words[x, y]) continue;
                    bool on = words.Along(x, y) <= lit;
                    // Beads side by side, four pixels each: a white glint, clear water, a dark foot.
                    int bx = x % 4, by = y % 4;
                    if (!on)
                    {
                        if (bx < 2 && by < 2 && frame > 0) image[x, y] = bx + by == 0 ? Silver : Low;
                        continue;
                    }
                    float rim = words.In(x, y);
                    var color = rim <= 1 ? new Rgba(186, 226, 242) : new Rgba(222, 244, 252);
                    if (bx == 1 && by == 1 || bx == 2 && by == 1 || bx == 1 && by == 2) color = Rgba.White;
                    else if (bx == 0 && by == 0 || bx == 3 && by == 3) color = new Rgba(150, 196, 220);
                    image[x, y] = flash ? Rgba.White : color;
                }
            // Light standing round what is lit.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float near = words.Out(x, y);
                    if (words[x, y] || near > 2.5f || lit < 1) continue;
                    image[x, y] = near <= 1.5f ? new Rgba(52, 84, 112) : new Rgba(18, 30, 46);
                }
            // Drops grown too heavy for it.
            if (frame < NameFrames - 1) return image;
            for (int k = 0; k < 12; k++)
            {
                int x = (int)(w * (0.08f + 0.84f * PixelNoise.Value(k, 1, 381)));
                for (int y = words.Bottom + 1; y > words.Top; y--)
                {
                    if (!words[x, y - 1]) continue;
                    int longer = 3 + (int)(4 * PixelNoise.Value(k, 2, 381));
                    for (int d = 0; d < longer && image.Inside(x, y + d); d++) image[x, y + d] = d == longer - 1 ? Rgba.White : new Rgba(150, 196, 220);
                    break;
                }
            }
            return image;
        }
    }
}

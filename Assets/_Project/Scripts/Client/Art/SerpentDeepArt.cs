using System;

namespace Game.Client
{
    // The place of the tide serpent's roar (Docs/BossUltimate.md): the bed of the deep, what the light from far above
    // still finds of it, the ribs of something greater than it that lies there, and its name coming up from below.
    static class SerpentDeepArt
    {
        public static readonly Rgba Deep = new Rgba(4, 12, 30);
        static readonly Rgba Ink = new Rgba(7, 20, 42), Bed = new Rgba(14, 40, 66), Silt = new Rgba(24, 60, 84), Ridge = new Rgba(38, 84, 104), Lit = new Rgba(62, 116, 126), Glow = new Rgba(150, 222, 214);

        static float Bayer(int x, int y) => ((((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3)) + 0.5f) / 16;

        // How far a point is from where two of the cells that light throws on a bed meet.
        static float Web(float x, float y, float cell, int salt)
        {
            int cx = (int)MathF.Floor(x / cell), cy = (int)MathF.Floor(y / cell);
            float first = 999, second = 999;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    float dx = (cx + i + PixelNoise.Value(cx + i, cy + j, salt)) * cell - x, dy = (cy + j + PixelNoise.Value(cx + i, cy + j, salt + 1)) * cell - y, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < first) (first, second) = (d, first);
                    else if (d < second) second = d;
                }
            return second - first;
        }

        // The bed: ripples of silt that all run one way, lightest where the shafts come down on it, and the net the
        // light makes there.
        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = across * S + i + 0.5f - UltimateArt.Whole / 2f, y = down * S + j + 0.5f - UltimateArt.Whole / 2f;
                    float light = 1 - MathF.Sqrt(x * x + y * y * 1.15f) / 205 + 0.3f * (UltimateArt.Smooth(x / 46 + 40, y / 46 + 40, 6101) - 0.5f);
                    float bend = 5 * UltimateArt.Smooth(x / 38 + 60, y / 30 + 60, 6103);
                    float ripple = MathF.Sin(x * 0.085f + y * 0.33f + bend);
                    float tone = 0.12f + 0.62f * light + 0.13f * ripple + 0.06f * (Bayer(i, j) - 0.5f);
                    var color = tone < 0.12f ? Ink : tone < 0.32f ? Bed : tone < 0.56f ? Silt : tone < 0.74f ? Ridge : Lit;
                    // The shadow under each ripple.
                    if (ripple < -0.86f && tone > 0.2f) color = color.Mix(Ink, 0.4f);
                    if (light > 0.3f)
                    {
                        float web = Web(x, y * 1.35f, 27, 6107);
                        if (web < 1.5f && PixelNoise.Value((int)MathF.Floor(x / 6), (int)MathF.Floor(y / 6), 6109) < 0.35f + light * 0.6f) color = color.Mix(Glow, 0.16f + 0.24f * (light - 0.3f));
                    }
                    // Shells and stones here and there.
                    float grain = PixelNoise.Value((int)MathF.Floor(x), (int)MathF.Floor(y), 6111);
                    if (grain > 0.9985f) color = Glow.Mix(color, 0.45f);
                    else if (grain < 0.003f) color = color.Mix(Ink, 0.55f);
                    image[i, j] = color;
                }
            return image;
        }

        // ---- round it ----

        public const int Kelps = 4, KelpWidth = 40, KelpHeight = 150, KelpFrames = 4;

        // Weed as tall as a tower, swaying: a stalk or two and long leaves off either side, only their edges lit.
        public static PixelImage Kelp(int variant, int frame)
        {
            var image = new PixelImage(KelpWidth, KelpHeight);
            Rgba dark = new Rgba(8, 34, 44), leaf = new Rgba(14, 58, 62), edge = new Rgba(40, 104, 96);
            int stalks = 1 + variant % 2;
            for (int k = 0; k < stalks; k++)
            {
                float root = KelpWidth / 2f + (stalks == 1 ? 0 : k * 13 - 7), tall = KelpHeight * (0.98f - 0.16f * PixelNoise.Value(variant, k, 6121)), lean = PixelNoise.Value(variant, k, 6123) * 6.28f;
                float At(float up) => root + (2 + 5 * up) * MathF.Sin(up * 5.2f + lean + frame * MathF.PI / 2 * 0.8f);
                for (int y = 0; y < (int)tall; y++)
                {
                    float up = y / tall;
                    int row = KelpHeight - 1 - y;
                    float x = At(up), thick = 2.2f - 1.3f * up;
                    for (int px = (int)(x - thick); px <= (int)(x + thick); px++)
                        if (image.Inside(px, row)) image[px, row] = px >= (int)(x + thick) ? edge : dark;
                }
                for (int n = 0; n < 15; n++)
                {
                    float up = 0.08f + n / 16f, x = At(up);
                    int side = (n & 1) == 0 ? 1 : -1, row = KelpHeight - 1 - (int)(up * tall), length = (int)(13 - 5 * up);
                    for (int s = 0; s < length; s++)
                    {
                        float u = s / (float)length, thick = 2.7f * MathF.Sin(MathF.PI * MathF.Min(1, u * 0.86f + 0.12f));
                        int px = (int)(x + side * s), py = row - (int)(s * (0.55f + 0.3f * MathF.Sin(frame * MathF.PI / 2 + n)));
                        for (int t = -(int)thick; t <= (int)thick; t++)
                            if (image.Inside(px, py + t)) image[px, py + t] = t == -(int)thick ? edge : t > 0 ? dark : leaf;
                    }
                }
            }
            return image;
        }

        public const int RibWidth = 92, RibHeight = 60;

        // One rib of what lies there, its root to the left and its point in over the bed.
        public static PixelImage Rib(int variant)
        {
            var image = new PixelImage(RibWidth, RibHeight);
            Rgba bone = new Rgba(118, 146, 146), pale = new Rgba(176, 204, 194), shade = new Rgba(48, 78, 92), line = new Rgba(6, 18, 34);
            for (int s = 0; s <= 260; s++)
            {
                float u = s / 260f, x = 5 + 80 * MathF.Sin(u * 1.5f), y = RibHeight - 10 - 42 * MathF.Sin(u * 2.3f) + 9 * u * (variant % 2), r = 6.4f - 4.6f * u + 0.5f * MathF.Sin(u * 21 + variant);
                for (int dy = -8; dy <= 8; dy++)
                    for (int dx = -8; dx <= 8; dx++)
                    {
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        int px = (int)x + dx, py = (int)y + dy;
                        if (d > r + 1 || !image.Inside(px, py)) continue;
                        if (d > r)
                        {
                            if (!image.IsSet(px, py)) image[px, py] = line;
                            continue;
                        }
                        float lit = -dy / r;
                        bool worn = PixelNoise.Value(px / 3, py / 2, 6131 + variant) < 0.14f;
                        image[px, py] = worn ? shade : lit > 0.45f ? pale : lit > -0.3f ? bone : shade;
                    }
            }
            return image;
        }

        public const int ShaftWidth = 112, ShaftHeight = 320;

        // Light from above: broad at its foot, whole at the top and all but gone where it comes down. White, for the
        // colour it is given.
        public static PixelImage Shaft(int variant)
        {
            var image = new PixelImage(ShaftWidth, ShaftHeight);
            for (int y = 0; y < ShaftHeight; y++)
            {
                float down = (y + 0.5f) / ShaftHeight, half = 16 + 34 * down, middle = ShaftWidth / 2f;
                for (int x = 0; x < ShaftWidth; x++)
                {
                    float off = (x + 0.5f - middle) / half;
                    if (MathF.Abs(off) > 1) continue;
                    // Strands in it.
                    float strand = 0.72f + 0.28f * MathF.Sin(off * (7 + variant * 2) + variant * 2.1f), soft = 1 - off * off;
                    float a = strand * soft * (1 - down * down * 0.85f);
                    int step = (int)(a * 7 + Bayer(x, y) * 0.9f);
                    if (step > 0) image[x, y] = Rgba.White.WithAlpha(Math.Min(255, step * 36));
                }
            }
            return image;
        }

        public const int Bubbles = 3;
        public static PixelImage Bubble(int size)
        {
            int s = 3 + size * 2;
            var image = new PixelImage(s, s);
            float r = s / 2f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = MathF.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    if (d > r || d < r - 1.2f && !(x == s / 2 - 1 && y == s / 2 - 1)) continue;
                    image[x, y] = Glow.WithAlpha(y < s / 2 ? 230 : 140);
                }
            return image;
        }

        // The dark come up from below: whole at the bottom, let through at its top edge.
        public const int VeilSize = 64;
        public static PixelImage Veil()
        {
            var image = new PixelImage(VeilSize, VeilSize);
            for (int y = 0; y < VeilSize; y++)
                for (int x = 0; x < VeilSize; x++)
                    if ((y + 0.5f) / VeilSize > Bayer(x, y)) image[x, y] = Deep;
            return image;
        }

        // ---- its name ----

        // How large it is seen and how much of the water is still between, as it comes up.
        static readonly float[] Near = { 0.3f, 0.42f, 0.56f, 0.72f, 0.88f, 1, 1 }, Dim = { 1, 0.85f, 0.66f, 0.46f, 0.24f, 0.05f, 0 };

        // A blot far down that grows, and is letters, and stands sharp and lit from above in a hole of black water.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, Near.Length - 1);
            float near = Near[frame], dim = Dim[frame], cx = w / 2f, cy = h / 2f;
            Rgba black = new Rgba(2, 8, 22), far = new Rgba(26, 74, 100), crown = new Rgba(236, 255, 246), body = new Rgba(126, 218, 214), foot = new Rgba(48, 134, 160);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / (w / 2f), dy = (y + 0.5f - cy) / (h / 2f);
                    // The hole it comes out of: as wide as the picture, its rim never still.
                    float way = MathF.Atan2(dy, dx), rim = 0.9f + 0.05f * MathF.Sin(way * 5 + frame * 0.9f) + 0.04f * MathF.Sin(way * 9 - frame * 1.3f);
                    float hole = MathF.Pow(MathF.Pow(MathF.Abs(dx), 3) + MathF.Pow(MathF.Abs(dy), 3), 1 / 3f) / rim;
                    float open = 0.55f + 0.45f * near;
                    if (hole < open)
                    {
                        float edge = (open - hole) * 5;
                        if (edge > Bayer(x, y)) image[x, y] = black.WithAlpha(236);
                    }
                    float wave = dim * 3.2f * MathF.Sin(y * 0.35f + frame * 1.9f);
                    int sx = (int)MathF.Floor((x + 0.5f - cx + wave) / near + cx), sy = (int)MathF.Floor((y + 0.5f - cy) / near + cy);
                    float off = words.Out(sx, sy), blur = dim * 9;
                    if (words[sx, sy])
                    {
                        float at = words.Down(sy), inside = words.In(sx, sy);
                        var color = at < 0.3f ? crown : at < 0.68f ? body.Mix(crown, 0.35f) : foot.Mix(body, 0.45f);
                        // Lit from above only.
                        if (inside <= 1.2f && !words[sx, sy - 1]) color = Rgba.White;
                        else if (inside <= 1.2f && !words[sx, sy + 1]) color = foot;
                        image[x, y] = color.Mix(far, MathF.Min(0.92f, dim)).WithAlpha(255);
                    }
                    else if (off < blur && (1 - off / blur) * (1 - 0.3f * dim) > Bayer(x, y)) image[x, y] = far.Mix(black, 0.35f).WithAlpha(240);
                    else if (frame >= 5 && off < 2.6f) image[x, y] = off < 1.4f ? new Rgba(8, 40, 66) : black;
                }
            // What it let go on its way goes on up.
            if (frame >= 3)
                for (int i = 0; i < 22; i++)
                {
                    int px = (int)(PixelNoise.Value(i, 0, 6141) * w), py = (int)(h * (1.15f - PixelNoise.Value(i, 1, 6141) * 0.6f) - (frame - 3) * (6 + 5 * PixelNoise.Value(i, 2, 6141))), r = 1 + i % 2;
                    for (int a = 0; a < 12; a++)
                    {
                        int bx = px + (int)MathF.Round(r * MathF.Cos(a * 0.524f)), by = py + (int)MathF.Round(r * MathF.Sin(a * 0.524f));
                        if (image.Inside(bx, by) && words.Out(bx, by) > 3) image[bx, by] = Glow.WithAlpha(200);
                    }
                }
            return image;
        }
    }
}

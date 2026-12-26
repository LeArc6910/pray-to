using System;

namespace Game.Client
{
    // Where the red star fell (EB8): the hole in the middle of its crater, burnt black, with what is left of the star
    // still red down in the cracks it made.
    static partial class RedDragonArt
    {
        public const int CraterSize = 304;

        // The bowl, laid over the floor's own tiles; and, apart, the light down in its cracks, which breathes.
        public static PixelImage Crater(bool light)
        {
            var image = new PixelImage(CraterSize, CraterSize);
            const float m = CraterSize / 2f;
            Rgba deep = new Rgba(10, 5, 8), wall = new Rgba(20, 11, 14), lip = new Rgba(112, 82, 74), ash = new Rgba(58, 42, 42);
            for (int y = 0; !light && y < CraterSize; y++)
                for (int x = 0; x < CraterSize; x++)
                {
                    float dx = x + 0.5f - m, dy = y + 0.5f - m, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d > m) continue;
                    double turn = Math.Atan2(dy, dx);
                    // Three steps down, none of them round: each lip caught by the light where it faces the top of the picture.
                    float jag = 9 * Ring(turn, 7, 1) + 5 * Ring(turn, 17, 2);
                    float at = d + jag;
                    int step = at > 136 ? 0 : at > 97 ? 1 : at > 54 ? 2 : 3;
                    if (step == 0) { if ((x + y) % 2 == 0 && at > 131 && at < 142 && PixelNoise.Value(x / 2, y / 2, 611) > 0.5f) image[x, y] = ash.WithAlpha(150); continue; }
                    float edge = step == 1 ? 136 : step == 2 ? 97 : 54, down = edge - at;
                    bool south = dy > 0.25f * d;
                    if (down < 1.6f) image[x, y] = south ? lip.WithAlpha(210) : wall.WithAlpha(235);
                    else if (down < 6 && !south) image[x, y] = deep.WithAlpha(215);
                    else if (down < 4 && south) image[x, y] = ash.WithAlpha(190);
                    else
                    {
                        float grain = PixelNoise.Value(x / 4, y / 3, 612);
                        int dark = 52 + step * 34 + (grain > 0.7f ? 22 : 0);
                        image[x, y] = deep.WithAlpha((byte)Math.Min(230, dark));
                        if (PixelNoise.Hash(x, y, 613) % 97 == 0) image[x, y] = ash.WithAlpha(230);
                    }
                }
            // The cracks run out from the middle, bend, and fork once.
            for (int i = 0; i < 11; i++)
            {
                double way = i * Math.PI * 2 / 11 + 0.35 * (PixelNoise.Value(i, 3, 614) - 0.5f);
                float from = 6 + 14 * PixelNoise.Value(i, 4, 614), to = 92 + 46 * PixelNoise.Value(i, 5, 614);
                Crack(image, light, m, way, from, to, i);
                Crack(image, light, m, way + (i % 2 == 0 ? 0.24 : -0.24), from + (to - from) * 0.5f, to * 0.94f, i + 20);
            }
            return image;
        }

        static float Ring(double turn, int lobes, int salt)
        {
            double t = (turn / Math.PI + 1) / 2 * lobes;
            int a = (int)Math.Floor(t) % lobes, b = (a + 1) % lobes;
            float f = (float)(t - Math.Floor(t));
            f = f * f * (3 - 2 * f);
            return PixelNoise.Value(a, salt, 610) * (1 - f) + PixelNoise.Value(b, salt, 610) * f - 0.5f;
        }

        static void Crack(PixelImage image, bool light, float m, double way, float from, float to, int salt)
        {
            for (float d = from; d < to; d += 0.5f)
            {
                double bend = way + 0.16 * (PixelNoise.Value((int)(d / 9), salt, 615) - 0.5f);
                float left = 1 - (d - from) / (to - from);
                int x = (int)(m + Math.Cos(bend) * d), y = (int)(m + Math.Sin(bend) * d);
                int half = left > 0.72f ? 1 : 0;
                for (int oy = -half - 1; oy <= half + 1; oy++)
                    for (int ox = -half - 1; ox <= half + 1; ox++)
                    {
                        if (!image.Inside(x + ox, y + oy)) continue;
                        bool core = Math.Abs(ox) <= half && Math.Abs(oy) <= half;
                        if (!light) { if (core) image[x + ox, y + oy] = new Rgba(8, 3, 5, 245); }
                        else if (core && Math.Abs(ox) + Math.Abs(oy) <= half) image[x + ox, y + oy] = Hot[left > 0.8f ? 4 : left > 0.5f ? 3 : left > 0.25f ? 2 : 1].WithAlpha((byte)(120 + 135 * left));
                        else if (Math.Abs(ox) + Math.Abs(oy) == half + 1 && image[x + ox, y + oy].A == 0 && left > 0.15f) image[x + ox, y + oy] = Hot[0].WithAlpha((byte)(40 + 70 * left));
                    }
            }
        }
    }
}

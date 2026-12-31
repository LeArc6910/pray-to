using System;

namespace Game.Client
{
    // The two pictures the red dragon's effects are built of besides the shared ones (FxShape.Boulder, FxShape.Jet): rock
    // out of its crater, and a tongue of its fire that forks. Everything it throws used to be one round ball.
    static partial class RedDragonArt
    {
        // Its crater's rock, from the line round it to where light falls on it.
        static readonly Rgba[] CraterRock = { Rgba.Hex("#170C10"), Rgba.Hex("#341C20"), Rgba.Hex("#573230"), Rgba.Hex("#845048"), Rgba.Hex("#B4806A") };
        // Its fire out of its own heart: more blood in it than its breath has (DragonSkyArt.Fire).
        static readonly Rgba[] HeartFire = { Rgba.Hex("#2A0410"), Rgba.Hex("#6A0A1C"), Rgba.Hex("#B01428"), Rgba.Hex("#E0303A"), Rgba.Hex("#FF6A4A"), Rgba.Hex("#FFC07A"), Rgba.Hex("#FFF4DC") };

        // A rock with flat faces, lit from above and to the left, the star's fire in its cracks until it has cooled (+4).
        internal static PixelImage Boulder(int size, int frame)
        {
            size = Math.Clamp(size, 6, 48);
            int kind = frame & 3;
            bool cold = (frame & 4) != 0;
            const int corners = 7;
            var image = new PixelImage(size, size);
            float middle = (size - 1) / 2f;
            var reach = new float[corners];
            var turn = new float[corners];
            for (int i = 0; i < corners; i++)
            {
                turn[i] = (i + 0.5f * PixelNoise.Value(i, kind, 611)) * 2 * MathF.PI / corners;
                reach[i] = (0.72f + 0.28f * PixelNoise.Value(i, kind, 612)) * size / 2;
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - middle, dy = middle - y, way = MathF.Atan2(dy, dx), far = MathF.Sqrt(dx * dx + dy * dy);
                    if (way < turn[0]) way += 2 * MathF.PI;
                    int i = corners - 1;
                    while (i > 0 && way < turn[i]) i--;
                    int j = (i + 1) % corners;
                    float a = turn[i], b = turn[j] + (j == 0 ? 2 * MathF.PI : 0);
                    // Where the straight side between the two corners stands along this way.
                    float side = reach[i] * reach[j] * MathF.Sin(b - a) / (reach[i] * MathF.Sin(way - a) + reach[j] * MathF.Sin(b - way));
                    if (far > side) continue;
                    float share = far / side, faces = (a + b) / 2, lit = MathF.Cos(faces - 2.2f);
                    int tone = share < 0.42f ? 3 : lit > 0.45f ? 4 : lit > -0.1f ? 3 : lit > -0.6f ? 2 : 1;
                    if (share < 0.42f && kind % 2 == 1) tone = 2;
                    if (far > side - 1.2f) tone = lit > 0.5f && size > 10 ? 3 : 0;
                    // Its cracks run from the corners of the face on top to its own.
                    float near = MathF.Min(MathF.Abs(way - a), MathF.Abs(way - b)) * far;
                    bool crack = size >= 10 && (i + kind) % 3 != 0 && near < (size > 22 ? 1.1f : 0.7f) && share > 0.25f && share < 0.9f;
                    image[x, y] = !crack ? CraterRock[tone] : cold ? CraterRock[0] : share < 0.6f ? DragonSkyArt.Fire[4] : DragonSkyArt.Fire[2];
                }
            return image;
        }

        // A tongue of fire's frame: which of three it is, and how far it has burnt down (0 white at its root, 1 all orange,
        // 2 its root gone and only the ends left).
        internal static int JetFrame(int kind, int burnt) => (kind % 3 + 3) % 3 + 3 * Math.Clamp(burnt, 0, 2);

        // Fire blown along +x: narrow and white where it leaves, wider, then parting into two or three points of different
        // lengths. Hearts: its own heart's crimson in place of its breath's orange.
        internal static PixelImage Jet(bool hearts, int length, int frame)
        {
            length = Math.Clamp(length, 24, 216);
            int kind = frame % 3, burnt = frame / 3;
            var ramp = hearts ? HeartFire : DragonSkyArt.Fire;
            int half = Math.Max(6, (int)(length * 0.27f));
            var image = new PixelImage(length, 2 * half + 1);
            int points = 2 + (kind + 1) % 2;
            Span<float> starts = stackalloc float[4], ends = stackalloc float[4], leans = stackalloc float[4];
            // The stem, and what parts from it.
            (starts[0], ends[0], leans[0]) = (0, 0.7f, 0);
            for (int k = 1; k <= points; k++)
            {
                float side = points == 2 ? 2 * k - 3 : k - 2;
                starts[k] = 0.3f + 0.14f * PixelNoise.Value(k, kind, 621);
                ends[k] = side == 0 ? 0.99f : 0.74f + 0.25f * PixelNoise.Value(k, kind, 622);
                leans[k] = side * (0.15f + 0.07f * PixelNoise.Value(k, kind, 623)) + (side == 0 ? 0.05f * (kind - 1) : 0);
            }
            for (int x = 0; x < length; x++)
            {
                float u = (x + 0.5f) / length;
                float wave = 0.018f * length * MathF.Sin(u * 11 + kind * 2.1f) * u;
                for (int y = -half; y <= half; y++)
                {
                    float best = 0;
                    for (int k = 0; k <= points; k++)
                    {
                        if (u < starts[k] || u > ends[k]) continue;
                        float own = (u - starts[k]) / (ends[k] - starts[k]);
                        float mid = wave + leans[k] * length * own * (2 - own) * 0.95f;
                        float wide = k == 0 ? length * (0.02f + 0.13f * MathF.Sin(MathF.PI * MathF.Min(1, own * 0.86f))) : length * 0.085f * MathF.Pow(1 - own, 0.7f);
                        // Its edge licks: the same little teeth on both sides would be a saw.
                        wide *= 0.72f + 0.5f * PixelNoise.Value(x / 5 + 40 * k, (y < mid ? 1 : 0) + 2 * kind, 624);
                        if (wide < 0.6f) continue;
                        best = MathF.Max(best, 1 - MathF.Abs(y - mid) / wide);
                    }
                    if (best <= 0) continue;
                    float heat = (0.35f + 0.75f * best) * (1.18f - 0.72f * u);
                    if (burnt == 1) heat = heat * 0.78f - 0.04f;
                    if (burnt == 2)
                    {
                        // Out from the root, and in holes.
                        if (u < 0.34f + 0.12f * best || PixelNoise.Value(x / 3, (y + half) / 3, 625 + kind) < 0.34f + 0.25f * (1 - best)) continue;
                        heat = 0.36f * best + 0.1f;
                    }
                    int tone = heat > 0.92f ? 6 : heat > 0.74f ? 5 : heat > 0.56f ? 4 : heat > 0.4f ? 3 : heat > 0.24f ? 2 : 1;
                    image[x, half - y] = ramp[tone];
                }
            }
            return image;
        }
    }
}

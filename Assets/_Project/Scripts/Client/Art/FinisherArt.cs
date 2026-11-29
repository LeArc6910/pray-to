using System;

namespace Game.Client
{
    // The band a boss finisher's name sits on (F1, 2026-11-29, Docs/BossFinishers.md 3): one stroke of a broad brush
    // across, ragged at both ends, in greys only so the screen can tint it the boss's colour (GUI.color). Light in
    // the middle of the stroke, darker toward its edges; clear round it.
    static class FinisherArt
    {
        public const int Width = 192;
        public const int Height = 32;

        // Six flat greys, light to dark: a drawn stroke, not a gradient, so it stays crisp when the screen shrinks it.
        static readonly int[] Tones = { 255, 228, 192, 152, 110, 74 };

        public static PixelImage Band()
        {
            var image = new PixelImage(Width, Height);
            float centre = Height / 2f;
            for (int y = 0; y < Height; y++)
            {
                // Each row is one bristle's track. Where it lands and where it runs dry differ row by row: the brush
                // comes down blunt on the left and drags out into long dry streaks on the right.
                float across = (y + 0.5f - centre) / (Height / 2f);
                float left = 5 + 7 * across * across + 5 * Hash(y, 1) + (Hash(y, 2) < 0.2f ? 6 : 0);
                float right = Width - 4 - 26 * (float)Math.Pow(Math.Abs(across), 1.4) - 24 * Hash(y, 3) * Hash(y, 4)
                    - (Hash(y, 5) < 0.25f ? 14 : 0);
                // Two rows at a time share a dry spell, so a gap is a streak two dots tall, not a hairline.
                int pair = y / 2;
                bool dry = Hash(pair, 6) < 0.55f;
                bool dark = Hash(pair, 7) < 0.3f;
                for (int x = (int)left; x <= (int)right; x++)
                {
                    float t = (x + 0.5f) / Width;
                    // The stroke's body: full early, narrowing after two thirds, its edges wandering a dot or so.
                    float body = t < 0.07f ? 0.62f + 0.38f * (float)Math.Sqrt(t / 0.07f) : t < 0.62f ? 1 : 1 - 0.42f * (t - 0.62f) / 0.38f;
                    float half = (Height / 2f - 2) * body;
                    float middle = centre + 1.2f * (float)Math.Sin(t * 4.4 + 0.6) - 0.8f * t;
                    float top = middle - half + 0.9f * (float)Math.Sin(t * 23 + 1.3);
                    float bottom = middle + half + 0.9f * (float)Math.Sin(t * 17 + 4.1);
                    float at = y + 0.5f;
                    if (at < top || at > bottom) continue;
                    // Dry brush: gaps open in runs of six to ten dots, more of them the further the stroke has gone
                    // (and a few where the brush first touched).
                    int run = (x + (int)(Hash(pair, 8) * 9)) / (6 + (int)(Hash(pair, 9) * 5));
                    float thin = t > 0.64f ? (t - 0.64f) * 3f : t < 0.1f ? (0.1f - t) * 3 : 0;
                    if (dry && Hash(run, 10 + pair) < thin) continue;
                    // Light along a line a little above the middle, darkening to both edges; the lower edge darkest,
                    // where the ink pools.
                    float off = at < middle - 1.5f ? (middle - 1.5f - at) / Math.Max(1, middle - 1.5f - top) : (at - middle + 1.5f) / Math.Max(1, bottom - middle + 1.5f);
                    int tone = off < 0.3f ? 0 : off < 0.52f ? 1 : off < 0.7f ? 2 : off < 0.85f ? 3 : 4;
                    if (at > middle && off > 0.93f) tone = 5;
                    // The ends are thinner ink: a step darker over the last stretch each way.
                    if (x - left < 3 || right - x < 5) tone = Math.Min(5, tone + 1);
                    // A bristle that carried less ink: a darker line along part of its track.
                    if (dark && tone < 4 && Hash(run / 3, 40 + pair) < 0.6f) tone++;
                    int grey = Tones[tone];
                    image[x, y] = new Rgba(grey, grey, grey, 255);
                }
            }
            // A few flecks thrown off past the dry end.
            int[] flecks = { 186, 9, 189, 14, 187, 21, 190, 18, 2, 12, 3, 19, 184, 25 };
            for (int i = 0; i < flecks.Length; i += 2)
                if (!image.IsSet(flecks[i], flecks[i + 1])) image[flecks[i], flecks[i + 1]] = new Rgba(Tones[4], Tones[4], Tones[4], 255);
            return image;
        }

        // The same scatter every time, from 0 up to 1.
        static float Hash(int a, int b)
        {
            uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u;
            h ^= h >> 15;
            h *= 0x2C1B3C6Du;
            h ^= h >> 12;
            h *= 0x297A2D39u;
            h ^= h >> 15;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }
}

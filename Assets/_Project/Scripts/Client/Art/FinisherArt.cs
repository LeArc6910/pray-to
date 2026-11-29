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

        public static PixelImage Band()
        {
            var image = new PixelImage(Width, Height);
            for (int x = 0; x < Width; x++)
            {
                float t = (x + 0.5f) / Width;
                // Thick through the middle, thinning and breaking up toward the ends.
                float half = Height / 2f * (0.55f + 0.45f * (float)Math.Pow(Math.Sin(Math.PI * t), 0.35));
                float middle = Height / 2f + (float)Math.Sin(t * 5.1) * 1.5f;
                for (int y = 0; y < Height; y++)
                {
                    float off = Math.Abs(y + 0.5f - middle) / Math.Max(1, half);
                    if (off > 1) continue;
                    // Bristle streaks: some rows run out before the end of the stroke.
                    int row = (y * 7919) % 13;
                    if (t < 0.03f + row * 0.006f || t > 0.97f - row * 0.008f) continue;
                    int grey = (int)(235 - 120 * off * off - (row % 3) * 10);
                    image[x, y] = new Rgba(grey, grey, grey, 255);
                }
            }
            return image;
        }
    }
}

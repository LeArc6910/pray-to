using System;

namespace Game.Client
{
    // The burning shape of a blow of the crown wraith's: lit whole to its very edge for a moment, then the light drawn in
    // from the edge to the middle and gone, as the drowned hall takes it back. What is told next is seen again at once.
    static class CrownBlastArt
    {
        const float Whole = 0.06f, Pace = 420, Gone = 0.3f;

        public static bool Drain(HazardField field, Rgba[] ramp, float age, byte[] buffer, bool flip, float strength)
        {
            int w = field.Width, h = field.Height;
            bool flash = age < Whole, any = false;
            float tau = age - Whole, left = Math.Clamp(1 - tau / Gone, 0, 1);
            int drawn = flash ? 0 : (int)(tau * Pace);
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int at = row + x * 4, depth = field.Depth[y * w + x], under = depth - drawn;
                    buffer[at + 3] = 0;
                    if (depth == 0 || left <= 0) continue;
                    if (flash) HazardArt.Put(buffer, at, depth <= 3 ? Rgba.White : ramp[0], (depth <= 3 ? 1 : 0.62f) * strength);
                    // The edge of what it hit, crisp a moment longer.
                    else if (depth == 1 && tau < 0.08f) HazardArt.Put(buffer, at, ramp[1], 0.9f * strength);
                    else if (under <= 0) continue;
                    else if (under <= 2) HazardArt.Put(buffer, at, ramp[1], 0.9f * left * strength);
                    else if (under <= 6) HazardArt.Put(buffer, at, ramp[2], 0.7f * left * strength);
                    else HazardArt.Put(buffer, at, ramp[2], 0.5f * left * left * strength);
                    any = true;
                }
            }
            return any;
        }

        // Where lightning ran over the floor: a crack down each of its ways (degrees, y up), black with a thread of gold still
        // in it, and none anywhere between.
        public static void Cracks(HazardField field, float[] ways, float reach, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            void Dot(int x, int y, Rgba c, float alpha)
            {
                if (x >= 0 && y >= 0 && x < w && y < h && field.Depth[y * w + x] > 2) HazardArt.Put(buffer, ((flip ? h - 1 - y : y) * w + x) * 4, c, alpha);
            }
            for (int k = 0; k < ways.Length; k++)
            {
                double a = ways[k] * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
                float off = 0;
                for (int d = 5; d < reach * 0.86f; d++)
                {
                    if (d % 5 == 0) off += (PixelNoise.Value(d, k * 31, seed) - 0.5f) * 5;
                    int x = (int)Math.Round(field.OriginX + c * d - s * off), y = (int)Math.Round(field.OriginY - s * d - c * off);
                    bool gold = (d + k * 3) % 11 < 6 && d < reach * 0.6f;
                    Dot(x, y, gold ? new Rgba(255, 220, 96) : new Rgba(20, 16, 34), gold ? 0.9f : 0.85f);
                    Dot(x, y + 1, new Rgba(20, 16, 34), d < reach * 0.5f ? 0.8f : 0.45f);
                }
            }
        }
    }
}

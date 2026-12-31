using System;

namespace Game.Client
{
    // The silk mother's eggs and the sac they hang in (Docs/EffectReview/silk_mother.md, brood): ovals wound in thread, with
    // something green in them. Drawn once each at a size and kept, as every piece is.
    static partial class SkillFxArt
    {
        // Size its height. Frame 0 an egg, 1 one that stirs, 2 one that has cracked, 3 the cup left of its shell, 4 its cap;
        // 5 the sac with eggs seen through it, 6 the sac splitting.
        static PixelImage SilkEgg(int size, int frame)
        {
            bool sac = frame >= 5;
            int high = Math.Max(5, size), wide = Math.Max(4, (int)Math.Round(high * (sac ? 1.12f : 0.74f)));
            var image = new PixelImage(wide, high);
            Rgba rim = Rgba.Hex("#1C1628"), lit = Rgba.Hex("#E6ECEC"), mid = Rgba.Hex("#B4BEC6"), low = Rgba.Hex("#747E90"), wound = Rgba.Hex("#8E98A6"), sap = Rgba.Hex("#A6DC5C"), moss = Rgba.Hex("#4E8A3A");
            float cx = wide / 2f, cy = high * (sac ? 0.54f : 0.53f);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    float v = (y + 0.5f - cy) / (high / 2f);
                    // Narrower at the top.
                    float half = wide / 2f * (float)Math.Sqrt(Math.Max(0, 1 - v * v)) * (1 + 0.16f * v), off = x + 0.5f - cx;
                    if (Math.Abs(off) > half) continue;
                    // A shell's broken edge.
                    float jag = cy + ((x * 5 + 1) % 3 - 1) * Math.Max(1, high * 0.08f);
                    if (frame == 3 && y < jag || frame == 4 && y > jag - 1) continue;
                    float light = -off / half * 0.6f - v * 0.7f;
                    var color = half - Math.Abs(off) < 1 || Math.Abs(v) > 1 - 2f / high ? rim : light > 0.32f ? lit : light > -0.35f ? mid : low;
                    if (color.R != rim.R || color.B != rim.B)
                    {
                        bool inner = frame == 3 && y < jag + 2;
                        // The thread it is wound in, slantwise.
                        if (!inner && high > 7 && (y * 2 + x + (sac ? x * x / 9 : 0)) % (sac ? 9 : 7) == 0) color = wound;
                        if (inner) color = moss;
                        if (frame == 1 && off * off / (half * half) + v * v < 0.3f) color = off * off / (half * half) + v * v < 0.1f ? sap : moss;
                    }
                    image[x, y] = color;
                }
            if (frame == 2)
                for (int k = 0, x = wide / 2, y = (int)(high * 0.2f); y < high * 0.8f; y++, k++)
                {
                    x += k % 4 < 2 ? 1 : -1;
                    if (image.Inside(x, y)) image[x, y] = rim;
                    if (image.Inside(x - 1, y) && k % 3 == 0) image[x - 1, y] = sap;
                }
            if (!sac) return image;
            // The eggs in it, dark through the silk with a point of green.
            for (int i = 0; i < 5; i++)
            {
                float turn = i * 1.2566f + 0.4f, ex = cx + (float)Math.Cos(turn) * wide * 0.24f, ey = cy + (float)Math.Sin(turn) * high * 0.24f, r = Math.Max(1.2f, high * 0.11f);
                for (int y = (int)(ey - r - 1); y <= ey + r + 1; y++)
                    for (int x = (int)(ex - r - 1); x <= ex + r + 1; x++)
                    {
                        float dx = (x + 0.5f - ex) / r, dy = (y + 0.5f - ey) / (r * 1.25f), d = dx * dx + dy * dy;
                        if (d <= 1 && image.Inside(x, y) && image[x, y].A > 0) image[x, y] = d < 0.25f ? sap : moss;
                    }
            }
            if (frame == 6)
                for (int x = (int)(wide * 0.2f); x < wide * 0.82f; x++)
                {
                    int y = (int)(cy + (x % 5 < 3 ? x % 5 : 5 - x % 5) - 1), open = x > wide * 0.35f && x < wide * 0.65f ? 1 : 0;
                    for (int k = -open; k <= open; k++) if (image.Inside(x, y + k)) image[x, y + k] = rim;
                }
            return image;
        }
    }
}

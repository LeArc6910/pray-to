using System;

namespace Game.Client
{
    // What a hand, a wheel or a face of the colossus's is made of: gold as it goes, ice while time stands, violet as it is
    // wound back.
    enum ClockStuff : byte
    {
        Gold,
        Ice,
        Violet,
    }

    // The pictures of the royal colossus's beats (Docs/BossRework.md 4.4): the hands that hang over what time holds, the
    // number each will fall by, the wheels that roll over the floor, and the face that stands over the hall.
    static partial class ColossusArt
    {
        static readonly Rgba[] Ice =
        {
            new Rgba(12, 22, 44), new Rgba(28, 58, 96), new Rgba(62, 118, 164), new Rgba(120, 188, 222), new Rgba(188, 234, 250), new Rgba(250, 255, 255),
        };
        static readonly Rgba[] Backward =
        {
            new Rgba(20, 10, 40), new Rgba(52, 30, 96), new Rgba(96, 60, 162), new Rgba(152, 104, 222), new Rgba(204, 168, 255), new Rgba(246, 234, 255),
        };

        static Rgba[] StuffOf(ClockStuff stuff) => stuff == ClockStuff.Ice ? Ice : stuff == ClockStuff.Violet ? Backward : Brass;

        public const int NeedleHalf = 15;

        // A hand of the clock lying along its way, its root at the left edge and its point at the right: a thin shaft with
        // a ring on it, swelling to a spade.
        public static PixelImage Needle(int length, ClockStuff stuff)
        {
            const int h = NeedleHalf * 2 + 1;
            var image = new PixelImage(length, h);
            var c = StuffOf(stuff);
            float spade = Math.Min(64, length * 0.45f), start = length - spade - 3, ringAt = start - 9;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < length; x++)
                {
                    float v = y - NeedleHalf, side = Math.Abs(v);
                    float half;
                    if (x < start) half = 2.4f + 1.6f * (1 - x / start);
                    else
                    {
                        // Belly near the root of the spade, then drawn out to the point.
                        float t = (x - start) / spade;
                        half = t < 0.3f ? 2.4f + 10.5f * (float)Math.Sin(t / 0.3f * Math.PI / 2) : 12.9f * (float)Math.Pow(Math.Max(0, 1 - (t - 0.3f) / 0.7f), 1.25);
                    }
                    float ring = (float)Math.Sqrt((x - ringAt) * (x - ringAt) + v * v);
                    bool inRing = ring < 9.5f && ring > 4.5f;
                    if (ring <= 4.5f || !inRing && side > half) continue;
                    float n = inRing ? (ring - 7) / 2.5f : v / Math.Max(1, half);
                    int tone = Math.Abs(n) < 0.18f ? 5 : n < -0.5f ? 4 : n < 0.45f ? 3 : 2;
                    // The spade's heart is cut out of it.
                    if (!inRing && x > start + spade * 0.2f && x < start + spade * 0.48f && side < half * 0.42f) tone = side < half * 0.2f ? 0 : 1;
                    image[x, y] = c[tone];
                }
            return image.Outlined(c[0]);
        }

        // A wheel seen flat, this many pixels to the tips of its teeth: twelve teeth, a rim with rivets, five spokes over the
        // dark and a hub.
        public static PixelImage Wheel(int radius, ClockStuff stuff)
        {
            int size = radius * 2 + 3;
            var image = new PixelImage(size, size);
            var c = StuffOf(stuff);
            float r = radius, m = size / 2f;
            const int teeth = 12, spokes = 5;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - m, v = m - (y + 0.5f), far = (float)Math.Sqrt(u * u + v * v);
                    double angle = Math.Atan2(v, u) / (2 * Math.PI) + 1;
                    double tooth = angle * teeth - Math.Floor(angle * teeth);
                    // Each tooth narrows to its tip.
                    float reach = Math.Abs(tooth - 0.5) < 0.27 - 0.1 * Math.Max(0, (far - r * 0.84f) / (r * 0.16f)) ? r : r * 0.84f;
                    if (far > reach) continue;
                    // Lit from the upper left.
                    float light = (v - u) / Math.Max(1, far);
                    int tone;
                    if (far > reach - 1.4f) tone = light > 0.2f ? 5 : 1;
                    else if (far > r * 0.64f)
                    {
                        double rivet = angle * teeth - Math.Floor(angle * teeth) - 0.5;
                        float at = (float)(rivet * 2 * Math.PI / teeth * far), across = far - r * 0.74f;
                        tone = at * at + across * across < r * r * 0.0022f ? 1 : far < r * 0.67f ? 1 : light > 0.5f ? 4 : light > -0.6f ? 3 : 2;
                    }
                    else if (far < r * 0.09f) tone = 0;
                    else if (far < r * 0.25f) tone = far > r * 0.21f ? 1 : light > 0.2f ? 5 : 3;
                    else
                    {
                        double spoke = angle * spokes - Math.Floor(angle * spokes) - 0.5;
                        float across = (float)(spoke * 2 * Math.PI / spokes * far);
                        if (Math.Abs(across) > r * 0.085f)
                        {
                            image[x, y] = c[0].WithAlpha(150);
                            continue;
                        }
                        tone = Math.Abs(across) > r * 0.05f ? 2 : 4;
                    }
                    image[x, y] = c[tone];
                }
            return image;
        }

        static readonly string[][] Numbers =
        {
            new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
            new[] { ".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####" },
            new[] { ".###.", "#...#", "....#", "..##.", "....#", "#...#", ".###." },
            new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            new[] { ".###.", "#....", "####.", "#...#", "#...#", "#...#", ".###." },
        };

        // The number a held blow will fall by (1 to 6), on a little face of its own.
        public static PixelImage Number(int number, ClockStuff stuff)
        {
            const int size = 23;
            var image = new PixelImage(size, size);
            var c = StuffOf(stuff);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x - size / 2, v = y - size / 2, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > 11.3f) continue;
                    image[x, y] = far > 10.2f ? c[0] : far > 8.4f ? v < 0 ? c[4] : c[2] : c[0].Mix(c[1], 0.35f).WithAlpha(235);
                }
            var rows = Numbers[Math.Max(1, Math.Min(Numbers.Length, number)) - 1];
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == '#') image.Fill(7 + x * 2, 5 + y * 2, 2, 2, y < 4 ? c[5] : c[4]);
            return image;
        }

        // The face that stands over the hall as time stops or is wound back: rings of light, a stroke for each minute and
        // a longer one for each hour, nothing between them.
        public static PixelImage Halo(int radius, ClockStuff stuff)
        {
            int size = radius * 2 + 1;
            var image = new PixelImage(size, size);
            var c = StuffOf(stuff);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x - radius, v = radius - y, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > radius || far < radius * 0.3f) continue;
                    double minute = (Math.Atan2(v, u) / (2 * Math.PI) + 1) * 60, near = Math.Round(minute);
                    float across = (float)Math.Abs((minute - near) * 2 * Math.PI / 60 * far);
                    bool hour = (int)near % 5 == 0;
                    float share = far / radius;
                    int tone = 0, alpha = 0;
                    if (share > 0.985f || Math.Abs(share - 0.86f) < 0.005f) (tone, alpha) = (4, 210);
                    else if (share > 0.965f) (tone, alpha) = (3, 90);
                    else if (hour && share > 0.76f && across < (share > 0.86f ? 3.2f : 1.6f)) (tone, alpha) = (across < 1.2f ? 5 : 4, 220);
                    else if (!hour && share > 0.9f && across < 0.9f) (tone, alpha) = (3, 170);
                    else if (Math.Abs(share - 0.34f) < 0.006f) (tone, alpha) = (3, 150);
                    if (alpha > 0) image[x, y] = c[tone].WithAlpha(alpha);
                }
            return image;
        }
    }
}

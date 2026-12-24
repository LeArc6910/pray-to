using System;

namespace Game.Client
{
    // What a hand, a wheel or a face of the colossus's is made of: gold as it goes, ice while time stands, and old bronze
    // gone green where it is wound back past its years.
    enum ClockStuff : byte
    {
        Gold,
        Ice,
        Aged,
    }

    // The pictures of the royal colossus's beats (Docs/BossRework.md 4.4): the hands that hang over what time holds, the
    // number each will fall by, the wheels that roll over the floor, the great pendulum, the face that stands over the
    // hall, and the strokes of the dial its blows leave in the floor.
    static partial class ColossusArt
    {
        static readonly Rgba[] Ice =
        {
            new Rgba(12, 22, 44), new Rgba(28, 58, 96), new Rgba(62, 118, 164), new Rgba(120, 188, 222), new Rgba(188, 234, 250), new Rgba(250, 255, 255),
        };
        static readonly Rgba[] Verdigris =
        {
            new Rgba(16, 22, 26), new Rgba(40, 52, 48), new Rgba(58, 96, 86), new Rgba(79, 143, 126), new Rgba(146, 196, 164), new Rgba(238, 240, 200),
        };

        static Rgba[] StuffOf(ClockStuff stuff) => stuff == ClockStuff.Ice ? Ice : stuff == ClockStuff.Aged ? Verdigris : Brass;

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

        // How wide the pendulum's picture is each side of its rod, and how far short of its end its weight's middle hangs.
        public const int BobHalf = 46;

        // The great pendulum lying along its way, hung by its left edge: two rods with bars across them, and near the end a
        // round weight of old bronze, green in its grooves, with a stroke for each hour round its rim.
        public static PixelImage Pendulum(int length)
        {
            const int h = BobHalf * 2 + 1;
            const float bob = BobHalf - 4;
            var image = new PixelImage(length, h);
            float at = length - BobHalf - 6;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < length; x++)
                {
                    float v = BobHalf - y, u = x - at, far = (float)Math.Sqrt(u * u + v * v), side = Math.Abs(v);
                    Rgba c;
                    if (far <= bob)
                    {
                        float light = (v - u) / Math.Max(1, far), share = far / bob;
                        double hour = (Math.Atan2(v, u) / (2 * Math.PI) + 1) * 12;
                        float across = (float)(Math.Abs(hour - Math.Round(hour)) * 2 * Math.PI / 12 * far);
                        bool old = PixelNoise.Value(x / 3, y / 3, 77) > 0.62f;
                        if (share > 0.96f) c = Brass[light > 0.2f ? 5 : 1];
                        else if (share > 0.84f) c = Brass[light > 0.5f ? 4 : light > -0.6f ? 3 : 2];
                        else if (share > 0.8f) c = Verdigris[0];
                        else if (share > 0.62f) c = across < 1.3f ? Brass[4] : old ? Verdigris[3] : Verdigris[2];
                        else if (share > 0.58f) c = Bronze[1];
                        else if (share > 0.2f) c = old && light < 0.3f ? Verdigris[3] : Bronze[light > 0.6f ? 4 : light > -0.4f ? 3 : 2];
                        else c = share > 0.15f ? Bronze[1] : Brass[light > 0 ? 5 : 3];
                    }
                    else if (x > at) continue;
                    else if (side > 3.2f && side < 6.8f) c = Brass[v > 0 ? side > 5.6f ? 5 : 3 : side > 5.6f ? 1 : 2];
                    else if (side <= 9 && x % 40 < 5) c = Bronze[x % 40 == 0 ? 5 : x % 40 < 3 ? 3 : 1];
                    // Where it narrows onto its weight.
                    else if (at - x < bob + 12 && side < 12) c = Bronze[v > 6 ? 4 : v > -4 ? 3 : 2];
                    else continue;
                    image[x, y] = c;
                }
            return image.Outlined(Bronze[0]);
        }

        static readonly string[][] Digits =
        {
            new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            new[] { ".#", "##", ".#", ".#", ".#", ".#", ".#" },
            new[] { ".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####" },
            new[] { ".###.", "#...#", "....#", "..##.", "....#", "#...#", ".###." },
            new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            new[] { ".###.", "#....", "####.", "#...#", "#...#", "#...#", ".###." },
            new[] { "#####", "....#", "...#.", "...#.", "..#..", "..#..", "..#.." },
            new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            new[] { ".###.", "#...#", "#...#", ".####", "....#", "....#", ".###." },
        };

        // A number (to 99) on a little face of its own: what a held blow will fall by, and how often its bell has tolled.
        public static PixelImage Number(int number, ClockStuff stuff)
        {
            string word = Math.Max(0, Math.Min(99, number)).ToString();
            int wide = -1;
            foreach (char digit in word) wide += Digits[digit - '0'][0].Length + 1;
            int size = word.Length > 1 ? 29 : 23, middle = size / 2;
            var image = new PixelImage(size, size);
            var c = StuffOf(stuff);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x - middle, v = y - middle, far = (float)Math.Sqrt(u * u + v * v), rim = middle + 0.3f;
                    if (far > rim) continue;
                    image[x, y] = far > rim - 1.1f ? c[0] : far > rim - 2.9f ? v < 0 ? c[4] : c[2] : c[0].Mix(c[1], 0.35f).WithAlpha(235);
                }
            int at = middle + 1 - wide;
            foreach (char digit in word)
            {
                var rows = Digits[digit - '0'];
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                        if (rows[y][x] == '#') image.Fill(at + x * 2, middle - 6 + y * 2, 2, 2, y < 4 ? c[5] : c[4]);
                at += (rows[0].Length + 1) * 2;
            }
            return image;
        }

        // What its blow leaves in the floor (written over the shared scar's buffer): no cracks but the strokes of a dial,
        // cut round where the blow came from, a short one for each minute and a long one for each hour, ring within ring,
        // the gilt still bright on one side of the cut. The floor between them is left as it was.
        public static void TickScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            const float ring = 30;
            int w = field.Width, h = field.Height;
            // A round mark is a small dial of its own; a wedge or a ring is part of the great one.
            bool own = field.Form == HazardForm.Circle;
            int turned = (int)(PixelNoise.Hash(seed, 5, 71) % 60);
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int at = row + x * 4, depth = field.Depth[y * w + x];
                    buffer[at + 3] = 0;
                    if (depth < 1) continue;
                    float u = (x + 0.5f - field.OriginX) * field.Scale, v = (field.OriginY - y - 0.5f) * field.Scale;
                    float far = (float)Math.Sqrt(u * u + v * v), inward = depth * field.Scale;
                    double minute = (Math.Atan2(v, u) / (2 * Math.PI) + 1) * 60, near = Math.Round(minute);
                    // Pixels to one side of the stroke; which it is, the hours' lying on the great face's own numbers.
                    float across = (float)((minute - near) * 2 * Math.PI / 60 * far);
                    bool hour = ((int)near + (own ? turned : 0)) % 5 == 0;
                    float along;
                    if (own) along = inward - 3;
                    else
                    {
                        if (far < ring * 1.5f && !hour) continue;
                        along = far % ring;
                    }
                    if (along < 0 || along >= (hour ? 11 : 5)) continue;
                    if (own && far < 14 && !hour) continue;
                    float half = hour ? 1.5f : 0.8f;
                    if (Math.Abs(across) > half + 0.9f) continue;
                    bool cut = across < half - 0.8f && across > -half;
                    if (!cut && across < 0) continue;
                    var c = cut ? Bronze[0] : PixelNoise.Value((int)near, (int)(far / ring), 13 + seed) > 0.7f ? Patina : Brass[hour ? 4 : 3];
                    buffer[at] = c.R;
                    buffer[at + 1] = c.G;
                    buffer[at + 2] = c.B;
                    buffer[at + 3] = (byte)(cut ? 215 : 190);
                }
            }
        }

        // The face that stands over the hall as time stops, is wound back or tolls, and round a number it spares: rings of light, a stroke for each minute and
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

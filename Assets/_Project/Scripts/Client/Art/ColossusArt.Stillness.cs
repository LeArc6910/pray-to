using System;

namespace Game.Client
{
    // The place of the time that stands (Docs/BossUltimate.md): a white face of enamel with all colour gone from it, the
    // shadow of a pendulum halted over it, and what flew up from the floor hanging where it was. Its name flies apart,
    // stands still in the air, and comes back together.
    static partial class ColossusArt
    {
        // The floor comes in rings about the middle, a quarter of each at a time, so that the colour can come back from
        // the middle outward.
        public const int StillRings = 5, StillQuarter = UltimateArt.Whole / 2;
        // How wide a ring is (tiles); the last goes on to the corners.
        public const float StillRingWide = 2.7f;

        static readonly Rgba[] Enamel = { new Rgba(46, 52, 66), new Rgba(82, 90, 106), new Rgba(108, 116, 132), new Rgba(126, 134, 149), new Rgba(142, 149, 162), new Rgba(168, 174, 184) };
        static readonly Rgba[] Ash = { new Rgba(24, 28, 40), new Rgba(62, 70, 88), new Rgba(100, 110, 130), new Rgba(150, 160, 178), new Rgba(204, 212, 224), new Rgba(244, 248, 252) };

        // What lies past the face.
        static readonly Rgba StillDark = new Rgba(26, 31, 43);

        static float Bayer(int x, int y) => (((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3) + 0.5f) / 16;

        // side: 0 the upper right quarter, then on counterclockwise.
        public static PixelImage Still(int ring, int side)
        {
            const int q = StillQuarter;
            var image = new PixelImage(q, q);
            for (int py = 0; py < q; py++)
                for (int px = 0; px < q; px++)
                {
                    int x = side is 0 or 3 ? px : px - q, y = side < 2 ? q - 1 - py : -1 - py;
                    float far = Far(x + 0.5f, y + 0.5f) / Tile;
                    int at = Math.Min(StillRings - 1, Math.Max(0, (int)((far + (Bayer(px, py) - 0.5f) * 0.9f) / StillRingWide)));
                    if (at == ring) image[px, py] = StillAt(x, y, far);
                }
            return image;
        }

        static Rgba StillAt(int x, int y, float far)
        {
            float mottled = UltimateArt.Smooth(x / 34f + 40, y / 34f + 40, 761) * 0.7f + UltimateArt.Smooth(x / 9f + 90, y / 9f + 90, 762) * 0.3f;
            int tone = mottled + (Bayer(x & 3, y & 3) - 0.5f) * 0.16f > 0.56f ? 4 : 3;
            double round = 0.25 - Math.Atan2(y + 0.5, x + 0.5) / (2 * Math.PI) + 1;
            float minute = Math.Abs((float)Math.Sin(((round * 60 + 0.5) % 1 - 0.5) * 2 * Math.PI / 60) * far), hour = Math.Abs((float)Math.Sin(((round * 12 + 0.5) % 1 - 0.5) * 2 * Math.PI / 12) * far);
            // The sunk face about its feet, the track of the minutes, a long thin blade of ink at each hour.
            if (Math.Abs(far - 3.4f) < 0.05f) tone = 1;
            else if (far is > 3.45f and < 3.56f) tone = 5;
            else if (far < 3.4f && ((int)(far * 9) & 1) == 0) tone--;
            if (Math.Abs(far - 10.2f) < 0.035f || Math.Abs(far - 10.9f) < 0.035f) tone = 1;
            else if (far is > 10.2f and < 10.9f && minute < 0.05f) tone = 1;
            else if (far is > 9.7f and < 11.1f && hour < 0.13f * (far < 10.2f ? (far - 9.7f) * 2 : 1)) tone = 0;
            else if (far is > 4 and < 6.6f && hour < 0.1f * (1 - Math.Abs(far - 5) / 1.7f)) tone = 1;
            // Cracks as fine as a hair, as old enamel has them.
            float a = UltimateArt.Smooth(x / 23f + 10, y / 23f + 10, 763), b = UltimateArt.Smooth(x / 41f + 10, y / 41f + 10, 764);
            if (Math.Abs(a - 0.5f) < 0.006f + 0.004f * b && b > 0.42f) tone = Math.Min(tone, 2);
            // A shadow lies over it, halted in the middle of its swing: a rod from the far wall, and its weight.
            const float ax = -5.5f, ay = 13, bx = 5.2f, by = -5.8f;
            float tx = x / 16f - ax, ty = y / 16f - ay, lx = bx - ax, ly = by - ay, u = Math.Max(0, Math.Min(1, (tx * lx + ty * ly) / (lx * lx + ly * ly)));
            float rod = Far(tx - lx * u, ty - ly * u), bob = Far(x / 16f - bx, y / 16f - by);
            bool shadow = rod < 0.2f || bob < 2.1f && !(bob is > 1.45f and < 1.65f);
            var color = Enamel[tone];
            if (shadow) color = color.Mix(Enamel[0], 0.34f);
            // Past the track its rim, dark steel, and nothing beyond it.
            bool lit = y > x;
            if (far > 11.35f) color = far < 11.47f ? Enamel[5] : far < 11.85f ? Enamel[lit ? 2 : 1] : StillDark;
            return color;
        }

        // What hangs in the air: broken pieces of the floor, a little cog, sparks, dust.
        public const int Halted = 7;

        public static PixelImage Hanging(int kind)
        {
            if (kind == 3) return Wheel(9, ClockStuff.Ice);
            if (kind >= 4)
            {
                int size = kind == 4 ? 7 : kind == 5 ? 5 : 3, m = size / 2;
                var spark = new PixelImage(size, size);
                for (int k = 0; k < size; k++)
                {
                    int off = Math.Abs(k - m);
                    if (kind == 6 && off > 0) { spark[k, m] = spark[m, k] = Ash[3]; continue; }
                    spark[k, m] = spark[m, k] = off == 0 ? Ash[5] : off == 1 ? Ash[4] : Ash[3];
                }
                spark[m, m] = Ash[5];
                return spark;
            }
            int wide = 22 - kind * 5, high = 17 - kind * 4;
            var image = new PixelImage(wide, high);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                {
                    // A slab broken off askew: its top lit, its broken side below.
                    float u = (x + 0.5f - wide / 2f) / (wide / 2f), v = (y + 0.5f - high / 2f) / (high / 2f);
                    float reach = 0.78f + 0.3f * PixelNoise.Value((int)((Math.Atan2(v, u) + 4) * 1.6), kind, 771);
                    if (Math.Abs(u) * 0.75f + Math.Abs(v) * 0.6f + 0.35f * Far(u, v) > reach) continue;
                    bool side = v > 0.22f + 0.2f * u;
                    int tone = side ? (PixelNoise.Hash(x >> 1, y, 772) % 5 == 0 ? 1 : 2) : v < -0.45f ? 5 : PixelNoise.Hash(x >> 1, y >> 1, 773) % 6 == 0 ? 3 : 4;
                    image[x, y] = Ash[tone];
                }
            return image.Outlined(Ash[0]);
        }

        // Under each of them.
        public static PixelImage HangingShade()
        {
            var image = new PixelImage(18, 8);
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 18; x++)
                    if (Far((x - 8.5f) / 9, (y - 3.5f) / 4) < 1) image[x, y] = Enamel[0];
            return image;
        }

        // ---- Its name ----

        public const int StopFrames = 8;
        // How far the pieces of it have flown in each picture, and how much of its colour is gone.
        static readonly float[] Flown = { 0, 0.45f, 0.8f, 1, 1, 0.45f, 0, 0 };

        public static PixelImage StopName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Max(0, Math.Min(StopFrames - 1, frame));
            float flown = Flown[frame], cx = w / 2f, cy = h / 2f;
            const int cell = 11;
            // Which piece a pixel is of: the nearest of points strewn one to a cell.
            (int, int) PieceOf(int x, int y)
            {
                int gx = x / cell, gy = y / cell, least = int.MaxValue;
                var of = (gx, gy);
                for (int j = gy - 1; j <= gy + 1; j++)
                    for (int i = gx - 1; i <= gx + 1; i++)
                    {
                        int px = i * cell + (int)(PixelNoise.Value(i, j, 781) * cell), py = j * cell + (int)(PixelNoise.Value(i, j, 782) * cell), d = (x - px) * (x - px) + (y - py) * (y - py);
                        if (d < least) (least, of) = (d, (i, j));
                    }
                return of;
            }
            for (int pass = 0; pass < 2; pass++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        // First a dark lip under all of it, then the letters.
                        if (pass == 0 ? words.Out(x, y) is 0 or > 2.4f && !words[x, y] : !words[x, y]) continue;
                        int dx = 0, dy = 0;
                        if (flown > 0)
                        {
                            var (i, j) = PieceOf(x, y);
                            float u = (i + 0.5f) * cell - cx, v = (j + 0.5f) * cell - cy, far = 0.35f + 0.65f * PixelNoise.Value(i, j, 783), way = (PixelNoise.Value(i, j, 784) - 0.5f) * 2.4f;
                            // Outward from the middle of it, up and down more than along.
                            float push = Far(u / w, v / h) * 2 + 0.25f, ox = u / w * 2, oy = v / h * 2 + (v < 0 ? -0.2f : 0.2f), l = Math.Max(0.2f, Far(ox, oy));
                            dx = (int)Math.Round((ox / l + way * 0.4f) * 15 * far * push * flown);
                            dy = (int)Math.Round((oy / l + way * 0.5f) * 12 * far * push * flown);
                        }
                        if (pass == 0) { image[x + dx, y + dy] = Ash[0]; continue; }
                        float inside = words.In(x, y), down = words.Down(y);
                        bool lit = inside <= 1.2f && (!words[x, y - 1] || !words[x - 1, y]);
                        Rgba color;
                        if (frame == 6) color = Rgba.White;
                        // Gold as it flies; every bit of that gone as it stands.
                        else if (frame < 3) color = lit ? Brass[5] : down < 0.5f ? Brass[4] : Brass[3];
                        else if (frame < 6) color = lit ? Ash[4] : down < 0.5f ? Ash[3] : Ash[2];
                        else color = lit ? Rgba.White : inside <= 1.8f ? Gold : down < 0.38f ? new Rgba(236, 250, 255) : down < 0.72f ? new Rgba(176, 226, 246) : new Rgba(112, 178, 220);
                        image[x + dx, y + dy] = color;
                    }
            return image;
        }
    }
}

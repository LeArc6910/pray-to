using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The place of the cave warden's core_burst (Docs/BossUltimate.md): the dark hall its core was made in, and the gold
    // that is cut into its own body cut through this whole floor, from under it out to the walls. The light in it runs out
    // with each burst that is coming, and back into its chest when all is over.
    static class WardenCoreArt
    {
        static readonly Rgba Ink = new Rgba(10, 8, 9), Night = new Rgba(21, 18, 22), Slate = new Rgba(30, 27, 31), Ridge = new Rgba(43, 38, 41);
        static readonly Rgba Bronze = new Rgba(92, 62, 26), Brass = new Rgba(142, 98, 38), Gold = new Rgba(246, 190, 74), Pale = new Rgba(255, 232, 156), White = new Rgba(255, 252, 232);
        public static readonly Rgba Deep = new Rgba(10, 8, 10);

        // ---- What is cut into the floor: a quarter of it, the same in each of the four turned about the middle. ----

        // The bands of it that light one after the other, by how far out they are (pixels).
        public const int Bands = 3, Quarter = 192;
        static readonly float[] BandEnds = { 0, 62, 112, 999 };

        static readonly List<(float Ax, float Ay, float Bx, float By)> Lines = new List<(float, float, float, float)>();
        static readonly List<(float X, float Y, float R)> Knots = new List<(float, float, float)>();
        static bool _cut;

        static void Cut()
        {
            if (_cut) return;
            void Way(params float[] p)
            {
                for (int i = 0; i + 3 < p.Length; i += 2) Lines.Add((p[i], p[i + 1], p[i + 2], p[i + 3]));
            }
            // Out from the middle, square to the walls, stepping aside as it goes; every branch ends in a knot.
            Way(24, 6, 46, 6, 60, 20, 98, 20, 112, 34, 192, 34);
            Way(60, 20, 72, 8, 124, 8, 134, 18, 192, 18);
            Way(18, 18, 40, 40, 40, 66, 70, 96, 70, 192);
            Way(40, 40, 72, 40, 90, 58, 128, 58, 144, 74, 192, 74);
            Way(6, 24, 6, 50, 20, 64, 20, 104, 32, 116, 32, 192);
            Way(20, 82, 8, 94, 8, 140, 16, 148, 16, 192);
            Way(70, 78, 86, 78, 110, 102, 110, 150, 122, 162, 122, 192);
            Way(110, 118, 132, 118, 148, 134, 192, 134);
            Way(90, 58, 90, 44, 100, 44);
            Way(54, 80, 54, 104);
            Way(144, 74, 144, 96, 168, 96);
            Way(70, 130, 92, 130);
            Way(48, 118, 48, 148);
            foreach (var (x, y, r) in new[] { (100f, 44f, 3.4f), (54f, 104f, 3.4f), (168f, 96f, 3.4f), (92f, 130f, 3.4f), (48f, 118f, 3.4f), (124f, 8f, 2.6f), (40f, 40f, 4f), (110f, 118f, 3f), (20f, 82f, 2.6f), (60f, 20f, 2.6f) }) Knots.Add((x, y, r));
            _cut = true;
        }

        // How far from the nearest line of it (0 in one), for a point turned into the first quarter.
        static float Off(float x, float y)
        {
            Cut();
            float best = 99;
            foreach (var (ax, ay, bx, by) in Lines)
            {
                float dx = bx - ax, dy = by - ay, t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1), ox = x - ax - t * dx, oy = y - ay - t * dy;
                best = Math.Min(best, ox * ox + oy * oy);
            }
            best = MathF.Sqrt(best) - 1;
            foreach (var (kx, ky, r) in Knots)
            {
                // Square knots, open in the middle.
                float d = Math.Max(MathF.Abs(x - kx), MathF.Abs(y - ky));
                best = Math.Min(best, d < 1.2f ? 0 : MathF.Abs(d - r) - 0.6f);
            }
            float far = MathF.Sqrt(x * x + y * y);
            return Math.Max(0, Math.Min(best, MathF.Abs(far - 23) - 1));
        }

        static (float X, float Y) Turned(float x, float y) => x >= 0 ? y >= 0 ? (x, y) : (-y, x) : y < 0 ? (-x, -y) : (y, -x);

        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize, W = UltimateArt.Whole;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = across * S + i + 0.5f - W / 2f, y = down * S + j + 0.5f - W / 2f, far = MathF.Sqrt(x * x + y * y);
                    var (qx, qy) = Turned(x, y);
                    float off = Off(qx, qy), rough = PixelNoise.Value((int)(x + 999) >> 1, (int)(y + 999) >> 1, 661);
                    // Rings of black stone laid round the middle, each cut in blocks.
                    float ring = far < 23 ? 0 : 1 + MathF.Floor((far - 23) / 31), into = far < 23 ? 9 : (far - 23) % 31;
                    float blocks = 6 + 6 * ring, way = (MathF.Atan2(y, x) / (2 * MathF.PI) + 1 + 0.037f * ring) * blocks, part = way - MathF.Floor(way);
                    float edge = Math.Min(Math.Min(into, 31 - into), Math.Min(part, 1 - part) * 2 * MathF.PI * far / blocks);
                    float kind = PixelNoise.Value((int)way, (int)ring, 662);
                    var color = Night.Mix(Slate, kind);
                    if (rough > 0.84f) color = color.Mix(Ridge, 0.6f);
                    else if (rough < 0.14f) color = color.Mix(Ink, 0.5f);
                    if (far > 23 && edge < 0.9f) color = Ink;
                    else if (far > 23 && edge < 1.9f) color = color.Mix(Ridge, 0.55f);
                    if (off <= 0) color = rough > 0.55f ? Brass : Bronze;
                    else if (off < 1.2f) color = Ink;
                    image[i, j] = color;
                }
            return image;
        }

        // The light in one band of that, for the quarter right of and over the middle (its corner is the middle).
        public static PixelImage Veins(int band)
        {
            var image = new PixelImage(Quarter, Quarter);
            for (int j = 0; j < Quarter; j++)
                for (int i = 0; i < Quarter; i++)
                {
                    float x = i + 0.5f, y = Quarter - 1 - j + 0.5f, far = MathF.Sqrt(x * x + y * y), soft = 7 * (PixelNoise.Value(i, j, 663) - 0.5f);
                    if (far + soft < BandEnds[band] || far + soft >= BandEnds[band + 1]) continue;
                    // The floor is drawn with y down: this quarter is its turned one.
                    var (qx, qy) = Turned(x, -y);
                    float off = Off(qx, qy);
                    if (off <= 0) image[i, j] = PixelNoise.Value(i >> 1, j >> 1, 664) > 0.6f ? White : Pale;
                    else if (off < 1.5f) image[i, j] = Gold.WithAlpha(200);
                    else if (off < 3.2f) image[i, j] = Gold.WithAlpha(80);
                    else if (off < 5.5f && (i + j) % 2 == 0) image[i, j] = Gold.WithAlpha(46);
                }
            return image;
        }

        // ---- The walls: panels of the same stone, the gold running up them. ----

        public const int PanelWide = 64, PanelHigh = 72, Panels = 3;

        public static PixelImage Panel(int variant, bool lit)
        {
            var image = new PixelImage(PanelWide, PanelHigh);
            for (int y = 0; y < PanelHigh; y++)
                for (int x = 0; x < PanelWide; x++)
                {
                    float dx = MathF.Abs(x + 0.5f - PanelWide / 2f), up = PanelHigh - 1 - y;
                    bool pier = dx > 24;
                    float rough = PixelNoise.Value(x >> 1, (y >> 1) + variant * 60, 671);
                    var color = pier ? Slate.Mix(Ridge, rough) : Night.Mix(Slate, rough);
                    if (up % 18 == 0 || MathF.Abs(dx - 24) < 0.8f) color = Ink;
                    else if (up % 18 == 17 || dx is > 24.8f and < 26.4f) color = color.Mix(Ridge, 0.7f);
                    float stem = variant switch
                    {
                        0 => Math.Min(MathF.Abs(dx - (up < 24 ? 2 : up < 38 ? 2 + (up - 24) : 16)), dx < 6 && up > 40 ? MathF.Abs(MathF.Abs(up - 50) + dx - 6) : 99),
                        1 => Math.Min(MathF.Abs(dx - (up < 14 ? 14 : up < 26 ? 14 - (up - 14) : 2)), up > 44 ? MathF.Abs(MathF.Max(dx, MathF.Abs(up - 52)) - 7) : 99),
                        _ => Math.Min(MathF.Abs(dx - 8), dx < 8 ? Math.Min(MathF.Abs(up - 30), MathF.Abs(up - 52)) : 99),
                    };
                    if (!pier && stem < 1) color = lit ? Pale : Bronze;
                    else if (!pier && stem < 2.4f) color = lit ? color.Mix(Gold, 0.55f) : Ink;
                    float dark = 0.15f + 0.65f * up / PanelHigh;
                    image[x, y] = lit && !pier && stem < 2.4f ? color.WithAlpha((int)(255 * (1 - 0.7f * up / PanelHigh))) : lit ? default : color.Mix(Deep, dark);
                }
            return image;
        }

        // ---- A crack of it, from the core straight out (white-gold; half open as it is told of). ----

        public const int CrackHigh = 40;

        public static PixelImage Crack(int length, bool open)
        {
            var image = new PixelImage(length, CrackHigh);
            const float mid = CrackHigh / 2f;
            for (int x = 0; x < length; x++)
            {
                float a = 11 * (PixelNoise.Value(x / 13, 1, 681) - 0.5f), b = 11 * (PixelNoise.Value(x / 13 + 1, 1, 681) - 0.5f), t = x % 13 / 13f, line = mid + a + (b - a) * t;
                float half = (open ? 3.4f : 0.8f) * Math.Clamp((length - x) / 20f, 0.3f, 1) * (0.7f + 0.6f * PixelNoise.Value(x >> 1, 2, 681));
                for (int y = 0; y < CrackHigh; y++)
                {
                    float off = MathF.Abs(y + 0.5f - line) - half;
                    if (off <= 0) image[x, y] = open ? White : Gold;
                    else if (off < 1.6f) image[x, y] = open ? Gold : Ink;
                    else if (off < 4 && open) image[x, y] = Gold.WithAlpha(90);
                }
                // Side cracks off it by turns.
                if (x % 22 != 9) continue;
                int side = (x / 22 & 1) == 0 ? 1 : -1;
                for (int k = 0; k < (open ? 13 : 7); k++)
                    if (x + k < length) image.Fill(x + k, (int)(line + side * (half + k * 0.9f)), 1, open && k < 8 ? 2 : 1, open ? k < 7 ? Pale : Gold : Bronze);
            }
            return image;
        }

        // ---- The gold in the cracks of the pillar that can be broken, over its standing picture (its foot at the
        // picture's own; how much of it is broken, 0 to 3, bright by turns). ----

        public const int KeyWide = 28, KeyHigh = 92, KeyStages = 4;

        public static PixelImage Key(int stage, bool bright)
        {
            var image = new PixelImage(KeyWide, KeyHigh);
            const float mid = KeyWide / 2f;
            int ways = 2 + stage;
            for (int k = 0; k < ways; k++)
            {
                float x = mid - 9 + 18 * PixelNoise.Value(k, 1, 691), y = KeyHigh - 8 - 7 * k;
                for (int step = 0; step < 46 + 9 * stage && y > 7; step++)
                {
                    x = Math.Clamp(x + (PixelNoise.Value(step / 4, k, 692) > 0.5f ? 1 : -1) * 0.7f, mid - 11, mid + 10);
                    y -= PixelNoise.Value(step, k, 693) > 0.35f ? 1 : 0;
                    for (int ox = -2; ox <= 2 + (stage > 1 ? 1 : 0); ox++)
                    {
                        int px = (int)x + ox, py = (int)y;
                        if (px < 1 || px >= KeyWide - 1) continue;
                        bool heart = ox >= 0 && ox <= (stage > 1 ? 1 : 0);
                        if (heart) image[px, py] = bright ? White : Pale;
                        else if (image[px, py].A < 200) image[px, py] = Gold.WithAlpha(bright ? 190 : 110);
                    }
                }
            }
            return image;
        }

        // ---- Its name ----

        public const int NameFrames = 7;
        static readonly int[] Apart = { 0, 9, 24, 24, 11, 0, 0 };

        // The word of dark bronze is torn open down its middle, gold pours out from behind it, and it shuts again, gold in
        // every letter.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, NameFrames - 1);
            int apart = Apart[frame];
            bool shut = frame >= 5, flash = frame == 5;
            // Where it tears, by the height.
            float Tear(int y) => w / 2f + 7 * (PixelNoise.Value(y / 7, 1, 701) - 0.5f) + (y % 7) * 0.5f * (PixelNoise.Value(y / 7, 2, 701) > 0.5f ? 1 : -1);
            // The light behind: a narrow stream down the tear, spread out over the word's height, whole beams of it.
            if (apart > 0 || flash)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = MathF.Abs(x - Tear(y)), dy = MathF.Abs(y - h / 2f) / (h / 2f), reach = flash ? w * 0.34f * (1 - dy) : apart * (1.15f - dy * dy);
                        if (dx < reach * 0.55f) image[x, y] = White;
                        else if (dx < reach) image[x, y] = Pale;
                        else if (!flash && dx < reach * 2.1f && ((int)(y + dx * 0.4f) % 9 < 3)) image[x, y] = Gold.WithAlpha(190);
                    }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Which half this comes from; each goes its own way.
                    bool leftHalf = x + apart < Tear(y), rightHalf = x - apart >= Tear(y);
                    if (!leftHalf && !rightHalf) continue;
                    int sx = leftHalf ? x + apart : x - apart;
                    float near = words.Out(sx, y);
                    if (near > 9) continue;
                    float seam = MathF.Abs(sx - Tear(y));
                    if (words[sx, y])
                    {
                        float inside = words.In(sx, y), at = words.Down(y);
                        Rgba color;
                        if (shut) color = flash ? Rgba.White : inside <= 1.2f ? (!words[sx, y - 1] || !words[sx - 1, y] ? White : Brass) : at < 0.4f ? Pale : at < 0.75f ? Gold : new Rgba(226, 152, 48);
                        else
                        {
                            color = inside <= 1.2f ? (!words[sx, y - 1] || !words[sx - 1, y] ? Gold : Bronze) : at < 0.5f ? Brass : Bronze;
                            // Lit from the tear outward.
                            if (seam < 10 + 2 * apart) color = color.Mix(Pale, 0.75f * (1 - seam / (10 + 2 * apart)));
                        }
                        if (seam < 1.4f && apart > 0) color = White;
                        else if (frame == 6 && seam < 0.8f) color = White;
                        image[x, y] = color;
                    }
                    else if (near < 2.2f) image[x, y] = Ink;
                    else
                    {
                        // Black stone about it, broken off a little way out, thin gold cut round.
                        float rim = 8 + 1.6f * (PixelNoise.Value(sx / 5, y / 5, 702) - 0.5f);
                        if (near < rim) image[x, y] = near > rim - 1.3f ? (shut ? Gold : Bronze) : Night.WithAlpha(238);
                    }
                }
            // Sparks of it flung out sideways as it shuts.
            if (frame >= 5)
                for (int k = 0; k < 24; k++)
                {
                    float side = (k & 1) == 0 ? -1 : 1, far = 12 + (frame - 4) * 22 * (0.4f + PixelNoise.Value(k, 1, 703));
                    int x = (int)(w / 2f + side * far * 1.4f), y = (int)(h * PixelNoise.Value(k, 2, 703));
                    if (words.Out(x, y) > 3) image.Fill(x, y, k % 3 == 0 ? 3 : 2, 1, k % 4 == 0 ? White : Gold);
                }
            return image;
        }
    }
}

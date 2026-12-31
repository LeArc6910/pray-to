using System;

namespace Game.Client
{
    // The places of the red dragon's two finishers (Docs/BossUltimate.md). The star rain's: a plain of black glass, burnt
    // smooth, in which the star that is coming down is seen. The red nova's: what is left of a star that has burst, its
    // torn shells of light one inside the other. Both stay dark, for the marks laid on them are as wide as the arena.
    static class DragonSkyArt
    {
        const int S = UltimateArt.ChunkSize;
        public const int Chunks = 5;
        const float Mid = Chunks * S / 2f;

        public static readonly Rgba GlassDeep = Rgba.Hex("#0A060C"), ShellDeep = Rgba.Hex("#08040A");
        static readonly Rgba[] Glass = { Rgba.Hex("#110A12"), Rgba.Hex("#160D17"), Rgba.Hex("#1B101B"), Rgba.Hex("#221420"), Rgba.Hex("#2C1A28") };
        static readonly Rgba GlassSeam = Rgba.Hex("#080409"), GlassLip = Rgba.Hex("#4A2A36"), Burn = Rgba.Hex("#3A1512"), BurnHot = Rgba.Hex("#7A2A14");
        internal static readonly Rgba[] Fire = { Rgba.Hex("#3A0C10"), Rgba.Hex("#7A1A12"), Rgba.Hex("#C23A12"), Rgba.Hex("#F0701C"), Rgba.Hex("#FFB040"), Rgba.Hex("#FFE28C"), Rgba.Hex("#FFFBE6") };
        static readonly Rgba[] Shell = { Rgba.Hex("#0C060D"), Rgba.Hex("#170A12"), Rgba.Hex("#280E16"), Rgba.Hex("#43141A"), Rgba.Hex("#6A2020") };
        static readonly Rgba Ash = Rgba.Hex("#2C3A44"), AshPale = Rgba.Hex("#4C6468");

        // The way everything of the rain falls: down, and a little to the left (picture pixels).
        public const float FallX = -0.42f, FallY = 0.908f;

        // ---- 별비: 검은 유리 벌판 ----

        // Great slabs of it, each tilted its own way and so each its own dark; the seams between them thin and lit on one
        // side; and long burns across them the way the stars came.
        public static PixelImage GlassFloor(int across, int down)
        {
            const int cell = 46;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int px = across * S + i, py = down * S + j;
                    float x = px + 0.5f - Mid, y = py + 0.5f - Mid;
                    int gx = (int)MathF.Floor(x / cell), gy = (int)MathF.Floor(y / cell);
                    float first = 1e9f, second = 1e9f, fx = 0, fy = 0, sx = 0, sy = 0;
                    int who = 0;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int cx = gx + ox, cy = gy + oy;
                            float ax = (cx + 0.12f + 0.76f * PixelNoise.Value(cx, cy, 701)) * cell, ay = (cy + 0.12f + 0.76f * PixelNoise.Value(cx, cy, 702)) * cell;
                            float d = (ax - x) * (ax - x) + (ay - y) * (ay - y);
                            if (d < first) { (second, sx, sy) = (first, fx, fy); (first, fx, fy, who) = (d, ax, ay, cx * 71 + cy * 131); }
                            else if (d < second) (second, sx, sy) = (d, ax, ay);
                        }
                    float gap = (second - first) / (2 * MathF.Max(1, MathF.Sqrt((sx - fx) * (sx - fx) + (sy - fy) * (sy - fy))));
                    // The tilt: a slow run of light over each slab, in steps.
                    float tilt = PixelNoise.Value(who, 3, 703) * 6.28f, lit = 0.5f + ((x - fx) * MathF.Cos(tilt) + (y - fy) * MathF.Sin(tilt)) / (cell * 1.5f) + 0.5f * (PixelNoise.Value(who, 5, 704) - 0.5f);
                    lit += ((px + py) % 2 == 0 ? 0.04f : -0.04f);
                    var pixel = Glass[Math.Clamp((int)(lit * 4), 0, 3)];
                    // Sheen: narrow bands straight across a slab, as glass has.
                    float band = (x * 0.9f + y * 0.42f + who * 17) % 61;
                    if (band < 0) band += 61;
                    if (band < 2.2f && lit > 0.35f) pixel = Glass[4];
                    if (gap < 0.8f) pixel = GlassSeam;
                    else if (gap < 1.8f && sy > fy) pixel = GlassLip;
                    // The burns.
                    float off = x * FallY - y * FallX, along = x * FallX + y * FallY;
                    int lane = (int)MathF.Floor(off / 58);
                    float centre = (lane + 0.25f + 0.5f * PixelNoise.Value(lane, 1, 705)) * 58, from = -330 + 420 * PixelNoise.Value(lane, 2, 706), length = 120 + 190 * PixelNoise.Value(lane, 3, 707);
                    float part = (along - from) / length;
                    if (part > 0 && part < 1)
                    {
                        float half = 3.6f * part * part + 0.6f, away = MathF.Abs(off - centre) + 1.2f * (UltimateArt.Smooth(along / 7, lane, 708) - 0.5f);
                        if (away < half * 0.35f && part > 0.6f) pixel = BurnHot;
                        else if (away < half) pixel = Burn;
                        else if (away < half + 1.6f && gap >= 0.8f) pixel = Glass[0];
                    }
                    image[i, j] = pixel;
                }
            return image;
        }

        // A falling star as the glass shows it: its head low, the tail up and to the right behind it. Pale and thin.
        public const int StreakWide = 44, StreakTall = 90;

        public static PixelImage Streak(bool near)
        {
            var image = new PixelImage(StreakWide, StreakTall);
            float hx = 6, hy = StreakTall - 7, long_ = near ? 84 : 58;
            for (int y = 0; y < StreakTall; y++)
                for (int x = 0; x < StreakWide; x++)
                {
                    float dx = x + 0.5f - hx, dy = y + 0.5f - hy, back = -(dx * FallX + dy * FallY), off = MathF.Abs(dx * FallY - dy * FallX);
                    float head = MathF.Sqrt(dx * dx + dy * dy);
                    if (head < (near ? 2.2f : 1.4f)) { image[x, y] = Fire[near ? 5 : 4].WithAlpha(210); continue; }
                    if (back < 0 || back > long_) continue;
                    float left = 1 - back / long_, half = (near ? 1.9f : 1.2f) * left;
                    if (off > half) continue;
                    image[x, y] = (left > 0.7f ? Fire[4] : left > 0.4f ? Fire[3] : Fire[2]).WithAlpha((int)(40 + 130 * left));
                }
            return image;
        }

        // The great one, seen in the glass from under it: a core, its fire torn upward, rings of heat in steps.
        public const int StarSize = 176, StarFrames = 3;

        public static PixelImage Coming(int frame)
        {
            var image = new PixelImage(StarSize, StarSize);
            float m = StarSize / 2f;
            for (int y = 0; y < StarSize; y++)
                for (int x = 0; x < StarSize; x++)
                {
                    float dx = x + 0.5f - m, dy = y + 0.5f - m, far = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Atan2(dy, dx);
                    float lick = UltimateArt.Smooth(way * 4.6f + 30, far / 13 + frame * 1.4f, 711 + frame) - 0.5f;
                    float edge = 58 + 24 * lick + 10 * MathF.Max(0, -dy / MathF.Max(1, far));
                    float deep = 1 - far / edge;
                    if (deep <= 0) continue;
                    deep += ((x ^ y) & 1) == 0 ? 0.025f : -0.025f;
                    // Its rock, dark in the middle of its own light, split with it.
                    float crack = MathF.Abs(UltimateArt.Smooth(dx / 9 + 40, dy / 9 + 40, 715) - 0.5f);
                    if (far < 21 + 5 * (UltimateArt.Smooth(way * 2 + 9, 1, 716) - 0.5f)) image[x, y] = crack < 0.05f ? Fire[4] : crack < 0.1f ? Fire[2] : dy < -6 ? Fire[1] : Fire[0];
                    else image[x, y] = deep > 0.52f ? Fire[4].WithAlpha(235) : deep > 0.36f ? Fire[3].WithAlpha(215) : deep > 0.18f ? Fire[2].WithAlpha(185) : Fire[1].WithAlpha(140);
                }
            return image;
        }

        // The glass broken by it: from the middle out, long cracks with light in them, and rings of short ones between.
        public const int BrokenSize = 480;

        public static PixelImage Broken()
        {
            var image = new PixelImage(BrokenSize, BrokenSize);
            float m = BrokenSize / 2f;
            const int spokes = 17;
            for (int k = 0; k < spokes; k++)
            {
                double way = (k + 0.7 * PixelNoise.Value(k, 1, 721)) * Math.PI * 2 / spokes;
                float to = m * (0.62f + 0.36f * PixelNoise.Value(k, 2, 722));
                Split(image, m, way, 6, to, k, true);
                for (int r = 0; r < 4; r++)
                {
                    float at = 34 + r * 47 + 22 * PixelNoise.Value(k, r, 723);
                    if (at > to - 12) continue;
                    double next = (k + 1 + 0.7 * PixelNoise.Value((k + 1) % spokes, 1, 721)) * Math.PI * 2 / spokes;
                    float bend = 14 * (PixelNoise.Value(k, r, 724) - 0.5f);
                    for (float u = 0; u <= 1; u += 0.6f / at)
                    {
                        double a = way + (next - way) * u;
                        float far = at + bend * u;
                        Dot(image, (int)(m + Math.Cos(a) * far), (int)(m + Math.Sin(a) * far), r < 2 ? Fire[3].WithAlpha(220) : Fire[2].WithAlpha(170), false);
                    }
                }
            }
            return image;
        }

        static void Split(PixelImage image, float m, double way, float from, float to, int salt, bool bold)
        {
            for (float d = from; d < to; d += 0.5f)
            {
                double bend = way + 0.13 * (UltimateArt.Smooth(d / 17, salt, 725) - 0.5f);
                float left = 1 - (d - from) / (to - from);
                Dot(image, (int)(m + Math.Cos(bend) * d), (int)(m + Math.Sin(bend) * d), left > 0.7f ? Fire[6] : left > 0.45f ? Fire[5] : left > 0.2f ? Fire[4] : Fire[3], bold && left > 0.45f);
            }
        }

        static void Dot(PixelImage image, int x, int y, Rgba color, bool bold)
        {
            for (int oy = 0; oy <= (bold ? 1 : 0); oy++)
                for (int ox = 0; ox <= (bold ? 1 : 0); ox++)
                    if (image.Inside(x + ox, y + oy)) image[x + ox, y + oy] = color;
        }

        // What one of its stars leaves in the glass: a bowl with its near wall in the dark and its far one lit, a lip of
        // splinters turned up round it, and in its bottom what is left of the star. Lit: the fire has come up in it.
        public const int PitSize = 104;

        public static PixelImage Pit(bool lit)
        {
            var image = new PixelImage(PitSize, PitSize);
            float m = PitSize / 2f;
            const float bowl = 37;
            for (int y = 0; y < PitSize; y++)
                for (int x = 0; x < PitSize; x++)
                {
                    float dx = x + 0.5f - m, dy = y + 0.5f - m, far = MathF.Sqrt(dx * dx + dy * dy);
                    double way = Math.Atan2(dy, dx);
                    int tooth = (int)Math.Floor((way + Math.PI) / (Math.PI * 2) * 26);
                    float rim = bowl + 2.4f * (PixelNoise.Value(tooth, 1, 741) - 0.5f), lip = rim + 3 + 9 * PixelNoise.Value(tooth, 2, 742);
                    if (far > lip) continue;
                    float slope = dy / MathF.Max(1, far);
                    Rgba pixel;
                    if (far > rim) pixel = far > lip - 1.4f ? GlassSeam : slope > 0.25f ? GlassLip : slope < -0.35f ? Burn : BurnHot;
                    else if (far > rim - 1.6f) pixel = Fire[lit ? 5 : 3];
                    else
                    {
                        // Steps down to its floor, the far wall catching what light there is.
                        int step = (int)(far / rim * 5);
                        pixel = lit ? Fire[Math.Clamp(4 - step, 0, 4)] : step >= 3 ? slope < -0.2f ? Burn : slope > 0.3f ? Glass[4] : Glass[2] : step == 2 ? Glass[0] : GlassSeam;
                        if (!lit && far < 9 + 3 * PixelNoise.Value(x / 3, y / 3, 743)) pixel = far < 5 ? Fire[3] : Fire[1];
                        if (!lit && step >= 2 && PixelNoise.Value(x / 2, y / 2, 744) > 0.9f) pixel = BurnHot;
                    }
                    image[x, y] = pixel;
                }
            return image;
        }

        // ---- 초신성: 터진 별의 껍질 ----

        // Torn shells one round another, each a thread of light with its cloud on the inside, broken where the next comes
        // through; cold ash between them. All of it dim: the light comes with the bursts.
        public static PixelImage ShellFloor(int across, int down)
        {
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j += 2)
                for (int i = 0; i < S; i += 2)
                {
                    int px = across * S + i, py = down * S + j;
                    float x = px + 1 - Mid, y = py + 1 - Mid, far = MathF.Sqrt(x * x + y * y), way = MathF.Atan2(y, x), dither = PixelNoise.Value(px / 2, py / 2, 731) - 0.5f;
                    float cx = x / MathF.Max(1, far), cy = y / MathF.Max(1, far);
                    // Bulged where it met less on its way out.
                    float bulge = 26 * (UltimateArt.Smooth(cx * 2.2f + 9, cy * 2.2f + 9, 732) - 0.5f) + 16 * (UltimateArt.Smooth(cx * 6 + 19, cy * 6 + 19, 733) - 0.5f) + 7 * (UltimateArt.Smooth(x / 13, y / 13, 734) - 0.5f);
                    float shell = (far + bulge) / 62, within = shell - MathF.Floor(shell);
                    int which = (int)MathF.Floor(shell);
                    float whole = UltimateArt.Smooth(cx * 3 + which * 5 + 40, cy * 3 + which * 3 + 40, 735);
                    float cloud = within * within * (0.35f + 0.8f * whole) + 0.1f * dither;
                    var pixel = Shell[cloud > 0.78f ? 3 : cloud > 0.46f ? 2 : cloud > 0.2f ? 1 : 0];
                    if (which > 0 && within > 0.93f && whole > 0.34f) pixel = whole > 0.62f ? Shell[4].Mix(Fire[2], 0.35f) : Shell[4];
                    else if (within < 0.3f && UltimateArt.Smooth(x / 24, y / 24, 736) + 0.1f * dither > 0.72f) pixel = Ash.Mix(Shell[0], 0.45f);
                    float star = PixelNoise.Value(px, py, 737);
                    for (int v = 0; v < 2; v++)
                        for (int u = 0; u < 2; u++) image[i + u, j + v] = pixel;
                    if (star < 0.004f) image[i + (star < 0.002f ? 1 : 0), j] = star < 0.0012f ? Fire[5] : AshPale;
                }
            return image;
        }

        // One shell on its way out, or being drawn in: a thread of light, torn, with its cloud behind it. A quarter, its
        // corner (left bottom) the middle.
        public const int WaveSize = 160;
        // Where the clean edge of one drawn in lies.
        public const float WaveHollow = 106;

        public static PixelImage Wave(bool hot, bool inwards = false)
        {
            var image = new PixelImage(WaveSize, WaveSize);
            for (int y = 0; y < WaveSize; y++)
                for (int x = 0; x < WaveSize; x++)
                {
                    float dx = x + 0.5f, dy = WaveSize - y - 0.5f, far = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Atan2(dy, dx) / (MathF.PI / 2);
                    // The same at both ends, so that four of them join.
                    float t = way * 8, wrap = MathF.Min(way, 1 - way), rag = 9 * (UltimateArt.Smooth(t, 2, 741) - 0.5f) * Math.Clamp(wrap * 8, 0, 1);
                    float at = inwards ? far - WaveHollow - rag * 0.3f : 146 + rag - far;
                    if (at < 0 || at > 40) continue;
                    float torn = UltimateArt.Smooth(way * 22, far / 9, 742);
                    if (at < 2.2f) image[x, y] = hot ? Fire[6] : Fire[inwards ? 5 : 4];
                    else if (at < 5) image[x, y] = (hot ? Fire[4] : Fire[2]).WithAlpha(230);
                    else if (torn > 0.3f + at / 58)
                    {
                        if (((x + y) & 1) == 0 || at < 14) image[x, y] = (at < 14 ? hot ? Fire[3] : Fire[2] : at < 26 ? Fire[2] : Fire[1]).WithAlpha(at < 14 ? 190 : 140);
                    }
                }
            return image;
        }

        // The heart of it, what is left: small, white, and beating.
        public const int HeartSize = 72;

        public static PixelImage Heart(int step)
        {
            var image = new PixelImage(HeartSize, HeartSize);
            float m = HeartSize / 2f, big = 9 + 5 * step;
            for (int y = 0; y < HeartSize; y++)
                for (int x = 0; x < HeartSize; x++)
                {
                    float dx = x + 0.5f - m, dy = y + 0.5f - m, far = MathF.Sqrt(dx * dx + dy * dy), cross = MathF.Min(MathF.Abs(dx), MathF.Abs(dy)), reach = MathF.Max(MathF.Abs(dx), MathF.Abs(dy));
                    if (far < big * 0.5f) image[x, y] = Fire[6];
                    else if (far < big * 0.75f) image[x, y] = Fire[5];
                    else if (far < big) image[x, y] = Fire[4].WithAlpha(230);
                    else if (cross < 1.2f * (1 - reach / (big * 2.2f))) image[x, y] = Fire[5].WithAlpha(220);
                    else if (far < big * 1.45f && ((x + y) & 1) == 0) image[x, y] = Fire[3].WithAlpha(190);
                }
            return image;
        }

        // ---- 이름 ----

        // 떨어지는 별비: a shower goes by the way it falls, and where each has gone by, what it passed over in the letters
        // stays alight; the last of the tails still hang from their right shoulders.
        public const int RainNameFrames = 7;

        public static PixelImage RainName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float gone = new[] { 0.1f, 0.3f, 0.5f, 0.7f, 0.92f, 1.3f, 1.3f }[frame];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float off = x * FallY - y * FallX, along = x * FallX + y * FallY;
                    int lane = (int)MathF.Floor(off / 9);
                    // Each lane has its own star; they come from the left end to the right.
                    float late = 0.62f * lane * 9 / (w * FallY + h * -FallX) + 0.2f * PixelNoise.Value(lane, 1, 751);
                    float run = (gone - late) / 0.3f, top = -FallX * -lane * 9, head = top + run * (h * 1.12f + 14) - 8;
                    float behind = head - (along - top), mid = MathF.Abs(off - (lane + 0.5f) * 9);
                    if (words[x, y])
                    {
                        if (behind < 0) continue;
                        float down = words.Down(y), rim = words.In(x, y);
                        var body = behind < 26 && gone < 1.2f ? Fire[6] : down < 0.3f ? Fire[6] : down < 0.52f ? Fire[5] : down < 0.76f ? Fire[4] : Fire[3];
                        if (rim <= 1.2f && gone >= 1.2f) body = down < 0.5f ? Fire[6] : Fire[4];
                        image[x, y] = body;
                        continue;
                    }
                    float away = words.Out(x, y);
                    if (behind >= 0 && away < 2.4f) { image[x, y] = GlassDeep; continue; }
                    if (behind >= 0 && behind < 64 && gone < 1.2f)
                    {
                        float left = 1 - behind / 64, half = 3.1f * left;
                        if (mid < half) { image[x, y] = behind < 7 ? Fire[6] : left > 0.66f ? Fire[4].WithAlpha(230) : left > 0.33f ? Fire[3].WithAlpha(190) : Fire[2].WithAlpha(140); continue; }
                    }
                    if (behind >= 0 && away < 5.4f) { image[x, y] = Fire[0].WithAlpha(235); continue; }
                    // Whole: thin tails off the letters, up the way they came.
                    if (gone < 1.2f || lane % 2 == 0 || mid > 0.9f) continue;
                    for (int d = 6; d < 26; d++)
                        if (words[(int)(x + FallX * d), (int)(y + FallY * d)]) { image[x, y] = (d < 13 ? Fire[3] : Fire[2]).WithAlpha(220 - d * 6); break; }
                }
            return image;
        }

        // 붉은 초신성: everything drawn to one point, the point bursts, and what flies out of it stops as the letters.
        public const int NovaNameFrames = 7;

        public static PixelImage NovaName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float cx = w / 2f, cy = (words.Top + words.Bottom) / 2f, size = new[] { 0.05f, 0.025f, 0.3f, 0.62f, 0.9f, 1, 1 }[frame];
            float ring = new[] { 0.5f, 0.2f, 0.26f, 0.52f, 0.84f, 1.2f, 2 }[frame] * w * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, far = MathF.Sqrt(dx * dx + dy * dy * 2.2f), way = MathF.Atan2(dy, dx);
                    if (frame < 2)
                    {
                        // Drawn in: spokes that shorten towards the point.
                        float spoke = PixelNoise.Value((int)MathF.Floor(way * 14), 1, 761);
                        if (far < (frame == 0 ? 5 : 9)) image[x, y] = Fire[6];
                        else if (far < (frame == 0 ? 8 : 14)) image[x, y] = Fire[4];
                        else if (spoke > 0.6f && far < ring * (0.5f + spoke * 0.6f) && far > ring * (frame == 0 ? 0.35f : 0.2f)) image[x, y] = spoke > 0.8f ? Fire[4].WithAlpha(230) : Fire[2].WithAlpha(210);
                        continue;
                    }
                    // The letters as they come out of it: the same letters, smaller, and longer the way they fly.
                    int sx = (int)(cx + dx / size), sy = (int)(cy + dy / size);
                    float away = words.Out(sx, sy) * size;
                    if (words[sx, sy])
                    {
                        float rim = words.In(sx, sy), warm = MathF.Abs(sx + 0.5f - cx) / (w * 0.5f) + 0.22f * (UltimateArt.Smooth(sx / 7f, sy / 7f, 762) - 0.5f);
                        image[x, y] = size < 1 ? warm < 0.8f ? Fire[6] : Fire[5] : rim <= 1.3f ? Fire[6] : warm < 0.26f ? Fire[6] : warm < 0.5f ? Fire[5] : warm < 0.78f ? Fire[4] : Fire[3];
                        continue;
                    }
                    if (away < 2.4f) { image[x, y] = ShellDeep; continue; }
                    float at = ring - far + 9 * (UltimateArt.Smooth(way * 5 + 30, 3, 763) - 0.5f);
                    if (frame < 6 && at > 0 && at < 3) { image[x, y] = Fire[6]; continue; }
                    if (frame < 6 && at > 0 && at < 9) { image[x, y] = Fire[3].WithAlpha(225); continue; }
                    if (away < 5.4f) { image[x, y] = Fire[1].WithAlpha(235); continue; }
                    // Streaks out from behind them, and they stay, shorter.
                    float ray = PixelNoise.Value((int)MathF.Floor(way * 22), 2, 764), out_ = far / (w * 0.5f);
                    if (ray > 0.7f && out_ < size * (0.7f + 0.45f * ray) && out_ > 0.16f && at > 0) image[x, y] = (ray > 0.86f ? Fire[3] : Fire[2]).WithAlpha(frame < 5 ? 200 : 130);
                }
            return image;
        }
    }
}

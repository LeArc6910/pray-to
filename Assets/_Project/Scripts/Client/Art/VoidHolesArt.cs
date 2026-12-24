using System;

namespace Game.Client
{
    // The altar upside down (검은 구멍, Docs/BossUltimate.md 5): from the air under it one looks up a square shaft whose
    // four walls run together at the altar's floor, far off and stuck to the sky, small and pale. Round about hang the
    // altar's own steps, pillars and candles, the flames burning downward. And that floor again folded in four, a quarter
    // of which is all that need be drawn, for it to be unfolded over everything at the end.
    static class VoidHolesArt
    {
        public static readonly Rgba Night = new Rgba(8, 9, 24);
        static readonly Rgba Deep = new Rgba(9, 9, 24), Wall = new Rgba(38, 42, 78), Far = new Rgba(120, 124, 180), Pale = new Rgba(196, 198, 238), Ink = new Rgba(7, 6, 18);
        static readonly Rgba Stone = new Rgba(66, 68, 108), StoneLit = new Rgba(122, 126, 176), StoneLow = new Rgba(36, 36, 66);
        static readonly Rgba Violet = new Rgba(180, 120, 255), VioletDeep = new Rgba(98, 50, 176), Lavender = new Rgba(226, 214, 255), Ice = new Rgba(170, 214, 255);

        // How large the altar's floor is up there (pixels from its middle), and how much larger each course of the walls is
        // than the one beyond it.
        const float Top = 25, Course = 1.34f;

        public static PixelImage Floor(int cx, int cy)
        {
            const int Size = UltimateArt.ChunkSize, Half = UltimateArt.Whole / 2;
            var image = new PixelImage(Size, Size);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) image[x, y] = Shaft(cx * Size - Half + x, cy * Size - Half + y);
            return image;
        }

        static Rgba Shaft(int px, int py)
        {
            float x = px + 0.5f, y = py + 0.5f, d = MathF.Max(MathF.Abs(x), MathF.Abs(y));
            if (d < Top)
            {
                // The floor in the sky: its seal, its edge, and four black squares where the doors were.
                if (d > Top - 1.5f) return Pale;
                if (d is > 17 and < 18.5f || d is > 8 and < 9.5f) return Far.Mix(Pale, 0.6f);
                if (MathF.Abs(MathF.Abs(x) - 13) < 2 && MathF.Abs(MathF.Abs(y) - 13) < 2) return Ink;
                return Far.Scale(0.72f + 0.1f * (((px >> 2) + (py >> 2)) & 1));
            }
            // Which wall, how far along it, and how many courses down.
            bool level = MathF.Abs(y) >= MathF.Abs(x);
            float side = (level ? x : y) / d, down = MathF.Log(d / Top) / MathF.Log(Course);
            int course = (int)down;
            float light = level ? y < 0 ? 0.62f : 1 : x < 0 ? 0.86f : 0.74f;
            // Bright by the floor up there and dark by whoever looks.
            float near = Math.Clamp(down / 7f, 0, 1);
            var c = Wall.Mix(Far, 0.34f * (1 - near) * (1 - near)).Mix(Deep, 0.55f * near).Scale(light);
            float along = (side + 1) * 4 + (course & 1) * 0.5f, joint = MathF.Abs(along - MathF.Round(along)) * d / 4;
            float ring = (down - course) * d * MathF.Log(Course);
            // Pillars down each wall, by the corners and either side of the middle.
            float post = MathF.Min(MathF.Abs(MathF.Abs(side) - 0.86f), MathF.Abs(MathF.Abs(side) - 0.36f));
            if (post < 0.055f) c = c.Mix(StoneLit, 0.3f * (1 - near * 0.5f)).Scale(side > 0 ? 0.92f : 1.06f);
            else if (post < 0.055f + 1.4f / d) c = c.Mix(Ink, 0.7f);
            else if (ring < 1.1f || joint < 0.7f) c = c.Mix(Ink, 0.55f);
            else if (ring < 2.4f) c = c.Mix(StoneLit, 0.2f * light);
            else if (PixelNoise.Value(course * 31 + (int)along, level ? y < 0 ? 1 : 2 : x < 0 ? 3 : 4, 352) > 0.86f) c = c.Mix(VioletDeep, 0.28f);
            // The corners it all runs together along.
            if (MathF.Abs(MathF.Abs(x) - MathF.Abs(y)) < 1) c = c.Mix(Far, 0.35f * (1 - near * 0.6f));
            if (d > 150 && PixelNoise.Value((px + 512) / 2, (py + 512) / 2, 353) > 0.991f) c = Ice.Scale(0.7f);
            return c;
        }

        // ---- what hangs round it: all of it by its foot ----

        public const int StepsWidth = 192, StepsHeight = 46;
        public static PixelImage Steps()
        {
            var image = new PixelImage(StepsWidth, StepsHeight);
            for (int y = 0; y < StepsHeight; y++)
                for (int x = 0; x < StepsWidth; x++)
                {
                    int step = y / 9, inset = step * 17 + (step > 0 ? 3 : 0);
                    if (step > 4 || x < inset || x >= StepsWidth - inset) continue;
                    int row = y % 9;
                    var c = Stone.Mix(StoneLow, 0.25f + step * 0.1f);
                    // Lit from under, where the way out is.
                    if (row >= 7) c = StoneLit;
                    else if (row == 0) c = Ink;
                    else if ((x + step * 11) % 24 == 0) c = StoneLow;
                    if (x == inset || x == StepsWidth - inset - 1) c = StoneLow;
                    image[x, y] = c;
                }
            return image.Outlined(Ink);
        }

        public const int PillarWidth = 34, PillarHeight = 150;
        public static PixelImage Pillar(int kind)
        {
            var image = new PixelImage(PillarWidth, PillarHeight);
            // The one snapped off part of the way.
            int ends = kind == 0 ? PillarHeight : 104;
            for (int y = 0; y < PillarHeight; y++)
                for (int x = 0; x < PillarWidth; x++)
                {
                    int foot = y < 8 ? 0 : y < 14 ? 3 : 7, head = kind == 0 ? y >= PillarHeight - 8 ? 1 : y >= PillarHeight - 15 ? 4 : 7 : 7, inset = y < PillarHeight / 2 ? foot : head;
                    if (x < inset || x >= PillarWidth - inset || y >= ends - (kind == 0 ? 0 : (x * 7 % 11) + (x > 16 ? 7 : 0))) continue;
                    float u = (x - inset) / (float)(PillarWidth - 2 * inset);
                    var c = Stone.Mix(StoneLit, MathF.Max(0, 0.5f - MathF.Abs(u - 0.3f) * 2)).Mix(StoneLow, MathF.Max(0, u - 0.45f) * 1.6f);
                    if (inset == 7 && (x - inset) % 5 == 4) c = c.Mix(StoneLow, 0.6f);
                    if (inset != 7 && (y == 7 || y == 13 || y == PillarHeight - 1)) c = StoneLit;
                    image[x, y] = c;
                }
            return image.Outlined(Ink);
        }

        public const int CandleWidth = 18, CandleHeight = 40;
        public static PixelImage Candle()
        {
            var image = new PixelImage(CandleWidth, CandleHeight);
            for (int y = 0; y < CandleHeight; y++)
                for (int x = 0; x < CandleWidth; x++)
                {
                    int off = Math.Abs(x * 2 - CandleWidth + 1) / 2;
                    if (y < 5 && off < 8) image[x, y] = y == 4 ? StoneLit : Stone;
                    else if (y < 22 && off < 4) image[x, y] = x < CandleWidth / 2 ? Lavender : Lavender.Mix(StoneLow, 0.4f);
                    // The flame, squares set on squares, pointing down.
                    else if (y is >= 24 and < 30 && off < 4) image[x, y] = off < 2 ? Rgba.White : Violet;
                    else if (y is >= 30 and < 34 && off < 3) image[x, y] = off < 1 ? Lavender : Violet;
                    else if (y is >= 34 and < 38 && off < 2) image[x, y] = VioletDeep;
                }
            return image;
        }

        // ---- the floor of the altar as it was, folded in four: its lower right quarter ----

        public const int QuarterSize = 160;
        public static PixelImage Quarter()
        {
            var image = new PixelImage(QuarterSize, QuarterSize);
            for (int y = 0; y < QuarterSize; y++)
                for (int x = 0; x < QuarterSize; x++)
                {
                    int d = Math.Max(x, y), n = Math.Min(x, y);
                    var c = Stone.Mix(StoneLit, 0.18f + 0.16f * PixelNoise.Value(x / 32, y / 32, 361));
                    if (x % 32 == 31 || y % 32 == 31) c = StoneLow;
                    if (d is >= 30 and < 33 || d is >= 92 and < 96 || d is >= 102 and < 104 || n < 2 && d is >= 33 and < 92) c = Lavender;
                    if (d >= QuarterSize - 5) c = d >= QuarterSize - 2 ? Violet : Rgba.White;
                    if (Math.Abs(x - 126) < 9 && Math.Abs(y - 126) < 9) c = Math.Abs(x - 126) < 7 && Math.Abs(y - 126) < 7 ? Ink : Ice;
                    image[x, y] = c;
                }
            return image;
        }

        // ---- its name: hung upside down and folded shut, and opened the right way up ----

        static readonly float[] Open = { -1, -0.55f, -0.12f, 0.4f, 0.82f, 1, 1 };

        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float open = Open[Math.Min(frame, Open.Length - 1)], cy = h / 2f;
            bool drawn = frame == Open.Length - 1, shut = MathF.Abs(open) < 0.2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int from = (int)MathF.Floor(cy + (y + 0.5f - cy) / open);
                    float off = words.Out(x, from);
                    if (words[x, from])
                    {
                        // Dark as it hangs, lit as it opens.
                        if (open < 0) image[x, y] = shut ? Lavender : VioletDeep.Mix(Violet, 0.35f + 0.3f * words.Down(from));
                        else if (!drawn) image[x, y] = Rgba.White;
                        else if (words.In(x, from) <= 1.5f && (!words[x, from + 1] || !words[x + 1, from])) image[x, y] = Violet;
                        else image[x, y] = Rgba.White.Mix(Lavender, words.Down(from) * 0.9f);
                    }
                    else if (off <= 2.4f) image[x, y] = Ink;
                    else if (off <= (drawn ? 4 : 3.4f)) image[x, y] = drawn ? Violet : VioletDeep;
                    else if (drawn && off <= 5.2f) image[x, y] = Ink;
                }
            // The line it is folded along, going out as it opens.
            if (frame is >= 1 and <= 4)
                for (int x = 0; x < w; x++)
                {
                    float ends = MathF.Min(1, 6f * MathF.Min(x + 1, w - x) / w);
                    for (int y = (int)cy - 1; y <= (int)cy; y++)
                        if (ends > PixelNoise.Value(x / 3, 7, 371) && !words[x, (int)MathF.Floor(cy + (y + 0.5f - cy) / open)]) image[x, y] = frame == 4 ? VioletDeep : Lavender;
                }
            return image;
        }
    }
}

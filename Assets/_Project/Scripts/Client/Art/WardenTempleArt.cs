using System;

namespace Game.Client
{
    // The place of the cave warden's rockfall (Docs/BossUltimate.md): the temple as it once stood. Great flagstones with
    // moss in their joints, a carved band laid round them, columns along every wall, and one shaft of daylight in through
    // a gap in the roof. Each shaking opens the roof further and brings columns down, so that there is more light the
    // fewer pillars there are left to stand on.
    static class WardenTempleArt
    {
        static readonly Rgba Ink = new Rgba(13, 14, 11), Joint = new Rgba(20, 23, 16), Dark = new Rgba(33, 36, 29), Stone = new Rgba(45, 49, 40), Worn = new Rgba(58, 62, 51), Lip = new Rgba(74, 78, 64);
        static readonly Rgba MossDeep = new Rgba(24, 47, 20), MossMain = new Rgba(40, 72, 29), MossLit = new Rgba(72, 100, 48);
        static readonly Rgba Sun = new Rgba(255, 232, 138), White = new Rgba(255, 253, 240);
        static readonly Rgba Chalk = new Rgba(150, 146, 128), Marble = new Rgba(116, 113, 98), Shade = new Rgba(78, 77, 66), Deepest = new Rgba(44, 45, 37);
        public static readonly Rgba Deep = new Rgba(11, 14, 10);

        const int SlabWide = 40, SlabHigh = 24;
        // The carved band: how far from the middle, and how wide.
        const float BandAt = 116, BandWide = 14;

        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize, W = UltimateArt.Whole;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int x = across * S + i - W / 2, y = down * S + j - W / 2;
                    float square = Math.Max(MathF.Abs(x + 0.5f), MathF.Abs(y + 0.5f)), inBand = square - BandAt;
                    image[i, j] = inBand >= 0 && inBand < BandWide ? Band(x, y, (int)inBand) : Slab(x, y);
                }
            return image;
        }

        // One flagstone in the next, each row half a stone on; some sunk, some cracked across, moss where they meet.
        static Rgba Slab(int x, int y)
        {
            int row = (int)MathF.Floor(y / (float)SlabHigh), shifted = x + ((row & 1) == 0 ? 0 : SlabWide / 2) + (int)(6 * PixelNoise.Value(row, 3, 611));
            int column = (int)MathF.Floor(shifted / (float)SlabWide), left = shifted - column * SlabWide, top = y - row * SlabHigh;
            float kind = PixelNoise.Value(column, row, 612), rough = PixelNoise.Value(x >> 1, y >> 1, 613);
            int edge = Math.Min(Math.Min(left, SlabWide - 1 - left), Math.Min(top, SlabHigh - 1 - top));
            float green = UltimateArt.Smooth(x / 34f, y / 34f, 614);
            // Moss from the joints on, thick where it is damp.
            if (edge < 1 + 8 * (green - 0.56f) + 1.5f * rough)
            {
                float tuft = PixelNoise.Value(x, y, 615);
                if (green > 0.56f) return tuft > 0.86f ? MossLit : tuft > 0.45f ? MossMain : MossDeep;
                if (edge < 1) return Joint;
            }
            bool sunk = kind < 0.16f;
            var color = sunk ? Dark : kind > 0.72f ? Worn : Stone;
            if (rough > 0.82f) color = color.Mix(Lip, 0.35f);
            else if (rough < 0.12f) color = color.Mix(Ink, 0.35f);
            // Broken across.
            if (PixelNoise.Value(column, row, 616) < 0.3f)
            {
                float slope = 1.2f * PixelNoise.Value(column, row, 617) - 0.6f, off = top - SlabHigh / 2f - slope * (left - SlabWide / 2f) + 2.4f * (PixelNoise.Value(left / 4, row, 618) - 0.5f);
                if (MathF.Abs(off) < 0.8f) return Ink;
                if (off > 0 && off < 1.8f) color = color.Mix(Lip, 0.5f);
            }
            if (top == 1 || left == 1) color = color.Mix(Lip, sunk ? 0.1f : 0.6f);
            else if (top >= SlabHigh - 2 || left >= SlabWide - 2) color = color.Mix(Ink, 0.4f);
            return color;
        }

        // A key pattern cut into a paler stone, run round square to the walls, worn away in places.
        static Rgba Band(int x, int y, int into)
        {
            bool level = Math.Abs(y) > Math.Abs(x);
            int run = level ? x : y, cell = ((run % 20) + 20) % 20, deep = into - 2;
            float rough = PixelNoise.Value(x >> 1, y >> 1, 621), worn = UltimateArt.Smooth(x / 21f, y / 21f, 622);
            var color = Stone.Mix(Lip, 0.35f + 0.3f * rough);
            if (into == 0 || into == BandWide - 1) return Joint;
            if (into == 1) color = Lip;
            bool cut = deep is >= 0 and < 10 && (deep == 1 && cell < 15 || deep is >= 1 and <= 8 && cell == 14 || deep == 8 && cell is >= 4 and <= 14 || deep is >= 4 and <= 8 && cell == 4 || deep == 4 && cell is >= 4 and <= 10 || deep is >= 1 and <= 8 && cell == 0 || deep == 8 && cell > 17);
            if (worn > 0.68f) return worn > 0.76f ? rough > 0.6f ? MossMain : MossDeep : color.Mix(MossDeep, 0.6f);
            return cut ? Ink.Mix(Joint, rough) : color;
        }

        // ---- The daylight: a patch of it as the broken roof lets it in, on the floor under everything. ----

        public const int LightWide = 128, LightHigh = 104, Lights = 3;

        // White for the colour it is given; its edge let through in steps.
        public static PixelImage Light(int variant)
        {
            var image = new PixelImage(LightWide, LightHigh);
            for (int y = 0; y < LightHigh; y++)
                for (int x = 0; x < LightWide; x++)
                {
                    float dx = (x + 0.5f - LightWide / 2f) / (LightWide / 2f), dy = (y + 0.5f - LightHigh / 2f) / (LightHigh / 2f), way = MathF.Atan2(dy, dx) / (2 * MathF.PI) + 0.5f;
                    // Broken corners, not round.
                    float corner = way * 9, at = corner - MathF.Floor(corner), a = 0.66f + 0.3f * PixelNoise.Value((int)corner % 9, variant, 631), b = 0.66f + 0.3f * PixelNoise.Value(((int)corner + 1) % 9, variant, 631);
                    float inside = 1 - MathF.Sqrt(dx * dx + dy * dy) / (a + (b - a) * at);
                    if (inside <= 0) continue;
                    int bayer = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);
                    float level = MathF.Floor(Math.Min(1, inside * 5) * 3 + bayer / 16f) / 3;
                    if (level > 0) image[x, y] = Rgba.White.WithAlpha((int)(255 * level));
                }
            return image;
        }

        // The shaft it comes down in, leaning in from up on the left; as faint as breath, with dust in it.
        public const int ShaftWide = 96, ShaftHigh = 176;

        public static PixelImage Shaft()
        {
            var image = new PixelImage(ShaftWide, ShaftHigh);
            for (int y = 0; y < ShaftHigh; y++)
                for (int x = 0; x < ShaftWide; x++)
                {
                    float fall = y / (float)ShaftHigh, mid = 18 + 46 * fall, half = 10 + 16 * fall, off = MathF.Abs(x - mid) / half;
                    if (off >= 1) continue;
                    int streak = (int)((x - mid) / half * 6 + 20);
                    float level = (1 - off * off) * (0.6f + 0.4f * PixelNoise.Value(streak, 1, 633)) * Math.Min(1, (1 - fall) * 5);
                    int bayer = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);
                    level = MathF.Floor(level * 4 + bayer / 16f) / 4;
                    if (level > 0) image[x, y] = Rgba.White.WithAlpha((int)(255 * level));
                }
            return image;
        }

        // ---- The columns round it, seen from the front: whole, or what is left of one. ----

        public const int ColumnWide = 34, ColumnHigh = 92, Columns = 2;

        public static PixelImage Column(int variant, bool broken)
        {
            var image = new PixelImage(ColumnWide, ColumnHigh);
            const float mid = ColumnWide / 2f;
            const int foot = ColumnHigh - 2, plinth = 9, capital = 13;
            for (int y = 0; y < ColumnHigh; y++)
                for (int x = 0; x < ColumnWide; x++)
                {
                    float dx = x + 0.5f - mid;
                    int up = foot - y;
                    if (up < 0) continue;
                    float half = up < 4 ? 16 : up < plinth ? 14 : y < 5 ? 16 : y < capital ? 11 + (capital - y) * 0.6f : 11 - 1.2f * up / ColumnHigh;
                    // What is left of a broken one ends in a slant.
                    if (broken && up > 26 + 9 * variant + dx * 0.5f + 5 * PixelNoise.Value(x >> 1, variant, 641)) continue;
                    if (MathF.Abs(dx) > half) continue;
                    float side = dx / half, rough = PixelNoise.Value(x >> 1, (y >> 1) + 90 * variant, 642);
                    Rgba color;
                    if (up < plinth || y < capital)
                    {
                        color = side < -0.35f ? Chalk : side < 0.45f ? Marble : Shade;
                        if (up == 3 || up == plinth - 1 || y == 5 || y == capital - 1) color = Deepest;
                    }
                    else
                    {
                        // Fluted, lit from the left.
                        int flute = ((int)(dx + 40) % 4);
                        color = side < -0.5f ? Marble : side < 0.1f ? Chalk : side < 0.6f ? Marble : Shade;
                        if (flute == 0) color = color.Mix(Deepest, 0.65f);
                        if (up % 25 == 8) color = Deepest;
                    }
                    if (rough < 0.12f) color = color.Mix(Deepest, 0.4f);
                    // Moss up from the foot and down from the head.
                    float moss = PixelNoise.Value(x >> 1, variant, 643);
                    if (up < 8 + 26 * moss * moss || y < capital + 15 * moss * moss * moss && y >= 5 && moss > 0.55f)
                        if (PixelNoise.Value(x, y, 644) > 0.24f) color = PixelNoise.Value(x, y, 645) > 0.75f ? MossLit : side < 0.3f ? MossMain : MossDeep;
                    if (MathF.Abs(dx) > half - 1) color = Ink;
                    // Further up is further from the light.
                    image[x, y] = color.Mix(Deep, 0.28f + 0.12f * up / ColumnHigh);
                }
            return image;
        }

        // ---- Its name ----

        public const int NameFrames = 7;
        static readonly int[] Above = { 40, 17, 4, 0, 0, 0, 0 };

        // A slab of the temple comes down, and daylight runs along the grooves of the word cut in it, green at the bottom.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, NameFrames - 1);
            int above = Above[frame];
            // How far along the light has come, 0 to 1.
            float lit = frame < 3 ? -1 : frame == 3 ? 0.3f : frame == 4 ? 0.72f : 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sy = y + above;
                    float chip = 3.5f * PixelNoise.Value(x / 7, sy < h / 2 ? 1 : 2, 651) * PixelNoise.Value(x / 3, 5, 652), nick = 4 * PixelNoise.Value(sy / 6, x < w / 2 ? 1 : 2, 653);
                    float rim = Math.Min(Math.Min(x - 6 - nick, w - 7 - nick - x), Math.Min(sy - 4 - chip, h - 9 - chip - sy));
                    // Its thickness under it.
                    if (rim < 0)
                    {
                        if (sy >= h / 2 && sy < h - 3 - chip && x > 6 + nick && x < w - 7 - nick) image[x, y] = (sy & 1) == 0 ? Ink : Deepest.Mix(Ink, 0.5f);
                        continue;
                    }
                    float rough = PixelNoise.Value(x >> 1, sy >> 1, 654), green = UltimateArt.Smooth(x / 19f, sy / 13f, 655);
                    Rgba color;
                    if (words[x, sy])
                    {
                        float inside = words.In(x, sy), at = words.Down(sy), along = (x + 0.35f * sy) / (w + 0.35f * h);
                        bool sunny = along < lit;
                        // Cut in: its upper edge in shadow, daylight on all the rest of it, moss grown in along the bottom.
                        bool shadowed = inside <= 1.2f && (!words[x, sy - 1] || !words[x - 1, sy]);
                        if (!sunny) color = shadowed ? Ink : new Rgba(30, 32, 25);
                        else if (shadowed) color = new Rgba(150, 128, 66);
                        else color = at > 0.72f + 0.16f * (green - 0.5f) ? new Rgba(140, 214, 84) : at < 0.42f ? White : Sun;
                        if (sunny && lit < 1 && along > lit - 0.07f) color = Rgba.White;
                    }
                    else
                    {
                        float near = words.Out(x, sy);
                        color = rough > 0.8f ? Worn : rough < 0.16f ? Dark : Stone;
                        color = color.Mix(Dark, 0.35f);
                        // The far lip of a groove takes the light, and the word has quiet stone about it.
                        if (near <= 1.1f && (words[x - 1, sy] || words[x, sy - 1])) color = lit > 1 ? Chalk : Lip;
                        else if (near < 4) color = color.Mix(Ink, 0.45f);
                        else if (rim < 9 * (green - 0.3f) + 3 && green > 0.4f) color = rough > 0.7f ? MossLit : rough > 0.3f ? MossMain : MossDeep;
                        if (rim < 1.3f) color = sy < h / 2 ? Chalk : Ink;
                        else if (rim is > 5 and < 6.2f && near > 5) color = color.Mix(Ink, 0.7f);
                    }
                    image[x, y] = color;
                }
            // Dust driven out from under it as it comes to rest.
            if (frame is >= 2 and <= 5)
                for (int k = 0; k < 26; k++)
                {
                    float way = (k & 1) == 0 ? -1 : 1, far = PixelNoise.Value(k, 1, 656), run = frame - 2, across = PixelNoise.Value(k, 2, 656);
                    int x = (int)(w / 2f + way * (w * 0.47f * across + run * (5 + 10 * far))), y = h - 6 - (int)(run * 4 * PixelNoise.Value(k, 3, 656)), half = (frame < 4 ? 3 : 2) + k % 3;
                    var dust = (far > 0.5f ? Chalk : Marble).WithAlpha(frame < 4 ? 230 : frame < 5 ? 170 : 90);
                    for (int j = -half; j <= half; j++)
                        for (int i = -half - 1; i <= half + 1; i++)
                            if (i * i + 2 * j * j <= half * half + 1) image.Fill(x + i, y + j, 1, 1, dust);
                }
            return image;
        }
    }
}

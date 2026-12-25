using System;

namespace Game.Client
{
    // The frost mirror's place (WorldView.GateTwins.Ultimates.cs): the hall's floor gone to a sky of broken glass, a night
    // of snow on the left of the crack down its middle and the very same night, turned over, in ash on the right.
    static class GateMirrorArt
    {
        // The floor in chunks of UltimateArt.ChunkSize, four across and three down: wider than it is high, as the hall is.
        public const int Across = 4, Down = 3;
        const int Wide = Across * UltimateArt.ChunkSize, High = Down * UltimateArt.ChunkSize;
        const int Facet = 46;

        public static readonly Rgba SnowNight = new Rgba(9, 18, 42), AshNight = new Rgba(24, 13, 14);

        static readonly Rgba[] Snow = { new Rgba(12, 24, 54), new Rgba(19, 38, 78), new Rgba(30, 58, 106), new Rgba(52, 92, 146), new Rgba(150, 204, 240), new Rgba(236, 248, 255) };
        static readonly Rgba[] Ash = { new Rgba(27, 17, 19), new Rgba(41, 26, 26), new Rgba(58, 37, 34), new Rgba(92, 56, 42), new Rgba(222, 134, 66), new Rgba(255, 226, 168) };

        // How far the crack lies from the middle there (pixels; down from the middle).
        public static float Bend(float y)
        {
            float at = y / 19f;
            int k = (int)MathF.Floor(at);
            float a = PixelNoise.Value(k, 3, 611) - 0.5f, b = PixelNoise.Value(k + 1, 3, 611) - 0.5f;
            return (a + (b - a) * (at - k)) * 15;
        }

        // Which piece of the glass a place is of, and how far it is from that piece's edge. The same either side of the crack.
        static (int Piece, float Edge, float Lean) PieceAt(float x, float y)
        {
            x = MathF.Abs(x);
            int cx = (int)MathF.Floor(x / Facet), cy = (int)MathF.Floor(y / Facet), found = 0;
            float first = 1e9f, second = 1e9f, fx = 0, fy = 0;
            for (int j = -2; j <= 2; j++)
                for (int i = -2; i <= 2; i++)
                {
                    int gx = cx + i, gy = cy + j;
                    float px = (gx + 0.1f + 0.8f * PixelNoise.Value(gx, gy, 621)) * Facet, py = (gy + 0.1f + 0.8f * PixelNoise.Value(gx, gy, 622)) * Facet;
                    float d = MathF.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    if (d < first) (second, first, found, fx, fy) = (first, d, gx * 91 + gy, px, py);
                    else if (d < second) second = d;
                }
            return (found, second - first, ((x - fx) - (y - fy)) / Facet);
        }

        public static PixelImage Floor(int across, int down)
        {
            var image = new PixelImage(UltimateArt.ChunkSize, UltimateArt.ChunkSize);
            for (int py = 0; py < image.Height; py++)
                for (int px = 0; px < image.Width; px++)
                {
                    float x = across * UltimateArt.ChunkSize + px + 0.5f - Wide / 2f, y = down * UltimateArt.ChunkSize + py + 0.5f - High / 2f;
                    float off = x - Bend(y), near = MathF.Abs(off);
                    var tones = off < 0 ? Snow : Ash;
                    if (near < 1.2f)
                    {
                        image[px, py] = Rgba.White;
                        continue;
                    }
                    if (near < 3)
                    {
                        image[px, py] = tones[4];
                        continue;
                    }
                    var (piece, edge, lean) = PieceAt(off, y);
                    float shade = PixelNoise.Value(piece, 7, 631);
                    // Each piece takes the light its own way: lit toward one corner, in steps.
                    float lit = 0.25f + 1.5f * shade + 0.7f * lean + 0.35f * UltimateArt.Smooth(MathF.Abs(off) / 40, y / 40, 633);
                    int bayer = ((px & 1) * 2 ^ (py & 1) * 3);
                    int tone = Math.Clamp((int)MathF.Floor(lit + (bayer - 1.5f) / 8), 0, 2);
                    var color = tones[tone];
                    // The breaks between them, brightest by the great one.
                    float close = MathF.Max(0, 1 - near / 150);
                    if (edge < 1.3f) color = tones[3].Mix(tones[4], close * close * 0.85f);
                    else if (edge < 2.6f && lean < 0) color = tones[tone].Mix(tones[3], 0.5f);
                    // What falls in that night: far flakes, a few of them near.
                    int sx = (int)MathF.Floor(MathF.Abs(off)), sy = (int)MathF.Floor(y);
                    uint speck = PixelNoise.Hash(sx, sy, 641) % 1000;
                    if (speck < 4) color = tones[4].Mix(color, 0.25f);
                    else if (PixelNoise.Hash(sx >> 1, sy >> 1, 643) % 1000 < 2) color = tones[4].Mix(color, 0.45f);
                    image[px, py] = color;
                }
            return image;
        }

        // The light in the crack and the breaks that run off it, further each time it is struck (0 to CrackSteps). White.
        public const int CrackSteps = 6, CrackWidth = 96, CrackHeight = 320;
        public static PixelImage Crack(int step)
        {
            var image = new PixelImage(CrackWidth, CrackHeight);
            for (int y = 0; y < CrackHeight; y++)
            {
                float mid = CrackWidth / 2f + Bend(y + 0.5f - CrackHeight / 2f);
                int thick = 1 + step / 2;
                for (int x = (int)(mid - thick - 3); x <= mid + thick + 3; x++)
                {
                    float d = MathF.Abs(x + 0.5f - mid);
                    if (image.Inside(x, y)) image[x, y] = d <= thick ? Rgba.White : d <= thick + 2.5f ? (x < mid ? Snow[4] : Ash[4]).WithAlpha(190) : image[x, y];
                }
            }
            for (int k = 0; k < 4 * step; k++)
            {
                int from = (int)(PixelNoise.Value(k, 1, 651) * CrackHeight), side = (k & 1) == 0 ? -1 : 1;
                float x = CrackWidth / 2f + Bend(from + 0.5f - CrackHeight / 2f), y = from, way = (PixelNoise.Value(k, 2, 651) - 0.5f) * 1.6f;
                int long_ = (int)((10 + 34 * PixelNoise.Value(k, 3, 651)) * (0.4f + 0.6f * step / CrackSteps));
                for (int i = 0; i < long_; i++)
                {
                    if (i % 7 == 6) way = (PixelNoise.Value(k, 10 + i, 651) - 0.5f) * 2;
                    (x, y) = (x + side, y + way);
                    if (image.Inside((int)x, (int)y)) image[(int)x, (int)y] = (side < 0 ? Snow[5] : Ash[5]).WithAlpha(i > long_ * 2 / 3 ? 150 : 235);
                }
            }
            return image;
        }

        // A piece of the glass come loose: its night still in it.
        public const int ShardKinds = 5, ShardSize = 40;
        public static PixelImage Shard(bool ember, int kind)
        {
            var image = new PixelImage(ShardSize, ShardSize);
            var tones = ember ? Ash : Snow;
            const int corners = 5;
            var (xs, ys) = (new float[corners], new float[corners]);
            for (int i = 0; i < corners; i++)
            {
                float turn = (i + 0.7f * PixelNoise.Value(i, kind, 661)) * 2 * MathF.PI / corners, far = 7 + 11 * PixelNoise.Value(i, kind, 662);
                (xs[i], ys[i]) = (ShardSize / 2f + far * MathF.Cos(turn), ShardSize / 2f + far * MathF.Sin(turn));
            }
            for (int y = 0; y < ShardSize; y++)
                for (int x = 0; x < ShardSize; x++)
                {
                    float deep = 1e9f;
                    for (int i = 0, j = corners - 1; i < corners; j = i++)
                    {
                        float ex = xs[i] - xs[j], ey = ys[i] - ys[j];
                        deep = MathF.Min(deep, (ex * (y + 0.5f - ys[j]) - ey * (x + 0.5f - xs[j])) / MathF.Sqrt(ex * ex + ey * ey));
                    }
                    if (deep < 0) continue;
                    image[x, y] = deep < 1.2f ? tones[5] : deep < 2.4f ? tones[4] : ((x + y + kind * 5) % 17) < 4 ? tones[3].Mix(tones[4], 0.4f) : x - y > 0 ? tones[3] : tones[2];
                }
            return image;
        }

        // ---- the name: a half of frost and a half of ash that come from either side and close on one another ----

        static readonly float[] Apart = { 26, 9, 0, 0 };

        public static PixelImage Name(NameWords words, int frame)
        {
            var image = new PixelImage(words.Width, words.Height);
            float mid = words.Width / 2f, away = Apart[Math.Min(frame, Apart.Length - 1)];
            bool whole = frame >= Apart.Length - 1, struck = frame == Apart.Length - 2;
            float Seam(int y) => mid + (PixelNoise.Value(y / 5, 1, 671) - 0.5f) * 9 + (PixelNoise.Value(y / 5 + 1, 1, 671) - 0.5f) * (y % 5);
            for (int y = 0; y < words.Height; y++)
            {
                float seam = Seam(y);
                for (int x = 0; x < words.Width; x++)
                    for (int side = 0; side < 2; side++)
                    {
                        // Where on the whole name this pixel of that half lies.
                        int from = (int)(x + (side == 0 ? away : -away));
                        if (side == 0 ? from + 0.5f >= seam : from + 0.5f < seam) continue;
                        float outside = words.Out(from, y);
                        if (outside > 3.4f && !words[from, y])
                        {
                            Beside(words, image, x, y, from, side, outside, whole);
                            continue;
                        }
                        if (!words[from, y])
                        {
                            image[x, y] = side == 0 ? new Rgba(8, 20, 52) : new Rgba(44, 12, 10);
                            continue;
                        }
                        image[x, y] = struck ? Rgba.White : side == 0 ? Frosted(words, from, y, whole) : Burnt(words, from, y, whole);
                        // The break itself, once they have met.
                        if (whole && MathF.Abs(from + 0.5f - seam) < 1.3f) image[x, y] = Rgba.White;
                    }
            }
            return image;
        }

        static Rgba Frosted(NameWords words, int x, int y, bool whole)
        {
            float down = words.Down(y), deep = words.In(x, y);
            var color = Snow[5].Mix(new Rgba(110, 178, 232), MathF.Min(1, down * 1.15f));
            if (deep < 1.6f) color = down < 0.5f ? Rgba.White : new Rgba(66, 126, 200);
            // Ferns of rime grown over it, slanting up.
            if (deep > 1.6f && ((x + 2 * y) % 13 == 0 || (x - 2 * y + 700) % 17 == 0) && PixelNoise.Value(x / 4, y / 4, 681) > 0.35f) color = Rgba.White;
            return whole ? color : color.Mix(Snow[2], 0.35f);
        }

        static Rgba Burnt(NameWords words, int x, int y, bool whole)
        {
            float down = words.Down(y), deep = words.In(x, y);
            // Ash over fire: grey at the top, alight from below, and its cracks glowing.
            var color = new Rgba(214, 200, 188).Mix(new Rgba(255, 130, 46), MathF.Min(1, down * down * 1.5f));
            if (deep < 1.6f) color = down < 0.5f ? new Rgba(255, 238, 214) : new Rgba(196, 58, 24);
            float vein = UltimateArt.Smooth(x / 5f, y / 5f, 683);
            if (deep > 1.6f && MathF.Abs(vein - 0.5f) < 0.045f) color = new Rgba(255, 92, 30).Mix(new Rgba(255, 226, 140), down);
            return whole ? color : color.Mix(Ash[1], 0.35f);
        }

        // What each half trails: flakes that fall from the one, cinders that rise from the other.
        static void Beside(NameWords words, PixelImage image, int x, int y, int from, int side, float outside, bool whole)
        {
            if (outside > 11 || image[x, y].A > 0) return;
            uint grain = PixelNoise.Hash(from >> 1, y >> 1, 691 + side) % 100;
            if (grain < (outside < 6 ? 7 : 3)) image[x, y] = (side == 0 ? Snow[4] : Ash[4]).WithAlpha(whole ? 230 : 150);
        }
    }
}

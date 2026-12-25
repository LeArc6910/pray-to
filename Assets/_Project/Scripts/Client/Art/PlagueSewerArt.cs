using System;

namespace Game.Client
{
    // The place of the plague marshal's flood (Docs/BossUltimate.md): down in the drains its rats come from. Wet brick
    // underfoot, brick walls with the mouths of drains in them, and all round in the dark hundreds of small eyes, which
    // look the way the next wall of rats will come from. At the end they go out all at once.
    static class PlagueSewerArt
    {
        static readonly Rgba Ink = new Rgba(8, 9, 12), JointDeep = new Rgba(13, 16, 17), BrickDeep = new Rgba(28, 28, 32), Brick = new Rgba(40, 39, 43), BrickLit = new Rgba(53, 51, 54), BrickRed = new Rgba(52, 39, 38);
        static readonly Rgba Wet = new Rgba(38, 58, 60), WetLit = new Rgba(74, 104, 100), MossDeep = new Rgba(24, 38, 22), Moss = new Rgba(38, 58, 28);
        static readonly Rgba WallDeep = new Rgba(24, 20, 22), WallMain = new Rgba(46, 37, 38), WallLit = new Rgba(66, 52, 48), WallTop = new Rgba(88, 70, 60);
        static readonly Rgba EyeDeep = new Rgba(122, 30, 14), EyeMain = new Rgba(238, 96, 36), EyeLit = new Rgba(255, 194, 92), EyeTop = new Rgba(255, 244, 196);
        static readonly Rgba Slime = new Rgba(74, 98, 34), SlimeLit = new Rgba(124, 150, 48);
        static readonly Rgba FurDeep = new Rgba(25, 13, 10), Fur = new Rgba(58, 32, 22), FurLit = new Rgba(94, 58, 34);
        public static readonly Rgba Deep = new Rgba(8, 8, 11);

        static int Bayer(int x, int y) => ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);

        const int BrickWide = 24, BrickHigh = 12;

        // Bricks underfoot, a skin of water on the sunken ones: ground to stand on, all of it.
        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize, W = UltimateArt.Whole;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int x = across * S + i - W / 2, y = down * S + j - W / 2;
                    int row = (int)MathF.Floor(y / (float)BrickHigh), shifted = x + ((row & 1) == 0 ? 0 : BrickWide / 2), column = (int)MathF.Floor(shifted / (float)BrickWide);
                    int left = shifted - column * BrickWide, top = y - row * BrickHigh;
                    float kind = PixelNoise.Value(column, row, 801), rough = PixelNoise.Value(x >> 1, y >> 1, 802), damp = UltimateArt.Smooth(x / 47f, y / 31f, 803), green = UltimateArt.Smooth(x / 29f, y / 29f, 804);
                    Rgba color;
                    if (left == 0 || top == 0)
                    {
                        float tuft = PixelNoise.Value(x, y, 805);
                        color = green > 0.55f && tuft > 0.4f ? tuft > 0.8f ? Moss : MossDeep : JointDeep;
                    }
                    else
                    {
                        color = kind < 0.2f ? BrickDeep : kind > 0.85f ? BrickRed : kind > 0.62f ? BrickLit.Mix(Brick, 0.5f) : Brick;
                        if (rough > 0.84f) color = color.Mix(BrickLit, 0.5f);
                        else if (rough < 0.13f) color = color.Mix(Ink, 0.35f);
                        if (left == 1 || top == 1) color = color.Mix(BrickLit, 0.7f);
                        else if (left == BrickWide - 1 || top == BrickHigh - 1) color = color.Mix(Ink, 0.4f);
                        if (green > 0.68f && PixelNoise.Value(x, y, 806) > 0.55f) color = color.Mix(MossDeep, 0.7f);
                    }
                    // Wet through, and light lying on it in short level strokes.
                    if (damp > 0.6f)
                    {
                        color = color.Mix(Wet, damp > 0.66f ? 0.42f : 0.24f);
                        if (damp > 0.66f && PixelNoise.Value((x + 3 * (y >> 1)) / 7, y >> 1, 807) > 0.93f && (y & 1) == 0) color = color.Mix(WetLit, 0.55f);
                    }
                    image[i, j] = color;
                }
            return image;
        }

        // ---- Its walls, seen from the front; every second one has the mouth of a drain in it. ----

        public const int WallWide = 96, WallHigh = 80, Walls = 2;

        public static PixelImage Wall(int variant)
        {
            var image = new PixelImage(WallWide, WallHigh);
            const float midX = WallWide / 2f, midY = 42;
            for (int y = 0; y < WallHigh; y++)
                for (int x = 0; x < WallWide; x++)
                {
                    int row = y / 8, shifted = x + ((row & 1) == 0 ? 0 : 8), left = shifted % 16, top = y % 8;
                    // Bricks at the two ends are the same on every piece, so that they meet.
                    int column = shifted / 16 % 6;
                    float kind = PixelNoise.Value(column, row, 811), rough = PixelNoise.Value(x >> 1, y >> 1, 812), up = 1 - y / (float)WallHigh;
                    var color = left == 0 || top == 0 ? Ink : kind < 0.25f ? WallDeep.Mix(WallMain, 0.5f) : kind > 0.75f ? WallMain.Mix(WallLit, 0.6f) : WallMain;
                    if (left != 0 && top != 0)
                    {
                        if (top == 1) color = color.Mix(WallTop, 0.35f);
                        if (rough > 0.85f) color = color.Mix(WallLit, 0.5f);
                        else if (rough < 0.14f) color = color.Mix(Ink, 0.4f);
                    }
                    if (y >= WallHigh - 7) color = y == WallHigh - 7 ? WallTop : y >= WallHigh - 2 ? Ink : x % 24 == 0 ? Ink : WallLit.Mix(WallMain, rough);
                    float fade = Math.Clamp(0.08f + 0.92f * MathF.Pow(up, 1.3f), 0, 1);
                    if (variant == 1)
                    {
                        float dx = x + 0.5f - midX, dy = y + 0.5f - midY, far = MathF.Sqrt(dx * dx + dy * dy);
                        if (far < 28)
                        {
                            // A ring of stones round it, then nothing but dark.
                            int stone = (int)((MathF.Atan2(dy, dx) / (2 * MathF.PI) + 0.5f) * 14);
                            float at = (MathF.Atan2(dy, dx) / (2 * MathF.PI) + 0.5f) * 14 - stone;
                            if (far > 20)
                            {
                                color = at < 0.08f || far > 27 || far < 21 ? Ink : dy < -8 ? WallTop : dy < 8 ? WallLit : WallMain;
                                if (far > 21 && far < 27 && PixelNoise.Value(stone, 3, 813) > 0.7f) color = color.Mix(WallDeep, 0.4f);
                                fade *= 0.65f;
                            }
                            else
                            {
                                color = far > 17 && dy < 0 ? new Rgba(16, 14, 16) : Ink;
                                fade = 0;
                            }
                        }
                        // What runs out of it.
                        float wide = 9 + 3 * MathF.Sin(y * 0.4f);
                        if (dy > 13 && MathF.Abs(dx) < wide - 2.5f * PixelNoise.Value(x >> 1, 4, 814) && y < WallHigh - (int)(6 * PixelNoise.Value(x >> 1, 5, 814)))
                        {
                            color = ((x + (y >> 2)) % 5) switch { 0 => SlimeLit, 1 or 2 => Slime, _ => MossDeep };
                            fade = 0.1f;
                        }
                    }
                    image[x, y] = color.Mix(Deep, fade);
                }
            return image;
        }

        // ---- The eyes. ----

        public const int EyesSize = 64, EyesKinds = 5, EyesFrames = 3;

        // Pairs of them scattered over the dark, some shut at any one time; frame EyesFrames: all of them wide open.
        public static PixelImage Eyes(int kind, int frame)
        {
            var image = new PixelImage(EyesSize, EyesSize);
            for (int k = 0; k < 13; k++)
            {
                float turn = k * 0.618034f * 6.2832f + kind, far = MathF.Sqrt((k + 0.4f) / 13) * 28;
                int x = (int)(EyesSize / 2f + MathF.Cos(turn) * far + 5 * (PixelNoise.Value(k, kind, 821) - 0.5f)), y = (int)(EyesSize / 2f + MathF.Sin(turn) * far + 5 * (PixelNoise.Value(k, kind, 822) - 0.5f));
                bool wide = frame >= EyesFrames, large = PixelNoise.Value(k, kind, 823) > 0.62f;
                int apart = large ? 5 : 4;
                if (!wide && (k + frame) % EyesFrames == 0 && k % 2 == 0) continue;
                for (int e = 0; e < 2; e++)
                {
                    int ex = x + e * apart, size = large ? 2 : 1;
                    if (wide || large)
                    {
                        image.Fill(ex - 1, y, size + 2, size, EyeDeep);
                        image.Fill(ex, y - 1, size, size + 2, EyeDeep);
                    }
                    image.Fill(ex, y, size, size, wide ? EyeTop : large ? EyeMain : EyeMain);
                    if (large) image[ex, y] = wide ? EyeTop : EyeLit;
                }
            }
            return image;
        }

        // ---- What keeps off the flood: the ground under a cap that still stands, and one that is being eaten. ----

        // A ring of threads on the floor so many pixels across the middle, lit where the ring is.
        public static PixelImage Roots(int radius)
        {
            int size = 2 * radius + 4;
            var image = new PixelImage(size, size);
            var (rim, lit, dim) = (new Rgba(190, 255, 214), new Rgba(96, 214, 150), new Rgba(34, 104, 74));
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size / 2f, dy = y + 0.5f - size / 2f, far = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Atan2(dy, dx);
                    if (far > radius) continue;
                    if (far > radius - 2) image[x, y] = ((int)((way + 4) * radius / 5) & 3) == 0 ? dim : rim;
                    else if (far > radius - 3.4f) image[x, y] = lit;
                    // Threads out from the foot, forking.
                    else if (MathF.Abs(MathF.Sin(way * 5.5f + 0.5f * MathF.Sin(far * 0.42f))) * far < 1.1f + 0.05f * far) image[x, y] = far > radius * 0.6f ? lit : dim;
                    else if (Bayer(x, y) < 5) image[x, y] = dim.WithAlpha(150);
                }
            return image;
        }

        // ---- Its name ----

        public const int NameFrames = 8;

        // Hundreds of small lights come running in out of the dark on every side, and stop as the word.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, NameFrames - 1);
            // Dark behind it, let out in steps at the edge.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float far = words.Out(x, y), edge = Math.Min(Math.Min(x, w - 1 - x) / 2.2f, Math.Min(y, h - 1 - y));
                    float level = Math.Min(edge / 7f, Math.Max(0, 1.5f - far / 16f) + (frame < 4 ? 0.35f : 0));
                    if (level * 16 > Bayer(x, y) + 0.5f) image[x, y] = Ink.WithAlpha(235);
                }
            const int S = 4;
            float come = frame / 5f;
            // Behind them comes the fur they belong to: the word filled in, brown and full of backs.
            if (frame >= 4)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float far = words.Out(x, y);
                        if (words[x, y])
                        {
                            float grain = PixelNoise.Value(x, y, 831), at = words.Down(y), inside = words.In(x, y);
                            var lit = at < 0.4f + 0.2f * grain ? EyeLit : at < 0.75f ? EyeMain.Mix(EyeLit, 0.4f) : EyeMain;
                            if (inside <= 1.1f) lit = EyeMain.Mix(EyeDeep, 0.25f);
                            image[x, y] = frame == 4 ? (grain > 0.45f ? lit : Fur) : lit;
                        }
                        else if (far < 2.2f) image[x, y] = Ink;
                        else if (frame > 4 && far < 5.5f && PixelNoise.Value(x >> 1, y, 832) > 0.3f + far * 0.09f) image[x, y] = PixelNoise.Value(x, y, 833) > 0.8f ? FurLit : PixelNoise.Value(x, y, 834) > 0.4f ? Fur : FurDeep;
                    }
            for (int cy = 0; cy < h / S; cy++)
                for (int cx = 0; cx < w / S; cx++)
                {
                    int gx = cx * S + (int)(S * PixelNoise.Value(cx, cy, 835)), gy = cy * S + (int)(S * PixelNoise.Value(cx, cy, 836));
                    if (!words[gx, gy] || !words[gx + 1, gy]) continue;
                    // From the nearer side, the ones with furthest to go starting first.
                    float late = 0.35f * PixelNoise.Value(cx, cy, 837), t = Math.Clamp((come - late) / 0.65f, 0, 1);
                    if (frame > 5 && PixelNoise.Value(cx, cy, 838 + frame) < 0.35f) continue;
                    bool left = gx < w / 2;
                    float side = (left ? -8 : w + 8), from = gy + (PixelNoise.Value(cx, cy, 839) - 0.5f) * h * 1.3f, eased = 1 - (1 - t) * (1 - t);
                    int x = (int)(side + (gx - side) * eased), y = (int)(from + (gy - from) * eased + (t < 1 ? 1.5f * MathF.Sin(x * 0.4f + cy) : 0));
                    if (t < 1 && t > 0)
                        for (int back = 2; back < 9; back++)
                            if (image.Inside(x + (left ? -back : back), y) && image[x + (left ? -back : back), y].A > 0) image[x + (left ? -back : back), y] = back < 4 ? FurLit : back < 7 ? Fur : FurDeep;
                    if (!image.Inside(x, y)) continue;
                    image.Fill(x, y, 1, 1, frame > 4 ? EyeTop : EyeLit);
                    image.Fill(x + 2, y, 1, 1, frame > 4 ? EyeTop : EyeLit);
                }
            return image;
        }
    }
}

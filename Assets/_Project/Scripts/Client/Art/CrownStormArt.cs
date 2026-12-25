using System;

namespace Game.Client
{
    // The same hall with its roof blown off (the crown wraith's storm_brand, WorldView.CrownWraith.Ultimates.cs): rain on what
    // is left of the dance floor, stumps of its walls against the clouds, and the lightning that shows who still dances there.
    static class CrownStormArt
    {
        const int Tile = 16;
        public const int CloudWidth = 144, CloudHeight = 64, MarkSize = 48, SkySize = 256;
        public const int Reach = 288;

        internal static readonly Rgba Core = new Rgba(255, 252, 226), Mid = new Rgba(255, 226, 96), Cold = new Rgba(150, 196, 255), Deep = new Rgba(62, 92, 168);
        public static readonly Rgba Beyond = new Rgba(9, 13, 26);

        static readonly Rgba[] Bolt = { Deep, new Rgba(110, 150, 230), new Rgba(196, 222, 255), Mid, Core };

        public static PixelImage Floor(int cx, int cy)
        {
            const int size = UltimateArt.ChunkSize;
            var image = new PixelImage(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int px = cx * size - size / 2 + x, py = cy * size - size / 2 + y;
                    float wx = px + 0.5f, wy = py + 0.5f, far = MathF.Max(MathF.Abs(wx), MathF.Abs(wy)) / Tile;
                    float light = CrownBallroomArt.Lozenge(wx, wy, out int cell);
                    // Here and there a stone is gone and the rain stands in the hole; elsewhere it stands in sheets.
                    bool gone = light >= 0 && PixelNoise.Value(cell & 1023, 3, 561) < 0.07f + 0.012f * far;
                    float wet = UltimateArt.Smooth(px * 0.022f + 40, py * 0.034f + 40, 563) + 0.12f * (UltimateArt.Smooth(px * 0.11f + 40, py * 0.11f + 40, 565) - 0.5f);
                    bool pool = gone || wet > 0.62f;
                    Rgba c;
                    if (pool)
                    {
                        c = new Rgba(14, 22, 38).Mix(new Rgba(38, 54, 82), MathF.Round(UltimateArt.Smooth(px * 0.03f + 90, py * 0.012f + 90, 567) * 5) / 5);
                        // The sky on it.
                        if ((py & 3) == 0 && PixelNoise.Value((px + 640) / 9, py + 640, 569) > 0.8f) c = new Rgba(92, 118, 152);
                        if (gone && wet <= 0.62f && light < 0.4f) c = c.Scale(0.8f);
                    }
                    else if (light < 0) c = new Rgba(14, 18, 28);
                    else
                    {
                        float at = light + 0.18f * (UltimateArt.Smooth(px * 0.06f + 60, py * 0.06f + 60, 571) - 0.5f) + 0.1f * CrownBallroomArt.Grain(px & 1, py & 1);
                        c = new Rgba(24, 30, 42).Mix(new Rgba(62, 72, 88), MathF.Max(0, MathF.Min(1, MathF.Round(at * 6) / 6)));
                        if (wet > 0.585f) c = c.Scale(0.75f);
                    }
                    // Cracks over it, and what is left of the gold.
                    float crack = MathF.Abs(UltimateArt.Smooth(px * 0.03f + 20, py * 0.03f + 20, 573) - 0.5f);
                    if (crack < 0.008f && !pool) c = new Rgba(8, 10, 18);
                    float inlay = CrownBallroomArt.Inlay(wx, wy);
                    if (inlay > 0 && !gone && PixelNoise.Value((px + 640) / 7, (py + 640) / 7, 575) > 0.3f) c = c.Mix(new Rgba(150, 118, 58), inlay * 0.6f);
                    image[x, y] = c;
                }
            // Beams of the roof, fallen in along the walls.
            var beams = new[] { (-190, -176, -96, -198), (60, -200, 176, -168), (196, -70, 178, 30), (-200, 40, -182, 128), (-120, 196, -20, 180), (110, 190, 196, 150) };
            foreach (var (ax, ay, bx, by) in beams)
            {
                float dx = bx - ax, dy = by - ay, length = MathF.Sqrt(dx * dx + dy * dy);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float wx = cx * size - size / 2 + x - ax, wy = cy * size - size / 2 + y - ay, along = (wx * dx + wy * dy) / length, off = (wx * dy - wy * dx) / length;
                        if (along < 0 || along > length - 5 * PixelNoise.Value((int)off + 20, 1, 577)) continue;
                        if (MathF.Abs(off) < 4.5f) image[x, y] = off > 2.5f ? new Rgba(88, 82, 84) : off < -2.5f ? new Rgba(20, 16, 22) : new Rgba(52, 42, 44).Mix(new Rgba(36, 30, 36), (int)(along / 7) % 2 == 0 ? 0.6f : 0);
                        else if (off <= -4.5f && off > -8) image[x, y] = image[x, y].Scale(0.55f);
                    }
            }
            return image;
        }

        // What still stands of the walls: the ballroom's own, broken off, wet and without a light.
        public static PixelImage Ruin(int kind)
        {
            var whole = CrownBallroomArt.Wall(kind % 2);
            var image = new PixelImage(whole.Width, whole.Height);
            for (int x = 0; x < whole.Width; x++)
            {
                float left = PixelNoise.Value(kind, 1, 581), right = PixelNoise.Value(kind, 2, 581), u = x / (float)whole.Width;
                int top = (int)(8 + 34 * (left + (right - left) * u) + 9 * (PixelNoise.Value(x / 5, kind, 583) - 0.5f) + 3 * PixelNoise.Value(x, kind, 585));
                for (int y = Math.Max(0, top); y < whole.Height; y++)
                {
                    var c = whole[x, y];
                    float grey = (c.R * 0.35f + c.G * 0.45f + c.B * 0.2f) / 255;
                    image[x, y] = y < top + 2 ? new Rgba(116, 132, 156) : new Rgba(14, 18, 32).Mix(new Rgba(96, 104, 122), MathF.Min(1, grey * 1.25f)).Mix(c, 0.1f);
                }
            }
            return image;
        }

        // A piece of the storm over them.
        public static PixelImage Cloud(int kind)
        {
            var image = new PixelImage(CloudWidth, CloudHeight);
            for (int y = 0; y < CloudHeight; y++)
                for (int x = 0; x < CloudWidth; x++)
                {
                    float dx = (x - CloudWidth / 2f) / (CloudWidth / 2f), dy = (y - CloudHeight * 0.55f) / (CloudHeight * 0.5f);
                    float have = 1 - dx * dx - dy * dy + 0.9f * (UltimateArt.Smooth(x * 0.06f + kind * 31, y * 0.09f + 9, 591) - 0.5f) + 0.3f * (UltimateArt.Smooth(x * 0.17f + kind * 17, y * 0.2f + 5, 593) - 0.5f);
                    if (have < 0.22f) continue;
                    float lit = MathF.Round(MathF.Max(0, MathF.Min(1, 0.55f - dy * 0.6f + 0.5f * (UltimateArt.Smooth(x * 0.1f + kind * 7, y * 0.13f, 595) - 0.5f))) * 5) / 5;
                    image[x, y] = new Rgba(18, 24, 42).Mix(new Rgba(82, 98, 130), lit).WithAlpha((byte)(have < 0.32f ? 120 : 235));
                }
            return image;
        }

        // Where a brand came down: the crown burnt into the floor, and which of them it was in points under it.
        public static PixelImage Mark(int number)
        {
            var image = new PixelImage(MarkSize, MarkSize);
            const float mid = MarkSize / 2f;
            for (int y = 0; y < MarkSize; y++)
                for (int x = 0; x < MarkSize; x++)
                {
                    float dx = x + 0.5f - mid, dy = y + 0.5f - mid, r = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx);
                    float ragged = 20 + 3 * MathF.Sin(turn * 7 + number) + 2 * PixelNoise.Value((int)(turn * 6) + 30, number, 601);
                    if (r > ragged) continue;
                    if (r > ragged - 2.2f) image[x, y] = Mid;
                    else image[x, y] = new Rgba(20, 14, 22).WithAlpha((byte)(r > 15 ? 205 : 160));
                }
            // The crown, five points of it.
            for (int x = 13; x <= 34; x++)
            {
                int tooth = Math.Abs((x - 13) % 7 - 3), top = 15 + tooth * 2;
                for (int y = top; y <= 26; y++) image[x, y] = y == top || y > 24 ? Core : Mid;
            }
            for (int i = 0; i <= number; i++)
                for (int k = 0; k < 9; k++) image[24 - number * 3 + i * 6 - 1 + k % 3, 30 + k / 3] = k == 4 ? Core : Mid;
            return image;
        }

        // The storm's eye as it opens, `radius` pixels: still water with the clouds turning round it. All of it is safe.
        public static PixelImage Eye(int radius)
        {
            var image = new PixelImage(radius * 2 + 14, radius * 2 + 14);
            float mid = radius + 7;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    float dx = x + 0.5f - mid, dy = y + 0.5f - mid, r = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx);
                    if (r > radius)
                    {
                        // Wisps torn off round it.
                        float t = turn / (2 * MathF.PI) * 5 + (r - radius) * 0.05f + 10;
                        t -= MathF.Floor(t);
                        if (r < radius + 7 * t) image[x, y] = new Rgba(196, 222, 255).WithAlpha((byte)(60 + 130 * t));
                    }
                    else if (r > radius - 2) image[x, y] = new Rgba(240, 250, 255);
                    else if (r > radius - 3) image[x, y] = Deep.WithAlpha(200);
                    else
                    {
                        float ripple = r / 7f - MathF.Floor(r / 7f);
                        image[x, y] = new Rgba(196, 226, 255).WithAlpha((byte)(ripple < 0.16f ? 150 : 72));
                    }
                }
            return image;
        }

        // The storm closing on all of the hall but its eye, `eye` pixels wide each way, a quarter of it at a time
        // (CrownBallroomArt.Sweep), its corner at the middle of the eye.
        public static PixelImage Close(int eye, int quarter)
        {
            var image = new PixelImage(Reach, Reach);
            bool right = quarter == 0 || quarter == 3, up = quarter < 2;
            for (int y = 0; y < Reach; y++)
                for (int x = 0; x < Reach; x++)
                {
                    float wx = right ? x + 0.5f : x + 0.5f - Reach, wy = up ? Reach - y - 0.5f : -y - 0.5f, r = MathF.Sqrt(wx * wx + wy * wy);
                    if (r < eye || r > Reach) continue;
                    if (r < eye + 3)
                    {
                        image[x, y] = Core;
                        continue;
                    }
                    float turn = MathF.Atan2(wy, wx);
                    float v = 0.95f * CrownBallroomArt.Swirl(r, turn, 13, 611, 0.011f) + 0.2f * CrownBallroomArt.Grain(x, y);
                    // Lightning down through it, crooked, a dozen ways.
                    float ways = turn / (2 * MathF.PI) * 12 + 0.32f * (PixelNoise.Value((int)(r / 11), (int)MathF.Floor(turn / (2 * MathF.PI) * 12 + 0.5f) + 20, 613) - 0.5f) + 0.5f;
                    float off = MathF.Abs(ways - MathF.Floor(ways) - 0.5f) / 12 * 2 * MathF.PI * r;
                    if (off < 1.6f) v = 1;
                    else if (off < 3.4f) v = MathF.Max(v, 0.62f);
                    int at = v > 0.85f ? 4 : v > 0.66f ? 3 : v > 0.42f ? 2 : v > 0.2f ? 1 : 0;
                    image[x, y] = Bolt[at].WithAlpha((byte)(at == 4 ? 250 : at == 3 ? 235 : at == 2 ? 205 : at == 1 ? 160 : 105));
                }
            return image;
        }

        // The sky over the hall as the storm opens at last: stars in a clear round of it.
        public static PixelImage Sky()
        {
            var image = new PixelImage(SkySize, SkySize);
            const float mid = SkySize / 2f;
            for (int y = 0; y < SkySize; y++)
                for (int x = 0; x < SkySize; x++)
                {
                    float dx = x + 0.5f - mid, dy = y + 0.5f - mid, r = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx);
                    float rim = 110 + 9 * (UltimateArt.Smooth(MathF.Cos(turn) * 4 + 9, MathF.Sin(turn) * 4 + 9, 621) - 0.5f);
                    if (r > rim + 12) continue;
                    if (r > rim) image[x, y] = new Rgba(150, 176, 212).WithAlpha((byte)(210 * (1 - (r - rim) / 12)));
                    else if (r > rim - 3) image[x, y] = new Rgba(236, 244, 255);
                    else
                    {
                        // Deep over the middle and paler to the rim, in four steps; a star here and there, some of them with arms.
                        int step = (int)MathF.Round(r / rim * 3);
                        image[x, y] = new Rgba((byte)(38 + 22 * step), (byte)(62 + 26 * step), (byte)(120 + 26 * step)).WithAlpha(214);
                        for (int i = 0; i < 5; i++)
                        {
                            int sx = x + (i == 1 ? 1 : i == 2 ? -1 : 0), sy = y + (i == 3 ? 1 : i == 4 ? -1 : 0);
                            float star = PixelNoise.Value(sx, sy, 623);
                            if (star > (i == 0 ? 0.994f : 0.9988f)) image[x, y] = i == 0 ? new Rgba(255, 250, 220) : new Rgba(196, 210, 238);
                        }
                    }
                }
            return image;
        }

        // Its name struck out of the dark in three pieces by three strokes of lightning, and all of it joined by the last.
        public static PixelImage Name(NameWords words, int frame)
        {
            var image = new PixelImage(words.Width, words.Height);
            int Piece(int x, int y) => Math.Min(2, (int)(words.Along(x, y) * 3));
            for (int y = 0; y < words.Height; y++)
                for (int x = 0; x < words.Width; x++)
                {
                    float edge = CrownBallroomArt.Edge(x, y, words.Width, words.Height);
                    int piece = Piece(x, y);
                    bool lit = frame == 4 || frame > piece, now = frame == piece + 1 && frame < 4;
                    if (words[x, y])
                    {
                        float down = words.Down(y), into = words.In(x, y);
                        if (!lit) image[x, y] = new Rgba(74, 88, 124).Mix(new Rgba(46, 54, 84), down);
                        else if (now) image[x, y] = into < 1.5f ? new Rgba(214, 232, 255) : new Rgba(255, 255, 250);
                        // The current still in it.
                        else image[x, y] = into < 1.6f ? Mid : down < 0.5f ? Core : Core.Mix(new Rgba(255, 238, 150), (down - 0.5f) * 2);
                        continue;
                    }
                    float off = words.Out(x, y);
                    if (off < 2.6f) image[x, y] = new Rgba(12, 16, 40);
                    else if (lit && off < 4f) image[x, y] = new Rgba(110, 150, 230);
                    else if (lit && off < 7.5f && (x + y & 1) == 0) image[x, y] = Deep.WithAlpha((byte)(190 * edge));
                }
            void Stroke(float x, float y, float toX, float toY, int salt)
            {
                float length = MathF.Max(MathF.Abs(toX - x), MathF.Abs(toY - y));
                bool across = MathF.Abs(toX - x) > MathF.Abs(toY - y);
                for (int i = 0; i <= length; i++)
                {
                    float u = i / length, bend = 0, step = i / 9f, part = step - MathF.Floor(step);
                    if (i > 2 && i < length - 2) bend = 9 * (PixelNoise.Value((int)step, salt, 631) * (1 - part) + PixelNoise.Value((int)step + 1, salt, 631) * part - 0.5f);
                    int at = (int)(x + (toX - x) * u + (across ? 0 : bend)), down = (int)(y + (toY - y) * u + (across ? bend : 0));
                    for (int k = -1; k <= 1; k++)
                    {
                        int px = across ? at : at + k, py = across ? down + k : down;
                        if (!image.Inside(px, py) || words.Out(px, py) < 3 || words[px, py]) continue;
                        image[px, py] = (k == 0 ? Core : Mid).WithAlpha((byte)(255 * CrownBallroomArt.Edge(px, py, words.Width, words.Height)));
                    }
                }
            }
            if (frame >= 1 && frame <= 3)
            {
                float at = words.Width * (frame - 0.5f) / 3;
                Stroke(at + 12, 0, at, words.Height, frame);
            }
            if (frame == 4)
            {
                Stroke(4, words.Bottom + 9, words.Width - 4, words.Bottom + 9, 7);
                Stroke(4, words.Top - 9, words.Width - 4, words.Top - 9, 9);
            }
            return image;
        }
    }
}

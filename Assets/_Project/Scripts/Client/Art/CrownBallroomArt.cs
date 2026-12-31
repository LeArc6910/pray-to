using System;

namespace Game.Client
{
    // The hall the drowned king never let the last dance end in (the crown wraith's procession, WorldView.CrownWraith.Ultimates.cs):
    // a dark polished floor in lozenges with a dance floor let into it in gold, tall windows between gold pilasters, and
    // every candle lit. The same hall with its roof blown off is CrownStormArt's.
    static class CrownBallroomArt
    {
        // Pixels to a tile, and pictures of floor each way (UltimateArt.ChunkSize to a picture).
        const int Tile = 16;
        public const int Chunks = 5;
        public const int WallWidth = 48, WallHeight = 64, StandWidth = 28, StandHeight = 42, LampWidth = 68, LampHeight = 46;
        // Of the picture of a step of the dance: out from the middle to the corners of the hall.
        public const int SweepReach = 288;
        // Where the dance goes round, inside and outside (tiles): the rings let into the floor.
        const float Inner = 3, Outer = 8.4f;
        // Between the lamps over it, four rows of four, none of them over a pillar (tiles).
        public const float LampsApart = 7;

        internal static readonly Rgba[] Gold = { new Rgba(74, 40, 6), new Rgba(168, 104, 14), new Rgba(240, 180, 36), new Rgba(255, 228, 92), new Rgba(255, 252, 204) };
        public static readonly Rgba Beyond = new Rgba(20, 8, 14);

        internal static float Grain(int x, int y) => (((x & 1) * 2 + (x + y & 1)) / 3f - 0.5f) * 0.6f;
        internal static float Edge(int x, int y, int width, int height) => MathF.Min(1, MathF.Min(MathF.Min(x, width - 1 - x) / 24f, MathF.Min(y, height - 1 - y) / 11f));

        // How light a lozenge of the floor is, -1 in the joint between two.
        internal static float Lozenge(float wx, float wy, out int cell)
        {
            const float side = 30;
            float u = (wx + wy * 1.35f) / side, v = (wx - wy * 1.35f) / side, fu = u - MathF.Floor(u), fv = v - MathF.Floor(v);
            int a = (int)MathF.Floor(u), b = (int)MathF.Floor(v);
            cell = a * 57 + b * 131;
            if (MathF.Min(fu, fv) < 0.045f) return -1;
            return ((a + b & 1) == 0 ? 0.34f : 0.62f) + 0.14f * (PixelNoise.Value(a + 90, b + 90, 501) - 0.5f) + (MathF.Min(1 - fu, 1 - fv) < 0.05f ? 0.13f : 0);
        }

        // Gold let into the floor: 0 none, up to 1.
        internal static float Inlay(float wx, float wy)
        {
            float r = MathF.Sqrt(wx * wx + wy * wy) / Tile, turn = MathF.Atan2(wy, wx) * 180 / MathF.PI;
            float on = 0;
            void Ring(float at, float thick, float light) { if (MathF.Abs(r - at) < thick) on = MathF.Max(on, light); }
            Ring(Inner, 0.07f, 0.9f);
            Ring(Inner - 0.28f, 0.035f, 0.5f);
            Ring(Outer, 0.08f, 0.9f);
            Ring(Outer + 0.32f, 0.035f, 0.5f);
            // A star of twelve in the middle, and a point between the rings for each of the twelve.
            float twelfth = MathF.Abs((turn + 375) % 30 - 15), ray = 2.4f * (1 - twelfth / 15);
            if (r < 2.5f && r > 0.35f && MathF.Abs(r - (0.7f + ray * 0.72f)) < 0.07f) on = MathF.Max(on, 0.75f);
            if (r < 0.32f) on = MathF.Max(on, 0.6f);
            float across = twelfth * MathF.PI / 180 * r;
            if (r > 4.3f && r < 7.3f && across < 0.2f * (1 - MathF.Abs(r - 5.8f) / 1.5f) && across > 0.2f * (1 - MathF.Abs(r - 5.8f) / 1.5f) - 0.09f) on = MathF.Max(on, 0.6f);
            return on;
        }

        // The floor of it, a picture of UltimateArt.ChunkSize: (cx, cy) from -2 to 2, down.
        public static PixelImage Floor(int cx, int cy)
        {
            const int size = UltimateArt.ChunkSize;
            var image = new PixelImage(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int px = cx * size - size / 2 + x, py = cy * size - size / 2 + y;
                    float wx = px + 0.5f, wy = py + 0.5f, r = MathF.Sqrt(wx * wx + wy * wy) / Tile;
                    float light = Lozenge(wx, wy, out _), far = MathF.Max(MathF.Abs(wx), MathF.Abs(wy)) / Tile;
                    // Lamps over it: a pool under each, and their flames drawn down the polish in broken lines.
                    float pool = 0, glint = 0;
                    for (int i = 0; i < 16; i++)
                    {
                        float dx = wx - ((i & 3) - 1.5f) * LampsApart * Tile, dy = wy - ((i >> 2) - 1.5f) * LampsApart * Tile;
                        pool = MathF.Max(pool, 1 - MathF.Sqrt(dx * dx + dy * dy * 1.5f) / (4.3f * Tile));
                        for (int k = -1; k <= 1; k++)
                        {
                            float off = MathF.Abs(dx - k * 19 - 2.5f * PixelNoise.Value(k + 4, py / 3 + 400, 503 + i)), down = MathF.Abs(dy - 6) / (k == 0 ? 40 : 28);
                            if (down < 1 && off < 1.8f * (1 - down) + 0.5f && PixelNoise.Value(i * 7 + k + 9, py / 2 + 400, 505) > 0.25f + 0.5f * down) glint = MathF.Max(glint, 0.6f * (1 - down));
                        }
                    }
                    pool = MathF.Max(0, pool);
                    if (light < 0)
                    {
                        image[x, y] = new Rgba(30, 24, 30).Mix(new Rgba(104, 72, 40), 0.5f * pool);
                        light = 0.1f;
                    }
                    else
                    {
                        float at = light + 0.08f * (UltimateArt.Smooth(px * 0.05f + 60, py * 0.05f + 60, 507) - 0.5f) + 0.1f * Grain(px & 1, py & 1);
                        image[x, y] = new Rgba(22, 18, 30).Mix(new Rgba(148, 124, 92), MathF.Max(0, MathF.Min(1, MathF.Round(at * 6) / 6))).Mix(new Rgba(228, 164, 78), MathF.Round((0.44f * pool + 0.06f * Grain(px & 1, py & 1)) * 10) / 10 * (pool > 0 ? 1 : 0));
                    }
                    // A runner of wine red along the walls.
                    if (far > 11.7f && far < 12.7f)
                    {
                        bool hem = far < 11.84f || far > 12.56f;
                        image[x, y] = hem ? Gold[1].Scale(0.8f) : new Rgba(74, 16, 26).Mix(new Rgba(104, 26, 34), ((px >> 2) + (py >> 2) & 1) == 0 ? 0.5f : 0);
                    }
                    float inlay = Inlay(wx, wy);
                    if (inlay > 0) image[x, y] = image[x, y].Mix(Gold[2], inlay * (0.42f + 0.3f * pool));
                    if (glint > 0) image[x, y] = image[x, y].Mix(Gold[3], glint * 0.62f);
                }
            return image;
        }

        // A length of the wall behind: 0 a tall window between drapes, 1 a mirror in gold between pilasters.
        public static PixelImage Wall(int kind)
        {
            var image = new PixelImage(WallWidth, WallHeight);
            for (int y = 0; y < WallHeight; y++)
                for (int x = 0; x < WallWidth; x++)
                {
                    float mid = MathF.Abs(x - 23.5f);
                    // Panelled in dark red, a gold moulding over it and a skirting under it.
                    var c = new Rgba(58, 20, 28).Mix(new Rgba(38, 14, 24), (y & 7) == 0 ? 0.6f : 0.1f * (x & 1));
                    if (y < 7) c = y == 0 || y == 6 ? Gold[1] : y == 3 ? Gold[2] : Gold[0].Mix(Gold[1], 0.35f);
                    if (y > 57) c = y == 58 ? Gold[1] : new Rgba(34, 16, 20);
                    float arch = y < 24 ? MathF.Sqrt(MathF.Max(0, 196 - (24 - y) * (24 - y))) : 14;
                    if (kind == 0 && y > 9 && y < 56 && mid < arch + 2)
                    {
                        if (mid > arch - 0.5f) c = Gold[2].Mix(Gold[1], x > 24 ? 0.7f : 0);
                        else
                        {
                            // Night behind it, and a low moon.
                            c = new Rgba(22, 32, 62).Mix(new Rgba(74, 98, 140), MathF.Round(MathF.Max(0, 1 - y / 58f) * 5) / 5 * 0.7f);
                            float dx = x - 28, dy = y - 21;
                            if (dx * dx + dy * dy < 17) c = new Rgba(222, 230, 226);
                            if (mid < 0.8f || (y - 10) % 12 == 0) c = Gold[1].Scale(0.8f);
                            // The drapes, held back below.
                            float drape = y < 40 ? 4 + 5 * MathF.Max(0, 1 - (y - 10) / 26f) : 4 + 3 * (y - 40) / 16f;
                            if (mid > arch - drape) c = new Rgba(128, 24, 36).Mix(new Rgba(66, 10, 24), (x % 3) / 2f);
                            if (mid > arch - drape && y >= 39 && y <= 40) c = Gold[2];
                        }
                    }
                    if (kind == 1)
                    {
                        if (mid > 17 && y > 6 && y < 58)
                        {
                            // A pilaster at each side, fluted.
                            c = (x % 3) == 0 ? Gold[0] : Gold[1].Mix(Gold[2], x % 3 == 1 ? 0.35f : 0);
                            if (y < 12 || y > 53) c = Gold[2].Mix(Gold[1], (y & 1) * 0.6f);
                        }
                        else if (mid < 13 && y > 12 && y < 52)
                        {
                            bool frame = mid > 11 || y < 15 || y > 49;
                            c = frame ? Gold[2].Mix(Gold[1], x + y & 1) : new Rgba(82, 52, 44).Mix(new Rgba(196, 140, 70), (x + y) % 23 < 4 ? 0.65f : 0.1f);
                        }
                    }
                    image[x, y] = c;
                }
            return image;
        }

        static void Flame(PixelImage image, int x, int y, int frame)
        {
            int lean = frame == 0 ? 0 : 1;
            image[x, y] = Gold[4];
            image[x, y - 1] = Gold[4];
            image[x - 1, y] = image[x + 1, y] = Gold[2];
            image[x + lean, y - 2] = Gold[3];
            image[x - 1 + lean, y - 1] = Gold[3];
            image[x + lean, y - 3] = Gold[2].WithAlpha(210);
            for (int j = -6; j <= 4; j++)
                for (int i = -6; i <= 6; i++)
                    if (!image.IsSet(x + i, y + j) && i * i + j * j < 34 && (i * i + j * j < 14 || (x + i + y + j & 1) == 0)) image[x + i, y + j] = Gold[2].WithAlpha(46);
        }

        static void Bar(PixelImage image, int x, int y, int wide, int high)
        {
            for (int j = 0; j < high; j++)
                for (int i = 0; i < wide; i++) image[x + i, y + j] = wide > 1 && i == 0 || wide == 1 ? Gold[2] : i == wide - 1 ? Gold[0] : Gold[1];
        }

        // A stand of three candles on the floor; frame 0 and 1 burning, 2 out.
        public static PixelImage Stand(int frame)
        {
            var image = new PixelImage(StandWidth, StandHeight);
            Bar(image, 13, 17, 3, 21);
            Bar(image, 8, 38, 13, 2);
            Bar(image, 10, 36, 9, 2);
            Bar(image, 12, 26, 5, 2);
            foreach (int x in new[] { 5, 14, 23 })
            {
                int top = x == 14 ? 13 : 16;
                for (int i = Math.Min(x, 14); i <= Math.Max(x, 14); i++) image[i, 21 + (Math.Abs(i - 14) < 5 ? 1 : 0)] = Gold[1];
                Bar(image, x - 2, top + 4, 5, 1);
                for (int y = top - 3; y < top + 4; y++)
                {
                    image[x, y] = new Rgba(238, 226, 196);
                    image[x + 1, y] = new Rgba(184, 160, 128);
                }
                if (frame < 2) Flame(image, x, top - 5, (frame + x) & 1);
                else image[x, top - 4] = new Rgba(60, 44, 44);
            }
            return image;
        }

        // A lamp of seven candles hung over the hall; frames as the stand's.
        public static PixelImage Lamp(int frame)
        {
            var image = new PixelImage(LampWidth, LampHeight);
            for (int y = 0; y < 18; y++) image[33 + (y >> 1 & 1), y] = (y & 1) == 0 ? Gold[1] : Gold[0];
            Bar(image, 31, 16, 6, 5);
            Bar(image, 32, 21, 4, 12);
            for (int i = 0; i < 7; i++)
            {
                int x = 7 + i * 9, drop = (int)(9 * (1 - MathF.Pow((i - 3) / 3f, 2)));
                int cup = 26 + drop / 2;
                // Its arm, down from the stem and up to the cup.
                for (int k = 0; k <= 12; k++)
                {
                    float u = k / 12f;
                    image[(int)MathF.Round(34 + (x - 34) * u), (int)MathF.Round(29 + (cup - 29) * u + 5 * MathF.Sin(u * MathF.PI))] = u < 0.5f ? Gold[1] : Gold[2];
                }
                Bar(image, x - 2, cup, 5, 1);
                for (int y = cup - 5; y < cup; y++) image[x, y] = new Rgba(238, 226, 196);
                if (frame < 2) Flame(image, x, cup - 7, (frame + i) & 1);
                // Crystal under it.
                image[x, cup + 2] = new Rgba(236, 224, 190);
                image[x, cup + 4] = new Rgba(196, 160, 96);
            }
            image[33, 35] = image[34, 35] = Gold[3];
            image[33, 37] = image[34, 39] = new Rgba(236, 224, 190);
            return image;
        }

        // Skirts and gold thrown round in rings, one beside the other, each brightest where it is going: how much at a
        // point r pixels out and so far round (radians).
        internal static float Swirl(float r, float turn, float thick, int salt, float twist)
        {
            int band = (int)(r / thick);
            float off = MathF.Abs(r / thick - band - 0.5f) * 2, own = PixelNoise.Value(band, 1, salt), round = (turn + r * twist) / (2 * MathF.PI) + own;
            int arcs = 2 + band / 5;
            float t = round * arcs + own * 3;
            t -= MathF.Floor(t);
            float bright = MathF.Max(0, (t - 0.25f - 0.3f * PixelNoise.Value(band, 2, salt)) / 0.55f);
            return bright > 1 ? MathF.Max(0, 1 - (bright - 1) * 6) * (1 - off * 0.6f) : bright * MathF.Max(0, 1 - off * (1.5f - 0.7f * bright));
        }

        // A step of the dance as it lands, over all of the floor but what lies within `gap` degrees about +x between the
        // two rings: a quarter of it at a time (0 up right, 1 up left, 2 down left, 3 down right), its corner at the middle.
        public static PixelImage Sweep(int gap, int quarter)
        {
            var image = new PixelImage(SweepReach, SweepReach);
            bool right = quarter == 0 || quarter == 3, up = quarter < 2;
            for (int y = 0; y < SweepReach; y++)
                for (int x = 0; x < SweepReach; x++)
                {
                    float wx = right ? x + 0.5f : x + 0.5f - SweepReach, wy = up ? SweepReach - y - 0.5f : -y - 0.5f, r = MathF.Sqrt(wx * wx + wy * wy);
                    if (r > SweepReach) continue;
                    float turn = MathF.Atan2(wy, wx), tiles = r / Tile;
                    bool between = tiles > Inner && tiles < Outer;
                    // Where they are spared, and the hem of it lit.
                    if (between && right)
                    {
                        float past = MathF.Abs(turn) * 180 / MathF.PI - gap / 2f;
                        if (past < 0) continue;
                        if (past * MathF.PI / 180 * r < 2.2f)
                        {
                            image[x, y] = Gold[4];
                            continue;
                        }
                    }
                    if (MathF.Abs(tiles - Inner) < 0.09f || MathF.Abs(tiles - Outer) < 0.09f)
                    {
                        image[x, y] = Gold[3].WithAlpha(230);
                        continue;
                    }
                    float v = Swirl(r, turn, between ? 11 : 8, between ? 521 : 523, 0.004f) * (between ? 1.1f : 0.85f) + 0.16f * Grain(x, y), faded = tiles > 12 ? 0.75f : 1;
                    // The one bright crest runs on ahead of this (CrownBallroom.Crest); behind it the skirts are only short
                    // dashes of gold dust along the way they went.
                    bool dust = PixelNoise.Value((int)(r / 2), (int)MathF.Floor((turn + r * 0.004f) * r / 9) + 400, 525) < 0.55f * v - 0.06f;
                    if (dust) image[x, y] = (v > 0.7f ? Gold[3] : Gold[2]).WithAlpha((byte)(225 * faded));
                    else image[x, y] = Gold[1].WithAlpha((byte)((v > 0.3f ? 104 : 70) * faded));
                }
            return image;
        }

        // Where the crowned pair dances, spared by the step to come: that same piece of floor about +x, lit, its left edge
        // at the middle of the hall.
        public const int SpareWidth = 138, SpareHeight = 136;
        public static PixelImage Spare(int gap)
        {
            var image = new PixelImage(SpareWidth, SpareHeight);
            for (int y = 0; y < SpareHeight; y++)
                for (int x = 0; x < SpareWidth; x++)
                {
                    float wx = x + 0.5f, wy = SpareHeight / 2f - y - 0.5f, r = MathF.Sqrt(wx * wx + wy * wy), past = (gap / 2f - MathF.Abs(MathF.Atan2(wy, wx)) * 180 / MathF.PI) * MathF.PI / 180 * r;
                    float rim = MathF.Min(past, MathF.Min(r - Inner * Tile, Outer * Tile - r));
                    // A dark line outside it where the danger is, then its own: pearl, never the gold of a blow.
                    if (rim < -2) continue;
                    if (rim < 0) image[x, y] = new Rgba(74, 8, 16);
                    else if (rim < 2) image[x, y] = new Rgba(250, 252, 246);
                    else if (rim < 3) image[x, y] = new Rgba(12, 44, 50).WithAlpha(210);
                    else
                    {
                        // The hems of the two that dance there, row on row, swung the way they go round.
                        float turn = MathF.Atan2(wy, wx);
                        int row = (int)(r / 17), folds = 14 + row * 5;
                        float u = turn / (2 * MathF.PI) * folds + r * 0.018f + 50, fold = u - MathF.Floor(u), hem = row * 17 + 7 + 7 * MathF.Sin(fold * MathF.PI);
                        bool on = MathF.Abs(r - hem) < 0.8f, falls = r < hem && r > hem - 7 && MathF.Min(fold, 1 - fold) * 2 * MathF.PI * r / folds < 0.7f;
                        image[x, y] = on ? new Rgba(214, 246, 236).WithAlpha(150) : falls ? new Rgba(150, 214, 206).WithAlpha(105) : new Rgba(120, 196, 190).WithAlpha((byte)(r < hem ? 62 : 40));
                    }
                }
            return image;
        }

        // Its name in gold leaf, laid on in the time of a waltz: a long and two short, then the light across it.
        public static PixelImage Name(NameWords words, int frame)
        {
            var image = new PixelImage(words.Width, words.Height);
            for (int y = 0; y < words.Height; y++)
                for (int x = 0; x < words.Width; x++)
                {
                    float edge = Edge(x, y, words.Width, words.Height);
                    if (words[x, y])
                    {
                        // Leaves of it, torn, each half over the next.
                        int row = (y + 40) / 9, tear = (int)(3 * PixelNoise.Value(x / 3, row, 541)), at = (x + row * 5 + tear) / 13;
                        float own = PixelNoise.Value(at, row, 543);
                        int comes = own < 0.42f ? 1 : own < 0.72f ? 2 : 3;
                        bool seam = (x + row * 5 + tear) % 13 == 0 || (y + 40) % 9 == 0;
                        float down = words.Down(y), into = words.In(x, y);
                        if (frame < comes) image[x, y] = new Rgba(112, 52, 44).Mix(new Rgba(70, 28, 34), down);
                        else
                        {
                            var leaf = down < 0.36f ? Gold[4].Mix(Gold[3], down / 0.36f) : down < 0.72f ? Gold[3].Mix(Gold[2], (down - 0.36f) / 0.36f) : Gold[2].Mix(new Rgba(206, 134, 24), (down - 0.72f) / 0.28f);
                            if (seam) leaf = leaf.Mix(Gold[1], frame == 4 ? 0.22f : 0.5f);
                            if (frame == comes && frame < 4) leaf = leaf.Mix(Gold[4], 0.6f);
                            if (frame == 4 && into < 1.6f && down < 0.5f) leaf = Gold[4];
                            image[x, y] = leaf;
                        }
                        continue;
                    }
                    float off = words.Out(x, y);
                    if (off < 2.6f) image[x, y] = new Rgba(44, 12, 18);
                    else if (off < 3.7f && frame == 4) image[x, y] = Gold[1];
                    // Crumbs of the leaf still in the air.
                    else if (off > 5 && frame > 0)
                    {
                        int cell = 11, cx = x / cell, cy = (y + frame * 3) / cell, sx = x % cell, sy = (y + frame * 3) % cell;
                        float have = PixelNoise.Value(cx, cy, 545 + (frame > 3 ? 3 : frame));
                        int ox = (int)(7 * PixelNoise.Value(cx, cy, 547)), oy = (int)(7 * PixelNoise.Value(cx, cy, 549));
                        if (have < 0.2f && sx >= ox && sx < ox + 3 && sy >= oy && sy < oy + 2) image[x, y] = Gold[have < 0.08f ? 3 : 2].WithAlpha((byte)(230 * edge));
                    }
                }
            return image;
        }
    }
}

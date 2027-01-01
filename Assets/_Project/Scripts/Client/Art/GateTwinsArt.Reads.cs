using System;

namespace Game.Client
{
    // The small pictures that tell the twins' blows apart (Docs/EffectReview/gate_twins.md, WorldView.GateTwins.Reads.cs):
    // where a rush starts and ends, the head of a lance, what is left low on the floor for the next mark to be read over,
    // the foot a mirror grows from, the ends and knots of the cord, and the shards a reflection comes apart into.
    static partial class GateTwinsArt
    {
        static readonly Rgba FrostInk = new Rgba(12, 30, 70), EmberInk = new Rgba(44, 10, 8);
        static Rgba Ink(bool ember) => ember ? EmberInk : FrostInk;

        // A grain of frost or an ember.
        public static PixelImage Mote(bool ember)
        {
            var image = new PixelImage(5, 5);
            image[2, 1] = image[1, 2] = image[3, 2] = image[2, 3] = Plain(ember);
            image[2, 2] = Rgba.White.Mix(Bright(ember), 0.4f);
            if (ember) image[2, 0] = Deep(true);
            else image[0, 2] = image[4, 2] = image[2, 0] = image[2, 4] = Bright(false);
            return image;
        }

        // From a knight's feet the way it will go: barbed for ice, licking for fire, thin at its far end.
        public const int StreakHeight = 11;

        public static PixelImage Streak(bool ember, int length)
        {
            var image = new PixelImage(length, StreakHeight);
            const int mid = StreakHeight / 2;
            for (int x = 1; x < length - 1; x++)
            {
                float u = x / (float)(length - 1), half = 2.4f * (1 - u) + 0.5f;
                float sway = ember ? 1.2f * (float)Math.Sin(x * 0.55f) * u : 0;
                for (int y = 1; y < StreakHeight - 1; y++)
                {
                    float d = Math.Abs(y - mid - sway);
                    if (d > half) continue;
                    image[x, y] = d < half * 0.4f ? Rgba.White.Mix(Bright(ember), 0.5f) : d < half * 0.75f ? Bright(ember) : Plain(ember);
                }
                if (ember || x % 9 != 4) continue;
                for (int k = 1; k <= 3; k++)
                {
                    image[x - k, Round(mid - half - k + 0.5f)] = Bright(false);
                    image[x - k, Round(mid + half + k - 0.5f)] = Plain(false);
                }
            }
            return image.Outlined(Ink(ember));
        }

        // The lance let go: a heavy head, its point to the right, and a tail that is gone in splinters.
        public const int FlyWidth = 76, FlyHeight = 23;

        public static PixelImage Flying(bool ember)
        {
            var image = new PixelImage(FlyWidth, FlyHeight);
            const int mid = FlyHeight / 2, neck = 46;
            for (int x = 1; x < FlyWidth - 1; x++)
            {
                float half = x >= neck ? 8.6f * (float)Math.Pow((FlyWidth - 1 - x) / (float)(FlyWidth - 1 - neck), ember ? 0.7 : 1) : x > neck - 6 ? 8.6f - (neck - x) * 1.2f : 2.6f * x / neck;
                float sway = ember && x < neck ? 1.6f * (float)Math.Sin(x * 0.4f) : 0;
                for (int y = 1; y < FlyHeight - 1; y++)
                {
                    float d = y - mid - sway;
                    if (Math.Abs(d) > half) continue;
                    if (x < neck - 6 && PixelNoise.Value(x / 3, y, 953) > 0.35f + x / 60f) continue;
                    image[x, y] = Math.Abs(d) < 0.9f ? Rgba.White : d < 0 ? d < -half * 0.6f ? Plain(ember) : Bright(ember) : d < half * 0.55f ? Plain(ember) : Deep(ember);
                }
            }
            return image.Outlined(Ink(ember));
        }

        // A thin scale off its tail: a sliver of ice, or a curl of ash with a hot edge.
        public const int Scales = 3;

        public static PixelImage Scale(bool ember, int kind)
        {
            var image = new PixelImage(9, 9);
            int long_ = 3 + kind;
            for (int k = 0; k < long_; k++)
            {
                int x = 2 + k, y = kind == 1 ? 5 - k / 2 : 6 - k;
                image[x, y] = k == long_ - 1 ? Rgba.White : Bright(ember);
                image[x, y + 1] = ember && k < 2 ? new Rgba(96, 60, 54) : Plain(ember);
            }
            return image.Outlined(Ink(ember));
        }

        // What is left of a blade or a plume once another mark waits: its foot, low on the floor. The same frame as the
        // whole, so the two stand on one spot.
        public static PixelImage Stump(bool ember, int variant)
        {
            const int high = 9;
            var whole = ember ? Plume(variant, 6) : Blade(variant, 5);
            var image = new PixelImage(BladeWidth, BladeHeight);
            for (int y = BladeHeight - high; y < BladeHeight; y++)
                for (int x = 0; x < BladeWidth; x++)
                {
                    int top = BladeHeight - high + (int)(4 * PixelNoise.Value(x / 2, variant, 957));
                    var c = whole[x, y];
                    if (y >= top && c.A > 0) image[x, y] = c.Mix(Deep(ember), 0.35f).WithAlpha(c.A * 3 / 4);
                }
            return image;
        }

        // The end of a pass, closed: a bar across it with its corners turned back.
        public static PixelImage EndBar(bool ember, int across)
        {
            var image = new PixelImage(9, across);
            for (int y = 0; y < across; y++)
            {
                image[6, y] = Bright(ember);
                image[7, y] = Plain(ember);
            }
            for (int x = 1; x < 7; x++)
            {
                image[x, 1] = image[x, across - 2] = Bright(ember);
                image[x, 2] = image[x, across - 3] = Ink(ember);
            }
            return image;
        }

        // Where the next pass sets out and which way: two arrowheads, one behind the other.
        public static PixelImage Start(bool ember)
        {
            var image = new PixelImage(19, 21);
            for (int part = 0; part < 2; part++)
                for (int k = 0; k < 9; k++)
                    for (int t = 0; t < 2; t++)
                    {
                        int x = 9 + part * 7 - k + t;
                        image[x, 10 - k] = image[x, 10 + k] = part == 1 ? Rgba.White.Mix(Bright(ember), 0.4f) : Plain(ember);
                    }
            return image.Outlined(Ink(ember));
        }

        // How far one sword goes, in its own colour: a broken line round its wedge (to the right).
        public static PixelImage Reach(bool ember, int radius, int degrees)
        {
            int size = radius * 2 + 3;
            var image = new PixelImage(size, size);
            double half = degrees / 2.0 * Math.PI / 180, mid = size / 2.0;
            void Dot(double r, double a, double run)
            {
                if ((int)(run / 5) % 2 != 0) return;
                int x = (int)Math.Floor(mid + Math.Cos(a) * r), y = (int)Math.Floor(mid + Math.Sin(a) * r);
                image[x, y] = Bright(ember);
                if (image[x, y + 1].A == 0) image[x, y + 1] = Deep(ember);
            }
            for (double a = -half; a <= half; a += 0.7 / radius) Dot(radius - 4, a, (a + half) * radius);
            for (double r = 20; r < radius - 4; r += 0.7)
            {
                Dot(r, -half + 4 / r, r);
                Dot(r, half - 4 / r, r);
            }
            return image;
        }

        // Where the two colours meet: a short upright seam, ice on its left and fire on its right.
        public static PixelImage MeetSeam()
        {
            var image = new PixelImage(9, 46);
            for (int y = 1; y < 45; y++)
            {
                float half = 3.4f * (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow((y - 22.5) / 22, 2)));
                int bend = (int)(2.2f * PixelNoise.Value(0, y / 4, 961)) - 1;
                for (int x = -4; x <= 4; x++)
                {
                    if (Math.Abs(x) > half) continue;
                    image[4 + x, y] = x == bend ? Rgba.White : x < bend ? (x < -2 ? Plain(false) : Bright(false)) : x > 2 ? Plain(true) : Bright(true);
                }
            }
            return image.Outlined(new Rgba(14, 12, 24));
        }

        // The foot a mirror grows from: a thin blue stand on the floor, seen aslant.
        public static PixelImage MirrorFoot()
        {
            const int w = 27, h = 13;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - (w - 1) / 2f) / ((w - 1) / 2f), dy = (y - (h - 1) / 2f) / ((h - 1) / 2f), d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d > 1.02f) continue;
                    bool cut = Math.Abs(dx) < 0.1f;
                    if (d > 0.84f) image[x, y] = cut ? Rgba.White : Bright(false);
                    else if (d > 0.62f) image[x, y] = FrostInk;
                    else if (d > 0.44f) image[x, y] = Plain(false);
                    else if (d < 0.2f) image[x, y] = Rgba.White;
                }
            return image;
        }

        // A bar of light crossing a mirror's face.
        public static PixelImage Glint(bool ember)
        {
            var image = new PixelImage(9, 19);
            for (int y = 0; y < 19; y++)
                for (int k = 0; k < 3; k++) image[k + (18 - y) / 3, y] = k == 1 ? Rgba.White.Mix(Bright(ember), 0.4f) : Plain(ember).WithAlpha(210);
            return image;
        }

        // ---- The cord's ends: a ring of ice at the one's waist, a ring of iron red with heat at the other's, and the knot
        // it is tied with. ----

        public static PixelImage CordRing(bool ember, int frame)
        {
            const int s = 19;
            var image = new PixelImage(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x - 9, dy = y - 9, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d < 4.6f || d > 7.8f) continue;
                    double turn = Math.Atan2(dy, dx) / (2 * Math.PI) + 1;
                    if (ember)
                    {
                        // Iron, and the heat running round it.
                        float heat = 0.5f + 0.5f * (float)Math.Cos((turn - frame / 4.0) * 2 * Math.PI);
                        image[x, y] = d > 7 ? new Rgba(70, 40, 38) : d < 5.4f ? new Rgba(96, 40, 24) : Deep(true).Mix(Bright(true), heat * 0.85f);
                    }
                    else image[x, y] = d > 7 ? Plain(false) : d < 5.4f ? Deep(false) : (int)(turn * 8 + frame * 0.5) % 2 == 0 ? Rgba.White : Bright(false);
                }
            if (!ember)
                for (int i = 0; i < 4; i++)
                {
                    double a = i * Math.PI / 2 + Math.PI / 4;
                    image[9 + Round((float)Math.Cos(a) * 8.6f), 9 + Round((float)Math.Sin(a) * 8.6f)] = Bright(false);
                }
            return image.Outlined(Ink(ember));
        }

        public static PixelImage Knot(bool lit)
        {
            var image = new PixelImage(13, 13);
            for (int y = 0; y < 13; y++)
                for (int x = 0; x < 13; x++)
                {
                    float dx = x - 6, dy = y - 6, d = Math.Abs(dx) + Math.Abs(dy);
                    if (d > 5) continue;
                    bool fire = dx + dy > 0;
                    image[x, y] = lit && d < 3 ? Rgba.White : Math.Abs(dx - dy) < 1 ? Ink(fire) : Math.Abs(dx + dy) < 1 ? Rgba.White : d > 3 ? Plain(fire) : Bright(fire);
                }
            return image.Outlined(new Rgba(12, 10, 20));
        }

        // Two thin threads, white and orange, wound loosely: where the cord will go before there is one.
        public const int WeaveWidth = 96;

        public static PixelImage Weave()
        {
            var image = new PixelImage(WeaveWidth, 11);
            for (int pass = 0; pass < 2; pass++)
                for (int x = 0; x < WeaveWidth; x++)
                    for (int strand = 0; strand < 2; strand++)
                    {
                        double a = x / 24.0 * 2 * Math.PI + strand * Math.PI;
                        if (Math.Cos(a) >= 0 != (pass == 1)) continue;
                        int y = 5 + Round((float)Math.Sin(a) * 3);
                        var tone = strand == 0 ? new Rgba(240, 248, 255) : Plain(true);
                        image[x, y] = pass == 1 ? tone : tone.Scale(0.6f);
                        if (image[x, y + 1].A == 0) image[x, y + 1] = new Rgba(20, 14, 26, 200);
                    }
            return image;
        }

        // ---- Feet ----

        // One foot of a pair, the other half of it wanting.
        public static PixelImage HalfPrint(bool ember, bool right, bool whole = false)
        {
            const int w = 14, h = 24;
            var image = new PixelImage(w, h);
            void Oval(float cx, float cy, float rx, float ry)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = (x - cx) / rx, dy = (y - cy) / ry, d = dx * dx + dy * dy;
                        if (d > 1) continue;
                        image[x, y] = d > 0.62f ? Bright(ember) : Plain(ember).Mix(Deep(ember), 0.45f);
                    }
            }
            Oval(7, 8, 4.4f, 6.4f);
            Oval(7, 19, 3.2f, 3.2f);
            for (int y = 0; y < h && !whole; y++)
                for (int x = 0; x < w; x++)
                    if (right ? x < 7 : x >= 7) image[x, y] = Rgba.Clear;
            return image.Outlined(Ink(ember));
        }

        // What spreads over a half of the hall as it comes: a small flake, or a coal with its spark.
        public static PixelImage Spread(bool ember, int kind)
        {
            var image = new PixelImage(13, 13);
            if (ember)
            {
                for (int k = 0; k < 3; k++)
                {
                    int x = 2 + (kind * 3 + k * 4) % 9, y = 3 + (kind * 5 + k * 3) % 7;
                    image[x, y] = Bright(true);
                    image[x + 1, y] = image[x, y + 1] = Plain(true);
                    image[x + 1, y + 1] = Deep(true);
                }
                return image.Outlined(EmberInk);
            }
            int arm = 3 + kind % 2 * 2;
            for (int k = -arm; k <= arm; k++) image[6, 6 + k] = image[6 + k, 6] = Bright(false);
            for (int k = -arm + 1; k < arm; k++) image[6 + k, 6 + k] = image[6 + k, 6 - k] = Plain(false);
            image[6, 6] = Rgba.White;
            return image.Outlined(FrostInk);
        }

        // Red ash where fire has come up against ice.
        public static PixelImage Ash(int kind)
        {
            var image = new PixelImage(7, 7);
            for (int y = 1; y < 6; y++)
                for (int x = 1; x < 6; x++)
                    if (PixelNoise.Value(x, y, 967 + kind) > 0.45f) image[x, y] = PixelNoise.Value(x, y, 971 + kind) > 0.7f ? new Rgba(236, 84, 34) : new Rgba(132, 34, 26);
            return image;
        }

        // ---- The floor a blow has cracked ----

        const int JointSeed = 71;

        // Along the joints of the tiles only, thin; its rim going cold; nothing where the floor is not (closed, by tile from
        // (left, low), tilesWide to a row). worldX, worldY: the hazard's own place. Which joints crack goes by the tile, never by
        // the blow: blows that fall on one another would each fill what the last left whole, until the floor is a grid.
        public static void FloorScar(HazardField field, float worldX, float worldY, bool ember, int seed, bool[] closed, int left, int low, int tilesWide, bool joints, byte[] buffer, bool rimmed = true)
        {
            int w = field.Width, h = field.Height;
            Array.Clear(buffer, 0, w * h * 4);
            var rim = ember ? new Rgba(92, 84, 90) : new Rgba(120, 138, 160);
            var crack = ember ? new Rgba(206, 88, 26) : new Rgba(150, 192, 222);
            float per = field.Scale / 16f;
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                float wy = worldY + (field.OriginY - y - 0.5f) * per;
                int ty = (int)Math.Floor(wy);
                float fy = wy - ty;
                for (int x = 0; x < w; x++)
                {
                    int depth = field.Depth[y * w + x];
                    if (depth < 3) continue;
                    float wx = worldX + (x + 0.5f - field.OriginX) * per;
                    int tx = (int)Math.Floor(wx);
                    int tile = (ty - low) * tilesWide + tx - left;
                    if (tile < 0 || tile >= closed.Length || closed[tile]) continue;
                    float fx = wx - tx;
                    if (joints && (fx < per && PixelNoise.Value(tx, ty, JointSeed) > 0.68f || fy < per && PixelNoise.Value(tx, ty, JointSeed + 1) > 0.68f))
                        HazardArt.Put(buffer, row + x * 4, crack, per > 0.1f ? 0.38f : 0.55f);
                    else if (rimmed && depth < 5 + 3 * PixelNoise.Value(x >> 2, y >> 2, seed + 2)) HazardArt.Put(buffer, row + x * 4, rim, 0.3f);
                }
            }
        }
    }
}

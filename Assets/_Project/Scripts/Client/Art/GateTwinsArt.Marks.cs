using System;

namespace Game.Client
{
    // The two colours of the pair of the gate (Docs/BossRework.md 4.2): the floor their blows leave rimed or in embers,
    // the brand a player bears, and what stands up out of the floor where a blow falls: blades of ice, plumes of fire,
    // the thrown lance, and the leaves of the black door. A flake and a flame differ in shape as well as in colour.
    static partial class GateTwinsArt
    {
        public const int TintVariants = 6, TintFrames = 4;

        // A tile of their floor, thin enough for the joints of the flags under it to show and for the marks laid over it to
        // be read. mask: which neighbours are the same (1 right, 2 up, 4 left, 8 down).
        public static PixelImage TintTile(bool ember, int mask, int variant, int frame)
        {
            const int S = TileArt.Size;
            var image = new PixelImage(S, S);
            // A tile of embers on its own, cooling: what falls off it first is its corners (WorldView.EmberVariant).
            bool cooled = ember && variant >= PlagueMarshalArt.RotVariants;
            if (cooled) variant -= PlagueMarshalArt.RotVariants;
            // Each corner of embers is gone by its own measure, so that tiles laid at even steps are not one square again and
            // again.
            float Corner(int x, int y) => !ember ? 6 : 3.5f + (cooled ? 3.5f : 0) + 5 * PixelNoise.Value((x < S / 2 ? 0 : 1) + (y < S / 2 ? 0 : 2), variant, 919);
            float Depth(int x, int y)
            {
                float right = (mask & 1) != 0 ? 99 : S - 1 - x, up = (mask & 2) != 0 ? 99 : y, left = (mask & 4) != 0 ? 99 : x, down = (mask & 8) != 0 ? 99 : S - 1 - y;
                float a = Math.Min(right, left), b = Math.Min(up, down), c = Corner(x, y);
                float d = a < c && b < c ? c - (float)Math.Sqrt((c - a) * (c - a) + (c - b) * (c - b)) : Math.Min(a, b);
                // Frost ends in straight cuts, embers in crumbs.
                return d - 0.4f - (ember ? 2.6f * PixelNoise.Value(x / 2, y / 2, 901 + variant) : 2.4f * PixelNoise.Value((x + y) / 4, (x - y + 40) / 4, 907 + variant));
            }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Depth(x, y);
                    if (d < 0) continue;
                    if (ember)
                    {
                        float n = PixelNoise.Value(x / 3, y / 3, 911 + variant);
                        var tone = n < 0.35f ? new Rgba(34, 14, 14) : n < 0.8f ? new Rgba(56, 20, 14) : new Rgba(84, 28, 14);
                        image[x, y] = d < 1 ? new Rgba(74, 64, 66, 150) : x == 0 || y == S - 1 ? new Rgba(20, 10, 12, 200) : tone.WithAlpha(176);
                    }
                    else
                    {
                        float n = PixelNoise.Value((x + y) / 5, (x - y + 40) / 6, 913 + variant);
                        var tone = n < 0.35f ? new Rgba(70, 118, 170) : n < 0.8f ? new Rgba(84, 138, 188) : new Rgba(104, 160, 206);
                        if (d >= 1 && d < 2.2f && Depth(x, y - 1) < 1) tone = new Rgba(170, 206, 228);
                        image[x, y] = d < 1 ? new Rgba(30, 62, 112, 150) : x == 0 || y == S - 1 ? new Rgba(52, 92, 140, 190) : tone.WithAlpha(160);
                    }
                }
            if (ember)
            {
                // Cracks glowing between the coals, breathing.
                float beat = (0.5f + 0.5f * (float)Math.Sin((frame + variant) * Math.PI / 2)) * (cooled ? 0.35f : 1);
                float x = (variant * 5 + 2) % S, y = 0;
                for (int k = 0; k < 22; k++)
                {
                    int px = Round(x), py = Round(y);
                    if (px >= 0 && py >= 0 && px < S && py < S && Depth(px, py) > 1.5f)
                    {
                        image[px, py] = Deep(true).Mix(Plain(true), beat);
                        if (k % 5 == variant % 5) image[px, py] = Plain(true).Mix(Bright(true), beat);
                    }
                    y += 0.75f;
                    x += (PixelNoise.Value(k, variant, 917) - 0.5f) * 2.6f;
                }
                int sx = 3 + variant * 7 % 10, sy = 12 - (frame + variant) % TintFrames * 3;
                if (Depth(sx, 12) > 2 && variant % 2 == 0) image[sx, Math.Max(0, sy)] = Bright(true);
            }
            else
            {
                // A long crack of white across it, and a glint that comes and goes.
                int from = 2 + variant * 3 % 8;
                for (int k = 0; k < 7; k++)
                {
                    int px = from + k, py = 12 - k - (k > 3 ? 1 : 0);
                    if (px < S && Depth(px, py) > 1.5f) image[px, py] = new Rgba(142, 188, 222, 200);
                }
                int gx = 4 + variant * 5 % 8, gy = 4 + variant * 3 % 8;
                if (variant % 3 == 0 && (frame + variant) % TintFrames == 0 && gx > 0 && gy > 0 && Depth(gx, gy) > 2.5f)
                {
                    image[gx, gy] = Rgba.White;
                    image[gx - 1, gy] = image[gx + 1, gy] = image[gx, gy - 1] = image[gx, gy + 1] = Bright(false);
                }
            }
            return image;
        }

        // ---- The brand: a flake of six arms, or a flame of three tongues. ----

        public const int BrandSize = 15, BrandFrames = 4;

        static readonly string[] Flake =
        {
            "......#......",
            "....#.#.#....",
            ".....###.....",
            ".#....#....#.",
            "..##..#..##..",
            ".###.###.###.",
            "....##o##....",
            ".###.###.###.",
            "..##..#..##..",
            ".#....#....#.",
            ".....###.....",
            "....#.#.#....",
            "......#......",
        };

        static readonly string[] Flame =
        {
            "......#......",
            "......##.....",
            ".....###.....",
            "..#..####....",
            "..##.####..#.",
            "..#######.##.",
            ".####o######.",
            ".###oo#####..",
            ".###ooo#o##..",
            ".###oOOoo##..",
            "..##oOOOo##..",
            "..###oOo##...",
            "....#####....",
        };

        // Above a head: the sign on its dark edge, its light beating over BrandFrames.
        public static PixelImage BrandSign(bool ember, int frame)
        {
            var image = new PixelImage(BrandSize, BrandSize);
            var rows = ember ? Flame : Flake;
            bool lit = frame % BrandFrames < 2;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char c = rows[y][x];
                    if (c == '.') continue;
                    // The flame leans one way and the other.
                    int lean = ember && y < 5 && !lit ? 1 : 0;
                    image[x + 1 - lean, y + 1] = c == 'O' ? Rgba.White : c == 'o' ? Bright(ember) : ember ? (y > 8 ? Deep(true).Mix(Plain(true), 0.6f) : Plain(true)) : lit ? Bright(false) : Plain(false).Mix(Bright(false), 0.5f);
                }
            return image.Outlined(ember ? new Rgba(44, 8, 8) : new Rgba(10, 26, 62));
        }

        // Round the feet: a ring of it, burning down as the brand runs out (share 1 to 0), broken into teeth of ice or
        // licks of fire.
        public const int BrandRingWidth = 28, BrandRingHeight = 15;

        public static PixelImage BrandRing(bool ember, int step, int frame)
        {
            var image = new PixelImage(BrandRingWidth, BrandRingHeight);
            const int teeth = 16;
            for (int y = 0; y < BrandRingHeight; y++)
                for (int x = 0; x < BrandRingWidth; x++)
                {
                    float dx = (x + 0.5f - BrandRingWidth / 2f) / (BrandRingWidth / 2f - 1), dy = (y + 0.5f - BrandRingHeight / 2f) / (BrandRingHeight / 2f - 1);
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d < 0.74f || d > 1.02f) continue;
                    double turn = (Math.Atan2(dx, -dy) / (2 * Math.PI) + 1) % 1;
                    if (turn * teeth > step) continue;
                    bool gap = (int)(turn * teeth * 2 + frame) % 4 == 0;
                    image[x, y] = gap ? Deep(ember) : d > 0.88f ? Bright(ember) : Plain(ember);
                }
            return image;
        }

        public const int BrandRingSteps = 16;

        // A tile of either colour that keeps a storm off (WorldView.GateTwins.Storm.cs): the same floor lit up, with a
        // white edge round the whole of it and a dark line outside that, so it reads against the red of the warning.
        public static PixelImage ShelterTile(bool ember, int mask, int frame)
        {
            const int S = TileArt.Size;
            var floor = TintTile(ember, 15, 0, frame);
            var image = new PixelImage(S, S);
            float beat = 0.5f + 0.5f * (float)Math.Sin(frame * Math.PI / 2);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int edge = 99;
                    if ((mask & 1) == 0) edge = Math.Min(edge, S - 1 - x);
                    if ((mask & 2) == 0) edge = Math.Min(edge, y);
                    if ((mask & 4) == 0) edge = Math.Min(edge, x);
                    if ((mask & 8) == 0) edge = Math.Min(edge, S - 1 - y);
                    image[x, y] = edge == 0 ? new Rgba(16, 14, 26) : edge <= 2 ? Bright(ember).Mix(Rgba.White, beat)
                        : floor[x, y].WithAlpha(255).Mix(Plain(ember), 0.3f + 0.2f * beat);
                }
            return image;
        }

        // On the floor, seen aslant: the sign in a ring, for a mark that is one of the two colours.
        public const int SealWidth = 46, SealHeight = 30;

        public static PixelImage FloorSeal(bool ember, int frame)
        {
            var image = new PixelImage(SealWidth, SealHeight);
            for (int y = 0; y < SealHeight; y++)
                for (int x = 0; x < SealWidth; x++)
                {
                    float dx = (x + 0.5f - SealWidth / 2f) / (SealWidth / 2f - 1), dy = (y + 0.5f - SealHeight / 2f) / (SealHeight / 2f - 1);
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d > 1.02f) continue;
                    double turn = (Math.Atan2(dy, dx) / (2 * Math.PI) + 1) % 1;
                    if (d > 0.9f) image[x, y] = Bright(ember);
                    else if (d > 0.8f) image[x, y] = (int)(turn * 24 + frame) % 4 < 2 ? Plain(ember) : Deep(ember);
                    else image[x, y] = (ember ? new Rgba(52, 14, 10) : new Rgba(14, 34, 76)).WithAlpha(170);
                }
            // The sign twice as large as over a head, edged so it stays apart from the floor.
            var sign = new PixelImage(28, 26);
            var rows = ember ? Flame : Flake;
            for (int y = 0; y < 22; y++)
                for (int x = 0; x < 26; x++)
                {
                    char c = rows[y * 13 / 22][x / 2];
                    if (c != '.') sign[x + 1, y + 1] = c == '#' ? (ember ? Plain(true) : Bright(false)) : c == 'o' ? Bright(ember) : Rgba.White;
                }
            image.Draw(sign.Outlined(Deep(ember).Scale(0.5f)), (SealWidth - 28) / 2, 3);
            return image;
        }

        // ---- What stands up where a blow falls. Each runs 0 to 1 from coming up to gone. ----

        public const int BladeWidth = 22, BladeHeight = 38, BladeVariants = 4, BladeSteps = 10;

        // Blades of ice, foot at the bottom row: up at once, standing, cracked, then to splinters.
        public static PixelImage Blade(int variant, int step)
        {
            var image = new PixelImage(BladeWidth, BladeHeight);
            float t = step / (float)(BladeSteps - 1);
            float rise = Clamp01((t + 0.06f) / 0.16f), gone = Clamp01((t - 0.66f) / 0.34f);
            var edge = new Rgba(12, 30, 70);
            void Shard(float fx, float lean, float tall, float wide)
            {
                float height = tall * rise;
                for (int k = 0; k <= (int)height; k++)
                {
                    float u = k / Math.Max(1, tall);
                    float half = wide * (1 - u) * (u < 0.15f ? 0.8f + u * 1.4f : 1);
                    float mid = fx + lean * k;
                    int y = BladeHeight - 2 - k;
                    for (int x = (int)(mid - half); x <= (int)(mid + half); x++)
                    {
                        if (x < 1 || x >= BladeWidth - 1 || y < 1) continue;
                        // Broken through in bands from the top as it goes.
                        if (gone > 0 && PixelNoise.Value(x / 2, y / 3, 921 + variant) < gone * (0.6f + 0.7f * u)) continue;
                        float side = (x - mid) / Math.Max(0.6f, half);
                        image[x, y] = side < -0.35f ? Bright(false) : side < 0.2f ? new Rgba(170, 220, 246) : side < 0.7f ? Plain(false) : Deep(false);
                        if (Math.Abs(x - mid) < 0.6f && k > 2) image[x, y] = Rgba.White.Mix(Plain(false), 0.15f);
                    }
                }
            }
            float s = variant % 2 == 0 ? 1 : -1;
            Shard(11 - 5 * s, -0.24f * s, 15 + variant * 1.5f, 2.6f);
            Shard(11 + 5.5f * s, 0.3f * s, 12 + variant, 2.4f);
            Shard(11 + s, 0.06f * s, 27 + variant * 2, 4.2f);
            if (t > 0.45f && gone < 0.5f)
                for (int k = 0; k < 9; k++)
                {
                    int x = 11 + (int)(3 * Math.Sin(k * 1.7 + variant)), y = BladeHeight - 8 - k * 2;
                    if (image[x, y].A > 0) image[x, y] = Deep(false);
                }
            var done = image.Outlined(edge);
            for (int i = 0; gone > 0 && gone < 1 && i < 9; i++)
            {
                double a = i * 2.4 + variant;
                int x = 11 + Round((float)(Math.Cos(a) * (3 + 8 * gone))), y = BladeHeight - 14 - i % 3 * 5 + Round(gone * gone * 14);
                if (x < 0 || x >= BladeWidth || y < 0 || y >= BladeHeight) continue;
                done[x, y] = i % 2 == 0 ? Rgba.White : Bright(false);
                if (y > 0 && i % 3 == 0) done[x, y - 1] = Plain(false);
            }
            return done;
        }

        // A plume of fire, foot at the bottom row: bursting up, licking, thinning to smoke.
        public static PixelImage Plume(int variant, int step)
        {
            var image = new PixelImage(BladeWidth, BladeHeight);
            float t = step / (float)(BladeSteps - 1);
            float rise = Clamp01((t + 0.1f) / 0.25f), die = Clamp01((t - 0.45f) / 0.55f);
            float tall = (28 + variant * 2) * rise * (1 - 0.35f * die), wide = 6.5f * (1 - 0.7f * die);
            for (int k = 0; k <= (int)tall; k++)
            {
                float u = k / Math.Max(1, tall);
                float sway = (float)Math.Sin(u * 5 + step * 1.3 + variant * 1.7) * 3.2f * u;
                float half = wide * (float)(u < 0.2f ? 0.7f + u * 1.5f : Math.Pow(1 - (u - 0.2f) / 0.8f, 0.75));
                half += (PixelNoise.Value(k / 2, step, 931 + variant) - 0.5f) * 1.8f;
                // Its foot is round on the floor, not cut flat.
                if (k < 3) half *= 0.45f + 0.2f * k;
                int y = BladeHeight - 1 - k;
                for (int x = (int)(11 + sway - half); x <= (int)(11 + sway + half); x++)
                {
                    if (x < 0 || x >= BladeWidth || y < 0) continue;
                    if (die > 0 && PixelNoise.Value(x / 2, (k + step * 3) / 2, 937 + variant) < die * (0.35f + 0.75f * u)) continue;
                    float side = Math.Abs(x - 11 - sway) / Math.Max(0.6f, half), heat = (1 - side) * (1 - 0.75f * u) * (1 - 0.6f * die);
                    image[x, y] = heat > 0.62f ? Rgba.White.Mix(Bright(true), 0.5f) : heat > 0.4f ? Bright(true) : heat > 0.18f ? Plain(true) : u > 0.75f && die > 0.3f ? new Rgba(70, 40, 40) : Deep(true);
                }
            }
            // Tongues torn off the top and sparks going up.
            for (int i = 0; i < 5; i++)
            {
                int x = 4 + (variant * 5 + i * 7) % 14, y = BladeHeight - 1 - (int)(tall * (0.7f + 0.12f * i) + 3 * t);
                if (y < 1 || t > 0.9f) continue;
                image[x, y] = i % 2 == 0 ? Bright(true) : Plain(true);
                if (i % 3 == 0) image[x, y - 1] = Plain(true);
            }
            return image;
        }

        // ---- The lance of ice as it hangs and flies, its point to the right. ----

        public const int LanceWidth = 44, LanceHeight = 13;

        public static PixelImage Lance(int frame)
        {
            var image = new PixelImage(LanceWidth, LanceHeight);
            const int mid = LanceHeight / 2;
            for (int x = 1; x < LanceWidth - 1; x++)
            {
                // A long head, a thin shaft, barbs behind the head, a splintered tail.
                float half = x > 26 ? 4.2f * (LanceWidth - 1 - x) / 17f : x > 22 ? 4.4f - (26 - x) * 0.9f : x < 7 ? 1 + (x % 3 == 0 ? 1.4f : 0) : 1.3f;
                for (int y = 1; y < LanceHeight - 1; y++)
                {
                    float d = y - mid;
                    if (Math.Abs(d) > half) continue;
                    image[x, y] = d == 0 ? Rgba.White : d < 0 ? Bright(false) : d < half * 0.6f ? Plain(false) : Deep(false);
                }
            }
            var done = image.Outlined(new Rgba(12, 30, 70));
            int glint = 6 + frame % 4 * 10;
            done[glint, mid - 1] = done[glint + 1, mid - 1] = Rgba.White;
            Halo(done, Plain(false), 2, 0.55f);
            return done;
        }

        // ---- A leaf of the black door, foot at the bottom row, its sign alight: rising out of the floor (0 to 1), and
        // splitting (crack 0 to 1) as it goes. ----

        public const int LeafWidth = 30, LeafHeight = 50, LeafSteps = 6;

        public static PixelImage DoorLeaf(bool ember, int rise, int crack)
        {
            var whole = new PixelImage(LeafWidth, LeafHeight);
            var stone = new[] { new Rgba(14, 12, 20), new Rgba(30, 27, 40), new Rgba(48, 44, 62), new Rgba(78, 72, 98) };
            for (int y = 1; y < LeafHeight; y++)
                for (int x = 1; x < LeafWidth - 1; x++)
                {
                    // A pointed arch.
                    float dx = Math.Abs(x - (LeafWidth - 1) / 2f);
                    if (y < 14 && dx > 13.5f * Math.Sqrt(y / 14f)) continue;
                    bool frame = dx > 11.2f || y < 14 && dx > 13.5f * Math.Sqrt(Math.Max(0, y - 3) / 14f) - 1;
                    var tone = frame ? stone[x < LeafWidth / 2 ? 3 : 2] : stone[1];
                    if (!frame && (x - 4) % 6 == 0) tone = stone[0];
                    if (!frame && (y == 22 || y == 41)) tone = stone[2];
                    if (!frame && (y == 23 || y == 42)) tone = stone[0];
                    if (frame && y % 8 == 0) tone = stone[1];
                    whole[x, y] = tone;
                }
            var sign = BrandSign(ember, 0);
            whole.Draw(sign, (LeafWidth - BrandSize) / 2, 25);
            // Light in the seams either side of the sign.
            for (int y = 16; y < LeafHeight - 2; y++)
                if (PixelNoise.Value(0, y / 2, 941) > 0.35f)
                {
                    whole[4, y] = Plain(ember);
                    whole[LeafWidth - 5, y] = Plain(ember);
                }
            var done = whole.Outlined(new Rgba(6, 4, 10));
            Cracks(done, crack / (float)LeafSteps, 7, LeafWidth / 2f, 30, 20);
            float up = Clamp01(rise / (float)LeafSteps), gone = crack / (float)LeafSteps;
            var image = new PixelImage(LeafWidth, LeafHeight);
            int sunk = Round((1 - up) * (LeafHeight - 2));
            for (int y = 0; y + sunk < LeafHeight; y++)
                for (int x = 0; x < LeafWidth; x++)
                {
                    if (gone > 0.5f && PixelNoise.Value(x / 3, y / 3, 947) < (gone - 0.5f) * 2) continue;
                    image[x, y + sunk] = done[x, y];
                }
            return image;
        }
    }
}

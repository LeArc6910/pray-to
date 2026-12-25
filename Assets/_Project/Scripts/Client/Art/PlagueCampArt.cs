using System;

namespace Game.Client
{
    // The place of the plague marshal's banner (Docs/BossUltimate.md): the camp its army died in. Mud with duckboards
    // laid over it and the men's straw mats on both sides, tent cloth hung all round, rusted lamps on the tent poles. Mould
    // climbs the cloth as each banner spreads, and at the end the rotten cloth comes down.
    static class PlagueCampArt
    {
        static readonly Rgba Ink = new Rgba(10, 9, 9), MudDeep = new Rgba(24, 21, 17), Mud = new Rgba(35, 30, 23), MudLit = new Rgba(46, 40, 30);
        static readonly Rgba BoardDeep = new Rgba(34, 27, 21), Board = new Rgba(52, 42, 32), BoardLit = new Rgba(68, 56, 42);
        static readonly Rgba StrawDeep = new Rgba(50, 43, 28), Straw = new Rgba(72, 62, 38);
        static readonly Rgba RotDeep = new Rgba(27, 35, 18), Rot = new Rgba(41, 54, 24);
        static readonly Rgba ClothInk = new Rgba(17, 14, 14), ClothDeep = new Rgba(38, 31, 27), ClothMain = new Rgba(66, 54, 42), ClothLit = new Rgba(94, 78, 58), ClothTop = new Rgba(122, 103, 74);
        static readonly Rgba MouldDeep = new Rgba(30, 50, 16), MouldMain = new Rgba(62, 100, 24), MouldLit = new Rgba(110, 154, 38), MouldTop = new Rgba(166, 212, 54), MouldGlow = new Rgba(226, 255, 134);
        static readonly Rgba RustDeep = new Rgba(42, 14, 8), RustMain = new Rgba(102, 42, 16), RustLit = new Rgba(156, 74, 26), Flame = new Rgba(255, 188, 84), FlameTop = new Rgba(255, 240, 178);
        public static readonly Rgba Deep = new Rgba(13, 11, 10);

        static int Bayer(int x, int y) => ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);

        const int WalkHalf = 25, BoardWide = 11, MatWide = 58, MatHigh = 34;

        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize, W = UltimateArt.Whole;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int x = across * S + i - W / 2, y = down * S + j - W / 2;
                    // Two walks of boards, one laid over the other where they cross.
                    var color = Math.Abs(y) < WalkHalf ? Boards(x, y, 0) : Math.Abs(x) < WalkHalf ? Boards(y, x, 1) : Ground(x, y);
                    // Their shadow on the mud.
                    if (y >= WalkHalf && y < WalkHalf + 3 && Math.Abs(x) >= WalkHalf || x >= WalkHalf && x < WalkHalf + 3 && Math.Abs(y) >= WalkHalf) color = color.Mix(Ink, 0.5f);
                    // Mould has been here a long time: thin on the boards, thick in the mud's hollows.
                    float green = UltimateArt.Smooth(x / 41f, y / 41f, 701) * 0.7f + UltimateArt.Smooth(x / 13f, y / 13f, 702) * 0.3f, grain = PixelNoise.Value(x, y, 703);
                    if (green > 0.6f && grain < (green - 0.6f) * 5) color = color.Mix(grain < (green - 0.66f) * 3 ? Rot : RotDeep, 0.75f);
                    image[i, j] = color;
                }
            return image;
        }

        // Boards laid crosswise on a walk: along it, across it.
        static Rgba Boards(int along, int across, int walk)
        {
            int board = (int)MathF.Floor(along / (float)BoardWide), at = along - board * BoardWide, end = WalkHalf - Math.Abs(across);
            // Not cut to one length, and here and there one is gone.
            int shorter = (int)(4 * PixelNoise.Value(board, across > 0 ? 1 : 2, 711 + walk));
            if (end <= shorter || PixelNoise.Value(board, 3, 712 + walk) < 0.05f) return MudDeep;
            if (at == 0) return Ink.Mix(BoardDeep, 0.4f);
            float kind = PixelNoise.Value(board, 5, 713 + walk), grain = PixelNoise.Value(at, across / 9 + board * 31, 714 + walk);
            var color = kind < 0.3f ? BoardDeep.Mix(Board, 0.5f) : Board;
            if (grain > 0.72f) color = color.Mix(BoardLit, 0.55f);
            else if (grain < 0.2f) color = color.Mix(BoardDeep, 0.6f);
            if (at == 1) color = color.Mix(BoardLit, 0.7f);
            if (at == BoardWide - 1) color = color.Mix(BoardDeep, 0.8f);
            // Nailed down at both ends.
            if ((end == shorter + 5 || end == shorter + 6) && (at == 5 || at == 6)) return Ink;
            if (end <= shorter + 1) color = color.Mix(BoardDeep, 0.7f);
            return color;
        }

        // Trodden mud, and the mats they slept on.
        static Rgba Ground(int x, int y)
        {
            float wet = UltimateArt.Smooth(x / 23f, y / 17f, 721), rough = PixelNoise.Value(x >> 1, y >> 1, 722);
            var color = wet > 0.62f ? MudDeep : wet < 0.36f ? MudLit : Mud;
            if (rough > 0.86f) color = color.Mix(MudLit, 0.6f);
            else if (rough < 0.12f) color = color.Mix(Ink, 0.4f);
            if (PixelNoise.Value(x >> 2, y, 723) > 0.965f) color = StrawDeep;
            // Not in rows: every column of them starts at a height of its own.
            int cellX = (int)MathF.Floor(x / 76f);
            y += (int)(52 * PixelNoise.Value(cellX, 7, 728));
            int cellY = (int)MathF.Floor(y / 52f);
            if (PixelNoise.Value(cellX, cellY, 724) < 0.3f) return color;
            float turn = 0.36f * (PixelNoise.Value(cellX, cellY, 725) - 0.5f), px = x - cellX * 76 - 38, py = y - cellY * 52 - 26 + 8 * (PixelNoise.Value(cellX, cellY, 729) - 0.5f);
            float u = px * MathF.Cos(turn) + py * MathF.Sin(turn), v = -px * MathF.Sin(turn) + py * MathF.Cos(turn);
            float fray = 3 * PixelNoise.Value((int)MathF.Floor(v), cellX * 7 + cellY, 726), inside = Math.Min(MatWide / 2f - fray - MathF.Abs(u), MatHigh / 2f - MathF.Abs(v));
            if (inside < 0) return inside > -2 && v > 0 ? color.Mix(Ink, 0.45f) : color;
            int row = (int)MathF.Floor(v + 100);
            var straw = PixelNoise.Value((int)MathF.Floor(u / 5), row, 727) > 0.55f ? Straw : StrawDeep;
            if (row % 3 == 0) straw = straw.Mix(MudDeep, 0.55f);
            if (MathF.Abs(MathF.Abs(u) - 17) < 1) straw = straw.Mix(Ink, 0.5f);
            return straw.Mix(Mud, 0.35f);
        }

        // ---- The tent, its cloth hung in folds from poles all round. ----

        public const int ClothWide = 64, ClothHigh = 96, Cloths = 3, Stages = 3;

        // Which way the light falls on the folds.
        static float Fold(int x, int y, int variant)
        {
            float sway = 2.4f * MathF.Sin(y * 0.055f + variant * 1.7f);
            return MathF.Sin((x + sway) * 6.2832f * 5 / ClothWide) * 0.62f + MathF.Sin((x + sway * 1.6f) * 6.2832f * 8 / ClothWide + variant) * 0.38f;
        }

        // How far down it reaches there: torn along its foot.
        static float Hem(int x, int variant) => ClothHigh - 3 - 5 * PixelNoise.Value(x / 5, variant, 731) - 3 * PixelNoise.Value(x / 2, variant, 732);

        public static PixelImage Cloth(int variant)
        {
            var image = new PixelImage(ClothWide, ClothHigh);
            for (int x = 0; x < ClothWide; x++)
            {
                float hem = Hem(x, variant);
                for (int y = 0; y < hem; y++)
                {
                    float light = Fold(x, y, variant), rough = PixelNoise.Value(x >> 1, y >> 1, 733 + variant), up = 1 - y / (float)ClothHigh;
                    float level = light + (Bayer(x, y) / 16f - 0.5f) * 0.4f;
                    var color = level > 0.72f ? ClothTop : level > 0.25f ? ClothLit : level > -0.3f ? ClothMain : level > -0.8f ? ClothDeep : ClothInk;
                    if (rough > 0.88f) color = color.Mix(ClothDeep, 0.4f);
                    // Patched, the stitches still showing.
                    int px = x - 18 - 9 * variant, py = y - 34 - 13 * variant;
                    if (px is >= 0 and < 17 && py is >= 0 and < 15)
                    {
                        color = color.Mix(new Rgba(74, 42, 34), 0.55f);
                        if (px is 0 or 16 || py is 0 or 14) color = ((px + py) & 3) < 2 ? ClothTop : ClothInk;
                    }
                    if (y >= hem - 2) color = ClothInk;
                    // Darker the higher it goes, where no lamp reaches.
                    image[x, y] = color.Mix(Deep, Math.Clamp(0.14f + 0.86f * MathF.Pow(up, 1.5f), 0, 1));
                }
            }
            return image;
        }

        // The mould on it: each stage climbs further up out of the hem, in stains with a bright rim.
        public static PixelImage Mould(int variant, int stage)
        {
            var image = new PixelImage(ClothWide, ClothHigh);
            float reach = stage switch { 0 => 0.24f, 1 => 0.5f, _ => 0.86f };
            for (int x = 0; x < ClothWide; x++)
            {
                float hem = Hem(x, variant);
                for (int y = 0; y < hem - 1; y++)
                {
                    float up = 1 - y / (float)ClothHigh, stain = 0.62f * Patch(x, y, variant, 13, 741) + 0.38f * Patch(x, y, variant, 6, 742);
                    float over = reach + 1.1f * (stain - 0.5f) - up;
                    if (over <= 0) continue;
                    float grain = PixelNoise.Value(x, y, 743 + variant), light = Fold(x, y, variant);
                    // Its foremost edge is sparse and bright, what lies behind it thick.
                    if (over < 0.05f && grain > 0.45f) continue;
                    var color = over < 0.08f ? grain > 0.7f ? MouldTop : MouldLit : light > 0.45f && grain > 0.35f ? MouldMain.Mix(MouldLit, 0.4f) : light > -0.3f ? MouldMain.Mix(MouldDeep, 0.35f) : MouldDeep;
                    if (over > 0.08f && grain > 0.96f) color = MouldLit;
                    if (over > 0.08f && stain < 0.42f && grain > 0.35f) continue;
                    image[x, y] = color.Mix(Deep, Math.Clamp(0.08f + 0.6f * up * up, 0, 1));
                }
            }
            return image;
        }

        // Smooth noise that comes round again over the width of a cloth, so that two side by side meet.
        static float Patch(int x, int y, int variant, int size, int salt)
        {
            int cells = Math.Max(1, ClothWide / size);
            float fx = x / (float)ClothWide * cells, fy = y / (float)size;
            int ix = (int)fx, iy = (int)fy;
            float tx = fx - ix, ty = fy - iy;
            tx = tx * tx * (3 - 2 * tx);
            ty = ty * ty * (3 - 2 * ty);
            // The edge cells are every cloth's alike.
            float At(int i, int j) => PixelNoise.Value(i % cells, j + (i % cells == 0 ? 0 : variant * 40), salt);
            float a = At(ix, iy) + (At(ix + 1, iy) - At(ix, iy)) * tx, b = At(ix, iy + 1) + (At(ix + 1, iy + 1) - At(ix, iy + 1)) * tx;
            return a + (b - a) * ty;
        }

        public const int Falls = 6;

        // Eaten away: holes that spread until only strings of it are left.
        public static PixelImage Rotten(int variant, int step)
        {
            var image = Cloth(variant);
            image.Draw(Mould(variant, Stages - 1), 0, 0);
            float eaten = 0.2f + 0.62f * (step + 1) / Falls;
            var whole = image.Copy();
            bool Gone(int x, int y) => x >= 0 && y >= 0 && x < ClothWide && y < ClothHigh && 0.55f * Patch(x, y, variant, 11, 751) + 0.3f * Patch(x, y, variant, 5, 752) + 0.15f * PixelNoise.Value(x, y, 753) < eaten * (0.75f + 0.35f * y / ClothHigh) - 0.03f;
            for (int y = 0; y < ClothHigh; y++)
                for (int x = 0; x < ClothWide; x++)
                {
                    if (!whole.IsSet(x, y)) continue;
                    if (Gone(x, y)) image[x, y] = default;
                    // Wet and bright along what it is eating.
                    else if (Gone(x - 1, y) || Gone(x + 1, y) || Gone(x, y - 1) || Gone(x, y + 1)) image[x, y] = PixelNoise.Value(x, y, 754) > 0.5f ? MouldTop : MouldMain;
                }
            return image;
        }

        // A tent pole, and the lamp that hangs from it.
        public const int PoleWide = 11, PoleHigh = 104;

        public static PixelImage Pole()
        {
            var image = new PixelImage(PoleWide, PoleHigh);
            for (int y = 0; y < PoleHigh; y++)
                for (int x = 1; x < PoleWide - 1; x++)
                {
                    float up = 1 - y / (float)PoleHigh, grain = PixelNoise.Value(x, y >> 3, 761);
                    var color = x == 1 || x == PoleWide - 2 ? Ink : x < 4 ? BoardLit : x < 7 ? Board : BoardDeep;
                    if (grain > 0.8f) color = color.Mix(BoardDeep, 0.6f);
                    int rope = (y - 20) % 34;
                    if (rope is >= 0 and < 6) color = x == 1 || x == PoleWide - 2 ? Ink : ((x + rope) & 3) == 0 ? ClothDeep : ClothTop;
                    image[x, y] = color.Mix(Deep, Math.Clamp(0.75f * up * up, 0, 1));
                }
            return image;
        }

        public const int LampWide = 19, LampHigh = 34, LampFrames = 4;

        public static PixelImage Lamp(int frame)
        {
            var image = new PixelImage(LampWide, LampHigh);
            const int mid = LampWide / 2;
            for (int y = 0; y < 9; y++) image[mid + (y % 3 == 1 ? 1 : 0), y] = RustMain;
            void Row(int y, int half, Rgba edge, Rgba main, Rgba lit)
            {
                for (int x = -half; x <= half; x++) image[mid + x, y] = Math.Abs(x) == half ? edge : x < -half / 2 ? lit : main;
            }
            Row(9, 2, Ink, RustMain, RustLit);
            Row(10, 4, Ink, RustMain, RustLit);
            Row(11, 6, Ink, RustMain, RustLit);
            Row(12, 7, Ink, RustDeep, RustMain);
            for (int y = 13; y < 27; y++)
                for (int x = -6; x <= 6; x++)
                {
                    bool bar = Math.Abs(x) == 6 || Math.Abs(x) == 2;
                    float reach = 1 - MathF.Abs(x + 0.8f * MathF.Sin(frame * 1.6f + y * 0.6f)) / 4.6f - MathF.Max(0, 19 - y + (frame & 1)) / 7f - MathF.Max(0, y - 23) / 5f;
                    var glow = reach > 0.5f ? FlameTop : reach > 0.1f ? Flame : new Rgba(196, 104, 34);
                    image[mid + x, y] = Math.Abs(x) == 6 ? Ink : bar ? RustDeep.Mix(glow, 0.25f) : PixelNoise.Value(x + 9, y, 762) > 0.9f ? RustMain : glow;
                }
            Row(27, 7, Ink, RustMain, RustLit);
            Row(28, 7, Ink, RustDeep, RustMain);
            Row(29, 5, Ink, RustDeep, RustDeep);
            // Rust has run down off it.
            for (int k = 0; k < 4; k++) image.Fill(mid - 5 + 3 * k, 29, 1, 1 + (k * 7 + 3) % 4, RustDeep);
            return image;
        }

        public const int GlowSize = 160;

        // Light on the floor or the cloth; white for the colour it is given, let out in steps.
        public static PixelImage Glow()
        {
            var image = new PixelImage(GlowSize, GlowSize);
            const float mid = GlowSize / 2f;
            for (int y = 0; y < GlowSize; y++)
                for (int x = 0; x < GlowSize; x++)
                {
                    float dx = (x + 0.5f - mid) / mid, dy = (y + 0.5f - mid) / mid, inside = 1 - MathF.Sqrt(dx * dx + dy * dy);
                    if (inside <= 0) continue;
                    float level = MathF.Floor(inside * inside * 6 + Bayer(x, y) / 16f) / 6;
                    if (level > 0) image[x, y] = Rgba.White.WithAlpha((int)(255 * Math.Min(1, level)));
                }
            return image;
        }

        // ---- The banners going off all at once: the floor of the whole camp in flower, then its spores in the air. ----

        public const int PuffSize = 72, PuffFrames = 6;

        public static PixelImage Puff(int variant, int frame)
        {
            var image = new PixelImage(PuffSize, PuffSize);
            const float mid = PuffSize / 2f;
            float age = frame / (float)(PuffFrames - 1), size = mid * (0.5f + 0.5f * MathF.Sqrt(age)), eaten = Math.Max(0, age - 0.25f) * 1.3f;
            // A heap of round lobes: one in the middle, the rest about it, each lit from up on the left.
            const int lobes = 8;
            for (int y = 0; y < PuffSize; y++)
                for (int x = 0; x < PuffSize; x++)
                {
                    float best = 0, light = 0;
                    for (int k = 0; k < lobes; k++)
                    {
                        float way = k * 0.8976f + variant * 1.3f, far = k == 0 ? 0 : size * (0.42f + 0.14f * PixelNoise.Value(k, variant, 773));
                        float wide = size * (k == 0 ? 0.62f : 0.32f + 0.12f * PixelNoise.Value(k, variant, 774));
                        float dx = (x + 0.5f - mid - MathF.Cos(way) * far) / wide, dy = (y + 0.5f - mid - MathF.Sin(way) * far) / wide, inside = 1 - MathF.Sqrt(dx * dx + dy * dy);
                        if (inside <= best) continue;
                        (best, light) = (inside, inside * 0.9f - (dx + dy) * 0.34f + (k == 0 ? 0.24f : 0.06f));
                    }
                    if (best <= 0) continue;
                    float cloud = UltimateArt.Smooth((x + variant * 80) / 9f, y / 9f, 771) * 0.7f + PixelNoise.Value(x >> 1, y >> 1, 772 + variant) * 0.3f;
                    if (cloud < eaten || best < 0.1f && Bayer(x, y) > 7) continue;
                    light += (cloud - 0.5f) * 0.4f - age * 0.5f;
                    image[x, y] = light > 0.9f ? MouldGlow : light > 0.62f ? MouldTop : light > 0.36f ? MouldLit : light > 0.1f ? MouldMain : MouldDeep;
                }
            return image;
        }

        // ---- Its name ----

        public const int NameFrames = 8;

        // A torn length of tent cloth. Mould comes through it in spots, and what they grow into is the word.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, NameFrames - 1);
            float grown = frame switch { 0 => -1, 1 => 0.12f, 2 => 0.3f, 3 => 0.55f, 4 => 0.85f, _ => 9 };
            int drop = frame == 0 ? h / 3 : 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sy = y + drop;
                    float torn = 4 * PixelNoise.Value(x / 4, 1, 781) + 2 * PixelNoise.Value(x, 2, 781), side = 5 * PixelNoise.Value(sy / 5, x < w / 2 ? 1 : 2, 782);
                    float slack = 2.5f * MathF.Sin(x * MathF.PI / w * 3);
                    float rim = Math.Min(Math.Min(x - 2 - side, w - 3 - side - x), Math.Min(sy - 3 - slack, h - 4 - torn - sy));
                    float out_ = words.Out(x, sy), grain = PixelNoise.Value(x, sy, 783);
                    if (rim < 0) continue;
                    // The cloth, in folds that hang from where it is tied.
                    float light = MathF.Sin(x * 0.19f + 0.9f * MathF.Sin(sy * 0.07f)) * 0.6f + MathF.Sin(x * 0.071f + 2) * 0.4f + (Bayer(x, sy) / 16f - 0.5f) * 0.45f;
                    var color = light > 0.6f ? ClothMain : light > -0.35f ? ClothDeep.Mix(ClothMain, 0.35f) : ClothDeep;
                    if (rim < 1.2f) color = sy < h / 2 ? ClothTop : ClothInk;
                    else if (rim is > 4 and < 5.3f && (x / 3 & 1) == 0) color = ClothLit;
                    // Quiet about the word, so that it can be read.
                    if (frame > 0 && out_ < 4) color = color.Mix(ClothInk, out_ <= 1.6f ? 1 : 0.6f);
                    // Spots all over the word, each spreading at its own pace.
                    float seed = 0.66f * UltimateArt.Smooth(x / 6f, sy / 6f, 784) + 0.34f * grain;
                    bool caught = seed < grown;
                    if (words[x, sy])
                    {
                        if (caught)
                        {
                            float inside = words.In(x, sy), at = words.Down(sy);
                            color = inside <= 1.1f ? MouldLit : at < 0.3f + 0.2f * grain ? MouldGlow : at < 0.78f ? MouldTop : MouldLit;
                            if (inside > 1.1f && grain > 0.9f) color = MouldGlow;
                            if (inside > 1.1f && grain < 0.07f) color = MouldLit;
                            if (grown < 1 && grown - seed < 0.07f) color = Rgba.White;
                        }
                        else color = frame == 0 ? color : ClothInk;
                    }
                    // Its threads feel their way out past the letters.
                    else if (grown > 1 && out_ is > 1.6f and < 7)
                    {
                        float reach = 7 * PixelNoise.Value(x / 2, sy / 2, 785);
                        if (reach > out_ + 0.6f && grain > 0.42f) color = grain > 0.8f ? MouldMain : MouldDeep;
                    }
                    image[x, y] = color;
                }
            // Spores off the edge of it, up and away.
            if (frame >= 2)
                for (int k = 0; k < 46; k++)
                {
                    int x = 6 + (int)((w - 12) * PixelNoise.Value(k, 1, 786)), y = (int)(h * PixelNoise.Value(k, 2, 786)) - (frame - 2) * (2 + k % 4);
                    if (y < 1 || words.Out(x, y) < 1.5f) continue;
                    image.Fill(x, y, k % 5 == 0 ? 2 : 1, k % 5 == 0 ? 2 : 1, k % 3 == 0 ? MouldGlow : MouldTop);
                }
            return image;
        }
    }
}

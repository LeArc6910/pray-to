using System;

namespace Game.Client
{
    // The place of the void devourer's star_breath (Docs/BossUltimate.md): the galaxy its breath turns. Broad arms of
    // cloud wound about the middle, not lines; what may be stood on lies dark and quiet over it, with a lit rim.
    static class DevourerGalaxyArt
    {
        static readonly Rgba Void = Rgba.Hex("#04050F"), Navy = Rgba.Hex("#0B1238"), Blue = Rgba.Hex("#1B2F78"), Sky = Rgba.Hex("#3A6FB8"), Violet = Rgba.Hex("#3E2A80"), Rose = Rgba.Hex("#7A3C96"), Pale = Rgba.Hex("#BFE6FF"), White = Rgba.Hex("#F6FAFF");
        static readonly Rgba Slab = Rgba.Hex("#14172E"), SlabAlt = Rgba.Hex("#181C36"), Seam = Rgba.Hex("#0C0E20"), Lip = Rgba.Hex("#8FE6F2"), LipDim = Rgba.Hex("#3C7C9C"), Face = Rgba.Hex("#262A56"), FaceDark = Rgba.Hex("#121532");
        public static readonly Rgba Deep = Rgba.Hex("#05061A");

        const int S = UltimateArt.ChunkSize, Ppu = 16;
        // Chunks a side: wider than the frame's own floor, for its isles lie further out than any arena's edge.
        public const int Chunks = 5;

        // How far into an arm a spot is (0 between two, 1 the middle of one), pixels from the middle.
        static float Arm(float x, float y, float far)
        {
            float wound = MathF.Atan2(-y, x) * 2 - 4.4f * MathF.Log(MathF.Max(far, 20) / 90f);
            float ragged = 2.4f * (UltimateArt.Smooth(x / 52, y / 52, 471) - 0.5f) + 1.1f * (UltimateArt.Smooth(x / 18, y / 18, 472) - 0.5f);
            return 0.5f + 0.5f * MathF.Cos(wound + ragged);
        }

        public static PixelImage Floor(int across, int down)
        {
            const float mid = Chunks * S / 2f;
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j += 2)
                for (int i = 0; i < S; i += 2)
                {
                    // Cloud in blocks of two, its stars finer.
                    int px = across * S + i, py = down * S + j;
                    float x = px + 1 - mid, y = py + 1 - mid, far = MathF.Sqrt(x * x + y * y);
                    float arm = Arm(x, y, far), dither = PixelNoise.Value(px / 2, py / 2, 473) - 0.5f;
                    float thick = arm * arm * (0.75f + 0.5f * UltimateArt.Smooth(x / 30, y / 26, 474)) * Math.Clamp(1.35f - far / 420, 0.25f, 1);
                    float level = thick + 0.09f * dither;
                    bool warm = UltimateArt.Smooth(x / 95, y / 95, 475) > 0.5f + 0.06f * dither;
                    var cloud = level > 0.9f ? warm ? Rose.Mix(Pale, 0.25f) : Sky.Mix(Pale, 0.2f) : level > 0.7f ? warm ? Rose : Sky : level > 0.48f ? warm ? Violet : Blue : level > 0.24f ? Navy.Mix(warm ? Violet : Blue, 0.35f) : level > 0.1f ? Navy : Void;
                    float dense = 0.0022f + 0.009f * thick;
                    for (int v = 0; v < 2; v++)
                        for (int u = 0; u < 2; u++)
                        {
                            float star = PixelNoise.Value(px + u, py + v, 476);
                            image[i + u, j + v] = star < dense * 0.3f ? White : star < dense ? Pale.Mix(cloud, 0.4f) : cloud;
                        }
                }
            return image;
        }

        // A quarter of a ring of loose stars that turns over the arms, laid four times about the middle (its corner is the
        // middle: left bottom). Near is the inner one.
        public const int DriftSize = 272;

        public static PixelImage Drift(bool near)
        {
            var image = new PixelImage(DriftSize, DriftSize);
            int salt = near ? 481 : 485;
            float from = near ? 92 : 150, to = near ? 190 : 268;
            for (int y = 0; y < DriftSize; y++)
                for (int x = 0; x < DriftSize; x++)
                {
                    float dx = x + 0.5f, dy = DriftSize - y - 0.5f, far = MathF.Sqrt(dx * dx + dy * dy);
                    if (far < from || far > to) continue;
                    float arm = 0.5f + 0.5f * MathF.Cos(MathF.Atan2(dy, dx) * 4 - 5 * MathF.Log(far / 90));
                    // Drawn out along the way they go round.
                    float along = MathF.Atan2(dy, dx) * far / 9, out_ = far / 2;
                    float wisp = PixelNoise.Value((int)along, (int)out_, salt);
                    if (wisp < 0.05f * arm) image[x, y] = Pale.WithAlpha(150);
                    float star = PixelNoise.Value(x, y, salt + 1);
                    if (star < 0.004f + 0.006f * arm)
                    {
                        image[x, y] = White;
                        if (star < 0.0014f)
                            for (int d = -2; d <= 2; d++)
                            {
                                if (image.Inside(x + d, y)) image[x + d, y] = Pale;
                                if (image.Inside(x, y + d)) image[x, y + d] = Pale;
                            }
                    }
                }
            return image;
        }

        // What of the arena may be stood on, seen from the void it hangs in: every tile not open to it.
        public static PixelImage Isles(bool[,] open) => Ground(open, Slab, SlabAlt, Seam, Lip, LipDim, Face, FaceDark, 491);

        internal static PixelImage Ground(bool[,] open, Rgba slab, Rgba alt, Rgba seam, Rgba lip, Rgba lipDim, Rgba face, Rgba faceDark, int salt)
        {
            int wide = open.GetLength(0), high = open.GetLength(1);
            var image = new PixelImage(wide * Ppu, high * Ppu);
            float half = wide / 2f;
            bool Open(int x, int y) => x < 0 || y < 0 || x >= wide || y >= high || open[x, y] || (x + 0.5f - half) * (x + 0.5f - half) + (y + 0.5f - half) * (y + 0.5f - half) > 17.6f * 17.6f;
            // Tiles with the other kind beside them: only there is it looked at closely.
            var edge = new bool[wide, high];
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                    for (int o = 0; o < 9; o++) edge[x, y] |= Open(x + o % 3 - 1, y + o / 3 - 1) != Open(x, y);
            for (int py = 0; py < image.Height; py++)
            {
                int ty = high - 1 - py / Ppu, down = py % Ppu;
                for (int px = 0; px < image.Width; px++)
                {
                    int tx = px / Ppu, over = px % Ppu;
                    // How near the other kind of ground is, in pixels: sideways, up and down, and across a corner.
                    bool mine = Open(tx, ty);
                    if (mine && !edge[tx, ty]) continue;
                    float near = 99;
                    for (int oy = -1; oy <= 1 && edge[tx, ty]; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            if (ox == 0 && oy == 0 || Open(tx + ox, ty + oy) == mine) continue;
                            float ax = ox < 0 ? over + 0.5f : ox > 0 ? Ppu - over - 0.5f : 0, ay = oy > 0 ? down + 0.5f : oy < 0 ? Ppu - down - 0.5f : 0;
                            near = MathF.Min(near, MathF.Sqrt(ax * ax + ay * ay));
                        }
                    if (!mine)
                    {
                        var stone = (tx + ty) % 2 == 0 ? slab : alt;
                        if (PixelNoise.Value(tx, ty, salt) < 0.22f) stone = stone.Mix(seam, 0.4f);
                        if (over == 0 || down == 0) stone = seam;
                        else if (PixelNoise.Value(px, py, salt + 1) < 0.004f) stone = lipDim;
                        image[px, py] = near < 1.6f ? lip : near < 3 ? lipDim : near < 6 ? stone.Mix(lipDim, 0.18f) : stone;
                        continue;
                    }
                    // Its thickness, under its near edge, and the light it throws on the rest.
                    if (!Open(tx, ty + 1))
                    {
                        float ragged = 7 + 6 * UltimateArt.Smooth(px / 7f, ty, salt + 2);
                        if (down < ragged)
                        {
                            image[px, py] = down < 1 ? lip : down < ragged * 0.5f ? face : faceDark;
                            continue;
                        }
                    }
                    if (near < 5) image[px, py] = lipDim.WithAlpha((int)(110 * (1 - near / 5)));
                }
            }
            return image;
        }

        // An eighth of its breath from its mouth outwards (its corner is the mouth, it opens to both sides of the way it
        // points): stars and torn cloud flung out. Early, then thinning.
        public const int FanLong = 224, FanFrames = 3, FanDegrees = 45;
        public const int FanHigh = 180;

        // lead: the side of it that goes first, long and white; behind that they are short and faint.
        public static PixelImage Fan(int frame, bool lead)
        {
            var image = new PixelImage(FanLong, FanHigh);
            float mid = FanHigh / 2f, thin = (lead ? 0.5f : 0.34f) - (lead ? 0.15f : 0.1f) * frame, reach = lead ? FanLong - 2 : 96;
            for (int y = 0; y < FanHigh; y++)
                for (int x = 0; x < FanLong; x++)
                {
                    float dx = x + 0.5f, dy = y + 0.5f - mid, far = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx) * 180 / MathF.PI;
                    if (MathF.Abs(turn) > FanDegrees / 2f || far > reach || far < 14 + 18 * frame) continue;
                    // Streaks along the way out, longer the further they have come.
                    float lane = PixelNoise.Value((int)(turn * 1.6f + 100), 0, 501), run = far / (26 + 10 * frame) + lane * 7 - frame * 0.6f;
                    float streak = run - MathF.Floor(run), width = MathF.Abs(turn * 1.6f + 100 - MathF.Floor(turn * 1.6f + 100) - 0.5f) * far / 40;
                    if (lane > thin || width > 0.9f) continue;
                    if (streak > 0.92f && lead) image[x, y] = White;
                    else if (streak > 0.66f) image[x, y] = Pale.WithAlpha(lead ? 200 : 130);
                    else if (streak > 0.34f) image[x, y] = Sky.WithAlpha(lead ? 120 : 80);
                }
            return image;
        }

        // What the galaxy goes down into at the end: a black mouth, the last of the light wound about it.
        public const int MouthSize = 176, MouthFrames = 4;

        public static PixelImage Mouth(int frame)
        {
            var image = new PixelImage(MouthSize, MouthSize);
            const float mid = MouthSize / 2f;
            for (int y = 0; y < MouthSize; y++)
                for (int x = 0; x < MouthSize; x++)
                {
                    float dx = x + 0.5f - mid, dy = y + 0.5f - mid, far = MathF.Sqrt(dx * dx + dy * dy) / mid;
                    if (far > 1) continue;
                    if (far < 0.5f) image[x, y] = Rgba.Hex("#010104");
                    else if (far < 0.55f) image[x, y] = White;
                    else
                    {
                        float arm = 0.5f + 0.5f * MathF.Cos(MathF.Atan2(-dy, dx) * 3 - 7 * MathF.Log(far) - frame * 6.2832f / MouthFrames), left = (1 - far) / 0.45f, light = arm * left + 0.2f * (PixelNoise.Value(x / 2, y / 2, 505) - 0.5f) + 0.25f * left;
                        if (light > 0.78f) image[x, y] = White;
                        else if (light > 0.55f) image[x, y] = Pale;
                        else if (light > 0.38f) image[x, y] = Sky.WithAlpha(230);
                        else if (light > 0.22f) image[x, y] = Violet.WithAlpha(190);
                        else if (light > 0.12f) image[x, y] = Navy.WithAlpha(140);
                    }
                }
            return image;
        }

        // The star that swells in the heart of it: three steps as it grows, then two as it goes off.
        public const int NovaSize = 208, NovaSteps = 5;

        public static PixelImage Nova(int step)
        {
            var image = new PixelImage(NovaSize, NovaSize);
            const float mid = NovaSize / 2f;
            float core = new[] { 9, 16, 25, 40, 66 }[step], ray = new[] { 20, 38, 58, 102, 100 }[step];
            for (int y = 0; y < NovaSize; y++)
                for (int x = 0; x < NovaSize; x++)
                {
                    float dx = x + 0.5f - mid, dy = y + 0.5f - mid, far = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx);
                    float ragged = 1 + 0.16f * (UltimateArt.Smooth(turn * 4 + 20, step * 3, 506) - 0.5f);
                    // Four long rays and four short.
                    float spike = MathF.Max(MathF.Pow(MathF.Abs(MathF.Cos(turn * 2)), 26), 0.62f * MathF.Pow(MathF.Abs(MathF.Sin(turn * 2)), 26));
                    float reach = MathF.Max(core * ragged, ray * spike);
                    if (far > reach) continue;
                    float deep = far / reach;
                    // Last it is hollow: only its rim still flies out.
                    if (step == 4 && far < core * 0.72f) continue;
                    image[x, y] = deep < 0.55f || step == 4 && deep < 0.86f ? White : deep < 0.8f ? Pale : Sky.WithAlpha(235);
                }
            return image;
        }

        // ---- Its name: the stars of the galaxy come round and in, and are it. ----

        public const int NameFrames = 7;

        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, NameFrames - 1);
            float come = new[] { 0.12f, 0.36f, 0.62f, 0.84f, 1, 1, 1 }[frame], full = new[] { 0, 0, 0, 0.35f, 0.75f, 1, 1 }[frame];
            float cx = w / 2f, cy = h / 2f;
            // The cloud they come out of, wound about the word, thinning as it is used up.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = (y + 0.5f - cy) * w / h * 0.8f, far = MathF.Sqrt(dx * dx + dy * dy) / (w * 0.5f);
                    float near = words.Out(x, y), arm = 0.5f + 0.5f * MathF.Cos(MathF.Atan2(dy, dx) * 2 + 5 * MathF.Log(far + 0.12f) + come * 3 + 2 * (UltimateArt.Smooth(x / 20f, y / 14f, 511) - 0.5f));
                    float cloud = arm * Math.Clamp(1.25f - far * 1.15f, 0, 1) * (1 - 0.45f * come) + 0.16f * (PixelNoise.Value(x / 2, y / 2, 512) - 0.5f);
                    if (cloud > 0.62f) image[x, y] = Rose.Mix(Violet, 0.4f).WithAlpha(225);
                    else if (cloud > 0.44f) image[x, y] = Blue.WithAlpha(215);
                    else if (cloud > 0.26f) image[x, y] = Navy.WithAlpha(200);
                    // Dark close round the letters, so that they are read off anything.
                    if (near < 7 && full > 0) image[x, y] = near < 3 ? Deep : Deep.WithAlpha((int)(235 * Math.Min(1, full * 1.4f) * Math.Clamp((8 - near) / 4, 0, 1)));
                }
            // The letters themselves, as they fill.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!words[x, y]) continue;
                    float rim = words.In(x, y), down = words.Down(y), slant = down + 0.25f * (UltimateArt.Smooth(x / 16f, y / 10f, 513) - 0.5f);
                    if (PixelNoise.Value(x / 2, y / 2, 514) >= full) continue;
                    var body = slant < 0.26f ? White : slant < 0.5f ? Pale : slant < 0.74f ? Sky.Mix(Pale, 0.35f) : Rose.Mix(Pale, 0.4f);
                    if (rim <= 1.2f) body = White;
                    else if (PixelNoise.Value(x, y, 515) < 0.05f) body = White;
                    image[x, y] = body;
                }
            if (come >= 1 && full >= 1)
            {
                // Whole: a few of them still shine.
                for (int k = 0; k < 7; k++)
                {
                    int x = (int)(w * (k + 0.3f + 0.4f * PixelNoise.Value(k, frame, 516)) / 7), y = (int)(h * (0.2f + 0.6f * PixelNoise.Value(k, 3, 517)));
                    if (words.Out(x, y) > 6 && !words[x, y]) continue;
                    Shine(image, x, y, 3 + (k + frame) % 3);
                }
                return image;
            }
            // Those still on their way: every star has a place in a letter, and comes round to it from outside.
            for (int y = 0; y < h; y += 2)
                for (int x = 0; x < w; x += 2)
                {
                    if (!words[x, y] || PixelNoise.Value(x, y, 518) > 0.4f) continue;
                    float late = 0.35f * PixelNoise.Value(x, y, 519), t = Math.Clamp((come - late) / (1 - late), 0, 1);
                    t = t * t * (3 - 2 * t);
                    float dx = x - cx, dy = (y - cy) * 2.2f, turn = (1 - t) * 1.9f, swell = 1 + (1 - t) * (0.5f + 0.7f * PixelNoise.Value(x, y, 520));
                    float sx = (dx * MathF.Cos(turn) - dy * MathF.Sin(turn)) * swell, sy = (dx * MathF.Sin(turn) + dy * MathF.Cos(turn)) * swell / 2.2f * (0.55f + 0.45f * t);
                    int ax = (int)(cx + sx), ay = (int)(cy + sy);
                    var color = PixelNoise.Value(x, y, 521) < 0.5f ? White : Pale;
                    if (image.Inside(ax, ay)) image[ax, ay] = color;
                    if (image.Inside(ax + 1, ay)) image[ax + 1, ay] = color;
                    if (PixelNoise.Value(x, y, 522) < 0.06f) Shine(image, ax, ay, 3);
                }
            return image;
        }

        static void Shine(PixelImage image, int x, int y, int reach)
        {
            for (int d = -reach; d <= reach; d++)
            {
                var color = Math.Abs(d) <= 1 ? White : Pale;
                if (image.Inside(x + d, y)) image[x + d, y] = color;
                if (image.Inside(x, y + d)) image[x, y + d] = color;
            }
        }
    }
}

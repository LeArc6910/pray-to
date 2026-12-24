using System;
using System.Collections.Generic;

namespace Game.Client
{
    // Where the lava titan's second-phase finisher is fought (WorldView.LavaTitan.Ultimates.cs, Docs/Bosses.md 대지 균열):
    // the top of a pillar of layered rock in a canyon, lava running deep down round it, and the cracks through it that
    // look down into the same lava. Earth colours, unlike the titan's hall of black stone. Everything is asked for by the
    // pixel from the middle of the hall, y down.
    static class TitanCanyonArt
    {
        // The place: Across by Across pictures of UltimateArt.ChunkSize; the cracks lie in the middle three by three.
        public const int Across = 5, CrackAcross = 3, Openings = 4;
        const int Size = UltimateArt.ChunkSize, Drop = 30, Wall = 222, Outer = 277;

        static readonly Rgba[] Top = { new Rgba(43, 35, 35), new Rgba(50, 40, 38), new Rgba(57, 46, 42) };
        static readonly Rgba Lip = new Rgba(88, 68, 57), Speck = new Rgba(70, 56, 50), Under = new Rgba(27, 20, 23);
        static readonly Rgba[] Strata = { new Rgba(128, 74, 48), new Rgba(94, 50, 38), new Rgba(150, 96, 62), new Rgba(78, 40, 34), new Rgba(112, 62, 42) };
        static readonly Rgba DeepDark = new Rgba(24, 13, 17), DeepRock = new Rgba(38, 20, 22), DeepLit = new Rgba(74, 28, 22);
        static readonly Rgba FlowCrust = new Rgba(66, 22, 18), FlowDeep = new Rgba(142, 40, 18), FlowMain = new Rgba(212, 82, 26), FlowHot = new Rgba(250, 156, 58);
        public static readonly Rgba Beyond = new Rgba(24, 15, 18);

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);
        static float Far(float x, float y) => MathF.Sqrt(x * x + y * y);

        // Pixels in from the pillar's edge, less than nought off it.
        static float Inside(int x, int y, float rim) => rim * 16 + 6 + 7 * (Smooth(x / 9f, y / 9f, 601) - 0.5f) - Far(x, y);

        static int Level(int x, int y) => (int)(7 * (0.72f * Smooth(x / 47f, y / 33f, 602) + 0.28f * Smooth(x / 17f, y / 13f, 603)));

        // One picture of it. rim: how many tiles out the pillar reaches; only: just what stands out beyond the hall.
        public static PixelImage Floor(int cx, int cy, float rim, bool only = false)
        {
            var image = new PixelImage(Size, Size);
            int left = (int)((cx - Across / 2f) * Size), up = (int)((cy - Across / 2f) * Size);
            for (int py = 0; py < Size; py++)
                for (int px = 0; px < Size; px++)
                {
                    int x = left + px, y = up + py;
                    if (only && Far(x, y) < Outer) continue;
                    image[px, py] = At(x, y, rim);
                }
            return image;
        }

        static Rgba At(int x, int y, float rim)
        {
            float inside = Inside(x, y, rim);
            if (inside > 0) return Plateau(x, y, inside);
            float far = Far(x, y);
            // The face of the pillar, seen under its near edge.
            if (y > 0 && inside > -Drop - 6)
                for (int k = 1; k <= Drop; k++)
                    if (Inside(x, y - k, rim) > 0) return Face(x, y, k, Drop);
            float wall = Wall + 16 * (Smooth(x / 24f, y / 24f, 604) - 0.5f) + 6 * (Smooth(x / 7f, y / 7f, 605) - 0.5f);
            return far > wall ? Terraces(x, y, far - wall) : Gorge(x, y, far, rim * 16 + 6, wall);
        }

        // Worn down in steps, each with a lit lip and a low face under it.
        static Rgba Plateau(int x, int y, float inside)
        {
            int level = Level(x, y);
            if (inside < 1.6f) return Lip;
            for (int k = 1; k <= 3; k++)
                if (Level(x, y - k) > level) return k == 3 ? Under : Strata[((level * 2 + k) % 5 + 5) % 5].Mix(Under, 0.5f);
            if (Level(x, y + 1) < level) return Lip.Mix(Top[1], 0.35f);
            uint grain = PixelNoise.Hash(x, y, 606) % 97;
            return grain == 0 ? Speck : grain == 1 ? Under : Top[(level % 3 + 3) % 3];
        }

        // Layers of red and ochre rock, darker the further down, the lowest lit by the lava.
        static Rgba Face(int x, int y, int k, int drop)
        {
            float down = k / (float)drop, wave = 2.4f * (Smooth(x / 13f, 0, 607) - 0.5f);
            var layer = Strata[(int)((k + wave * 2 + 10) / 4.2f) % 5];
            float gully = Smooth(x / 3.4f, y / 26f, 608);
            var colour = layer.Scale((k < 3 ? 1.12f : 0.95f - 0.62f * down) * (gully < 0.32f ? 0.66f : gully > 0.72f ? 1.12f : 1));
            return down > 0.86f ? colour.Mix(FlowDeep, 0.5f) : colour;
        }

        // The bottom of the canyon: dark rock with the lava winding through it.
        static Rgba Gorge(int x, int y, float far, float rim, float wall)
        {
            float middle = (rim + wall) / 2, half = MathF.Max(9, (wall - rim) * 0.3f), sway = 5 * (Smooth(x / 21f, y / 21f, 609) - 0.5f) * 2;
            float off = MathF.Abs(far - middle - sway);
            if (off > half)
            {
                float lit = Smooth(x / 6f, y / 5f, 610);
                return off < half + 3 ? DeepLit : lit > 0.62f ? DeepRock : DeepDark;
            }
            float heat = 0.6f * Smooth(x / 10f, y / 8f, 611) + 0.4f * Smooth(x / 4f, y / 3.5f, 612) + 0.16f * (1 - off / half) - 0.06f;
            return heat > 0.72f ? FlowHot : heat > 0.55f ? FlowMain : heat > 0.4f ? FlowDeep : FlowCrust;
        }

        // The canyon's own walls, stepping up and away.
        static Rgba Terraces(int x, int y, float up)
        {
            const float Step = 15;
            int level = (int)(up / Step);
            float into = up - level * Step, dark = MathF.Min(1, up / 90);
            var colour = into < 7 ? Strata[(level * 2 + (int)(into / 3)) % 5].Scale(0.62f) : into < 8.2f ? Lip.Scale(0.95f) : Top[level % 3].Scale(Smooth(x / 5f, y / 4f, 613) > 0.7f ? 0.98f : 0.82f);
            return colour.Mix(Beyond, dark);
        }

        // ---- the cracks through it ----

        struct Split { public float Ax, Ay, Bx, By, Wa, Wb; }
        static List<Split> _splits;

        // Out from the middle to the edge, each with a branch or two; as wide as they get, in pixels to each side.
        static List<Split> Splits
        {
            get
            {
                if (_splits != null) return _splits;
                var all = new List<Split>();
                void Run(float x, float y, float way, float reach, float wide, int salt, bool branches)
                {
                    float gone = 0;
                    int i = 0;
                    while (gone < reach && Far(x, y) < 205)
                    {
                        float step = 15 + 12 * PixelNoise.Value(i, salt, 621), turn = way + 1.3f * (PixelNoise.Value(i, salt, 622) - 0.5f);
                        float tx = x + MathF.Cos(turn) * step, ty = y + MathF.Sin(turn) * step * 0.86f;
                        float left = branches ? 1 : 1 - (gone + step) / (reach + 20);
                        all.Add(new Split { Ax = x, Ay = y, Bx = tx, By = ty, Wa = wide * (branches ? 1 : 1 - gone / (reach + 20)), Wb = wide * left });
                        (x, y, gone) = (tx, ty, gone + step);
                        i++;
                        if (branches && (i == 3 || i == 6)) Run(x, y, way + (i == 3 ? 0.8f : -0.9f) * (salt % 2 == 0 ? 1 : -1), 58 + 24 * PixelNoise.Value(i, salt, 623), wide * 0.6f, salt * 10 + i, false);
                    }
                }
                for (int k = 0; k < 5; k++) Run(10 * MathF.Cos(k * 2.6f), 8 * MathF.Sin(k * 2.6f), 0.5f + k * 2 * MathF.PI / 5 + 0.3f * (PixelNoise.Value(k, 0, 624) - 0.5f), 400, 6.2f, k + 1, true);
                return _splits = all;
            }
        }

        // Somewhere along one of them, in pixels from the middle.
        public static (float X, float Y) AlongCrack(int pick)
        {
            var split = Splits[(pick % Splits.Count + Splits.Count) % Splits.Count];
            return ((split.Ax + split.Bx) / 2, (split.Ay + split.By) / 2);
        }

        // How far open a pixel is: over nought it is in a crack.
        static float Gape(float x, float y, float open, List<Split> near)
        {
            float most = -99;
            foreach (var s in near)
            {
                float vx = s.Bx - s.Ax, vy = s.By - s.Ay, u = Math.Clamp(((x - s.Ax) * vx + (y - s.Ay) * vy) / (vx * vx + vy * vy), 0, 1);
                float dx = x - s.Ax - vx * u, dy = y - s.Ay - vy * u;
                most = MathF.Max(most, (s.Wa + (s.Wb - s.Wa) * u) * open - MathF.Sqrt(dx * dx + dy * dy));
            }
            return most;
        }

        // The cracks, one to Openings of the way open, over the floor of a pillar rim tiles out.
        public static PixelImage Cracks(int cx, int cy, int opening, float rim)
        {
            const int Above = 10;
            var image = new PixelImage(Size, Size);
            int left = (int)((cx - CrackAcross / 2f) * Size), up = (int)((cy - CrackAcross / 2f) * Size);
            var near = new List<Split>();
            foreach (var s in Splits)
                if (MathF.Max(s.Ax, s.Bx) > left - 12 && MathF.Min(s.Ax, s.Bx) < left + Size + 12 && MathF.Max(s.Ay, s.By) > up - 22 && MathF.Min(s.Ay, s.By) < up + Size + 12) near.Add(s);
            if (near.Count == 0) return image;
            float open = opening / (float)Openings;
            int deep = 2 + opening;
            var gape = new float[Size, Size + Above + 1];
            for (int y = 0; y < Size + Above + 1; y++)
                for (int x = 0; x < Size; x++)
                {
                    int ax = left + x, ay = up + y - Above;
                    gape[x, y] = Inside(ax, ay, rim) < 3 ? -99 : Gape(ax, ay, open, near) + 2.2f * (Smooth(ax / 4f, ay / 4f, 625) - 0.5f);
                }
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int ax = left + x, ay = up + y;
                    float here = gape[x, y + Above];
                    if (here <= 0)
                    {
                        // The near edge catches the light, the far one is burnt.
                        if (gape[x, y + Above - 1] > 0) image[x, y] = Lip;
                        else if (here > -1.6f) image[x, y] = Under;
                        continue;
                    }
                    int k = 1;
                    while (k <= deep && gape[x, y + Above - k] > 0) k++;
                    if (k <= deep) { image[x, y] = k == 1 ? Under : Face(ax, ay, k + 2, deep + 8); continue; }
                    float heat = 0.55f * Smooth(ax / 7f, ay / 6f, 626) + 0.13f * here;
                    image[x, y] = heat > 0.95f ? FlowHot : heat > 0.55f ? FlowMain : FlowDeep;
                }
            return image;
        }

        // One tile of the bridges over the canyon, a rib of the same rock; its face under it where nothing joins on.
        public const int BridgeFace = 12;
        public static PixelImage Bridge(int kind, bool face, bool ash)
        {
            var image = new PixelImage(16, 16 + BridgeFace);
            for (int y = 0; y < 16 + BridgeFace; y++)
                for (int x = 0; x < 16; x++)
                {
                    if (y < 16)
                    {
                        uint grain = PixelNoise.Hash(x / 2, y / 2, 630 + kind) % 11;
                        var top = Top[grain < 3 ? 0 : grain < 9 ? 1 : 2];
                        image[x, y] = ash ? TitanCraterArt.Ash(x + kind * 16, y, 0.4f) : top;
                    }
                    else if (face && y - 16 < BridgeFace - (int)(4 * PixelNoise.Value(x / 3, kind, 631))) image[x, y] = ash ? TitanCraterArt.Face(x, y - 15) : Face(x + kind * 16, y, y - 15, BridgeFace + 5);
                }
            return image;
        }

        // ---- its name ----

        static readonly Rgba Rock = new Rgba(38, 29, 30), RockLit = new Rgba(62, 47, 44), RockLow = new Rgba(24, 17, 20), Edge = new Rgba(140, 86, 58);
        static readonly Rgba Core = new Rgba(255, 246, 190), Hot = new Rgba(255, 206, 92), Warm = new Rgba(255, 146, 46), Dim = new Rgba(196, 62, 22);

        // Five of them: rock with a hair of light where each stroke will be; the strokes split open from their middles,
        // the light behind brighter and brighter; at the last the whole name open.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            // Where a stroke has opened: so far in from its edge, and earlier where the crack began.
            float shut = new[] { 2.6f, 1.9f, 1.1f, 0.3f, 0 }[frame];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float away = words.Out(x, y);
                    if (words[x, y])
                    {
                        float in_ = words.In(x, y) - shut - (frame > 0 && frame < 4 ? 1.2f * (Smooth(x / 7f, y / 7f, 641) - 0.4f) : 0);
                        if (frame == 0) image[x, y] = in_ > 0 ? Dim : RockLow;
                        else if (in_ > 0 || frame == 4) image[x, y] = frame == 1 ? Warm : frame == 2 ? Hot : words.In(x, y) < 1.5f ? Hot : Core;
                        else image[x, y] = RockLow;
                        continue;
                    }
                    // A slab of rock no wider than the name, broken off unevenly at its ends.
                    float edge = MathF.Min(MathF.Min(x, w - 1 - x) * 0.5f, MathF.Min(y, h - 1 - y)), broken = 1 + 8 * Smooth(x / 9f, y / 9f, 642);
                    if (edge < broken) continue;
                    // The lips of the cracks, thrown up a little as they open.
                    if (frame >= 2 && away < 1.6f) { image[x, y] = words[x, y - 1] || words[x - 1, y] ? Edge : RockLow; continue; }
                    if (away < 3.2f) { image[x, y] = frame >= 3 ? RockLow.Mix(Dim, 0.3f) : RockLow; continue; }
                    int step = (int)(5 * Smooth(x / 23f, y / 11f, 643)), over = (int)(5 * Smooth(x / 23f, (y - 1) / 11f, 643));
                    image[x, y] = edge < broken + 1.3f ? RockLit : over > step ? RockLow : step > (int)(5 * Smooth(x / 23f, (y + 1) / 11f, 643)) ? RockLit : Rock;
                }
            return image;
        }
    }
}

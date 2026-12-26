using System;

namespace Game.Client
{
    // The places of the black hydra's two finishers (Docs/BossUltimate.md), both of water that hides nothing of the marks
    // laid on it. The black pillar's: the face of the lake lying black and still, with the sky and what is coming down out
    // of it upside down in it. The mother's tide's: behind a waterfall, wet rock and the water coming down before it.
    static class HydraWaterArt
    {
        const int S = UltimateArt.ChunkSize;
        public const int Chunks = 5;
        const float Mid = Chunks * S / 2f;

        public static readonly Rgba MirrorDeep = Rgba.Hex("#04090C"), FallsDeep = Rgba.Hex("#050B0D");
        static readonly Rgba[] Sky = { Rgba.Hex("#060C10"), Rgba.Hex("#091318"), Rgba.Hex("#0D1B21"), Rgba.Hex("#13272D"), Rgba.Hex("#1C393C"), Rgba.Hex("#2C5552") };
        static readonly Rgba[] Water = { Rgba.Hex("#0B2A30"), Rgba.Hex("#13505A"), Rgba.Hex("#1F7F86"), Rgba.Hex("#38B1AC"), Rgba.Hex("#6BDCC9"), Rgba.Hex("#AEF5E0"), Rgba.Hex("#F0FFFA") };
        static readonly Rgba[] Rock = { Rgba.Hex("#070C0D"), Rgba.Hex("#0D1415"), Rgba.Hex("#141E1E"), Rgba.Hex("#1D2A29"), Rgba.Hex("#2A3B38") };
        static readonly Rgba[] Strand = { Rgba.Hex("#081517"), Rgba.Hex("#0B2024"), Rgba.Hex("#0F2D32"), Rgba.Hex("#163F44"), Rgba.Hex("#235A5B") };
        static readonly Rgba[] Dry = { Rgba.Hex("#1B1D1A"), Rgba.Hex("#282A24"), Rgba.Hex("#36372E"), Rgba.Hex("#47473B"), Rgba.Hex("#5E5B4A") };

        static float Grain(int x, int y) => ((x & 1) * 2 ^ (y & 1) * 3) / 4f - 0.375f;

        // ---- 검은 물기둥: 검은 호수의 수면 ----

        // Storm cloud lying in the water: long flat rolls of it, every row of them drawn aside by the swell, with a rent
        // where the light comes through, and the dark of the far shore hanging down from the top of it.
        public static PixelImage MirrorFloor(int across, int down)
        {
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
            {
                int py = down * S + j;
                float y = py + 0.5f - Mid;
                // Rows drawn aside together, two or three at a time, as a picture in water is.
                int band = (int)MathF.Floor(py / 3f);
                float pull = 5 * MathF.Sin(band * 0.55f) + 7 * (UltimateArt.Smooth(band / 4f, 2, 801) - 0.5f) + 3 * (PixelNoise.Value(band, 1, 802) - 0.5f);
                for (int i = 0; i < S; i++)
                {
                    int px = across * S + i;
                    float x = px + 0.5f - Mid + pull, dither = Grain(px, py) * 0.09f;
                    float roll = 0.6f * UltimateArt.Smooth(x / 120 + 40, y / 19 + 40, 803) + 0.4f * UltimateArt.Smooth(x / 46 + 40, y / 8 + 40, 804);
                    // The rent: a long tear from the upper left down to the right.
                    float tear = MathF.Abs(y + 70 - x * 0.24f + 34 * (UltimateArt.Smooth(x / 60 + 40, 3, 805) - 0.5f)), open = 14 + 34 * UltimateArt.Smooth(x / 90 + 40, 7, 806);
                    float light = (roll - 0.5f) * 1.45f + 0.38f + (tear < open ? 0.42f * (1 - tear / MathF.Max(1, open)) : 0) + dither;
                    var pixel = Sky[Math.Clamp((int)(light * 5.4f), 0, 5)];
                    // The far shore, upside down: dead trees and the rock they stand on.
                    float shore = 34 + 26 * UltimateArt.Smooth(x / 38 + 40, 9, 807), trunk = PixelNoise.Value((int)MathF.Floor(x / 9), 5, 808);
                    float hangs = y + 292, thin = MathF.Abs(x / 9 - MathF.Floor(x / 9) - 0.5f) * 9;
                    if (hangs < shore || trunk > 0.72f && hangs < shore + 60 * (trunk - 0.5f) * 2 && thin < 1.6f) pixel = MirrorDeep;
                    // Where a row slides over the next it catches the light: short level strokes.
                    if (py % 3 == 0 && UltimateArt.Smooth(x / 15 + 60, band * 0.7f, 809) > 0.77f) pixel = Sky[Math.Min(5, Math.Max(2, (int)(light * 5.4f) + 1))];
                    image[i, j] = pixel;
                }
            }
            return image;
        }

        // What is coming down, as the water has it: on its head, thin where it stands and wide at its far end, wound about
        // itself, and cut into slices by the swell.
        public const int PillarWide = 120, PillarTall = 250, PillarFrames = 4;

        public static PixelImage Pillar(int frame)
        {
            var image = new PixelImage(PillarWide, PillarTall);
            for (int y = 0; y < PillarTall; y++)
            {
                float far = y / (float)PillarTall;
                int band = y / 3;
                float pull = (2 + 5 * far) * MathF.Sin(band * 0.7f + frame * MathF.PI / 2) + 3 * (PixelNoise.Value(band, frame, 811) - 0.5f);
                float half = 9 + 13 * far + 26 * far * far * far, m = PillarWide / 2f + pull + 7 * MathF.Sin(far * 6 + 1);
                // Every so many rows the water shows through it.
                if (y % 6 == 5 && far > 0.3f && PixelNoise.Value(band, 3, 812) > 0.45f) continue;
                for (int x = 0; x < PillarWide; x++)
                {
                    float at = (x + 0.5f - m) / half;
                    if (MathF.Abs(at) > 1) continue;
                    if (far > 0.7f && PixelNoise.Value(x / 2, band, 813) < (far - 0.7f) * 2.6f) continue;
                    // The winding: bands that climb round it.
                    float wind = MathF.Sin(at * 1.9f + y * 0.16f + frame * MathF.PI / 2 + 0.5f * MathF.Sin(y * 0.05f));
                    int tone = MathF.Abs(at) > 0.86f ? 3 : wind > 0.78f ? 3 : wind > 0.35f ? 1 : 0;
                    var pixel = tone == 3 ? Water[2] : tone == 1 ? Water[1] : at < -0.4f ? Water[0] : Sky[0];
                    if (tone == 3 && at < 0 && wind > 0.5f) pixel = Water[3];
                    image[x, y] = pixel.WithAlpha((int)(225 - 90 * far));
                }
            }
            return image;
        }

        // A ring in it, seen a little from the side.
        public const int RingWide = 64, RingTall = 40, RingFrames = 5;

        public static PixelImage Ring(int step)
        {
            var image = new PixelImage(RingWide, RingTall);
            float size = 0.16f + 0.2f * step;
            for (int y = 0; y < RingTall; y++)
                for (int x = 0; x < RingWide; x++)
                {
                    float dx = (x + 0.5f - RingWide / 2f) / (RingWide / 2f), dy = (y + 0.5f - RingTall / 2f) / (RingTall / 2f), far = MathF.Sqrt(dx * dx + dy * dy);
                    for (int k = 0; k < 2; k++)
                    {
                        float off = MathF.Abs(far - size * (1 - 0.42f * k)) * RingTall / 2f;
                        if (off < 0.8f) image[x, y] = (k == 0 ? Water[dy > 0 ? 4 : 3] : Water[2]).WithAlpha(230 - 38 * step);
                    }
                }
            return image;
        }

        // The lake struck: swells going out one after another, each lit along the inside and broken here and there, and what
        // lay in it torn up between them. A quarter, its corner (left bottom) the middle.
        public const int SwellSize = 180;

        public static PixelImage Swell()
        {
            var image = new PixelImage(SwellSize, SwellSize);
            for (int y = 0; y < SwellSize; y++)
                for (int x = 0; x < SwellSize; x++)
                {
                    float dx = x + 0.5f, dy = SwellSize - y - 0.5f, far = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Atan2(dy, dx) / (MathF.PI / 2), wrap = Math.Clamp(MathF.Min(way, 1 - way) * 8, 0, 1);
                    far += 7 * wrap * (UltimateArt.Smooth(way * 9, 1, 821) - 0.5f);
                    for (int k = 0; k < 4; k++)
                    {
                        float at = 172 - k * (26 + 5 * k) - far, thick = 9 - 1.6f * k;
                        if (at < 0 || at > thick) continue;
                        if (UltimateArt.Smooth(way * 14, k * 3 + 1, 822) < 0.24f * wrap) continue;
                        var pixel = at < 1.5f ? Water[6 - k] : at < 3.5f ? Water[4 - Math.Min(k, 2)] : Water[1];
                        image[x, y] = pixel.WithAlpha(at < 3.5f ? 240 - 30 * k : 150);
                    }
                }
            return image;
        }

        // ---- 어미의 해일: 폭포의 안쪽 ----

        // The rock behind the water, in ledges, and the water that clings to it and comes down it in strands; it breaks white
        // on every ledge it meets. All of it goes one way: down.
        public static PixelImage FallsFloor(int across, int down)
        {
            var image = new PixelImage(S, S);
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int px = across * S + i, py = down * S + j;
                    float x = px + 0.5f - Mid, y = py + 0.5f - Mid, dither = Grain(px, py) * 0.1f;
                    // Ledges: the rock's own steps, uneven, each lit on its lip and dark under it.
                    float step = (y + 62 * UltimateArt.Smooth(x / 52 + 40, y / 95 + 40, 831) + 12 * UltimateArt.Smooth(x / 11 + 40, y / 40 + 40, 832)) / 76, under = (step - MathF.Floor(step)) * 76;
                    int row = (int)MathF.Floor(step);
                    float face = 0.6f - under / 130 + 0.35f * (UltimateArt.Smooth(x / 13 + 40, y / 17 + 40, 833) - 0.5f) + dither;
                    var pixel = Rock[Math.Clamp((int)(face * 5), 0, 3)];
                    bool lip = UltimateArt.Smooth(x / 26 + 40, row + 40, 839) > 0.36f;
                    if (under < 1.4f && lip) pixel = Rock[4];
                    else if (under > 72 && lip) pixel = Rock[0];
                    // The strands: where each hangs is the ledge's own, so that they part and meet again.
                    float lean = 5 * (UltimateArt.Smooth(x / 30 + 40, row * 0.8f + 40, 834) - 0.5f) * (under / 76);
                    float thread = UltimateArt.Smooth((x + lean) / 7 + 60, row * 0.35f + 60, 835), fine = PixelNoise.Value((int)MathF.Floor(x + lean), row, 836);
                    if (thread > 0.4f)
                    {
                        float run = UltimateArt.Smooth((x + lean) / 2.4f + 60, y / 34 + 60, 837);
                        float wet = (thread - 0.4f) * 1.5f + 0.5f * run + 0.18f * (fine - 0.5f) + dither;
                        pixel = Strand[Math.Clamp((int)(wet * 5), 0, 4)];
                        // Broken on the lip it comes over.
                        if (lip && under < 5 && PixelNoise.Value(px, py, 838) < 0.62f - under * 0.12f) pixel = under < 2.4f ? Water[2] : Water[1];
                    }
                    image[i, j] = pixel;
                }
            return image;
        }

        // A sheet of it on its way down before the rock: ragged at its foot, thinning upward, all of it let through.
        public const int SheetWide = 40, SheetTall = 150, SheetKinds = 3;

        public static PixelImage Sheet(int kind)
        {
            var image = new PixelImage(SheetWide, SheetTall);
            for (int x = 0; x < SheetWide; x++)
            {
                float middle = 1 - MathF.Abs(x + 0.5f - SheetWide / 2f) / (SheetWide / 2f), own = PixelNoise.Value(x / (kind == 2 ? 1 : 2), kind, 841);
                float foot = SheetTall - 4 - 34 * own * (1.3f - middle), top = SheetTall * (0.72f - 0.7f * middle * (0.45f + 0.55f * PixelNoise.Value(x / 2, kind, 842)));
                if (own < (kind == 2 ? 0.55f : 0.3f)) continue;
                for (int y = (int)top; y < foot; y++)
                {
                    float near = (y - top) / MathF.Max(1, foot - top);
                    if (near < 0.5f && ((x + y) & 1) == 0) continue;
                    var pixel = foot - y < 3 ? Water[5] : foot - y < 9 ? Water[4] : own > 0.8f ? Water[3] : own > 0.55f ? Water[2] : Water[1];
                    image[x, y] = pixel.WithAlpha((int)(40 + 120 * near));
                }
            }
            return image;
        }

        // The third the water keeps off: bare stone, dry and pale and split by the sun, let into the wet at its sides, with
        // the last of the wet running back from it. It points right, its corner at the middle of the left side.
        public const int DryLong = 290, DryTall = 470;

        public static PixelImage DryStone()
        {
            var image = new PixelImage(DryLong, DryTall);
            for (int y = 0; y < DryTall; y++)
                for (int x = 0; x < DryLong; x++)
                {
                    float dx = x + 0.5f, dy = y + 0.5f - DryTall / 2f, far = MathF.Sqrt(dx * dx + dy * dy), way = MathF.Abs(MathF.Atan2(dy, dx)) * 180 / MathF.PI;
                    float side = (57 - way) * MathF.PI / 180 * far + 9 * (UltimateArt.Smooth(far / 12, dy < 0 ? 1 : 2, 851) - 0.5f);
                    if (side < 0 || far > DryLong - 4 || far < 14) continue;
                    if (side < 7 && Grain(x, y) + 0.375f > side / 8 || far > DryLong - 40 && Grain(x, y) + 0.375f > (DryLong - 4 - far) / 38) continue;
                    // Slabs of it, by the nearest of scattered points.
                    int gx = (int)MathF.Floor(x / 34f), gy = (int)MathF.Floor(y / 34f), who = 0;
                    float first = 1e9f, second = 1e9f;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            float ax = (gx + ox + PixelNoise.Value(gx + ox, gy + oy, 852)) * 34, ay = (gy + oy + PixelNoise.Value(gx + ox, gy + oy, 853)) * 34, d = MathF.Sqrt((ax - x) * (ax - x) + (ay - y) * (ay - y));
                            if (d < first) (second, first, who) = (first, d, (gx + ox) * 57 + gy + oy);
                            else if (d < second) second = d;
                        }
                    float lit = 0.42f + 0.4f * (PixelNoise.Value(who, 1, 854) - 0.5f) + 0.4f * (UltimateArt.Smooth(x / 9f, y / 9f, 855) - 0.5f) + Grain(x, y) * 0.12f;
                    var pixel = Dry[Math.Clamp((int)(lit * 5), 0, 3)];
                    if (second - first < 1.3f) pixel = Rock[1];
                    else if (second - first < 2.8f) pixel = Dry[Math.Clamp((int)(lit * 5) + 1, 1, 4)];
                    if (side < 5) pixel = Strand[3];
                    image[x, y] = pixel;
                }
            return image;
        }

        // ---- 이름 ----

        // 검은 물기둥: a drop falls into black water, and as far as its rings have gone the name is seen in it, shaken at
        // first and then still; under it, upside down and dim, the name once more.
        public const int MirrorNameFrames = 7;

        public static PixelImage MirrorName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float cx = w / 2f, cy = (words.Top + words.Bottom) / 2f, half = w / 2f;
            float ring = new[] { 0f, 0.14f, 0.4f, 0.68f, 0.96f, 1.24f, 1.6f }[frame] * half, shakes = new[] { 0, 6, 5, 3.4f, 1.8f, 0, 0 }[frame];
            for (int y = 0; y < h; y++)
            {
                // Two rows go together, each pair its own way.
                float pull = shakes * MathF.Sin(y / 2 * 0.9f + frame * 1.7f);
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx, dy = (y + 0.5f - cy) * 1.9f, far = MathF.Sqrt(dx * dx + dy * dy);
                    if (frame == 0)
                    {
                        // The drop, a finger's breadth over the water, and its own light in it.
                        float up = y + 0.5f - (cy - 15), wide = up < 0 ? 3.4f * (1 + up / 13) : MathF.Sqrt(MathF.Max(0, 14 - up * up));
                        if (up > -13 && up < 3.8f && MathF.Abs(dx) < wide) image[x, y] = dx < -0.6f ? Water[6] : Water[4];
                        else if (MathF.Abs(dy) < 2 && MathF.Abs(dx) < 11) image[x, y] = Water[3];
                        else if (far < 26) image[x, y] = MirrorDeep.WithAlpha(210);
                        continue;
                    }
                    int sx = (int)MathF.Floor(x + pull);
                    bool seen = far < ring;
                    if (seen && words[sx, y])
                    {
                        float down = words.Down(y), rim = words.In(sx, y);
                        image[x, y] = ring - far < 13 && frame < 5 ? Water[6] : rim <= 1.2f && down < 0.45f ? Water[6] : down < 0.36f ? Water[6] : down < 0.6f ? Water[5] : down < 0.82f ? Water[4] : Water[3];
                        continue;
                    }
                    float away = words.Out(sx, y);
                    if (seen && away < 2.4f) { image[x, y] = MirrorDeep; continue; }
                    // The rings themselves, three of them, going out past the letters.
                    bool drawn = false;
                    for (int k = 0; k < 3 && frame < 6; k++)
                    {
                        float at = ring - k * (9 + 5 * k) - far;
                        if (at < 0 || at > 2.6f - 0.5f * k) continue;
                        image[x, y] = k == 0 ? Water[5] : k == 1 ? Water[3].WithAlpha(235) : Water[2].WithAlpha(215);
                        drawn = true;
                        break;
                    }
                    if (drawn) continue;
                    if (seen && away < 5.4f) { image[x, y] = Water[0].WithAlpha(238); continue; }
                    if (!seen) continue;
                    // The name over again under itself.
                    int over = 2 * words.Bottom + 7 - y, lies = (int)MathF.Floor(x + pull + 2.2f * MathF.Sin(y * 0.8f + (frame == 6 ? 1.6f : 0)));
                    if (y > words.Bottom + 3 && words[lies, over] && y % 4 != 0)
                    {
                        float low = (y - words.Bottom - 3) / (float)MathF.Max(1, h - words.Bottom - 3);
                        image[x, y] = (low < 0.35f ? Water[2] : Water[1]).WithAlpha((int)(235 - 130 * low));
                        continue;
                    }
                    // The water it lies in: level strokes, thinning outward.
                    float edge = MathF.Max(MathF.Abs(dx) / half, MathF.Abs(y + 0.5f - h / 2f) / (h / 2f));
                    if (UltimateArt.Smooth(x / 17f + 9, y * 0.5f, 861) > 0.42f + 0.5f * edge) image[x, y] = (y % 3 == 0 ? Water[1] : MirrorDeep).WithAlpha(y % 3 == 0 ? 190 : 205);
                }
            }
            return image;
        }

        // 어미의 해일: water comes down over all of it, and parts over the letters and nowhere else, so that they are left dry
        // in it: bare dark stone, white where the water breaks on their shoulders.
        public const int FallsNameFrames = 7;

        public static PixelImage FallsName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float front = new[] { 0.2f, 0.45f, 0.72f, 1, 1.4f, 1.4f, 1.4f }[frame] * h;
            for (int x = 0; x < w; x++)
            {
                // The sheet is thick in the middle and comes apart into threads at its two ends.
                float end = MathF.Min(x, w - 1 - x), own = PixelNoise.Value(x / 2, 1, 871);
                bool thread = end >= 22 || own < 0.12f + end / 25;
                float foot = front - 15 * own - 5 * PixelNoise.Value(x, 2, 872), ends = h - 1 - 11 * PixelNoise.Value(x / 2, 3, 873), begins = 9 * PixelNoise.Value(x / 3, 4, 874);
                for (int y = 0; y < h; y++)
                {
                    if (y > foot) break;
                    if (words[x, y])
                    {
                        float rim = words.In(x, y);
                        // Lit from the water round it; the stone in it still.
                        image[x, y] = rim <= 1.2f ? Rock[0] : words.Down(y) < 0.3f ? Rock[3] : words.Down(y) < 0.7f ? Rock[2] : Rock[1];
                        continue;
                    }
                    float away = words.Out(x, y);
                    // What it breaks on: a letter a few pixels under this one.
                    int under = 0;
                    for (int d = 1; d <= 5 && under == 0; d++) if (words[x, y + d]) under = d;
                    if (under > 0 && (under <= 3 || PixelNoise.Value(x, y + frame * 5, 875) > 0.4f)) { image[x, y] = Water[6]; continue; }
                    if (away < 2.2f) { image[x, y] = Water[6]; continue; }
                    if (!thread && away > 8 || y < begins || y > ends) continue;
                    if (foot - y < 4 && frame < 4) { image[x, y] = Water[6]; continue; }
                    // Threads of it, each a tone, with brighter runs going down them.
                    float run = UltimateArt.Smooth(x * 0.8f, (y - frame * 11) / 15f + 60, 876), tone = 0.55f * PixelNoise.Value(x / 2, 5, 877) + 0.6f * run;
                    image[x, y] = away < 4.2f ? Water[4] : tone > 0.86f ? Water[5] : tone > 0.62f ? Water[4] : tone > 0.36f ? Water[3] : Water[2];
                }
            }
            return image;
        }
    }
}

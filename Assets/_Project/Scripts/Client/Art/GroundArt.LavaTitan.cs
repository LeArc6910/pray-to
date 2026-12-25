using System;
using Game.Core;

namespace Game.Client
{
    // The floor the lava titan pours (Docs/Bosses.md 용암 거인): a thick stream between banks of black crust, its front
    // in lobes, and the crust it sets into, of the same outline, whose seams redden as the next heat comes on. A strip
    // runs from its left end, the source, to its right.
    static partial class GroundArt
    {
        // A stream runs its own loop of frames; a crust only flickers. TitanHeats: how hot a crust's seams are, 0 cold.
        public const int TitanFrames = 6, TitanHeats = 4;
        // How far along the pattern repeats: what one loop of frames moves it.
        const int TitanRun = 48;

        public static PixelImage Titan(bool crust, bool strip, int width, int height, int variant, int frame, int heat)
        {
            width = Math.Max(4, width);
            height = Math.Max(4, height);
            var image = new PixelImage(width, height);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float inside = TitanInside(x, y, width, height, strip, 400 + variant, out float off);
                    if (inside <= 0) continue;
                    image[x, y] = crust ? TitanCrust(x, y, inside, off, height, strip, 420 + variant, frame & 1, heat) : TitanLava(x, y, inside, off, strip, 440 + variant, frame % TitanFrames);
                }
            return image;
        }

        // Pixels in from the rim, never outside the shape it is told of; off: 0 along the middle to 1 at the sides.
        static float TitanInside(int x, int y, int width, int height, bool strip, int salt, out float off)
        {
            float cx = width / 2f - 0.5f, cy = height / 2f - 0.5f, half = height / 2f;
            if (!strip)
            {
                float dx = (x - cx) / (width / 2f), dy = (y - cy) / half;
                double angle = Math.Atan2(dy, dx);
                off = (float)Math.Sqrt(dx * dx + dy * dy);
                return (0.93f + 0.04f * (float)Math.Sin(angle * 4 + salt) + 0.03f * (float)Math.Sin(angle * 9 + salt * 2) - off) * half;
            }
            float away = Math.Abs(y - cy);
            off = away / half;
            int side = y < cy ? 0 : 61;
            // Each bank bulges for itself.
            float bank = half * (0.15f * Smooth(x, side, 17, salt) + 0.07f * Smooth(x, side, 6, salt + 1));
            float round = half * (1 - (float)Math.Sqrt(Math.Max(0, 1 - off * off)));
            // The front in lobes, one a little ahead of the next.
            float lobe = 5 * Smooth(y, 7, 12, salt + 2) + 2.5f * Math.Abs((float)Math.Sin(y * 0.24f + salt));
            return Math.Min(half - 0.5f - bank - away, Math.Min(width - 1 - 0.75f * round - lobe - x, x - 0.35f * round - 1.5f * Smooth(y, 3, 5, salt + 3)));
        }

        // Smooth noise that comes round again every so many cells along x.
        static float Round(float u, float v, int cells, int salt)
        {
            int x0 = (int)Math.Floor(u), y0 = (int)Math.Floor(v);
            float tx = u - x0, ty = v - y0;
            tx = tx * tx * (3 - 2 * tx);
            ty = ty * ty * (3 - 2 * ty);
            int a = (x0 % cells + cells) % cells, b = (a + 1) % cells;
            float top = PixelNoise.Value(a, y0, salt) * (1 - tx) + PixelNoise.Value(b, y0, salt) * tx;
            float low = PixelNoise.Value(a, y0 + 1, salt) * (1 - tx) + PixelNoise.Value(b, y0 + 1, salt) * tx;
            return top + (low - top) * ty;
        }

        static Rgba TitanLava(int x, int y, float inside, float off, bool strip, int salt, int frame)
        {
            // The banks it has built itself, black with a lit lip.
            float bank = 3 + 2.5f * PixelNoise.Value(x >> 2, y >> 2, salt);
            if (inside < 1) return RockRim;
            if (inside < bank) return inside > bank - 1.2f ? LavaCrust : PixelNoise.Hash(x / 2, y / 2, salt + 1) % 4 == 0 ? RockMid : RockShade;
            if (inside < bank + 1.4f) return LavaDeep;
            if (!strip) return Lava(x, y, inside, salt, frame % Frames);
            // Drawn out along the way it runs, swaying as it goes.
            float along = x - frame * TitanRun / (float)TitanFrames, across = y + 3.5f * (float)Math.Sin(x * 0.055f + salt);
            float heat = 0.62f * Round(along / 16, across / 6, TitanRun / 16, salt + 2) + 0.38f * Round(along / 8, across / 3.2f, TitanRun / 8, salt + 3) + 0.2f * (1 - off * off) - 0.02f;
            // Rafts of crust riding on it.
            float raft = Round(along / 12, across / 9, TitanRun / 12, salt + 4);
            if (raft > 0.77f) return raft > 0.84f ? RockShade : LavaCrust;
            if (heat > 0.8f) return LavaTip;
            if (heat > 0.66f) return LavaHot;
            if (heat > 0.46f) return LavaMain;
            return heat > 0.33f ? LavaDeep : LavaCrust;
        }

        static Rgba TitanCrust(int x, int y, float inside, float off, int height, bool strip, int salt, int frame, int heat)
        {
            if (inside < 1.2f) return RockRim;
            float seam = Slab(x, y, salt, out uint slab), wide = heat >= 3 ? 2.6f : heat == 2 ? 1.9f : heat == 1 ? 1.4f : 1;
            // The rim is thickest and cools first.
            if (inside < 5) wide *= 0.6f;
            if (seam < wide)
            {
                bool core = seam < wide * 0.45f, lit = PixelNoise.Hash(x / 3, y / 3, salt + 3 + frame) % 4 != 0;
                if (heat >= 3) return core ? LavaTip : lit ? LavaHot : LavaMain;
                if (heat == 2) return core ? lit ? LavaHot : LavaMain : LavaDeep;
                if (heat == 1) return core ? lit ? LavaMain : LavaDeep : RockEmber;
                return PixelNoise.Hash(x / 4, y / 4, salt + 5) % 5 < 2 ? lit ? RockEmber : RockEmberDim : RockRim;
            }
            // Hot, the slabs redden from their edges in.
            if (heat >= 2 && seam < wide + 1.3f) return heat >= 3 ? LavaDeep : LavaCrust;
            // Folded like rope as it was dragged along, the folds bowed out the way it ran.
            float bow = strip ? x + 0.35f * height * off * off : off * height / 2, fold = (float)Math.Sin((bow + 3 * Smooth(x, y, 9, salt + 6) + slab % 7) * 1.05f);
            if (heat >= 3 && fold < -0.6f) return LavaCrust;
            if (fold > 0.72f) return slab % 3 == 0 ? RockLight : RockMid;
            if (fold < -0.55f) return RockShade;
            return (slab >> 5) % 3 == 0 ? RockShade : RockMain;
        }

        // Slabs a good step across: pixels to the nearest seam between two of them.
        static float Slab(int x, int y, int salt, out uint slab)
        {
            const int Cell = 15;
            float ax = x + 2.5f * (Smooth(x, y, 5, salt + 8) - 0.5f), ay = y + 2.5f * (Smooth(x, y, 5, salt + 9) - 0.5f);
            int gx = (int)Math.Floor(ax / Cell), gy = (int)Math.Floor(ay / Cell);
            float first = 99, second = 99;
            slab = 0;
            for (int j = -2; j <= 2; j++)
                for (int i = -2; i <= 2; i++)
                {
                    uint h = PixelNoise.Hash(gx + i, gy + j, salt);
                    float px = (gx + i) * Cell + 1 + h % (Cell - 2), py = (gy + j) * Cell + 1 + (h >> 8) % (Cell - 2);
                    float away = (float)Math.Sqrt((ax - px) * (ax - px) + (ay - py) * (ay - py));
                    if (away < first) { second = first; first = away; slab = h >> 4; }
                    else if (away < second) second = away;
                }
            return second - first;
        }
    }
}

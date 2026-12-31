using System;
using static Game.Client.UltimateArt;

namespace Game.Client
{
    // The place of the black knight's judgement (Docs/BossUltimate.md, WorldView.BlackKnight.Ultimates.cs): his hall
    // floored with six plates of black iron over a fire, the rails round it, the great hammer and its shadow.
    static class KnightIronArt
    {
        public const int PlateWide = 96, PlateHigh = 149, RailSize = 32, SeamLong = 64, SeamHigh = 12;
        public const int HammerWide = 100, HeadHigh = 66, HammerHigh = HeadHigh + 128, ShadowWide = 100, ShadowHigh = 84;

        static readonly Rgba Pit = new Rgba(13, 9, 12), Iron = new Rgba(38, 41, 51), IronLit = new Rgba(86, 93, 110), IronEdge = new Rgba(58, 63, 77), IronDark = new Rgba(22, 24, 31);
        static readonly Rgba Ember = new Rgba(92, 18, 16), Red = new Rgba(188, 38, 22), Hot = new Rgba(255, 128, 48), Yellow = new Rgba(255, 206, 112), White = new Rgba(255, 244, 214);

        public static readonly Rgba PitColor = new Rgba(13, 9, 12);
        public static readonly Rgba BeyondColor = new Rgba(16, 17, 22);

        // One plate, cold: a rolled edge, a row of rivets along it, and the raised strokes that keep a foot from slipping.
        public static PixelImage Plate()
        {
            var image = new PixelImage(PlateWide, PlateHigh);
            for (int y = 0; y < PlateHigh; y++)
                for (int x = 0; x < PlateWide; x++)
                {
                    int left = x, right = PlateWide - 1 - x, top = y, bottom = PlateHigh - 1 - y, side = Math.Min(Math.Min(left, right), Math.Min(top, bottom));
                    // The corners cut.
                    if (Math.Min(left, right) + Math.Min(top, bottom) < 5) continue;
                    float worn = Smooth(x / 21f, y / 15f, 501), grain = PixelNoise.Value(x / 3, y, 502);
                    var iron = Iron.Mix(IronDark, 0.5f * worn).Mix(IronEdge, grain > 0.86f ? 0.3f : 0);
                    if (side == 0) iron = bottom == 0 || right == 0 ? Pit : IronLit;
                    else if (side == 1) iron = bottom == 1 || right == 1 ? IronDark : IronLit.Mix(IronEdge, 0.5f);
                    else if (side < 11) iron = iron.Mix(IronEdge, 0.35f);
                    else if (side == 11) iron = top == 11 || left == 11 ? Pit.Mix(IronDark, 0.5f) : IronEdge;
                    else
                    {
                        // The strokes, one leaning one way and the next the other.
                        int cx = x / 11, cy = y / 11, ox = x % 11 - 5, oy = y % 11 - 5, lean = ((cx + cy) & 1) == 0 ? ox - oy : ox + oy;
                        if (Math.Abs(lean) <= 1 && Math.Abs(ox) <= 3 && side > 15) iron = lean == -1 || lean == 0 && ((cx + cy) & 1) == 0 ? iron.Mix(IronLit, 0.42f) : iron.Mix(IronDark, 0.65f);
                    }
                    image[x, y] = iron;
                }
            void Rivet(int cx, int cy)
            {
                for (int oy = -2; oy <= 2; oy++)
                    for (int ox = -2; ox <= 2; ox++)
                        if (ox * ox + oy * oy <= 5) image[cx + ox, cy + oy] = ox + oy <= -2 ? new Rgba(132, 140, 158) : ox + oy >= 2 ? IronDark : IronEdge.Mix(IronLit, 0.4f);
            }
            for (int k = 0; k < 6; k++)
            {
                int along = 6 + k * (PlateWide - 13) / 5;
                Rivet(along, 6);
                Rivet(along, PlateHigh - 7);
            }
            for (int k = 1; k < 9; k++)
            {
                int along = 6 + k * (PlateHigh - 13) / 9;
                Rivet(6, along);
                Rivet(PlateWide - 7, along);
            }
            return image;
        }

        // The heat in a plate just turned up out of the fire, laid over it: whole at the rim, in clots inward.
        public static PixelImage Heat()
        {
            var image = new PixelImage(PlateWide, PlateHigh);
            for (int y = 0; y < PlateHigh; y++)
                for (int x = 0; x < PlateWide; x++)
                {
                    int across = Math.Min(x, PlateWide - 1 - x), along = Math.Min(y, PlateHigh - 1 - y), side = Math.Min(across, along);
                    if (across + along < 5) continue;
                    float heat = 1.25f - side / 30f + 0.7f * (Smooth(x / 14f, y / 14f, 511) - 0.5f) + 0.3f * (Smooth(x / 5f, y / 5f, 512) - 0.5f);
                    int bayer = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);
                    heat += (bayer / 16f - 0.5f) * 0.12f;
                    image[x, y] = heat > 1.35f ? Yellow : heat > 1.05f ? Hot : heat > 0.6f ? Red : heat > 0.25f ? Red.Mix(Ember, 0.6f) : Ember.WithAlpha(210);
                }
            return image;
        }

        // The fire seen between two plates, a length of it.
        public static PixelImage Seam()
        {
            var image = new PixelImage(SeamLong, SeamHigh);
            for (int x = 0; x < SeamLong; x++)
            {
                float u = (x + 0.5f) / SeamLong, wave = 0.5f + 0.5f * MathF.Sin(u * 6 * MathF.PI) * MathF.Sin(u * 2 * MathF.PI);
                float half = 1.6f + 1.4f * wave;
                for (int y = 0; y < SeamHigh; y++)
                {
                    float off = MathF.Abs(y + 0.5f - SeamHigh / 2f);
                    if (off < half * 0.5f) image[x, y] = White;
                    else if (off < half) image[x, y] = Yellow;
                    else if (off < half + 1) image[x, y] = Hot;
                    else if (off < half + 2 && (x + y & 1) == 0) image[x, y] = Red;
                }
            }
            return image;
        }

        // The iron round the hall: a beam, its flanges and bolts; the hall is under it.
        public static PixelImage Rail()
        {
            var image = new PixelImage(RailSize, RailSize);
            for (int y = 0; y < RailSize; y++)
                for (int x = 0; x < RailSize; x++)
                {
                    int down = RailSize - 1 - y;
                    var iron = down < 2 ? Pit : down < 3 ? IronDark : down < 5 ? IronLit : down < 14 ? Iron.Mix(IronEdge, 0.3f) : down == 14 ? IronEdge : down < 17 ? Pit : down < 26 ? IronDark : new Rgba(16, 17, 22);
                    if (down is >= 6 and <= 12 && (x % 16 == 0 || x % 16 == 1)) iron = x % 16 == 0 ? IronDark : IronEdge;
                    if (Math.Abs(x % 16 - 8.5f) + Math.Abs(down - 9) < 2.6f) iron = x % 16 < 8 || down > 9 ? new Rgba(120, 128, 146) : IronDark;
                    image[x, y] = iron;
                }
            return image;
        }

        // The great hammer coming down on its face: the haft up out of sight, the head at the bottom.
        public static PixelImage Hammer()
        {
            var image = new PixelImage(HammerWide, HammerHigh);
            int top = HammerHigh - HeadHigh;
            for (int y = 0; y < HammerHigh; y++)
                for (int x = 0; x < HammerWide; x++)
                {
                    int left = x, right = HammerWide - 1 - x;
                    if (y < top)
                    {
                        // The haft, bound with wire.
                        int off = x - HammerWide / 2;
                        if (off < -8 || off > 7) continue;
                        image[x, y] = off == -8 || off == 7 ? Pit : (y + off / 3) % 9 < 2 ? IronDark : off < -4 ? IronLit : off < 2 ? IronEdge : Iron;
                        continue;
                    }
                    int from = y - top, bottom = HammerHigh - 1 - y;
                    // Waisted: the striking face wider than the head over it.
                    int inset = from < 8 ? 16 - from : bottom < 18 ? 0 : 7;
                    if (left < inset || right < inset || bottom < 2 && Math.Min(left, right) < 3) continue;
                    bool rim = left == inset || right == inset || from == 0 || bottom == 0;
                    var iron = rim ? Pit : left - inset < 4 ? IronLit : from is > 0 and < 4 ? IronLit : right - inset < 6 ? IronDark : Iron.Mix(IronEdge, 0.45f * Smooth(x / 9f, y / 7f, 521));
                    if (!rim && bottom == 17) iron = IronLit;
                    if (!rim && bottom < 6) iron = bottom < 3 ? Hot : Red;
                    // A band round it and his house's mark burning in it.
                    if (!rim && from is >= 12 and <= 14) iron = from == 12 ? IronLit : IronDark;
                    int mx = Math.Abs(x - HammerWide / 2), my = from - 30;
                    if (mx + Math.Abs(my) is <= 12 and >= 9 || mx <= 1 && Math.Abs(my) <= 8 || Math.Abs(my + 3) <= 1 && mx <= 5) iron = mx + Math.Abs(my) > 11 ? Red : Hot;
                    image[x, y] = iron;
                }
            return image;
        }

        // A round of dark that thins out in steps, white for the colour it is given.
        public static PixelImage Dim()
        {
            var image = new PixelImage(38, 30);
            for (int y = 0; y < 30; y++)
                for (int x = 0; x < 38; x++)
                {
                    float r = (float)Math.Sqrt((x - 18.5f) * (x - 18.5f) / 361 + (y - 14.5f) * (y - 14.5f) / 225);
                    if (r < 1) image[x, y] = new Rgba(255, 255, 255, r < 0.6f ? 255 : r < 0.8f ? 170 : 80);
                }
            return image;
        }

        // The same mark as it is left in the floor: hot in the middle of its lines, black round them.
        public static PixelImage Mark()
        {
            var image = new PixelImage(29, 29);
            bool On(int x, int y)
            {
                int mx = Math.Abs(x - 14), my = y - 14;
                return mx + Math.Abs(my) is <= 12 and >= 10 || mx <= 1 && Math.Abs(my) <= 8 || Math.Abs(my + 3) <= 1 && mx <= 5;
            }
            for (int y = 0; y < 29; y++)
                for (int x = 0; x < 29; x++)
                {
                    if (On(x, y)) image[x, y] = Math.Abs(x - 14) + Math.Abs(y - 14) == 12 ? Red : Hot;
                    else if (On(x - 1, y) || On(x + 1, y) || On(x, y - 1) || On(x, y + 1)) image[x, y] = Pit;
                }
            return image;
        }

        // The shadow it casts, white for the colour it is given: thinned out at its edge.
        public static PixelImage Shadow()
        {
            var image = new PixelImage(ShadowWide, ShadowHigh);
            for (int y = 0; y < ShadowHigh; y++)
                for (int x = 0; x < ShadowWide; x++)
                {
                    float side = MathF.Min(MathF.Min(x + 0.5f, ShadowWide - x - 0.5f), MathF.Min(y + 0.5f, ShadowHigh - y - 0.5f));
                    float cut = MathF.Min(x + 0.5f, ShadowWide - x - 0.5f) + MathF.Min(y + 0.5f, ShadowHigh - y - 0.5f);
                    side = MathF.Min(side, (cut - 14) * 0.7f);
                    int bayer = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);
                    if (side / 9 > (bayer + 0.5f) / 16) image[x, y] = Rgba.White;
                }
            return image;
        }

        // A nail as long as a man is tall, driven in.
        public static PixelImage Nail()
        {
            const int w = 14, h = 40;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int off = x - w / 2, half = y < 6 ? 6 : 3;
                    if (y == 0 && Math.Abs(off) > 4 || off < -half || off >= half) continue;
                    bool rim = off == -half || off == half - 1 || y == 0 || y == 5;
                    image[x, y] = rim ? Pit : y > h - 7 ? y > h - 4 ? Hot : Red : off < 0 ? IronLit : IronEdge;
                }
            return image;
        }

        // ---- the name ----

        public const int NameFrames = 5;

        // The name struck into a plate of black iron, white hot, and cooling: the plate stays black, the letters never
        // go out. Whatever its length: the plate is as wide as the picture.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int across = Math.Min(x, w - 1 - x), along = Math.Min(y, h - 1 - y), side = Math.Min(across, along);
                    if (across + along < 6) continue;
                    bool lower = h - 1 - y == side || w - 1 - x == side;
                    var iron = side == 0 ? Pit : side == 1 ? lower ? IronDark : IronLit : side == 2 ? IronEdge : IronDark.Mix(Iron, 0.5f * Smooth(x / 19f, y / 9f, 531));
                    if (Math.Abs(across - 9) + Math.Abs(along - 9) < 4) iron = across + along < 18 && !lower ? IronLit : IronEdge;
                    image[x, y] = iron;
                }
            // The heat gone into the iron round the letters, less in each picture.
            float reach = frame == 0 ? 3 : 9.5f - 1.9f * frame;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!words[x, y])
                    {
                        float far = words.Out(x, y);
                        if (far <= 1.5f) image[x, y] = frame < 2 ? Red : Pit;
                        else if (far < reach && ((x + y & 1) == 0 || far < reach * 0.5f)) image[x, y] = far < reach * 0.4f ? Red.Mix(Ember, 0.4f + 0.12f * frame) : Ember;
                        continue;
                    }
                    float down = words.Down(y);
                    bool upper = !words[x, y - 1], under = !words[x, y + 1];
                    // Sunk into the plate: the dark of the cut along its upper edge, the lit lip along its lower one.
                    image[x, y] = frame switch
                    {
                        0 => White,
                        1 => upper ? Yellow : White,
                        2 => upper ? Hot : down < 0.7f ? White.Mix(Yellow, 0.4f) : Yellow,
                        3 => upper ? Red : under ? White : Yellow.Mix(Hot, Math.Clamp(down - 0.3f, 0, 0.6f)),
                        _ => upper ? Red : under ? White : new Rgba(255, 190, 112).Mix(Hot, Math.Clamp(down - 0.35f, 0, 0.5f)),
                    };
                }
            return image;
        }
    }
}

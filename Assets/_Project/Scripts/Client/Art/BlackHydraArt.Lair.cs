using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The bed of the black lake (EB9) with its water drawn off: wet mud in the rings the water left as it sank, smooth
    // stones, weed lying the way it was pulled, the bones of something large and a boat that did not come back up, black
    // water standing in the hollows and still going slowly round at the edge. All of it dark, flat and low in contrast:
    // nothing here may be taken for a mark on the ground.
    static partial class BlackHydraArt
    {
        // A tile past the room's widest on either side, so that the wet foot of the wall is in it too.
        const int BedTiles = 37;
        public const int BedSize = BedTiles * TileArt.Size;
        const float Shore = Core.World.CraterReach + 0.5f;

        // The hollows with water left in them: where from the middle and how wide, in tiles (up is up). None near the
        // middle, where it lies, and none round: a round one would look like a blow about to land.
        internal static readonly (float X, float Y, float Wide, float High)[] Pools =
        {
            (-9.6f, 6.2f, 2.9f, 1.3f), (7.4f, 9.4f, 2.5f, 1.0f), (11.8f, -1.6f, 1.9f, 1.4f), (5.6f, -10.2f, 3.1f, 1.2f), (-7.2f, -8.6f, 2.3f, 1.0f), (-12.6f, -1.4f, 1.5f, 1.1f), (0.8f, 12.6f, 1.7f, 0.7f),
        };

        static readonly Rgba Mud = Rgba.Hex("2B3230"), MudDark = Rgba.Hex("171D1D"), MudDry = Rgba.Hex("4A5048"), Pebble = Rgba.Hex("3A4444"), PebbleLight = Rgba.Hex("5E6D6A"), PebbleDark = Rgba.Hex("12181A"),
            Weed = Rgba.Hex("39432B"), WeedDark = Rgba.Hex("1D2418"), Bone = Rgba.Hex("6E7164"), BoneLight = Rgba.Hex("8E907D"), BoneDark = Rgba.Hex("35392F"),
            Plank = Rgba.Hex("40372D"), PlankLight = Rgba.Hex("5A4E3F"), PlankDark = Rgba.Hex("1C1814");

        static float Lerp01(float t) => t * t * (3 - 2 * t);

        // Even noise over so many pixels.
        static float Drift(float x, float y, float cell, int salt)
        {
            x /= cell;
            y /= cell;
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = Lerp01(x - ix), fy = Lerp01(y - iy);
            float top = PixelNoise.Value(ix, iy, salt) * (1 - fx) + PixelNoise.Value(ix + 1, iy, salt) * fx;
            float low = PixelNoise.Value(ix, iy + 1, salt) * (1 - fx) + PixelNoise.Value(ix + 1, iy + 1, salt) * fx;
            return top * (1 - fy) + low * fy;
        }

        // How deep the water stands at a pixel: below 0 is dry, 1 the deepest. The pools, and the water along the wall.
        static float Depth(int px, int py)
        {
            const float m = BedSize / 2f;
            float x = (px + 0.5f - m) / TileArt.Size, y = (m - py - 0.5f) / TileArt.Size;
            float bend = (Drift(px, py, 21, 921) - 0.5f) * 0.95f + (Drift(px, py, 8, 922) - 0.5f) * 0.3f;
            float d = (float)Math.Sqrt(x * x + y * y);
            float deepest = (d - 15.75f) / 1.6f + bend * 0.7f;
            foreach (var pool in Pools)
            {
                float ox = (x - pool.X) / pool.Wide, oy = (y - pool.Y) / pool.High;
                if (ox * ox + oy * oy > 4) continue;
                deepest = Math.Max(deepest, 1 - (float)Math.Sqrt(ox * ox + oy * oy) + bend);
            }
            return Math.Min(1, deepest);
        }

        static bool OnBed(int px, int py)
        {
            int tx = px / TileArt.Size - BedTiles / 2, ty = py / TileArt.Size - BedTiles / 2;
            return tx * tx + ty * ty <= Shore * Shore;
        }

        // The bed itself, over the floor's own tiles.
        public static PixelImage Lakebed()
        {
            var image = new PixelImage(BedSize, BedSize);
            const float m = BedSize / 2f;
            for (int y = 0; y < BedSize; y++)
                for (int x = 0; x < BedSize; x++)
                {
                    if (!OnBed(x, y)) continue;
                    float dx = x + 0.5f - m, dy = y + 0.5f - m, d = (float)Math.Sqrt(dx * dx + dy * dy) / TileArt.Size;
                    float slow = Drift(x, y, 38, 923);
                    float wet = Depth(x, y);
                    // Darker toward the middle, where the water stood longest, and all round what still holds some.
                    float dark = Math.Max(0, 0.5f - d / 22) + Math.Clamp(0.35f + wet, 0, 0.5f) + (slow - 0.5f) * 0.5f;
                    if (dark > 0.12f) image[x, y] = MudDark.WithAlpha((int)(Math.Min(0.72f, dark) * 200));
                    // The rings it left as it sank: a crust of dry silt, broken all along.
                    float ring = d + (Drift(x, y, 44, 924) - 0.5f) * 3.2f + (Drift(x, y, 11, 925) - 0.5f) * 0.4f;
                    foreach (float at in new[] { 5.6f, 8.3f, 10.7f, 12.9f, 14.6f })
                    {
                        float off = (ring - at) * TileArt.Size;
                        if (off < 0 || off >= 2 || Drift(x, y, 9, 926) < 0.42f) continue;
                        image[x, y] = off < 1 ? MudDry.WithAlpha(150) : MudDark.WithAlpha(190);
                    }
                    if (wet < -0.35f && PixelNoise.Hash(x, y, 927) % 211 == 0) image[x, y] = MudDry.WithAlpha(210);
                }
            Boat(image, m - 8.8f * 16, m + 2.7f * 16);
            Ribs(image, m + 8.6f * 16, m - 4.6f * 16);
            Stones(image, m);
            Weeds(image, m);
            WetWall(image);
            return image;
        }

        // Stones the water has rubbed smooth, in families: a large one with a few small ones by it.
        static void Stones(PixelImage image, float m)
        {
            for (int i = 0; i < 34; i++)
            {
                double way = PixelNoise.Value(i, 1, 931) * Math.PI * 2;
                float far = (4.6f + 11.4f * (float)Math.Sqrt(PixelNoise.Value(i, 2, 931))) * TileArt.Size;
                float cx = m + (float)Math.Cos(way) * far, cy = m + (float)Math.Sin(way) * far;
                int family = 1 + (int)(PixelNoise.Hash(i, 3, 931) % 4);
                for (int k = 0; k < family; k++)
                {
                    float r = k == 0 ? 3.2f + 4.2f * PixelNoise.Value(i, 4, 931) : 1.4f + 1.8f * PixelNoise.Value(i, 5 + k, 931);
                    float ox = k == 0 ? 0 : (PixelNoise.Value(i, 10 + k, 931) - 0.5f) * 26, oy = k == 0 ? 0 : (PixelNoise.Value(i, 15 + k, 931) - 0.5f) * 16;
                    Stone(image, cx + ox, cy + oy, r, r * (0.6f + 0.15f * PixelNoise.Value(i, 20 + k, 931)));
                }
            }
        }

        static void Stone(PixelImage image, float cx, float cy, float rx, float ry)
        {
            for (int y = (int)(cy - ry - 1); y <= cy + ry + 2; y++)
                for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
                {
                    if (!image.Inside(x, y) || !OnBed(x, y)) continue;
                    float ox = (x + 0.5f - cx) / rx, oy = (y + 0.5f - cy) / ry, d = ox * ox + oy * oy;
                    float under = (y - 0.5f - cy) / ry;
                    if (d > 1)
                    {
                        // Sunk in the mud: a dark lip under it.
                        if (ox * ox + under * under <= 1.08f && oy > 0) image[x, y] = PebbleDark.WithAlpha(225);
                        continue;
                    }
                    float lit = -oy * 0.8f - ox * 0.35f;
                    image[x, y] = lit > 0.62f ? PebbleLight : lit > -0.1f ? Pebble : Pebble.Mix(PebbleDark, 0.5f);
                    // Wet: one small shine on the larger.
                    if (rx > 4 && Math.Abs(ox + 0.35f) < 0.2f && Math.Abs(oy + 0.45f) < 0.16f) image[x, y] = Rgba.Hex("8FA6A2");
                }
        }

        // Weed laid flat by the water as it left, all of it pointing in.
        static void Weeds(PixelImage image, float m)
        {
            for (int i = 0; i < 40; i++)
            {
                double way = i * Math.PI * 2 / 40 + (PixelNoise.Value(i, 1, 941) - 0.5f) * 0.5;
                float far = (9.2f + 6.4f * PixelNoise.Value(i, 2, 941)) * TileArt.Size;
                int strands = 2 + (int)(PixelNoise.Hash(i, 3, 941) % 4);
                for (int k = 0; k < strands; k++)
                {
                    float x = m + (float)Math.Cos(way) * far + (PixelNoise.Value(i, 4 + k, 941) - 0.5f) * 9, y = m + (float)Math.Sin(way) * far + (PixelNoise.Value(i, 9 + k, 941) - 0.5f) * 7;
                    double go = way + Math.PI + (PixelNoise.Value(i, 14 + k, 941) - 0.5f) * 0.9;
                    int len = 9 + (int)(PixelNoise.Hash(i, 19 + k, 941) % 15);
                    for (int s = 0; s < len; s++)
                    {
                        go += Math.Sin(s * 0.55 + i + k * 2) * 0.16;
                        x += (float)Math.Cos(go);
                        y += (float)Math.Sin(go) * 0.85f;
                        int px = (int)x, py = (int)y;
                        if (!image.Inside(px, py + 1) || !OnBed(px, py) || !OnBed(px, py + 1)) break;
                        image[px, py] = (s + k) % 5 == 0 ? Weed.Mix(MudDry, 0.5f) : Weed;
                        if (s > 1 && s < len - 2) image[px, py + 1] = WeedDark.WithAlpha(230);
                    }
                }
            }
        }

        static void Beam(PixelImage image, float x0, float y0, float x1, float y1, float bow, int thick, Rgba light, Rgba main, Rgba dark, float buried = 0)
        {
            float length = Math.Max(1, (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)));
            float nx = -(y1 - y0) / length, ny = (x1 - x0) / length;
            int steps = (int)(length * 1.6f);
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps, arch = bow * 4 * t * (1 - t);
                if (t > 1 - buried) break;
                int px = (int)Math.Round(x0 + (x1 - x0) * t + nx * arch), py = (int)Math.Round(y0 + (y1 - y0) * t + ny * arch);
                for (int k = 0; k <= thick; k++)
                {
                    if (!image.Inside(px, py + k)) continue;
                    if (k == thick) { if (image[px, py + k].A < 250) image[px, py + k] = dark.WithAlpha(235); }
                    else image[px, py + k] = k == 0 ? light : main;
                }
            }
        }

        // What lies on its side half in the mud: a back like a ridge and the ribs of one flank, the far ends sunk.
        static void Ribs(PixelImage image, float x, float y)
        {
            for (int i = 0; i < 9; i++)
            {
                float along = i / 8f;
                float sx = x - 44 + along * 92, sy = y - 8 * (float)Math.Sin(along * Math.PI) + along * 9;
                float reach = 15 + 24 * (float)Math.Sin((0.12f + along * 0.8f) * Math.PI);
                if (i > 0 && i < 8) Beam(image, sx, sy + 2, sx - 9 + along * 6, sy + reach, i == 5 ? 3 : -7, 2, BoneLight, Bone, BoneDark, i == 5 ? 0.5f : i % 3 == 1 ? 0.22f : 0.05f);
            }
            for (int i = 0; i < 17; i++)
            {
                float along = i / 16f;
                float sx = x - 48 + along * 98, sy = y - 8 * (float)Math.Sin(along * Math.PI) + along * 9;
                float r = 2.3f + 1.7f * (float)Math.Sin(along * Math.PI);
                Knuckle(image, sx, sy, r + 0.6f, r);
            }
            // Its skull, turned from it.
            Knuckle(image, x - 61, y + 1, 9.5f, 6.2f);
            Knuckle(image, x - 71, y + 4, 6.5f, 3.8f);
            foreach (var (ox, oy) in new[] { (-63, 0), (-62, 0), (-63, 1), (-62, 1), (-61, 1), (-75, 3), (-74, 3) }) image[(int)x + ox, (int)y + oy] = PebbleDark;
            for (int k = 0; k < 4; k++) image[(int)x - 76 + k * 3, (int)y + 8] = BoneDark;
        }

        static void Knuckle(PixelImage image, float cx, float cy, float rx, float ry)
        {
            for (int y = (int)(cy - ry - 1); y <= cy + ry + 2; y++)
                for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
                {
                    float ox = (x + 0.5f - cx) / rx, oy = (y + 0.5f - cy) / ry, d = ox * ox + oy * oy;
                    if (d > 1.35f || !image.Inside(x, y)) continue;
                    if (d > 1) { if (oy > 0 && image[x, y].A < 250) image[x, y] = BoneDark.WithAlpha(220); }
                    else image[x, y] = oy < -0.35f ? BoneLight : oy < 0.45f ? Bone : BoneDark;
                }
        }

        // The boat, gone over on its side: its keel, what ribs it has left, some of the planks still on them, the mast
        // broken off and lying by it.
        static void Boat(PixelImage image, float x, float y)
        {
            // Planks first, those near the keel longest.
            for (int row = 0; row < 5; row++)
            {
                float from = x - 40 + row * 5 + 9 * PixelNoise.Value(row, 1, 951), to = x + 42 - row * 9 - 14 * PixelNoise.Value(row, 2, 951), py = y - 5 - row * 5;
                Beam(image, from, py + 1, to, py - 1, 3, 4, PlankLight.Mix(Plank, 0.45f), Plank, PlankDark);
                for (int k = 0; k < 6; k++)
                {
                    int nail = (int)(from + (to - from) * (k + 0.5f) / 6);
                    image[nail, (int)py + 1] = PlankDark;
                }
                // One stove in.
                if (row == 2) for (int hy = -1; hy < 5; hy++) for (int hx = -8 + Math.Abs(hy - 2); hx < 8 - Math.Abs(hy - 1); hx++) image[(int)x + 4 + hx, (int)py + hy - 1] = MudDark;
            }
            for (int i = 0; i < 7; i++)
            {
                float at = x - 36 + i * 12, tall = 30 - Math.Abs(i - 2.6f) * 3.4f;
                if (i == 4) tall *= 0.45f;
                Beam(image, at, y, at + 5 + i, y - tall, -3, 2, PlankLight, Plank, PlankDark);
            }
            Beam(image, x - 48, y - 4, x + 54, y + 2, 5, 4, PlankLight, Plank, PlankDark);
            Beam(image, x - 48, y - 4, x - 57, y - 24, 3, 3, PlankLight, Plank, PlankDark);
            Beam(image, x - 12, y + 20, x + 50, y + 31, 0, 3, PlankLight, Plank, PlankDark);
            Beam(image, x + 14, y + 17, x + 22, y + 35, 0, 2, PlankLight, Plank, PlankDark);
        }

        // The foot of the wall was under water too: dark and wet to a line, weed still hanging from it.
        static void WetWall(PixelImage image)
        {
            for (int ty = 0; ty < BedTiles - 1; ty++)
                for (int tx = 0; tx < BedTiles; tx++)
                {
                    int left = tx * TileArt.Size, foot = (ty + 1) * TileArt.Size;
                    if (OnBed(left, foot - 1) || !OnBed(left, foot)) continue;
                    for (int x = left; x < left + TileArt.Size; x++)
                    {
                        for (int k = 1; k <= TileArt.FaceHeight; k++) image[x, foot - k] = MudDark.WithAlpha(k == TileArt.FaceHeight ? 90 : 165);
                        if (PixelNoise.Hash(x, ty, 961) % 4 != 0) continue;
                        int hang = 3 + (int)(PixelNoise.Hash(x, ty, 962) % 6);
                        for (int k = 0; k < hang; k++) image[x, foot - TileArt.FaceHeight + k] = k == hang - 1 ? Weed : k == 0 ? WeedDark : Weed.Mix(WeedDark, 0.4f);
                    }
                }
        }

        // The water that is left, drawn pale so that the view can stain it: black while the mother lives in it, clear after
        // (WorldView.HydraLakeClears). Thin at its edges, where the bed shows through.
        public static PixelImage LakeWater()
        {
            var image = new PixelImage(BedSize, BedSize);
            for (int y = 0; y < BedSize; y++)
                for (int x = 0; x < BedSize; x++)
                {
                    if (!OnBed(x, y)) continue;
                    float deep = Depth(x, y);
                    if (deep <= 0) continue;
                    // Long flat bands, as still water shows the dark above it.
                    float band = Drift(x * 0.35f, y * 1.7f, 9, 971);
                    int v = deep < 0.1f ? 236 : deep < 0.3f ? 178 : band > 0.66f ? 172 : band > 0.38f ? 142 : 118;
                    int a = deep < 0.1f ? 120 : deep < 0.2f ? 168 : deep < 0.34f && (x + y) % 2 == 0 ? 190 : 226;
                    if (deep < 0.05f && PixelNoise.Value(x / 3, y / 2, 972) < 0.45f) continue;
                    image[x, y] = new Rgba(v, Math.Min(255, v + 6), Math.Min(255, v + 4), a);
                }
            return image;
        }

        // Light on the water: a flat glint that opens and shuts.
        public const int GlintFrames = 4;
        public static PixelImage LakeGlint(int frame)
        {
            var image = new PixelImage(13, 5);
            int half = 1 + frame * 5 / 3;
            for (int x = -half; x <= half; x++) image[6 + x, 2] = Water[Math.Abs(x) < half * 0.5f ? 5 : 4].WithAlpha(Math.Abs(x) == half ? 130 : 230);
            for (int x = -half / 2; frame > 1 && x <= half / 2; x++)
            {
                image[5 + x, 1] = Water[4].WithAlpha(120);
                if (frame > 2) image[7 + x, 3] = Water[4].WithAlpha(120);
            }
            return image;
        }

        // A thread of foam carried round by the water at the edge, bent as the edge is: seen from any of so many ways.
        public const int FoamTurns = 32;
        public static PixelImage LakeFoam(int turn, int kind)
        {
            const int size = 40;
            var image = new PixelImage(size, size);
            double middle = turn * Math.PI * 2 / FoamTurns;
            float round = 16.2f * TileArt.Size;
            float half = kind == 0 ? 15 : kind == 1 ? 9 : 5;
            for (float s = -half; s <= half; s += 0.4f)
            {
                double way = middle + s / round;
                float x = (float)(Math.Cos(way) - Math.Cos(middle)) * round, y = (float)-(Math.Sin(way) - Math.Sin(middle)) * round;
                // Thinner and fainter toward the end that trails.
                float left = (s + half) / (2 * half);
                int px = (int)Math.Floor(size / 2f + x), py = (int)Math.Floor(size / 2f + y);
                if (left < 0.3f && ((int)(s * 0.7f) & 1) == 0) continue;
                image[px, py] = Water[left > 0.6f ? 5 : 4].WithAlpha((int)(60 + 150 * left));
            }
            return image;
        }
    }
}

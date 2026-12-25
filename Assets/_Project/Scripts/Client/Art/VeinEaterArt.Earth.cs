using System;
using Game.Core;

namespace Game.Client
{
    // The ground the vein eater leaves behind him (Docs/Bosses.md, 그룸): the open furrow of a tunnel of his, tile by
    // tile, and the dug-up earth where a blow of his has landed, with crumbs in it of what he had eaten.
    static partial class VeinEaterArt
    {
        public const int TrenchVariants = 4;

        static readonly Rgba EarthPale = Rgba.Hex("#B08A60"), EarthLit = Rgba.Hex("#8A6646"), EarthMid = Rgba.Hex("#5E4230"),
            EarthDark = Rgba.Hex("#3C281E"), EarthDeep = Rgba.Hex("#24170F");

        // One tile of a furrow. Around: which of the eight tiles round it are dug as well, from the right against the
        // clock (1 right, 2 up right, 4 up, and so on), so that a tunnel that winds is round at its bends.
        public static PixelImage Trench(int around, int variant)
        {
            const int size = 16;
            var image = new PixelImage(size, size);
            bool Dug(int dx, int dy)
            {
                if (dx == 0 && dy == 0) return true;
                int at = dy == 0 ? dx > 0 ? 0 : 4 : dy > 0 ? dx > 0 ? 1 : dx == 0 ? 2 : 3 : dx < 0 ? 5 : dx == 0 ? 6 : 7;
                return (around >> at & 1) != 0;
            }
            // How deep inside the furrow a place is: half at its edge, one well within. Pixels, y up.
            float Within(float x, float y)
            {
                float u = x / size - 0.5f, v = y / size - 0.5f;
                int left = u < 0 ? -1 : 0, low = v < 0 ? -1 : 0;
                u -= left;
                v -= low;
                float below = (Dug(left, low) ? 1 - u : 0) + (Dug(left + 1, low) ? u : 0), above = (Dug(left, low + 1) ? 1 - u : 0) + (Dug(left + 1, low + 1) ? u : 0);
                return below * (1 - v) + above * v;
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = size - y - 0.5f, at = Within(px, py);
                    float ragged = 0.5f + 0.1f * PixelNoise.Value(x >> 1, y >> 1, 400 + variant);
                    if (at < ragged - 0.05f) continue;
                    // The wall on the far side is seen, and is dark; the near lip catches the light.
                    float up = Within(px, py + 3) - at;
                    Rgba c;
                    if (at < ragged + 0.09f) c = up > 0.02f ? EarthPale : EarthLit;
                    else if (up < -0.03f && at < ragged + 0.36f) c = at < ragged + 0.2f ? EarthDeep : EarthDark.Mix(EarthDeep, 0.5f);
                    else
                    {
                        // Its floor: scored by the drills in short curved strokes, pebbles left in it.
                        float score = (y + 3 * MathF.Sin((x + 5 * variant) * 0.42f) + 40) % 5;
                        c = score < 1 ? EarthDeep : score < 2 ? EarthMid : EarthDark;
                        if (PixelNoise.Value(x, y, 420 + variant) > 0.965f) c = EarthPale;
                    }
                    image[x, y] = c;
                }
            return image;
        }

        // Where he struck, instead of cracks and soot: earth turned over in furrows the way the blow went (round and
        // round in a circle, as a drill goes), clods heaped along its edge, and crumbs of the ore. Hollow: only the heap
        // along the edge, where the furrow itself lies open inside.
        public static void Earth(HazardField field, VeinOre ore, int seed, byte[] buffer, bool flip, bool hollow, bool claw = false)
        {
            // One prong of his claw tore it: a deep groove down the middle, broad at his feet and running to a point.
            float reach = Math.Max(1, Math.Max(field.Width, field.Height) * 0.9f);
            var crumbs = ShadesOf(ore);
            int w = field.Width, h = field.Height;
            float turn = MathF.Atan2(field.Sin, field.Cos);
            for (int y = 0; y < h; y++)
            {
                int row = (flip ? h - 1 - y : y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int at = row + x * 4, depth = field.Depth[y * w + x];
                    buffer[at + 3] = 0;
                    if (depth == 0) continue;
                    float heap = PixelNoise.Value(x >> 2, y >> 2, seed), grain = PixelNoise.Value(x, y, seed + 1);
                    // The heap: broken up into clods, lit on top.
                    float ragged = 1 + 5 * heap;
                    if (depth <= ragged)
                    {
                        if (heap > 0.45f && depth > ragged - 3) Dab(buffer, at, depth > ragged - 1.2f ? EarthDark : grain > 0.6f ? EarthPale : EarthLit, 0.95f);
                        continue;
                    }
                    if (hollow) continue;
                    float dx = x + 0.5f - field.OriginX, dy = y + 0.5f - field.OriginY, across, along;
                    if (field.Form == HazardForm.Band || field.Form == HazardForm.Cone)
                    {
                        along = dx * field.Cos - dy * field.Sin;
                        across = dx * field.Sin + dy * field.Cos;
                        // Fanned out from where he stands.
                        if (field.Form == HazardForm.Cone && along > 1) across = across / along * 90;
                    }
                    else
                    {
                        along = MathF.Sqrt(dx * dx + dy * dy);
                        across = along + 9 * (MathF.Atan2(-dy, dx) - turn) / (2 * MathF.PI);
                    }
                    if (claw)
                    {
                        float straight = dx * field.Sin + dy * field.Cos + 4 * MathF.Sin(along * 0.045f + seed);
                        float torn = Math.Min(along * 0.3f, 13 * (1 - 0.8f * along / reach)) - Math.Abs(straight) + 3 * heap;
                        if (torn > 0)
                        {
                            Dab(buffer, at, torn < 1.5f ? EarthDark : torn > 7 && grain > 0.8f ? EarthDark : EarthDeep, 1);
                            continue;
                        }
                        if (torn > -3.5f)
                        {
                            // The lip turned up along it, lit from above.
                            Dab(buffer, at, grain > 0.72f ? EarthPale : torn > -2 ? EarthLit : EarthMid, 1);
                            continue;
                        }
                    }
                    across += 2.2f * MathF.Sin(along * 0.16f + seed);
                    float furrow = across - 9 * MathF.Floor(across / 9);
                    // Broken off here and there, and thinning out towards the edge.
                    bool gap = PixelNoise.Value(x >> 3, y >> 3, seed + 2) > 0.72f;
                    if (!gap && furrow < 2.4f) Dab(buffer, at, furrow < 1.2f ? EarthDeep : EarthDark, 0.85f);
                    else if (!gap && furrow < 3.6f && grain > 0.3f) Dab(buffer, at, EarthLit, 0.8f);
                    else if (depth > ragged + 5 || (x + y & 1) == 0) Dab(buffer, at, EarthMid, 0.42f);
                    if (ore == VeinOre.None || PixelNoise.Value(x >> 1, y >> 1, seed + 3) < 0.966f) continue;
                    Dab(buffer, at, crumbs[(x & 1) + (y & 1) + 1], 1);
                }
            }
        }

        // What stands in the air where his blow lands, pale to dark.
        public static readonly Rgba[] EarthRamp = { new Rgba(206, 172, 124), new Rgba(168, 126, 82), new Rgba(126, 90, 58), new Rgba(88, 62, 42), new Rgba(54, 38, 28) };

        public static bool IsClaw(string beat) => beat.EndsWith("paw", StringComparison.Ordinal);

        static void Dab(byte[] buffer, int at, Rgba c, float alpha)
        {
            buffer[at] = c.R;
            buffer[at + 1] = c.G;
            buffer[at + 2] = c.B;
            buffer[at + 3] = (byte)(255 * alpha);
        }
    }
}

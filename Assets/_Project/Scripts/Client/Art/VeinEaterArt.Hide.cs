using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // The vein eater's hide: the colours of VeinEaterDetail over the same outline and parts (fur, stone shell, steel, cut
    // ore), a furred forearm where a drill has moved away from its shoulder, and a boulder with faces.
    static partial class VeinEaterArt
    {
        // Off: every pixel as it was drawn before.
        public static bool Detailed = true;

        static readonly Dictionary<BossView, PixelImage> Hides = new Dictionary<BossView, PixelImage>();

        static PixelImage HideOf(BossView view)
        {
            if (Hides.TryGetValue(view, out var image)) return image;
            image = PixelImage.FromRows(VeinEaterDetail.Palette, view switch
            {
                BossView.Front => VeinEaterDetail.FrontRows,
                BossView.FrontSide => VeinEaterDetail.FrontSideRows,
                BossView.Side => VeinEaterDetail.SideRows,
                BossView.BackSide => VeinEaterDetail.BackSideRows,
                _ => VeinEaterDetail.BackRows,
            });
            Hides[view] = image;
            return image;
        }

        // Dark to light.
        static readonly Rgba[] Fur = { new Rgba(19, 10, 12), new Rgba(48, 25, 21), new Rgba(65, 35, 27), new Rgba(83, 47, 34), new Rgba(102, 60, 42), new Rgba(122, 75, 51), new Rgba(145, 96, 63) };
        static readonly Rgba[] Stone = { new Rgba(24, 17, 24), new Rgba(48, 39, 44), new Rgba(74, 62, 62), new Rgba(98, 84, 78), new Rgba(122, 107, 97), new Rgba(150, 134, 118), new Rgba(180, 164, 144) };

        // The arm from the shoulder to where the drill is now (canvas pixels): a round of fur, thick at the shoulder, lit from
        // the upper left, in tufts along its length. Its dark rim shows only against what is behind him, never on his body.
        static void Forearm(PixelImage canvas, float fromX, float fromY, float toX, float toY, float half)
        {
            float dx = toX - fromX, dy = toY - fromY, length = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy));
            float ax = dx / length, ay = dy / length;
            float reach = half + 1.6f;
            int x0 = (int)(Math.Min(fromX, toX) - reach), x1 = (int)(Math.Max(fromX, toX) + reach) + 1, y0 = (int)(Math.Min(fromY, toY) - reach), y1 = (int)(Math.Max(fromY, toY) + reach) + 1;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!canvas.Inside(x, y)) continue;
                    float along = Math.Max(0, Math.Min(length, (x - fromX) * ax + (y - fromY) * ay));
                    float ox = x - fromX - ax * along, oy = y - fromY - ay * along, off = (float)Math.Sqrt(ox * ox + oy * oy);
                    float r = half + 0.6f - 0.8f * along / length;
                    if (off > r + 1) continue;
                    if (off > r)
                    {
                        if (canvas[x, y].A == 0) canvas[x, y] = Fur[0];
                        continue;
                    }
                    float nx = ox / r, ny = oy / r, up = (float)Math.Sqrt(Math.Max(0, 1 - nx * nx - ny * ny));
                    float light = 0.5f * up - 0.34f * nx - 0.52f * ny;
                    // Tufts lie along the arm.
                    float across = ox * -ay + oy * ax;
                    light += (PixelNoise.Value((int)Math.Floor(along / 2.4f), (int)Math.Round(across), 77) - 0.5f) * 0.3f;
                    canvas[x, y] = Fur[Math.Max(1, Math.Min(6, 1 + (int)(0.6f + light * 5.4f)))];
                }
        }

        // The ore in the colours of what he has eaten, with a step between each two of the four shades.
        static Rgba OreLit(Rgba c, VeinOre ore, int x, int y, int frame)
        {
            var shades = ShadesOf(ore);
            float light = Math.Max(0, Math.Min(3, (c.G - 50) / 44f));
            int step = (int)(light * 2 + 0.5f), low = step / 2;
            var plain = (step & 1) == 0 || low >= 3 ? shades[low] : shades[low].Mix(shades[low + 1], 0.5f);
            if (ore != VeinOre.Coal) return plain;
            if ((x + 2 * y + frame / 2) % 3 != 0) return low >= 2 ? shades[2] : plain;
            return light >= 1.7f ? Rgba.Hex("#FFC05A") : shades[3];
        }

        // A boulder broken out of the ground: a lit crown, faces with an edge between them, a crack, its foot in shade.
        static void Broken(PixelImage image, int cx, int cy, int r)
        {
            for (int y = -r - 1; y <= r + 1; y++)
                for (int x = -r - 1; x <= r + 1; x++)
                {
                    // The same place as the plain one takes.
                    float d = (x * x) / (float)(r * r) + (y * y) / (float)((r - 1) * (r - 1));
                    if (!image.Inside(cx + x, cy + y) || d > 1.35f) continue;
                    if (d > 1)
                    {
                        image[cx + x, cy + y] = Stone[0];
                        continue;
                    }
                    // Three faces meet at a corner a little up and left of the middle.
                    int fx = x + 2, fy = y + 1;
                    bool crown = fy < 0 && fy < -Math.Abs(fx) * 0.35f + 0.5f;
                    bool lit = !crown && fx <= 0;
                    float light = crown ? 4.9f : lit ? 3.6f : 2.2f;
                    if (!crown && (fx == 0 || fx == 1)) light += fx == 0 ? 0.9f : -0.5f;
                    light -= Math.Max(0, d - 0.55f) * 1.7f * (y > 0 || x > 0 ? 1 : 0.2f);
                    light += (PixelNoise.Value(x + 40, y + 40, 31) - 0.5f) * 1.1f;
                    // A crack down the shaded face.
                    if (!crown && y > -2 && x == 2 + (y & 3) / 2) light -= 1.3f;
                    image[cx + x, cy + y] = Stone[Math.Max(1, Math.Min(6, (int)Math.Round(light)))];
                }
        }
    }
}

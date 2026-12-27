using System;

namespace Game.Client
{
    // The druid's great shapes (Docs/PlayerMotion.md 4): the old tree with a face in its trunk, the dragon whose scales
    // are leaves and its wings, the wolf and the bear the wood sends, and what grows along the floor: roots with a body,
    // a ring of briar, a flower as wide as a room. All of it is wood and leaf: every surface is laid leaf by leaf.
    static partial class SkillFxArt
    {
        public const int WildOak = 0, WildDragon = 128, WildWing = 256, WildWolf = 384, WildBear = 512, WildPaw = 640, WildBriar = 768, WildRoots = 896, WildBloom = 1024, WildThicket = 1152, WildRend = 1280, WildFronds = 1408, WildMoon = 1536;

        // Frames: which of four or its pose, its stage (0 to 3: how far grown, how far open), how far worn (0 to 3), and
        // whether it is the other way round (a beast facing left; the oak in flower).
        public static int WildFrame(int kind, int variant, int stage = 3, int worn = 0, bool other = false) =>
            kind + (variant & 3) + 4 * Math.Clamp(stage, 0, 3) + 16 * Math.Clamp(worn, 0, 3) + (other ? 64 : 0);

        static readonly Rgba[] WildBark = { Rgba.Hex("#E2BE86"), Rgba.Hex("#B08450"), Rgba.Hex("#7C5734"), Rgba.Hex("#4E3622"), Rgba.Hex("#2A1C16") };
        static readonly Rgba[] WildPetal = { Rgba.Hex("#FFFBE6"), Rgba.Hex("#FFE79A"), Rgba.Hex("#F6B552"), Rgba.Hex("#C0702E"), Rgba.Hex("#6A3A22") };

        static partial void DruidArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            if (frame >= WoodOak)
            {
                image = PaintedWood(r, size, frame);
                return;
            }
            int kind = frame & ~127, variant = frame & 3, stage = frame >> 2 & 3, worn = frame >> 4 & 3;
            bool other = (frame & 64) != 0;
            switch (kind)
            {
                case WildOak: image = WildOldOak(r, size, stage, worn, other); break;
                case WildDragon: image = WildLeafDragon(r, size, variant, worn); break;
                case WildWing: image = WildLeafWing(r, size, variant, worn); break;
                case WildWolf: image = WildWoodWolf(r, size, variant, worn); break;
                case WildBear: image = WildWoodBear(r, size, variant, worn); break;
                case WildPaw: image = WildGreatPaw(r, size, worn); break;
                case WildBriar: image = WildBriarRing(r, size, variant, worn); break;
                case WildRoots: image = WildRootStar(r, size, variant, stage, worn); break;
                case WildBloom: image = WildGreatFlower(r, size, variant, stage, worn); break;
                case WildThicket: image = WildUndergrowth(r, size, variant, worn); break;
                case WildRend: image = WildRendMarks(r, size, variant, worn); break;
                case WildMoon: image = WildHungMoon(r, size, variant, worn); break;
                default: image = WildFrondRing(r, size, variant, worn); break;
            }
            if (other && kind != WildOak) image = WildTurned(image);
        }

        static PixelImage WildTurned(PixelImage from)
        {
            var image = new PixelImage(from.Width, from.Height);
            for (int y = 0; y < from.Height; y++)
                for (int x = 0; x < from.Width; x++) image[x, y] = from[from.Width - 1 - x, y];
            return image;
        }

        // What is behind shows where this is empty.
        static void WildOver(PixelImage under, PixelImage image)
        {
            for (int y = 0; y < Math.Min(under.Height, image.Height); y++)
                for (int x = 0; x < Math.Min(under.Width, image.Width); x++)
                    if (image[x, y].A > 0) under[x, y] = image[x, y];
        }

        static void WildWear(PixelImage image, int worn, int salt)
        {
            if (worn <= 0) return;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (WildDrift(x / 7f, y / 6f, salt) * 0.8f + PixelNoise.Value(x, y, salt + 1) * 0.2f < 0.18f + 0.17f * worn) image[x, y] = default;
        }

        // A slow noise without corners: holes eaten into a leaf, not squares.
        static float WildDrift(float x, float y, int salt)
        {
            int ix = (int)x, iy = (int)y;
            float u = x - ix, v = y - iy;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            float top = PixelNoise.Value(ix, iy, salt) * (1 - u) + PixelNoise.Value(ix + 1, iy, salt) * u, low = PixelNoise.Value(ix, iy + 1, salt) * (1 - u) + PixelNoise.Value(ix + 1, iy + 1, salt) * u;
            return top * (1 - v) + low * v;
        }

        // One leaf from its stalk to its point: a pale side and a dark one, a vein between, a dark edge below. Shade is where in
        // the five colours it lies.
        static void WildBlade(PixelImage image, float x, float y, double angle, float length, float wide, Rgba[] r, int shade, bool vein = true)
        {
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle), reach = length / 2 + wide;
            float mx = x + cos * length / 2, my = y + sin * length / 2;
            for (int py = Math.Max(0, (int)(my - reach)); py <= Math.Min(image.Height - 1, my + reach); py++)
            {
                for (int px = Math.Max(0, (int)(mx - reach)); px <= Math.Min(image.Width - 1, mx + reach); px++)
                {
                    float dx = px + 0.5f - x, dy = py + 0.5f - y, along = (dx * cos + dy * sin) / length, off = -dx * sin + dy * cos;
                    if (along < 0 || along > 1) continue;
                    // Widest a third of the way out, drawn to a point.
                    float half = wide * 0.5f * (along < 0.36f ? (float)Math.Sqrt(Math.Max(0, along * (0.72f - along))) / 0.36f : 1 - (along - 0.36f) * (along - 0.36f) / 0.41f);
                    if (Math.Abs(off) > half) continue;
                    bool below = off * cos > 0 || cos == 0 && off * sin < 0;
                    int s = shade + (below ? 1 : 0);
                    if (vein && wide > 5 && Math.Abs(off) < 0.6f) s = shade - 1;
                    if (wide > 4 && below && Math.Abs(off) > half - 1) s = shade + 2;
                    image[px, py] = r[Math.Clamp(s, 0, 4)];
                }
            }
        }

        // A head of leaves: dark ones first, then ever paler ones toward the light above on the left.
        static void WildClump(PixelImage image, float cx, float cy, float rx, float ry, float leaf, Rgba[] r, int seed, int dim = 0)
        {
            int many = Math.Max(10, (int)(rx * ry * 3.4f / (leaf * leaf * 0.34f)));
            for (int pass = 0; pass < 4; pass++)
            {
                float share = pass == 0 ? 1 : pass == 1 ? 0.8f : pass == 2 ? 0.5f : 0.18f, up = pass * 0.13f, tight = 1 - pass * 0.13f;
                for (int i = 0; i < many * share * 0.5f; i++)
                {
                    double a = Noise(i, seed + pass * 31, 271) * Math.PI * 2;
                    float d = (float)Math.Sqrt(Noise(i, seed + pass * 31, 272)) * tight;
                    float u = (float)Math.Cos(a) * d - up * 0.7f, v = (float)Math.Sin(a) * d - up;
                    double way = Math.Atan2(v + 0.35, u) + (Noise(i, seed + pass, 273) - 0.5) * 1.5;
                    float size = leaf * (0.75f + 0.5f * Noise(i, seed + pass, 274));
                    WildBlade(image, cx + u * rx, cy + v * ry, way, size, size * 0.55f, r, Math.Clamp(4 - pass + dim, 0, 4), false);
                }
            }
        }

        static void WildBough(FxSculpture body, float x0, float y0, float r0, float x1, float y1, float r1, int seed, int forks)
        {
            float px = x0, py = y0, pr = r0;
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
            int steps = Math.Max(2, (int)(length / 12));
            for (int i = 1; i <= steps; i++)
            {
                float k = i / (float)steps, off = i == steps ? 0 : (Noise(seed, i, 275) - 0.5f) * Math.Min(12, length * 0.2f), thick = r0 + (r1 - r0) * k;
                float x = x0 + dx * k - dy / length * off, y = y0 + dy * k + dx / length * off;
                body.Limb(px, py, pr, x, y, thick, 0, (Noise(seed, i, 276) - 0.5f) * 0.16f);
                if (forks > 0 && i < steps && i % 2 == 1)
                {
                    float side = (i / 2 + seed) % 2 == 0 ? 1 : -1, reach = length * (0.24f + 0.2f * Noise(seed, i, 277));
                    WildBough(body, x, y, thick * 0.62f, x + (dx / length * 0.8f - dy / length * side * 0.75f) * reach, y + (dy / length * 0.8f + dx / length * side * 0.75f) * reach, 0.7f, seed * 3 + i, forks - 1);
                }
                px = x;
                py = y;
                pr = thick;
            }
        }

        // The old tree, size its width (its height 0.56 of it, its foot at the middle of the lower edge): a trunk like a tower with a
        // brow, two eyes and a mouth in it, boughs right across, and a crown hanging down on both sides.
        static PixelImage WildOldOak(Rgba[] r, int width, int stage, int worn, bool flower)
        {
            int height = width * 56 / 100;
            float s = width / 320f;
            var image = new PixelImage(width, height);
            float grown = stage == 0 ? 0.42f : stage == 1 ? 0.8f : 1;
            float Y(float y) => 178 - (178 - y) * grown;
            // The far side of the crown.
            if (stage >= 2)
                for (int i = 0; i < 9; i++) WildClump(image, (160 + (i - 4) * 32) * s, (30 + Math.Abs(i - 4) * 8) * s, 28 * s, 24 * s, 11 * s, r, 40 + i, 1);
            var body = new FxSculpture(s).Of(WildBark);
            // The feet of it, the trunk in strands, wide at the foot and at the shoulders.
            for (int i = 0; i < 6; i++)
            {
                float side = i < 3 ? -1 : 1, k = i % 3;
                body.Limb(160 + side * (12 + 7 * k), Y(150), 12, 160 + side * (36 + 24 * k), 173 + k, 3.5f - 0.6f * k, -4 - k, -0.06f);
            }
            for (int i = 0; i < 7; i++)
            {
                float side = i - 3, lean = side * 7.5f;
                body.Limb(160 + lean * 1.35f, 176, 11, 160 + lean * 0.95f, Y(132), 9, -Math.Abs(side) * 2, (i & 1) * -0.12f);
                body.Limb(160 + lean * 0.95f, Y(132), 9, 160 + lean * 1.25f, Y(92), 8.5f, -Math.Abs(side) * 2, (i & 1) * -0.12f);
            }
            // The boughs.
            if (stage >= 1)
            {
                for (int i = 0; i < 4; i++)
                {
                    float side = i < 2 ? -1 : 1, low = i % 2;
                    WildBough(body, 160 + side * 16, Y(98 + 6 * low), 9 - 2 * low, 160 + side * (120 - 26 * low) * (stage == 1 ? 0.6f : 1), Y(low > 0 ? 88 : 48), 2, 71 + i, 1);
                }
                WildBough(body, 152, Y(96), 8, 138, Y(20), 2, 81, 1);
                WildBough(body, 168, Y(96), 8, 188, Y(24), 2, 83, 1);
            }
            if (stage >= 1)
            {
                // The face: a brow of bark, a nose like a burl, and the light of it in the eyes and far back in the mouth.
                body.PlatePair(160, 20, -0.1f, 137, Y(119), 156, Y(125), 155, Y(133), 139, Y(131));
                body.Pair(160, 134, Y(116), 3.6f, 156, Y(123), 4.4f, 24, 0.16f);
                body.Limb(160, Y(124), 3.6f, 160, Y(136), 5.6f, 25, 0.1f);
                body.Plate(20, -0.1f, 143, Y(143), 151, Y(140), 169, Y(140), 177, Y(143), 171, Y(152), 160, Y(155), 149, Y(152));
                body.Pair(160, 137, Y(139), 3, 148, Y(158), 3.4f, 22, 0.06f);
                body.Of(r).PlatePair(160, 27, 1, 142, Y(123.5f), 152, Y(127), 151, Y(130.5f), 143, Y(128.5f));
                body.Plate(27, 0.62f, 151, Y(145), 169, Y(145), 165, Y(150), 155, Y(150));
            }
            WildOver(image, body.Draw(r, width, height, 0.94f, 0.55f, 0, 1, WildBark));
            // The near side of the crown: high in the middle, low at both ends, open over the face.
            if (stage >= 2)
            {
                int heads = stage == 2 ? 8 : 15;
                for (int n = 0; n < heads; n++)
                {
                    int i = stage == 2 ? n * 2 : n;
                    float side = i - 7, x = 160 + side * 20.5f, y = 62 - 30 * (float)Math.Cos(side / 7 * 1.5) + (i & 1) * 15 + (Math.Abs(side) > 5 ? 16 : 0), k = stage == 2 ? 0.8f : 1;
                    WildClump(image, x * s, Y(y) * s, 27 * k * s, 21 * k * s, 9.5f * s, r, 60 + i);
                }
                // Strands hanging at the sides.
                for (int i = 0; i < 10; i++)
                {
                    float side = i < 5 ? -1 : 1, x = 160 + side * (72 + 18 * (i % 5)), top = 78, length = 26 + 34 * Noise(i, 3, 278);
                    for (float d = 0; d < length; d += 4) WildBlade(image, (x + 2 * (float)Math.Sin(d * 0.2 + i)) * s, (top + d) * s, Math.PI * (0.5 + ((int)(d / 4) % 2 == 0 ? 0.22 : -0.22)), 8 * s, 4 * s, r, 1 + (i + (int)(d / 8)) % 3, false);
                }
                if (flower)
                    for (int i = 0; i < 17; i++)
                    {
                        float x = 22 + 276 * ((i * 0.618f) % 1f), y = 20 + 62 * Noise(i, 5, 279) + Math.Abs(x - 160) * 0.1f;
                        WildRosette(image, x * s, y * s, (7 + 4 * Noise(i, 6, 279)) * s, i);
                    }
            }
            WildWear(image, worn, 281);
            return image;
        }

        // A flower seen from the front, five petals and a heart.
        static void WildRosette(PixelImage image, float x, float y, float R, int turn)
        {
            for (int k = 0; k < 5; k++)
            {
                double a = (k + turn * 0.3) * Math.PI * 2 / 5;
                WildBlade(image, x, y, a, R, R * 0.85f, WildPetal, k % 2, false);
            }
            for (int py = -1; py <= 1; py++)
                for (int px = -1; px <= 1; px++)
                    if (x + px >= 0 && y + py >= 0 && x + px < image.Width && y + py < image.Height) image[(int)x + px, (int)y + py] = WildPetal[px + py > 0 ? 3 : 2];
        }

        // Scales along a limb from its root to its end, each a leaf laid over the last. Out is where their points go.
        static void WildScales(PixelImage image, float x0, float y0, float r0, float x1, float y1, float r1, float leaf, Rgba[] r, int seed)
        {
            float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
            int rows = Math.Max(1, (int)(length / (leaf * 0.42f)));
            double way = Math.Atan2(-dy, -dx);
            for (int i = 0; i <= rows; i++)
            {
                float k = i / (float)rows, half = r0 + (r1 - r0) * k;
                int across = Math.Max(3, (int)(half * 2 / (leaf * 0.42f)));
                for (int j = 0; j < across; j++)
                {
                    float at = ((j + (i & 1) * 0.5f) / across - 0.45f) * 2;
                    if (Math.Abs(at) > 1) continue;
                    float x = x0 + dx * k - dy / length * at * half, y = y0 + dy * k + dx / length * at * half;
                    // Round: pale where it faces up and left, dark underneath.
                    float light = (dy * at - dx * at * 1.2f) / length;
                    int shade = Math.Clamp((int)(2.1f - 1.5f * light + 0.7f * Noise(i, j, seed)), 1, 4);
                    WildBlade(image, x, y, way + at * 0.5, leaf, leaf * 0.62f, r, shade, leaf > 9);
                }
            }
        }

        // The dragon's neck and head looking right, size its width (as tall); it stands out of the middle of the lower edge.
        // Pose 0 its mouth shut, 1 roaring.
        static PixelImage WildLeafDragon(Rgba[] r, int size, int pose, int worn)
        {
            float s = size / 160f;
            bool roar = pose == 1;
            var image = new PixelImage(size, size);
            float[] nx = { 78, 56, 44, 52, 74 }, ny = { 162, 132, 98, 66, roar ? 44 : 48 }, nr = { 27, 22, 18, 15, 13 };
            // The crest down its back, long leaves standing off it.
            for (int i = 0; i < 26; i++)
            {
                float k = i / 25f * 3.98f;
                int n = (int)k;
                float f = k - n, x = nx[n] + (nx[n + 1] - nx[n]) * f, y = ny[n] + (ny[n + 1] - ny[n]) * f, R = nr[n] + (nr[n + 1] - nr[n]) * f, ax = nx[n + 1] - nx[n], ay = ny[n + 1] - ny[n], l = (float)Math.Sqrt(ax * ax + ay * ay);
                float ox = ay / l, oy = -ax / l;
                WildBlade(image, (x + ox * R * 0.6f) * s, (y + oy * R * 0.6f) * s, Math.Atan2(oy + 0.25, ox - 0.1), (19 + 9 * (i & 1)) * s, 9 * s, r, 1 + (i & 1) * 2);
            }
            for (int n = 0; n < 4; n++)
            {
                WildScales(image, nx[n] * s, ny[n] * s, nr[n] * s, nx[n + 1] * s, ny[n + 1] * s, nr[n + 1] * s, 12 * s, r, 291 + n);
            }
            // The pale plates of its throat.
            for (int i = 0; i < 15; i++)
            {
                float k = i / 14f * 3.7f;
                int n = (int)k;
                float f = k - n, x = nx[n] + (nx[n + 1] - nx[n]) * f, y = ny[n] + (ny[n + 1] - ny[n]) * f, R = nr[n] + (nr[n + 1] - nr[n]) * f, ax = nx[n + 1] - nx[n], ay = ny[n + 1] - ny[n], l = (float)Math.Sqrt(ax * ax + ay * ay);
                WildBlade(image, (x - ay / l * R * 0.35f) * s, (y + ax / l * R * 0.35f) * s, Math.Atan2(ax / l + 0.3, -ay / l), R * 0.75f * s, 7 * s, WildPetal, 1 + (i & 1), false);
            }
            // The head: a long skull under a brow, horns of antler, the jaw hung from under the cheek.
            var head = new FxSculpture(s);
            float tip = roar ? 44 : 60, tilt = roar ? -9 : 0;
            head.Of(WildBark);
            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? -12 : 14, off = i * 6;
                head.Limb(78 - off, 38, 4.4f, 54 - off, 24, 3.4f, z, 0.1f).Limb(54 - off, 24, 3.4f, 30 - off, 20, 1, z, 0.2f).Limb(58 - off, 27, 2.8f, 48 - off, 8, 0.8f, z, 0.2f).Limb(44 - off, 22, 2.2f, 34 - off, 8, 0.8f, z, 0.2f);
            }
            head.Of(null);
            if (roar)
            {
                head.Limb(84, 62, 9, 96, 78, 6.5f, -3, -0.06f).Limb(96, 78, 6.5f, 122, 90, 4, -3);
                head.Of(WildPetal).Plate(-8, 0.62f, 88, 56, 142, 50, 120, 88, 96, 74).Of(null);
            }
            else head.Limb(84, 64, 8, 124, 73, 3.8f, -3, -0.08f);
            head.Ball(84, 48, 15, 4).Limb(88, 50, 12.5f, 122, 58 + tilt, 7.5f, 5).Limb(122, 58 + tilt, 7.5f, 138, 60 + tilt, 6, 5, 0.04f);
            head.Limb(82, 40, 5, 104, 44 + tilt * 0.4f, 3.6f, 16, 0.16f).Ball(138, 55 + tilt, 3.6f, 13, 0.14f);
            head.Of(WildPetal).Plate(24, 1, 91, 47 + tilt * 0.3f, 101, 49 + tilt * 0.4f, 100, 52 + tilt * 0.4f, 93, 51 + tilt * 0.3f);
            for (int i = 0; i < 5; i++)
            {
                float x = 106 + i * 8, y = 64 + tilt * (0.4f + 0.15f * i) - 0.4f * i;
                head.Plate(18, 0.95f, x, y - 1, x + 5, y - 1, x + 2.6f, y + (i == 4 ? 10 : 6));
                if (roar && i < 4) head.Plate(2, 0.9f, 99 + i * 6.4f, 74 + i * 3.2f, 104 + i * 6.4f, 76 + i * 3.2f, 102 + i * 6.4f, 68 + i * 3);
            }
            WildOver(image, head.Draw(r, size, size, 0.95f, 0.8f, 0, 1));
            // Leaves laid back from the brow and the cheek.
            for (int i = 0; i < 9; i++) WildBlade(image, (82 - (i % 3) * 3) * s, (40 + i * 4.2f) * s, Math.PI * (1.12 - i * 0.045), (26 - Math.Abs(i - 3) * 1.6f) * s, 8.5f * s, r, 1 + i % 3);
            // Its foot goes to nothing.
            WildSink(image, 0.86f);
            WildWear(image, worn, 283);
            return image;
        }

        static void WildSink(PixelImage image, float from)
        {
            for (int y = (int)(image.Height * from); y < image.Height; y++)
            {
                float left = 1 - (y - image.Height * from) / (image.Height * (1 - from));
                for (int x = 0; x < image.Width; x++)
                    if (image[x, y].A > 0 && !Thin(x, y, left)) image[x, y] = default;
            }
        }

        // One wing reaching right from its root at the left edge, size its width (as tall, its root 0.62 of the way down): an arm of wood,
        // four fingers, and rows of leaves between. Pose 0 lifted, 1 thrown wide, 2 beaten down.
        static PixelImage WildLeafWing(Rgba[] r, int size, int pose, int worn)
        {
            float s = size / 176f;
            var image = new PixelImage(size, size);
            float rx = 6, ry = 110, wx = pose == 0 ? 54 : pose == 1 ? 72 : 66, wy = pose == 0 ? 42 : pose == 1 ? 46 : 92;
            double from = pose == 0 ? -1.12 : pose == 1 ? -0.52 : 0.1, to = pose == 0 ? 1.5 : pose == 1 ? 1.95 : 2.2;
            float reach = pose == 2 ? 88 : 100;
            // The far leaves are longest and lie under; each row in is shorter and paler.
            for (int row = 0; row < 4; row++)
            {
                int many = 17 - row * 2;
                float longest = row == 0 ? 1 : row == 1 ? 0.76f : row == 2 ? 0.52f : 0.3f;
                for (int i = many - 1; i >= 0; i--)
                {
                    float k = (i + 0.5f * (row & 1)) / (many - 1);
                    double a = from + (to - from) * Math.Min(1, k);
                    // Between two fingers the edge hangs in.
                    float hang = 1 - 0.16f * (float)Math.Abs(Math.Sin(k * Math.PI * 3.5)), far = reach * longest * hang * (1 - 0.32f * k);
                    // The last third are rooted along the arm, back toward the body.
                    float back = Math.Max(0, k - 0.5f) * 2, bx = wx + (rx - wx) * back * 0.86f, by = wy + (ry - wy) * back * 0.86f;
                    float start = far * 0.35f;
                    WildBlade(image, (bx + (float)Math.Cos(a) * start * 0.5f) * s, (by + (float)Math.Sin(a) * start * 0.5f) * s, a, far * s, (17 - row * 1.5f) * s, r, Math.Clamp((row == 0 ? 3 : row == 1 ? 2 : 1) - (k < 0.3f ? 1 : 0) + (i & 1), 0, 4));
                }
            }
            var bones = new FxSculpture(s).Of(WildBark);
            bones.Limb(rx, ry, 7.5f, wx * 0.5f + 1, (ry + wy) / 2 - 7, 6, 0, 0.05f).Limb(wx * 0.5f + 1, (ry + wy) / 2 - 7, 6, wx, wy, 5, 0, 0.05f);
            for (int f = 0; f < 4; f++)
            {
                double a = from + (to - from) * (f / 3.5);
                float far = reach * (1 - 0.32f * f / 3.5f) * 0.94f;
                bones.Limb(wx, wy, 3.4f, wx + (float)Math.Cos(a) * far * 0.5f, wy + (float)Math.Sin(a - 0.06) * far * 0.5f, 2.3f, 2).Limb(wx + (float)Math.Cos(a) * far * 0.5f, wy + (float)Math.Sin(a - 0.06) * far * 0.5f, 2.3f, wx + (float)Math.Cos(a) * far, wy + (float)Math.Sin(a) * far, 0.7f, 2);
            }
            // The hook at its wrist.
            bones.Limb(wx, wy, 4.6f, wx + 4, wy - 15, 0.8f, 6, 0.3f);
            WildOver(image, bones.Draw(r, size, size, 1, 0.5f, 0, 1, WildBark));
            for (int i = 0; i < 12; i++)
            {
                float k = i / 11f, x = rx + (wx - rx) * k, y = ry + (wy - ry) * k - 6 * (float)Math.Sin(k * Math.PI);
                WildBlade(image, x * s, (y + 2) * s, 0.9 + 0.5 * k, 16 * s, 8 * s, r, 1 + (i & 1), true);
            }
            WildWear(image, worn, 285);
            return image;
        }

        // The wolf of the wood from the neck up, facing right, size its height (as wide). Pose 0 howling, 1 its jaws open to bite.
        static PixelImage WildWoodWolf(Rgba[] r, int size, int pose, int worn)
        {
            float s = size / 160f;
            var image = new PixelImage(size, size);
            bool howl = pose == 0;
            // The ruff: long leaves in rows down the neck.
            for (int row = 6; row >= 0; row--)
            {
                float k = row / 6f, cx = howl ? 74 - 14 * k : 62 - 18 * k, cy = howl ? 84 + 58 * k : 86 + 46 * k, half = howl ? 20 + 26 * k : 24 + 20 * k;
                int many = 9 + row;
                for (int i = 0; i < many; i++)
                {
                    float at = i / (many - 1f) * 2 - 1;
                    double a = Math.PI * 0.56 - at * 0.55 + (howl ? 0.08 : 0.34);
                    WildBlade(image, (cx + at * half) * s, (cy - 8 * (1 - at * at)) * s, a, (24 + 6 * Noise(i, row, 287)) * s, 10 * s, r, Math.Clamp((int)(2.6f + at * 0.8f + 1.2f * Noise(row, i, 288)), 1, 4));
                }
            }
            var head = new FxSculpture(s);
            if (howl)
            {
                head.Ball(74, 74, 23, 0).Limb(80, 64, 17, 98, 40, 10.5f, 4).Limb(98, 40, 10.5f, 110, 17, 6.5f, 5, 0.06f).Ball(113, 11, 5, 12, -0.5f);
                head.Limb(92, 76, 9, 116, 50, 5.4f, -5, -0.06f).Limb(116, 50, 5.4f, 124, 37, 3, -5);
                head.Of(WildPetal).Plate(-9, 0.3f, 96, 66, 112, 26, 122, 38, 112, 56).Of(null);
                head.Plate(9, 0.44f, 60, 66, 34, 38, 74, 52).Plate(11, 0.2f, 60, 62, 42, 45, 68, 54).Plate(-8, 0.3f, 72, 56, 58, 24, 88, 48);
                head.Limb(82, 60, 3, 91, 50, 2.2f, 24, -0.55f);
                for (int i = 0; i < 4; i++) head.Of(WildPetal).Plate(14, 0.95f, 104 + i * 3.2f, 45 - i * 8, 107 + i * 3, 38 - i * 8, 112 + i * 2.6f, 44 - i * 7.6f).Of(null);
            }
            else
            {
                head.Ball(66, 68, 25, 0).Limb(76, 64, 18, 104, 62, 12, 4).Limb(104, 62, 12, 132, 60, 7.5f, 5, 0.05f).Ball(138, 55, 5.4f, 12, -0.5f);
                head.Limb(74, 90, 11, 100, 104, 6.5f, -5, -0.06f).Limb(100, 104, 6.5f, 122, 108, 3.6f, -5);
                head.Of(WildPetal).Plate(-9, 0.34f, 80, 76, 136, 66, 120, 104, 90, 98).Of(null);
                head.Plate(9, 0.44f, 54, 54, 24, 26, 72, 44).Plate(11, 0.2f, 54, 50, 34, 33, 66, 46).Plate(-8, 0.3f, 66, 48, 52, 14, 84, 44);
                head.Limb(80, 50, 4, 102, 55, 3, 22, 0.2f);
                head.Of(WildPetal).Plate(28, 1, 85, 56, 97, 59, 95, 62.5f, 87, 61);
                for (int i = 0; i < 6; i++)
                {
                    head.Plate(16, 0.95f, 96 + i * 7, 71 - i, 101 + i * 7, 70 - i, 98.6f + i * 7, (i == 4 ? 86 : 79) - i);
                    if (i < 5) head.Plate(2, 0.9f, 88 + i * 7, 97 + i * 2, 93 + i * 7, 99 + i * 2, 91 + i * 7, (i == 4 ? 86 : 90) + i * 2);
                }
                head.Of(null);
            }
            WildOver(image, head.Draw(r, size, size, 0.95f, 0.8f, 0, 1));
            // The cheek runs out into leaves over the ruff.
            for (int i = 0; i < 9; i++)
                WildBlade(image, (howl ? 62 + i * 3.6f : 52 + i * 3.4f) * s, (howl ? 76 + i * 1.8f : 72 + i * 2.6f) * s, Math.PI * (howl ? 0.86 - i * 0.045 : 0.98 - i * 0.05), (24 - i) * s, 8.5f * s, r, 1 + i % 3);
            WildSink(image, 0.82f);
            WildWear(image, worn, 289);
            return image;
        }

        // The bear of the wood from the chest up, seen from the front, both arms thrown up, size its width (0.8 as tall).
        // Pose 0 its mouth shut, 1 roaring.
        static PixelImage WildWoodBear(Rgba[] r, int width, int pose, int worn)
        {
            float s = width / 200f;
            int height = width * 80 / 100;
            var image = new PixelImage(width, height);
            // The coat: arms, then the shoulders and the chest, leaves pointing down.
            for (int side = -1; side <= 1; side += 2)
            {
                float X(float x) => (100 + side * x) * s;
                WildScales(image, X(82), 48 * s, 15 * s, X(52), 92 * s, 22 * s, 15 * s, r, 301);
                WildClump(image, X(50), 92 * s, 28 * s, 25 * s, 15 * s, r, 303 + side);
            }
            for (int row = 6; row >= 0; row--)
                for (int i = 0; i < 12; i++)
                {
                    float at = i / 11f * 2 - 1, k = row / 6f;
                    WildBlade(image, (100 + at * (50 - 8 * k)) * s, (76 + 66 * k - 8 * (1 - at * at)) * s, Math.PI * (0.5 - at * 0.16), (24 + 5 * Noise(i, row, 304)) * s, 13 * s, r, Math.Clamp((int)(2 + 0.9f * at + 1.6f * Noise(row, i, 305)), 1, 4));
                }
            var body = new FxSculpture(s);
            for (int side = 0; side < 2; side++)
            {
                float F(float x) => side == 0 ? x : 200 - x;
                // Paws as big as its head, five claws on each.
                body.Limb(F(16), 34, 14, F(24), 42, 14, 8);
                for (int i = 0; i < 5; i++)
                {
                    float x = 3 + i * 7, y = 22 - 5 * (float)Math.Sin(i / 4.0 * Math.PI);
                    body.Ball(F(x + 2), y + 3, 5.4f, 16, 0.08f);
                    body.Of(WildPetal).Plate(26, 0.9f, F(x), y, F(x + 4.4f), y, F(x + 0.6f), y - 15).Of(null);
                }
                body.Ball(F(74), 26, 10, -2).Ball(F(73), 26, 5.5f, 6, -0.4f);
            }
            body.Ball(100, 50, 31, 6).Pair(100, 82, 62, 13, 86, 70, 12, 10);
            body.Limb(100, 54, 13, 100, 62, 13.5f, 24, 0.08f).Limb(97, 50, 4.6f, 103, 50, 4.6f, 40, -0.7f);
            body.Pair(100, 78, 37, 5, 94, 43, 4, 26, 0.16f);
            body.Of(WildPetal).PlatePair(100, 34, 1, 80, 44, 91, 47, 89, 50, 81, 48).Of(null);
            if (pose == 1)
            {
                body.Limb(88, 86, 8, 112, 86, 8, 14, -0.04f);
                body.Of(WildPetal).Plate(44, 0.24f, 86, 64, 114, 64, 112, 82, 100, 87, 88, 82);
                body.PlatePair(100, 50, 1, 87, 64, 93, 64, 90.6f, 76).PlatePair(100, 50, 0.9f, 89, 84, 94, 85, 92, 76).Of(null);
            }
            else body.Pair(100, 99, 64, 1.4f, 90, 68, 1.4f, 44, -0.8f);
            WildOver(image, body.Draw(r, width, height, 0.9f, 0.8f, 0, 1));
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 6; i++) WildBlade(image, (100 + side * (23 + i * 0.6f)) * s, (50 + i * 6) * s, side > 0 ? 0.55 + i * 0.16 : Math.PI - 0.55 - i * 0.16, (19 + i) * s, 8 * s, r, 1 + i % 3);
            WildSink(image, 0.8f);
            WildWear(image, worn, 307);
            return image;
        }

        // A great paw coming down, claws to the front (down), size its width.
        static PixelImage WildGreatPaw(Rgba[] r, int size, int worn)
        {
            float s = size / 120f;
            var image = new PixelImage(size, size);
            WildScales(image, 60 * s, -4 * s, 24 * s, 60 * s, 52 * s, 30 * s, 17 * s, r, 311);
            var body = new FxSculpture(s);
            body.Limb(44, 58, 27, 76, 58, 27, 0);
            for (int i = 0; i < 5; i++)
            {
                float x = 16 + i * 22, y = 72 + 10 * (float)Math.Sin(i / 4.0 * Math.PI);
                body.Limb(60 + (x - 60) * 0.7f, 58, 12, x, y, 12, 8, 0.05f);
                body.Of(WildPetal).Limb(x, y + 8, 5.4f, x + (x - 60) * 0.06f, y + 22, 3.6f, 14, 0.1f).Limb(x + (x - 60) * 0.06f, y + 22, 3.6f, x + (x - 60) * 0.02f, y + 34, 0.8f, 14, 0.3f).Of(null);
            }
            WildOver(image, body.Draw(r, size, size, 1, 0.9f, 0, 1));
            for (int i = 0; i < 9; i++) WildBlade(image, (24 + i * 9) * s, (34 + 5 * (i & 1)) * s, Math.PI * (0.5 + (4 - i) * 0.03), 26 * s, 12 * s, r, 1 + i % 3);
            // The arm comes out of nothing.
            for (int y = 0; y < size / 5; y++)
                for (int x = 0; x < size; x++)
                    if (!Thin(x, y, y * 5f / size)) image[x, y] = default;
            WildWear(image, worn, 313);
            return image;
        }

        // Two briars wound round each other in a ring, thorns and leaves on them, size its width (0.7 as tall).
        static PixelImage WildBriarRing(Rgba[] r, int width, int variant, int worn)
        {
            int height = width * 7 / 10;
            var image = new PixelImage(width, height);
            float cx = width / 2f, cy = height / 2f, R = cx * 0.84f, flat = height / (float)width * 0.97f, thick = Math.Clamp(width / 60f, 1.6f, 4.2f), leaf = Math.Clamp(width * 0.075f, 7, 20);
            int waves = Math.Max(6, width / 22), steps = (int)(R * 7);
            (float X, float Y) At(double a, int strand)
            {
                float off = (float)Math.Sin(a * waves + strand * Math.PI + variant) * thick * 1.7f;
                return (cx + (float)Math.Cos(a) * (R + off), cy + (float)Math.Sin(a) * (R + off) * flat);
            }
            int leaves = waves * 4;
            for (int i = 0; i < leaves; i++)
            {
                double a = (i + Noise(i, variant, 321)) / leaves * Math.PI * 2;
                var (x, y) = At(a, i);
                double way = Math.Atan2(Math.Sin(a) * flat, Math.Cos(a)) + ((i & 1) == 0 ? 0.6 : -0.6) + (i % 5 == 0 ? Math.PI : 0);
                WildBlade(image, x, y, way, leaf * (0.7f + 0.5f * Noise(i, variant, 322)), leaf * 0.5f, r, 1 + i % 3);
            }
            for (int strand = 0; strand < 2; strand++)
            {
                for (int i = 0; i < steps; i++)
                {
                    double a = i / (double)steps * Math.PI * 2;
                    bool over = Math.Cos(a * waves + variant) * (strand == 0 ? 1 : -1) > 0;
                    var (x, y) = At(a, strand);
                    int half = (int)Math.Ceiling(thick);
                    for (int py = -half; py <= half; py++)
                        for (int px = -half; px <= half; px++)
                        {
                            float far = px * px + py * py;
                            int ix = (int)x + px, iy = (int)y + py;
                            if (far > thick * thick || ix < 0 || iy < 0 || ix >= width || iy >= height) continue;
                            if (!over && strand == 1) continue;
                            image[ix, iy] = r[far > thick * thick * 0.55f && py + px > 0 ? 4 : py + px < -thick * 0.5f ? 1 : over ? 2 : 3];
                        }
                    if (i % Math.Max(4, steps / (waves * 5)) == 0)
                    {
                        double way = Math.Atan2(Math.Sin(a) * flat, Math.Cos(a)) + (i % 2 == 0 ? 0.3 : Math.PI + 0.3);
                        WildBlade(image, x, y, way, thick * 3.2f, thick * 1.5f, r, 0, false);
                    }
                }
            }
            WildWear(image, worn, 323);
            return image;
        }

        // Roots as thick as a man running out over the floor and parting, size their width (0.72 as tall), stage how far they have come.
        static PixelImage WildRootStar(Rgba[] r, int width, int variant, int stage, int worn)
        {
            int height = width * 72 / 100;
            float s = Math.Max(0.45f, width / 320f), cx = width / 2f / s, cy = height / 2f / s, far = (0.4f + 0.2f * stage) * cx * 0.96f;
            var body = new FxSculpture(s).Of(WildBark);
            int limbs = 9;
            var tips = new (float X, float Y, double A)[limbs];
            for (int i = 0; i < limbs; i++)
            {
                double a = (i + 0.7 * Noise(i, variant, 331)) / limbs * Math.PI * 2;
                float reach = far * (0.74f + 0.24f * Noise(i, variant, 332)), x = cx + (float)Math.Cos(a) * reach, y = cy + (float)Math.Sin(a) * reach * 0.7f;
                WildBough(body, cx + (float)Math.Cos(a) * 8, cy + (float)Math.Sin(a) * 6, 8, x, y, 1, 91 + i + variant * 17, 2);
                tips[i] = (x, y, a);
            }
            var image = body.Draw(r, width, height, 1, 0.5f, 0, 1, WildBark);
            // What sprouts from them.
            for (int i = 0; i < limbs; i++)
                for (int k = 0; k < 3; k++)
                {
                    float at = 1 - 0.2f * k;
                    WildBlade(image, (cx + (tips[i].X - cx) * at) * s, (cy + (tips[i].Y - cy) * at) * s, tips[i].A + (k - 1) * 0.9, 13 * s + 3, 7 * s + 1, r, k);
                }
            WildWear(image, worn, 333);
            return image;
        }

        // A flower lying open on the floor, size its width (0.7 as tall), stage how far it has opened: three rounds of petals and a heart
        // of gold. Variant 0 in the colours given, 1 in its own pale gold.
        static PixelImage WildGreatFlower(Rgba[] r, int width, int variant, int stage, int worn)
        {
            int height = width * 7 / 10;
            var image = new PixelImage(width, height);
            float cx = width / 2f, cy = height / 2f, open = 0.45f + 0.18f * stage;
            var own = variant == 1 ? WildPetal : r;
            for (int round = 0; round < 4; round++)
            {
                int many = round == 0 ? 14 : 12 - round;
                float length = cx * (round == 0 ? 1 : round == 1 ? 0.84f : round == 2 ? 0.6f : 0.37f) * Math.Min(1, open + 0.02f * round);
                for (int i = 0; i < many; i++)
                {
                    double a = (i + round * 0.5) / many * Math.PI * 2;
                    float x = (float)Math.Cos(a), y = (float)Math.Sin(a) * 0.68f, l = (float)Math.Sqrt(x * x + y * y);
                    WildBlade(image, cx + x * 3, cy + y * 3, Math.Atan2(y, x), length * l * 0.98f, length * (round == 0 ? 0.3f : 0.46f), round == 0 ? r : own, (round == 0 ? 2 : round == 1 ? 2 : 1) - (round == 3 ? 1 : 0) + (i & 1));
                }
            }
            float heart = cx * 0.11f;
            for (int y = (int)(cy - heart); y <= cy + heart; y++)
                for (int x = (int)(cx - heart * 1.3f); x <= cx + heart * 1.3f; x++)
                {
                    float u = (x + 0.5f - cx) / heart / 1.3f, v = (y + 0.5f - cy) / heart;
                    if (u * u + v * v < 1) image[x, y] = WildPetal[(x + y) % 3 == 0 ? 0 : u + v < 0 ? 1 : 2];
                }
            WildWear(image, worn, 335);
            return image;
        }

        // Undergrowth: a bank of leaves with long blades standing out of it, size its width (0.6 as tall).
        static PixelImage WildUndergrowth(Rgba[] r, int width, int variant, int worn)
        {
            int height = width * 6 / 10;
            var image = new PixelImage(width, height);
            float leaf = Math.Clamp(width * 0.11f, 7, 18);
            for (int i = 0; i < 9; i++)
            {
                double a = -Math.PI * (0.12 + 0.76 * (i + Noise(i, variant, 341) * 0.7) / 9);
                WildBlade(image, width * (0.5f + 0.24f * (float)Math.Cos(a)), height * 0.66f, a, height * (0.5f + 0.16f * Noise(i, variant, 342)), leaf * 0.75f, r, 2 + (i & 1));
            }
            for (int i = 0; i < 4; i++) WildClump(image, width * (0.24f + 0.17f * i), height * (0.62f - (i % 3 == 0 ? 0 : 0.1f)), width * 0.2f, height * 0.29f, leaf, r, 350 + i + variant * 9);
            WildSink(image, 0.8f);
            WildWear(image, worn, 343);
            return image;
        }

        // Three claws dragged through everything from left to right, size their length (0.6 as tall): spent 0 white hot, then the wood of them, then
        // splinters.
        static PixelImage WildRendMarks(Rgba[] r, int width, int variant, int spent)
        {
            int height = width * 6 / 10;
            var image = new PixelImage(width, height);
            for (int claw = 0; claw < 3; claw++)
            {
                float gap = height * 0.23f, start = width * (0.02f + 0.05f * Math.Abs(claw - 1)), length = width * (claw == 1 ? 0.96f : 0.86f), thick = height * (claw == 1 ? 0.088f : 0.07f) * (1 - 0.2f * spent);
                for (int x = (int)start; x < Math.Min(width, start + length); x++)
                {
                    float k = (x - start) / length, bow = (float)Math.Sin(k * Math.PI), y = height * 0.62f + (claw - 1) * gap - bow * height * 0.26f + (Noise(x / 5, claw + variant * 3, 345) - 0.5f) * 2;
                    // Thin where it goes in, widest late, torn off short.
                    float half = thick * (float)Math.Pow(k, 0.6) * (k > 0.82f ? (1 - k) / 0.18f : 1) + 0.6f;
                    for (int py = (int)(y - half * 1.7f); py <= y + half * 1.7f; py++)
                    {
                        if (py < 0 || py >= height) continue;
                        float far = Math.Abs(py + 0.5f - y) / half;
                        if (far < 0.45f) image[x, py] = r[spent == 0 ? 0 : spent == 1 ? 1 : 3];
                        else if (far < 0.8f) image[x, py] = r[spent == 0 ? 1 : spent == 1 ? 2 : 4];
                        else if (far < 1.1f) image[x, py] = r[Math.Min(4, 2 + spent)];
                        else if (spent == 0) Soft(image, x, py, r[2], (1.7f - far) * 0.9f);
                    }
                    if (Noise(x, claw + variant, 347) < (spent == 0 ? 0.05f : 0.09f)) WildBlade(image, x, y, -0.5 + (Noise(x, claw, 348) - 0.5) * 2.4, width * 0.07f, width * 0.026f, r, 1 + x % 3, false);
                }
            }
            WildWear(image, spent, 346);
            return image;
        }

        // A full moon with its seas, and a wreath of the wood grown round it, size its width and height.
        static PixelImage WildHungMoon(Rgba[] r, int size, int variant, int worn)
        {
            var image = new PixelImage(size, size);
            var stone = new[] { Rgba.Hex("#FFFFF2"), Rgba.Hex("#F4F2D2"), Rgba.Hex("#D8DDB0"), Rgba.Hex("#AEBB8C") };
            float c = size / 2f, across = size * 0.36f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - c) / across, dy = (y + 0.5f - c) / across, d = dx * dx + dy * dy;
                    if (d >= 1) continue;
                    // Lit from the upper left; darker seas, and small pits with a pale lip.
                    float shade = 0.4f + (dx + dy) * 0.5f + (d > 0.8f ? 0.5f : 0) + (WildDrift(x / (size * 0.11f), y / (size * 0.11f), 361 + variant) > 0.58f ? 0.9f : 0);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 2.4f, far = 0.2f + 0.095f * i, px = dx - (float)Math.Cos(a) * far, py = dy - (float)Math.Sin(a) * far, pit = 0.07f + 0.06f * Noise(i, variant, 362), at = (float)Math.Sqrt(px * px + py * py);
                        if (at < pit) shade += px + py < 0 ? 0.9f : 0.3f;
                        else if (at < pit * 1.35f && px + py > 0) shade -= 0.5f;
                    }
                    image[x, y] = stone[Math.Clamp((int)(shade + (Noise(x, y, 363) - 0.5f) * 0.25f), 0, 3)];
                }
            int many = 34;
            for (int round = 0; round < 2; round++)
                for (int i = 0; i < many; i++)
                {
                    double a = Math.PI * 2 * (i + 0.5 * round) / many, away = a + (round == 0 ? 0.9 : -0.7) + (Noise(i, round, 364) - 0.5);
                    float far = across * (1.04f + 0.04f * (float)Math.Sin(i * 1.7));
                    WildBlade(image, c + (float)Math.Cos(a) * far, c + (float)Math.Sin(a) * far, away, size * (0.09f + 0.05f * Noise(i, round, 365)), size * 0.036f, r, 1 + (i + round) % 3, size > 80);
                }
            WildWear(image, worn, 366);
            return image;
        }

        // A crown of broad leaves all pointing outward, size its width (0.7 as tall): what grows, thrown out as a wave.
        static PixelImage WildFrondRing(Rgba[] r, int width, int variant, int worn)
        {
            int height = width * 7 / 10;
            var image = new PixelImage(width, height);
            float cx = width / 2f, cy = height / 2f, leaf = Math.Clamp(width * 0.16f, 9, 46);
            int many = Math.Max(12, (int)(width / leaf * 4.4f));
            for (int round = 0; round < 2; round++)
                for (int i = 0; i < many; i++)
                {
                    if (worn > 0 && Noise(i, variant + round * 5, 351) < 0.22f * worn) continue;
                    double a = (i + round * 0.5 + 0.5 * Noise(i, variant, 352)) / many * Math.PI * 2;
                    float x = (float)Math.Cos(a), y = (float)Math.Sin(a) * 0.69f, length = leaf * (0.72f + 0.28f * Noise(i, variant + round, 353)) * (1 - 0.14f * worn), root = cx - leaf - (round == 0 ? 0 : leaf * 0.32f);
                    WildBlade(image, cx + x * root, cy + y * root, Math.Atan2(y, x) + 0.22 * (variant % 2 == 0 ? 1 : -1), length, length * 0.42f, r, (round == 0 ? 2 : 1) + (i & 1) - (worn == 0 && round == 1 ? 1 : 0));
                }
            return image;
        }
    }
}

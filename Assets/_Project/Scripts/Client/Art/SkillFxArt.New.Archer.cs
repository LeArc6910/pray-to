using System;

namespace Game.Client
{
    // The ranger's great shapes (Docs/PlayerMotion.md 4): a bow that hangs in the sky and the arrow on its string, a hawk
    // with the wings of a house, its eye, a line as long as the screen and the ring of cloud it leaves, the air snapped off a
    // string, a sight, a feather, a sky full of arrows, the bowed
    // way of one that turns after its prey, wings at the heels and the wind that goes round them. Gold light, green leaf and pale wind: long
    // straight lines and feathers. Whatever points, points right as drawn; the effect turns it.
    static partial class SkillFxArt
    {
        // Frames: which shape and which of its kind (0 to 7), + how far worn away (0 whole to 3) * 8. Size is the picture's
        // width, except of a bow and a cloud ring, where it is the height (how far they reach across the way they face).
        public const int ArcBow = 0, ArcHawk = 256, ArcArrow = 512, ArcLine = 768, ArcRing = 1024, ArcSnap = 1280, ArcSight = 1536, ArcFeather = 1792, ArcFlock = 2048, ArcSwoop = 2304, ArcEye = 2560, ArcHeel = 2816, ArcGale = 3072;

        // The hawk's poses: gliding, reared up with its talons out, stooping head down.
        public const int ArcGlides = 0, ArcRears = 1, ArcStoops = 2;

        public static int ArcFrame(int kind, int worn) => kind + 8 * Math.Clamp(worn, 0, 3);

        static partial void ArcherArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~255, one = frame & 7, worn = frame >> 3 & 3;
            image = kind == ArcBow ? ArcherBow(r, size, one, worn)
                : kind == ArcHawk ? FigurePictures.Has(ArcHawkFile) ? ArcherPaintedHawk(r, size, one, worn) : ArcherHawk(r, size, one > ArcStoops ? ArcGlides : one, worn)
                : kind == ArcArrow ? ArcherArrow(r, size, worn)
                : kind == ArcLine ? ArcherLine(r, size, one, worn)
                : kind == ArcRing ? ArcherRing(r, size, one, worn)
                : kind == ArcSnap ? ArcherSnap(r, size, one, worn)
                : kind == ArcSight ? ArcherSight(r, size, one, worn)
                : kind == ArcFeather ? ArcherFeather(r, size, one, worn)
                : kind == ArcFlock ? ArcherFlock(r, size, one, worn)
                : kind == ArcSwoop ? ArcherSwoop(r, size, one, worn)
                : kind == ArcHeel ? ArcherHeel(r, size, one, worn)
                : kind == ArcGale ? ArcherGale(r, size, one, worn)
                : FigurePictures.Has(ArcEyeFile) ? ArcherPaintedEye(r, size, one, worn) : ArcherEye(r, size, one, worn);
        }

        // An angle as a share (0 to 1) of an eighth of a turn's cycle.
        static float ArcherTurn(double angle)
        {
            double u = angle / Math.PI * 4 + 64;
            return (float)(u - Math.Floor(u));
        }

        // ---- the bow ----

        // A recurved bow of light with leaves grown along it, its grip at 100 of the 136 across. One: 0 at rest to 3 drawn full,
        // + 4 with an arrow on the string.
        static PixelImage ArcherBow(Rgba[] r, int size, int one, int worn)
        {
            int pull = one & 3;
            var leaf = Ramp5(FxRamp.Leaf);
            var pale = Ramp5(FxRamp.Wind);
            var bow = new FxSculpture(size / 224f);
            const float M = 112;
            float bend = 9f * pull;
            // One limb, from the grip to its tip, thick at the shoulder and curling forward again at the end.
            var way = new (float X, float Y, float R)[] { (100, 100, 6.6f), (103, 84, 6.4f), (100, 66, 6f), (91 - bend * 0.2f, 48, 5.4f), (77 - bend * 0.55f, 31 + bend * 0.12f, 4.6f), (62 - bend * 0.9f, 18 + bend * 0.25f, 3.8f), (52 - bend, 10 + bend * 0.32f, 3f), (54 - bend, 5 + bend * 0.32f, 1.6f) };
            for (int side = 0; side < 2; side++)
            {
                float F(float y) => side == 0 ? y : 2 * M - y;
                for (int i = 1; i < way.Length; i++) bow.Limb(way[i - 1].X, F(way[i - 1].Y), way[i - 1].R, way[i].X, F(way[i].Y), way[i].R, 0, i % 2 == 0 ? 0.08f : 0.16f);
                // Bands round it, and the leaves it has grown.
                bow.Of(leaf);
                for (int i = 1; i < 6; i++)
                {
                    float x = way[i].X, y = way[i].Y, nx = way[i].X - way[i + 1].X, ny = way[i].Y - way[i + 1].Y, n = (float)Math.Sqrt(nx * nx + ny * ny);
                    nx /= n;
                    ny /= n;
                    float long1 = 21 - 2.2f * i, wide = 5.4f - 0.5f * i;
                    // Outward and swept back toward the tip.
                    float ox = -ny * 0.85f - nx * 0.75f, oy = nx * 0.85f - ny * 0.75f;
                    if (ox < 0 && i < 4) { ox = -ox; }
                    bow.Limb(x + ox * 3, F(y + oy * 3), wide * 0.5f, x + ox * long1 * 0.5f, F(y + oy * long1 * 0.5f), wide, 4, 0.1f)
                        .Limb(x + ox * long1 * 0.5f, F(y + oy * long1 * 0.5f), wide, x + ox * long1, F(y + oy * long1), 0.6f, 4, 0.25f);
                }
                bow.Of(null);
            }
            bow.Of(leaf).Limb(100, 97, 8, 100, 127, 8, 3, -0.05f).Of(null);
            for (int i = 0; i < 4; i++) bow.Limb(93, 98 + i * 9.4f, 1.7f, 107, 98 + i * 9.4f, 1.7f, 12, 0.35f);
            // The string, and what is on it.
            float tx = way[6].X, ty = way[6].Y, nock = pull == 0 ? tx : tx - 7f * pull;
            bow.Of(pale).Limb(tx, ty, 1.3f, nock, M, 1.3f, -8, 0.7f).Limb(tx, 2 * M - ty, 1.3f, nock, M, 1.3f, -8, 0.7f).Of(null);
            if ((one & 4) != 0)
            {
                bow.Limb(nock + 1, M, 2.4f, 122, M, 2.4f, 14, 0.5f);
                bow.Plate(26, 1, 136, M, 116, M - 9, 121, M, 116, M + 9);
                for (int side = -1; side < 2; side += 2) bow.Of(pale).Plate(20, 0.75f, nock + 1, M + side * 2, nock - 1, M + side * 10, nock + 17, M + side * 10, nock + 26, M + side * 2).Of(null);
            }
            return bow.Draw(r, size * 136 / 224, size, 1.1f, 1, worn * 0.26f);
        }

        // ---- the hawk ----

        // From the front, 224 across; its height is 0.8 of that, or 1.05 when it stoops.
        public static int ArcHawkHeight(int pose, int size) => 2 * (int)(size * (pose == ArcStoops && !FigurePictures.Has(ArcHawkFile) ? 0.62f : pose == ArcStoops ? 0.9f : 0.78f) / 2);

        static PixelImage ArcherHawk(Rgba[] r, int size, int pose, int worn)
        {
            const float M = 112;
            var leaf = Ramp5(FxRamp.Leaf);
            var pale = Ramp5(FxRamp.Wind);
            var hawk = new FxSculpture(size / 224f);
            void Feather(float x0, float y0, float x1, float y1, float wide, float z, float light)
            {
                float mx = x0 + (x1 - x0) * 0.62f, my = y0 + (y1 - y0) * 0.62f;
                hawk.Pair(M, x0, y0, wide * 0.7f, mx, my, wide, z, light).Pair(M, mx, my, wide, x1, y1, wide * 0.35f, z, light + 0.12f);
            }
            // Shoulder, wrist, and where the long feathers' tips lie, from the outermost in.
            float sx, sy, wx, wy;
            (float X, float Y)[] tips;
            if (pose == ArcGlides)
            {
                hawk.At(0, 6);
                (sx, sy, wx, wy) = (96, 56, 54, 30);
                tips = new (float, float)[] { (13, 12), (5, 29), (4, 48), (9, 66), (18, 82), (29, 95), (41, 104), (54, 109), (67, 111), (80, 110) };
            }
            else if (pose == ArcRears)
            {
                hawk.At(0, 4);
                (sx, sy, wx, wy) = (95, 66, 60, 34);
                tips = new (float, float)[] { (46, 3), (31, 5), (18, 14), (9, 28), (6, 45), (10, 62), (20, 77), (34, 90), (50, 99), (68, 103) };
            }
            else
            {
                hawk.At(0, 0);
                (sx, sy, wx, wy) = (94, 92, 60, 80);
                tips = new (float, float)[] { (8, 4), (17, 6), (27, 10), (37, 14), (47, 19), (56, 25), (65, 32), (73, 40), (81, 48), (89, 56) };
            }
            // Its tail.
            if (pose == ArcStoops) for (int i = 0; i < 4; i++) hawk.Pair(M, 109 - i, 72, 5, 109 - i * 7.5f, 10 + i * 3, 4.6f, -20 - i, i % 2 == 0 ? 0.02f : -0.14f);
            else for (int i = 0; i < 4; i++) hawk.Pair(M, 109 - i, 104, 5, 108 - i * 9.5f, 158 - i * 5, 5.6f, -14 - i, i % 2 == 0 ? 0.04f : -0.12f);
            // The long feathers: the outer five from the wrist, the others along the arm.
            for (int i = tips.Length - 1; i >= 0; i--)
            {
                float k = i < 5 ? 0 : (i - 4) / 5.5f, x0 = wx + (sx - wx) * k, y0 = wy + (sy - wy) * k;
                Feather(x0, y0, tips[i].X, tips[i].Y, i < 5 ? 6.4f : 7.2f, -8 + i * 0.5f, i % 2 == 0 ? 0.0f : -0.16f);
            }
            // Two rows laid over their roots, the inner the paler.
            for (int row = 0; row < 2; row++)
            {
                hawk.Of(row == 0 ? leaf : null);
                for (int i = 0; i < tips.Length; i++)
                {
                    float k = i < 4 ? 0 : (i - 3) / 6.5f, x0 = wx + (sx - wx) * k, y0 = wy + (sy - wy) * k, far = row == 0 ? 0.56f : 0.34f;
                    Feather(x0, y0, x0 + (tips[i].X - x0) * far, y0 + (tips[i].Y - y0) * far, 5.6f - row, 3 + 6 * row + i * 0.2f, (i + row) % 2 == 0 ? 0.08f : -0.08f);
                }
            }
            hawk.Of(null);
            // The arm along its fore edge.
            hawk.Pair(M, sx, sy, 7.5f, wx, wy, 4.4f, 13, 0.2f);
            if (pose == ArcStoops)
            {
                // Head down: the back of the body above it, the beak at the bottom.
                hawk.Limb(M, 74, 13, M, 100, 17, 14).Limb(M, 108, 13.5f, M, 116, 12, 26, 0.12f);
                for (int i = 0; i < 3; i++) hawk.Pair(M, 107, 82 + i * 9, 5, 104, 88 + i * 9, 4.4f, 27 - i, i % 2 == 0 ? 0.1f : -0.12f);
                hawk.Pair(M, 104, 110, 3.4f, 107, 121, 2.6f, 35, 0.3f);
                hawk.PlatePair(M, 60, 1, 102, 116, 108, 121, 107, 123.5f, 101.5f, 119);
                hawk.Of(pale).Limb(M, 122, 5, M, 129, 3.4f, 36, 0.4f).Limb(M, 129, 3.4f, M, 135, 0.8f, 37, 0.4f).Of(null);
            }
            else
            {
                // The trunk, its breast barred.
                hawk.Limb(M, 58, 17, M, 92, 15, 10, -0.02f).Limb(M, 92, 15, M, 112, 8, 8, -0.1f);
                for (int row = 0; row < 5; row++)
                    for (int i = 0; i < 2; i++) hawk.Pair(M, 109 - i * 8 + row, 62 + row * 10 - i * 2, 4.2f, 108 - i * 8 + row, 67 + row * 10 - i * 2, 3.4f, 24 - i * 3, row % 2 == 0 ? 0.14f : -0.14f);
                // Legs and talons.
                if (pose == ArcRears)
                {
                    hawk.Pair(M, 101, 100, 9.5f, 88, 118, 7.5f, 26, 0.06f).Of(pale).Pair(M, 88, 118, 4.4f, 84, 134, 4, 32, 0.2f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (float)((62 + i * 28) * Math.PI / 180), kx = 84 - (float)Math.Cos(a) * -13, ky = 136 + (float)Math.Sin(a) * 11;
                        hawk.Pair(M, 84, 135, 3.8f, kx, ky, 3.4f, 36, 0.15f).Pair(M, kx, ky, 3.2f, kx + (float)Math.Cos(a) * 3 - 1.5f, ky + 13, 0.7f, 38, 0.6f);
                    }
                    hawk.Of(null);
                }
                else
                {
                    hawk.Pair(M, 104, 104, 7, 101, 116, 5, 14, -0.04f);
                    hawk.Of(pale);
                    for (int i = 0; i < 3; i++) hawk.Pair(M, 101, 118, 2.6f, 95 + i * 5, 127, 1.2f, 18, 0.3f);
                    hawk.Of(null);
                }
                // The head: flat brows over the eyes, the beak hooked down between.
                float hy = pose == ArcRears ? 48 : 40;
                hawk.Limb(M, hy, 14.5f, M, hy + 7, 14, 24, 0.08f);
                hawk.Pair(M, 110, hy - 5, 3.2f, 98, hy - 1.5f, 3, 40, 0.3f);
                hawk.PlatePair(M, 60, 1, 99.5f, hy + 2, 107.5f, hy + 5, 106.5f, hy + 8, 100.5f, hy + 6.5f);
                hawk.PlatePair(M, 61, 0, 103, hy + 3.4f, 105.6f, hy + 4.2f, 105, hy + 7.2f, 103, hy + 6.6f);
                hawk.Of(pale).Limb(M, hy + 5, 5, M, hy + 13, 4.4f, 42, 0.4f).Limb(M, hy + 13, 4.4f, M, hy + 21, 0.9f, 43, 0.15f).Of(null);
            }
            return hawk.Draw(r, size, ArcHawkHeight(pose, size), pose == ArcStoops ? 1.1f : 0.86f, 1, worn * 0.27f);
        }

        static readonly Rgba ArcPupil = Rgba.Hex("#1A120C");

        // Its eye, twice as wide as tall, under its brow. One: how far open, 0 a slit to 3.
        static PixelImage ArcherEye(Rgba[] r, int size, int one, int worn)
        {
            int h = size / 2;
            var image = new PixelImage(size, h);
            var leaf = Ramp5(FxRamp.Leaf);
            float s = size / 220f, open = new[] { 0.10f, 0.42f, 0.78f, 1f }[Math.Min(3, one)];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / s - 108, v = (y + 0.5f) / s - 58;
                    if (worn > 0 && PixelNoise.Value(x / 4, y / 4, 261) * 0.8f + PixelNoise.Value(x, y, 262) * 0.2f < worn * 0.27f) continue;
                    float k = u / 66, lid = Math.Max(0, 1 - k * k);
                    // The lids: the upper flat and heavy, the lower round; the inner corner drawn down.
                    float upper = -(31 * (float)Math.Pow(lid, 0.62)) * open - 0.10f * u, lower = 37 * (float)Math.Pow(lid, 0.7) * open - 0.10f * u;
                    float brow = -33 - 0.27f * u + 0.0012f * u * u;
                    if (Math.Abs(k) < 1 && v > upper && v < lower)
                    {
                        float iu = u, iv = v - 0, far = (float)Math.Sqrt(iu * iu + iv * iv), edge = Math.Min(v - upper, lower - v);
                        if (edge < 2.6f) { image[x, y] = r[4]; continue; }
                        if (far < 15) { image[x, y] = (iu + 6) * (iu + 6) + (iv + 6) * (iv + 6) < 16 ? r[0] : ArcPupil; continue; }
                        if (far < 42)
                        {
                            double angle = Math.Atan2(iv, iu);
                            float ray = PixelNoise.Value((int)(angle * 14 + 60), 3, 263);
                            image[x, y] = far > 39.5f ? r[4] : Shade5(r, 0.05f + 0.75f * Math.Abs((far - 20) / 22f) * (0.6f + 0.7f * ray), x, y);
                            continue;
                        }
                        image[x, y] = Shade5(leaf, 0.9f + 0.1f * (far - 42) / 20, x, y);
                        continue;
                    }
                    // The brow: a heavy ridge, its feathers running out behind.
                    float over = v - brow, thick = 11 * (float)Math.Sqrt(Math.Max(0, 1 - (u + 4) * (u + 4) / (95f * 95f)));
                    if (over > -thick && over < thick * 0.45f)
                    {
                        float barb = PixelNoise.Value((int)((u + over * 1.4f) / 7 + 40), 1, 264);
                        image[x, y] = Shade5(r, 0.12f + 0.55f * (over + thick) / (1.45f * thick + 0.1f) + 0.2f * barb, x, y);
                        continue;
                    }
                    // Small feathers lying outward round the eye.
                    double around = Math.Atan2(v * 1.7f, u);
                    float rim = (float)Math.Sqrt(u * u / (66f * 66f) + (v + 0.1f * u) * (v + 0.1f * u) / (37f * 37f * (0.2f + 0.8f * open)));
                    float spoke = ArcherTurn(around * 4.5), reach = 1.05f + (0.16f + 0.22f * PixelNoise.Value((int)(around * 5.7 + 30), 2, 280)) * (1 - Math.Abs(spoke - 0.5f) * 1.6f);
                    if (rim > 1.02f && rim < reach && v > brow + 3 && Math.Abs(u) < 98) Soft(image, x, y, r[Math.Abs(spoke - 0.5f) < 0.2f ? 1 : 2], 0.9f);
                }
            return image;
        }

        // ---- what flies ----

        // An arrow as long as the picture; its height is a fifth of that.
        static PixelImage ArcherArrow(Rgba[] r, int size, int worn)
        {
            var arrow = new FxSculpture(size / 224f);
            var pale = Ramp5(FxRamp.Wind);
            var leaf = Ramp5(FxRamp.Leaf);
            const float M = 22;
            arrow.Limb(14, M, 2.6f, 196, M, 3f, 0, 0.35f);
            arrow.Of(leaf).Limb(150, M, 4.2f, 176, M, 4.8f, 4, 0.1f).Of(null);
            for (int i = 0; i < 3; i++) arrow.Limb(153 + 9 * i, M - 4, 1.4f, 153 + 9 * i, M + 4, 1.4f, 9, 0.4f);
            // The head: two faces, the barbs drawn far back.
            arrow.Plate(14, 1.05f, 223, M, 174, M - 18, 188, M).Plate(14, 0.62f, 223, M, 174, M + 18, 188, M);
            arrow.Limb(186, M, 1.2f, 218, M, 0.8f, 20, 0.6f);
            // The feathers, cut in barbs.
            for (int side = -1; side < 2; side += 2)
                for (int i = 0; i < 7; i++)
                {
                    float x = 6 + i * 8.5f, high = 17 - i * 1.3f;
                    arrow.Of(i % 3 == 1 ? null : pale).Plate(6 - i * 0.2f, (side < 0 ? 0.95f : 0.6f) - (i % 2) * 0.14f, x + 12, M + side * 2, x - 4, M + side * high, x + 3.4f, M + side * high, x + 20, M + side * 2);
                }
            arrow.Of(null);
            return arrow.Draw(r, size, 2 * (int)(size * 44f / 448), 1.1f, 1, worn * 0.27f);
        }

        // A line of light the picture's whole length, an eighth as tall: sharp in front, frayed behind. One: which fraying.
        static PixelImage ArcherLine(Rgba[] r, int size, int one, int worn)
        {
            int h = Math.Max(6, 2 * (size / 16));
            var image = new PixelImage(size, h);
            var pale = Ramp5(FxRamp.Wind);
            for (int y = 0; y < h; y++)
            {
                float v = Math.Abs(y + 0.5f - h / 2f) / (h / 2f), side = PixelNoise.Value(y / 2, one, 265), start = 0.02f + 0.55f * v * (0.35f + 0.65f * side) + 0.1f * PixelNoise.Value(y, one, 266), stop = 1 - 0.13f * v - 0.02f * side;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    if (u < start || u > stop) continue;
                    float wide = 0.96f * Math.Min(1, (1 - u) * 9) * (0.45f + 0.55f * Math.Min(1, u * 2.2f)), k = v / Math.Max(0.02f, wide);
                    if (k > 1) continue;
                    if (worn > 0 && PixelNoise.Value(x / 9, y / 2, 267 + one) * 0.7f + v * 0.35f + 0.25f * (1 - u) > 1.12f - worn * 0.24f) continue;
                    // Gold about a white heart, and outside it strands of air.
                    bool strand = PixelNoise.Value(x / 14, y / 2, 268 + one) > 0.42f;
                    if (k < 0.3f) image[x, y] = r[0];
                    else if (k < 0.52f) image[x, y] = r[Thin(x, y, (k - 0.3f) * 4.5f) ? 2 : 1];
                    else if (strand) Soft(image, x, y, k < 0.76f ? r[2] : pale[2], 1.25f - k + 0.3f * u);
                }
            }
            return image;
        }

        // The cloud a thing leaves that breaks through the air: a ring seen nearly from its edge, half as wide as it is tall.
        static PixelImage ArcherRing(Rgba[] r, int size, int one, int worn)
        {
            int w = size / 2;
            var image = new PixelImage(w, size);
            var pale = Ramp5(FxRamp.Wind);
            float s = size / 200f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < w; x++)
                {
                    float px = (x + 0.5f) / s - 56, py = (y + 0.5f) / s - 100, fx = px / 27, fy = py / 80, e = (float)Math.Sqrt(fx * fx + fy * fy), slope = (float)Math.Sqrt(fx * fx / 729 + fy * fy / 6400) / Math.Max(0.01f, e);
                    if (e < 0.2f) continue;
                    // How far off the ring, in units: past it is outside. What went through has dragged it back (to the left).
                    float off = (e - 1) / slope;
                    float puff = 0.62f * ArcherMist(px / 13 + 3 * one, py / 13, 282) + 0.38f * ArcherMist(px / 5, py / 5 + one, 283);
                    float strand = ArcherMist(px / 34 + one, py / 4.5f, 284), back = Math.Max(0, -px) / 56;
                    float thick = 10 + 10 * puff + back * 16 * strand;
                    float level = 1 - Math.Abs(off) / thick - 0.30f * worn * (0.6f + 0.8f * puff);
                    if (level <= 0.06f) continue;
                    if (worn > 0 && ArcherMist(px / 7, py / 7, 285) < 0.2f * worn) continue;
                    // Lit from above, and gold along the inside where the light went by.
                    float above = 0.62f * ArcherMist((px - 2) / 13 + 3 * one, (py - 4) / 13, 282) + 0.38f * ArcherMist((px - 1) / 5, (py - 2) / 5 + one, 283);
                    float dim = 0.42f + 1.5f * (above - puff) - 0.22f * (level - 0.4f) + 0.16f * py / 80 + (px > 0 ? 0.06f : 0);
                    bool gilt = off < -thick * 0.45f && worn < 2;
                    if (level > 0.2f) image[x, y] = gilt ? Shade5(r, dim, x, y) : Shade5(pale, dim, x, y);
                    else Soft(image, x, y, gilt ? r[2] : pale[2], 0.25f + level * 3);
                }
            return image;
        }

        // Noise that runs smoothly from cell to cell.
        static float ArcherMist(float x, float y, int seed)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float u = x - ix, v = y - iy;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            float a = PixelNoise.Value(ix, iy, seed), b = PixelNoise.Value(ix + 1, iy, seed), c = PixelNoise.Value(ix, iy + 1, seed), d = PixelNoise.Value(ix + 1, iy + 1, seed);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        // The air snapped off a string: arcs one inside another bowed forward, thick in the middle, with strands torn from them.
        // Half as wide as it is tall; size is its height.
        static PixelImage ArcherSnap(Rgba[] r, int size, int one, int worn)
        {
            int w = size / 2;
            var image = new PixelImage(w, size);
            var pale = Ramp5(FxRamp.Wind);
            float R = size / 2f, cx = w - R - 1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x + 0.5f - cx, v = y + 0.5f - R, far = (float)Math.Sqrt(u * u + v * v) / R, angle = (float)Math.Abs(Math.Atan2(v, u));
                    if (far > 1 || angle > 1.5f) continue;
                    float taper = (float)Math.Cos(angle * 1.04f);
                    for (int k = 0; k < 4; k++)
                    {
                        float at = 0.985f - 0.135f * k, thick = (k == 0 ? 0.10f : k == 1 ? 0.075f : 0.045f) * taper * (1 - 0.2f * worn), d = at - far;
                        if (d < 0 || d > thick || angle > 1.42f - 0.12f * k) continue;
                        float torn = PixelNoise.Value((int)(Math.Atan2(v, u) * 16 + 80), k + 4 * one, 271);
                        if (torn < worn * 0.27f + 0.06f * k) continue;
                        var own = k % 2 == 0 ? r : pale;
                        image[x, y] = own[d < thick * 0.35f ? 0 : d < thick * 0.7f ? 1 : 2];
                    }
                    // Strands trailing in from the front edge.
                    if (image[x, y].A == 0 && far > 0.35f)
                    {
                        float ray = PixelNoise.Value((int)(Math.Atan2(v, u) * 34 + 200), one, 272);
                        if (ray > 0.72f + 0.06f * worn && angle < 1.1f) Soft(image, x, y, r[2], (far - 0.35f) * 0.9f * taper);
                    }
                }
            return image;
        }

        // A sight: rings, a rule of ticks, four long points inward; the inner ring turns (one, 0 to 7).
        static PixelImage ArcherSight(Rgba[] r, int size, int one, int worn)
        {
            var image = new PixelImage(size, size);
            var leaf = Ramp5(FxRamp.Leaf);
            float R = size / 2f, px = 1 / R;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > 1) continue;
                    double angle = Math.Atan2(v, u);
                    float turn = ArcherTurn(angle);
                    if (worn > 0 && PixelNoise.Value((int)(angle * 10 + 50), (int)(far * 7), 273) < worn * 0.27f) continue;
                    float a = (float)(angle * 180 / Math.PI + 360), quarter = Math.Abs((a + 45) % 90 - 45), w = 2.2f * px;
                    // Outer ring in four parts, a finer one inside it, ticks between.
                    if (far > 0.96f - w && quarter < 38) { image[x, y] = r[far > 0.985f ? 2 : 0]; continue; }
                    if (Math.Abs(far - 0.86f) < 0.7f * px + 0.002f) { image[x, y] = r[2]; continue; }
                    if (far > 0.86f && far < 0.93f && a % 7.5f < 1.1f + 60 * px / 3) { image[x, y] = r[1]; continue; }
                    // The four points.
                    float along = Math.Max(Math.Abs(u), Math.Abs(v)), off = Math.Min(Math.Abs(u), Math.Abs(v));
                    if (along > 0.26f && along < 0.985f)
                    {
                        float half = 0.052f * (along - 0.26f) / 0.72f + 0.4f * px;
                        if (off < half) { image[x, y] = Shade5(r, off < half * 0.4f ? 0 : 0.35f, x, y); continue; }
                    }
                    // The inner ring, in three, turning.
                    float inner = (a + one * 15) % 120;
                    if (Math.Abs(far - 0.56f) < 0.022f && inner < 84) { image[x, y] = leaf[Math.Abs(far - 0.56f) < 0.01f ? 0 : 1]; continue; }
                    if (Math.Abs(far - 0.62f) < 0.7f * px + 0.002f && inner > 60) { image[x, y] = leaf[1]; continue; }
                    // A little light held in it.
                    if (far < 0.86f) Soft(image, x, y, r[2], 0.05f + 0.16f * far * far);
                }
            return image;
        }

        // A feather as long as the picture, two fifths as tall, quill to the left: broad and round at the tip, barred, with
        // loose down at its root, so that a small one is not taken for a blade.
        static PixelImage ArcherFeather(Rgba[] r, int size, int one, int worn)
        {
            int h = 2 * Math.Max(4, size / 5);
            var image = new PixelImage(size, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, bow = 0.3f * (float)Math.Sin(u * Math.PI * 0.9) - 0.14f, v = (y + 0.5f - h / 2f) / (h / 2f) + bow, off = Math.Abs(v);
                    float vane = Clamp01((u - 0.2f) / 0.8f), wide = u < 0.2f ? 0 : (v < 0 ? 0.58f : 0.84f) * (float)(Math.Pow(vane, 0.4) * Math.Pow(1 - vane, 0.3)) * 1.35f;
                    if (off * h < 1.1f && u < 0.86f) { image[x, y] = r[u < 0.3f ? 1 : 0]; continue; }
                    if (off > wide)
                    {
                        if (u > 0.2f && u < 0.42f && off < 0.6f && PixelNoise.Value(x, y + one * 31, 280) > 0.72f) image[x, y] = r[2];
                        continue;
                    }
                    // Barbs run back from the shaft; here and there a gap between them.
                    float barb = u * size / 2.5f - off * h / 4f;
                    float gap = PixelNoise.Value((int)(barb / 2 + 50), v < 0 ? one : one + 9, 274);
                    if (gap < 0.1f + 0.2f * worn && off > 0.3f) continue;
                    // Three bars across, the widest near the tip.
                    float bars = vane + 0.12f * off;
                    bool band = bars > 0.3f && bars < 0.4f || bars > 0.54f && bars < 0.65f || bars > 0.78f && bars < 0.94f;
                    float dim = 0.14f + 0.3f * off + (v > 0 ? 0.12f : 0) + (band ? 0.42f : 0);
                    image[x, y] = Shade5(r, dim, x, y);
                }
            return image;
        }

        // A sky full of arrows, all one way, half as tall as wide. One: which handful; + 4 as shadows, dark and soft.
        static PixelImage ArcherFlock(Rgba[] r, int size, int one, int worn)
        {
            int h = size / 2;
            var image = new PixelImage(size, h);
            bool shadow = (one & 4) != 0;
            float s = size / 192f, length = 46 * s;
            const int Rows = 9;
            for (int i = 0; i < Rows * 2; i++)
            {
                if (PixelNoise.Value(i, one, 279) < 0.27f * worn) continue;
                int row = (i * 5) % Rows;
                float y0 = (row + 0.5f) * h / Rows + (PixelNoise.Value(i, one, 276) - 0.5f) * 3 * s, l = length * (0.75f + 0.4f * PixelNoise.Value(i, one, 277));
                float x0 = (i % 2) * size * 0.5f + PixelNoise.Value(i, one, 278) * (size * 0.5f - 4) , x1 = Math.Min(size - 2, x0 + l);
                x0 = x1 - l;
                float thick = shadow ? Math.Max(1.2f, 1.5f * s) : Math.Max(0.8f, 1.1f * s), head = Math.Max(3, 7 * s), barb = Math.Max(2, 4 * s);
                for (int y = (int)(y0 - barb - 1); y <= y0 + barb + 1; y++)
                    for (int x = Math.Max(0, (int)x0); x <= x1; x++)
                    {
                        if (y < 0 || y >= h || x >= size) continue;
                        float v = Math.Abs(y + 0.5f - y0), u = x + 0.5f, front = x1 - u, back = u - x0;
                        bool tip = front < head && v < barb * front / head, tail = back < head * 1.3f && v < barb * 0.8f && Math.Abs(back - v) % 3 < 2, shaft = v < thick;
                        if (!tip && !tail && !shaft) continue;
                        if (shadow) image[x, y] = A(r[4], 215);
                        else if (tip) image[x, y] = r[v < 1 ? 0 : 1];
                        else image[x, y] = back < head * 1.3f ? r[1] : r[u > x1 - l * 0.5f ? 1 : 2];
                    }
            }
            return image;
        }

        // ---- an arrow that turns ----

        // A bowed way, 160 across and 80 high, thin where it began and thick at the arrow's head at its right end. One:
        // 1 the other way up, + 2 for each part of the way it has come (0 to 3).
        static PixelImage ArcherSwoop(Rgba[] r, int size, int one, int worn)
        {
            bool under = (one & 1) != 0;
            float come = 0.4f + 0.2f * (one >> 1);
            var leaf = Ramp5(FxRamp.Leaf);
            var pale = Ramp5(FxRamp.Wind);
            var way = new FxSculpture(size / 160f);
            (float X, float Y) At(float u)
            {
                float x = 6 + 142 * u, y = 62 - 52 * (float)Math.Sin(Math.Pow(u, 0.8) * Math.PI * 0.94);
                return (x, under ? 80 - y : y);
            }
            const int Steps = 26;
            float px = 0, py = 0;
            for (int i = 0; i <= Steps; i++)
            {
                float u = come * i / Steps, near = i / (float)Steps;
                var (x, y) = At(u);
                if (i > 0)
                {
                    float ax = x - px, ay = y - py, n = Math.Max(0.1f, (float)Math.Sqrt(ax * ax + ay * ay));
                    way.Limb(px, py, 0.6f + 3.2f * near, x, y, 0.6f + 3.2f * near, 6, 0.1f + 0.5f * near);
                    // Two thinner threads beside it, coming in as it goes.
                    float off = (1 - near) * 7 + 3.4f;
                    if (i > 5 && i % 6 != 0) way.Of(i % 2 == 0 ? pale : leaf).Limb(px - ay / n * off, py + ax / n * off, 1, x - ay / n * off, y + ax / n * off, 1, 0, 0.35f)
                        .Limb(px + ay / n * off * 0.7f, py - ax / n * off * 0.7f, 0.8f, x + ay / n * off * 0.7f, y - ax / n * off * 0.7f, 0.8f, 0, 0.2f).Of(null);
                }
                px = x;
                py = y;
            }
            var (bx, by) = At(come - 0.03f);
            float dx = px - bx, dy = py - by, d = (float)Math.Sqrt(dx * dx + dy * dy);
            dx /= d;
            dy /= d;
            way.Plate(20, 1, px + dx * 11, py + dy * 11, px - dx * 7 - dy * 8, py - dy * 7 + dx * 8, px - dx * 2, py - dy * 2, px - dx * 7 + dy * 8, py - dy * 7 - dx * 8);
            return way.Draw(r, size, size / 2, 0.8f, 1, worn * 0.27f);
        }

        // ---- wings at the heels ----

        // A pair of wings growing from low and near together, as at two ankles, 224 across and 112 high: thrown up shut,
        // half open, spread along the ground.
        static PixelImage ArcherHeel(Rgba[] r, int size, int one, int worn)
        {
            const float M = 112, Foot = 100;
            var pale = Ramp5(FxRamp.Wind);
            var leaf = Ramp5(FxRamp.Leaf);
            var wing = new FxSculpture(size / 224f);
            // How far each wing leans from upright, and how wide its fan is.
            float lean = one == 0 ? 14 : one == 1 ? 34 : 50, fan = one == 0 ? 26 : one == 1 ? 52 : 74;
            for (int row = 0; row < 2; row++)
            {
                int count = row == 0 ? 9 : 6;
                for (int i = 0; i < count; i++)
                {
                    float u = i / (count - 1f), a = (90 + lean - fan * 0.42f + fan * u) * 0.0174533f, reach = (row == 0 ? 104 - 46 * u : 60 - 24 * u) * (one == 0 ? 0.92f : 1);
                    float x0 = M - 13 - 5 * u, y0 = Foot - 8 + 6 * u, cx = (float)Math.Cos(a), cy = -(float)Math.Sin(a);
                    // Each feather bends down at its end.
                    float mx = x0 + cx * reach * 0.6f, my = y0 + cy * reach * 0.6f, tx = x0 + cx * reach, ty = Math.Min(Foot + 9, y0 + cy * reach + 7 * u + 3);
                    if (row == 1) wing.Of(leaf); else wing.Of(i % 3 == 2 ? null : pale);
                    float wide = row == 0 ? 5.6f : 5, z = row * 16 - i;
                    wing.Pair(M, x0, y0, wide * 0.5f, mx, my, wide, z, row == 0 ? 0.1f : 0).Pair(M, mx, my, wide, tx, ty, wide * 0.3f, z, row == 0 ? 0.28f : 0.14f);
                    wing.Of(null);
                }
            }
            // The gold at the ankle each springs from.
            wing.Pair(M, M - 7, Foot + 2, 5, M - 20, Foot - 5, 6.5f, 30, 0.4f).Pair(M, M - 7, Foot + 6, 3, M - 14, Foot + 3, 3.4f, 34, 0.7f);
            return wing.Draw(r, size, size / 2, 1.1f, 1, worn * 0.27f);
        }

        // ---- the wind that goes round ----

        // A whirl lying on the ground, its height half its width: three arms of combed lines winding out. One: 0 to 3 its turn.
        static PixelImage ArcherGale(Rgba[] r, int size, int one, int worn)
        {
            int high = size / 2;
            var image = new PixelImage(size, high);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f - size / 2f) / (size / 2f), py = (y + 0.5f - high / 2f) / (high / 2f), d = (float)Math.Sqrt(px * px + py * py);
                    if (d > 0.99f || d < 0.24f) continue;
                    // An arm's place at this distance, and the lines it is combed into.
                    double a = Math.Atan2(py, px) + d * 3.6 - one * Math.PI / 6;
                    float arm = (float)(a / (2 * Math.PI) * 3);
                    arm -= (float)Math.Floor(arm);
                    float strong = Clamp01(1 - arm * 1.55f) * Clamp01((0.99f - d) * 5) * Clamp01((d - 0.24f) * 6), line = 0.5f + 0.5f * (float)Math.Sin(d * size * 0.42f + arm * 5);
                    float level = strong * (0.45f + 0.75f * line) - 0.3f - worn * 0.13f - 0.22f * worn * 0.5f * Noise(x / 3, y / 2, 51);
                    if (level <= 0.02f) continue;
                    image[x, y] = level > 0.52f ? r[3] : level > 0.34f ? r[2] : level > 0.16f ? r[1] : A(r[1], 150);
                }
            return image;
        }
    }
}

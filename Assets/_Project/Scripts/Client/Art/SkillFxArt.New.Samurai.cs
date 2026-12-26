using System;

namespace Game.Client
{
    // The samurai's great shapes (Docs/PlayerMotion.md 4): a moon as tall as the screen, whole or cut in two; a warrior in
    // full armour before it; a cherry tree; the crescent of a cut and its one long line; the rent it leaves; petals by the
    // hundred; a swallow; the guard of a sword; still water. Clean edges and thin lines everywhere, never a brush's blot:
    // that is the boss Shigure's.
    static partial class SkillFxArt
    {
        // What to draw, the first part of a frame. The rest is SamFrame's.
        public const int SamMoon = 0, SamWarrior = 64, SamTree = 128, SamArc = 192, SamLine = 256, SamRent = 320, SamPetals = 384, SamSwallow = 448, SamGuard = 512, SamWater = 576;
        // The moon: whole, its upper and lower halves (cut along +x), and a thin one open to +x.
        public const int SamWhole = 0, SamUpper = 1, SamLower = 2, SamThin = 3;
        // The warrior: hand on the hilt, blade drawn, blade held up over the head, seated with the blade across the knees.
        public const int SamWaits = 0, SamDrawn = 1, SamHigh = 2, SamSits = 3;

        public static int SamFrame(int kind, int variant, int worn = 0, bool lit = false, bool left = false) =>
            kind + (variant & 3) + 4 * Math.Clamp(worn, 0, 3) + (lit ? 16 : 0) + (left ? 32 : 0);

        // How tall each is for its width.
        public static int SamTall(int kind, int variant, int width)
        {
            if (kind == SamArmour) return FigurePictures.HeightOf(SamWarriorFile, width);
            if (kind == SamSwallow && SamPainted) return FigurePictures.HeightOf(SamSwallowFile, width);
            float share = kind == SamWarrior ? (variant == SamHigh ? 1.18f : variant == SamSits ? 0.86f : 0.92f)
                : kind == SamTree ? 0.76f : kind == SamArc ? 2 : kind == SamLine ? 0.07f : kind == SamRent ? 0.17f
                : kind == SamWater || kind == SamGuard && variant == 1 ? 0.5f : 1;
            return Math.Max(6, 2 * (int)Math.Round(width * share / 2));
        }

        static partial void SamuraiArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~63, variant = frame & 3, worn = frame >> 2 & 3, tall = SamTall(kind, variant, size);
            bool lit = (frame & 16) != 0, left = (frame & 32) != 0;
            image = kind == SamMoon ? SamuraiMoon(r, size, variant, worn, lit)
                : kind == SamArmour ? SamuraiArmour(r, size, tall, variant, worn, lit, left)
                : kind == SamWarrior ? SamuraiWarrior(r, size, tall, variant, worn, lit, left)
                : kind == SamTree ? SamuraiTree(r, size, tall, variant, worn, left)
                : kind == SamArc ? SamuraiArc(r, size, variant, worn)
                : kind == SamLine ? SamuraiLine(r, size, tall, variant, worn)
                : kind == SamRent ? SamuraiRent(r, size, tall, variant, worn)
                : kind == SamPetals ? SamuraiPetals(r, size, variant, lit)
                : kind == SamSwallow ? SamPainted ? SamuraiPaintedSwallow(size, tall, variant, worn) : SamuraiSwallow(r, size, variant, worn)
                : kind == SamGuard ? SamuraiGuard(r, size, tall, worn)
                : SamuraiWater(r, size, tall, worn);
        }

        // Whether a pixel is gone from a piece this far worn: it goes in flakes, not in a fade.
        static bool SamGone(int x, int y, int worn, float edge = 0) =>
            worn > 0 && PixelNoise.Value(x / 4, y / 4, 261) * 0.75f + PixelNoise.Value(x, y, 262) * 0.25f < worn * 0.21f + edge;

        // Noise that runs smoothly from one whole number to the next.
        static float SamSmooth(float x, float y, int salt)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(y);
            float u = x - i, v = y - j;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            return (Noise(i, j, salt) * (1 - u) + Noise(i + 1, j, salt) * u) * (1 - v) + (Noise(i, j + 1, salt) * (1 - u) + Noise(i + 1, j + 1, salt) * u) * v;
        }

        static PixelImage SamuraiMoon(Rgba[] r, int size, int variant, int worn, bool lit)
        {
            var image = new PixelImage(size, size);
            // Its light spills a little way past its rim.
            float middle = size / 2f, R = middle * 0.86f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - middle) / R, v = (y + 0.5f - middle) / R, far = (float)Math.Sqrt(u * u + v * v);
                    bool upper = v < 0;
                    if (variant == SamUpper && !upper || variant == SamLower && upper) continue;
                    if (variant == SamThin)
                    {
                        // The dark of it, moved toward -x, eats all but a sickle on the +x side.
                        float du = u + 0.34f, bite = (float)Math.Sqrt(du * du + v * v) / 0.985f;
                        if (far > 1 || bite < 1) continue;
                        float thick = (bite - 1) * 3.2f;
                        if (SamGone(x, y, worn, 0.2f * (1 - thick))) continue;
                        Soft(image, x, y, far > 0.965f ? r[0] : Shade5(r, 0.62f - 0.6f * thick, x, y), Math.Min(1, 0.35f + thick * 2.5f));
                        continue;
                    }
                    float cut = variant == SamWhole ? 1 : Math.Abs(v) * R;
                    if (far > 1)
                    {
                        if (worn < 2 && far < 1.16f) Soft(image, x, y, r[2], (1.16f - far) / 0.16f * 0.45f);
                        continue;
                    }
                    if (SamGone(x, y, worn)) continue;
                    if (cut < 2.2f && variant != SamWhole) { image[x, y] = r[cut < 1.2f ? 0 : 1]; continue; }
                    // Seas on it: broad stains with soft shores.
                    float sea = SamSmooth(u * 2.6f + 9, v * 2.6f + 9, 263) * 0.65f + SamSmooth(u * 6 + 30, v * 6 + 30, 264) * 0.35f;
                    float stain = Math.Clamp((sea - 0.5f) * 6, 0, 1);
                    float dim = (lit ? 0.16f : 0.34f) + 0.24f * stain + 0.22f * far * far * far + 0.1f * v;
                    if (far > 0.965f) dim = 0.02f;
                    Soft(image, x, y, Shade5(r, dim, x, y), 1);
                }
            }
            return image;
        }

        // The warrior, from the crown of the helmet to the skirts, in a space 224 wide: the great crescent on the brow, the neck
        // guard flaring, shoulder plates laced in rows, and the long curved blade.
        static PixelImage SamuraiWarrior(Rgba[] r, int width, int height, int pose, int worn, bool lit, bool left)
        {
            const float M = 112;
            bool sits = pose == SamSits;
            var body = new FxSculpture(width / 224f).At(pose != SamDrawn ? 0 : left ? 30 : -30, pose == SamHigh ? 60 : 4);
            var bright = new[] { r[0], r[0], r[0], r[1], r[2] };
            var pink = Ramp5(FxRamp.Blossom);
            float F(float x) => left ? 2 * M - x : x;
            FxSculpture Limb(float x0, float y0, float r0, float x1, float y1, float r1, float z, float light = 0) => body.Limb(F(x0), y0, r0, F(x1), y1, r1, z, light);
            // A blade from its guard to its point, bowed a little to one side.
            void Blade(float x, float y, float tx, float ty, float bow, float wide, float z)
            {
                float ax = tx - x, ay = ty - y, length = (float)Math.Sqrt(ax * ax + ay * ay), nx = -ay / length, ny = ax / length;
                body.Of(r);
                Limb(x - ax / length * 26, y - ay / length * 26, 3, x, y, 3, z, -0.25f);
                body.Of(bright);
                Limb(x - nx * 7, y - ny * 7, 2.4f, x + nx * 7, y + ny * 7, 2.4f, z + 2, 0.4f);
                float px = x, py = y;
                for (int i = 1; i <= 9; i++)
                {
                    float k = i / 9f, off = bow * 4 * k * (1 - k) * 0.7f, qx = x + ax * k + nx * off, qy = y + ay * k + ny * off, w = wide * (i == 9 ? 0.25f : 1);
                    Limb(px, py, wide, qx, qy, w, z, 0.5f);
                    px = qx;
                    py = qy;
                }
                body.Of(null);
            }

            // The skirts of the armour, or the knees of one who sits.
            if (sits)
            {
                body.Plate(1, 0.12f, M - 34, 138, M + 34, 138, M + 78, 176, M - 78, 176);
                body.Pair(M, 90, 158, 13, 42, 169, 15, -4, -0.12f);
                body.Pair(M, 42, 172, 14, 104, 179, 12, 6, -0.12f);
            }
            else
            {
                // Tassets of laced rows, five round the hips, each hanging on its own and flaring, and the dark of the robe between.
                body.Plate(-8, 0.06f, M - 36, 140, M + 36, 140, M + 72, 222, M - 72, 222);
                for (int k = -2; k <= 2; k++)
                    for (int row = 0; row < 5; row++)
                    {
                        float lean = k * 0.24f, y = 146 + row * 11.5f - Math.Abs(k) * 2.5f, x = M + k * 15.5f + lean * (row * 11.5f), half = 7 + row * 0.75f;
                        body.Plate(4 - Math.Abs(k) + row * 0.4f, 0.46f - 0.08f * Math.Abs(k) + (row & 1) * 0.1f, x - half, y, x + half, y - k * 0.8f, x + half + lean * 11 + 0.6f, y + 10.5f - k * 0.8f, x - half + lean * 11 - 0.6f, y + 10.5f);
                    }
            }
            // The dark of the body behind the plates: neck, shoulders and sides.
            body.Plate(-6, 0.1f, M - 14, 62, M + 14, 62, M + 52, 80, M + 46, 112, M + 34, 146, M - 34, 146, M - 46, 112, M - 52, 80);
            // The breast: rows of laced plates, narrow at the waist.
            for (int row = 0; row < 6; row++)
            {
                float y = 80 + row * 10.7f, half = 41 - row * 2.1f;
                body.Plate(2 + row * 0.3f, 0.42f + (row & 1) * 0.08f, M - half, y, M + half, y, M + half - 1.6f, y + 9.6f, M - half + 1.6f, y + 9.6f);
            }
            // Cords from the shoulders, and the sash.
            body.Pair(M, M - 34, 70, 4, M - 26, 86, 3.4f, 12, 0.1f);
            body.Of(pink).Limb(M - 26, 143, 4.5f, M + 26, 143, 4.5f, 9, -0.05f);
            Limb(94, 145, 4.4f, 84, 168, 2, 13, -0.05f);
            Limb(94, 145, 4.4f, 98, 172, 2, 13, 0.05f);
            body.Of(null);

            // The neck guard, three skirts of it, and the bowl of the helmet with its ribs.
            for (int row = 0; row < 3; row++)
                body.PlatePair(M, 16 + row, 0.5f - 0.1f * row, M, 46 + row * 8, M - 22 - row * 6.5f, 48 + row * 8, M - 31 - row * 7, 58 + row * 8.5f, M, 60 + row * 6);
            body.Ball(M, 42, 25, 14, -0.05f);
            for (int k = -2; k <= 2; k++) body.Limb(M + k * 5, 19 + Math.Abs(k) * 1.5f, 1.2f, M + k * 10, 44, 1.2f, 30 - Math.Abs(k) * 4, 0.12f);
            body.Ball(M, 17, 3.6f, 28, 0.3f);
            // The peak over the eyes, the turned back flaps beside them, the dark of the face, the mask under it.
            body.Plate(34, 0.62f, M - 27, 48, M, 42, M + 27, 48, M + 24, 53, M, 48, M - 24, 53);
            body.PlatePair(M, 33, 0.7f, M - 23, 45, M - 38, 38, M - 40, 51, M - 25, 57);
            body.Plate(31, 0.0f, M - 19, 48, M + 19, 48, M + 17, 66, M + 8, 77, M - 8, 77, M - 17, 66);
            body.Plate(32, 0.34f, M - 13, 63, M, 60, M + 13, 63, M + 8, 76, M, 79, M - 8, 76);
            body.Plate(33, 0.02f, M - 7, 68, M + 7, 68, M + 5, 71, M - 5, 71);
            // Eyes: shut they are a line, open they burn.
            body.Of(lit ? bright : r);
            body.PlatePair(M, 36, lit ? 1 : 0.4f, M - 14, lit ? 53 : 56, M - 4, 57, M - 5, lit ? 60 : 58, M - 12, lit ? 59 : 57.5f);
            // The crescent on the brow, wide as the shoulders.
            body.Of(bright);
            float hx = 0, hy = 0, hr = 0;
            for (int i = 0; i <= 14; i++)
            {
                double a = Math.PI * (0.06 + 0.88 * i / 14);
                float x = M + (float)Math.Cos(a) * 45, y = 0.5f + (float)Math.Sin(a) * 39, wide = 0.5f + 5 * (float)Math.Pow(Math.Sin(Math.PI * i / 14), 0.8);
                if (i > 0) body.Limb(hx, hy, hr, x, y, wide, 38, 0.35f);
                hx = x;
                hy = y;
                hr = wide;
            }
            body.Of(null);

            // Arms, and the shoulder plates over them.
            if (pose == SamWaits)
            {
                // The near hand comes across to the hilt, the other holds the scabbard's mouth.
                Limb(158, 98, 13, 166, 126, 11, 8);
                Limb(166, 126, 11, 132, 140, 8, 22).Ball(F(128), 140, 8, 28, 0.2f);
                Limb(66, 98, 13, 60, 126, 11, 6);
                Limb(60, 126, 11, 92, 142, 8, 14).Ball(F(97), 143, 7.5f, 24, 0.12f);
                Limb(100, 146, 4.6f, 14, 176, 3.4f, 10, 0.16f);
                body.Of(bright);
                Limb(107, 135, 2.6f, 113, 149, 2.6f, 27, 0.4f);
                body.Of(null);
                Limb(112, 141, 3.2f, 150, 127, 3, 25, 0.1f);
            }
            else if (pose == SamDrawn)
            {
                Limb(158, 94, 13, 180, 82, 10.5f, 10);
                Limb(180, 82, 10.5f, 194, 62, 7.5f, 16).Ball(F(196), 56, 8, 26, 0.2f);
                Limb(66, 98, 13, 58, 124, 11, 6);
                Limb(58, 124, 11, 90, 142, 8, 14).Ball(F(95), 143, 7.5f, 24, 0.12f);
                Limb(98, 146, 4.6f, 40, 168, 3.6f, 10, 0.16f);
                Blade(199, 50, 244, 3, 9, 2.6f, 44);
            }
            else if (pose == SamHigh)
            {
                Limb(158, 88, 13, 164, 50, 11, 8);
                Limb(164, 50, 11, 126, 8, 8, 24).Ball(F(121), 2, 8, 44, 0.2f);
                Limb(66, 88, 13, 60, 52, 11, 6);
                Limb(60, 52, 11, 98, 16, 8, 20).Ball(F(108), 11, 8, 42, 0.12f);
                Blade(125, -6, 178, -56, -12, 2.6f, 46);
            }
            else
            {
                Limb(158, 98, 13, 168, 128, 11, 8);
                Limb(168, 128, 11, 146, 152, 8, 24).Ball(F(142), 154, 8, 30, 0.15f);
                Limb(66, 98, 13, 56, 128, 11, 8);
                Limb(56, 128, 11, 78, 152, 8, 24).Ball(F(82), 154, 8, 30, 0.15f);
                Limb(14, 164, 3.4f, 150, 160, 4.4f, 28, 0.2f);
                body.Of(bright);
                Limb(150, 152, 2.6f, 151, 168, 2.6f, 32, 0.4f);
                body.Of(null);
                Limb(154, 160, 3.2f, 192, 158, 3, 29, 0.05f);
            }
            for (int side = 0; side < 2; side++)
            {
                float turn = side == 0 ? 1 : -1, lift = pose == SamHigh || pose == SamDrawn && (side == 1) != left ? -10 : 0;
                for (int row = 0; row < 5; row++)
                {
                    float x = M - turn * (35 + row * 3.4f), y = 70 + lift * (1 - row * 0.1f) + row * 11.6f, far = x - turn * (37 - row * 1.4f);
                    body.Plate(26 + row, 0.52f + (row & 1) * 0.1f - 0.03f * row, x, y - 3, far, y + 7, far - turn * 1.8f, y + 18, x - turn, y + 8.6f);
                }
            }
            return body.Draw(r, width, height, sits ? 0.8f : 0.6f, 1, worn * 0.24f, 0.95f, lit ? bright : null);
        }

        // An old cherry tree in flower, leaning on the wind: variants are how far it is out, bud to full.
        static PixelImage SamuraiTree(Rgba[] r, int width, int height, int variant, int worn, bool left)
        {
            float s = width / 320f;
            float F(float x) => left ? 320 - x : x;
            var wood = new FxSculpture(s);
            var bark = new[] { r[2], new Rgba(112, 74, 98, 255), new Rgba(82, 52, 78, 255), new Rgba(58, 36, 60, 255), new Rgba(36, 22, 42, 255) };
            wood.Of(bark);
            var bough = new (float X0, float Y0, float R0, float X1, float Y1, float R1)[]
            {
                (150, 243, 21, 156, 206, 14), (156, 206, 14, 143, 172, 12), (143, 172, 12, 156, 138, 10),
                (150, 158, 9, 104, 128, 7), (104, 128, 7, 58, 116, 4.5f), (104, 128, 6, 84, 90, 4), (58, 116, 4, 30, 126, 2),
                (156, 138, 9, 142, 96, 6), (142, 96, 6, 154, 56, 4), (142, 96, 5, 112, 62, 3),
                (156, 140, 8, 204, 112, 7), (204, 112, 7, 254, 104, 4.5f), (204, 112, 6, 222, 70, 4), (254, 104, 4, 292, 118, 2),
                (147, 176, 7, 196, 156, 4.5f), (196, 156, 4, 236, 154, 2), (120, 238, 6, 140, 214, 8), (186, 240, 5, 162, 216, 8)
            };
            // Each bough is bent in four places and knotted, so none is a pipe.
            for (int i = 0; i < bough.Length; i++)
            {
                var one = bough[i];
                float px = one.X0, py = one.Y0, pr = one.R0, ax = one.X1 - one.X0, ay = one.Y1 - one.Y0;
                for (int k = 1; k <= 4; k++)
                {
                    float u = k / 4f, off = k == 4 ? 0 : (Noise(i, k, 274) - 0.5f) * 0.3f, wide = (one.R0 + (one.R1 - one.R0) * u) * (k == 4 ? 1 : 0.82f + 0.42f * Noise(i, k, 275));
                    float qx = one.X0 + ax * u - ay * off, qy = one.Y0 + ay * u + ax * off;
                    wood.Limb(F(px), py, pr, F(qx), qy, wide, k * 0.2f, 0.04f * (k & 1));
                    px = qx;
                    py = qy;
                    pr = wide;
                }
            }
            var image = wood.Draw(r, width, height, 0.94f, 0.7f, worn * 0.2f);
            // The flowers: heaps of them round the ends of the boughs, the lowest hanging, each heap lit from above.
            var heap = new (float X, float Y, float R)[]
            {
                (154, 40, 32), (112, 52, 29), (196, 48, 29), (76, 78, 29), (232, 72, 30), (150, 78, 27), (44, 108, 25), (270, 100, 26), (112, 98, 24), (192, 90, 25),
                (24, 128, 15), (298, 122, 15), (66, 124, 18), (246, 126, 18), (210, 150, 15), (238, 156, 11), (132, 30, 24), (176, 28, 24), (90, 132, 15), (128, 116, 16), (174, 112, 19), (218, 98, 22), (52, 92, 22), (262, 82, 22), (92, 60, 24), (216, 56, 24)
            };
            float open = variant == 0 ? 0.5f : variant == 1 ? 0.78f : 1;
            var lump = new (float X, float Y, float R)[heap.Length * 6];
            for (int i = 0; i < lump.Length; i++)
            {
                var one = heap[i / 6];
                float a = Noise(i, 1, 271) * 6.283f, far = i % 6 == 0 ? 0 : one.R * open * (0.5f + 0.35f * Noise(i, 2, 271)), size = one.R * open * (i % 6 == 0 ? 0.72f : 0.34f + 0.2f * Noise(i, 3, 271));
                lump[i] = (F(one.X) * s + (float)Math.Cos(a) * far * s, (one.Y + (float)Math.Sin(a) * far * 0.8f) * s, size * s);
            }
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float high = -1, nx = 0, ny = 0, inside = 0;
                    foreach (var one in lump)
                    {
                        float u = (x + 0.5f - one.X) / one.R, v = (y + 0.5f - one.Y) / one.R, far = u * u + v * v;
                        if (far >= 1) continue;
                        float up = (float)Math.Sqrt(1 - far);
                        inside = Math.Max(inside, up);
                        up = up * one.R + one.Y * 0.35f;
                        if (up > high) { high = up; nx = u; ny = v; }
                    }
                    if (high < 0) continue;
                    // Clusters, not cloud: the edge is ragged by whole flowers, with gaps the sky shows through.
                    float grain = Noise(x / 3, y / 3, 272);
                    if (inside < 0.3f + 0.3f * grain || grain > 0.985f || SamGone(x, y, worn, 0.12f * (1 - inside))) continue;
                    float light = 0.5f - 0.26f * nx - 0.5f * ny + 0.34f * (Noise(x / 2, y / 2, 273) - 0.5f);
                    image[x, y] = Shade5(r, 0.86f - light * 0.86f, x, y);
                }
            }
            return image;
        }

        // The crescent a cut leaves, open to +x: size is its radius, and the picture is the right half of its circle. Sharp at
        // both ends, a white edge, and behind it the air drawn out in hairs. Variants: 0 broad, 1 thin, 2 broad and turning the other way.
        static PixelImage SamuraiArc(Rgba[] r, int R, int variant, int worn)
        {
            var image = new PixelImage(R, 2 * R);
            float half = 78 * (float)Math.PI / 180, deep = (variant == 1 ? 0.17f : 0.36f) * R;
            for (int y = 0; y < 2 * R; y++)
            {
                for (int x = 0; x < R; x++)
                {
                    float u = x + 0.5f, v = R - (y + 0.5f), far = (float)Math.Sqrt(u * u + v * v), a = (float)Math.Atan2(v, u), depth = R - 1 - far;
                    if (depth < 0 || Math.Abs(a) >= half) continue;
                    // Fatter toward where the blade ended.
                    float along = (a / half + 1) / 2;
                    if (variant == 2) along = 1 - along;
                    float full = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(along, 1.35)), 0.85), thick = deep * full;
                    if (depth > thick) continue;
                    float across = depth / Math.Max(1, thick), hair = Noise((int)(depth * 0.8f), 7, 281), grain = Noise((int)(depth * 0.8f), (int)(along * 14), 282);
                    if (worn > 0 && depth > 1.5f && grain < 0.24f * worn + 0.2f * across) continue;
                    if (worn > 1 && Noise((int)(along * 26), 3, 283) < 0.24f * (worn - 1)) continue;
                    float edge = Math.Max(1.4f, R * 0.028f) * (1 - 0.25f * worn);
                    if (depth < edge) image[x, y] = r[depth < edge * 0.65f ? 0 : 1];
                    else Soft(image, x, y, Shade5(r, 0.16f + across * 0.75f + 0.2f * (hair - 0.5f), x, y), (1 - across * 0.85f) * (0.7f + 0.5f * hair) * (1 - 0.16f * worn));
                }
            }
            return image;
        }

        // The one line, size its length: 0 broad with its light, 1 plain, 2 a hair.
        static PixelImage SamuraiLine(Rgba[] r, int length, int tall, int variant, int worn)
        {
            var image = new PixelImage(length, tall);
            float middle = tall / 2f, broad = variant == 0 ? Math.Max(1.6f, tall * 0.17f) : variant == 1 ? Math.Max(1, tall * 0.08f) : 0.55f;
            for (int x = 0; x < length; x++)
            {
                float k = (x + 0.5f) / length, taper = Math.Min(1, Math.Min(k * 9, (1 - k) * 3.2f)), core = broad * taper, glow = (variant == 0 ? middle : variant == 1 ? middle * 0.6f : 2.2f) * taper;
                if (worn > 0 && Noise(x / 7, worn, 284) < 0.24f * worn) continue;
                for (int y = 0; y < tall; y++)
                {
                    float off = Math.Abs(y + 0.5f - middle);
                    if (off <= Math.Max(0.51f, core)) image[x, y] = r[off < core * 0.7f || core < 1 ? 0 : 1];
                    else if (off < glow) Soft(image, x, y, r[off < glow * 0.55f ? 1 : 2], 0.85f * (1 - off / glow) * (1 - 0.25f * worn));
                }
            }
            return image;
        }

        // Where the world has parted along +x: burning lips, colour sinking to the dark in the middle, bits of light far within.
        // Variants are how wide it is open.
        static PixelImage SamuraiRent(Rgba[] r, int length, int tall, int variant, int worn)
        {
            var image = new PixelImage(length, tall);
            float middle = tall / 2f;
            var night = VeilColour(FxRamp.Night, 4);
            for (int x = 0; x < length; x++)
            {
                float k = (x + 0.5f) / length, lens = (float)Math.Pow(Math.Sin(Math.PI * k), 0.7);
                for (int side = -1; side <= 1; side += 2)
                {
                    // The lips are cut, not torn: long facets, never ragged.
                    float facet = 0.9f + 0.1f * (float)Math.Abs(Math.Sin(k * 17 + side * 1.3)), open = Math.Max(1, middle * 0.98f * (0.28f + 0.24f * variant) * lens * facet);
                    for (int d = 0; d < open; d++)
                    {
                        int y = (int)(middle + (side < 0 ? -1 - d : d));
                        if (y < 0 || y >= tall || SamGone(x, y, worn)) continue;
                        float at = d / open, lip = open - d;
                        if (lip < 2.2f) image[x, y] = r[lip < 1.4f ? 0 : 1];
                        else if (at < 0.5f) image[x, y] = Noise(x, y, 285) > 0.985f ? r[0] : night;
                        else image[x, y] = Shade5(r, 1 - (at - 0.5f) * 1.7f, x, y);
                    }
                }
            }
            return image;
        }

        // Petals by the hundred in one picture, each a notched petal of its own size and turn: scattered over the round, or (ringed)
        // all flying one way about it with the middle left clear.
        static PixelImage SamuraiPetals(Rgba[] r, int size, int variant, bool ringed)
        {
            var image = new PixelImage(size, size);
            int count = Math.Min(260, 12 + size * size / (ringed ? 330 : 380));
            float middle = size / 2f;
            for (int i = 0; i < count; i++)
            {
                double at = Noise(i, variant, 291) * Math.PI * 2;
                float far = middle * (ringed ? 0.42f + 0.54f * Noise(i, variant, 292) : 0.96f * (float)Math.Sqrt(Noise(i, variant, 292)));
                float px = middle + (float)Math.Cos(at) * far, py = middle + (float)Math.Sin(at) * far, big = 2 + 3.6f * Noise(i, variant, 293) * Noise(i, variant, 296);
                double turn = ringed ? at + Math.PI / 2 + 0.7 * (Noise(i, variant, 294) - 0.5) : Noise(i, variant, 294) * Math.PI * 2;
                float cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn), thin = 0.42f + 0.3f * Noise(i, variant, 295);
                int shade = (int)(Noise(i, variant, 297) * 3), reach = (int)big + 2;
                for (int y = (int)py - reach; y <= py + reach; y++)
                {
                    for (int x = (int)px - reach; x <= px + reach; x++)
                    {
                        if (x < 0 || y < 0 || x >= size || y >= size) continue;
                        float u = ((x + 0.5f - px) * cos + (y + 0.5f - py) * sin) / big, v = (-(x + 0.5f - px) * sin + (y + 0.5f - py) * cos) / big;
                        // Broad at the tip, with a nick in it.
                        float half = thin * (float)Math.Sqrt(Math.Max(0, 1 - u * u)) * (1 + 0.45f * u);
                        if (Math.Abs(v) > half || u > 0.62f && Math.Abs(v) < 0.16f && big > 2.6f) continue;
                        image[x, y] = r[Math.Min(3, shade + (v > 0.12f ? 1 : 0) - (u > 0.3f && shade > 0 ? 1 : 0))];
                    }
                }
                // The air behind it.
                if (ringed)
                    for (int k = 1; k < 5 + (int)(big * 3); k++)
                        Soft(image, (int)(px - cos * (big + k)), (int)(py - sin * (big + k)), r[2], 0.7f - k * 0.045f);
            }
            return image;
        }

        // A swallow seen from above, flying to +x, size its length and span: wings like two sickles, the tail a long fork.
        static PixelImage SamuraiSwallow(Rgba[] r, int size, int variant, int worn)
        {
            var bird = new FxSculpture(size / 160f);
            float M = 80, back = variant == 0 ? 0 : variant == 1 ? 16 : 30, span = variant == 0 ? 72 : variant == 1 ? 60 : 44;
            for (int side = -1; side <= 1; side += 2)
            {
                float S(float v) => M + side * v;
                // The wing in feathers: one great sickle and the row of shorter ones under it.
                bird.Plate(2, 0.62f, 112, S(5), 104, S(span * 0.42f), 78 - back * 0.6f, S(span * 0.8f), 44 - back, S(span + 5), 66 - back * 0.6f, S(span * 0.66f), 76, S(span * 0.3f), 84, S(5));
                for (int k = 0; k < 5; k++)
                {
                    float f = 0.18f + 0.15f * k;
                    bird.Plate(1 - k * 0.1f, 0.42f + 0.09f * (k & 1), 98 - k * 6, S(span * f), 88 - k * 7 - back * 0.3f, S(span * (f + 0.12f)), 64 - k * 9 - back * 0.7f, S(span * (f + 0.1f)), 78 - k * 6, S(span * (f - 0.04f)));
                }
                bird.Plate(3, 0.5f, 66, S(1), 58, S(6), 8, S(17), 40, S(4));
            }
            bird.Limb(120, M, 7.5f, 62, M, 4, 8, 0.02f).Ball(126, M, 8, 10, 0.1f);
            bird.Plate(16, 0.95f, 132, M - 3, 145, M, 132, M + 3);
            bird.Of(Ramp5(FxRamp.Blossom)).Limb(121, M, 5, 114, M, 5.5f, 12, 0.2f);
            return bird.Draw(r, size, size, 1, 1, worn * 0.24f);
        }

        // The guard of a sword, four lobed, a cherry flower pierced through it and the slot for the blade. Variant 1 lies flat.
        static PixelImage SamuraiGuard(Rgba[] r, int width, int tall, int worn)
        {
            var image = new PixelImage(width, tall);
            for (int y = 0; y < tall; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width * 2 - 1, v = 1 - (y + 0.5f) / tall * 2, far = (float)Math.Sqrt(u * u + v * v), a = (float)Math.Atan2(v, u);
                    float lobe = 0.9f + 0.09f * (float)Math.Abs(Math.Cos(a * 2)), px = 2f / width;
                    if (far > lobe || SamGone(x, y, worn)) continue;
                    float turn = (a / 6.2832f + 0.05f) * 5;
                    turn = Math.Abs(turn - (float)Math.Floor(turn) - 0.5f) * 2;
                    // The holes: five petals between the rim and the seat.
                    float petal = 0.72f * (float)Math.Sqrt(Math.Max(0, 1 - turn * turn * 1.35f)) * (turn < 0.14f ? 0.9f + turn * 0.7f : 1);
                    bool hole = far > 0.3f && far < petal || Math.Abs(u) < 0.055f && Math.Abs(v) < 0.2f;
                    if (hole) { Soft(image, x, y, r[3], 0.35f); continue; }
                    float dim = 0.5f - 0.34f * (float)Math.Cos(a - 2.1f) * far + 0.12f * (float)Math.Sin(far * 60 / (1 + 40 * px));
                    if (lobe - far < px * 2.2f || Math.Abs(far - petal) < px * 1.6f && far > 0.3f) dim = 0;
                    Soft(image, x, y, Shade5(r, dim, x, y), 0.95f);
                }
            }
            return image;
        }

        // Still water seen low: thin rings going out from the middle, hairs of light between. Worn is how far they have gone.
        static PixelImage SamuraiWater(Rgba[] r, int width, int tall, int worn)
        {
            var image = new PixelImage(width, tall);
            for (int y = 0; y < tall; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width * 2 - 1, v = (y + 0.5f) / tall * 2 - 1, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    float px = 2f / width;
                    for (int k = 0; k < 4; k++)
                    {
                        float ring = 0.97f - 0.2f * k - 0.025f * k * k, off = far - ring;
                        if (off > 0 || off < -px * (k == 0 ? 7 : 5)) continue;
                        Soft(image, x, y, r[off > -px * 1.6f ? 0 : k == 0 ? 1 : 2], (off > -px * 1.6f ? 1 : 0.6f + off / (px * 14)) * (1 - 0.14f * k) * (1 - 0.22f * worn));
                    }
                    // Hairs of moonlight on the swell, long and level.
                    int row = y, dash = (x + (int)(Noise(row, 4, 298) * 60)) / (9 + (int)(Noise(row, 5, 298) * 12));
                    if (row % 3 == 0 && Noise(dash, row, 299) > 0.8f + 0.05f * worn + 0.1f * far) Soft(image, x, y, r[1], 0.75f * (1 - far * 0.6f));
                    else if (image[x, y].A == 0) Soft(image, x, y, r[3], 0.3f * (1 - far * far));
                }
            }
            return image;
        }
    }
}

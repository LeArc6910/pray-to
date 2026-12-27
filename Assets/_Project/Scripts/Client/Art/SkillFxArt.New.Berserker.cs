using System;

namespace Game.Client
{
    // The berserker's great shapes (Docs/PlayerMotion.md 4): the jaws of a beast made of blood, an axe as big as a hill, the
    // track of claws torn through the air, blood thrown out in fingers, and the floor: broken to a crater, rent open, thrust up in
    // crooked rock. Nothing here is smooth, ruled or whole: every edge is ripped, notched or dripping.
    static partial class SkillFxArt
    {
        // Frames: which shape, + which of its kind (0 to 7), + how far gone (0 whole to 3) * 8, + how much of it has not yet
        // risen (0 all up to 7) * 32. Size is always the width of the picture.
        public const int BersUpper = 0, BersLower = 256, BersAxe = 512, BersRip = 768, BersRock = 1024, BersCrater = 1280, BersSplash = 1536, BersRent = 1792;

        public static int BersFrame(int kind, int worn, int one = 0, int sunk = 0) => kind + (one & 7) + 8 * Math.Clamp(worn, 0, 3) + 32 * Math.Clamp(sunk, 0, 7);

        // How tall a shape is at a width.
        public static int BersHeight(int kind, int width)
        {
            int of = kind & ~255;
            float share = of == BersUpper ? 0.76f : of == BersLower ? 0.44f : of == BersAxe ? 0.56f : of == BersRock ? 1.2f : of == BersCrater ? 0.8f : of == BersSplash ? 0.84f : of == BersRent ? 0.34f : 1;
            return 2 * (int)(width * share / 2);
        }

        // Teeth with blood run down them, and the ember in its eyes.
        static readonly Rgba[] BersBone = { Rgba.Hex("#FFF2DC"), Rgba.Hex("#EED0B4"), Rgba.Hex("#C98C78"), Rgba.Hex("#8A3A38"), Rgba.Hex("#4A1018") };
        // Rock from under the floor: brown where the light finds it, wine dark where it does not.
        static readonly Rgba[] BersStone = { Rgba.Hex("#E0CFB4"), Rgba.Hex("#AE977C"), Rgba.Hex("#7C6352"), Rgba.Hex("#4E3A38"), Rgba.Hex("#2A1C22") };
        // Iron never cleaned.
        static readonly Rgba[] BersIron = { Rgba.Hex("#F4F2F0"), Rgba.Hex("#C2C0C8"), Rgba.Hex("#8A8894"), Rgba.Hex("#565260"), Rgba.Hex("#2C2632") };

        static partial void BerserkerArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~255, one = frame & 7, worn = frame >> 3 & 3, sunk = frame >> 5 & 7, height = BersHeight(kind, size);
            image = kind == BersUpper && BersPainted ? BersPaintedBeast(r, size, one, worn)
                : kind == BersUpper ? BersUpperJaw(r, size, height, worn)
                : kind == BersLower ? BersLowerJaw(r, size, height, worn)
                : kind == BersAxe ? BersGreatAxe(r, size, height, worn)
                : kind == BersRip ? BersRipped(r, size, one, worn)
                : kind == BersRock ? BersCrag(r, size, height, one, worn)
                : kind == BersCrater ? BersBroken(r, size, height, one, worn)
                : kind == BersSplash ? BersThrown(r, size, height, one, worn)
                : BersChasm(r, size, height, one, worn);
            if (sunk == 0) return;
            var up = new PixelImage(size, Math.Max(2, 2 * (height * (8 - sunk) / 16)));
            for (int y = 0; y < up.Height; y++)
                for (int x = 0; x < size; x++) up[x, y] = image[x, y];
            image = up;
        }

        // Blood letting go of its shape: it runs down in strings, longest where it was thickest.
        static void BersRun(PixelImage image, Rgba[] r, int worn)
        {
            if (worn <= 0) return;
            int w = image.Width, h = image.Height;
            for (int x = 0; x < w; x++)
            {
                float string_ = Noise(x / 3, 0, 311) * 0.7f + Noise(x, 1, 311) * 0.3f;
                bool hole = string_ < worn * 0.2f;
                for (int y = 0; y < h; y++)
                {
                    if (image[x, y].A == 0) continue;
                    float lump = PixelNoise.Value(x / 5, y / 7, 312) * 0.7f + PixelNoise.Value(x / 2, y / 3, 313) * 0.3f;
                    if (hole && lump < 0.35f + 0.2f * worn || lump < worn * 0.2f) image[x, y] = default;
                    else if (lump < worn * 0.2f + 0.05f) image[x, y] = r[1];
                }
            }
        }

        // ---- the beast ----

        // Its head from the front down to the upper fangs, in a room 224 wide: a brow like a cliff, a mane of thrown blood.
        static PixelImage BersUpperJaw(Rgba[] r, int width, int height, int worn)
        {
            const float M = 112;
            var fire = Ramp5(FxRamp.Fire);
            var head = new FxSculpture(width / 224f);
            // The mane: tongues of blood blown back off the skull, no two alike.
            for (int i = 0; i < 17; i++)
            {
                float a = (float)(Math.PI * (1.03 + 0.94 * i / 16)), far = 74 + 30 * Noise(i, 3, 301), bend = (Noise(i, 4, 301) - 0.5f) * 0.3f;
                float x = M + (float)Math.Cos(a) * 40, y = 78 + (float)Math.Sin(a) * 26, mx = M + (float)Math.Cos(a + bend) * far * 0.8f, my = 80 + (float)Math.Sin(a + bend) * far * 0.62f;
                float tx = M + (float)Math.Cos(a + bend * 1.8f) * far * 1.08f, ty = 82 + (float)Math.Sin(a + bend * 1.8f) * far * 0.8f;
                head.Limb(x, y, 18, mx, my, 9.5f, -34, i % 2 == 0 ? -0.3f : -0.16f).Limb(mx, my, 9.5f, tx, ty, 1.5f, -36, i % 2 == 0 ? -0.24f : -0.1f);
            }
            // Ears, ragged and forward.
            head.Pair(M, 72, 46, 15, 50, 14, 9, -14, -0.02f).Pair(M, 50, 14, 9, 38, 2, 2, -14, 0.04f).PlatePair(M, 6, -0.32f, 66, 34, 45, 8, 54, 38);
            // Skull, cheeks, and the hinges of the jaw going down behind the teeth.
            head.Limb(M, 56, 40, M, 74, 42, -10, -0.06f);
            head.Pair(M, 72, 76, 25, 44, 108, 18, -6, -0.08f).Pair(M, 44, 108, 18, 38, 138, 11, -8, -0.16f);
            // The brow, pressed down over the eyes.
            head.Pair(M, 106, 60, 13, 62, 40, 13, 26, 0.02f).Pair(M, 62, 40, 13, 46, 48, 7, 20, -0.02f);
            // Muzzle: the ridge down it, wrinkled, and the nose.
            head.Limb(M, 62, 18, M, 100, 25, 22, 0.02f);
            for (int i = 0; i < 3; i++) head.Pair(M, 102 - i * 3, 76 + i * 8, 5.5f, 84 - i * 5, 70 + i * 9, 4, 36, 0.05f - 0.03f * i);
            head.Limb(102, 94, 9, 122, 94, 9, 48, -0.34f).PlatePair(M, 64, -0.3f, 109, 96, 101, 93, 101, 99, 108, 101);
            // The lips drawn up off the teeth.
            head.Pair(M, 110, 112, 13, 74, 106, 13, 32, 0.02f).Pair(M, 74, 106, 13, 48, 122, 10, 26, -0.04f);
            // The dark of the mouth.
            head.Plate(-2, -0.3f, 50, 116, 174, 116, 176, 134, 160, 140, 64, 140, 48, 134);
            // Eyes: slits with an ember behind them.
            head.Of(fire).PlatePair(M, 58, 1.05f, 97, 66, 72, 54, 68, 58, 76, 67, 92, 71).Of(null);
            head.PlatePair(M, 57, -0.4f, 101, 67, 71, 50, 63, 57, 74, 71, 93, 75);
            // The teeth: two fangs like tusks, small ones between, broken ones behind.
            head.Of(BersBone);
            void Tooth(float x, float top, float wide, float down, float lean, float z)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float at = side < 0 ? x : 2 * M - x, tip = side < 0 ? lean : -lean, from = at - wide / 2, to = at + wide / 2;
                    head.Plate(z, 0.98f, from, top, at + wide * 0.1f, top, at + tip, top + down);
                    head.Plate(z, 0.58f, at + wide * 0.1f, top, to, top, at + tip, top + down);
                    head.Limb(from + 1, top + 1, 3.4f, to - 1, top + 1, 3.4f, z + 2, -0.42f);
                }
            }
            Tooth(80, 116, 17, 52, 5, 30);
            Tooth(97, 120, 8, 19, 1, 34);
            Tooth(107, 121, 8, 17, 0, 34);
            Tooth(64, 120, 11, 27, 3, 24);
            Tooth(53, 124, 9, 20, 3, 20);
            head.Of(null);
            var image = head.Draw(r, width, height, 1, 1, 0, 1);
            BersRun(image, r, worn);
            return image;
        }

        // The lower jaw from the front: a horseshoe of it, fangs up, blood falling off the chin.
        static PixelImage BersLowerJaw(Rgba[] r, int width, int height, int worn)
        {
            const float M = 112;
            var jaw = new FxSculpture(width / 224f);
            jaw.Plate(-20, -0.35f, 52, 24, 172, 24, 160, 56, 112, 66, 64, 56);
            jaw.Limb(M - 16, 44, 13, M + 16, 44, 13, -12, -0.2f);
            jaw.Pair(M, 40, 10, 10, 56, 40, 15, 0, -0.1f).Pair(M, 56, 40, 15, 88, 60, 17, 4, -0.04f).Limb(88, 60, 17, 136, 60, 17, 8, 0);
            jaw.Pair(M, 102, 68, 12, 84, 72, 8, 14, -0.1f);
            for (int i = 0; i < 9; i++)
            {
                float x = 52 + i * 15, down = 8 + 18 * Noise(i, 7, 302), top = 62 + 12 * (1 - Math.Abs(i - 4) / 4f);
                jaw.Limb(x, top, 5, x + 1, Math.Min(94, top + down), 2, -4, -0.12f);
            }
            jaw.Of(BersBone);
            void Tooth(float x, float foot, float wide, float up, float lean, float z)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float at = side < 0 ? x : 2 * M - x, tip = side < 0 ? lean : -lean;
                    jaw.Plate(z, 0.92f, at - wide / 2, foot, at + wide * 0.1f, foot, at + tip, foot - up);
                    jaw.Plate(z, 0.55f, at + wide * 0.1f, foot, at + wide / 2, foot, at + tip, foot - up);
                    jaw.Limb(at - wide / 2 + 1, foot, 3.6f, at + wide / 2 - 1, foot, 3.6f, z + 2, -0.42f);
                }
            }
            Tooth(88, 48, 15, 45, 3, 26);
            Tooth(103, 50, 9, 18, 0, 28);
            Tooth(71, 43, 12, 27, 2, 22);
            Tooth(57, 35, 10, 22, 2, 18);
            Tooth(46, 24, 8, 17, 1, 14);
            jaw.Of(null);
            var image = jaw.Draw(r, width, height, 1, 1, 0, 1);
            BersRun(image, r, worn);
            return image;
        }

        // ---- the axe ----

        // Two-bitted, lying with its head to the right, in a room 224 by 125: beaten iron, notched, bound on with rag, wet at both edges.
        static PixelImage BersGreatAxe(Rgba[] r, int width, int height, int worn)
        {
            const float C = 62.5f;
            var axe = new FxSculpture(width / 224f).Of(Ramp5(FxRamp.Dust));
            // The haft: a whole trunk, not straight, and what it is bound with.
            axe.Limb(8, C + 3, 6.5f, 70, C - 1, 5.5f, 0, -0.32f).Limb(70, C - 1, 5.5f, 140, C + 1, 6, 0, -0.32f).Limb(140, C + 1, 6, 212, C, 6, 0, -0.32f);
            axe.Of(r);
            for (int i = 0; i < 6; i++) axe.Limb(24 + i * 9, C - 6 + i % 2, 3.4f, 28 + i * 9, C + 8, 3.4f, 5, i % 2 == 0 ? -0.05f : -0.2f);
            axe.Limb(30, C + 6, 3, 18, C + 30, 1.5f, 3, -0.1f).Limb(36, C + 6, 3, 30, C + 38, 1.5f, 3, -0.16f);
            axe.Of(BersIron);
            axe.Ball(9, C + 3, 10, 6, -0.12f);
            // The eye of the head, and its bands.
            axe.Plate(10, 0.5f, 146, C - 15, 206, C - 13, 210, C, 206, C + 13, 146, C + 15, 142, C);
            for (int i = 0; i < 3; i++) axe.Limb(153 + i * 22, C - 15, 4, 153 + i * 22, C + 15, 4, 12, -0.02f);
            axe.Plate(8, 0.7f, 206, C - 9, 223, C, 206, C + 9);
            // A bit to either side, the upper one lit; each spreads to an edge twice as long as its root.
            for (int side = -1; side <= 1; side += 2)
            {
                float Y(float y) => C + side * y;
                bool lit = side < 0;
                axe.Plate(4, lit ? 0.52f : 0.36f, 150, Y(12), 202, Y(12), 214, Y(34), 221, Y(50), 200, Y(58), 172, Y(61), 146, Y(57), 126, Y(46), 140, Y(32));
                // The bevel, bright, notched where it has met bone and stone.
                axe.Plate(6, lit ? 0.98f : 0.8f, 221, Y(50), 206, Y(57), 199, Y(54), 193, Y(60), 172, Y(62), 164, Y(57), 158, Y(61), 140, Y(56), 124, Y(46), 131, Y(43), 146, Y(48), 172, Y(51), 198, Y(48), 215, Y(41));
                // Hammer marks and a crack across the face.
                axe.Plate(5, lit ? 0.72f : 0.5f, 158, Y(18), 178, Y(17), 172, Y(30), 160, Y(32)).Plate(5, lit ? 0.3f : 0.16f, 182, Y(16), 200, Y(18), 204, Y(34), 188, Y(38));
                axe.Plate(7, -0.2f, 168, Y(56), 171, Y(40), 166, Y(30), 170, Y(29), 175, Y(40), 172, Y(56));
                // Blood along the edge, and running down from it.
                axe.Of(r);
                for (int i = 0; i < 7; i++)
                {
                    float x = 136 + i * 12, edge = 58 - 9 * (float)Math.Pow(Math.Abs(i - 3) / 3f, 2), run = 8 + 16 * Noise(i, side + 2, 303);
                    axe.Limb(x, Y(edge), 4.2f, x + 3 - i * 0.8f, Y(edge - run), 1.6f, 8, lit ? 0.12f : 0);
                }
                axe.Of(BersIron);
            }
            axe.Of(null);
            var image = axe.Draw(BersIron, width, height, 1, 1, 0, 1, r);
            if (worn > 0)
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        if (image[x, y].A == 0) continue;
                        float at = PixelNoise.Value(x / 6, y / 6, 314) * 0.75f + PixelNoise.Value(x, y, 315) * 0.25f;
                        if (at < worn * 0.24f) image[x, y] = default;
                        else if (at < worn * 0.24f + 0.1f) image[x, y] = r[worn == 1 ? 0 : 1];
                    }
            return image;
        }

        // ---- the air ----

        // Air torn by claws, pointing right: four gouges side by side, thick in the middle, ripped along the outer lip, and
        // between them what is left of it hanging in rags.
        static PixelImage BersRipped(Rgba[] r, int size, int one, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f;
            const float span = 104;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far < 0.3f || far >= 1) continue;
                    float turn = (float)(Math.Atan2(v, u) * 180 / Math.PI);
                    if (Math.Abs(turn) > span) continue;
                    float k = (turn + span) / (2 * span), swell = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(k, 0.8)), 0.7);
                    // The saw of the lip: long teeth leaning the way it went, short ones on them.
                    float saw = k * (11 + one) + far * 1.6f, tooth = saw - (float)Math.Floor(saw), fine = k * 37 + far * 3;
                    fine -= (float)Math.Floor(fine);
                    float best = 0;
                    int tone = 4;
                    for (int g = 0; g < 4; g++)
                    {
                        float start = 0.03f + 0.07f * Noise(g, one, 316), end = 0.97f - 0.1f * Noise(g, one, 317);
                        if (k < start || k > end) continue;
                        float own = (float)Math.Sqrt(Math.Sin(Math.PI * (k - start) / (end - start)));
                        float outer = 0.985f - g * 0.17f - 0.1f * (1 - swell) - own * 0.02f - tooth * (g == 0 ? 0.085f : 0.03f) - fine * 0.018f + 0.02f * (float)Math.Sin(k * 23 + g * 2);
                        float thick = (g == 0 ? 0.19f : 0.15f - 0.02f * g) * own * (1 - 0.22f * worn), depth = (outer - far) / Math.Max(0.004f, thick);
                        if (depth < 0 || depth > 1) continue;
                        if (worn > 0 && Noise((int)(turn / 4), g * 7 + (int)(far * 20), 318) < worn * 0.24f + 0.15f * depth) continue;
                        float px = depth * thick * R, level = 1.15f - 0.75f * depth;
                        int t = depth < (g == 0 ? 0.44f : 0.24f) || px < 1.5f ? 0 : depth < 0.5f ? 1 : depth < 0.74f ? 2 : 3;
                        if (level > best) { best = level; tone = Math.Min(4, t + (worn > 1 ? 1 : 0)); }
                    }
                    // The rags: streaks along the way of it, behind the lips.
                    if (best <= 0 && swell > 0.25f && far > 0.4f && far < 0.93f)
                    {
                        float rag = Noise((int)(far * R / 2.5f), one, 319), length = Noise((int)(far * R / 2.5f), one, 320);
                        if (rag > 0.35f + 0.12f * worn && k > 0.1f + 0.4f * length && k < 0.55f + 0.42f * length) { best = 0.5f * swell * (far - 0.3f) * 1.6f; tone = 3; }
                    }
                    if (best > 0) Soft(image, x, y, r[tone], best * (1 - 0.1f * worn));
                }
            return image;
        }

        // Blood thrown out from a blow, seen from above: first one heap of it with tongues licking out every way, then the heap
        // opens in the middle and the tongues tear off, and at the last only long drops are flying.
        static PixelImage BersThrown(Rgba[] r, int width, int height, int one, int worn)
        {
            var splash = new FxSculpture(width / 224f);
            const float M = 112;
            float lie = height / (float)width, C = M * lie;
            void At(double a, float far, out float x, out float y)
            {
                x = M + (float)Math.Cos(a) * far;
                y = C + (float)Math.Sin(a) * far * lie;
            }
            const int count = 21;
            float ring = 42 + 13 * worn, hot = worn == 0 ? 0.42f : worn == 1 ? 0.2f : 0;
            // The body of it: lumps of every size, shoulder to shoulder, so its lip is never a line.
            if (worn < 3)
                for (int i = 0; i < 34; i++)
                {
                    double a = (i + 0.8 * Noise(i, one, 326)) / 34 * Math.PI * 2;
                    if (worn == 2 && Noise(i / 3, one, 327) < 0.4f) continue;
                    float big = (7 + 10 * Noise(i, one, 328)) * (1 - 0.3f * worn);
                    At(a, ring + 7 * (Noise(i, one, 329) - 0.5f), out float x, out float y);
                    At(a + 0.16, ring + 9 * (Noise(i + 1, one, 329) - 0.5f), out float x2, out float y2);
                    splash.Limb(x, y, big, x2, y2, big * 0.8f, -big * 0.3f, hot - 0.02f);
                }
            if (worn == 0)
                for (int i = 0; i < 24; i++)
                {
                    At(i * 2.4, ring * (float)Math.Sqrt((i + 0.5f) / 24), out float x, out float y);
                    splash.Ball(x, y, 16, -6 + 3 * Noise(i, one, 330), 0.6f);
                }
            for (int i = 0; i < count; i++)
            {
                double a = (i + 0.85 * Noise(i, one, 321)) / count * Math.PI * 2, bend = (Noise(i, one, 325) - 0.5) * 0.34;
                float reach = Noise(i, one, 322), far = 60 + 48 * reach * reach + 8 * worn, thick = 5 + 8 * Noise(i, one, 324) * (1.1f - reach);
                far = Math.Min(far, 108);
                At(a + bend, far, out float x, out float y);
                if (worn == 0)
                {
                    At(a, ring, out float x0, out float y0);
                    At(a + bend * 0.4, (ring + far) / 2, out float x1, out float y1);
                    splash.Limb(x0, y0, thick + 5, x1, y1, thick * 0.7f, 1, 0.46f).Limb(x1, y1, thick * 0.7f, x, y, 1.6f, 1, 0.4f);
                }
                else
                {
                    // Torn off: heavy at the front, a tail behind.
                    if (worn == 3 && i % 3 == 0) continue;
                    At(a + bend * 0.6, far - 10 - 16 * reach, out float x1, out float y1);
                    splash.Limb(x1, y1, 0.9f, x, y, (2.2f + thick * 0.42f) * (1.15f - 0.2f * worn), 4, 0.16f + hot);
                    if (worn == 1 && i % 2 == 0)
                    {
                        At(a, ring, out float x0, out float y0);
                        At(a + bend * 0.3, ring + 15 + 10 * reach, out float x2, out float y2);
                        splash.Limb(x0, y0, thick, x2, y2, 1.2f, 1, 0.06f + hot);
                    }
                }
                // One small drop gone ahead of the rest.
                if (i % 4 == worn) { At(a - bend, Math.Min(109, far * 0.86f + 12), out float x3, out float y3); splash.Ball(x3, y3, 2.6f, 4, 0.2f); }
            }
            PixelImage image = splash.Draw(r, width, height, 1, worn < 2 ? 1 : 0.7f, 0, 1 - 0.1f * worn);
            if (worn > 1) return image;
            // Still hot from the blow: every tone of it one step up, and at the very first a torn star of bone white burning through its middle.
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    Rgba c = image[x, y];
                    bool bare = c.A == 0;
                    if (!bare)
                        for (int i = 1; i < 4; i++)
                            if (c.Equals(r[i])) { image[x, y] = r[i - 1]; break; }
                    if (worn > 0) continue;
                    float u = (x + 0.5f) / width * 2 - 1, v = (y + 0.5f) / height * 2 - 1, far = (float)Math.Sqrt(u * u + v * v);
                    double at = (Math.Atan2(v, u) / (Math.PI * 2) + 0.5) * 27;
                    int point = (int)at;
                    float across = (float)Math.Abs(at - point - 0.5) * 2, tip = 0.62f + 0.34f * Noise(point % 27, one, 335), edge = tip - (tip - 0.5f) * across;
                    // Dark cuts run into it between the points.
                    bool cut = across > 0.8f && far > 0.2f + 0.2f * Noise(point % 27, one, 336) && far < edge;
                    if (far < edge * 0.84f && (bare || far < edge * 0.62f)) image[x, y] = cut ? r[1] : far < edge * 0.5f ? BersBone[0] : BersBone[1];
                    else if (bare && far < edge) image[x, y] = far < edge - 0.05f ? r[0] : r[1];
                }
            return image;
        }

        // ---- the floor ----

        // Crooked rock thrust up out of it: three or four fangs of stone leaning their own ways, red in the cracks and at the root.
        static PixelImage BersCrag(Rgba[] r, int width, int height, int one, int worn)
        {
            var crag = new FxSculpture(width / 64f);
            var blood = Ramp5(FxRamp.Blood);
            const float foot = 77;
            int count = 3 + (one & 1);
            for (int i = 0; i < count; i++)
            {
                // The tallest stands in the middle and behind.
                bool main = i == 0;
                float side = main ? 0 : i % 2 == 0 ? 1 : -1, x = 32 + side * (13 + 5 * Noise(i, one, 331)) + (i == 3 ? 7 : 0), tall = main ? 62 + 11 * Noise(i, one, 332) : i == 3 ? 20 : 30 + 16 * Noise(i, one, 332);
                float lean = (main ? (Noise(i, one, 333) - 0.5f) * 20 : side * (7 + 8 * Noise(i, one, 333))), wide = main ? 13 : 8 + 3 * Noise(i, one, 334), top = foot - tall, z = main ? 0 : 6 + i;
                float tx = x + lean, kx = x + lean * 0.35f, ky = foot - tall * (0.45f + 0.2f * Noise(i, one, 335));
                // Lit face, dark face, and the broken shoulder between.
                crag.Of(BersStone);
                crag.Plate(z, 0.74f, x - wide, foot, kx - wide * 0.95f, ky + 6, kx - wide * 0.45f, ky - 5, tx - 2.5f, top + 3, tx + 1, top, kx + wide * 0.12f, ky + 3, x + wide * 0.1f, foot);
                crag.Plate(z, 0.26f, x + wide * 0.1f, foot, kx + wide * 0.12f, ky + 3, tx + 1, top, tx + 3.5f, top + 7, kx + wide * 0.8f, ky - 3, kx + wide * 0.72f, ky + 7, x + wide * 1.1f, foot);
                crag.Plate(z + 1, 0.96f, kx - wide * 0.45f, ky - 5, tx - 2.5f, top + 3, tx + 1, top, kx - wide * 0.05f, ky - 2);
                // The split that runs up it.
                crag.Of(blood).Plate(z + 2, main ? 0.95f : 0.7f, x - wide * 0.3f, foot, kx - wide * 0.3f, ky + 9, kx + wide * 0.16f, ky + 1, kx - wide * 0.02f, ky + 11, x + wide * 0.1f, foot).Of(null);
            }
            // Rubble and red at the root.
            crag.Of(blood);
            for (int i = 0; i < 6; i++) crag.Limb(9 + i * 9.4f, foot - 2, 3.6f, 12 + i * 9.4f, foot - 1, 3, 9, 0.18f - 0.1f * (i & 1));
            crag.Of(BersStone);
            for (int i = 0; i < 5; i++) crag.Plate(14, 0.4f + 0.3f * Noise(i, one, 336), 6 + i * 11, foot, 8 + i * 11, foot - 7 - 5 * Noise(i, one, 337), 14 + i * 11, foot - 5, 16 + i * 11, foot);
            crag.Of(null);
            var image = crag.Draw(BersStone, width, height, 0.94f, 0.8f, 0, 1, worn == 0 ? null : blood);
            if (worn > 0)
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        if (image[x, y].A == 0) continue;
                        // Whole lumps go, from the top.
                        float at = Noise((x + y / 3) / Math.Max(3, width / 10), (y - x / 4) / Math.Max(3, width / 9), 338) * 0.65f + 0.35f * y / height;
                        if (at < worn * 0.25f) image[x, y] = default;
                        else if (at < worn * 0.25f + 0.05f) image[x, y] = blood[2];
                    }
            return image;
        }

        // The floor smashed in, from above: plates of it thrown at angles about a pit, red light standing in every gap.
        static PixelImage BersBroken(Rgba[] r, int width, int height, int one, int worn)
        {
            var image = new PixelImage(width, height);
            float cell = Math.Max(7, width / 9.5f);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f - width / 2f, py = (y + 0.5f - height / 2f) * width / height, far = (float)Math.Sqrt(px * px + py * py) / (width / 2f);
                    if (far >= 1) continue;
                    // Plates grow with the distance: dust in the middle, slabs at the rim.
                    float ang = (float)Math.Atan2(py, px), grow = (float)Math.Pow(far, 0.72), gx = (float)Math.Cos(ang) * grow * width / 2 / cell, gy = (float)Math.Sin(ang) * grow * width / 2 / cell;
                    int cx = (int)Math.Floor(gx), cy = (int)Math.Floor(gy), bx = 0, by = 0;
                    float d1 = 99, d2 = 99, ox = 0, oy = 0;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            float sx = cx + i + 0.12f + 0.76f * Noise(cx + i + 40, cy + j + 40, 341 + one), sy = cy + j + 0.12f + 0.76f * Noise(cx + i + 40, cy + j + 40, 347 + one), d = (gx - sx) * (gx - sx) + (gy - sy) * (gy - sy);
                            if (d < d1) { d2 = d1; d1 = d; bx = cx + i; by = cy + j; ox = gx - sx; oy = gy - sy; }
                            else if (d < d2) d2 = d;
                        }
                    float edge = (float)(Math.Sqrt(d2) - Math.Sqrt(d1)), own = Noise(bx + 40, by + 40, 353 + one), centre = (float)Math.Pow(Math.Sqrt((gx - ox) * (gx - ox) + (gy - oy) * (gy - oy)) * cell / (width / 2f), 1 / 0.72);
                    // The rim is as ragged as its plates; every fourth plate near it held.
                    if (centre > 0.86f + 0.12f * own || centre > 0.62f && own < 0.2f) 
                    {
                        if (edge < 0.1f && far < 0.93f) Soft(image, x, y, r[3], 0.7f - 0.2f * worn);
                        continue;
                    }
                    float gap = 0.2f * (1 - 0.55f * far);
                    if (edge < gap || far < 0.1f)
                    {
                        // Down in the gap: hot in the middle of the blow, dark blood further out, and it cools.
                        float heat = 1.05f - far * 0.95f - 0.3f * worn + 0.35f * (1 - edge / gap) * (worn == 0 ? 1 : 0.3f);
                        Soft(image, x, y, Shade5(r, 0.95f - heat, x, y), 1);
                        continue;
                    }
                    // A plate, tipped its own way: one lip lit, the other in the dark, and red thrown up its near side.
                    float tip = (ox * (own - 0.5f) * 2.2f - oy * (0.7f + 0.5f * own)) * 0.8f, light = 0.42f + 0.2f * (own - 0.5f) + 0.34f * tip + (edge < gap + 0.07f && -oy + ox * 0.4f > 0.05f ? 0.28f : 0);
                    light = Math.Clamp(light, 0.04f, 0.95f);
                    bool lit = worn < 2 && edge < gap + 0.05f && oy > 0;
                    Soft(image, x, y, lit ? r[2] : Shade5(BersStone, 0.98f - light, x, y), (far > 0.85f ? 0.8f : 1) - 0.14f * worn);
                }
            return image;
        }

        // The ground rent from end to end, running right: walls going down, the red lying at the bottom, lips turned up.
        // One: how wide it gapes (0 to 5; +6 not used), worn: how far it has cooled.
        static PixelImage BersChasm(Rgba[] r, int width, int height, int one, int worn)
        {
            var image = new PixelImage(width, height);
            float mid = height / 2f, most = height * 0.36f * (0.16f + 0.168f * Math.Min(5, one));
            for (int x = 0; x < width; x++)
            {
                float k = (x + 0.5f) / width, taper = Math.Min(1, k * 9) * (float)Math.Pow(Math.Min(1, (1 - k) * 2.6f), 0.7);
                // Its line is a walk of straight breaks, never a wave; and the two lips do not match.
                float Break(int salt, float every, float amount)
                {
                    float at = k * every;
                    int i = (int)at;
                    float u = at - i;
                    return ((Noise(i, salt, 361) - 0.5f) * (1 - u) + (Noise(i + 1, salt, 361) - 0.5f) * u) * amount;
                }
                float line = mid + Break(1, 9, height * 0.26f) * Math.Min(1, k * 6), above = most * taper * (1 + Break(2, 21, 1.1f)), below = most * taper * (1 + Break(3, 19, 1.1f));
                float lipA = (3 + height * 0.075f * (1 + Break(4, 27, 1.6f))) * (0.3f + 0.7f * taper), lipB = (3 + height * 0.06f * (1 + Break(5, 23, 1.6f))) * (0.3f + 0.7f * taper);
                for (int y = 0; y < height; y++)
                {
                    float v = y + 0.5f - line;
                    if (v > -above && v < below)
                    {
                        // The far wall shows its face; the near one only its edge.
                        float deep = v < 0 ? -v / Math.Max(1, above) : v / Math.Max(1, below), wall = v < 0 ? 0.42f : 0.74f;
                        if (deep > wall && above + below > 7)
                        {
                            float strata = Noise(x / 5, (int)((deep - wall) * 9), 362);
                            image[x, y] = v < 0 ? Shade5(BersStone, 0.55f + 0.4f * (1 - (deep - wall) / (1 - wall)) - 0.16f * strata, x, y) : BersStone[4];
                        }
                        else
                        {
                            float heat = (1 - deep / wall) * 0.75f + 0.35f - 0.27f * worn + 0.24f * (Noise(x / 4, y / 2, 363) - 0.5f);
                            image[x, y] = Shade5(r, 0.95f - heat, x, y);
                        }
                    }
                    else
                    {
                        float outer = v < 0 ? (-v - above) / lipA : (v - below) / lipB;
                        if (outer > 1) continue;
                        int plate = (x + (v < 0 ? 0 : 7)) / Math.Max(5, height / 9);
                        float own = Noise(plate, v < 0 ? 1 : 2, 364);
                        if (outer > 0.45f + 0.55f * own) continue;
                        bool joint = (x + (v < 0 ? 0 : 7)) % Math.Max(5, height / 9) == 0;
                        float light = (v < 0 ? 0.4f + 0.4f * outer : 0.86f - 0.5f * outer) + 0.24f * (own - 0.5f);
                        image[x, y] = joint ? BersStone[4] : outer < 0.16f && worn < 2 ? r[2] : Shade5(BersStone, 0.98f - light, x, y);
                    }
                }
                // Side cracks off it, short and forked.
                for (int side = -1; side <= 1; side += 2)
                {
                    if (Noise(x / 3, side + 5, 365) < 0.86f || taper < 0.3f || x % 3 != 0) continue;
                    float from = line + side * (side < 0 ? above : below), px = x, reach = height * (0.1f + 0.2f * Noise(x, side + 5, 366));
                    for (int n = 0; n < reach; n++)
                    {
                        int qy = (int)(from + side * n);
                        px += (Noise(x + n / 3, side + 5, 367) - 0.36f) * 1.7f;
                        Soft(image, (int)px, qy, r[worn > 1 ? 4 : n < reach * 0.5f ? 2 : 3], 1);
                        if (n < reach * 0.4f) Soft(image, (int)px + 1, qy, r[3], 1);
                    }
                }
            }
            return image;
        }
    }
}

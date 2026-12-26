using System;

namespace Game.Client
{
    // The priest's great shapes (Docs/PlayerMotion.md 4): an angel of six wings as tall as the screen, the wings alone, the
    // windows of a cathedral, the great round window that lies on the floor as light, its bell, a crown of twelve rays,
    // the ring a bell's note makes, a spring standing up like a lily, and a halo made of chain.
    static partial class SkillFxArt
    {
        // Kinds. Each has four variants and, over them, four steps of how far it has come apart (0 whole to 3).
        // PriestAngel: 0 wings shut over it, 1 half open, 2 open with the hands held out, 3 open and up with the arms raised.
        // PriestSpan (the wings alone): 0 shut to 3 thrown up. PriestPane and PriestRose: 0 only its lines, 1 dim, 2 lit, 3 blazing.
        // Those two also stand between the four, in quarters of a step (PriestPose).
        // PriestBell: where the clapper is, 0 left, 1 middle, 2 right; 3 struck. PriestCrown, PriestNote, PriestFont, PriestLinks: which of them.
        public const int PriestAngel = 0, PriestSpan = 64, PriestPane = 128, PriestRose = 192, PriestBell = 256, PriestCrown = 320, PriestNote = 384, PriestFont = 448, PriestLinks = 512;

        public static int PriestFrame(int kind, int variant, int worn = 0) => kind + (variant & (kind <= PriestSpan ? 51 : 3)) + 4 * Math.Clamp(worn, 0, 3);

        static partial void PriestArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~63, variant = frame & 3, worn = frame >> 2 & 3;
            float pose = variant + (frame >> 4 & 3) * 0.25f;
            image = kind == PriestAngel && PriestPainted ? PriestPaintedAngel(r, size, pose, worn)
                : kind == PriestSpan && PriestPainted ? PriestPaintedWings(r, size, pose, worn)
                : kind == PriestAngel ? Seraph(r, size, variant, worn)
                : kind == PriestSpan ? WingSpan(r, size, variant, worn)
                : kind == PriestPane ? Lancet(r, size, variant, worn)
                : kind == PriestRose ? RoseWindow(r, size, variant, worn)
                : kind == PriestBell ? Bell(r, size, variant, worn)
                : kind == PriestCrown ? Crown(r, size, variant, worn)
                : kind == PriestNote ? Note(r, size, variant, worn)
                : kind == PriestFont ? Font(r, size, variant, worn)
                : Links(r, size, variant, worn);
        }

        // How tall they are for their width.
        public const float PriestAngelTall = 0.806f, PriestSpanTall = 0.712f, PriestPaneTall = 1.9f, PriestBellTall = 1.12f, PriestFontTall = 1.2f;

        // Whether a pixel is gone at this step of coming apart: in flakes, not in dots.
        static bool Flaked(int x, int y, int worn, int grain = 4) => worn > 0 && Noise(x / grain, y / grain, 261) * 0.75f + Noise(x, y, 262) * 0.25f < worn * 0.25f;

        // ---- wings ----

        // One wing hung from a shoulder: an arm at one angle (degrees, up is positive, out is nought), long feathers fanned
        // from low (the one by the body) to high (the one at the tip), and two shorter rows over their roots.
        static void Feathered(FxSculpture body, float middle, float x, float y, int side, float arm, float low, float high, float span, float z, int count, float light = 0)
        {
            float Cx(float a) => (float)Math.Cos(a * Math.PI / 180) * side;
            float Sy(float a) => -(float)Math.Sin(a * Math.PI / 180);
            float sx = middle + side * x, reach = span * 0.42f;
            // The arm bends: up to the wrist, then along.
            float bend = arm + 16, ex = sx + Cx(bend) * reach * 0.55f, ey = y + Sy(bend) * reach * 0.55f, wx = ex + Cx(arm - 14) * reach * 0.6f, wy = ey + Sy(arm - 14) * reach * 0.6f;
            for (int row = 0; row < 3; row++)
            {
                int n = row == 0 ? count : count - row;
                for (int i = 0; i < n; i++)
                {
                    float f = i / (float)(n - 1), a = low + (high - low) * (float)Math.Pow(f, 0.85);
                    float k = Math.Min(1, f * 1.25f), rx = k < 0.5f ? sx + (ex - sx) * k * 2 : ex + (wx - ex) * (k * 2 - 1), ry = k < 0.5f ? y + (ey - y) * k * 2 : ey + (wy - ey) * (k * 2 - 1);
                    float length = span * (row == 0 ? 0.3f + 0.36f * (float)Math.Sin(Math.Min(1, f * 1.15f) * Math.PI / 2) : row == 1 ? 0.2f + 0.15f * f : 0.11f + 0.07f * f);
                    float wide = span * (row == 0 ? 0.042f : row == 1 ? 0.038f : 0.034f), tx = rx + Cx(a) * length, ty = ry + Sy(a) * length;
                    // The quill's root narrow, broad two thirds along, the tip round.
                    float mx = rx + (tx - rx) * 0.62f, my = ry + (ty - ry) * 0.62f, at = z + row * 6 + i * 0.45f;
                    body.Limb(rx, ry, wide * 0.7f, mx, my, wide, at, light - 0.02f + row * 0.08f + (i & 1) * 0.05f);
                    body.Limb(mx, my, wide, tx, ty, wide * 0.42f, at, light + 0.08f + row * 0.08f + (i & 1) * 0.05f);
                }
            }
            body.Limb(sx, y, span * 0.045f, ex, ey, span * 0.05f, z + 20, light + 0.2f).Limb(ex, ey, span * 0.05f, wx, wy, span * 0.036f, z + 20, light + 0.24f);
        }

        static void WingPair(FxSculpture body, float middle, float x, float y, float arm, float low, float high, float span, float z, int count, float light = 0)
        {
            Feathered(body, middle, x, y, 1, arm, low, high, span, z, count, light);
            Feathered(body, middle, x, y, -1, arm, low, high, span, z, count, light);
        }

        static PixelImage WingSpan(Rgba[] r, int width, int pose, int worn)
        {
            const float M = 112;
            var body = new FxSculpture(width / 312f).At(44, 50);
            if (pose == 0) WingPair(body, M, 10, 70, 58, -78, -58, 118, 0, 10);
            else if (pose == 1) WingPair(body, M, 8, 82, 48, -84, 12, 128, 0, 11);
            else if (pose == 2) WingPair(body, M, 7, 88, 34, -86, 44, 142, 0, 12);
            else WingPair(body, M, 7, 104, 54, -70, 78, 142, 0, 12);
            return body.Draw(r, width, (int)(width * PriestSpanTall), 0.86f, 1, worn * 0.27f);
        }

        // ---- the angel ----

        static PixelImage Seraph(Rgba[] r, int width, int pose, int worn)
        {
            const float M = 112, H = 62;
            var body = new FxSculpture(width / 360f).At(68, 60);
            var gold = Ramp5(FxRamp.Gold);
            // The crown of rays behind its head: twelve, every third the longer.
            body.Of(gold);
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6;
                float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a), far = i % 3 == 0 ? 41 : 32;
                body.Limb(M + cos * 22, H - 2 - sin * 22, 2.3f, M + cos * far, H - 2 - sin * far, 0.5f, -6, 0.35f);
            }
            float px = 0, py = 0;
            for (int i = 0; i <= 28; i++)
            {
                double a = i * Math.PI / 14;
                float x = M + (float)Math.Cos(a) * 19, y = H - 2 - (float)Math.Sin(a) * 19;
                if (i > 0) body.Limb(px, py, 2.1f, x, y, 2.1f, -4, 0.35f);
                px = x;
                py = y;
            }
            body.Of(null);
            // Six wings: a pair over the head, a pair at the side, a pair about the feet.
            if (pose == 0)
            {
                WingPair(body, M, 8, 88, 66, 76, 104, 96, -34, 8, -0.1f);
                WingPair(body, M, 14, 90, -40, -96, -70, 118, 26, 9);
                WingPair(body, M, 8, 118, -60, -104, -84, 96, -28, 8, -0.1f);
            }
            else if (pose == 1)
            {
                WingPair(body, M, 9, 88, 62, 40, 84, 116, -34, 9, -0.08f);
                WingPair(body, M, 12, 92, 8, -80, -14, 130, -28, 11);
                WingPair(body, M, 9, 116, -46, -96, -52, 108, -32, 9, -0.1f);
            }
            else
            {
                float up = pose == 3 ? 9 : 0;
                WingPair(body, M, 9, 88, 50 + up, 20 + up, 70 + up, 134, -36, 10, -0.06f);
                WingPair(body, M, 12, 94, 14 + up, -52, 14 + up, 146, -28, 12, 0.03f);
                WingPair(body, M, 9, 114, -30 + up / 2, -92, -26, 122, -33, 10, -0.1f);
            }
            // The gown: a bell of long folds from the breast down, gold at the neck and down the middle.
            for (int i = 0; i < 9; i++)
            {
                float k = (i - 4) / 4f, top = M + k * 12, hem = M + k * 40, dark = i % 2 == 0 ? 0.06f : -0.16f;
                body.Limb(top, 116, 6.5f, M + k * 20, 150, 8.5f, -2 + (1 - Math.Abs(k)) * 5 + (i % 2 == 0 ? 2.5f : 0), dark).Limb(M + k * 20, 150, 8.5f, hem, 216, 11, -2 + (1 - Math.Abs(k)) * 5 + (i % 2 == 0 ? 2.5f : 0), dark);
            }
            body.Limb(M, 90, 15, M, 112, 12.5f, 4).Pair(M, 104, 90, 10, 96, 89, 8, 4);
            body.Of(gold).Plate(24, 0.72f, M - 2.6f, 100, M + 2.6f, 100, M + 4.4f, 214, M - 4.4f, 214);
            body.PlatePair(M, 23, 0.62f, M, 98, 97, 82, 100, 79, M, 92).PlatePair(M, 25, 0.5f, M, 124, 97, 119, 97, 123, M, 128.5f).Of(null);
            // The arms: joined in prayer; half open; held out over whoever is below; raised to the sky.
            if (pose < 2)
            {
                body.Pair(M, 92, 90, 7.5f, 88, 112, 7.5f, 10, -0.04f).Pair(M, 88, 112, 8, 106, 104, 5, 26);
                body.Limb(M, 104, 4.2f, M, 91, 2, 40, 0.24f);
            }
            else if (pose == 2)
            {
                body.Pair(M, 92, 90, 7.5f, 77, 111, 7.5f, 10, -0.02f).Pair(M, 77, 111, 8, 60, 128, 9.5f, 12, -0.02f);
                body.Pair(M, 59, 129, 4.4f, 51, 138, 3.6f, 16, 0.26f).Pair(M, 51, 138, 1.6f, 45, 146, 1, 17, 0.3f).Pair(M, 52, 138, 1.6f, 51, 148, 1, 17, 0.3f);
            }
            else
            {
                body.Pair(M, 91, 88, 7.5f, 72, 78, 7.5f, 10).Pair(M, 72, 78, 8, 64, 58, 8.5f, 12);
                body.Pair(M, 63, 56, 4.2f, 60, 44, 3.4f, 16, 0.26f).Pair(M, 60, 44, 1.6f, 55, 35, 1, 17, 0.3f).Pair(M, 60, 44, 1.6f, 62, 34, 1, 17, 0.3f);
            }
            // The head: long hair parted over a quiet face, the eyes shut.
            body.Limb(M, 72, 5, M, 86, 6, 17, 0.02f);
            body.Pair(M, 103, 54, 6.5f, 97, 72, 4.6f, 12, -0.16f).Pair(M, 97, 72, 4.6f, 93, 92, 3, 15, -0.14f);
            body.Limb(M, H - 4, 12, M, H + 1, 11.5f, 14, 0).Limb(M, H + 1, 9.2f, M, H + 9, 5.6f, 22, 0.24f);
            body.Pair(M, 110, 50, 5, 102, 58, 4, 25, -0.1f);
            body.PlatePair(M, 44, 0.02f, 103.5f, 64, 109, 65, 108.5f, 66.4f, 104.5f, 65.8f);
            body.Plate(44, 0.45f, M - 0.8f, 64, M + 0.8f, 64, M + 1.2f, 69, M - 1.2f, 69).Plate(44, 0.3f, M - 1.8f, 71.4f, M + 1.8f, 71.4f, M + 1.2f, 72.6f, M - 1.2f, 72.6f);
            return body.Draw(r, width, (int)(width * PriestAngelTall), 0.74f, 1, worn * 0.27f);
        }

        // ---- glass ----

        // A pane of coloured glass: which colour by its number (or, from 1000, the ramp itself), how bright by how the window is lit.
        static Rgba Glass(int pane, int lit, float dim, int x, int y)
        {
            float pick = Noise(pane, 7, 263);
            var kind = pane >= 1000 ? (FxRamp)(pane - 1000) : pick < 0.46f ? FxRamp.Gold : pick < 0.58f ? FxRamp.Heal : pick < 0.8f ? FxRamp.Holy : FxRamp.Cold;
            var ramp = Ramp5(kind);
            var c = Shade5(ramp, (lit == 3 ? 0.12f : lit == 2 ? 0.3f : 0.56f) + dim * 0.34f + 0.14f * Noise(pane, 8, 263), x, y);
            return A(c, lit == 3 ? 255 : lit == 2 ? 230 : 190);
        }

        // How far inside a pointed arch a point is (in widths; negative outside): w wide standing on bottom, its sides straight to spring.
        static float Arch(float x, float y, float middle, float w, float spring, float bottom)
        {
            float u = Math.Abs(x - middle);
            if (y > bottom) return bottom - y;
            if (y >= spring) return Math.Min(w / 2 - u, bottom - y);
            // Each side is an arc about a point across the middle.
            float R = w * 0.86f, dx = u + (R - w / 2), dy = y - spring;
            return R - (float)Math.Sqrt(dx * dx + dy * dy);
        }

        // One tall window of a cathedral: three lights under a round one, leaded, in a frame of gold stone.
        static PixelImage Lancet(Rgba[] r, int width, int lit, int worn)
        {
            int height = (int)(width * PriestPaneTall);
            var image = new PixelImage(width, height);
            float s = width, spring = s * 0.78f, bottom = height - 1, M = s / 2, frame = Math.Max(2.5f, s * 0.055f), bar = Math.Max(1.1f, s * 0.018f);
            float cy = s * 0.56f, R = s * 0.215f;
            var gold = Ramp5(FxRamp.Gold);
            for (int y = 0; y < height; y++)
            {
                // It stands in the air: its foot goes to nothing.
                float foot = Math.Min(1, (height - y) / (height * 0.22f));
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f, depth = Arch(px, py, M, s - 2, spring, bottom + 9);
                    if (depth <= 0 || Flaked(x, y, worn)) continue;
                    if (depth < frame)
                    {
                        Soft(image, x, y, depth < 1.4f ? r[0] : depth > frame - 1.2f ? gold[1] : gold[px < M ? 2 : 3], foot);
                        continue;
                    }
                    float ux = px - M, uy = py - cy, far = (float)Math.Sqrt(ux * ux + uy * uy), line;
                    int pane;
                    float dim;
                    if (far < R + bar)
                    {
                        // The round light: six petals about an eye.
                        double turn = Math.Atan2(uy, ux) / (Math.PI / 3) + 6.5;
                        float across = Math.Abs((float)(turn - Math.Floor(turn)) - 0.5f) * 2, edge = (1 - across) * far * 0.52f;
                        line = Math.Min(Math.Abs(far - R), far > R * 0.34f ? Math.Min(edge, far - R * 0.34f) : R * 0.34f - far);
                        pane = far < R * 0.34f ? 40 : 41 + (int)turn % 6 % 2;
                        dim = far / R * 0.5f;
                    }
                    else
                    {
                        // Three lights, the middle one the taller, each with its own point.
                        float w = (s - 2 * frame) / 3, best = -99;
                        int which = 0;
                        for (int i = -1; i <= 1; i++)
                        {
                            float inside = Arch(px, py, M + i * w, w, s * (i == 0 ? 1.0f : 0.93f), height + 20);
                            if (inside > best) { best = inside; which = i; }
                        }
                        if (best < bar)
                        {
                            // Stone between them, with small bits of glass set into the corners.
                            bool stone = best > -bar * 2 || far < R + bar * 3 || depth < frame + bar * 2;
                            Soft(image, x, y, stone ? gold[best > 0 ? 0 : 1] : Glass(50 + (px < M ? 0 : 1), lit, 0.4f, x, y), foot * (stone || lit > 0 ? 1 : 0.2f));
                            continue;
                        }
                        // Leaded in lozenges, and a round piece in the middle of each light.
                        float gx = (px - M - which * w) / w, gy = (py - s * 0.95f) / w, ry = gy % 1.5f - 0.75f, round = (float)Math.Sqrt(gx * gx + ry * ry);
                        float a = gx * 2.2f + gy * 1.5f + 40, b = gx * 2.2f - gy * 1.5f + 40, fa = Math.Abs(a - (float)Math.Floor(a) - 0.5f), fb = Math.Abs(b - (float)Math.Floor(b) - 0.5f);
                        line = round < 0.31f ? (0.31f - round) * w : Math.Min((round - 0.31f) * w, (0.5f - Math.Max(fa, fb)) * w * 0.4f);
                        pane = round < 0.31f ? 60 + (int)(gy / 1.5f) + which + 1 : (int)a * 13 + (int)b * 7 + which * 31 + 90;
                        dim = round < 0.31f ? round : 0.35f + 0.3f * Math.Abs(gx);
                    }
                    if (line < bar) Soft(image, x, y, lit == 3 ? r[0] : lit == 0 ? gold[1] : gold[2], foot);
                    else if (lit > 0) Soft(image, x, y, Glass(pane, lit, dim, x, y), foot * (lit == 1 ? 0.75f : 0.95f));
                    else Soft(image, x, y, r[4], foot * 0.22f);
                }
            }
            return image;
        }

        // The great round window as light upon the floor: an eye, twelve small lights, twelve long petals, twenty-four roundels in the rim.
        static PixelImage RoseWindow(Rgba[] r, int size, int lit, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, bar = Math.Clamp(1.6f / R, 0.011f, 0.05f);
            var gold = Ramp5(FxRamp.Gold);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1 || Flaked(x, y, worn, 5)) continue;
                    double turn = Math.Atan2(v, u) / (Math.PI / 6) + 12;
                    float line, dim;
                    int pane;
                    if (far > 0.95f)
                    {
                        // The rim: two bright lines.
                        if (far > 1 - bar * 1.3f || Math.Abs(far - 0.955f) < bar) image[x, y] = r[0];
                        else Soft(image, x, y, gold[1], 0.7f);
                        continue;
                    }
                    if (far > 0.79f)
                    {
                        double k = turn * 2;
                        float along = (float)(k - Math.Floor(k)) - 0.5f, ax = along * (float)(Math.PI / 12) * far, ay = far - 0.87f, round = (float)Math.Sqrt(ax * ax + ay * ay);
                        line = Math.Min(Math.Abs(round - 0.066f), far - 0.79f);
                        pane = 1000 + (int)(round >= 0.066f ? FxRamp.Gold : (int)k % 2 == 0 ? FxRamp.Holy : FxRamp.Cold);
                        dim = round < 0.066f ? round * 6 : 1.1f;
                    }
                    else if (far > 0.36f)
                    {
                        // A petal: narrow at the eye, round-headed at the rim; what is between two of them is another pane.
                        float along = Math.Abs((float)(turn - Math.Floor(turn)) - 0.5f) * (float)(Math.PI / 6), head = 0.655f, half = 0.118f, inside;
                        if (far < head) inside = (0.5f * (float)(Math.PI / 6) * 0.86f - along) * far;
                        else
                        {
                            float ax = along * far, ay = far - head;
                            inside = head * 0.225f - (float)Math.Sqrt(ax * ax + ay * ay);
                        }
                        inside = Math.Min(inside, far - 0.36f);
                        // A smaller drop within the petal.
                        float dx = along * far, dy = (far - 0.6f) * 0.55f, drop = half * 0.52f - (float)Math.Sqrt(dx * dx + dy * dy);
                        line = Math.Min(Math.Abs(inside), inside > 0 ? Math.Abs(drop) : 9);
                        pane = 1000 + (int)(inside <= 0 ? FxRamp.Cold : drop > 0 ? ((int)turn % 3 == 0 ? FxRamp.Heal : FxRamp.Holy) : FxRamp.Gold);
                        dim = inside <= 0 ? 0.9f : drop > 0 ? 0.1f : 0.5f;
                    }
                    else if (far > 0.15f)
                    {
                        float along = (float)(turn - Math.Floor(turn)) - 0.5f, ax = along * (float)(Math.PI / 6) * far, ay = far - 0.265f, round = (float)Math.Sqrt(ax * ax + ay * ay);
                        line = Math.Min(Math.Abs(round - 0.063f), Math.Min(0.36f - far, far - 0.15f));
                        pane = 1000 + (int)(round < 0.063f ? FxRamp.Holy : FxRamp.Gold);
                        dim = round < 0.063f ? 0.1f : 0.6f;
                    }
                    else
                    {
                        line = 0.15f - far;
                        pane = 1000 + (int)FxRamp.Holy;
                        dim = far * 2;
                    }
                    if (line < bar) image[x, y] = lit == 0 ? gold[1] : r[line < bar * 0.6f ? 0 : 1];
                    else if (lit > 0) Soft(image, x, y, Glass(pane, lit, dim, x, y), lit == 1 ? 0.45f : lit == 2 ? 0.7f : 0.95f);
                }
            }
            return image;
        }

        // ---- the bell ----

        static PixelImage Bell(Rgba[] r, int width, int clapper, int worn)
        {
            int height = (int)(width * PriestBellTall);
            var image = new PixelImage(width, height);
            float s = width / 100f, swing = clapper == 0 ? -19 : clapper == 1 ? 0 : 19, bright = clapper == 3 ? 0.24f : 0;
            var holy = Ramp5(FxRamp.Holy);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = (x + 0.5f) / s - 50, py = (y + 0.5f) / s, half = BellHalf(py), u = half <= 0 ? 9 : px / half;
                    if (Flaked(x, y, worn)) continue;
                    if (Math.Abs(u) < 1)
                    {
                        float edge = (1 - Math.Abs(u)) * half * s;
                        // Round: the light from the upper left, a second gleam thrown back along the right.
                        float dim = 0.3f + 0.62f * Math.Abs(u + 0.34f) - 0.3f * Math.Max(0, u - 0.8f) * 5 + (py < 26 ? 0.1f : 0) - bright;
                        bool band = Math.Abs(py - 35) < 1.5f || Math.Abs(py - 39.5f) < 1 || Math.Abs(py - 74) < 1.6f || py > 87 && py < 94, under = py > 36.5f && py < 37.8f || py > 75.6f && py < 77 || py > 94;
                        bool cross = Math.Abs(px) < 2.2f && Math.Abs(py - 56) < 11 || Math.Abs(py - 52.5f) < 2.2f && Math.Abs(px) < 7.5f;
                        image[x, y] = edge < 1.3f ? r[0] : cross ? holy[0] : under ? r[4] : Shade5(band ? holy : r, band ? dim * 0.8f : dim, x, y);
                        continue;
                    }
                    // The crown it hangs by, and below the mouth its dark and the clapper.
                    float loop = (float)Math.Sqrt(px * px / 1.5f + (py - 10) * (py - 10));
                    if (py < 17 && Math.Abs(loop - 6.5f) < 1.9f) { image[x, y] = r[loop > 6.5f ? 1 : 3]; continue; }
                    float cx = px - swing, ball = (float)Math.Sqrt(cx * cx + (py - 103) * (py - 103));
                    if (ball < 7.5f) image[x, y] = ball > 6.4f ? r[1] : Shade5(holy, 0.2f + (cx + py - 103) * 0.05f + 0.3f, x, y);
                    else if (py > 96 && py < 101 && Math.Abs(px) < 40 - (py - 96) * 5) image[x, y] = A(r[4], 210);
                }
            }
            return image;
        }

        // Half as wide as a bell is at each height: a round shoulder, a long waist, and the lip thrown out.
        static float BellHalf(float y)
        {
            if (y < 15 || y > 97) return 0;
            float k = (y - 15) / 82f;
            return y < 24 ? 21 * (float)Math.Sqrt(1 - (24 - y) * (24 - y) / 90f) : 21 + 9 * k + 18 * (float)Math.Pow(k, 4.2) - (y > 93 ? (y - 93) * 1.6f : 0);
        }

        // ---- rings ----

        // A halo with a body: a double ring and twelve rays standing off it, every third the longer; variant 0 short to 3 full.
        static PixelImage Crown(Rgba[] r, int size, int reach, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, ring = 0.56f, bar = Math.Max(1.2f / R, 0.012f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1 || far < 0.3f || Flaked(x, y, worn)) continue;
                    if (Math.Abs(far - ring) < bar * 1.5f) { image[x, y] = r[0]; continue; }
                    if (Math.Abs(far - ring + 0.085f) < bar) { image[x, y] = r[1]; continue; }
                    double turn = Math.Atan2(v, u) / (Math.PI / 6) + 12.5;
                    int which = (int)turn % 12;
                    float along = Math.Abs((float)(turn - Math.Floor(turn)) - 0.5f) * (float)(Math.PI / 6) * far, tip = (which % 3 == 0 ? 0.99f : 0.86f) - 0.07f * (3 - reach);
                    // A ray is a long blade: broadest a little out from the ring.
                    float k = (far - ring - 0.03f) / (tip - ring), wide = k <= 0 || k >= 1 ? 0 : (which % 3 == 0 ? 0.05f : 0.034f) * (k < 0.25f ? 0.5f + 2 * k : (1 - k) / 0.75f);
                    if (along < wide) { image[x, y] = r[along < wide * 0.4f ? 0 : along < wide * 0.8f ? 1 : 2]; continue; }
                    // Between the two rings a bead for every ray; within and without, a breath of light.
                    if (far < ring && far > ring - 0.085f) Soft(image, x, y, r[along < 0.03f ? 0 : 2], along < 0.03f ? 1 : 0.55f);
                    else Soft(image, x, y, r[3], far > ring ? 0.5f * (1 - (far - ring) / 0.3f) : 0.42f * (far - 0.3f) / 0.18f);
                }
            }
            return image;
        }

        // The ring a bell's note makes: a line, scallops hung all round inside it, a second line after, and light trailing in.
        static PixelImage Note(Rgba[] r, int size, int variant, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, bar = Math.Max(1.1f, R * 0.016f);
            int count = R < 40 ? 12 : R < 100 ? 24 : 36;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - R, v = y + 0.5f - R, far = (float)Math.Sqrt(u * u + v * v), depth = R - 0.5f - far, band = R * 0.3f;
                    if (depth < 0 || depth > band || Flaked(x, y, worn)) continue;
                    double turn = Math.Atan2(v, u) / (Math.PI * 2) * count + count + 0.5 * (variant & 1);
                    float cell = (float)(Math.PI * 2) * R / count, along = Math.Abs((float)(turn - Math.Floor(turn)) - 0.5f) * cell;
                    // A scallop: half a circle hung from the outer line.
                    float hang = (float)Math.Sqrt(along * along + depth * depth), lobe = cell * 0.5f;
                    if (depth < bar * 1.6f) image[x, y] = r[depth < bar ? 0 : 1];
                    else if (Math.Abs(hang - lobe) < bar * 0.7f && depth < lobe + bar) image[x, y] = r[1];
                    else if (hang < lobe) Soft(image, x, y, Shade5(r, 0.25f + 0.5f * hang / lobe, x, y), 0.75f - 0.4f * hang / lobe);
                    else if (Math.Abs(depth - band * 0.62f) < bar * 0.6f) image[x, y] = r[1];
                    else Soft(image, x, y, Shade5(r, 0.45f + 0.5f * depth / band, x, y), 0.6f * (1 - depth / band));
                }
            }
            return image;
        }

        // ---- the spring ----

        // Water of light standing up out of the floor and falling open like a lily: three streams a side, each in its own arc.
        static PixelImage Font(Rgba[] r, int width, int variant, int worn)
        {
            const float M = 50;
            var body = new FxSculpture(width / 100f);
            float beat = variant * 0.25f;
            for (int i = 3; i >= 1; i--)
            {
                // Up near the middle, over, and down outside; fat where a beat of water goes along it.
                float reach = 14 * i + 2, high = 98 - i * 17 - 3 * (float)Math.Sin((beat + i * 0.31f) * Math.PI * 2), px = 0, py = 112, pw = 2.4f;
                for (int k = 1; k <= 14; k++)
                {
                    float f = k / 14f, x = reach * f, y = 112 - high * 4 * f * (1 - f), w = 2.1f - 0.9f * f + 0.8f * (float)Math.Sin((f * 2.5f - beat) * Math.PI * 2);
                    w = Math.Max(0.9f, w);
                    body.Pair(M, M - px, py, pw, M - x, y, w, (3 - i) * 7, 0.2f - 0.12f * f);
                    px = x;
                    py = y;
                    pw = w;
                }
            }
            body.Limb(M, 112, 5, M, 30, 2.8f, 26, 0.24f).Limb(M, 30, 2.8f, M, 8 - 4 * (variant & 1), 0.8f, 26, 0.4f);
            return body.Draw(r, width, (int)(width * PriestFontTall), 0.9f, 1, worn * 0.27f);
        }

        // ---- the chain ----

        // A ring of links, each other one seen edge on, with a line of light inside it. Variant 0 and 1 are the ring turned by a link.
        static PixelImage Links(Rgba[] r, int size, int variant, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, thick = Math.Clamp(R * 0.12f, 4.5f, 11), middle = R - thick - 1;
            int count = Math.Max(5, (int)Math.Round(Math.PI * middle / (thick * 2.6f))) * 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - R, v = y + 0.5f - R, far = (float)Math.Sqrt(u * u + v * v), off = far - middle;
                    if (Math.Abs(off) > thick || Flaked(x, y, worn, 3))
                    {
                        if (worn == 0 && off < 0 && off > -thick * 3.4f) Soft(image, x, y, r[3], 0.55f * (1 + off / (thick * 3.4f)));
                        continue;
                    }
                    double turn = Math.Atan2(v, u) / (Math.PI * 2) * count + count + variant * 0.5;
                    int which = (int)Math.Floor(turn);
                    float cell = (float)(Math.PI * 2) * middle / count, along = ((float)(turn - which) - 0.5f) * cell;
                    if ((which & 1) == 0)
                    {
                        // Face on: a long hoop.
                        float ax = Math.Max(0, Math.Abs(along) - cell * 0.32f), hoop = (float)Math.Sqrt(ax * ax + off * off), wall = Math.Abs(hoop - thick * 0.68f);
                        if (wall < thick * 0.3f) image[x, y] = r[wall < thick * 0.12f ? 0 : off + (v < 0 ? 0.5f : -0.5f) > 0 == v < 0 ? 1 : 3];
                        else if (hoop < thick * 0.5f) Soft(image, x, y, r[4], 0.6f);
                    }
                    else if (Math.Abs(off) < thick * 0.28f) image[x, y] = r[Math.Abs(off) < thick * 0.12f ? 0 : 2];
                    else if (Math.Abs(Math.Abs(along) - cell * 0.5f) < cell * 0.17f)
                    {
                        // The ends of the hoops either side reach over into this one.
                        float ax = cell * 0.5f - Math.Abs(along) + cell * 0.18f, hoop = (float)Math.Sqrt(ax * ax + off * off), wall = Math.Abs(hoop - thick * 0.68f);
                        if (wall < thick * 0.3f) image[x, y] = r[wall < thick * 0.12f ? 0 : 2];
                    }
                }
            }
            return image;
        }
    }
}

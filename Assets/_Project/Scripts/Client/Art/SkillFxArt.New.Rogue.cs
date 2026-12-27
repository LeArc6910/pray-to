using System;

namespace Game.Client
{
    // The rogue's great shapes (Docs/PlayerMotion.md 4): a hooded shadow with two eyes and a blade held backwards in each
    // fist, that blade alone as long as the screen, the pair of cuts it leaves right across, a wheel of torn slices, shadow
    // spilt over the floor with fingers to it, and smoke wound in to a middle. All of it nearly black with a burning edge:
    // never a round light, never a smooth wave, and always two of a thing, the second a little off the first.
    static partial class SkillFxArt
    {
        // Frames: the shape, + which of its kind (0 to 7), + how far worn (0 whole to 3) * 8.
        public const int RogueHood = 0, RogueKnife = 256, RogueGash = 512, RogueWheel = 768, RogueSpill = 1024, RogueCoil = 1280, RogueStare = 1536;

        // The hooded one: standing over all, blades crossed before it, both flung wide, or one held high; +4 with its eyes shut.
        public const int HoodLooms = 0, HoodCrosses = 1, HoodFlings = 2, HoodStabs = 3, HoodBlind = 4;

        public static int RogueFrame(int kind, int one, int worn = 0) => kind + (one & 7) + 8 * Math.Clamp(worn, 0, 3);

        // How tall each is at a width.
        public static int RogueHeight(int kind, int width) =>
            RoguePainted && (kind == RogueHood || kind == RogueStare) ? FigurePictures.HeightOf(kind == RogueHood ? RogueHoodFile : RogueEyesFile, width) :
            2 * (int)(width * (kind == RogueHood ? 0.78f : kind == RogueKnife ? 0.26f : kind == RogueGash ? 0.26f : kind == RogueSpill ? 0.8f : kind == RogueStare ? 0.34f : 1) / 2);

        static partial void RogueArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~255, one = frame & 7, worn = frame >> 3 & 3, height = RogueHeight(kind, size);
            image = kind == RogueHood && RoguePainted ? RoguePaintedHood(size, height, one & 3, (one & 4) != 0, worn, (frame & RogueBlown) != 0)
                : kind == RogueStare && RoguePainted ? RoguePaintedEyes(size, height, one, worn)
                : kind == RogueHood ? Hooded(r, size, height, one & 3, (one & 4) != 0, worn)
                : kind == RogueKnife ? LongKnife(r, size, height, worn)
                : kind == RogueGash ? Gash(r, size, height, one, worn)
                : kind == RogueWheel ? SliceWheel(r, size, one, worn)
                : kind == RogueSpill ? Spill(r, size, height, one, worn)
                : kind == RogueCoil ? Coil(r, size, one, worn)
                : kind == RogueStare ? Stare(r, size, height, one)
                : null;
        }

        // Darker than the ramp goes: what the hooded one is made of.
        static Rgba[] Sunk(Rgba[] r)
        {
            var sunk = new Rgba[5];
            for (int i = 0; i < 5; i++)
            {
                var c = r[Math.Min(4, i + 2)];
                float k = i == 0 ? 0.95f : i == 1 ? 0.8f : i == 2 ? 0.62f : i == 3 ? 0.45f : 0.3f;
                sunk[i] = new Rgba((byte)(c.R * k), (byte)(c.G * k), (byte)(c.B * k));
            }
            return sunk;
        }

        // ---- the hooded one ----

        // In a space 320 wide and 250 high, its middle at 160.
        static PixelImage Hooded(Rgba[] r, int w, int h, int pose, bool blind, int worn)
        {
            const float M = 160;
            var dark = Sunk(r);
            var steel = Ramp5(FxRamp.Steel);
            var body = new FxSculpture(w / 320f);
            // The cloak: a mountain of it, in long folds, its hem in rags.
            body.Plate(-60, 0.1f, M - 34, 66, M + 34, 66, M + 84, 128, M + 112, 250, M - 112, 250, M - 84, 128);
            body.Pair(M, M - 24, 96, 34, M - 74, 132, 30, -30, -0.16f);
            for (int i = 0; i < 5; i++)
            {
                // A lit fold and a deep one by turns, each widening to the hem.
                float x = 8 + 17 * i, foot = x * 1.2f;
                body.PlatePair(M, -20 + i, i % 2 == 0 ? 0.62f : 0.02f, M - x, 118 + 4 * i, M - x - 7, 118 + 5 * i, M - foot - 16, 250, M - foot - 2, 250);
            }
            // The scarf: wound twice about the neck, its ends gone out behind on one side.
            body.Limb(M - 40, 100, 15, M + 40, 100, 15, 20, -0.02f).Limb(M - 34, 112, 12, M + 30, 116, 12, 24, 0.1f);
            body.Plate(-50, 0.45f, M + 34, 92, M + 82, 74, M + 122, 84, M + 152, 66, M + 136, 92, M + 92, 96, M + 44, 112);
            body.Plate(-52, 0.25f, M + 34, 100, M + 80, 98, M + 108, 112, M + 142, 108, M + 112, 126, M + 74, 116, M + 40, 118);
            // The hood: a tall peak leaning over, deep, with nothing in it.
            body.Limb(M, 62, 44, M - 5, 40, 28, 14, -0.1f);
            body.Plate(10, 0.2f, M - 36, 46, M - 28, 24, M - 22, 2, M + 6, 16, M + 30, 40);
            body.Plate(12, 0.5f, M - 36, 46, M - 28, 24, M - 22, 2, M - 16, 26, M - 24, 44);
            body.PlatePair(M, 40, 0.42f, M - 44, 58, M - 32, 34, M - 26, 48, M - 28, 76, M - 20, 100, M - 38, 92);
            body.Of(new[] { dark[4], dark[4], dark[4], dark[4], dark[4] }).Plate(46, 0, M - 4, 28, M + 20, 42, M + 27, 64, M + 18, 90, M, 100, M - 18, 90, M - 27, 64, M - 22, 42).Of(null);

            // An arm from the shoulder to the fist, and the blade out of the bottom of the fist.
            void Arm(float side, float ex, float ey, float fx, float fy, float turn, float length, float z)
            {
                float X(float x) => M + side * x;
                body.Limb(X(76), 126, 27, X(ex), ey, 19, z, -0.04f).Limb(X(ex), ey, 19, X(fx), fy, 13, z + 8, 0);
                float cos = side * Cosine(turn), sin = -Sine(turn), nx = -sin, ny = cos;
                float Px(float along, float over) => X(fx) + cos * along + nx * over * side;
                float Py(float along, float over) => fy + sin * along + ny * over * side;
                // The fist: four fingers across the grip and a thumb along it, bound in cloth.
                body.Of(r);
                for (int i = 0; i < 4; i++) body.Limb(Px(-12 + 6.5f * i, -9), Py(-12 + 6.5f * i, -9), 5.2f, Px(-12 + 6.5f * i, 8), Py(-12 + 6.5f * i, 8), 5.6f, z + 22 + (i & 1), -0.34f + 0.04f * i);
                body.Limb(Px(-10, 11), Py(-10, 11), 5, Px(8, 12), Py(8, 12), 4.5f, z + 25, -0.2f);
                body.Of(steel);
                // Ground on one side to a curve, its back thick, its spine in shade.
                body.Plate(z + 20, 0.98f, Px(12, -8), Py(12, -8), Px(length * 0.55f, -11), Py(length * 0.55f, -11), Px(length, 4), Py(length, 4), Px(12, 1), Py(12, 1));
                body.Plate(z + 19, 0.42f, Px(12, 0), Py(12, 0), Px(length, 4), Py(length, 4), Px(length * 0.7f, 8), Py(length * 0.7f, 8), Px(12, 8), Py(12, 8));
                body.Plate(z + 22, 0.55f, Px(8, -14), Py(8, -14), Px(14, -14), Py(14, -14), Px(14, 14), Py(14, 14), Px(8, 14), Py(8, 14));
                body.Plate(z + 10, 0.3f, Px(-26, -4), Py(-26, -4), Px(-10, -4), Py(-10, -4), Px(-10, 4), Py(-10, 4), Px(-26, 4), Py(-26, 4)).Of(null);
            }
            if (pose == HoodCrosses)
            {
                Arm(1, 104, 176, 34, 168, 132, 128, 60);
                Arm(-1, 104, 180, 34, 176, 132, 128, 70);
            }
            else if (pose == HoodFlings)
            {
                Arm(1, 104, 150, 92, 194, -14, 66, 60);
                Arm(-1, 108, 128, 98, 86, 44, 74, 60);
            }
            else if (pose == HoodStabs)
            {
                Arm(1, 108, 104, 88, 56, -76, 132, 70);
                Arm(-1, 100, 172, 52, 190, 158, 96, 60);
            }
            var image = body.Draw(dark, w, h, 0.66f, 1, worn * 0.25f, 1, r);

            // Its eyes: two slits aslant, white at the heart, and the light they throw into the hood.
            float s = w / 320f;
            for (int k = -1; k <= 1; k += 2) Slant(image, r, (M + k * 13) * s, 66 * s, 11 * s, blind ? 0.8f * s : 4.6f * s, k, worn);
            return image;
        }

        static float Cosine(float degrees) => (float)Math.Cos(degrees * Math.PI / 180);
        static float Sine(float degrees) => (float)Math.Sin(degrees * Math.PI / 180);

        // One eye: a slit higher at its outer end (side -1 the left one), half as long as reach either way.
        static void Slant(PixelImage image, Rgba[] r, float cx, float cy, float reach, float high, int side, int worn)
        {
            if (worn > 2) return;
            float halo = reach * 1.7f;
            for (int y = (int)(cy - halo); y <= cy + halo; y++)
                for (int x = (int)(cx - halo); x <= cx + halo; x++)
                {
                    if (x < 0 || y < 0 || x >= image.Width || y >= image.Height) continue;
                    float u = (x + 0.5f - cx) / reach * side, v = (y + 0.5f - cy) + u * reach * 0.42f, wide = u < -1 || u > 1 ? 0 : (float)Math.Sqrt(1 - u * u) * (0.55f + 0.45f * u) * high + 0.4f;
                    float off = Math.Abs(v);
                    if (Math.Abs(u) < 1 && off < Math.Max(0.6f, wide)) image[x, y] = r[off < wide * 0.62f ? 0 : 1];
                    else
                    {
                        float glow = 0.75f - (float)Math.Sqrt(u * u * 0.5f + v * v / (reach * reach) * 1.6f);
                        if (glow > 0 && Thin(x, y, glow)) image[x, y] = r[glow > 0.45f ? 2 : 3];
                    }
                }
        }

        // Only the eyes, for a dark with nobody in it: size across both. One of 0 open, 1 half shut, 2 the last line of them.
        static PixelImage Stare(Rgba[] r, int w, int h, int one)
        {
            var image = new PixelImage(w, h);
            for (int k = -1; k <= 1; k += 2) Slant(image, r, w * (0.5f + 0.25f * k), h * 0.5f, w * 0.18f, one == 0 ? w * 0.075f : one == 1 ? w * 0.03f : 0.3f, k, 0);
            return image;
        }

        // ---- the blade ----

        // A dagger along +x, its point there: a leaf of steel with a dark spine, a hooked guard, a bound grip with a ring.
        static PixelImage LongKnife(Rgba[] r, int w, int h, int worn)
        {
            var image = new PixelImage(w, h);
            var steel = Ramp5(FxRamp.Steel);
            float mid = h / 2f, guard = w * 0.27f, half = h * 0.27f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y + 0.5f - mid, off = Math.Abs(v), u = (x + 0.5f - guard) / (w - 2 - guard);
                    Rgba? c = null;
                    if (u >= 0 && u < 1)
                    {
                        // The edge below bellies out, the back above runs straight and drops to the point.
                        float under = half * (float)Math.Pow(1 - u, 0.6) * (0.78f + 0.5f * u), over = half * 0.72f * Math.Min(1, (1 - u) * 2.4f);
                        bool low = v > 0;
                        float all = low ? under : over;
                        if (off < all)
                        {
                            float k = off / all;
                            c = all - off < 1.3f ? r[low ? 0 : 1] : low ? Shade5(steel, 0.02f + 0.3f * (1 - k), x, y) : k < 0.25f ? r[4] : Shade5(steel, 0.5f + 0.4f * k, x, y);
                            if (low && k > 0.35f && k < 0.42f && u > 0.04f && u < 0.7f) c = r[2];
                        }
                    }
                    else if (x + 0.5f < guard)
                    {
                        float back = (guard - x - 0.5f) / guard, bar = guard * 0.13f, reach = h * 0.46f;
                        // The guard hooks forward at its ends.
                        float bend = (off / reach) * (off / reach) * guard * 0.12f;
                        if (off < reach && Math.Abs(back * guard - bar * 0.7f + bend) < bar) c = r[off > reach - 1.6f ? 1 : off < reach * 0.3f ? 2 : 3];
                        else if (back < 0.8f && off < h * 0.085f) c = ((int)((x + v * 0.7f) / Math.Max(2f, w / 60f)) & 1) == 0 ? r[3] : r[4];
                        else
                        {
                            float rx = x + 0.5f - guard * 0.13f, ring = (float)Math.Sqrt(rx * rx + v * v), wide = h * 0.13f;
                            if (ring < wide && ring > wide * 0.45f) c = r[ring > wide - 1.3f ? 1 : 2];
                        }
                    }
                    if (c == null || Worn(x, y, worn, 251)) continue;
                    image[x, y] = c.Value;
                }
            return image;
        }

        // Worn away in level slices, as everything of theirs comes apart.
        static bool Worn(int x, int y, int worn, int salt) =>
            worn > 0 && PixelNoise.Value(x / 9, y / 2, salt) * 0.7f + PixelNoise.Value(x / 2, y, salt + 1) * 0.3f < worn * 0.26f;

        // ---- the cut ----

        // The pair of cuts along +x, size their length: one broad and full of light, one thin beside it and further along, and
        // the shadow they pull out of the air behind them in level rags. Four of them; worn 1 has lost its white, 2 and 3 go.
        static PixelImage Gash(Rgba[] r, int w, int h, int variant, int worn)
        {
            var image = new PixelImage(w, h);
            float mid = h * 0.5f, broad = Math.Max(2.2f, h * (worn == 0 ? 0.135f : 0.085f));
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, full = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.66)), 1.15), bow = (u - 0.5f) * (u - 0.5f) * h * 0.34f;
                float u2 = (u - 0.16f) / 0.8f, second = u2 <= 0 || u2 >= 1 ? 0 : (float)Math.Pow(Math.Sin(Math.PI * u2), 0.8) * broad * 0.42f;
                float one = mid - bow, two = mid + h * 0.2f - bow * 0.6f;
                for (int y = 0; y < h; y++)
                {
                    float v = y + 0.5f - one, half = full * broad, v2 = Math.Abs(y + 0.5f - two);
                    Rgba c;
                    float level = 1;
                    if (Math.Abs(v) < half)
                    {
                        float k = Math.Abs(v) / Math.Max(1, half);
                        c = r[worn == 0 ? (k < 0.62f ? 0 : 1) : worn == 1 ? (k < 0.4f ? 1 : 2) : k < 0.5f ? 2 : 3];
                    }
                    else if (v2 < second) c = r[worn == 0 ? (v2 < second * 0.5f ? 0 : 1) : worn == 1 ? 1 : 3];
                    else
                    {
                        // The rags: each row torn off at a length of its own, more above than below.
                        float away = v < 0 ? -v / (one * 0.98f) : v / (h - one);
                        int row = y / Math.Max(2, h / 24);
                        float shift = PixelNoise.Value(row, variant, 253) * w * 0.3f, tear = PixelNoise.Value((int)((x + shift) / (w * 0.13f)), row, 254 + variant);
                        if (tear < 0.24f + 0.62f * away || away >= full * 1.05f) continue;
                        c = r[away < 0.3f ? 3 : 4];
                        if (y % Math.Max(2, h / 24) == 0 && away < 0.62f) c = r[2];
                        level = 1.15f - 0.75f * away - 0.12f * worn;
                    }
                    if (Worn(x, y, worn, 255)) continue;
                    Soft(image, x, y, c, level);
                }
            }
            return image;
        }

        // ---- on the floor ----

        // The wave they send out: a wheel of slices thrown off at a slant, each with its shadow a step behind it.
        static PixelImage SliceWheel(Rgba[] r, int d, int variant, int worn)
        {
            var image = new PixelImage(d, d);
            float R = d / 2f - 1;
            int count = Math.Clamp(12 + d / 24, 14, 26);
            for (int y = 0; y < d; y++)
                for (int x = 0; x < d; x++)
                {
                    float u = x + 0.5f - d / 2f, v = y + 0.5f - d / 2f, far = (float)Math.Sqrt(u * u + v * v) / R;
                    if (far > 1 || far < 0.46f) continue;
                    float angle = (float)(Math.Atan2(v, u) / (Math.PI * 2)) + 1, twist = angle * count + (1 - far) * count * 0.34f;
                    int slice = (int)twist % count;
                    float at = twist - (int)twist, long1 = 0.62f + 0.36f * (1 - Noise(slice, variant, 257)), near = 1 - 0.5f * long1;
                    if (far < near) continue;
                    // Broad at the rim, a point at the inner end.
                    float k = (far - near) / (1 - near), wide = 0.42f * (float)Math.Sqrt(k) * (1 - 0.1f * worn);
                    Rgba c;
                    float level;
                    if (at < wide)
                    {
                        float across = at / wide;
                        c = r[far > 0.985f || across < (worn == 0 ? 0.55f : 0.3f) && k > 0.25f ? (worn < 2 ? 0 : 1) : across < 0.75f ? 1 : 2];
                        level = 0.35f + 0.75f * k;
                    }
                    else if (at < wide * 1.9f)
                    {
                        c = r[3];
                        level = 0.7f * k;
                    }
                    else continue;
                    if (Worn(x, y, worn, 258)) continue;
                    Soft(image, x, y, c, level);
                }
            return image;
        }

        // Shadow spilt from a point: a black pool whose edge runs out in long fingers and burns; its heart is deepest.
        static PixelImage Spill(Rgba[] r, int w, int h, int variant, int worn)
        {
            var image = new PixelImage(w, h);
            var dark = Sunk(r);
            int fingers = 11 + w / 40;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2 - 1, v = (y + 0.5f) / h * 2 - 1, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    float angle = (float)(Math.Atan2(v, u) / (Math.PI * 2)) + 1, along = angle * fingers + 0.5f * (float)Math.Sin(far * 7 + variant * 1.7f);
                    int one = (int)along % fingers;
                    float side = Math.Abs(along - (int)along - 0.5f) * 2, reach = 0.55f + 0.44f * Noise(one, variant, 261);
                    float edge = 0.5f + (reach - 0.5f) * (float)Math.Pow(1 - side, 0.55);
                    float inside = edge - far;
                    if (inside < 0 || Worn(x, y, worn, 262)) continue;
                    float rim = 2.2f / (w / 2f);
                    if (inside < rim) image[x, y] = r[inside < rim * 0.5f ? 1 : 2];
                    else if (inside < rim * 4) Soft(image, x, y, r[3], 1);
                    else Soft(image, x, y, Shade5(dark, 0.35f + 1.2f * Math.Min(0.6f, inside) + 0.2f * (Noise(x / 5, y / 2, 263) - 0.5f), x, y), 1);
                }
            return image;
        }

        // ---- the smoke ----

        // Smoke wound in to a middle in three arms, seen from above, size its diameter: turn it to make it go. Each arm is a
        // bank of lumps lit along its outer side, with the dark between the arms.
        static PixelImage Coil(Rgba[] r, int d, int variant, int worn)
        {
            var image = new PixelImage(d, d);
            const int Arms = 3, Each = 64;
            var lump = new (float X, float Y, float R, float Lit)[Arms * Each];
            for (int arm = 0; arm < Arms; arm++)
                for (int i = 0; i < Each; i++)
                {
                    // Big ones down the middle of the arm, small ones thrown about its two sides.
                    int own = arm + variant * 3;
                    bool big = i % 3 == 0;
                    float k = (i + 1f) / Each, side = (Noise(i, own, 264) - 0.5f) * (big ? 0.05f : 0.2f) * (0.35f + k);
                    float turn = arm * 120 - k * 250 + 10 * (Noise(i, own, 265) - 0.5f), far = d / 2f * (0.08f + 0.78f * k + side);
                    float size = d * (big ? 0.022f + 0.058f * k : 0.012f + 0.034f * k) * (0.7f + 0.6f * Noise(i, own, 266));
                    size = Math.Min(size, d / 2f - far);
                    lump[arm * Each + i] = (d / 2f + Cosine(turn) * far, d / 2f + Sine(turn) * far, Math.Max(1.5f, size), side * 2.2f - 0.06f + 0.1f * (Noise(i, own, 269) - 0.5f));
                }
            var best = new float[d * d];
            var light = new float[d * d];
            var inner = new float[d * d];
            foreach (var one in lump)
                for (int y = Math.Max(0, (int)(one.Y - one.R)); y < Math.Min(d, one.Y + one.R + 1); y++)
                    for (int x = Math.Max(0, (int)(one.X - one.R)); x < Math.Min(d, one.X + one.R + 1); x++)
                    {
                        float u = (x + 0.5f - one.X) / one.R, v = (y + 0.5f - one.Y) / one.R, far = u * u + v * v;
                        if (far >= 1) continue;
                        float up = (float)Math.Sqrt(1 - far), ox = (one.X - d / 2f) / (d / 2f), oy = (one.Y - d / 2f) / (d / 2f);
                        int at = y * d + x;
                        inner[at] = Math.Max(inner[at], up);
                        if (up * one.R + 1 <= best[at]) continue;
                        best[at] = up * one.R + 1;
                        // Lit from its own rim side and from what is ahead of it, so it still reads when it turns.
                        light[at] = 0.32f + one.Lit + 0.5f * (u * ox + v * oy) + 0.12f * up;
                    }
            for (int y = 0; y < d; y++)
                for (int x = 0; x < d; x++)
                {
                    int at = y * d + x;
                    if (best[at] <= 0)
                    {
                        // Between the arms the air itself is thick, and thickest at the middle.
                        float u = (x + 0.5f) / d * 2 - 1, v = (y + 0.5f) / d * 2 - 1, far = (float)Math.Sqrt(u * u + v * v);
                        if (far < 0.9f && worn < 2) Soft(image, x, y, r[4], 0.8f - far * 0.75f - 0.25f * worn + 0.25f * (Noise(x / 6, y / 6, 270) - 0.5f));
                        continue;
                    }
                    if (worn > 0 && PixelNoise.Value(x / 4, y / 4, 267) * 0.7f + PixelNoise.Value(x, y, 268) * 0.3f < worn * 0.22f + 0.22f * (1 - inner[at])) continue;
                    Soft(image, x, y, Shade5(r, 0.88f - light[at] * 0.8f, x, y), Math.Min(1, inner[at] * 1.9f + 0.15f) * (0.98f - 0.1f * worn));
                }
            return image;
        }
    }
}

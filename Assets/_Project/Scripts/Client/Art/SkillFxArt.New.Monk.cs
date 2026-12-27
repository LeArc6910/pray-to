using System;

namespace Game.Client
{
    // The monk's great shapes (Docs/PlayerMotion.md 4): a temple guardian of six arms, a fist and an open hand each as big
    // as a wall, the monk's own shape in six stances, a mountain, the great wheel of the two halves, and air itself: pressed
    // into circles, driven before a blow, wound round a kick, and thrown from two palms.
    static partial class SkillFxArt
    {
        // Frames. A guardian: its pose (0 hands joined, 1 its left fists driven out, 2 its right, 3 all of them), +4 burning,
        // +8 per step worn (0 to 3).
        public const int MonkGod = 0, MonkFist = 64, MonkPalm = 128, MonkWheel = 192, MonkRound = 256, MonkWhirl = 320, MonkPress = 384, MonkBeam = 448, MonkStance = 512, MonkPeak = 576;

        // The other shapes: how far spent (0 blazing to 3), and which of four.
        public static int MonkFrame(int kind, int spent, int variant = 0) => kind + Math.Clamp(spent, 0, 3) + 4 * (variant & 3);

        // A stance: which of six, how far spent, and whether it faces left.
        public static int MonkStanceFrame(int stance, int spent, bool left) => MonkStance + Math.Clamp(spent, 0, 3) + 4 * (stance % 6) + (left ? 32 : 0);

        static partial void MonkArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            if (MonkFigureArt(ref image, size, frame)) return;
            int kind = frame & ~63, spent = frame & 3, variant = frame >> 2 & 3;
            image = kind == MonkGod ? Guardian(r, size, frame & 3, (frame & 4) != 0, frame >> 3 & 3)
                : kind == MonkFist ? GreatFist(r, size, spent, variant)
                : kind == MonkPalm ? GreatPalm(r, size, spent)
                : kind == MonkWheel ? GreatWheel(r, size, spent)
                : kind == MonkRound ? PressedRound(r, size, spent)
                : kind == MonkWhirl ? WhirlOfAir(r, size, spent)
                : kind == MonkPress ? PressedFront(r, size, spent)
                : kind == MonkStance ? Stance(r, size, frame >> 2 & 7, spent, (frame & 32) != 0)
                : kind == MonkPeak ? Peak(r, size, spent)
                : KiBeam(r, size, spent, variant);
        }

        // A fist held towards the eye, about its middle: four knuckles, the fingers folded under them, the thumb across.
        static void Knuckles(FxSculpture body, float x, float y, float R, float z, bool left)
        {
            float side = left ? 1 : -1;
            body.Ball(x, y - R * 0.1f, R, z - R * 0.6f, -0.05f);
            for (int i = 0; i < 4; i++)
            {
                float fx = x + (i - 1.5f) * R * 0.5f, drop = (i == 0 || i == 3 ? 0.1f : 0) * R;
                body.Limb(fx, y - R * 0.42f + drop, R * 0.3f, fx, y + R * 0.22f, R * 0.27f, z, 0.1f);
            }
            body.Limb(x - side * R * 0.62f, y + R * 0.52f, R * 0.27f, x + side * R * 0.25f, y + R * 0.62f, R * 0.24f, z + R * 0.12f, 0.02f);
        }

        // The guardian from the waist up, size its width (its height is 0.74 of it): a topknot, a brow like a ledge, a ring of
        // fire behind it, three arms to a side.
        static PixelImage Guardian(Rgba[] r, int width, int pose, bool burning, int worn)
        {
            const float M = 112;
            var body = new FxSculpture(width / 224f).At(0, 4);
            Rgba[] wind = Ramp5(FxRamp.Wind), gold = Ramp5(FxRamp.Gold);
            // The ring of fire: a hoop with tongues leaning round it.
            body.Of(gold);
            float px = 0, py = 0;
            for (int i = 0; i <= 28; i++)
            {
                double a = Math.PI * 2 * i / 28;
                float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a), x = M + cos * 45, y = 61 + sin * 45;
                if (i > 0) body.Limb(px, py, 2.6f, x, y, 2.6f, -44, 0.2f);
                if (i % 2 == 0)
                {
                    float lean = 0.24f, far = 56 + 3 * Noise(i, 3, 261);
                    body.Limb(x, y, 3.4f, M + (float)Math.Cos(a - lean) * far, 61 + (float)Math.Sin(a - lean) * far, 0.7f, -46, 0.1f);
                }
                px = x;
                py = y;
            }
            // The sash, let fly from the shoulders to both sides and up at its ends.
            body.Of(wind);
            for (int side = 0; side < 2; side++)
            {
                float lx = 0, ly = 0;
                for (int i = 0; i <= 14; i++)
                {
                    float k = i / 14f, x = 84 - 72 * k, y = 104 + 26 * (float)Math.Sin(k * Math.PI * 1.25) - 8 * k;
                    if (side == 1) x = 2 * M - x;
                    if (i > 0) body.Limb(lx, ly, 4.2f - 1.2f * k, x, y, 4.2f - 1.6f * k, -34, i % 3 == 0 ? 0.12f : -0.1f);
                    lx = x;
                    ly = y;
                }
            }
            body.Of(null);
            // The trunk: a bull's neck, slabs of chest, ribs, a hard belly.
            body.Limb(M, 64, 14, M, 84, 17, -6, -0.12f);
            body.Pair(M, 100, 72, 9, 74, 82, 12, -3);
            body.Pair(M, 97, 98, 19, 86, 94, 18, 6);
            body.Pair(M, 83, 114, 13, 91, 142, 14, -4, -0.12f);
            for (int i = 0; i < 4; i++) body.Pair(M, 104, 119 + i * 11, 7.4f, 105, 121 + i * 11, 7, 6 - i, -0.03f);
            // A string of great beads over the chest.
            body.Of(gold);
            for (int i = 0; i < 11; i++)
            {
                float k = (i - 5) / 5f;
                body.Ball(M + k * 24, 109 - 27 * k * k, i == 5 ? 5.4f : 3.9f, 30, 0.12f);
            }
            body.Of(null);
            for (int side = 0; side < 2; side++)
            {
                bool out_ = (pose & (side == 0 ? 1 : 2)) != 0, left = side == 0;
                float F(float x) => left ? x : 2 * M - x;
                body.Ball(F(68), 87, 17, 7, 0.06f);
                if (out_)
                {
                    // Driven at the eye: arms cut short, and the fists all the larger.
                    body.Limb(F(62), 80, 11.5f, F(46), 58, 12, 10);
                    Knuckles(body, F(43), 45, 19, 40, left);
                    body.Limb(F(58), 92, 11.5f, F(36), 98, 13, 12);
                    Knuckles(body, F(26), 100, 22, 50, left);
                    body.Limb(F(68), 104, 11, F(64), 122, 12, 14);
                    Knuckles(body, F(64), 134, 20, 56, left);
                    // Bands of gold at the wrists show behind them.
                    body.Of(gold).Limb(F(33), 43, 4, F(55), 60, 4, 18, 0.2f).Limb(F(44), 84, 4, F(42), 112, 4, 24, 0.2f).Of(null);
                    continue;
                }
                // Up: bent at the elbow, the fist over the head's height.
                body.Limb(F(62), 80, 11.5f, F(41), 62, 10, 2).Limb(F(41), 62, 10.5f, F(47), 36, 7.4f, 6);
                Knuckles(body, F(48), 24, 11, 14, left);
                body.Of(gold).Limb(F(40), 38, 3, F(54), 39, 3, 12, 0.2f).Of(null);
                // Out: the elbow low, the forearm lifted.
                body.Limb(F(58), 90, 11, F(35), 104, 10, 0).Limb(F(35), 104, 10.5f, F(17), 84, 7.4f, 5);
                Knuckles(body, F(14), 73, 10.5f, 12, left);
                body.Of(gold).Limb(F(12), 91, 3, F(25), 82, 3, 12, 0.2f).Of(null);
                // The third: hands joined before the breast.
                body.Limb(F(70), 102, 10.5f, F(68), 130, 10, 14).Limb(F(68), 130, 10, F(98), 122, 7, 22);
                body.Of(gold).Limb(F(92), 118, 3, F(93), 131, 3, 30, 0.2f).Of(null);
                body.Limb(F(105), 126, 7, F(109), 100, 3.4f, 38, 0.16f);
            }
            // The head: a broad skull with its hair bound up, ears hung with rings, brows like a ledge, a jaw thrust out.
            body.Of(wind).Ball(M, 23, 8, 6, 0.05f).Limb(M, 32, 5, M, 36, 9, 6, -0.1f).Of(gold).Limb(M - 6, 31, 2.6f, M + 6, 31, 2.6f, 16, 0.3f).Of(null);
            body.Limb(M, 49, 16.5f, M, 56, 15.5f, 12).Limb(M, 68, 11, M, 70, 10, 17, -0.05f);
            body.Pair(M, 95, 54, 4, 95, 61, 3.4f, 14, 0.05f);
            body.Pair(M, 105, 49, 4.8f, 97, 43.5f, 4.2f, 27, 0.24f).Pair(M, 102, 61, 5.2f, 100, 63, 4.6f, 24, 0.05f).Limb(M, 52, 3.4f, M, 59, 4.6f, 30, 0.18f);
            body.Of(gold).Plate(62, 1, M, 38, M + 3.4f, 42.5f, M, 47, M - 3.4f, 42.5f).Of(null);
            body.PlatePair(M, 60, -0.1f, 97.5f, 50.5f, 108.5f, 55, 107, 58.5f, 99, 56);
            body.Plate(60, -0.1f, 100, 67, 124, 67, 121, 76, 112, 78, 103, 76);
            body.PlatePair(M, 62, 1, 102.5f, 67, 111, 67, 110.5f, 70, 103.5f, 70);
            body.PlatePair(M, 62, 0.95f, 104.5f, 76, 108, 77, 106.5f, 71.5f);
            body.PlatePair(M, 63, 1, 99.5f, 52.4f, 107.4f, 55.4f, 106, 57.4f, 100, 55);
            if (burning) body.Plate(61, 0.9f, 105, 70.5f, 119, 70.5f, 117, 74.5f, 107, 74.5f);
            return body.Draw(r, width, width * 74 / 100, 0.72f, 1, worn * 0.27f, 0.95f, gold);
        }

        // A fist square to the eye, size its width (nine tenths as high): what stops at a wall, or is one. The variant's low
        // bit turns the thumb to the other side.
        static PixelImage GreatFist(Rgba[] r, int size, int spent, int variant)
        {
            const float M = 50;
            var fist = new FxSculpture(size / 100f);
            bool left = (variant & 1) == 0;
            float F(float x) => left ? x : 2 * M - x;
            // The back of the hand, falling away behind the knuckles.
            fist.Limb(30, 28, 19, 70, 28, 19, -14, -0.12f).Limb(26, 46, 20, 74, 46, 20, -16, -0.2f);
            // Fingers: the first joint broad at the knuckle and coming down, the second turned back under it.
            float[] top = { 27, 19, 17.5f, 24 }, across = { 17, 39.5f, 62, 82.5f }, wide = { 11.4f, 12.4f, 12.2f, 10.8f };
            for (int i = 0; i < 4; i++)
            {
                float x = F(across[i]), y = top[i];
                fist.Limb(x, y + 2, wide[i], x, y + 26, wide[i] - 0.8f, 0, 0.08f);
                fist.Ball(x, y + 3, wide[i] * 0.8f, 2.2f, 0.26f);
                fist.Limb(x, 57, wide[i] - 0.6f, x, 64, wide[i] - 1.6f, -3, -0.06f);
            }
            // The thumb laid across them, its nail to the light.
            fist.Limb(F(15), 60, 12.5f, F(34), 73, 11.6f, 5, 0.02f).Limb(F(34), 73, 11.4f, F(57), 71, 9.4f, 8, 0.06f);
            fist.Limb(F(55), 68.5f, 4.6f, F(60), 68.5f, 4, 16, 0.3f);
            // The heel of the hand under it.
            fist.Limb(F(40), 74, 12, F(76), 72, 12, -10, -0.2f);
            return fist.Draw(r, size, size * 9 / 10, 1, 1, spent * 0.27f, 1);
        }

        // An open hand square to the eye, size its height (0.86 as wide), a wheel printed in its middle.
        static PixelImage GreatPalm(Rgba[] r, int size, int spent)
        {
            var hand = new FxSculpture(size / 116f);
            hand.Limb(38, 74, 22, 62, 74, 22, 0).Limb(40, 92, 18, 58, 94, 17, -2, -0.06f);
            float[] foot = { 23, 41, 58, 74 }, tip = { 15, 38, 61, 83 }, high = { 26, 13, 14, 27 };
            for (int i = 0; i < 4; i++)
            {
                float mx = (foot[i] + tip[i]) / 2, my = (60 + high[i]) / 2f;
                hand.Limb(foot[i], 60, 9.6f, mx, my, 9, 2, 0.02f).Limb(mx, my, 9.2f, tip[i], high[i], 7.6f, 3, 0.08f);
            }
            hand.Limb(66, 90, 13, 82, 72, 9.4f, 6, 0.04f).Limb(82, 72, 9.6f, 89, 56, 7.4f, 7, 0.1f);
            // The lines of the hand, and the wheel.
            hand.Plate(40, 0.05f, 26, 62, 50, 57, 70, 59, 70, 61.5f, 50, 60, 26, 65).Plate(40, 0.05f, 60, 70, 63, 71, 56, 90, 50, 103, 47.5f, 102, 53, 88);
            Rgba[] glow = Ramp5(FxRamp.Holy);
            hand.Of(glow);
            float px = 0, py = 0;
            for (int i = 0; i <= 16; i++)
            {
                double a = Math.PI * 2 * i / 16;
                float x = 45 + (float)Math.Cos(a) * 11.5f, y = 79 + (float)Math.Sin(a) * 11.5f;
                if (i > 0) hand.Limb(px, py, 1.5f, x, y, 1.5f, 44, 0.3f);
                if (i % 2 == 0) hand.Limb(45, 79, 1.1f, x, y, 1.1f, 43, 0.25f);
                px = x;
                py = y;
            }
            hand.Ball(45, 79, 3.4f, 46, 0.35f);
            return hand.Draw(r, size * 86 / 100, size, 1, 1, spent * 0.27f, 1);
        }

        // The great wheel on the floor, size its diameter: sand and wind round one middle, an eye of the other in each, and the
        // eight signs of three bars about them.
        static PixelImage GreatWheel(Rgba[] r, int size, int spent)
        {
            var image = new PixelImage(size, size);
            Rgba[] wind = Ramp5(FxRamp.Wind);
            float R = size / 2f, line = 1.6f / R;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1 || spent > 0 && PixelNoise.Value(x / 4, y / 4, 262) * 0.7f + PixelNoise.Value(x, y, 263) * 0.3f < 0.25f * spent) continue;
                    if (far > 0.66f)
                    {
                        if (Math.Abs(far - 0.985f) < line || Math.Abs(far - 0.68f) < line * 0.8f) { image[x, y] = r[far > 0.9f ? 1 : 2]; continue; }
                        // The signs: three bars, whole or broken, square across the way out.
                        double turn = Math.Atan2(v, u) / (Math.PI / 4);
                        int sign = (int)Math.Round(turn);
                        double off = (turn - sign) * Math.PI / 4;
                        float along = far * (float)Math.Cos(off), across = far * (float)Math.Sin(off);
                        int bar = (int)((along - 0.725f) / 0.075f);
                        bool on = along > 0.725f && bar < 3 && along - 0.725f - bar * 0.075f < 0.05f && Math.Abs(across) < 0.17f;
                        if (on && ((sign & 7) >> bar & 1) == 1 && Math.Abs(across) < 0.03f) on = false;
                        if (on) image[x, y] = r[bar == 0 ? 0 : 1];
                        else Soft(image, x, y, r[4], 0.42f);
                        continue;
                    }
                    float s = far / 0.66f, a = u / 0.66f, b = v / 0.66f;
                    float upper = (float)Math.Sqrt(a * a + (b + 0.5f) * (b + 0.5f)), lower = (float)Math.Sqrt(a * a + (b - 0.5f) * (b - 0.5f));
                    bool one = upper < 0.5f || a > 0 && lower >= 0.5f, eye = Math.Min(upper, lower) < 0.15f;
                    if (eye) one = !one;
                    float seam = Math.Min(Math.Abs(upper - 0.5f), Math.Abs(lower - 0.5f)) ;
                    bool edge = seam < line * 1.3f && (a < 0 == upper < 0.5f || Math.Abs(a) < 0.05f) && !eye;
                    var own = one ? r : wind;
                    // Each half pales towards its head, where it meets the other.
                    float shade = Math.Clamp(0.86f - 0.62f * (one ? 1 - upper : 1 - lower) + 0.18f * s, 0, 1);
                    if (eye) image[x, y] = own[0];
                    else if (edge) image[x, y] = own[0];
                    else Soft(image, x, y, Shade5(own, shade, x, y), 0.8f);
                }
            }
            return image;
        }

        // Air pressed out from a middle, size its diameter: five circles, one inside another, each with the light on its inner
        // lip and the air bent dark behind it.
        static PixelImage PressedRound(Rgba[] r, int size, int spent)
        {
            var image = new PixelImage(size, size);
            Rgba[] wind = Ramp5(FxRamp.Wind);
            float R = size / 2f;
            float[] at = { 0.97f, 0.83f, 0.68f, 0.54f, 0.41f };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    for (int k = 0; k < 5; k++)
                    {
                        float thick = (0.085f - 0.012f * k) * (1 - 0.2f * spent), deep = (at[k] - far) / thick;
                        if (deep < 0 || deep >= 1) continue;
                        if (spent > 0 && PixelNoise.Value((int)(Math.Atan2(v, u) * 9), k * 7 + (int)(deep * 2), 264) < 0.24f * spent) break;
                        var own = k % 2 == 0 ? r : wind;
                        if (deep * thick * R < 1.6f) image[x, y] = own[Math.Min(3, k / 2 + spent)];
                        else Soft(image, x, y, own[Math.Min(4, 1 + k / 2 + (int)(deep * 2.4f))], (1 - deep) * (0.85f - 0.13f * k) * (1 - 0.2f * spent));
                        break;
                    }
                }
            }
            return image;
        }

        // Air wound round a kick, size its diameter: three arms of it, streaked along, thin at the middle and torn at the rim.
        static PixelImage WhirlOfAir(Rgba[] r, int size, int spent)
        {
            var image = new PixelImage(size, size);
            Rgba[] wind = Ramp5(FxRamp.Wind);
            float R = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1 || far < 0.16f) continue;
                    double turn = Math.Atan2(v, u) / (Math.PI * 2) * 3 + far * 1.5 + 6;
                    int arm = (int)Math.Floor(turn) % 3;
                    float back = (float)(turn - Math.Floor(turn)), streak = PixelNoise.Value((int)((far + back * 0.02f) * R / 2.2f), arm, 265);
                    // How far behind the arm's edge the air still shows: longest at two thirds of the way out.
                    float tail = (0.35f + 0.5f * streak) * (1 - 0.22f * spent) * Math.Min(1, (1 - far) * 7) * Math.Min(1, (far - 0.1f) * 3);
                    if (back > tail) continue;
                    float k = back / Math.Max(0.01f, tail);
                    var own = arm == 1 ? wind : r;
                    if (k < 0.1f) image[x, y] = own[Math.Min(3, spent)];
                    else Soft(image, x, y, own[Math.Min(4, 1 + spent / 2 + (int)(k * 2.6f))], (1 - k) * 0.95f * (1 - 0.18f * spent));
                }
            }
            return image;
        }

        // Air driven before a blow going to the right, size its height (0.6 as wide): four bows of it one behind another, the
        // first the heaviest, each drawn out to points.
        static PixelImage PressedFront(Rgba[] r, int size, int spent)
        {
            int width = size * 6 / 10;
            var image = new PixelImage(width, size);
            Rgba[] wind = Ramp5(FxRamp.Wind);
            float H = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / H, v = (y + 0.5f - H) / H;
                    for (int k = 0; k < 4; k++)
                    {
                        float tall = 0.98f - 0.17f * k, w = v / tall;
                        if (Math.Abs(w) >= 1) continue;
                        float front = 1.17f - 0.3f * k - 0.62f * w * w * tall, thick = (0.28f - 0.04f * k) * (float)Math.Pow(1 - Math.Abs(w), 0.6) * (1 - 0.15f * spent), deep = (front - u) / Math.Max(0.01f, thick);
                        if (deep < 0 || deep >= 1) continue;
                        if (spent > 0 && PixelNoise.Value(x / 7, y / 2, 266 + k) < 0.24f * spent) break;
                        var own = k % 2 == 0 ? r : wind;
                        if ((front - u) * H < 2.2f) image[x, y] = own[Math.Min(3, spent + k / 2)];
                        else Soft(image, x, y, own[Math.Min(4, 1 + k / 2 + (int)(deep * 2.6f))], (1 - deep) * 0.95f * (1 - 0.18f * spent));
                        break;
                    }
                }
            }
            return image;
        }

        // What two palms throw, going to the right, size its length (0.36 as high): a pale core, and both halves of the ki wound
        // about it. The variant is how far round they have come.
        static PixelImage KiBeam(Rgba[] r, int size, int spent, int variant)
        {
            int height = size * 36 / 100;
            var image = new PixelImage(size, height);
            Rgba[] wind = Ramp5(FxRamp.Wind);
            float H = height / 2f;
            for (int x = 0; x < size; x++)
            {
                float k = (x + 0.5f) / size, open = (float)Math.Min(1, 0.35 + 1.5 * k) * (float)Math.Sqrt(Math.Min(1, (1 - k) * 9)) * (1 - 0.2f * spent);
                for (int y = 0; y < height; y++)
                {
                    float v = (y + 0.5f - H) / H, core = Math.Abs(v) / Math.Max(0.02f, 0.3f * open);
                    if (spent > 0 && PixelNoise.Value(x / 6, y / 2, 271) < 0.24f * spent) continue;
                    bool done = false;
                    for (int i = 0; i < 2 && !done; i++)
                    {
                        double phase = k * Math.PI * 5 - variant * Math.PI / 2 + i * Math.PI;
                        float at = (float)Math.Sin(phase) * 0.72f * open, thick = 0.2f * open, off = Math.Abs(v - at) / Math.Max(0.02f, thick);
                        // Half of each turn goes behind the core.
                        if (off >= 1 || Math.Cos(phase) < 0 && core < 1) continue;
                        var own = i == 0 ? r : wind;
                        image[x, y] = own[Math.Min(4, (off < 0.35f ? 0 : off < 0.7f ? 1 : 3) + spent)];
                        done = true;
                    }
                    if (done) continue;
                    if (core < 1) image[x, y] = r[Math.Min(4, (core < 0.6f ? 0 : 1) + spent)];
                    else if (Math.Abs(v) < 0.95f * open) Soft(image, x, y, r[core < 2 ? 2 : 3], 0.62f * (1 - Math.Abs(v) / open) * (1 - 0.2f * spent) + 0.08f);
                }
            }
            return image;
        }

        // Where the joints are in each stance, a hundred units high and 110 wide, facing right: head, neck, hip; elbow and hand
        // of the near arm, then the far; knee and foot of the near leg, then the far.
        static readonly float[][] Joints =
        {
            // A lunge and a straight fist.
            new float[] { 58, 21, 54, 32, 44, 58, 73, 36, 94, 35, 35, 44, 46, 52, 66, 66, 68, 91, 30, 74, 12, 91 },
            // A kick over the head's height.
            new float[] { 34, 23, 38, 34, 46, 57, 54, 45, 57, 31, 24, 43, 16, 52, 69, 44, 95, 23, 44, 74, 42, 92 },
            // Low as a rider, one palm out and one back.
            new float[] { 50, 27, 50, 38, 48, 62, 70, 43, 92, 41, 30, 47, 12, 50, 71, 67, 74, 91, 26, 69, 22, 91 },
            // In the air, both fists.
            new float[] { 60, 25, 54, 35, 38, 51, 73, 38, 94, 30, 70, 48, 92, 48, 55, 61, 41, 73, 22, 62, 8, 74 },
            // A leg along the floor.
            new float[] { 36, 38, 38, 49, 38, 69, 24, 62, 17, 84, 54, 56, 60, 42, 67, 81, 97, 90, 23, 76, 36, 91 },
            // A crane: one knee up, both hands over the head.
            new float[] { 50, 20, 50, 31, 50, 56, 70, 26, 82, 11, 30, 26, 18, 11, 67, 52, 59, 67, 50, 74, 50, 92 },
        };

        // The monk's own shape in one stance, all light, size its height (1.1 as wide): loose trousers, a sash and the ends of
        // the headband blown back.
        static PixelImage Stance(Rgba[] r, int size, int which, int spent, bool left)
        {
            var body = new FxSculpture(size / 100f);
            float[] j = Joints[Math.Clamp(which, 0, 5)];
            Rgba[] pale = Ramp5(FxRamp.Holy);
            float X(int i) => left ? 110 - j[2 * i] : j[2 * i];
            float Y(int i) => j[2 * i + 1];
            float back = left ? 1 : -1;
            void Bone(int a, int b, float ra, float rb, float z, float light) => body.Limb(X(a), Y(a), ra, X(b), Y(b), rb, z, light);
            // The far limbs, darker.
            Bone(1, 5, 5.2f, 4.4f, -10, -0.22f);
            Bone(5, 6, 4.4f, 3.4f, -9, -0.18f);
            body.Ball(X(6), Y(6), 4.6f, -8, -0.1f);
            Bone(2, 9, 7.4f, 7, -10, -0.22f);
            Bone(9, 10, 7, 3.6f, -9, -0.22f);
            body.Limb(X(10), Y(10), 3.6f, X(10) - back * 4, Y(10) + 1.5f, 2.8f, -8, -0.1f);
            // The trunk, the sash about it and its ends.
            Bone(1, 2, 8.6f, 7.4f, 0, 0);
            body.Of(pale).Limb(X(2) - 6, Y(2) - 3, 2.4f, X(2) + 6, Y(2) - 3, 2.4f, 8, 0.1f);
            body.Limb(X(2) + back * 6, Y(2) - 2, 2.4f, X(2) + back * 17, Y(2) + 4, 1.8f, -4, 0).Limb(X(2) + back * 17, Y(2) + 4, 1.8f, X(2) + back * 26, Y(2) - 1, 0.6f, -4, 0.1f);
            body.Of(null);
            // The near leg and arm.
            Bone(2, 7, 8, 7.4f, 5, 0.04f);
            Bone(7, 8, 7.4f, 3.8f, 5, 0.04f);
            body.Limb(X(8), Y(8), 3.8f, X(8) - back * 4, Y(8) + 1.5f, 3, 6, 0.15f);
            Bone(1, 3, 6, 4.8f, 7, 0.08f);
            Bone(3, 4, 4.8f, 3.6f, 9, 0.12f);
            body.Ball(X(4), Y(4), 5.2f, 12, 0.22f);
            // The head and its band.
            body.Ball(X(0), Y(0), 7.6f, 6, 0.08f);
            body.Of(pale).Limb(X(0) - 6.4f, Y(0) - 2, 1.7f, X(0) + 6.4f, Y(0) - 2, 1.7f, 14, 0.2f);
            body.Limb(X(0) + back * 7, Y(0) - 2, 1.8f, X(0) + back * 17, Y(0) - 5, 1.4f, 4, 0.1f).Limb(X(0) + back * 17, Y(0) - 5, 1.4f, X(0) + back * 25, Y(0) - 1, 0.5f, 4, 0.1f);
            return body.Of(null).Draw(r, size * 110 / 100, size, 1, 1, spent * 0.25f, 0.92f, pale);
        }

        // A mountain, size its width (0.62 as high): five peaks of bare rock, lit from the left, going to nothing at the foot.
        static PixelImage Peak(Rgba[] r, int size, int spent)
        {
            var rock = new FxSculpture(size / 200f);
            float[] at = { 34, 166, 66, 136, 100 }, high = { 66, 60, 38, 34, 8 }, wide = { 32, 32, 38, 40, 46 };
            for (int i = 0; i < 5; i++)
            {
                float x = at[i], y = high[i], w = wide[i], z = i * 6;
                // Two faces to a peak, and spurs of rock down each.
                rock.Plate(z, 0.62f, x, y, x - w * 0.34f, y + 34, x - w * 0.6f, y + 46, x - w, 124, x - w * 0.1f, 124, x + w * 0.08f, y + 44);
                rock.Plate(z, 0.2f, x, y, x + w * 0.08f, y + 44, x - w * 0.1f, 124, x + w, 124, x + w * 0.62f, y + 48, x + w * 0.4f, y + 30);
                rock.Plate(z + 2, 0.95f, x, y, x - w * 0.3f, y + 30, x - w * 0.16f, y + 27, x - w * 0.1f, y + 36, x + w * 0.02f, y + 24);
                rock.Plate(z + 2, 0.42f, x - w * 0.4f, y + 50, x - w * 0.72f, 124, x - w * 0.36f, 124, x - w * 0.3f, y + 62);
                rock.Plate(z + 2, 0.36f, x + w * 0.24f, y + 36, x + w * 0.2f, 124, x + w * 0.46f, 124, x + w * 0.42f, y + 56);
            }
            return rock.Draw(r, size, size * 62 / 100, 0.6f, 1, spent * 0.27f, 0.95f);
        }
    }
}

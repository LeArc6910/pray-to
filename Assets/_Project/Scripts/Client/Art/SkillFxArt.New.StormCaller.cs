using System;

namespace Game.Client
{
    // The storm caller's great shapes (Docs/PlayerMotion.md 4): the thunder god and its drums, a bolt with a body and
    // branches as tall as the sky, the tree a bolt burns into the floor, and a ring made of nothing but bolts.
    static partial class SkillFxArt
    {
        // Frames. A god: its pose (0 both sticks up, 1 the left one down, 2 the right, 3 both), +4 burning, +8 per step worn (0 to 3).
        public const int StormGod = 0, StormDrum = 64, StormTrunk = 128, StormTree = 192, StormRing = 256;

        // The other shapes: which of four, and how far spent (0 blazing to 3).
        public static int StormFrame(int kind, int variant, int spent) => kind + (variant & 3) + 4 * Math.Clamp(spent, 0, 3);

        static partial void StormCallerArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~63, variant = frame & 3, spent = frame >> 2 & 3;
            image = kind == StormGod && StormPainted ? StormPaintedGod(r, size, variant, (frame & StormHalf) != 0, (frame & 4) != 0, frame >> 3 & 3)
                : kind == StormGod ? ThunderGod(r, size, variant, (frame & 4) != 0, frame >> 3 & 3)
                : kind == StormDrum ? ThunderDrum(r, size, variant, spent)
                : kind == StormTrunk ? Trunk(r, size, variant, spent)
                : kind == StormTree ? Tree(r, size, variant, spent)
                : BoltRing(r, size, variant, spent);
        }

        // The god from the waist up, size its width (its height is 0.68 of it): a mane standing like fire, two horns, a sash on the wind.
        static PixelImage ThunderGod(Rgba[] r, int width, int pose, bool burning, int worn)
        {
            const float M = 112;
            var body = new FxSculpture(width / 224f);
            // The sash, blown up in a bow behind the shoulders.
            float px = 0, py = 0;
            for (int i = 0; i <= 18; i++)
            {
                double a = Math.PI * (1.12 - 1.24 * i / 18);
                float x = M + (float)Math.Cos(a) * (64 + 5 * (float)Math.Sin(i * 1.3)), y = 76 - (float)Math.Sin(a) * 66;
                if (i > 0) body.Limb(px, py, 3.4f, x, y, 3.4f, -30, i % 3 == 0 ? 0.1f : -0.12f);
                px = x;
                py = y;
            }
            // The mane: tongues standing up and out from the skull.
            for (int i = 0; i < 13; i++)
            {
                float a = (i - 6) * 15.5f, sin = (float)Math.Sin(a * Math.PI / 180), cos = (float)Math.Cos(a * Math.PI / 180), length = 34 + 13 * Noise(i, 1, 251) - Math.Abs(i - 6) * 1.6f;
                float bx = M + sin * 13, by = 48 - cos * 9, tx = M + sin * length * 1.08f + (i - 6) * 0.8f, ty = 48 - cos * length * 0.98f;
                body.Limb(bx, by, 7.5f, (bx + tx) / 2 + sin * 2, (by + ty) / 2, 5.2f, -12, 0.12f).Limb((bx + tx) / 2 + sin * 2, (by + ty) / 2, 5.2f, tx, Math.Max(3, ty), 0.8f, -12, 0.2f);
            }
            // Horns.
            body.Pair(M, 100, 37, 4.6f, 92, 26, 3.6f, 14, 0.3f).Pair(M, 92, 26, 3.6f, 93, 12, 0.9f, 14, 0.45f);
            // The trunk: neck, the slabs of the chest, ribs and belly, cut deep.
            body.Limb(M, 62, 13, M, 80, 15, -6, -0.1f);
            body.Pair(M, 100, 68, 8, 76, 78, 11, -3);
            body.Pair(M, 98, 92, 18, 88, 88, 17, 6);
            body.Pair(M, 84, 108, 12, 92, 134, 13, -4, -0.12f);
            for (int i = 0; i < 3; i++) body.Pair(M, 104, 113 + i * 12, 7.5f, 105, 115 + i * 12, 7, 6 - i, -0.02f);
            // The arms. Up: the fist over the head's height, the stick across; down: the fist driven out and low, the stick at the skin of a drum.
            for (int side = 0; side < 2; side++)
            {
                bool down = (pose & (side == 0 ? 1 : 2)) != 0;
                float F(float x) => side == 0 ? x : 2 * M - x;
                body.Ball(F(69), 84, 17, 7, 0.06f);
                if (down)
                {
                    body.Limb(F(63), 90, 12.5f, F(41), 101, 10.5f, 10).Limb(F(41), 101, 10.5f, F(26), 121, 7.5f, 16);
                    body.Limb(F(28), 116, 9.5f, F(27), 118, 9, 15, 0.15f).Ball(F(24), 126, 8.5f, 22, 0.1f);
                    body.Limb(F(34), 119, 2.6f, F(6), 134, 3, 19, 0.3f).Ball(F(5), 135, 5.4f, 24, 0.5f);
                }
                else
                {
                    body.Limb(F(62), 78, 12.5f, F(41), 64, 10.5f, 4).Limb(F(41), 64, 10.5f, F(35), 38, 7.5f, 10);
                    body.Limb(F(36), 42, 9.5f, F(36), 41, 9, 9, 0.15f).Ball(F(34), 29, 8.5f, 16, 0.1f);
                    body.Limb(F(24), 34, 2.6f, F(54), 20, 3, 13, 0.3f).Ball(F(56), 19, 5.4f, 18, 0.5f);
                }
            }
            // The head: a broad skull, the brow a ridge, cheeks, a jaw thrust out; pits for the eyes and the open mouth.
            body.Limb(M, 46, 16, M, 53, 15, 12).Limb(M, 64, 10.5f, M, 66, 9.5f, 17, -0.06f);
            body.Pair(M, 105, 45, 4.6f, 97, 40, 4, 27, 0.22f).Pair(M, 102, 57, 5, 100, 59, 4.4f, 24, 0.04f).Limb(M, 49, 3.4f, M, 55, 4.2f, 30, 0.16f);
            body.PlatePair(M, 60, -0.1f, 98, 47, 108, 51, 107, 54, 99, 52);
            body.Plate(60, -0.1f, 101, 62, 123, 62, 120, 71, 112, 73, 104, 71);
            body.PlatePair(M, 62, 1, 103, 62, 107, 62, 105, 68);
            body.PlatePair(M, 62, 0.95f, 105, 72, 108, 72.5f, 106.5f, 67);
            // The eyes, and when it burns the breath in its mouth.
            body.PlatePair(M, 63, 1, 100, 48.5f, 107, 51.5f, 106, 53.2f, 100.5f, 51);
            if (burning) body.Plate(61, 0.9f, 106, 65, 118, 65, 116, 70, 108, 70);
            return body.Draw(r, width, width * 68 / 100, 0.66f, 1, worn * 0.27f);
        }

        // A drum as big as a cart wheel: a skin in a studded hoop, the three commas on it. Spent 0 is struck, 1 hanging dark, 2 and 3 breaking.
        static PixelImage ThunderDrum(Rgba[] r, int size, int turn, int spent)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1 || spent > 1 && Noise(x / 3, y / 3, 252) < 0.3f * (spent - 1)) continue;
                    double angle = Math.Atan2(v, u);
                    if (far > 0.76f)
                    {
                        bool stud = Math.Abs(far - 0.88f) < 0.09f && Math.Abs(Frac8(angle) - 0.5f) < 0.16f;
                        image[x, y] = r[far > 0.95f || far < 0.8f ? 4 : stud ? 0 : v + u * 0.5f < -0.25f ? 1 : v + u < 0.5f ? 2 : 3];
                        continue;
                    }
                    // Three commas chasing each other round the middle.
                    bool mark = false;
                    for (int i = 0; i < 3 && !mark; i++)
                    {
                        double a = i * Math.PI * 2 / 3 + turn * Math.PI / 6;
                        float hx = (float)Math.Cos(a) * 0.32f, hy = (float)Math.Sin(a) * 0.32f;
                        if ((u - hx) * (u - hx) + (v - hy) * (v - hy) < 0.036f) mark = true;
                        double along = angle - a;
                        while (along < 0) along += Math.PI * 2;
                        if (along < 1.75 && Math.Abs(far - 0.42f - 0.09f * along) < 0.1f - 0.055f * along) mark = true;
                    }
                    float dim = far * 0.7f;
                    image[x, y] = spent == 0 ? r[mark ? 3 : dim < 0.4f ? 0 : 1] : mark ? r[1] : A(r[4], 235);
                }
            }
            return image;
        }

        static float Frac8(double angle)
        {
            double k = angle / (Math.PI * 2) * 12 + 12;
            return (float)(k - Math.Floor(k));
        }

        // How strongly a bolt burns at each pixel: 1 in its heart, falling to nothing at three times its width.
        sealed class Heat
        {
            public readonly int Width, Height;
            public readonly float[] At;

            public Heat(int width, int height)
            {
                Width = width;
                Height = height;
                At = new float[width * height];
            }

            void Line(float x0, float y0, float x1, float y1, float w0, float w1)
            {
                float reach = Math.Max(w0, w1) * 3 + 1, dx = x1 - x0, dy = y1 - y0, length = Math.Max(0.01f, dx * dx + dy * dy);
                int left = Math.Max(0, (int)(Math.Min(x0, x1) - reach)), right = Math.Min(Width - 1, (int)(Math.Max(x0, x1) + reach));
                int top = Math.Max(0, (int)(Math.Min(y0, y1) - reach)), bottom = Math.Min(Height - 1, (int)(Math.Max(y0, y1) + reach));
                for (int y = top; y <= bottom; y++)
                {
                    for (int x = left; x <= right; x++)
                    {
                        float k = Math.Clamp(((x + 0.5f - x0) * dx + (y + 0.5f - y0) * dy) / length, 0, 1);
                        float u = x + 0.5f - x0 - dx * k, v = y + 0.5f - y0 - dy * k, w = w0 + (w1 - w0) * k, far = (float)Math.Sqrt(u * u + v * v) / w;
                        if (far < 3) At[y * Width + x] = Math.Max(At[y * Width + x], 1 - far / 3);
                    }
                }
            }

            // A broken line, each length knocked aside, with branches off its knees that break in their turn.
            public void Bolt(float x0, float y0, float x1, float y1, float w0, float w1, int seed, int branches, float jag = 0.16f)
            {
                float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy);
                int steps = Math.Max(2, (int)(length / 13));
                float px = x0, py = y0, pw = w0, nx = -dy / length, ny = dx / length;
                for (int i = 1; i <= steps; i++)
                {
                    float k = i / (float)steps, off = i == steps ? 0 : (Noise(seed, i, 253) - 0.5f) * 2 * Math.Min(length * jag, 15), w = w0 + (w1 - w0) * k;
                    float x = x0 + dx * k + nx * off, y = y0 + dy * k + ny * off;
                    Line(px, py, x, y, pw, w);
                    if (branches > 0 && i < steps && Noise(seed, i, 254) < 0.42f)
                    {
                        float side = off > 0 ? 1 : -1, reach = length * (0.16f + 0.2f * Noise(seed, i, 255)), lean = 0.45f + 0.5f * Noise(seed, i, 256);
                        Bolt(x, y, x + (dx / length * (1 - lean * 0.4f) + nx * side * lean) * reach, y + (dy / length * (1 - lean * 0.4f) + ny * side * lean) * reach, w * 0.5f, 0.5f, seed * 3 + i, branches - 1);
                    }
                    px = x;
                    py = y;
                    pw = w;
                }
            }

            // Blazing: a white heart, the element, its turned colour, a glow. Spent: only the cooler colours, coming to bits.
            public PixelImage Draw(Rgba[] r, int spent)
            {
                var image = new PixelImage(Width, Height);
                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        float hot = At[y * Width + x];
                        if (hot <= 0) continue;
                        if (spent > 1 && PixelNoise.Value(x / 3, y / 3, 257) < 0.3f * (spent - 1)) continue;
                        if (hot > 0.84f) image[x, y] = r[spent == 0 ? 0 : spent == 1 ? 1 : 3];
                        else if (hot > 0.67f) image[x, y] = r[spent == 0 ? 1 : spent == 1 ? 2 : 4];
                        else if (spent == 0) Soft(image, x, y, r[hot > 0.56f ? 2 : 3], (hot - 0.02f) * 1.05f);
                        else if (spent == 1) Soft(image, x, y, r[3], hot * 0.6f);
                    }
                }
                return image;
            }
        }

        // A bolt from the sky, size its height (six tenths as wide), its foot at the middle of the lower edge.
        static PixelImage Trunk(Rgba[] r, int tall, int variant, int spent)
        {
            var heat = new Heat(tall * 6 / 10, tall);
            float thick = Math.Max(1.6f, tall * (spent == 0 ? 0.021f : 0.013f)), middle = heat.Width / 2f;
            heat.Bolt(middle + (variant - 1.5f) * tall * 0.07f, 0, middle, tall - 3, thick, thick * 0.8f, 31 + variant * 7, 2, 0.1f);
            return heat.Draw(r, spent);
        }

        // What a bolt burns into the floor, size its diameter: a tree without a trunk, its limbs parting and parting again.
        static PixelImage Tree(Rgba[] r, int size, int variant, int spent)
        {
            var heat = new Heat(size, size);
            int limbs = 6 + size / 90;
            float middle = size / 2f, thick = Math.Max(1.1f, size * (spent == 0 ? 0.011f : 0.008f));
            for (int i = 0; i < limbs; i++)
            {
                double a = (i + 0.6 * Noise(i, variant, 258)) / limbs * Math.PI * 2;
                float reach = middle * (0.62f + 0.34f * Noise(i, variant, 259));
                heat.Bolt(middle, middle, middle + (float)Math.Cos(a) * reach, middle + (float)Math.Sin(a) * reach, thick, 0.6f, 57 + i * 13 + variant * 101, 3);
            }
            return heat.Draw(r, spent);
        }

        // A ring of bolts laid end to end, size its diameter, forks leaving it outward.
        static PixelImage BoltRing(Rgba[] r, int size, int variant, int spent)
        {
            var heat = new Heat(size, size);
            int teeth = Math.Max(10, size / 13);
            float middle = size / 2f, R = middle * 0.86f, thick = Math.Max(1.2f, Math.Min(size, 200) * (0.013f - 0.0025f * spent)), px = 0, py = 0;
            for (int i = 0; i <= teeth; i++)
            {
                int k = i % teeth;
                double a = (k + 0.7 * Noise(k, variant, 260)) / teeth * Math.PI * 2;
                float far = R * ((k & 1) == 0 ? 1 : 0.88f) * (0.96f + 0.08f * Noise(k, variant, 261)), x = middle + (float)Math.Cos(a) * far, y = middle + (float)Math.Sin(a) * far;
                if (i > 0 && (spent < 1 || Noise(k, variant, 262) > 0.16f * spent)) heat.Bolt(px, py, x, y, thick, thick, 300 + k + variant * 41, 0, 0.12f);
                if (k % 4 == 1 && spent < 2) heat.Bolt(x, y, middle + (float)Math.Cos(a + 0.14) * middle * 0.98f, middle + (float)Math.Sin(a + 0.14) * middle * 0.98f, thick * 0.7f, 0.5f, 400 + k + variant * 17, 0);
                px = x;
                py = y;
            }
            return heat.Draw(r, spent);
        }
    }
}

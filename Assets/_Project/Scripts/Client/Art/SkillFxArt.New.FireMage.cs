using System;

namespace Game.Client
{
    // The fire mage's great shapes (Docs/PlayerMotion.md 4): the firebird, rearing with its wings as wide as the screen
    // and seen from above in flight, the burning stone out of the sky, and fire in the large: a ring, a tower, a
    // whirl. All are laid of one thing, a tongue that swells, bends and comes to a point.
    static partial class SkillFxArt
    {
        // Frames. The rearing bird: how its wings are held (0 high, 1 out, 2 swept down, 3 half shut), +4 per step worn (0 to 3).
        public const int FireBird = 0, FireSoar = 64, FireStone = 128, FireRing = 192, FireTower = 256, FireWhirl = 320, FireFeather = 384;

        // Any of them: which of four (or how held), and how far spent (0 blazing to 3).
        public static int FireFrame(int kind, int variant, int spent) => kind + (variant & 3) + 4 * Math.Clamp(spent, 0, 3);

        static partial void FireMageArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~63, variant = frame & 3, spent = frame >> 2 & 3;
            image = kind == FireBird ? FireStanding(r, size, variant + 4 * (frame >> 4 & 3), spent)
                : kind == FireSoar ? FireFlying(r, size, variant + 4 * (frame >> 4 & 3), spent)
                : kind == FireStone ? BurningStone(r, size, variant, spent)
                : kind == FireRing ? RingOfFire(r, size, variant, spent)
                : kind == FireTower ? TowerOfFire(r, size, variant, spent)
                : kind == FireWhirl ? WhirlOfFire(r, size, variant, spent)
                : BurningFeather(r, size, variant, spent);
        }

        // Lays tongues one over another, each hot along its spine and at its root and dark at its border, so that a hundred of
        // them still read as feathers or flames and not as one glow.
        sealed class FirePainter
        {
            readonly PixelImage _image;
            readonly Rgba[] _ramp;
            readonly float _scale;
            readonly float[] _off, _along;
            readonly int[] _mark;
            int _count;

            public FirePainter(PixelImage image, Rgba[] ramp, float scale)
            {
                _image = image;
                _ramp = ramp;
                _scale = scale;
                _off = new float[image.Width * image.Height];
                _along = new float[_off.Length];
                _mark = new int[_off.Length];
            }

            // A tongue from its root: way in degrees (90 up), bend how far it has turned by its tip, wide its half width at
            // the broadest, root and tip how hot it is there (0 to 1.2). blunt keeps its root as broad as the rest.
            public FirePainter Tongue(float x, float y, float way, float length, float wide, float bend, float root, float tip, bool blunt = false, float border = 0.34f)
            {
                _count++;
                x *= _scale;
                y *= _scale;
                length *= _scale;
                wide *= _scale;
                int w = _image.Width, h = _image.Height, steps = Math.Max(4, (int)(length / 1.2f)), x0 = w, x1 = 0, y0 = h, y1 = 0;
                for (int i = 0; i <= steps; i++)
                {
                    float k = i / (float)steps, a = (way + bend * k * k) * (float)Math.PI / 180;
                    float swell = k < 0.3f ? (blunt ? 0.85f + 0.5f * k : 0.45f + 1.83f * k) : (float)Math.Pow(1 - (k - 0.3f) / 0.7f, 0.8);
                    float radius = Math.Max(0.6f, wide * swell);
                    for (int py = Math.Max(0, (int)(y - radius)); py <= Math.Min(h - 1, (int)(y + radius)); py++)
                    {
                        for (int px = Math.Max(0, (int)(x - radius)); px <= Math.Min(w - 1, (int)(x + radius)); px++)
                        {
                            float u = px + 0.5f - x, v = py + 0.5f - y, far = (float)Math.Sqrt(u * u + v * v) / radius;
                            if (far > 1) continue;
                            int at = py * w + px;
                            if (_mark[at] == _count && _off[at] <= far) continue;
                            _mark[at] = _count;
                            _off[at] = far;
                            _along[at] = k;
                            x0 = Math.Min(x0, px);
                            x1 = Math.Max(x1, px);
                            y0 = Math.Min(y0, py);
                            y1 = Math.Max(y1, py);
                        }
                    }
                    x += (float)Math.Cos(a) * length / steps;
                    y -= (float)Math.Sin(a) * length / steps;
                }
                for (int py = y0; py <= y1; py++)
                {
                    for (int px = x0; px <= x1; px++)
                    {
                        int at = py * w + px;
                        if (_mark[at] != _count) continue;
                        float hot = root + (tip - root) * _along[at] - border * _off[at] * _off[at] - (_off[at] > 0.82f && wide > 2 ? 0.12f : 0);
                        _image[px, py] = Shade5(_ramp, 0.96f - hot, px, py);
                    }
                }
                return this;
            }

            // A round lump of the same.
            public FirePainter Lump(float x, float y, float radius, float heart, float rim) => Tongue(x, y, 0, 0.01f, radius, 0, heart, heart, false, heart - rim);
        }

        // Fire that has begun to go: holes open in it with a glowing edge and run together, till only scraps are left.
        static void Eaten(PixelImage image, int spent, int seed)
        {
            if (spent <= 0) return;
            float cell = Math.Clamp(image.Width / 26f, 3, 9), gone = 0.2f + 0.14f * spent;
            for (int y = 0; y < image.Height; y++)
            {
                float v = y / cell;
                int row = (int)v;
                for (int x = 0; x < image.Width; x++)
                {
                    if (image[x, y].A == 0) continue;
                    float u = x / cell;
                    int column = (int)u;
                    float a = u - column, b = v - row;
                    a = a * a * (3 - 2 * a);
                    b = b * b * (3 - 2 * b);
                    float top = PixelNoise.Value(column, row, 271 + seed) * (1 - a) + PixelNoise.Value(column + 1, row, 271 + seed) * a;
                    float low = PixelNoise.Value(column, row + 1, 271 + seed) * (1 - a) + PixelNoise.Value(column + 1, row + 1, 271 + seed) * a;
                    float there = (top * (1 - b) + low * b) * 0.86f + PixelNoise.Value(x, y, 290) * 0.14f - gone;
                    if (there < 0) image[x, y] = default;
                    else if (there < 0.045f) image[x, y] = Shade5(_eating, 0.3f, x, y);
                }
            }
        }

        // (Made when first asked for: what it is made of is in another file of this class, and which file's fields are set
        // first is not the same on every platform. DevTools/InitOrder looks for these.)
        static Rgba[] _eatingMade;
        static Rgba[] _eating => _eatingMade ??= Ramp5(FxRamp.Fire);

        // The firebird rearing, seen from the front, size its span (0.72 as tall): a crested head turned to one side on a long
        // neck, a burning breast, wings of three rows of feathers and a tail of long plumes that curl at their ends.
        static PixelImage Firebird(Rgba[] r, int width, int pose, int spent)
        {
            var image = new PixelImage(width, width * 72 / 100);
            const float M = 112;
            var fire = new FirePainter(image, r, width / 224f);
            // The tail, the outer plumes first; each ends in a curl with a hot eye.
            for (int i = 3; i >= 0; i--)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (i == 0 && side > 0) continue;
                    float lean = i * 15, length = 58 - 5 * i;
                    fire.Tongue(M + side * (1 + i * 2.5f), 100, 270 + side * lean, length, 5.2f, side * (i == 0 ? 25 : 74), 0.8f, 0.2f, true);
                    fire.Tongue(M + side * (1 + i * 2.5f), 100, 270 + side * lean, length * 0.72f, 2f, side * (i == 0 ? 12 : 38), 1.1f, 0.75f, true, 0.2f);
                }
            // The wings. The arm goes shoulder, elbow, wrist, by how they are held.
            (float X, float Y) elbow = pose == 0 ? (27, 60) : pose == 1 ? (31, 64) : pose == 2 ? (32, 72) : (20, 62), wrist = pose == 0 ? (50, 43) : pose == 1 ? (57, 52) : pose == 2 ? (58, 70) : (32, 46);
            float fanFrom = pose == 0 ? 66 : pose == 1 ? 34 : pose == 2 ? -2 : 74, fanTo = pose == 0 ? -34 : pose == 1 ? -66 : pose == 2 ? -82 : -52, reach = pose == 3 ? 0.8f : 1;
            for (int side = -1; side <= 1; side += 2)
            {
                float X(float x) => M + side * x;
                float Way(float a) => side > 0 ? a : 180 - a;
                // Three rows, the longest underneath: flight feathers, then two of coverts, each hotter than the last.
                for (int row = 0; row < 3; row++)
                {
                    int inner = 7 - row, outer = 10 - 2 * row;
                    float longest = (row == 0 ? 1 : row == 1 ? 0.62f : 0.34f) * reach, hot = 0.5f + 0.2f * row, wide = 5.2f - 0.7f * row;
                    for (int i = 0; i < inner; i++)
                    {
                        float k = i / (float)inner, x = 7 + (wrist.X - 7) * k, y = k < 0.5f ? 74 + (elbow.Y - 74) * k * 2 : elbow.Y + (wrist.Y - elbow.Y) * (k * 2 - 1);
                        fire.Tongue(X(x), y, Way(-86 + (fanTo + 86) * k), (44 + 16 * k) * longest, wide, side * -12, hot + 0.26f, hot - 0.36f, true);
                    }
                    for (int i = 0; i < outer; i++)
                    {
                        // From the lowest up, so the leading feather lies on top.
                        float k = i / (float)(outer - 1), a = fanTo + (fanFrom - fanTo) * k;
                        fire.Tongue(X(wrist.X), wrist.Y, Way(a), (47 + 11 * (float)Math.Sin(k * 2.6f)) * longest, wide, side * 16, hot + 0.3f, hot - 0.38f, true);
                    }
                }
                // The arm over their roots, thin, with small tongues standing along its upper edge.
                float upper = (float)(Math.Atan2(76 - elbow.Y, elbow.X - 6) * 180 / Math.PI), fore = (float)(Math.Atan2(elbow.Y - wrist.Y, wrist.X - elbow.X) * 180 / Math.PI);
                for (int i = 0; i < 9; i++)
                {
                    float k = i / 8f, x = k < 0.5f ? 6 + (elbow.X - 6) * k * 2 : elbow.X + (wrist.X - elbow.X) * (k * 2 - 1), y = k < 0.5f ? 76 + (elbow.Y - 76) * k * 2 : elbow.Y + (wrist.Y - elbow.Y) * (k * 2 - 1);
                    fire.Tongue(X(x), y, Way(fore + 34 - 10 * k), 13 + 5 * (i & 1), 2.8f, side * 20, 0.98f, 0.35f);
                }
                fire.Tongue(X(6), 76, Way(upper), 32, 4.6f, 0, 1f, 0.92f, true, 0.36f);
                fire.Tongue(X(elbow.X), elbow.Y, Way(fore), 36, 4f, 0, 1.04f, 0.9f, true, 0.36f);
            }
            // The body: breast feathers laid downward over a hot drop, the neck a long bow, the head small and to the side,
            // its crest streaming back.
            fire.Tongue(M, 64, 270, 50, 12.5f, 0, 1f, 0.5f, true);
            for (int row = 0; row < 5; row++)
                for (int i = -2; i <= 2; i++)
                    if (Math.Abs(i) < 3 - row / 2) fire.Tongue(M + i * 4.6f + (row & 1) * 2.1f, 66 + row * 7, 270 + i * 9, 12, 3f, 0, 1.12f - 0.05f * row, 0.5f, true, 0.44f);
            for (int i = 0; i < 6; i++) fire.Tongue(M - 1 + i * 0.6f, 30 - i * 0.3f, 196 - i * 17, 30 - 3 * Math.Abs(i - 2), 2.5f, -46 + 5 * i, 1f, 0.3f);
            for (int i = 0; i < 4; i++) fire.Tongue(M - 5 + i * 0.4f, 60 - i * 8, 214 - 8 * i, 13, 2.6f, -30, 0.9f, 0.35f);
            fire.Tongue(M + 1, 74, 112, 27, 6.6f, -14, 1.05f, 1f, true, 0.42f);
            fire.Tongue(M - 5, 52, 84, 24, 4.6f, -26, 1.08f, 1.1f, true, 0.42f);
            fire.Lump(M + 1.5f, 31, 6.4f, 1.2f, 0.72f);
            // The bill, long and hooked, and an eye.
            fire.Tongue(M + 5, 30.5f, 8, 12, 2.7f, -78, 1.15f, 0.85f, true, 0.5f);
            int eye = Math.Max(1, width / 112), ex = (int)((M + 3) * width / 224), ey = (int)(29.5f * width / 224);
            for (int y = 0; y < eye; y++)
                for (int x = 0; x <= eye; x++) image[ex + x, ey + y] = r[4];
            Eaten(image, spent, 0);
            return image;
        }

        // The firebird from above, flying along +x, size its length and its span: wings wide, half way, drawn back along the body.
        static PixelImage Soaring(Rgba[] r, int size, int beat, int spent)
        {
            var image = new PixelImage(size, size);
            const float M = 100;
            var fire = new FirePainter(image, r, size / 200f);
            float open = beat == 0 ? 1 : beat == 2 ? 0.5f : 0.8f, swept = beat == 0 ? 0 : beat == 2 ? 44 : 20;
            // The tail streaming, five plumes.
            for (int i = 2; i >= 0; i--)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (i == 0 && side > 0) continue;
                    fire.Tongue(92, M + side * i * 3, 180 + side * i * 9, 88 - 14 * i, 6, side * (beat - 1 == 0 ? -16 : 14), 0.85f, 0.15f, true);
                    fire.Tongue(92, M + side * i * 3, 180 + side * i * 9, 60 - 10 * i, 2.4f, side * (beat - 1 == 0 ? -8 : 7), 1.1f, 0.7f, true, 0.2f);
                }
            for (int side = -1; side <= 1; side += 2)
            {
                // Up on the page is y less: side is which wing.
                float Way(float a) => side < 0 ? a : -a;
                float ex = 134 - swept * 0.2f, ey = 34 * open, wx = 126 - swept * 0.75f, wy = 60 * open;
                for (int row = 0; row < 3; row++)
                {
                    int inner = 7 - row, outer = 8 - 2 * row;
                    float longest = row == 0 ? 1 : row == 1 ? 0.62f : 0.34f, hot = 0.5f + 0.2f * row, wide = 5.6f - 0.8f * row;
                    for (int i = 0; i < inner; i++)
                    {
                        float k = i / (float)inner, x = k < 0.5f ? 118 + (ex - 118) * k * 2 : ex + (wx - ex) * (k * 2 - 1), y = 8 + (wy - 8) * k;
                        fire.Tongue(x, M + side * y, Way(178 - 28 * k + swept * 0.2f), (40 + 16 * k) * longest, wide, side * 12, hot + 0.26f, hot - 0.36f, true);
                    }
                    for (int i = 0; i < outer; i++)
                    {
                        float k = i / (float)(outer - 1), a = 150 - (72 - swept) * k + swept * 0.3f;
                        fire.Tongue(wx, M + side * wy, Way(a), (46 - 8 * k) * longest * (0.7f + 0.3f * open), wide, side * -20, hot + 0.3f, hot - 0.38f, true);
                    }
                }
                float Turn(float dx, float dy) => Way((float)(Math.Atan2(dy, dx) * 180 / Math.PI));
                fire.Tongue(120, M + side * 6, Turn(ex - 120, ey - 6), 32, 6, 0, 1f, 0.95f, true, 0.3f);
                fire.Tongue(ex, M + side * ey, Turn(wx - ex, wy - ey), 34 * open + 6, 5, 0, 1.03f, 0.95f, true, 0.3f);
            }
            fire.Tongue(150, M, 180, 70, 11, 0, 1.15f, 0.7f, true);
            for (int i = -1; i <= 1; i++) fire.Tongue(158, M + i * 2, 180 + i * 24, 24, 3, i * 20, 1f, 0.45f);
            fire.Tongue(148, M, 0, 30, 7.5f, 0, 1.2f, 1.1f, true, 0.45f);
            fire.Tongue(172, M, 0, 16, 3.4f, 0, 1.1f, 0.8f, true, 0.5f);
            Eaten(image, spent, 1);
            return image;
        }

        // A stone from the sky, falling straight down, size its width (1.6 as tall): black rock split by what burns inside it,
        // white at its face, and all the fire it drags streaming up from its sides. Spent 1 to 3 is the stone burnt low.
        static PixelImage BurningStone(Rgba[] r, int width, int variant, int spent)
        {
            int tall = width * 8 / 5;
            var image = new PixelImage(width, tall);
            float s = width / 100f, cx = 50, cy = 114, R = 30;
            var fire = new FirePainter(image, r, s);
            var rock = Ramp5(FxRamp.Smoke);
            // The drag: long tongues behind, then a hot middle.
            for (int i = 0; i < 15; i++)
            {
                float side = ((i * 7) % 15 - 7) / 7f, near = 1 - Math.Abs(side), wave = (Noise(i, variant, 273) - 0.5f) * 30;
                fire.Tongue(cx + side * R * 1.06f, cy + 8 - 16 * near, 90 - side * 11, 66 + 46 * near * (0.6f + 0.6f * Noise(i, variant, 274)), 9.5f, side * 16 + wave, 0.62f + 0.16f * near, 0.06f);
            }
            for (int i = 0; i < 8; i++)
            {
                float side = (i - 3.5f) / 4.6f, wave = (Noise(i, variant, 275) - 0.5f) * 26;
                fire.Tongue(cx + side * R * 0.9f, cy - 6, 90 - side * 5, 40 + 34 * Noise(i, variant, 276), 6.5f, wave, 1.02f, 0.4f);
            }
            // The rock, lumpy, lit from its own face; cracks where two cells of a rough net meet.
            float px = cx * s, py = cy * s, radius = R * s;
            for (int y = (int)(py - radius * 1.2f); y < Math.Min(tall, py + radius * 1.2f); y++)
            {
                for (int x = Math.Max(0, (int)(px - radius * 1.2f)); x < Math.Min(width, px + radius * 1.2f); x++)
                {
                    float u = (x + 0.5f - px) / radius, v = (y + 0.5f - py) / radius, far = (float)Math.Sqrt(u * u + v * v);
                    double a = Math.Atan2(v, u);
                    float edge = 1 + 0.07f * (float)Math.Sin(a * 3 + 1.3) + 0.05f * (float)Math.Sin(a * 7 + 0.4) + 0.03f * (float)Math.Sin(a * 11);
                    if (far > edge) continue;
                    float first = 9, second = 9;
                    int cell = 0;
                    for (int i = 0; i < 17; i++)
                    {
                        double b = i * 2.4;
                        float d = (float)Math.Sqrt((i + 0.5) / 17) * 1.02f, du = u - (float)Math.Cos(b) * d, dv = v - (float)Math.Sin(b) * d, q = (float)Math.Sqrt(du * du + dv * dv);
                        if (q < first) { second = first; first = q; cell = i; }
                        else if (q < second) second = q;
                    }
                    // Hotter toward the face it falls on.
                    float face = Math.Clamp(0.5f + 0.62f * v, 0, 1.2f), split = second - first, glow = (0.05f + 0.13f * face) * (1 - 0.22f * spent);
                    if (far > edge - 0.07f && v > -0.2f) { image[x, y] = r[v > 0.45f ? 0 : 1]; continue; }
                    if (split < glow) { image[x, y] = Shade5(r, split / glow * 0.62f + 0.3f * (1 - face), x, y); continue; }
                    float up = (float)Math.Sqrt(Math.Max(0, 1 - far * far)), light = 0.18f + 0.2f * up - 0.22f * v + 0.16f * (Noise(cell, 3, 277) - 0.5f);
                    if (face > 0.86f && split < glow * 2.6f) image[x, y] = Shade5(r, 0.62f + 0.3f * (split / glow - 1), x, y);
                    else image[x, y] = Shade5(rock, 0.98f - Math.Max(0, light), x, y);
                }
            }
            // Fire wrapped back over its shoulders from the face.
            for (int i = 0; i < 18; i++)
            {
                int side = (i & 1) == 0 ? 1 : -1;
                float k = (i / 2 + 0.5f) / 9, a = (-90 + side * (6 + 92 * k)) * (float)Math.PI / 180;
                fire.Tongue(cx + (float)Math.Cos(a) * R * 1.03f, cy - (float)Math.Sin(a) * R * 1.03f, side > 0 ? 14 + 74 * k : 166 - 74 * k, 15 + 15 * Noise(i, variant, 278), 3.3f, side * (54 - 40 * k), 1.12f, 0.3f);
            }
            Eaten(image, spent, 2);
            return image;
        }

        // A ring of tongues seen from above, size its diameter, all leaning the way it turns and curling out; an inner row hotter.
        static PixelImage RingOfFire(Rgba[] r, int size, int variant, int spent)
        {
            var image = new PixelImage(size, size);
            var fire = new FirePainter(image, r, 1);
            float middle = size / 2f, thin = 1 - 0.2f * spent;
            int count = 14 + size / 12;
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < count; i++)
                {
                    float a = (i + 0.7f * Noise(i, variant + row * 5, 279)) / count * 360, big = 0.65f + 0.6f * Noise(i, variant + row * 5, 280);
                    float from = middle * (row == 0 ? 0.74f : 0.7f), length = middle * (row == 0 ? 0.4f : 0.26f) * big;
                    float x = middle + (float)Math.Cos(a * Math.PI / 180) * from, y = middle - (float)Math.Sin(a * Math.PI / 180) * from;
                    fire.Tongue(x, y, a + 82, length, Math.Clamp(middle * (row == 0 ? 0.075f : 0.045f), 1.4f, 9) * thin, -58, (row == 0 ? 0.9f : 1.2f) - 0.14f * spent, row == 0 ? 0.14f : 0.6f);
                }
            Eaten(image, spent, 3);
            return image;
        }

        // Fire standing as tall as asked, size its height (half as wide), its foot at the middle of the lower edge: tongues
        // winding up it from both sides, white inside, its head thrown open.
        static PixelImage TowerOfFire(Rgba[] r, int tall, int variant, int spent)
        {
            var image = new PixelImage(tall / 2, tall);
            var fire = new FirePainter(image, r, tall / 100f);
            float thin = 1 - 0.16f * spent;
            // Its head and shoulders first, lowest last.
            for (int i = 0; i < 15; i++)
            {
                int side = (i + variant & 1) == 0 ? 1 : -1;
                float k = i / 14f, y = 52 + 44 * k, big = Noise(i, variant, 281), wave = 4 * (float)Math.Sin(i * 1.1f + variant * 1.57f);
                fire.Tongue(25 + side * (1 + 5 * k) + wave * (1 - k), y, 90 - side * (4 + 18 * big), 50 - 16 * k + 10 * Noise(i, variant, 282), (4.6f + 2.2f * k) * thin, side * (16 + 40 * Noise(i, variant, 283)) * (i % 3 == 0 ? -1 : 1), 0.8f + 0.14f * k - 0.12f * spent, 0.04f, false, 0.2f);
            }
            for (int i = 0; i < 8; i++)
            {
                float k = i / 7f, y = 58 + 40 * k, wave = 4f * (float)Math.Sin(i * 1.9f + variant * 1.57f);
                fire.Tongue(25 + wave * (1.1f - k), y, 90 + wave * 3, 46 - 14 * k, (2.6f + 1.6f * k) * thin, -wave * 9, 1.2f - 0.16f * spent, 0.38f, false, 0.22f);
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 2; i++) fire.Tongue(25 + side * (3 + 3 * i), 97, 90 - side * (30 + 24 * i), 24 - 5 * i + 6 * Noise(variant, side + 3 + i * 7, 284), 4 * thin, side * -46, 0.95f - 0.1f * spent, 0.2f, false, 0.24f);
            Eaten(image, spent, 4);
            return image;
        }

        // Fire turning on the floor, seen from above, size its diameter: arms that wind out from a hot heart, tongue on tongue.
        static PixelImage WhirlOfFire(Rgba[] r, int size, int variant, int spent)
        {
            var image = new PixelImage(size, size);
            var fire = new FirePainter(image, r, size / 200f);
            for (int step = 9; step >= 0; step--)
                for (int arm = 0; arm < 4; arm++)
                {
                    float k = (step + 0.5f) / 10, a = arm * 90 + variant * 22 + 190 * (float)Math.Pow(k, 0.75), far = 80 * k, big = 0.7f + 0.6f * Noise(arm * 9 + step, variant, 285);
                    float x = 100 + (float)Math.Cos(a * Math.PI / 180) * far, y = 100 - (float)Math.Sin(a * Math.PI / 180) * far;
                    // Out of the arm's side, and along it.
                    fire.Tongue(x, y, a + 4, 40 * big * (1.05f - 0.5f * k), 7.4f, 88, 0.7f - 0.16f * k, 0.02f, false, 0.22f);
                    fire.Tongue(x, y, a + 34, 48 * big * (1.1f - 0.4f * k), 6.4f, 76, 1f - 0.22f * k, 0.18f, false, 0.24f);
                    fire.Tongue(x, y, a + 62, 50 * (1.15f - 0.4f * k), 7f - 3.4f * k, 50, 1.24f - 0.36f * k - 0.12f * spent, 0.62f - 0.34f * k, false, 0.26f);
                }
            Eaten(image, spent, 5);
            return image;
        }

        // One feather alight, along +x, size its length (0.4 as tall), four ways of lying on the air.
        static PixelImage BurningFeather(Rgba[] r, int size, int variant, int spent)
        {
            int tall = Math.Max(5, size * 4 / 10);
            var image = new PixelImage(size, tall);
            var fire = new FirePainter(image, r, size / 40f);
            float bend = (variant - 1.5f) * 22;
            fire.Tongue(3, 8 + bend * 0.06f, 0, 36, 4.6f - 0.9f * (variant & 1), bend, 0.8f, 0.3f);
            fire.Tongue(1, 8 + bend * 0.06f, 0, 30, 1.2f, bend * 0.8f, 1.2f, 0.9f, true, 0.1f);
            Eaten(image, spent, 6);
            return image;
        }
    }
}

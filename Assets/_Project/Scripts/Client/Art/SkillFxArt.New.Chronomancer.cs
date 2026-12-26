using System;

namespace Game.Client
{
    // The chronomancer's great shapes (Docs/PlayerMotion.md 4): a clock's works as tall as the screen. Brass wheels with teeth, a
    // face with its hours in Roman figures, pierced hands, a clock tower, an hourglass taller than a man, a pendulum; and
    // time itself: the slice a hand has just swept, sand wound into a spring, a ring of minute marks. All cut hard, like metal.
    static partial class SkillFxArt
    {
        // What a frame draws, in its upper bits.
        public const int ClockWheel = 0, ClockFace = 1, ClockHand = 2, ClockTower = 3, ClockGlass = 4, ClockPendulum = 5, ClockSpring = 6, ClockSlice = 7, ClockMarks = 8, ClockEye = 9;

        // Step: a wheel's or spring's turn (0 to 7), a hand's kind. Fill: how much sand has run, how wide a slice, how far an eye is
        // open (0 to 7). Worn: 0 whole to 3 in pieces.
        public static int ClockFrame(int kind, int step = 0, int fill = 0, int worn = 0) => kind * 256 + (step & 7) + 8 * Math.Clamp(fill, 0, 7) + 64 * Math.Clamp(worn, 0, 3);

        // A great hand's box: its hub stands this share of its length from the blunt end.
        public const float ClockHub = 0.18f;

        static partial void ChronomancerArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int step = frame & 7, fill = frame >> 3 & 7, worn = frame >> 6 & 3;
            switch (frame >> 8)
            {
                case ClockWheel: image = ClockWheelArt(r, size, step, worn); break;
                case ClockFace: image = ClockFaceArt(r, size, worn); break;
                case ClockHand: image = ClockHandArt(r, size, step); break;
                case ClockTower: image = ClockTowerArt(r, size, step, worn); break;
                case ClockGlass: image = ClockGlassArt(r, size, fill, worn); break;
                case ClockPendulum: image = ClockPendulumArt(r, size); break;
                case ClockSpring: image = ClockSpringArt(r, size, step, (fill & 1) != 0, worn); break;
                case ClockSlice: image = ClockSliceArt(r, size, fill, (step & 1) != 0); break;
                case ClockMarks: image = ClockMarksArt(r, size, worn); break;
                default: image = ClockEyeArt(r, size, fill, step); break;
            }
        }

        // Cut metal: what is there and how pale it is, then its edges caught by a light from the upper left.
        sealed class ClockMetal
        {
            public readonly int Width, Height;
            readonly float[] _light;

            public ClockMetal(int width, int height)
            {
                Width = width;
                Height = height;
                _light = new float[width * height];
                for (int i = 0; i < _light.Length; i++) _light[i] = -1;
            }

            public void Set(int x, int y, float light)
            {
                if (x >= 0 && y >= 0 && x < Width && y < Height) _light[y * Width + x] = light;
            }

            // A straight bar, its two ends of different widths; light below nought cuts it out again.
            public void Bar(float x0, float y0, float x1, float y1, float half0, float half1, float light)
            {
                float dx = x1 - x0, dy = y1 - y0, length = Math.Max(0.01f, (float)Math.Sqrt(dx * dx + dy * dy)), reach = Math.Max(half0, half1) + 1;
                for (int y = (int)(Math.Min(y0, y1) - reach); y <= Math.Max(y0, y1) + reach; y++)
                {
                    for (int x = (int)(Math.Min(x0, x1) - reach); x <= Math.Max(x0, x1) + reach; x++)
                    {
                        float along = ((x + 0.5f - x0) * dx + (y + 0.5f - y0) * dy) / length, across = Math.Abs((x + 0.5f - x0) * dy - (y + 0.5f - y0) * dx) / length;
                        if (along < 0 || along > length || across > half0 + (half1 - half0) * along / length) continue;
                        Set(x, y, light);
                    }
                }
            }

            // A round, or with a hole a ring.
            public void Round(float cx, float cy, float R, float hole, float light)
            {
                for (int y = (int)(cy - R); y <= cy + R; y++)
                {
                    for (int x = (int)(cx - R); x <= cx + R; x++)
                    {
                        float u = x + 0.5f - cx, v = y + 0.5f - cy, far = u * u + v * v;
                        if (far <= R * R && far >= hole * hole) Set(x, y, light);
                    }
                }
            }

            // Straight-sided.
            public void Slab(float light, params float[] xy)
            {
                float top = float.MaxValue, bottom = float.MinValue;
                for (int i = 1; i < xy.Length; i += 2) { top = Math.Min(top, xy[i]); bottom = Math.Max(bottom, xy[i]); }
                for (int y = (int)top; y <= bottom; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        bool inside = false;
                        float px = x + 0.5f, py = y + 0.5f;
                        for (int i = 0, j = xy.Length - 2; i < xy.Length; j = i, i += 2)
                            if (xy[i + 1] > py != xy[j + 1] > py && px < (xy[j] - xy[i]) * (py - xy[i + 1]) / (xy[j + 1] - xy[i + 1]) + xy[i]) inside = !inside;
                        if (inside) Set(x, y, light);
                    }
                }
            }

            float At(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height ? -1 : _light[y * Width + x];

            public void Draw(PixelImage image, Rgba[] r, float worn = 0, float fade = 1)
            {
                for (int y = 0; y < Height; y++)
                {
                    float left = y < Height * fade ? 1 : 1 - (y - Height * fade) / (Height * (1 - fade));
                    for (int x = 0; x < Width; x++)
                    {
                        float light = At(x, y);
                        if (light < 0) continue;
                        if (worn > 0 && PixelNoise.Value(x / 4, y / 4, 261) * 0.8f + PixelNoise.Value(x, y, 262) * 0.2f < worn) continue;
                        float up = At(x, y - 1), side = At(x - 1, y), down = At(x, y + 1), right = At(x + 1, y);
                        bool lit = up < light - 0.12f || side < light - 0.12f, dark = down < light - 0.12f || right < light - 0.12f;
                        Rgba colour = lit && !dark ? r[light > 0.45f ? 0 : 1] : dark && !lit ? r[4] : lit ? r[1] : Shade5(r, 0.95f - light * 0.75f, x, y);
                        Soft(image, x, y, colour, left * 0.96f);
                    }
                }
            }
        }

        // A toothed wheel, size its diameter. Eight steps of a sixteenth of a quarter turn bring its spokes and teeth round to where they were.
        static PixelImage ClockWheelArt(Rgba[] r, int size, int step, int worn)
        {
            var metal = new ClockMetal(size, size);
            float R = size / 2f;
            int teeth = size >= 120 ? 24 : size >= 56 ? 12 : 6, spokes = 6;
            double turn = step * Math.PI / 24;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    double angle = Math.Atan2(v, u) - turn;
                    float tooth = ClockFrac(angle * teeth / (2 * Math.PI)), spoke = Math.Abs(ClockFrac(angle * spokes / (2 * Math.PI) + 0.5) - 0.5f) * 2 * (float)Math.PI / spokes * far;
                    float deep = teeth >= 24 ? 0.11f : teeth == 12 ? 0.15f : 0.22f, root = 1 - deep, off = Math.Abs(tooth - 0.5f) * 2;
                    bool cog = far < root || off < 0.62f - 0.3f * (far - root) / deep;
                    if (!cog) continue;
                    float light = far > root ? 0.62f : far > root - 0.13f ? 0.58f : far > root - 0.2f ? 0.24f : far < 0.1f ? -1 : far < 0.17f ? 0.7f : far < 0.26f ? 0.36f : spoke < 0.055f + 0.05f * (1 - far) ? 0.58f : -1;
                    // A second, thinner ring the spokes run through.
                    if (light < 0 && far > 0.1f && Math.Abs(far - 0.5f) < 0.028f) light = 0.3f;
                    // Rivets round the rim.
                    if (size >= 96 && Math.Abs(far - root + 0.065f) < 0.03f && Math.Abs(ClockFrac(angle * 12 / (2 * Math.PI)) - 0.5f) < 0.045f) light = 0.95f;
                    if (light >= 0) metal.Set(x, y, light);
                }
            }
            var image = new PixelImage(size, size);
            metal.Draw(image, r, worn * 0.27f);
            return image;
        }

        static float ClockFrac(double k) => (float)(k - Math.Floor(k));

        static readonly string[] ClockHours = { "XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI" };

        // A clock's face without its hands, size its diameter. Worn, it is a broken pane: cracks from the hub, then slabs gone.
        static PixelImage ClockFaceArt(Rgba[] r, int size, int worn)
        {
            float R = size / 2f;
            var image = new PixelImage(size, size);
            var metal = new ClockMetal(size, size);
            metal.Round(R, R, R, R * 0.945f, 0.55f);
            metal.Round(R, R, R * 0.925f, R * 0.905f, 0.3f);
            metal.Round(R, R, R * 0.58f, R * 0.555f, 0.42f);
            if (size >= 96) metal.Round(R, R, R * 0.19f, R * 0.165f, 0.35f);
            int minutes = size >= 160 ? 60 : size >= 64 ? 24 : 12;
            for (int i = 0; i < minutes; i++)
            {
                double a = i * Math.PI * 2 / minutes;
                bool hour = i % (minutes / 12) == 0;
                float sin = (float)Math.Sin(a), cos = -(float)Math.Cos(a), half = Math.Max(0.6f, R * (hour ? 0.014f : 0.006f));
                metal.Bar(R + sin * R * (hour ? 0.8f : 0.845f), R + cos * R * (hour ? 0.8f : 0.845f), R + sin * R * 0.9f, R + cos * R * 0.9f, half, half, hour ? 0.9f : 0.5f);
            }
            for (int h = 0; h < 12; h++)
            {
                double a = h * Math.PI / 6;
                float ox = (float)Math.Sin(a), oy = -(float)Math.Cos(a);
                if (size < 96)
                {
                    metal.Bar(R + ox * R * 0.62f, R + oy * R * 0.62f, R + ox * R * 0.76f, R + oy * R * 0.76f, Math.Max(0.6f, R * 0.03f), Math.Max(0.6f, R * 0.03f), 0.8f);
                    continue;
                }
                // Each figure stands on the inner ring, its head outward, stroke by stroke.
                string text = ClockHours[h];
                float wide = 0, thick = Math.Max(0.7f, R * 0.0125f), near = R * 0.605f, high = R * 0.165f;
                foreach (char one in text) wide += one == 'I' ? 0.034f : 0.088f;
                float at = -wide / 2 * R;
                void Stroke(float s0, float up0, float s1, float up1, float half) =>
                    metal.Bar(R + ox * (near + up0) - oy * s0, R + oy * (near + up0) + ox * s0, R + ox * (near + up1) - oy * s1, R + oy * (near + up1) + ox * s1, half, half, 0.85f);
                foreach (char one in text)
                {
                    float w = (one == 'I' ? 0.034f : 0.088f) * R, middle = at + w / 2, lean = w * 0.4f;
                    if (one == 'I') Stroke(middle, 0, middle, high, thick);
                    else if (one == 'V') { Stroke(middle, 0, middle - lean, high, thick); Stroke(middle, 0, middle + lean, high, thick * 0.6f); }
                    else { Stroke(middle + lean, 0, middle - lean, high, thick); Stroke(middle - lean, 0, middle + lean, high, thick * 0.6f); }
                    at += w;
                }
                Stroke(-wide * R * 0.55f, 0, wide * R * 0.55f, 0, thick * 0.55f);
                Stroke(-wide * R * 0.55f, high, wide * R * 0.55f, high, thick * 0.55f);
                // The rose in the middle: twelve pointed leaves, long and short.
                float leaf = R * (h % 3 == 0 ? 0.52f : 0.38f);
                metal.Bar(R + ox * R * 0.2f, R + oy * R * 0.2f, R + ox * leaf, R + oy * leaf, R * 0.032f, 0.4f, h % 3 == 0 ? 0.42f : 0.26f);
            }
            // The enamel under it: a dim even plate with a paler belt under the figures.
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 0.945f) continue;
                    bool belt = far > 0.58f && far < 0.905f;
                    Soft(image, x, y, r[belt ? 3 : 4], belt ? 0.5f : 0.36f);
                }
            }
            metal.Draw(image, r);
            if (worn > 0) ClockCrack(image, r, worn);
            return image;
        }

        // Breaks a picture as a pane breaks: slabs parted by cracks that run out from its middle, more of them gone at each step.
        static void ClockCrack(PixelImage image, Rgba[] r, int worn)
        {
            float R = image.Width / 2f, M = image.Height / 2f;
            int Slab(float x, float y)
            {
                float u = (x - R) / R, v = (y - M) / M, far = (float)Math.Sqrt(u * u + v * v);
                double a = (Math.Atan2(v, u) / (2 * Math.PI) + 1) * 13 + 0.16 * Math.Sin(far * 11) + 0.09 * Math.Sin(far * 29 + 1);
                int slice = (int)a % 13;
                float ring = far * 3.2f + 0.7f * Noise(slice, 3, 263) + 0.5f * ClockFrac(a);
                return slice * 8 + (int)ring;
            }
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    if (image[x, y].A == 0) continue;
                    int one = Slab(x, y);
                    if (Noise(one, 7, 264) < (worn - 1) * 0.36f) { image[x, y] = default; continue; }
                    if (Slab(x + 1, y) != one || Slab(x, y + 1) != one) image[x, y] = worn == 1 ? r[0] : default;
                    else if (worn > 1 && (Slab(x - 1, y) != one || Slab(x, y - 1) != one)) image[x, y] = r[1];
                }
            }
        }

        // A pierced hand lying along the picture, size its length, its point to the right. Step 0 the long one, 1 the short one with its spade.
        static PixelImage ClockHandArt(Rgba[] r, int length, int step)
        {
            int tall = Math.Max(5, 2 * (int)(length * (step == 1 ? 0.14f : 0.085f)) + 1);
            var metal = new ClockMetal(length, tall);
            float L = length, M = tall / 2f, hub = L * ClockHub, thin = Math.Max(0.8f, L * 0.011f);
            // The counterweight, a crescent, and the bar through the hub.
            metal.Bar(L * 0.05f, M, hub, M, thin * 1.2f, thin * 1.6f, 0.5f);
            metal.Round(L * 0.055f, M, Math.Min(M, L * 0.045f), L * 0.018f, 0.6f);
            if (step == 1)
            {
                metal.Bar(hub, M, L * 0.6f, M, thin * 2f, thin * 1.4f, 0.6f);
                metal.Slab(0.75f, L * 0.56f, M, L * 0.7f, M - L * 0.115f, L * 0.8f, M - L * 0.06f, L - 1, M, L * 0.8f, M + L * 0.06f, L * 0.7f, M + L * 0.115f);
                metal.Slab(-1, L * 0.63f, M, L * 0.705f, M - L * 0.055f, L * 0.8f, M, L * 0.705f, M + L * 0.055f);
            }
            else
            {
                metal.Bar(hub, M, L * 0.66f, M, thin * 1.9f, thin * 1.1f, 0.6f);
                metal.Round(L * 0.68f, M, L * 0.066f, L * 0.04f, 0.8f);
                metal.Slab(0.8f, L * 0.735f, M - thin, L * 0.79f, M - L * 0.034f, L - 1, M, L * 0.79f, M + L * 0.034f, L * 0.735f, M + thin);
            }
            metal.Round(hub, M, Math.Min(M, L * 0.045f), L * 0.016f, 0.9f);
            var image = new PixelImage(length, tall);
            metal.Draw(image, r);
            return image;
        }

        // The clock tower, size its height (half as wide): buttresses, an open belly with a wheel in it, the lit face, four pinnacles and
        // a spire. Its foot goes to nothing. Step turns the wheel.
        static PixelImage ClockTowerArt(Rgba[] r, int tall, int step, int worn)
        {
            int wide = tall / 2 + 4 & ~1;
            float s = tall / 200f, M = wide / 2f;
            var metal = new ClockMetal(wide, tall);
            void Both(float light, params float[] xy)
            {
                var one = new float[xy.Length];
                var other = new float[xy.Length];
                for (int i = 0; i < xy.Length; i += 2) { one[i] = M - xy[i] * s; other[i] = M + xy[i] * s; one[i + 1] = other[i + 1] = xy[i + 1] * s; }
                metal.Slab(light + 0.2f, one);
                metal.Slab(light + 0.06f, other);
            }
            // Buttresses in three setbacks, then the shaft.
            Both(0.12f, 26, 200, 48, 200, 44, 156, 36, 150, 34, 122, 26, 116);
            Both(0.26f, 0, 200, 29, 200, 29, 104, 0, 104);
            Both(0.34f, 20, 200, 27, 200, 27, 108, 20, 108);
            // The open belly.
            metal.Slab(0.02f, M - 17 * s, 200 * s, M - 17 * s, 134 * s, M, 118 * s, M + 17 * s, 134 * s, M + 17 * s, 200 * s);
            // The clock's housing, its cornices, and the gable over it.
            Both(0.3f, 0, 106, 36, 106, 36, 46, 0, 46);
            Both(0.55f, 0, 108, 40, 108, 40, 103, 0, 103);
            Both(0.55f, 0, 50, 40, 50, 40, 45, 0, 45);
            Both(0.2f, 0, 46, 31, 46, 20, 24, 0, 24);
            Both(0.42f, 0, 45, 22, 45, 0, 22);
            // Pinnacles and the spire with its ball.
            Both(0.36f, 30, 46, 39, 46, 39, 33, 34.5f, 17, 30, 33);
            Both(0.5f, 29, 34, 40, 34, 40, 31.5f, 29, 31.5f);
            Both(0.46f, 0, 25, 11, 25, 1, 4, 0, 4);
            metal.Round(M, 6 * s, 2.6f * s, 0, 0.8f);
            metal.Bar(M, 0, M, 6 * s, 0.7f, 0.7f, 0.7f);
            // Lit slits.
            for (int i = 0; i < 3; i++) Both(0.98f, 22.5f, 120 + i * 24, 25, 120 + i * 24, 25, 132 + i * 24, 22.5f, 132 + i * 24);
            Both(0.98f, 0, 33, 2.4f, 33, 2.4f, 42, 0, 42);
            var image = new PixelImage(wide, tall);
            metal.Draw(image, r, 0, 0.8f);
            void Lay(PixelImage over, float cx, float cy, bool behind)
            {
                int left = (int)(cx - over.Width / 2f), top = (int)(cy - over.Height / 2f);
                for (int y = 0; y < over.Height; y++)
                    for (int x = 0; x < over.Width; x++)
                    {
                        int tx = left + x, ty = top + y;
                        if (over[x, y].A < 90 || tx < 0 || ty < 0 || tx >= wide || ty >= tall || behind && Math.Abs(tx + 0.5f - M) > 16 * s) continue;
                        image[tx, ty] = A(over[x, y], ty > tall * 0.8f ? (int)(255 * Math.Max(0, 1 - (ty - tall * 0.8f) / (tall * 0.2f))) : 255);
                    }
            }
            Lay(ClockWheelArt(r, Even(44 * s), step, 0), M, 150 * s, true);
            Lay(ClockWheelArt(r, Even(26 * s), 7 - step, 0), M + 6 * s, 180 * s, true);
            // The face burns: a pale plate, its rim and hours dark on it.
            int face = Even(58 * s);
            var dial = new PixelImage(face, face);
            float R = face / 2f;
            for (int y = 0; y < face; y++)
                for (int x = 0; x < face; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    float hour = Math.Abs(ClockFrac(Math.Atan2(v, u) * 12 / (2 * Math.PI) + 0.5) - 0.5f);
                    bool mark = far > 0.62f && far < 0.8f && hour < 0.12f;
                    dial[x, y] = r[far > 0.93f ? 4 : far > 0.86f ? 1 : mark ? 4 : far > 0.6f ? 0 : far > 0.56f ? 3 : Thin(x, y, 1.3f - far * 2) ? 0 : 1];
                }
            Lay(dial, M, 77 * s, false);
            if (worn > 0)
                for (int y = 0; y < tall; y++)
                    for (int x = 0; x < wide; x++)
                        if (PixelNoise.Value(x / 4, y / 4, 265) * 0.8f + PixelNoise.Value(x, y, 266) * 0.2f < worn * 0.27f) image[x, y] = default;
            return image;
        }

        // The hourglass, size its height (0.62 as wide): two plates and turned posts, glass between, and sand by how much has run
        // (0 all above, 7 all below). The glass is always crystal; frame and sand are of the colours given.
        static PixelImage ClockGlassArt(Rgba[] r, int tall, int fill, int worn)
        {
            int wide = (int)(tall * 0.62f) + 1 & ~1;
            var image = new PixelImage(wide, tall);
            var glass = Ramp5(FxRamp.Crystal);
            float M = wide / 2f, H = tall / 2f, inner = tall * 0.4f, ran = fill / 7f;
            for (int y = 0; y < tall; y++)
            {
                float k = (y + 0.5f - H) / inner, away = Math.Abs(k);
                if (away >= 1) continue;
                // A bulb: a neck, a shoulder, and its round end.
                float half = tall * (0.022f + 0.205f * (float)Math.Sin(Math.PI * Math.Pow(away, 0.72) * 0.94f)) + (away > 0.6f ? tall * 0.03f * (away - 0.6f) : 0);
                for (int x = 0; x < wide; x++)
                {
                    float off = (x + 0.5f - M) / half;
                    if (Math.Abs(off) >= 1) continue;
                    // Above, the sand sinks in a dimple; below, it heaps to a point.
                    float dish = 0.1f * (1 - Math.Abs(off)), pile = 0.16f * (1 - Math.Abs(off));
                    bool sand = k < 0 ? ran < 1 && away < (1 - ran) * 0.86f - dish : ran > 0 && away > 1 - ran * 0.72f - pile;
                    bool stream = k > 0 && ran > 0 && ran < 1 && Math.Abs(x + 0.5f - M) < Math.Max(1, tall * 0.009f);
                    bool edge = Math.Abs(off) > 1 - 1.6f / half;
                    if (edge) image[x, y] = glass[off < 0 ? 0 : 2];
                    else if (sand || stream)
                    {
                        float grain = PixelNoise.Value(x, y, 267);
                        image[x, y] = stream ? r[0] : Shade5(r, 0.12f + 0.3f * (off + 1) / 2 + 0.3f * grain, x, y);
                    }
                    else Soft(image, x, y, off < -0.55f && off > -0.78f ? glass[0] : glass[3], off < -0.55f && off > -0.78f ? 0.85f : 0.34f);
                }
            }
            var metal = new ClockMetal(wide, tall);
            foreach (int end in new[] { 0, 1 })
            {
                float Y(float up) => end == 0 ? up * tall : tall - up * tall;
                metal.Bar(M, Y(0), M, Y(0.035f), wide * 0.47f, wide * 0.47f, 0.5f);
                metal.Bar(M, Y(0.035f), M, Y(0.065f), wide * 0.42f, wide * 0.4f, 0.32f);
                metal.Bar(M, Y(0.065f), M, Y(0.098f), wide * 0.46f, wide * 0.46f, 0.6f);
            }
            foreach (int side in new[] { -1, 1 })
            {
                float x = M + side * wide * 0.41f;
                metal.Bar(x, tall * 0.098f, x, tall * 0.902f, tall * 0.013f, tall * 0.013f, 0.5f);
                foreach (float knob in new[] { 0.16f, 0.32f, 0.5f, 0.68f, 0.84f }) metal.Round(x, tall * knob, tall * (knob == 0.5f ? 0.03f : 0.021f), 0, 0.66f);
            }
            metal.Draw(image, r);
            if (worn > 0) ClockCrack(image, glass, worn);
            return image;
        }

        // A pendulum hanging from the middle of the upper edge, size its length (0.34 as wide): a barred rod, a heavy bob with a face cut in it.
        static PixelImage ClockPendulumArt(Rgba[] r, int tall)
        {
            int wide = (int)(tall * 0.34f) + 1 & ~1;
            var metal = new ClockMetal(wide, tall);
            float M = wide / 2f, bob = wide * 0.49f, by = tall - bob - 1;
            foreach (int side in new[] { -1, 1 }) metal.Bar(M + side * wide * 0.07f, 2, M + side * wide * 0.07f, by, Math.Max(0.6f, tall * 0.006f), Math.Max(0.6f, tall * 0.006f), 0.45f);
            for (float y = tall * 0.1f; y < by - bob; y += tall * 0.12f) metal.Bar(M - wide * 0.12f, y, M + wide * 0.12f, y, 1, 1, 0.55f);
            metal.Round(M, by, bob, 0, 0.42f);
            metal.Round(M, by, bob * 0.86f, 0, 0.22f);
            metal.Round(M, by, bob * 0.76f, bob * 0.68f, 0.7f);
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6;
                float sin = (float)Math.Sin(a), cos = (float)Math.Cos(a);
                metal.Bar(M + sin * bob * 0.44f, by + cos * bob * 0.44f, M + sin * bob * 0.62f, by + cos * bob * 0.62f, bob * 0.04f, bob * 0.04f, 0.9f);
            }
            metal.Round(M, by, bob * 0.2f, bob * 0.08f, 0.85f);
            var image = new PixelImage(wide, tall);
            metal.Draw(image, r);
            return image;
        }

        // Sand wound like a mainspring, size its diameter: three arms, each sharp in front and trailing grains. Eight steps are a third of a turn.
        static PixelImage ClockSpringArt(Rgba[] r, int size, int step, bool back, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1 || far < 0.09f) continue;
                    double angle = Math.Atan2(v, u) * (back ? -1 : 1);
                    float wind = 1 - ClockFrac(angle * 3 / (2 * Math.PI) + 2.1 * Math.Log(far) - step / 8.0);
                    float grain = PixelNoise.Value(x, y, 268) * 0.5f + PixelNoise.Value((int)(far * R / 2), (int)(angle * 9), 269) * 0.5f;
                    float level = wind * wind * wind * 1.25f + (wind > 0.93f ? 0.4f : 0) - grain * (0.4f + 0.22f * worn) - 0.12f * worn;
                    level *= Math.Min(1, (1 - far) * 5) * Math.Min(1, far * 3.4f);
                    if (level <= 0.04f) continue;
                    Soft(image, x, y, Shade5(r, 1.02f - wind + 0.25f * grain, x, y), level);
                }
            }
            return image;
        }

        // What a hand has just swept, size the clock's diameter: a slice with its sharp edge to the right, dying away behind it, twenty
        // degrees for each step of fill and twenty more. Forward trails counterclockwise; back the other way round.
        static PixelImage ClockSliceArt(Rgba[] r, int size, int fill, bool back)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, span = (fill + 1) * 20;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    double behind = Math.Atan2(back ? v : -v, u) * 180 / Math.PI;
                    if (behind < 0) behind += 360;
                    if (behind >= span) continue;
                    float k = 1 - (float)behind / span, level = k * k * (0.22f + 0.6f * far) + (behind * far * R < 90 ? 0.4f * k * far : 0);
                    // Cut by the minutes, so it reads as something counted.
                    if (far > 0.5f && ClockFrac(behind / 6) < 0.16f) level *= 0.35f;
                    if (far > 0.955f) level = 0.25f + k;
                    Soft(image, x, y, Shade5(r, (1 - k) * 0.85f + (1 - far) * 0.35f, x, y), level);
                }
            }
            return image;
        }

        // A ring of minute marks, size its diameter: this class's wave. Every fifth is long; worn, they shorten and drop out.
        static PixelImage ClockMarksArt(Rgba[] r, int size, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f;
            int count = size >= 200 ? 120 : size >= 88 ? 60 : 36;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - R, v = y + 0.5f - R, far = (float)Math.Sqrt(u * u + v * v), deep = R - far;
                    if (deep < 0 || deep > R * 0.36f) continue;
                    double at = (Math.Atan2(v, u) / (2 * Math.PI) + 1) * count + 0.5;
                    int mark = (int)at % count;
                    float across = Math.Abs(ClockFrac(at) - 0.5f) * 2, pitch = 2 * (float)Math.PI * far / count;
                    bool hour = mark % 5 == 0;
                    float reach = R * (hour ? 0.3f : 0.16f) * (1 - 0.2f * worn), half = Math.Max(0.55f, pitch * (hour ? 0.3f : 0.2f));
                    if (deep < Math.Max(1.5f, 3 - worn * 0.6f)) { if (worn < 2 || Noise(mark / 2, worn, 270) > 0.3f * (worn - 1)) image[x, y] = r[deep < 1.5f ? 1 : 0]; continue; }
                    if (deep < 2 + R * 0.03f) continue;
                    bool there = worn < 2 || Noise(mark, worn, 271) > 0.32f * (worn - 1);
                    if (there && deep < reach && across * pitch / 2 < half) image[x, y] = r[deep < reach * 0.45f ? (hour ? 0 : 1) : hour ? 1 : 2];
                    else Soft(image, x, y, r[3], (1 - deep / (R * 0.36f)) * (0.6f - 0.16f * worn));
                }
            }
            return image;
        }

        // An eye wider than a man is tall, size its width (0.7 as tall), its iris a clock: fill how far it has opened, step the hand's hour (of eight).
        static PixelImage ClockEyeArt(Rgba[] r, int wide, int fill, int step)
        {
            int tall = wide * 7 / 10;
            var image = new PixelImage(wide, tall);
            float M = wide / 2f, H = tall * 0.55f, open = (fill + 0.6f) / 7.6f, iris = wide * 0.19f, turn = step * (float)Math.PI / 4;
            for (int y = 0; y < tall; y++)
            {
                for (int x = 0; x < wide; x++)
                {
                    float u = (x + 0.5f - M) / (M * 0.96f), v = y + 0.5f - H, bow = Math.Abs(u) >= 1 ? 0 : (float)Math.Pow(1 - u * u, 1.25);
                    float upper = -bow * wide * 0.215f * open, lower = bow * wide * 0.165f * open;
                    if (Math.Abs(u) < 1 && v > upper && v < lower)
                    {
                        float far = (float)Math.Sqrt((x + 0.5f - M) * (x + 0.5f - M) + v * v) / iris;
                        double angle = Math.Atan2(v, x + 0.5f - M);
                        float lid = Math.Min(v - upper, lower - v);
                        if (lid < Math.Max(1.4f, wide * 0.012f)) { image[x, y] = r[0]; continue; }
                        if (far < 1)
                        {
                            float hour = Math.Abs(ClockFrac(angle * 12 / (2 * Math.PI) + 0.5) - 0.5f), hand = (float)Math.Cos(angle - turn), off = (float)Math.Abs(Math.Sin(angle - turn)) * far;
                            bool pointer = hand > 0 && far < 0.62f && off < 0.09f * (1 - far * 0.9f) || far < 0.13f;
                            image[x, y] = r[pointer ? 4 : far > 0.92f ? 4 : far > 0.82f ? 1 : far > 0.6f && hour < 0.13f ? 0 : far > 0.58f && far < 0.63f ? 1 : far > 0.6f ? 3 : Thin(x, y, 1.15f - far * 1.3f) ? 0 : 1];
                        }
                        else if (far < 1.14f && ClockFrac(angle * 16 / (2 * Math.PI)) < 0.55f) image[x, y] = r[1];
                        else Soft(image, x, y, r[lid < wide * 0.03f ? 2 : 3], 0.55f + 0.35f * (1 - Math.Min(1, (far - 1) / 1.6f)));
                        continue;
                    }
                    // Lashes: the hours standing round the upper lid, and a fold over it.
                    float gap = upper - v;
                    if (gap > 0 && Math.Abs(u) < 0.97f)
                    {
                        float fold = wide * 0.035f + bow * wide * 0.03f;
                        if (Math.Abs(gap - fold) < Math.Max(0.8f, wide * 0.006f) && Math.Abs(u) < 0.9f) { image[x, y] = r[2]; continue; }
                        double ray = Math.Atan2(-(v + H * 0.1f), (x + 0.5f - M) * 0.62f) * 180 / Math.PI;
                        float near = Math.Abs(ClockFrac(ray / 15 + 0.5) - 0.5f) * 15, length = wide * 0.13f * bow * open * (Math.Abs(ClockFrac(ray / 45 + 0.5) - 0.5f) < 0.1f ? 1.35f : 0.8f);
                        if (gap > fold * 1.5f && gap < fold * 1.5f + length && near < 1.5f - gap / wide * 2.5f && ray > 20 && ray < 160) image[x, y] = r[gap < fold * 1.5f + length * 0.5f ? 0 : 1];
                    }
                }
            }
            return image;
        }
    }
}

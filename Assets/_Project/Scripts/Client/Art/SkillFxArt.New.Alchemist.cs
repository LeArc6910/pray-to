using System;

namespace Game.Client
{
    // The alchemist's great shapes (Docs/PlayerMotion.md 4): a flask as tall as a house with something stirring in it, the
    // figure drawn on the floor before a mixture is made, liquid thrown up in a crown, a serpent of glass eating its own
    // tail, the old one in the hood who pours, and the stone at the end of the work. Glass is seen through; what is in it
    // has the colours given. Whatever runs along a line points right as drawn.
    static partial class SkillFxArt
    {
        // Frames: which shape and which of its kind (0 to 7), + how far worn away (0 whole to 3) * 8. Size is the picture's
        // width, except of the sage, where it is the height.
        public const int AlcFlask = 0, AlcCircle = 256, AlcSplash = 512, AlcShard = 768, AlcSerpent = 1024, AlcSage = 1280, AlcStone = 1536, AlcBubble = 1792, AlcStream = 2048, AlcGlyph = 2304;

        // Flasks by what is in them, the figures on the floor (0 to 4 as FlaskArt's kinds), and the small marks.
        public const int FlaskLow = 0, FlaskHalf = 1, FlaskFull = 2, FlaskFive = 3, CircleGrand = 5, CirclePlain = 6, CircleWide = 7;
        public const int GlyphDrop = 0, GlyphCross = 1, GlyphPeak = 2, GlyphWing = 3, GlyphCell = 4, GlyphStar = 5;

        public static int AlchemistFrame(int kind, int worn) => kind + 8 * Math.Clamp(worn, 0, 3);

        static partial void AlchemistArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~255, one = frame & 7, worn = frame >> 3 & 3;
            image = kind == AlcFlask ? AlchemistDrawFlask(r, size, one)
                : kind == AlcCircle ? AlchemistDrawCircle(r, size, one)
                : kind == AlcSplash ? AlchemistDrawSplash(r, size, one)
                : kind == AlcShard ? AlchemistDrawShard(r, size, one)
                : kind == AlcSerpent ? AlchemistDrawSerpent(r, size, one)
                : kind == AlcSage ? AlchemistDrawSage(r, size, one)
                : kind == AlcStone ? AlchemistDrawStone(r, size, one)
                : kind == AlcBubble ? AlchemistDrawBubble(r, size, one)
                : kind == AlcStream ? AlchemistDrawStream(r, size, one)
                : AlchemistDrawGlyph(r, one);
            if (worn > 0) AlchemistWorn(image, worn * 0.27f);
        }

        // Gone in patches, the same way for every piece.
        static void AlchemistWorn(PixelImage image, float gone)
        {
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (PixelNoise.Value(x / 4, y / 4, 251) * 0.75f + PixelNoise.Value(x, y, 252) * 0.25f < gone) image[x, y] = default;
        }

        // ---- glass ----

        // A round flask on a foot, a third taller than wide.
        static PixelImage AlchemistDrawFlask(Rgba[] r, int size, int one)
        {
            const float W = 200, M = 100, By = 160, R = 88, Neck = 25;
            float k = size / W;
            int height = (int)(size * 1.3f);
            var image = new PixelImage(size, height);
            var brass = Ramp5(FxRamp.Gold);
            var five = new[] { Ramp5(FxRamp.Vitriol), Ramp5(FxRamp.Balm), Ramp5(FxRamp.Gale), Ramp5(FxRamp.Bulwark), Ramp5(FxRamp.Vigor) };
            float top = one == FlaskLow ? 205 : one == FlaskHalf ? 158 : one == FlaskFull ? 112 : 84;
            float wall = Math.Max(4.5f, 1.4f / k);
            for (int py = 0; py < height; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float x = (px + 0.5f) / k, y = (py + 0.5f) / k, u = x - M, v = y - By, a = Math.Abs(u);
                    // The stand under it, and the collar with its two rings.
                    if (y > 246 && y < 257 && a < 52 - (y - 246) * -0.6f) { Soft(image, px, py, brass[y < 249 ? 0 : a > 44 ? 3 : u < -10 ? 1 : 2], 1); continue; }
                    if (y > 66 && y < 76 && a < Neck + 8) { Soft(image, px, py, brass[y < 69 ? 0 : u < -8 ? 1 : u > 18 ? 3 : 2], 1); continue; }
                    float ear = (float)Math.Sqrt((a - Neck - 15) * (a - Neck - 15) + (y - 78) * (y - 78));
                    if (ear < 12 && ear > 7) { Soft(image, px, py, brass[u < 0 ? 1 : 3], 1); continue; }
                    // How deep inside the glass: the globe, the neck running down into it, the lip.
                    float globe = R - (float)Math.Sqrt(u * u + v * v), flare = y > 74 ? (y - 74) * (y - 74) * 0.03f : 0;
                    float neck = y > 22 && y < 110 ? Neck + flare - a : -9, lip = y > 14 && y < 24 ? Math.Min(Neck + 9 - a, Math.Min(y - 14, 24 - y) + 3) : -9;
                    float deep = Math.Max(globe, Math.Max(neck, lip));
                    if (deep < 0) continue;
                    if (deep < wall)
                    {
                        // The wall, bright to the light's side and dark to the other.
                        float turn = (-u * 0.7f - v * 0.5f) / R;
                        Soft(image, px, py, turn > 0.25f ? r[0] : turn > -0.25f ? r[1] : r[3], turn > -0.25f ? 0.95f : 0.85f);
                        continue;
                    }
                    float wave = top + 2.2f * (float)Math.Sin(u * 0.13f + one) + 1.4f * (float)Math.Sin(u * 0.29f);
                    float shine = (float)Math.Sqrt((u + 34) * (u + 34) + (v + 30) * (v + 30) * 0.8f);
                    // A window of light on the shoulder, and a thin one on the far side.
                    bool gleam = globe > 9 && globe < 19 && u < -20 && v < 8 && v > -66 || globe > 7 && globe < 11 && u > 34 && v > 12 && v < 56 || y > 28 && y < 62 && u > -18 && u < -13;
                    if (y < wave)
                    {
                        if (gleam) Soft(image, px, py, r[0], 0.85f);
                        else Soft(image, px, py, r[2], 0.2f + (wave - y < 26 ? 0.12f : 0));
                        continue;
                    }
                    var own = r;
                    float light = 0.46f + 0.46f * (float)Math.Sqrt(Math.Max(0, 1 - Math.Max(0, 1 - globe / R) * Math.Max(0, 1 - globe / R))) - 0.0042f * v - 0.0028f * u;
                    if (one == FlaskFive)
                    {
                        // Five liquids lying one on another, their borders never still.
                        float band = (y - top + 5 * (float)Math.Sin(u * 0.055f + y * 0.02f)) / ((248 - top) / 5);
                        int which = Math.Clamp((int)band, 0, 4);
                        own = five[which];
                        if (band - which < 0.09f && which > 0) light += 0.35f;
                    }
                    else light += 0.16f * (float)Math.Sin(u * 0.05f + 5 * Math.Sin(y * 0.03f)) * (float)Math.Sin(y * 0.09f);
                    if (y - wave < 5) light = 1;
                    // Bubbles, more of them the fuller it is.
                    float bubble = AlchemistBubbles(x, y, one >= FlaskFull ? 0.5f : 0.3f);
                    if (bubble > 0) light = bubble > 1 ? 1.1f : light - 0.12f;
                    if (gleam) light = 1.1f;
                    if (shine < 7) light = 1.1f;
                    Soft(image, px, py, Shade5(own, 0.98f - light, px, py), 0.94f);
                }
            }
            return image;
        }

        // Round bubbles scattered in a grid: over 1 on a rim's lit side, above 0 inside one.
        static float AlchemistBubbles(float x, float y, float share)
        {
            const float Cell = 21;
            int cx = (int)(x / Cell), cy = (int)(y / Cell);
            if (Noise(cx, cy, 261) > share) return 0;
            float bx = (cx + 0.3f + 0.4f * Noise(cx, cy, 262)) * Cell, by = (cy + 0.3f + 0.4f * Noise(cx, cy, 263)) * Cell, own = 2.4f + 4 * Noise(cx, cy, 264);
            float dx = x - bx, dy = y - by, far = (float)Math.Sqrt(dx * dx + dy * dy);
            return far > own ? 0 : far > own - 1.8f && dx + dy < own * 0.4f ? 2 : 0.5f;
        }

        // ---- the figure on the floor ----

        static float AlchemistSegment(float x, float y, float x0, float y0, float x1, float y1)
        {
            float ax = x1 - x0, ay = y1 - y0, k = Math.Clamp(((x - x0) * ax + (y - y0) * ay) / (ax * ax + ay * ay), 0, 1), dx = x - x0 - ax * k, dy = y - y0 - ay * k;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        // Rings of chalk and light with one of the old signs in them: vitriol's crossed ring, water, fire, air and earth;
        // the great one with five places round it; and two without a sign.
        static PixelImage AlchemistDrawCircle(Rgba[] r, int size, int one)
        {
            var image = new PixelImage(size, size);
            float wide = Math.Max(1.15f, size / 170f) * 2 / size;
            var lines = new System.Collections.Generic.List<(float X0, float Y0, float X1, float Y1)>();
            var rings = new System.Collections.Generic.List<(float X, float Y, float R)>();
            void Shape(int sides, float far, float from)
            {
                for (int i = 0; i < sides; i++)
                {
                    double a = (from + 360f * i / sides) * Math.PI / 180, b = (from + 360f * (i + 1) / sides) * Math.PI / 180;
                    lines.Add(((float)Math.Cos(a) * far, (float)Math.Sin(a) * far, (float)Math.Cos(b) * far, (float)Math.Sin(b) * far));
                }
            }
            void Nodes(int count, float far, float from, float own)
            {
                for (int i = 0; i < count; i++)
                {
                    double a = (from + 360f * i / count) * Math.PI / 180;
                    rings.Add(((float)Math.Cos(a) * far, (float)Math.Sin(a) * far, own));
                }
            }
            rings.Add((0, 0, 0.96f));
            if (one != CircleWide) rings.Add((0, 0, 0.84f));
            switch (one)
            {
                case FlaskArt.Acid:
                    rings.Add((0, -0.16f, 0.32f));
                    lines.Add((0, 0.16f, 0, 0.7f));
                    lines.Add((-0.24f, 0.44f, 0.24f, 0.44f));
                    Shape(4, 0.84f, 45);
                    break;
                case FlaskArt.Heal:
                    Shape(3, 0.84f, 90);
                    rings.Add((0, 0, 0.42f));
                    Nodes(3, 0.84f, 90, 0.09f);
                    break;
                case FlaskArt.Power:
                    Shape(3, 0.84f, -90);
                    Shape(3, 0.42f, -90);
                    Nodes(3, 0.84f, -90, 0.09f);
                    break;
                case FlaskArt.Haste:
                    Shape(3, 0.84f, -90);
                    lines.Add((-0.44f, 0.06f, 0.44f, 0.06f));
                    rings.Add((0, 0, 0.42f));
                    Nodes(3, 0.42f, 90, 0.08f);
                    break;
                case FlaskArt.Guard:
                    Shape(6, 0.84f, 0);
                    Shape(3, 0.84f, 90);
                    Shape(6, 0.42f, 0);
                    break;
                case CircleGrand:
                    for (int i = 0; i < 5; i++)
                    {
                        double a = (-90 + 72 * i) * Math.PI / 180, b = (-90 + 72 * (i + 2)) * Math.PI / 180;
                        lines.Add(((float)Math.Cos(a) * 0.84f, (float)Math.Sin(a) * 0.84f, (float)Math.Cos(b) * 0.84f, (float)Math.Sin(b) * 0.84f));
                    }
                    Nodes(5, 0.84f, -90, 0.13f);
                    rings.Add((0, 0, 0.32f));
                    rings.Add((0, 0, 0.26f));
                    Shape(6, 0.26f, 0);
                    break;
                case CirclePlain:
                    rings.Add((0, 0, 0.5f));
                    Shape(4, 0.84f, 0);
                    Shape(4, 0.84f, 45);
                    break;
            }
            int ticks = size > 120 ? 36 : size > 60 ? 24 : 12;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2 - 1, v = (y + 0.5f) / size * 2 - 1, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > 1) continue;
                    float near = 9;
                    bool band = far > 0.85f && far < 0.95f, inNode = false;
                    foreach (var ring in rings)
                    {
                        float d = (float)Math.Sqrt((u - ring.X) * (u - ring.X) + (v - ring.Y) * (v - ring.Y));
                        if (ring.R < 0.2f && d < ring.R) inNode = true;
                        near = Math.Min(near, Math.Abs(d - ring.R));
                    }
                    if (!inNode) foreach (var line in lines) near = Math.Min(near, AlchemistSegment(u, v, line.X0, line.Y0, line.X1, line.Y1));
                    if (near < wide * 0.55f) Soft(image, x, y, r[0], 1);
                    else if (near < wide * 1.25f) Soft(image, x, y, r[1], 0.75f);
                    else if (near < wide * 3) Soft(image, x, y, r[2], 0.4f * (1 - near / (wide * 3)) + 0.1f);
                    else if (band)
                    {
                        // Strokes of writing between the two rings.
                        float at = (float)(Math.Atan2(v, u) / (2 * Math.PI) + 0.5) * ticks, part = at - (int)at;
                        int tick = (int)at;
                        bool stroke = part > 0.3f && part < 0.52f || Noise(tick, one, 271) > 0.5f && part > 0.3f && part < 0.8f && Math.Abs(far - 0.88f - 0.04f * Noise(tick, one, 272)) < wide * 0.6f;
                        if (stroke && size > 40) Soft(image, x, y, r[1], 0.8f);
                    }
                    else if (inNode) Soft(image, x, y, r[1], 0.55f);
                    else Soft(image, x, y, r[3], 0.1f * far);
                }
            }
            return image;
        }

        // ---- liquid ----

        // Liquid struck and thrown up in a crown, seen from before and above: 0 starting, 1 at its height, 2 breaking
        // into drops, 3 falling back.
        static PixelImage AlchemistDrawSplash(Rgba[] r, int size, int one)
        {
            const float M = 100, Base = 112;
            var splash = new FxSculpture(size / 200f);
            float R = one <= 0 ? 34 : one == 1 ? 52 : one == 2 ? 68 : 80, tall = one <= 0 ? 34 : one == 1 ? 74 : one == 2 ? 62 : 24;
            const int Count = 15;
            for (int i = 0; i < Count; i++)
            {
                double a = Math.PI * 2 * (i + 0.5) / Count, b = Math.PI * 2 * (i + 1.5) / Count;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a), x = M + c * R, y = Base + s * R * 0.36f, own = tall * (0.62f + 0.55f * Noise(i, one, 281)) * (s > 0 ? 0.8f : 1), lean = R * (0.16f + 0.1f * one);
                float nx = M + (float)Math.Cos(b) * R, ny = Base + (float)Math.Sin(b) * R * 0.36f, z = s * 20, foot = one == 3 ? 3.4f : 7;
                if (one < 3) splash.Limb(x, y, foot, nx, ny, foot, z, -0.12f);
                else if (i % 3 != 1) splash.Limb(x, y, 3.4f, x + (nx - x) * 0.7f, y + (ny - y) * 0.7f, 3, z, 0);
                float tx = x + c * lean, ty = y - own;
                if (one < 2)
                {
                    // Bent out as it rises, thin at the tip, a drop about to leave it.
                    splash.Limb(x, y, foot, x + c * lean * 0.35f, y - own * 0.55f, foot * 0.7f, z, 0.02f).Limb(x + c * lean * 0.35f, y - own * 0.55f, foot * 0.7f, tx, ty, 2.2f, z + 1, 0.16f);
                    splash.Ball(tx, ty - 2, 3 + 2.6f * Noise(i, one, 282), z + 3, 0.3f);
                }
                else
                {
                    if (one == 2) splash.Limb(x, y, foot * 0.8f, x + c * lean * 0.4f, y - own * 0.4f, 2.4f, z, 0.05f);
                    splash.Ball(tx, ty, 3 + 3.4f * Noise(i, one, 283), z + 3, 0.25f).Ball(tx + c * 13, ty - 11 * Noise(i, one, 284) + 6, 2.4f, z + 3, 0.35f);
                }
            }
            return splash.Draw(r, size, size * 150 / 200, 1.1f, 1, 0);
        }

        // Liquid running along a line, thick behind and thin before, four moments of its snaking.
        static PixelImage AlchemistDrawStream(Rgba[] r, int size, int one)
        {
            int height = Math.Max(10, size * 3 / 10);
            var image = new PixelImage(size, height);
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, bow = (float)Math.Sin((u * 1.4f - one * 0.25f) * Math.PI * 2) * height * 0.2f * (0.3f + u), thick = height * 0.24f * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1, u * 0.94f + 0.06f)), 0.6) * (1.15f - 0.55f * u);
                for (int y = 0; y < height; y++)
                {
                    float off = (y + 0.5f - height / 2f - bow) / Math.Max(1, thick);
                    if (Math.Abs(off) >= 1) continue;
                    float light = 0.72f - 0.42f * off + 0.18f * (float)Math.Sin((u * 5 - one * 0.5f) * Math.PI * 2 + off * 2);
                    if (off < -0.45f && off > -0.72f) light = 1.05f;
                    Soft(image, x, y, Shade5(r, 0.98f - light, x, y), 0.95f);
                }
            }
            return image;
        }

        // A bubble: 0 to 2 its light moving over it, 3 gone in a ring of drops.
        static PixelImage AlchemistDrawBubble(Rgba[] r, int size, int one)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > 1) continue;
                    if (one == 3)
                    {
                        double a = Math.Atan2(v, u) / (Math.PI * 2) * 9;
                        if (far > 0.7f && a - Math.Floor(a) < 0.4) image[x, y] = r[0];
                        continue;
                    }
                    float rim = 1 - far, wall = Math.Max(1.1f / R, 0.1f);
                    float gx = u + 0.4f - 0.08f * one, gy = v + 0.42f;
                    if (gx * gx + gy * gy < 0.03f + 0.3f / size) image[x, y] = r[0];
                    else if (rim < wall) Soft(image, x, y, u + v < 0.2f ? r[0] : r[2], 0.95f);
                    else if (rim < wall * 2.6f && u + v > 0.5f) Soft(image, x, y, r[1], 0.6f);
                    else Soft(image, x, y, r[2], 0.16f);
                }
            }
            return image;
        }

        // ---- shards ----

        static readonly float[][] AlchemistShards =
        {
            new[] { -0.9f, 0.5f, 0.95f, 0.1f, -0.3f, -0.6f }, new[] { -0.8f, -0.4f, 0.4f, -0.75f, 0.9f, 0.5f, -0.2f, 0.6f }, new[] { -0.95f, 0.15f, 0.2f, -0.5f, 0.9f, -0.1f, 0.1f, 0.35f }, new[] { -0.5f, -0.85f, 0.7f, 0.2f, -0.35f, 0.8f },
        };

        static PixelImage AlchemistDrawShard(Rgba[] r, int size, int one)
        {
            var image = new PixelImage(size, size);
            var p = AlchemistShards[one & 3];
            bool In(float x, float y)
            {
                bool inside = false;
                for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
                    if (p[i + 1] > y != p[j + 1] > y && x < (p[j] - p[i]) * (y - p[i + 1]) / (p[j + 1] - p[i + 1]) + p[i]) inside = !inside;
                return inside;
            }
            float step = 2f / size;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) * step - 1, v = (y + 0.5f) * step - 1;
                    if (!In(u, v)) continue;
                    bool lit = !In(u - step, v) || !In(u, v - step), dark = !In(u + step, v) || !In(u, v + step);
                    image[x, y] = lit ? r[0] : dark ? r[3] : A((x + y & 3) == 0 ? r[0] : r[1], 190);
                }
            return image;
        }

        // ---- the great figures ----

        // The serpent that eats its tail, seen from above, its head at the top: a glass one, and the light runs along
        // what is in it (0 to 3).
        static PixelImage AlchemistDrawSerpent(Rgba[] r, int size, int one)
        {
            const float M = 128, R = 98;
            var snake = new FxSculpture(size / 256f);
            const int Steps = 64;
            float px = 0, py = 0, pr = 0;
            for (int i = 0; i <= Steps; i++)
            {
                // From the tail's tip, round by the right, to the neck.
                float u = i / (float)Steps;
                double a = -Math.PI / 2 + 0.16 + (Math.PI * 2 - 0.42) * u;
                float own = R + 2.4f * (float)Math.Sin(u * 40), x = M + (float)Math.Cos(a) * own, y = M + (float)Math.Sin(a) * own, thick = 3 + 13 * (float)Math.Sin(Math.PI * Math.Min(1, 0.06f + u * 0.62f));
                if (i > 0)
                {
                    float light = i % 2 == 0 ? 0.08f : -0.1f;
                    if ((i + one * 2) % 8 < 2) light += 0.34f;
                    snake.Limb(px, py, pr, x, y, thick, u * 6, light);
                    // The keel along its back.
                    if (i % 2 == 0 && i > 5) snake.Ball(x, y, 2.6f, 20, 0.42f);
                }
                px = x;
                py = y;
                pr = thick;
            }
            // The head over the tail's end: broad at the jaw, two horns, two eyes.
            snake.Limb(px, py, 15, px + 13, py - 5, 19, 14, 0.02f).Limb(px + 13, py - 5, 19, px + 36, py - 1, 11, 16, 0.08f);
            snake.Limb(px + 8, py - 18, 4, px - 14, py - 30, 1, 22, 0.25f).Limb(px + 8, py + 9, 4, px - 14, py + 22, 1, 22, 0.05f);
            snake.Ball(px + 20, py - 14, 4.4f, 34, 0.7f).Ball(px + 20, py + 6, 4.4f, 34, 0.7f);
            return snake.Draw(r, size, size, 1.1f, 1, 0);
        }

        // The old one: a hood with no face but two round panes of light, a robe that goes to nothing below, and the
        // flask between the hands. 0 held before the chest, 1 lifted over the head, 2 tipped and poured out.
        static PixelImage AlchemistDrawSage(Rgba[] r, int size, int one)
        {
            const float M = 90;
            var sage = new FxSculpture(size / 240f);
            var glow = Ramp5(FxRamp.Elixir);
            var brass = Ramp5(FxRamp.Gold);
            // The robe, in folds.
            sage.Limb(M, 96, 34, M, 210, 62, -14, -0.22f);
            for (int i = -2; i <= 2; i++) sage.Limb(M + i * 13, 104, 11, M + i * 27, 222, 17, 2 - Math.Abs(i) * 3, i % 2 == 0 ? 0.02f : -0.16f);
            sage.Pair(M, M - 26, 92, 19, M - 44, 128, 17, 10, 0.02f);
            // The collar and the hood's point falling behind.
            sage.Pair(M, M - 4, 88, 12, M - 30, 80, 9, 18, 0.12f).Limb(M + 8, 24, 13, M + 34, 40, 4, -4, -0.1f);
            sage.Ball(M, 52, 33, 14, 0.04f).Limb(M, 34, 24, M, 22, 10, 14, 0.12f);
            sage.Of(new[] { r[4], r[4], r[4], r[4], r[4] }).Ball(M, 60, 22, 36, -0.4f);
            sage.Of(brass).Pair(M, M - 10, 58, 9, M - 10, 58, 9, 44, 0.1f).Of(glow).Pair(M, M - 10, 58, 6.4f, M - 10, 58, 6.4f, 52, 0.6f);
            // The beard, two locks of it.
            sage.Of(Ramp5(FxRamp.Steel)).Limb(M - 5, 76, 8, M - 3, 106, 2, 42, 0.2f).Limb(M + 5, 76, 8, M + 4, 100, 2, 41, 0.05f);
            sage.Of(null);
            float hx = one == 2 ? M + 34 : M, hy = one == 0 ? 136 : one == 1 ? -4 + 26 : 40, own = 23;
            // Sleeves, and the hands under (or round) the flask.
            float ey = one == 0 ? 140 : 70;
            sage.Limb(M - 42, one == 0 ? 126 : 96, 15, one == 0 ? M - 34 : M - 46, ey, 17, 20, 0.05f).Limb(one == 0 ? M - 34 : M - 46, ey, 15, hx - own - 1, hy + 14, 9, 26, 0.12f);
            sage.Limb(M + 42, one == 0 ? 126 : 96, 15, one == 0 ? M + 34 : M + 58, ey, 17, 20, -0.02f).Limb(one == 0 ? M + 34 : M + 58, ey, 15, hx + own + 1, hy + 14, 9, 26, 0.05f);
            sage.Of(Ramp5(FxRamp.Dust)).Ball(hx - own + 1, hy + 11, 8, 40, 0.3f).Ball(hx + own - 1, hy + 11, 8, 40, 0.2f);
            // The flask: tipped, its neck points down and to the right.
            float nx = one == 2 ? 0.86f : 0, ny = one == 2 ? 0.5f : -1;
            sage.Of(glow).Ball(hx, hy, own, 34, 0.16f).Limb(hx + nx * own * 0.8f, hy + ny * own * 0.8f, 8, hx + nx * own * 1.7f, hy + ny * own * 1.7f, 7, 32, 0.24f);
            sage.Ball(hx - 8, hy - 9, 5, 60, 0.9f);
            sage.Of(brass).Ball(hx + nx * own * 1.75f, hy + ny * own * 1.75f, 9, 33, 0.2f);
            if (one == 2)
            {
                float x = hx + nx * own * 1.9f, y = hy + ny * own * 1.9f;
                for (int i = 0; i < 7; i++) sage.Of(glow).Limb(x + 5 * i - i * i * 0.35f, y + i * i * 3.2f, 7 - i * 0.4f, x + 5 * (i + 1) - (i + 1) * (i + 1) * 0.35f, y + (i + 1) * (i + 1) * 3.2f, 6.6f - i * 0.4f, 30, 0.3f - 0.05f * (i & 1));
            }
            return sage.Draw(r, size * 180 / 240, size, 1.1f, 1, 0, 0.72f);
        }

        // The stone: a long crystal of six sides turning about its height (0 to 3 a sixth of the way round).
        static PixelImage AlchemistDrawStone(Rgba[] r, int size, int one)
        {
            var stone = new FxSculpture(size / 100f);
            const float M = 50, Up = 6, Low = 144, Shoulder = 56;
            for (int i = 0; i < 6; i++)
            {
                double a = Math.PI * 2 * (i + one / 4.0) / 6, b = Math.PI * 2 * (i + 1 + one / 4.0) / 6;
                if (Math.Sin((a + b) / 2) < 0) continue;
                float x0 = M - (float)Math.Cos(a) * 40, x1 = M - (float)Math.Cos(b) * 40, y0 = Shoulder + (float)Math.Sin(a) * 12, y1 = Shoulder + (float)Math.Sin(b) * 12, light = 0.62f + 0.42f * (float)Math.Cos((a + b) / 2);
                stone.Plate(4, light + 0.16f, M, Up, x0, y0, x1, y1).Plate(3, light - 0.14f, x0, y0, x1, y1, M, Low);
            }
            return stone.Draw(r, size, size * 3 / 2, 1.2f, 1, 0);
        }

        // ---- the small marks ----

        static readonly string[][] AlchemistGlyphs =
        {
            new[] { "....#....", "....#....", "...###...", "..#####..", "..#####..", ".###+###.", ".##+++##.", "..#####..", "...###..." },
            new[] { "...###...", "...#+#...", "...#+#...", "####+####", "#+++++++#", "####+####", "...#+#...", "...#+#...", "...###..." },
            new[] { "....#....", "...###...", "..##+##..", ".##+++##.", "##+###+##", "..##+##..", ".##+++##.", "##+###+##", "##.....##" },
            new[] { ".........", "##..##...", ".##..##..", "..##..##.", "...##..##", "..##..##.", ".##..##..", "##..##...", "........." },
            new[] { "..#####..", ".##+++##.", "##+++++##", "##+++++##", "##+++++##", ".##+++##.", "..##+##..", "...###...", "....#...." },
            new[] { "....#....", "....#....", "...###...", "..##+##..", "####+####", "..##+##..", "...###...", "....#....", "....#...." },
        };

        static PixelImage AlchemistDrawGlyph(Rgba[] r, int one)
        {
            var rows = AlchemistGlyphs[Math.Min(one, AlchemistGlyphs.Length - 1)];
            var image = new PixelImage(11, 11);
            for (int y = 0; y < 11; y++)
                for (int x = 0; x < 11; x++)
                {
                    char At(int i, int j) => i < 0 || j < 0 || i > 8 || j > 8 ? '.' : rows[j][i];
                    char c = At(x - 1, y - 1);
                    if (c == '+') image[x, y] = r[0];
                    else if (c == '#') image[x, y] = r[1];
                    else if (At(x, y - 1) != '.' || At(x - 2, y - 1) != '.' || At(x - 1, y) != '.' || At(x - 1, y - 2) != '.') image[x, y] = A(r[4], 190);
                }
            return image;
        }
    }
}

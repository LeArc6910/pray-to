using System;

namespace Game.Client
{
    // The bard's great shapes (Docs/PlayerMotion.md 4): a pipe organ, a bell as tall as the screen, the staff as a sea and
    // as a ring of five strings with the notes riding on it, a rose window of light on the floor, a note as tall as a man,
    // the moon of the lullaby, a dome with ribs, a stage's curtain and its lamp. Never one ripple alone: always five.
    static partial class SkillFxArt
    {
        // Frames: the shape, + which of its kind (0 to 31), + how far spent (0 whole to 3) * 32, + how much of it has not yet
        // risen (0 all up to 7) * 128. Size is always the width of the picture.
        public const int BardOrgan = 0, BardGreatBell = 1024, BardSea = 2048, BardHoop = 3072, BardGreatNote = 4096, BardMoon = 5120, BardRose = 6144, BardDome = 7168, BardCurtain = 8192, BardLamp = 9216;

        // The sea's kinds, eight steps of its wave each: rippling, lying still, jagged, and opening from a point.
        public const int SeaRipples = 0, SeaStill = 8, SeaJagged = 16, SeaOpens = 24;
        // The hoop's kinds, four steps each: smooth, with notes riding, jagged, and thin and calm.
        public const int HoopPlain = 0, HoopNotes = 4, HoopJagged = 8, HoopCalm = 12;

        public static int BardFrame(int kind, int spent, int sunk = 0) => kind + 32 * Math.Clamp(spent, 0, 3) + 128 * Math.Clamp(sunk, 0, 7);

        // How tall a shape is at a width, all of it up.
        public static int BardTall(int kind, int width)
        {
            int one = kind & ~1023;
            float share = one == BardOrgan ? 0.62f : one == BardSea ? ((kind & 24) == SeaOpens ? 0.56f : 0.3f) : one == BardGreatBell ? 0.98f : one == BardGreatNote ? 1.1f
                : one == BardDome ? 0.62f : one == BardCurtain ? 2f : one == BardLamp ? 1.7f : 1;
            return 2 * (int)(width * share / 2);
        }

        static partial void BardArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            int kind = frame & ~1023, one = frame & 31, spent = frame >> 5 & 3, sunk = frame >> 7 & 7, tall = BardTall(kind + one, size);
            image = kind == BardOrgan ? Organ(r, size, tall, one, spent)
                : kind == BardGreatBell ? GreatBell(r, size, tall, one & 7, (one & 8) != 0, spent)
                : kind == BardSea ? StaffSea(r, size, tall, one, spent)
                : kind == BardHoop ? StaffHoop(r, size, one, spent)
                : kind == BardGreatNote ? GreatNote(r, size, tall, (one & 1) != 0, spent)
                : kind == BardMoon ? SleepMoon(r, size, spent)
                : kind == BardRose ? BardRoseWindow(r, size, one, spent)
                : kind == BardDome ? SongDome(r, size, tall, one, spent)
                : kind == BardCurtain ? Curtain(r, size, tall, (one & 1) != 0, one >> 1, spent)
                : Lamp(r, size, tall, one);
            if (sunk == 0) return;
            // Coming up out of the floor: only its top is there yet.
            var up = new PixelImage(size, Math.Max(2, 2 * (tall * (8 - sunk) / 16)));
            for (int y = 0; y < up.Height; y++)
                for (int x = 0; x < size; x++) up[x, y] = image[x, y];
            image = up;
        }

        static bool BardGone(int x, int y, int spent, int salt) => spent > 0 && PixelNoise.Value(x / 4, y / 4, salt) * 0.7f + PixelNoise.Value(x, y, salt + 1) * 0.3f < 0.2f + 0.17f * (spent - 1);

        // ---- the organ ----

        // From the front, 256 wide: a tower of five great pipes in the middle, a flat of small ones to each side, a tower of
        // three beyond, and a wing. Of its kind: how many ranks sound (0 none, 1 the wings, 2 the flats too, 3 every pipe).
        static PixelImage Organ(Rgba[] r, int w, int h, int sounding, int spent)
        {
            var image = new PixelImage(w, h);
            var wood = Ramp5(FxRamp.Shade);
            var gold = Ramp5(FxRamp.Gold);
            float s = w / 256f, floor = h / s;
            void Box(float x0, float y0, float x1, float y1, Rgba[] of, float light, bool trim)
            {
                for (int y = Math.Max(0, (int)(y0 * s)); y < Math.Min(h, y1 * s); y++)
                    for (int x = Math.Max(0, (int)(x0 * s)); x < Math.Min(w, x1 * s); x++)
                    {
                        float v = (y / s - y0) / Math.Max(1, y1 - y0), grain = Noise((int)(x / 2), 3, 271) * 0.12f;
                        bool edge = trim && (y / s < y0 + 1.6f || y / s > y1 - 1.6f);
                        image[x, y] = edge ? gold[y / s < y0 + 1.6f ? 1 : 3] : Shade5(of, light + 0.25f * v + grain, x, y);
                    }
            }
            // One pipe: a cylinder of metal with an open top, its mouth cut low, a foot narrowing into the case.
            void Pipe(float middle, float wide, float top, float bottom, bool sounds)
            {
                float half = wide / 2, foot = Math.Max(8, wide * 1.3f), mouth = bottom - foot - wide * 0.5f;
                for (int y = (int)(top * s); y < Math.Min(h, bottom * s); y++)
                {
                    float at = y / s, now = at > bottom - foot ? half * (0.35f + 0.65f * (bottom - at) / foot) : half;
                    for (int x = (int)((middle - half) * s); x <= (int)((middle + half) * s); x++)
                    {
                        float u = ((x + 0.5f) / s - middle) / now;
                        if (Math.Abs(u) >= 1 || x < 0 || x >= w || y < 0) continue;
                        float dark = 0.34f + 0.62f * Math.Abs(u + 0.32f) + (sounds ? -0.2f : 0.16f) + 0.12f * (at - top) / (bottom - top);
                        if (at < top + 2.2f) dark = Math.Abs(u) < 0.7f && at > top + 0.8f ? 1f : 0.1f;
                        // The mouth: two lips drawn to a point over a slit; when it sounds the light stands in it.
                        float lip = mouth - at;
                        if (lip > 0 && lip < wide * 1.1f && Math.Abs(u) < 0.62f * (1 - lip / (wide * 1.1f)) + 0.1f) dark = sounds ? 0.12f : 0.72f;
                        if (at >= mouth && at < mouth + Math.Max(1.4f, wide * 0.28f) && Math.Abs(u) < 0.74f) dark = sounds ? 0 : 1;
                        image[x, y] = Shade5(r, Math.Clamp(dark, 0, 1), x, y);
                    }
                }
            }
            const float sill = 112;
            // The dark behind the pipes.
            for (int side = 0; side < 2; side++)
            {
                float F(float x) => side == 0 ? x : 256 - x;
                void Both(float x0, float y0, float x1, float y1, Rgba[] of, float light, bool trim) => Box(Math.Min(F(x0), F(x1)), y0, Math.Max(F(x0), F(x1)), y1, of, light, trim);
                Both(4, 78, 26, sill, wood, 0.86f, false);
                Both(24, 34, 64, sill, wood, 0.86f, false);
                Both(62, 62, 102, sill, wood, 0.86f, false);
                for (int i = 0; i < 3; i++) Pipe(F(9 + 6.5f * i), 6, 76 - 7 * i, sill + 2, sounding >= 1);
                for (int i = 0; i < 6; i++) Pipe(F(67 + 6.4f * i), 6, 44 + 14 * (float)Math.Sin((i + 0.5f) / 6 * Math.PI), sill + 2, sounding >= 2);
                Pipe(F(32), 11, 30, sill + 2, sounding >= 1);
                Pipe(F(56), 11, 30, sill + 2, sounding >= 1);
                Pipe(F(44), 13, 22, sill + 3, sounding >= 1);
                // Posts of the case, gold down their edge, and the cap of the tower: three steps and a ball.
                foreach (float x in new[] { 24.5f, 63.5f, 102f })
                {
                    Both(x - 1.8f, x < 100 ? 26 : 14, x + 1.8f, sill, wood, 0.35f, false);
                    Both(x - 0.6f, x < 100 ? 26 : 14, x + 0.6f, sill, gold, 0.35f, false);
                }
                Both(20, 20, 68, 25, wood, 0.3f, true);
                Both(26, 14, 62, 20, wood, 0.42f, true);
                Both(34, 9, 54, 14, wood, 0.5f, true);
                // The curl of a wing where the outer pipes end.
                for (int i = 0; i < 26; i++)
                {
                    double a = 0.3 + i * 0.13;
                    float far = 15 - 0.36f * i, cx = F(15), cy = 60;
                    for (int k = -1; k <= 1; k++) Soft(image, (int)((cx + (side == 0 ? 1 : -1) * (float)Math.Cos(a) * (far + k)) * s), (int)((cy - (float)Math.Sin(a) * (far + k)) * s), gold[k == 0 ? 1 : 3], 1);
                }
            }
            Box(100, 26, 156, sill, wood, 0.86f, false);
            for (int side = -1; side <= 1; side += 2)
            {
                Pipe(128 + 21 * side, 10, 34, sill + 2, sounding >= 3);
                Pipe(128 + 11 * side, 11, 25, sill + 3, sounding >= 3);
            }
            Pipe(128, 14, 15, sill + 5, sounding >= 3);
            Box(96, 12, 160, 17, wood, 0.28f, true);
            Box(104, 7, 152, 12, wood, 0.4f, true);
            Box(116, 3.4f, 140, 7, wood, 0.5f, true);
            // Its foot: the case, five gold lines along it like a staff, and the keys in the middle.
            Box(0, sill, 256, sill + 6, wood, 0.2f, true);
            Box(4, sill + 6, 252, floor, wood, 0.5f, false);
            for (int i = 0; i < 5; i++) Box(8, sill + 11 + 4.4f * i, 248, sill + 12.2f + 4.4f * i, gold, 0.5f, false);
            Box(98, sill + 3, 158, floor, wood, 0.34f, true);
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 24; k++) Box(103 + 2.1f * k, sill + 9 + 7 * row, 104.6f + 2.1f * k, sill + 13 + 7 * row, k % 7 == 1 || k % 7 == 4 ? wood : Ramp5(FxRamp.Holy), k % 7 == 1 || k % 7 == 4 ? 1 : 0.25f, false);
            var lit = sounding > 0 ? gold : wood;
            for (int y = 0; y < h; y++)
            {
                float left = y / (float)h < 0.8f ? 1 : 1 - (y / (float)h - 0.8f) / 0.2f;
                for (int x = 0; x < w; x++)
                {
                    if (image[x, y].A == 0) continue;
                    if (BardGone(x, y, spent, 272)) { image[x, y] = default; continue; }
                    // The outline burns as if the light were at its back.
                    if (y == 0 || image[x, y - 1].A == 0) image[x, y] = lit[sounding > 0 ? 0 : 1];
                    if (left < 1) image[x, y] = A(image[x, y], (int)(image[x, y].A * left));
                }
            }
            return image;
        }

        // ---- the bell ----

        // How wide the bell is by how far down it is (both in hundredths of its height).
        static float BardBellHalf(float v)
        {
            if (v < 0.1f) return 0.2f * (float)Math.Sqrt(Math.Max(0, 1 - (1 - v / 0.1f) * (1 - v / 0.1f))) + 0.06f;
            if (v < 0.62f) return 0.26f + 0.08f * (v - 0.1f) / 0.52f;
            float k = (v - 0.62f) / 0.38f;
            return 0.34f + 0.19f * k * k;
        }

        // Hung from its yoke and swung: five ways it leans (0 far left, 2 straight, 4 far right). Struck, it burns inside.
        static PixelImage GreatBell(Rgba[] r, int w, int h, int swing, bool struck, int spent)
        {
            var image = new PixelImage(w, h);
            var gold = Ramp5(FxRamp.Gold);
            float tall = h * 0.7f, px = w / 2f, py = h * 0.13f, tilt = (swing - 2) * 7 * (float)Math.PI / 180, cos = (float)Math.Cos(tilt), sin = (float)Math.Sin(tilt);
            // The clapper hangs behind the swing.
            float late = -tilt * 0.8f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float gx = x + 0.5f - px, gy = y + 0.5f - py, u = (gx * cos + gy * sin) / tall, v = (-gx * sin + gy * cos) / tall;
                    if (BardGone(x, y, spent, 274)) continue;
                    // The ears it hangs by, a ring of gold over the crown.
                    float ex = u, ey = v + 0.035f, ear = (float)Math.Sqrt(ex * ex * 0.8f + ey * ey);
                    if (v < 0.03f && ear < 0.105f && ear > 0.055f) { image[x, y] = gold[ear > 0.095f || ear < 0.063f ? 4 : u < 0 ? 1 : 3]; continue; }
                    float half = BardBellHalf(v), lip = 0.965f + 0.055f * (float)Math.Sqrt(Math.Max(0, 1 - u * u / 0.281f));
                    if (v >= 0 && v < lip && Math.Abs(u) < half)
                    {
                        // The open mouth: seen a little from below, a dark ellipse with the light in it.
                        float mx = u / 0.47f, my = (v - 0.985f) / 0.05f;
                        if (mx * mx + my * my < 1)
                        {
                            image[x, y] = struck ? Shade5(gold, 0.5f * (mx * mx + my * my), x, y) : r[4];
                            continue;
                        }
                        float n = u / half, dark = 0.5f + 0.42f * n + 0.35f * n * n - 0.14f * (float)Math.Exp(-(n + 0.45f) * (n + 0.45f) * 40) * 2.4f + 0.12f * v;
                        if (struck) dark -= 0.26f * (0.4f + v);
                        // Bands cast into it, and between them the five lines with their notes, bent round its waist.
                        float bend = v + 0.02f * n * n;
                        bool band = Math.Abs(bend - 0.15f) < 0.012f || Math.Abs(bend - 0.62f) < 0.012f || Math.Abs(bend - 0.8f) < 0.012f || bend > 0.93f;
                        float line = (bend - 0.3f) / 0.045f;
                        bool staff = line > -0.3f && line < 4.3f && Math.Abs(line - (float)Math.Round(line)) < 0.16f;
                        double round = Math.Asin(Math.Clamp(n, -1, 1)) / Math.PI * 7 + 20;
                        float along = (float)(round - Math.Floor(round)) - 0.5f;
                        int which = (int)Math.Floor(round);
                        float hx = along * 2.2f, hy = line - 1 - which % 3;
                        bool note = hx * hx * 5 + hy * hy < 0.62f && Math.Abs(n) < 0.9f || Math.Abs(hx - 0.42f) < 0.09f && hy < 0 && hy > -2.6f && Math.Abs(n) < 0.9f;
                        if (band || staff || note) image[x, y] = Shade5(gold, Math.Clamp(dark * 0.9f - (struck ? 0.2f : 0) + (staff && !note ? 0.18f : -0.05f), 0, 1), x, y);
                        else image[x, y] = Shade5(r, Math.Clamp(dark + 0.14f, 0, 1), x, y);
                        if (half - Math.Abs(u) < 1.6f / tall) image[x, y] = struck ? gold[0] : r[n < 0 ? 0 : 2];
                        continue;
                    }
                    // The clapper's ball under the lip.
                    float cx = (float)Math.Sin(late) * 0.3f, bx = u - cx, by = v - 1.04f;
                    if (bx * bx + by * by < 0.0042f) image[x, y] = Shade5(gold, 0.4f + 7 * (bx + by), x, y);
                    else if (v > 0.98f && v < 1.02f && Math.Abs(bx) < 0.013f) image[x, y] = gold[3];
                }
            }
            return image;
        }

        // ---- the staff ----

        // A string's light at a distance from its middle: a bright thread, its colour, and a glow falling away.
        static void Thread(PixelImage image, Rgba[] r, int x, int y, float off, float thick, int spent, bool lead, float shown)
        {
            float far = Math.Abs(off) / thick;
            if (far >= 4 || shown <= 0) return;
            if (far < 0.55f) { if (shown > 0.45f || Thin(x, y, shown * 2)) image[x, y] = r[Math.Min(4, (lead ? 0 : 1) + spent)]; }
            else if (far < 1) { if (shown > 0.45f || Thin(x, y, shown * 2)) image[x, y] = r[Math.Min(4, (lead ? 1 : 2) + spent)]; }
            else if (spent < 3 && image[x, y].A < 200) Soft(image, x, y, r[Math.Min(4, 2 + spent)], (0.62f - 0.16f * spent) * (1 - far / 4) * shown);
        }

        // Five strings the length of the screen, light lying between them. Its kind: see SeaRipples and the rest.
        static PixelImage StaffSea(Rgba[] r, int w, int h, int one, int spent)
        {
            var image = new PixelImage(w, h);
            int form = one & 24;
            float turn = (one & 7) / 8f * (float)Math.PI * 2, thick = Math.Max(0.9f, w / 300f) * (form == SeaStill ? 0.9f : 1.1f);
            var at = new float[5];
            for (int x = 0; x < w; x++)
            {
                float s = (x + 0.5f) / w, ends = form == SeaOpens ? Math.Min(1, (1 - s) * 3.5f) * Math.Min(1, s * 12) : Math.Min(1, Math.Min(s, 1 - s) * 5);
                float gap = form == SeaOpens ? h * (0.02f + 0.17f * s) : h * (form == SeaStill ? 0.17f : 0.13f);
                for (int k = 0; k < 5; k++)
                {
                    float wave = form == SeaStill ? 0.012f * (float)Math.Sin(s * 12 - turn)
                        : form == SeaJagged ? 0.2f * (Math.Abs(((s * 9 + (one & 7) * 0.37f + k * 0.08f) % 1 + 1) % 1 - 0.5f) * 4 - 1) * (0.6f + 0.4f * Noise((int)(s * 9), one & 7, 276))
                        : (form == SeaOpens ? 0.1f * s : 0.2f) * (float)Math.Sin(s * 11 - turn + k * 0.42f);
                    at[k] = h / 2f + (k - 2) * gap + wave * h;
                }
                for (int y = 0; y < h; y++)
                {
                    // The veil between the outer two.
                    float high = Math.Min(at[0], at[4]), low = Math.Max(at[0], at[4]);
                    if (y > high && y < low && spent < 3)
                    {
                        float inside = (y - high) / Math.Max(1, low - high);
                        Soft(image, x, y, Shade5(r, 0.45f + 0.18f * spent + 0.4f * Math.Abs(inside - 0.5f), x, y), (0.4f - 0.1f * spent) * ends);
                    }
                    for (int k = 0; k < 5; k++)
                    {
                        if (spent > 0 && Noise(x / 9, k, 277 + spent) < 0.2f * spent) continue;
                        Thread(image, r, x, y, y + 0.5f - at[k], thick, spent, (k & 1) == 0, ends);
                    }
                }
            }
            return image;
        }

        // One note painted flat: its head, its stem, its flag or the beam to a second.
        static void PaintNote(PixelImage image, Rgba[] r, float x, float y, float size, bool pair, int shade)
        {
            void Head(float cx, float cy)
            {
                for (int j = (int)(cy - size); j <= cy + size; j++)
                    for (int i = (int)(cx - size * 1.4f); i <= cx + size * 1.4f; i++)
                    {
                        float u = (i + 0.5f - cx) / (size * 1.25f), v = (j + 0.5f - cy) / (size * 0.92f) + u * 0.35f;
                        if (i >= 0 && j >= 0 && i < image.Width && j < image.Height && u * u + v * v < 1) image[i, j] = r[Math.Min(4, shade + (u + v < -0.35f ? 0 : u + v < 0.5f ? 1 : 2))];
                    }
            }
            void Bar(float x0, float y0, float x1, float y1, float thick)
            {
                float steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) * 2 + 1;
                for (int n = 0; n <= steps; n++)
                    for (float a = -thick / 2; a <= thick / 2; a += 0.5f)
                    {
                        int i = (int)(x0 + (x1 - x0) * n / steps + (Math.Abs(y1 - y0) > Math.Abs(x1 - x0) ? a : 0)), j = (int)(y0 + (y1 - y0) * n / steps + (Math.Abs(y1 - y0) > Math.Abs(x1 - x0) ? 0 : a));
                        if (i >= 0 && j >= 0 && i < image.Width && j < image.Height) image[i, j] = r[Math.Min(4, shade + 1)];
                    }
            }
            float up = size * 4.4f, stem = Math.Max(1, size * 0.36f), right = size * 1.05f;
            Head(x, y);
            Bar(x + right, y, x + right, y - up, stem);
            if (pair)
            {
                float wide = size * 3.6f;
                Head(x + wide, y - size * 0.7f);
                Bar(x + wide + right, y - size * 0.7f, x + wide + right, y - up - size * 0.7f, stem);
                Bar(x + right, y - up + size * 0.3f, x + wide + right, y - up - size * 0.4f, size * 0.95f);
            }
            else
            {
                Bar(x + right, y - up, x + right + size * 1.5f, y - up + size * 1.5f, size * 0.7f);
                Bar(x + right + size * 1.5f, y - up + size * 1.5f, x + right + size * 1.3f, y - up + size * 3f, size * 0.45f);
            }
        }

        // The staff closed on itself, size its diameter. Its kind: see HoopPlain and the rest.
        static PixelImage StaffHoop(Rgba[] r, int size, int one, int spent)
        {
            var image = new PixelImage(size, size);
            int form = one & 28, step = one & 3;
            float R = size / 2f, gap = Math.Max(2.6f, R * (form == HoopCalm ? 0.1f : 0.078f)), swell = form == HoopCalm ? 0.4f : form == HoopJagged ? gap * 0.95f : gap * 0.7f, thick = Math.Max(0.75f, Math.Min(1.7f, size / 190f));
            int waves = form == HoopJagged ? 14 : 9;
            float outer = R - swell - 2 - (form == HoopNotes ? gap * 1.2f : 0);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - R, v = y + 0.5f - R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far > R || far < outer - 4 * gap - swell - 6) continue;
                    double angle = Math.Atan2(v, u);
                    float Wave(int k)
                    {
                        double at = angle * waves - step * Math.PI / 2 + k * 0.5;
                        if (form != HoopJagged) return (float)Math.Sin(at);
                        double saw = at / (Math.PI * 2);
                        saw -= Math.Floor(saw);
                        return (float)(Math.Abs(saw - 0.5) * 4 - 1);
                    }
                    float first = outer + swell * Wave(0), last = outer - 4 * gap + swell * Wave(4);
                    if (far < first && far > last && spent < 3)
                    {
                        float inside = (first - far) / Math.Max(1, first - last);
                        Soft(image, x, y, Shade5(r, 0.35f + 0.2f * spent + 0.5f * inside, x, y), (form == HoopCalm ? 0.3f : 0.55f) * (1 - 0.6f * inside) * (1 - 0.28f * spent));
                    }
                    for (int k = 0; k < 5; k++)
                    {
                        if (spent > 0 && Noise((int)((angle + 4) * R / 11), k, 279 + spent) < 0.2f * spent) continue;
                        Thread(image, r, x, y, far - (outer - k * gap + swell * Wave(k)), k == 0 ? thick * 1.25f : thick, spent, k == 0, 1);
                    }
                }
            }
            if (form == HoopNotes && spent < 3)
            {
                int count = Math.Clamp(size / 26, 6, 14);
                float head = Math.Clamp(size / 62f, 2, 5.5f);
                for (int i = 0; i < count; i++)
                {
                    double a = (i + 0.25 * step + 0.4 * Noise(i, 1, 283)) / count * Math.PI * 2;
                    float away = outer - gap * (1 + i * 2 % 3), nx = R + (float)Math.Cos(a) * away, ny = R + (float)Math.Sin(a) * away + head * 2;
                    PaintNote(image, r, Math.Clamp(nx, head * 2, size - head * 6), Math.Clamp(ny, head * 6, size - head * 2), head, i % 3 == 1, spent);
                }
            }
            return image;
        }

        // A note as tall as a man, round and lit, its outline burning.
        static PixelImage GreatNote(Rgba[] r, int w, int h, bool pair, int spent)
        {
            var one = new FxSculpture(w / 100f);
            if (pair)
            {
                one.Limb(17, 92, 12, 27, 87, 12, 4).Limb(66, 80, 12, 76, 75, 12, 4);
                one.Limb(36, 88, 3.6f, 36, 26, 3.6f, 0, 0.1f).Limb(85, 76, 3.6f, 85, 14, 3.6f, 0, 0.1f);
                one.Plate(3, 0.72f, 32.4f, 18, 88.6f, 4, 88.6f, 20, 32.4f, 34).Plate(3, 0.5f, 32.4f, 40, 88.6f, 26, 88.6f, 34, 32.4f, 48);
            }
            else
            {
                one.Limb(30, 90, 14, 43, 84, 14, 4).Limb(54, 86, 4, 54, 10, 4, 0, 0.1f);
                one.Limb(55, 12, 5.5f, 68, 32, 6.5f, 2, 0.12f).Limb(68, 32, 6.5f, 77, 46, 5, 2, 0.05f).Limb(77, 46, 5, 74, 64, 1.5f, 2);
            }
            return one.Draw(r, w, h, 1, 1, 0.24f * spent, 1);
        }

        // ---- the rest ----

        // The thin moon, its dark side a breath of light, a glow round all of it.
        static PixelImage SleepMoon(Rgba[] r, int size, int spent)
        {
            var image = new PixelImage(size, size);
            float R = size * 0.31f, middle = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - middle) / R, v = (y + 0.5f - middle) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far < 1)
                    {
                        float hu = u - 0.42f, hv = v + 0.24f, bite = (float)Math.Sqrt(hu * hu + hv * hv) / 0.86f;
                        if (bite > 1)
                        {
                            if (BardGone(x, y, spent, 285)) continue;
                            float crater = PixelNoise.Value(x / 5, y / 5, 286) > 0.72f ? 0.16f : 0;
                            image[x, y] = Shade5(r, Math.Clamp(0.62f - 1.5f * (bite - 1) + 0.35f * (v - u * 0.4f) * 0.5f + crater, 0, 0.95f), x, y);
                            if (far > 1 - 1.4f / R) image[x, y] = r[0];
                        }
                        else Soft(image, x, y, r[4], 0.2f - 0.05f * spent);
                    }
                    else
                    {
                        float glow = 1 - (far - 1) / (middle / R - 1);
                        if (glow > 0) Soft(image, x, y, Shade5(r, 0.95f - 0.4f * glow, x, y), 0.72f * glow * glow * (1 - 0.25f * spent) * (u - v < 1.4f ? 1 : 0.7f));
                    }
                }
            }
            return image;
        }

        // A rose window thrown on the floor by a light: twelve petals of glass, twelve lights between their tips, a wheel at
        // the heart. Its kind: turned by half a petal or not.
        static PixelImage BardRoseWindow(Rgba[] r, int size, int one, int spent)
        {
            var image = new PixelImage(size, size);
            var other = Ramp5(FxRamp.Violet);
            var third = Ramp5(FxRamp.Dawn);
            float R = size / 2f - 1, lead = Math.Max(0.9f, size / 240f) / R;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - size / 2f) / R, v = (y + 0.5f - size / 2f) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    double turn = Math.Atan2(v, u) / (Math.PI * 2) * 12 + 24 + 0.5 * (one & 1);
                    int petal = (int)Math.Floor(turn);
                    float side = (float)(turn - petal) - 0.5f, width = far * (float)Math.PI * 2 / 12;
                    if (spent > 0 && Noise(petal * 7 + (int)(far * 6), one, 287) < 0.24f * spent) continue;
                    // How near the lead between two panes is.
                    float edge = Math.Abs(far - 0.985f);
                    Rgba[] glass;
                    float pale;
                    if (far > 0.9f) { glass = r; pale = 0.5f; edge = Math.Min(edge, Math.Abs(far - 0.9f)); }
                    else if (far < 0.2f)
                    {
                        glass = r;
                        pale = far * 2;
                        edge = Math.Min(Math.Abs(far - 0.2f), far > 0.08f ? Math.Min(Math.Abs(far - 0.08f), Math.Abs(side) < 0.5f ? (0.5f - Math.Abs(side)) * width : 1) : 1);
                    }
                    else
                    {
                        // A petal: narrow at the wheel, round at its end; the round lights sit between.
                        float at = (far - 0.2f) / 0.55f, open = at < 0.72f ? 0.5f * (0.72f + 0.28f * at / 0.72f) : 0.5f * (float)Math.Sqrt(Math.Max(0, 1 - (at - 0.72f) * (at - 0.72f) / 0.0784f));
                        float inside = (open - Math.Abs(side)) * width;
                        double next = turn + 0.5;
                        float gap = (float)(next - Math.Floor(next)) - 0.5f, cx = gap * width, cy = far - 0.8f, round = 0.082f - (float)Math.Sqrt(cx * cx + cy * cy);
                        if (at < 1 && inside > 0) { glass = (petal & 1) == 0 ? r : other; pale = 0.2f + 0.6f * at; edge = Math.Min(edge, inside); if (Math.Abs(far - 0.47f) < 0.02f) edge = Math.Min(edge, Math.Abs(far - 0.47f)); }
                        else if (round > 0) { glass = third; pale = 0.25f; edge = Math.Min(edge, round); }
                        else { glass = other; pale = 0.85f; edge = Math.Min(edge, Math.Min(Math.Abs(inside), Math.Abs(round))); }
                    }
                    if (edge < lead) image[x, y] = r[Math.Min(4, 1 + spent)];
                    else if (spent < 3) Soft(image, x, y, Shade5(glass, Math.Clamp(pale + 0.15f * spent, 0, 1), x, y), (0.72f - 0.4f * pale) * (1 - 0.25f * spent) + 0.12f);
                }
            }
            return image;
        }

        // A dome of song over everyone, from the front: five hoops and the ribs between, faint in the middle, bright at the skin.
        static PixelImage SongDome(Rgba[] r, int w, int h, int one, int spent)
        {
            var image = new PixelImage(w, h);
            float half = w / 2f - 1, lead = Math.Max(1, w / 130f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // A half ball whose foot is an ellipse on the floor.
                    float u = (x + 0.5f - w / 2f) / half, foot = h - half * 0.2f, v = (foot - y - 0.5f) / (foot - 1);
                    float far = v >= 0 ? u * u + v * v : u * u + (y + 0.5f - foot) * (y + 0.5f - foot) / (half * half * 0.04f);
                    if (far >= 1 || BardGone(x, y, spent, 289)) continue;
                    float skin = (float)Math.Sqrt(far), depth = (float)Math.Sqrt(Math.Max(0, 1 - far));
                    // Where on the ball this is: how high, and how far round.
                    float high = v + 0.2f * depth, across = u / Math.Max(0.05f, (float)Math.Sqrt(Math.Max(0.003f, 1 - Math.Min(1, v * v))));
                    float round = (float)Math.Asin(Math.Clamp(across, -1, 1)) / (float)Math.PI * 8 + (one & 3) * 0.25f + 8, rib = Math.Abs(round - (float)Math.Round(round)) * half * 0.36f;
                    float hoop = high * 5.6f + 0.05f * (float)Math.Sin(across * 9 + one), ring = Math.Abs(hoop - (float)Math.Round(hoop)) * h / 5.6f;
                    if ((1 - skin) * half < lead * 1.4f) image[x, y] = r[spent == 0 ? 0 : 1];
                    else if (ring < lead * 0.7f) image[x, y] = r[Math.Min(4, 1 + spent)];
                    else if (rib < lead * 0.55f && v > 0) image[x, y] = A(r[Math.Min(4, 2 + spent)], 200);
                    else Soft(image, x, y, Shade5(r, 0.75f - 0.55f * skin * skin, x, y), (0.16f + 0.62f * skin * skin * skin) * (1 - 0.25f * spent) + (ring < lead * 2 ? 0.2f : 0));
                }
            }
            return image;
        }

        // One side of a stage's curtain, twice as tall as wide: heavy folds, a fringe of gold. Its kind: whether it is the
        // right one, + how far it is gathered (0 to 3) * 2.
        static PixelImage Curtain(Rgba[] r, int w, int h, bool right, int gathered, int spent)
        {
            var image = new PixelImage(w, h);
            var gold = Ramp5(FxRamp.Gold);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h, tie = 0.62f, wide = 1 - 0.13f * gathered * (float)Math.Exp(-(v - tie) * (v - tie) * 14) * 2 - 0.06f * gathered;
                float edge = w * wide, folds = 5 + gathered;
                for (int i = 0; i < edge; i++)
                {
                    float s = i / edge, wave = (float)Math.Sin(s * folds * Math.PI * 2 + 0.7f * (float)Math.Sin(v * 5 + s * 4));
                    int x = right ? w - 1 - i : i;
                    // Its foot hangs in scallops.
                    if (y > h - 5 - 4 * wave) continue;
                    if (BardGone(x, y, spent, 291)) continue;
                    float dark = 0.62f - 0.36f * wave + 0.12f * v;
                    bool fringe = y > h - 15 - 4 * wave || edge - i < 4, cord = gathered > 1 && Math.Abs(v - tie) < 0.014f;
                    image[x, y] = Shade5(fringe || cord ? gold : r, Math.Clamp(fringe ? dark * 0.8f + (x & 1) * 0.2f : dark, 0, 1), x, y);
                }
            }
            return image;
        }

        // A stage lamp's cone from above, its foot a pool on the floor: leaning left (0), straight (1) or right (2).
        static PixelImage Lamp(Rgba[] r, int w, int h, int lean)
        {
            var image = new PixelImage(w, h);
            float pool = w * 0.36f, foot = h - pool * 0.36f - 1, top = w / 2f + ((lean % 3) - 1) * w * 0.44f, down = w / 2f - ((lean % 3) - 1) * w * 0.12f;
            for (int y = 0; y < h; y++)
            {
                float v = Math.Min(1, y / foot), middle = top + (down - top) * v, half = 3 + (pool - 3) * v;
                for (int x = 0; x < w; x++)
                {
                    float off = x + 0.5f - middle, py = (y + 0.5f - foot) / (pool * 0.36f), px = (x + 0.5f - down) / pool, on = px * px + py * py;
                    float level = 0;
                    if (y < foot && Math.Abs(off) < half) level = (0.75f - 0.3f * v) * (1 - (float)Math.Pow(Math.Abs(off) / half, 3)) + 0.1f * Noise((int)(off / half * 9 + 20), 1, 293);
                    if (on < 1) level = Math.Max(level, 0.95f - 0.35f * on);
                    if (level > 0) Soft(image, x, y, Shade5(r, on < 1 ? 0.15f + 0.45f * on : 0.3f + 0.45f * Math.Abs(off) / half, x, y), level);
                }
            }
            return image;
        }
    }
}

using System;

namespace Game.Client
{
    // The warrior's great shapes (Docs/PlayerMotion.md 4): a fortress in four parts, the knight who is lord of it, his
    // sword and his shield, a wave with six straight sides, the crest ruled on the floor, slabs of the floor, a cut as wide
    // as a gate. All of it iron and stone with a gold edge: straight sides and weight, never a halo or a feather.
    static partial class SkillFxArt
    {
        // Frames: which shape and which of its kind, + how far broken (0 whole to 3) * 8, + how much of it has not yet risen
        // (0 all up to 7) * 32. Size is always the width of the picture.
        public const int WarTower = 0, WarKeep = 1, WarWall = 2, WarGate = 3, WarKnight = 256, WarSword = 512, WarShield = 768, WarWave = 1024, WarCrest = 1280, WarSlab = 1536, WarCleave = 1792;

        // The knight: his sword stood point down before him, held up to the sky, or laid out to the side (+4: to the left).
        public const int KnightGuards = 0, KnightRaises = 1, KnightPoints = 2;

        public static int WarFrame(int kind, int worn, int sunk = 0) => kind + 8 * Math.Clamp(worn, 0, 3) + 32 * Math.Clamp(sunk, 0, 7);

        // The knight's picture has room in it for his sword: how wide it must be for him to be this wide.
        public static int KnightWide(int pose, float wide) => Wide(pose == KnightPoints ? wide * 330 / 224 : wide);

        // How tall a shape is at a width, all of it up: what stands on the floor is put half of it above.
        public static int WarHeight(int kind, int width)
        {
            float share = kind < 256 ? (kind & 3) == WarTower ? 2.4f : (kind & 3) == WarKeep ? 2.6f : (kind & 3) == WarWall ? 0.62f : 1.04f
                : kind < WarSword ? (kind & 3) == KnightRaises ? 1.24f : (kind & 3) == KnightPoints ? 0.6f : 0.86f : kind < WarShield ? 2.1f : kind < WarWave ? 1.16f : kind < WarSlab ? WarLie : kind < WarCleave ? 1.25f : 1;
            return 2 * (int)(width * share / 2);
        }

        const float WarLie = 0.86f;

        static partial void WarriorArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            if ((frame & ~255) == WarKnight && WarPainted)
            {
                image = WarPaintedKnight(r, size, frame & 3, (frame & 4) != 0, frame >> 3 & 3, frame >> 5 & 7);
                return;
            }
            int kind = frame & ~255, one = frame & 7, worn = frame >> 3 & 3, sunk = frame >> 5 & 7, height = WarHeight(kind + one, size);
            image = kind == 0 ? Castle(r, size, height, one, worn)
                : kind == WarKnight ? Knight(r, size, height, one & 3, (one & 4) != 0, worn)
                : kind == WarSword ? GreatSword(r, size, height, worn)
                : kind == WarShield ? GreatShield(r, size, height, worn)
                : kind == WarWave ? SixWave(r, size, height, worn)
                : kind == WarCrest ? Crest(r, size, height, worn)
                : kind == WarSlab ? Slab(r, size, height, one, worn)
                : Cleave(r, size, worn);
            if (sunk == 0) return;
            // Coming up out of the floor: only its top is there yet.
            var up = new PixelImage(size, Math.Max(2, 2 * (height * (8 - sunk) / 16)));
            for (int y = 0; y < up.Height; y++)
                for (int x = 0; x < size; x++) up[x, y] = image[x, y];
            image = up;
        }

        // ---- the fortress ----

        // One part of it, from the front. The stones it is laid of are what it comes apart into.
        static PixelImage Castle(Rgba[] r, int w, int h, int part, int worn)
        {
            var image = new PixelImage(w, h);
            var gold = Ramp5(FxRamp.Gold);
            float s = w / (part == WarTower || part == WarKeep ? 48f : part == WarWall ? 96f : 112f);
            int I(float v) => (int)Math.Round(v * s);
            if (part == WarWall)
            {
                Masonry(image, r, 0, I(12), w, h, false, 0.02f);
                Merlons(image, r, 0, w, I(12), Math.Max(4, I(9)), Math.Max(3, I(7)), I(10));
                for (int i = 0; i < 3; i++) Slit(image, gold, I(18 + 30 * i), I(26), Math.Max(2, I(3)), I(12));
            }
            else if (part == WarTower)
            {
                Masonry(image, r, I(6), I(26), w - I(6), h, true, 0);
                Masonry(image, r, I(1), I(13), w - I(1), I(27), true, -0.12f);
                Merlons(image, r, I(1), w - I(1), I(13), Math.Max(4, I(8)), Math.Max(2, I(5)), I(10));
                Slit(image, gold, w / 2 - I(1.5f), I(38), Math.Max(2, I(4)), I(14));
                Slit(image, gold, w / 2 - I(1.5f), I(72), Math.Max(2, I(4)), I(12));
                Banner(image, gold, r, w / 2 - I(8), I(54), I(16), I(16), 1);
            }
            else if (part == WarKeep)
            {
                Masonry(image, r, I(8), I(56), w - I(8), h, true, 0);
                Masonry(image, r, I(3), I(46), w - I(3), I(57), true, -0.12f);
                // Its roof: a steep cone of gold plates, a ball at the point.
                for (int y = I(5); y < I(47); y++)
                {
                    float k = (y - I(5)) / (float)Math.Max(1, I(42)), half = (w / 2f - 1) * k;
                    for (int x = (int)(w / 2f - half); x < w / 2f + half; x++)
                    {
                        if (x < 0 || x >= w) continue;
                        float u = (x + 0.5f - w / 2f + half) / Math.Max(1, 2 * half);
                        bool row = (y - I(5)) % Math.Max(3, I(6)) == 0;
                        image[x, y] = Shade5(gold, 0.2f + 0.95f * Math.Abs(u - 0.3f) + (row ? 0.25f : 0), x, y);
                    }
                }
                Masonry(image, gold, w / 2 - Math.Max(1, I(2)), I(1), w / 2 + Math.Max(1, I(2)), I(6), true, -0.2f);
                Slit(image, gold, w / 2 - I(2), I(66), Math.Max(2, I(5)), I(15));
                Slit(image, gold, w / 2 - I(2), I(94), Math.Max(2, I(5)), I(12));
            }
            else
            {
                // The gate: two half towers and a wall between them, the arch full of light behind its bars, his shield over it.
                Masonry(image, r, I(24), I(26), I(88), h, false, 0.06f);
                Merlons(image, r, I(28), I(84), I(26), Math.Max(4, I(8)), Math.Max(3, I(6)), I(9));
                for (int side = 0; side < 2; side++)
                {
                    int x0 = side == 0 ? I(3) : I(79);
                    Masonry(image, r, x0, I(18), x0 + I(30), h, true, -0.02f);
                    Masonry(image, r, x0 - I(3), I(11), x0 + I(33), I(22), true, -0.14f);
                    Merlons(image, r, x0 - I(3), x0 + I(33), I(11), Math.Max(4, I(7)), Math.Max(2, I(5)), I(9));
                    Slit(image, gold, x0 + I(13), I(34), Math.Max(2, I(4)), I(13));
                    Slit(image, gold, x0 + I(13), I(66), Math.Max(2, I(4)), I(11));
                }
                float cx = w / 2f, arch = I(17), top = h - I(46);
                for (int y = (int)(top - arch); y < h; y++)
                    for (int x = (int)(cx - arch - I(3)); x < cx + arch + I(3); x++)
                    {
                        float u = x + 0.5f - cx, v = Math.Min(0, y + 0.5f - top), far = (float)Math.Sqrt(u * u + v * v);
                        if (y < 0 || far > arch + I(3)) continue;
                        bool bar = Math.Abs(u) % Math.Max(4, I(7)) < Math.Max(1, I(1.6f)) || (y - (int)top) % Math.Max(5, I(9)) == 0;
                        image[x, y] = far > arch ? gold[far > arch + I(3) - 1 ? 1 : 2] : bar ? r[4] : Shade5(gold, 0.1f + 0.75f * (h - y) / (h - top + arch), x, y);
                    }
                var crest = GreatShield(r, 2 * Math.Max(6, I(12)), WarHeight(WarShield, 2 * Math.Max(6, I(12))), 0);
                Lay(image, crest, (int)cx - crest.Width / 2, I(33));
            }
            Burn(image, gold);
            Break(image, gold, worn, Math.Max(4, I(8)), Math.Max(3, I(6)));
            // The floor's own dark creeps up its foot.
            for (int y = Math.Max(0, h - 6); y < h; y++)
                for (int x = 0; x < w; x++) if (image[x, y].A > 0) image[x, y] = Fade(image[x, y], (h - y) / 7f);
            return image;
        }

        static Rgba Fade(Rgba c, float k) => new Rgba(c.R, c.G, c.B, (byte)Math.Clamp(c.A * k, 0, 255));

        static void Lay(PixelImage under, PixelImage over, int left, int top)
        {
            for (int y = 0; y < over.Height; y++)
                for (int x = 0; x < over.Width; x++)
                {
                    int px = left + x, py = top + y;
                    if (over[x, y].A > 127 && px >= 0 && py >= 0 && px < under.Width && py < under.Height) under[px, py] = over[x, y];
                }
        }

        // A face of dressed stone, flat or round.
        static void Masonry(PixelImage image, Rgba[] r, int x0, int y0, int x1, int y1, bool round, float dim)
        {
            int row = 6, brick = 11;
            for (int y = Math.Max(0, y0); y < Math.Min(image.Height, y1); y++)
                for (int x = Math.Max(0, x0); x < Math.Min(image.Width, x1); x++)
                {
                    float u = (x + 0.5f - x0) / (x1 - x0);
                    int course = (y - y0) / row, along = x + (course % 2) * (brick / 2), stone = along / brick;
                    bool joint = (y - y0) % row == row - 1 || along % brick == brick - 1, lip = (y - y0) % row == 0;
                    float shade = (round ? 0.36f + 0.78f * Math.Abs(u - 0.27f) : 0.5f) + dim + 0.2f * (y - y0) / Math.Max(1, y1 - y0) + 0.16f * (Noise(stone, course, 271) - 0.5f);
                    image[x, y] = Shade5(r, shade + (joint ? 0.24f : lip ? -0.12f : 0), x, y);
                }
        }

        static void Merlons(PixelImage image, Rgba[] r, int x0, int x1, int foot, int wide, int gap, int high)
        {
            int count = Math.Max(2, (x1 - x0 + gap) / (wide + gap));
            for (int i = 0; i < count; i++)
            {
                int left = x0 + (int)Math.Round(i * (x1 - x0 - wide) / (float)(count - 1));
                for (int y = Math.Max(0, foot - high); y < foot; y++)
                    for (int x = Math.Max(0, left); x < Math.Min(x1, left + wide); x++)
                        image[x, y] = Shade5(r, 0.34f + 0.3f * (x - left) / wide + 0.25f * (i / (float)count - 0.3f), x, y);
            }
        }

        // A window with the light on inside.
        static void Slit(PixelImage image, Rgba[] gold, int left, int top, int wide, int high)
        {
            for (int y = top - 1; y <= top + high; y++)
                for (int x = left - 1; x <= left + wide; x++)
                {
                    if (x < 0 || y < 0 || x >= image.Width || y >= image.Height) continue;
                    bool rim = x < left || x == left + wide || y < top || y == top + high;
                    image[x, y] = rim ? gold[3] : gold[y < top + high / 2 ? 0 : 1];
                }
        }

        // A cloth hung down a wall, his shield's cross on it.
        static void Banner(PixelImage image, Rgba[] gold, Rgba[] steel, int left, int top, int wide, int high, int point)
        {
            for (int y = 0; y < high + wide / 2 * point; y++)
                for (int x = 0; x < wide; x++)
                {
                    if (y >= high && Math.Abs(x + 0.5f - wide / 2f) < y - high + 0.5f) continue;
                    int px = left + x, py = top + y;
                    if (px < 0 || py < 0 || px >= image.Width || py >= image.Height) continue;
                    bool cross = Math.Abs(x + 0.5f - wide / 2f) < wide * 0.13f || Math.Abs(y - high * 0.4f) < wide * 0.13f;
                    image[px, py] = x == 0 || x == wide - 1 || y == 0 ? gold[1] : cross ? steel[1] : gold[3];
                }
        }

        // The outline of a thing burns, brightest on its upper left.
        static void Burn(PixelImage image, Rgba[] gold)
        {
            int w = image.Width, h = image.Height;
            var edge = new System.Collections.Generic.List<(int, int, int)>();
            bool Clear(int x, int y) => x < 0 || y < 0 || x >= w || y >= h && false || y < h && image[x, y].A == 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (image[x, y].A == 0) continue;
                    if (Clear(x, y - 1) || Clear(x - 1, y)) edge.Add((x, y, 1));
                    else if (Clear(x + 1, y)) edge.Add((x, y, 2));
                }
            foreach (var (x, y, k) in edge) image[x, y] = gold[k];
        }

        // Coming apart: seams of light first, then the stones gone one by one.
        static void Break(PixelImage image, Rgba[] gold, int worn, int wide, int high)
        {
            if (worn <= 0) return;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (image[x, y].A == 0) continue;
                    int course = y / high, along = x + (course & 1) * wide / 2, stone = along / wide;
                    float gone = Noise(stone, course, 272) * 0.7f + Noise(stone / 2, course / 2, 273) * 0.3f;
                    if (gone < (worn - 1) * 0.36f) image[x, y] = default;
                    else if ((y % high == 0 || along % wide == 0) && gone < worn * 0.36f) image[x, y] = gold[worn == 1 ? 0 : 1];
                }
        }

        // ---- the knight ----

        // From the waist up, in a room 224 wide: a great helm with a crest, shoulders like gate towers, a cape.
        static PixelImage Knight(Rgba[] r, int width, int height, int pose, bool left, int worn)
        {
            const float M = 112;
            var gold = Ramp5(FxRamp.Gold);
            var body = new FxSculpture(width / (pose == KnightPoints ? 330f : 224f)).At(pose == KnightPoints ? 53 : 0, pose == KnightRaises ? 84 : 0);
            float F(float x) => left ? 2 * M - x : x;
            FxSculpture Limb(float x0, float y0, float r0, float x1, float y1, float r1, float z, float light = 0) => body.Limb(F(x0), y0, r0, F(x1), y1, r1, z, light);
            FxSculpture Plate(float z, float light, params float[] xy)
            {
                for (int i = 0; i < xy.Length; i += 2) xy[i] = F(xy[i]);
                return body.Plate(z, light, xy);
            }
            // The cape, hung from the shoulders and blown out below in straight folds.
            body.Of(gold);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) / 3f;
                body.Limb(M + a * 40, 88, 14, M + a * 78, 188, 17, -40, i % 2 == 0 ? -0.34f : -0.2f);
            }
            body.Of(null);
            // The trunk: gorget, breastplate with a ridge down it, the plates of the belly.
            body.Limb(M, 84, 17, M, 92, 20, -4, -0.05f);
            body.Pair(M, 96, 112, 25, 100, 138, 19, 0);
            body.PlatePair(M, 21, 0.62f, M, 94, M - 5, 100, M - 4, 142, M, 146);
            for (int i = 0; i < 3; i++) body.Limb(94 + i, 152 + i * 11, 8, 130 - i, 152 + i * 11, 8, 6 - i * 2, -0.08f);
            body.Of(gold).Limb(80, 149, 3, 144, 149, 3, 24, 0.1f).Of(null);
            // The pauldrons: three plates each, a gold lip on every one.
            for (int k = 2; k >= 0; k--)
            {
                body.Of(gold).Pair(M, 62 - k * 6, 95 + k * 11, 22 - k * 2, 58 - k * 6, 97 + k * 11, 21 - k * 2, 9 - k * 3, 0.15f).Of(null);
                body.Pair(M, 63 - k * 6, 92.5f + k * 11, 21.5f - k * 2, 59 - k * 6, 94.5f + k * 11, 20.5f - k * 2, 11 - k * 3, 0.04f);
            }
            // The helm: a great helm, flat on top, a gold cross for its face with the light of the eyes in it, a crest standing up.
            body.Of(gold);
            for (int k = 0; k < 4; k++)
            {
                float px = M, py = 31;
                for (int i = 1; i <= 9; i++)
                {
                    float u = i / 9f, x = M + 6 - (50 + 4 * k) * u * u - 10 * u, y = 31 - (24 - 4 * k) * (float)Math.Sin(Math.PI * Math.Min(1, u * 1.15f) * 0.72f) + 9 * k * u * u;
                    Limb(px, py, 7.5f - 4f * (i - 1) / 9f, x, y, 7.5f - 4f * u, 4 - k * 2, k % 2 == 0 ? 0.1f : -0.14f);
                    px = x;
                    py = y;
                }
            }
            body.Of(null);
            body.Limb(M, 50, 20, M, 68, 18.5f, 24).Limb(M, 74, 15, M, 80, 9, 22, -0.1f);
            body.Of(gold).Plate(48, 0.8f, M - 2.6f, 33, M + 2.6f, 33, M + 2.2f, 88, M - 2.2f, 88).PlatePair(M, 47, 0.62f, M, 54, 92.5f, 52, 93, 64, M, 66).Of(null);
            body.PlatePair(M, 49, -0.2f, 109, 57.5f, 95, 56, 95.5f, 61.5f, 109, 62.5f);
            body.Of(gold).PlatePair(M, 50, 1.1f, 107, 58.5f, 98, 57.5f, 99, 60.5f, 106, 61.5f).Of(null);
            for (int i = 0; i < 3; i++) body.PlatePair(M, 48, -0.2f, 107 - i * 4, 70, 105.4f - i * 4, 70, 105.4f - i * 4, 79 - i, 107 - i * 4, 80 - i);

            // His blade, from the hilt h to where it points: two faces, one lit and one not.
            void Blade(float hx, float hy, float px, float py, float z)
            {
                float ax = px - hx, ay = py - hy, long_ = (float)Math.Sqrt(ax * ax + ay * ay), nx = -ay / long_, ny = ax / long_;
                ax /= long_;
                ay /= long_;
                const float half = 9;
                float tip = 17;
                Plate(z, 0.98f, hx, hy, hx + nx * half, hy + ny * half, px - ax * tip + nx * half * 0.8f, py - ay * tip + ny * half * 0.8f, px, py);
                Plate(z, 0.5f, hx, hy, hx - nx * half, hy - ny * half, px - ax * tip - nx * half * 0.8f, py - ay * tip - ny * half * 0.8f, px, py);
                body.Of(gold);
                Limb(hx + nx * 27, hy + ny * 27, 4.2f, hx - nx * 27, hy - ny * 27, 4.2f, z + 3, 0.2f);
                Limb(hx + nx * 27, hy + ny * 27, 6, hx + nx * 27, hy + ny * 27, 6, z + 4, 0.25f);
                Limb(hx - nx * 27, hy - ny * 27, 6, hx - nx * 27, hy - ny * 27, 6, z + 4, 0.25f);
                Limb(hx, hy, 7.5f, hx, hy, 7.5f, z + 5, 0.35f);
                Limb(hx - ax * 4, hy - ay * 4, 3.4f, hx - ax * 28, hy - ay * 28, 3.4f, z - 3, -0.2f);
                Limb(hx - ax * 32, hy - ay * 32, 6.5f, hx - ax * 32, hy - ay * 32, 6.5f, z + 2, 0.3f);
                body.Of(null);
            }
            void Arm(float ex, float ey, float gx, float gy, float z, bool near)
            {
                float sx = near ? 54 : 2 * M - 54;
                Limb(sx, 106, 15, ex, ey, 12, z - 8);
                Limb(ex, ey, 13, ex, ey, 13, z - 4, 0.1f);
                Limb(ex, ey, 12, gx, gy, 9.5f, z);
                Limb(ex + (gx - ex) * 0.55f, ey + (gy - ey) * 0.55f, 12.5f, ex + (gx - ex) * 0.7f, ey + (gy - ey) * 0.7f, 12, z + 1, 0.05f);
                Limb(gx, gy, 11, gx, gy, 11, z + 12, 0.12f);
            }
            switch (pose)
            {
                case KnightGuards:
                    Blade(M, 126, M, 191, 34);
                    Arm(42, 138, 104, 104, 34, true);
                    Arm(182, 138, 120, 100, 32, false);
                    break;
                case KnightRaises:
                    Blade(178, 40, 190, -80, 20);
                    Arm(192, 92, 176, 58, 14, false);
                    Arm(36, 138, 60, 150, 20, true);
                    break;
                default:
                    Blade(176, 120, 274, 136, 40);
                    Arm(188, 100, 160, 120, 38, false);
                    Arm(48, 140, 136, 128, 36, true);
                    break;
            }
            // His shield on the arm that does not strike.
            if (pose == KnightRaises)
            {
                body.Of(gold);
                Plate(44, 0.5f, 26, 112, 90, 112, 90, 152, 58, 186, 26, 152);
                body.Of(null);
                Plate(45, 0.7f, 30, 116, 58, 116, 58, 180, 30, 150);
                Plate(45, 0.42f, 58, 116, 86, 116, 86, 150, 58, 180);
                body.Of(gold);
                Plate(46, 0.9f, 54, 116, 62, 116, 62, 176, 58, 180, 54, 176);
                Plate(46, 0.75f, 30, 130, 86, 130, 86, 138, 30, 138);
                body.Of(null);
            }
            var image = body.Draw(r, width, height, pose == KnightRaises ? 0.8f : 0.7f, 1, 0, 0.95f, gold);
            Break(image, gold, worn, 10, 7);
            return image;
        }

        // ---- his arms ----

        // The sword of judgement, point down: a blade like a door, runes down the middle of it, a guard with his shield on it.
        static PixelImage GreatSword(Rgba[] r, int width, int height, int worn)
        {
            var gold = Ramp5(FxRamp.Gold);
            var sword = new FxSculpture(width / 100f);
            // The blade: two broad faces and a bevel down each edge.
            sword.PlatePair(50, 0, 0.98f, 31, 62, 26, 70, 27, 176, 34, 172, 34, 62);
            sword.Plate(0, 0.72f, 34, 62, 50, 62, 50, 208, 27, 176).Plate(0, 0.4f, 66, 62, 50, 62, 50, 208, 73, 176);
            sword.Of(gold).PlatePair(50, 2, 0.95f, 50, 68, 47, 72, 47.5f, 158, 50, 170).Of(null);
            for (int i = 0; i < 5; i++) sword.Of(gold).Plate(3, 1.1f, 50, 80 + i * 15, 56 - i * 0.5f, 86 + i * 15, 50, 92 + i * 15, 44 + i * 0.5f, 86 + i * 15).Of(null);
            // The guard: a beam of iron with a tower's teeth at both ends.
            sword.PlatePair(50, 6, 0.62f, 50, 47, 6, 43, 2, 36, 2, 60, 8, 63, 50, 66);
            sword.Of(gold).PlatePair(50, 7, 0.85f, 50, 51, 8, 47, 8, 50, 50, 54).PlatePair(50, 7, 0.6f, 50, 60, 9, 57, 9, 60, 50, 63).PlatePair(50, 8, 0.95f, 1, 33, 9, 33, 9, 40, 1, 40).PlatePair(50, 8, 0.7f, 1, 58, 9, 58, 9, 66, 1, 66).Of(null);
            // Grip and pommel.
            for (int i = 0; i < 5; i++) sword.Limb(45, 18 + i * 7, 4.4f, 55, 16 + i * 7, 4.4f, 4, i % 2 == 0 ? -0.2f : -0.05f);
            sword.Of(gold).Ball(50, 9, 8.5f, 8, 0.2f).Of(null);
            var image = sword.Draw(r, width, height, 1, 1, 0, 1, gold);
            int wide = 2 * (int)(width * 0.17f);
            Lay(image, GreatShield(r, wide, WarHeight(WarShield, wide), 0), (width - wide) / 2, (int)(width * 0.42f));
            Break(image, gold, worn, 9, 11);
            return image;
        }

        // His shield, from the front: a heater of two faces, a gold rim with rivets, a gold cross.
        static PixelImage GreatShield(Rgba[] r, int width, int height, int worn)
        {
            var gold = Ramp5(FxRamp.Gold);
            var image = new PixelImage(width, height);
            float rim = Math.Max(1.5f, width * 0.07f), arm = Math.Max(1, width * 0.075f);
            // How far a point is inside its edge.
            float Inside(float x, float y)
            {
                float u = Math.Abs(x - width / 2f) / (width / 2f), v = y / height;
                float side = v < 0.42f ? 1 : (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow((v - 0.42f) / 0.58f, 1.9))), top = v * height - (u > 0.55f ? (u - 0.55f) * -0.02f : 0.05f * height * (1 - u / 0.55f) * 0);
                return Math.Min((side - u) * width / 2f, top);
            }
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float d = Inside(x + 0.5f, y + 0.5f), u = (x + 0.5f - width / 2f) / (width / 2f), v = (y + 0.5f) / height;
                    if (d <= 0) continue;
                    bool lit = u < 0;
                    if (d < rim)
                    {
                        float along = (v < 0.12f ? x : y) / (float)Math.Max(6, width * 0.16f);
                        bool rivet = width >= 40 && Math.Abs(along - (float)Math.Floor(along) - 0.5f) < 0.16f && Math.Abs(d - rim / 2) < rim * 0.28f;
                        image[x, y] = d < 1.1f ? gold[lit || v < 0.1f ? 0 : 2] : rivet ? gold[0] : gold[lit || v < 0.1f ? 2 : 3];
                        continue;
                    }
                    float cx = Math.Abs(x + 0.5f - width / 2f), cy = Math.Abs(y + 0.5f - height * 0.36f);
                    if (cx < arm || cy < arm)
                    {
                        image[x, y] = gold[cx < arm && cy < arm ? 0 : cx < arm ? (x + 0.5f < width / 2f ? 1 : 3) : (y + 0.5f < height * 0.36f ? 1 : 2)];
                        continue;
                    }
                    if (d < rim + 1.2f || cx < arm + 1 || cy < arm + 1) { image[x, y] = r[4]; continue; }
                    // The gleam that lies across the plate.
                    float gleam = Math.Abs(u * 0.7f + v - 0.55f);
                    image[x, y] = Shade5(r, (lit ? 0.42f : 0.66f) + 0.22f * v - (gleam < 0.09f ? 0.3f : gleam < 0.13f ? 0.15f : 0), x, y);
                }
            Break(image, gold, worn, Math.Max(4, width / 10), Math.Max(3, width / 13));
            return image;
        }

        // ---- the floor ----

        // How far out a point is in a hexagon with a corner to each side, 1 on its edge.
        static float Six(float u, float v) => Math.Max(Math.Abs(v), Math.Abs(u) * 0.866f + Math.Abs(v) * 0.5f) / 0.866f;

        // The wave of a blow: six straight fronts of force, the face of each a step of light, chips of floor carried on it.
        static PixelImage SixWave(Rgba[] r, int width, int height, int worn)
        {
            var image = new PixelImage(width, height);
            float deep = 0.36f - 0.05f * worn;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f - width / 2f) / (width / 2f), v = (y + 0.5f - height / 2f) / (height / 2f) * 0.868f, d = Six(u, v);
                    if (d >= 1) continue;
                    float back = (1 - d) / deep, px = (1 - d) * width / 2f;
                    if (back > 1) continue;
                    float broken = Noise(x / 5, y / 4, 274) * 0.65f + Noise(x, y, 275) * 0.35f;
                    if (broken < worn * 0.2f * (0.5f + back)) continue;
                    // Cross ribs, square to the front.
                    double turn = Math.Atan2(v, u) * 180 / Math.PI + 360;
                    float side = (float)(turn % 60) / 60, rib = Math.Abs(side * 6 - (float)Math.Floor(side * 6) - 0.5f);
                    int k = px < 1.6f ? 0 : px < 4.5f ? 1 : back < 0.3f ? 2 : back < 0.6f ? 3 : 4;
                    float level = px < 4.5f ? 1 : (1 - back) * 0.75f + (rib < 0.07f ? 0.22f : 0);
                    if (rib < 0.07f && k > 1) k--;
                    Soft(image, x, y, r[k], level * (1 - 0.12f * worn));
                }
            return image;
        }

        // The crest of the order ruled on the floor: six sides doubled, a line from every corner, six towers' feet, a shield in the middle.
        static PixelImage Crest(Rgba[] r, int width, int height, int worn)
        {
            var image = new PixelImage(width, height);
            var shield = GreatShield(r, 2 * (width / 9), WarHeight(WarShield, 2 * (width / 9)), 0);
            float line = 2.4f / width;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f - width / 2f) / (width / 2f), v = (y + 0.5f - height / 2f) / (height / 2f) * 0.868f, d = Six(u, v);
                    if (d >= 1) continue;
                    if (worn > 0 && Noise(x / 4, y / 3, 276) * 0.7f + Noise(x, y, 277) * 0.3f < worn * 0.24f) continue;
                    float Edge(float at, float thick) => Math.Abs(d - at) < thick * line ? 1 : 0;
                    double turn = (Math.Atan2(v, u) * 180 / Math.PI + 360) % 60;
                    float far = (float)Math.Sqrt(u * u + v * v), corner = far * (float)Math.Sin(Math.Min(turn, 60 - turn) * Math.PI / 180), middle = far * (float)Math.Sin(Math.Abs(turn - 30) * Math.PI / 180);
                    float level = 0;
                    int k = 2;
                    if (Edge(0.985f, 1.6f) > 0) { level = 1; k = 1; }
                    else if (Edge(0.90f, 0.8f) > 0 || Edge(0.5f, 1.1f) > 0) level = 0.9f;
                    else if (d > 0.5f && d < 0.9f && corner < 1.1f * line) level = 0.85f;
                    else if (d > 0.56f && d < 0.84f && middle < (0.84f - d) * 0.42f) { bool hem = middle > (0.84f - d) * 0.42f - 2 * line || d < 0.56f + 2 * line; level = hem ? 0.9f : 0.32f; }
                    else if (d > 0.9f) { level = 0.3f; if ((int)(turn / 3) % 2 == 0) level = 0.6f; k = 3; }
                    else if (d < 0.5f && Edge(0.44f, 0.7f) > 0) level = 0.7f;
                    else { level = 0.16f + 0.1f * d; k = 3; }
                    if (worn == 0 && level > 0.6f) k = Math.Max(0, k - 1);
                    Soft(image, x, y, r[k], level * (1 - 0.15f * worn));
                }
            if (worn < 2)
                for (int y = 0; y < shield.Height; y++)
                    for (int x = 0; x < shield.Width; x++)
                    {
                        var c = shield[x, y];
                        if (c.A > 0 && Noise(x / 3, y / 3, 278) > worn * 0.4f) image[(width - shield.Width) / 2 + x, (height - shield.Height) / 2 + y] = Fade(c, 0.8f);
                    }
            return image;
        }

        // A slab of the floor thrown up on edge: thick stone, light in the break under it.
        static PixelImage Slab(Rgba[] r, int width, int height, int one, int worn)
        {
            var gold = Ramp5(FxRamp.Gold);
            var slab = new FxSculpture(width / 48f);
            float a = Noise(one, 1, 279), b = Noise(one, 2, 279), c = Noise(one, 3, 279), lean = (a - 0.5f) * 14;
            float lx = 8 + lean, rx = 34 + lean, ty = 4 + 10 * b;
            slab.Plate(0, 0.62f, lx, ty + 6 * c, lx + 13, ty - 2, rx, ty + 7, 38, 60, 7, 60);
            slab.Plate(1, 0.28f, rx, ty + 7, rx + 7, ty + 13, 45, 60, 38, 60);
            slab.Plate(1, 0.86f, lx, ty + 6 * c, lx + 13, ty - 2, rx, ty + 7, rx + 7, ty + 13, rx - 1, ty + 12, lx + 12, ty + 3, lx + 1, ty + 6 * c + 5);
            // What lies on top of it was floor: the joints of the paving.
            slab.Plate(2, 0.2f, lx + 11, ty + 4, lx + 13, ty + 4, 22, 60, 20, 60).Plate(2, 0.2f, 8 + lean * 0.6f, 32, 36 + lean * 0.4f, 34 + 4 * a, 36 + lean * 0.4f, 36 + 4 * a, 8 + lean * 0.6f, 34);
            slab.Of(gold).Plate(-1, 0.9f, 2, 54, 12, 48, 22, 53, 33, 47, 46, 54, 46, 60, 2, 60).Of(null);
            var image = slab.Draw(r, width, height, 0.86f, 0.9f, 0, 1, worn == 0 ? gold : null);
            Break(image, gold, worn, 7, 6);
            return image;
        }

        // The track of a blade as wide as a door, pointing right: a hard straight-cornered edge, the flat of it shining behind.
        static PixelImage Cleave(Rgba[] r, int size, int worn)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f;
            var gold = Ramp5(FxRamp.Gold);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, turn = (float)(Math.Atan2(v, u) * 180 / Math.PI);
                    if (Math.Abs(turn) > 96) continue;
                    // The edge runs in five straight pieces, not a round.
                    float piece = ((turn + 96) % 38.4f - 19.2f) * (float)Math.PI / 180, far = (float)(Math.Sqrt(u * u + v * v) * Math.Cos(piece) / Math.Cos(19.2 * Math.PI / 180));
                    float k = (turn + 96) / 192, thick = 0.52f * (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(k, 0.7)), 0.8) * (1 - 0.18f * worn), back = (0.95f - far) / Math.Max(0.001f, thick);
                    if (back < 0 || back > 1) continue;
                    if (worn > 0 && Noise((int)(turn / 3), (int)(far * 14), 280) < worn * 0.25f + back * 0.2f) continue;
                    float px = back * thick * R, streak = Noise((int)(far * R / 2), 5, 281);
                    int tone = px < 2 ? 0 : px < 5 ? 1 : 2 + (back > 0.55f ? 1 : 0);
                    if (tone > 1 && streak > 0.72f) tone--;
                    bool trim = px >= 5 && px < 7;
                    Soft(image, x, y, trim ? gold[1] : r[tone], px < 7 ? 1 : (1 - back) * 0.95f);
                }
            return image;
        }
    }
}

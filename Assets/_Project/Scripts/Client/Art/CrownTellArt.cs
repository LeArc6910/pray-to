using System;

namespace Game.Client
{
    // The small signs the crown wraith lays in and over its own warnings (WorldView.CrownWraith.Warns.cs): what its hand,
    // its spear, its runners and its drowned are about to do. Each is one cached picture, +x the way it goes where it has
    // a way. None of them draws or moves the edge of what is struck.
    static class CrownTellArt
    {
        internal static readonly Rgba Ink = new Rgba(10, 14, 24), Pale = new Rgba(222, 248, 242), Sea = new Rgba(92, 196, 190), Flame = new Rgba(108, 214, 255), Deep = new Rgba(14, 40, 52);
        static readonly Rgba GoldHot = new Rgba(255, 252, 204), Gold = new Rgba(255, 214, 84), GoldDim = new Rgba(168, 104, 14);
        static readonly Rgba BoltHot = new Rgba(244, 250, 255), Bolt = new Rgba(150, 196, 255);

        static float Hash(int a, int b, int salt) => PixelNoise.Value(a, b, salt);

        // A stroke `half` thick either side, thinning to `end` at its far end.
        static void Stroke(PixelImage image, float x0, float y0, float x1, float y1, float half, float end, Rgba color)
        {
            float dx = x1 - x0, dy = y1 - y0, long2 = Math.Max(0.001f, dx * dx + dy * dy), most = Math.Max(half, end) + 1;
            for (int y = (int)Math.Floor(Math.Min(y0, y1) - most); y <= Math.Max(y0, y1) + most; y++)
                for (int x = (int)Math.Floor(Math.Min(x0, x1) - most); x <= Math.Max(x0, x1) + most; x++)
                {
                    if (!image.Inside(x, y)) continue;
                    float px = x + 0.5f - x0, py = y + 0.5f - y0, u = Math.Clamp((px * dx + py * dy) / long2, 0, 1), ox = px - dx * u, oy = py - dy * u;
                    if (Math.Sqrt(ox * ox + oy * oy) <= half + (end - half) * u) image[x, y] = color;
                }
        }

        static void Crooked(PixelImage image, float x0, float y0, float x1, float y1, int seed, float sway, Rgba edge, Rgba core)
        {
            const int parts = 4;
            for (int pass = 0; pass < 2; pass++)
            {
                float px = x0, py = y0;
                for (int i = 1; i <= parts; i++)
                {
                    float u = i / (float)parts, off = i == parts ? 0 : (Hash(seed, i, 811) - 0.5f) * 2 * sway, dx = x1 - x0, dy = y1 - y0, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                    float qx = x0 + dx * u - dy / far * off, qy = y0 + dy * u + dx / far * off;
                    Stroke(image, px, py, qx, qy, pass == 0 ? 1.3f : 0.55f, pass == 0 ? 0.9f : 0.5f, pass == 0 ? edge : core);
                    (px, py) = (qx, qy);
                }
            }
        }

        // The point of one's own feet: a bright dot with a dark rim.
        public static PixelImage Feet() => PixelImage.FromRows(new System.Collections.Generic.Dictionary<char, Rgba> { ['#'] = Ink, ['w'] = Rgba.White, ['g'] = Pale },
            ".#####.", "#######", "##www##", "##wgw##", "##www##", "#######", ".#####.");

        // ---- grasp ----

        // The shadow of its palm on the floor, under the crown.
        public static PixelImage Palm()
        {
            var image = new PixelImage(54, 46);
            for (int y = 0; y < 46; y++)
                for (int x = 0; x < 54; x++)
                {
                    float dx = (x + 0.5f - 27) / 25, dy = (y + 0.5f - 24) / 19, r = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx);
                    float reach = 0.86f + 0.1f * MathF.Cos(turn * 5 + 0.6f);
                    if (r < reach) image[x, y] = Ink.WithAlpha(r > reach - 0.14f ? 150 : 205);
                }
            // The lines of a hand.
            Stroke(image, 14, 20, 40, 15, 0.7f, 0.5f, Deep.WithAlpha(235));
            Stroke(image, 13, 27, 39, 27, 0.7f, 0.5f, Deep.WithAlpha(235));
            Stroke(image, 18, 35, 30, 20, 0.7f, 0.5f, Deep.WithAlpha(235));
            // Lit along its rim by the drowned, or it is lost on the dark floor.
            return image.Outlined(Sea.Scale(0.62f).WithAlpha(190));
        }

        // The end of a long finger, curled at its last joint, a gold nail on it. Its root at the left.
        public static PixelImage Finger(bool left)
        {
            const int w = 58, h = 24;
            var image = new PixelImage(w, h);
            void Bone(float x0, float y0, float x1, float y1, float a, float b)
            {
                Stroke(image, x0, y0, x1, y1, a + 1.2f, b + 1.2f, Ink);
                Stroke(image, x0, y0, x1, y1, a, b, Deep);
                Stroke(image, x0, y0 - a * 0.4f, x1, y1 - b * 0.4f, a * 0.3f, b * 0.3f, Sea.Scale(0.8f));
            }
            Bone(3, 9, 25, 7, 1.6f, 2.6f);
            Bone(25, 7, 42, 9, 2.8f, 2.4f);
            Bone(42, 9, 49, 14, 2.4f, 1.7f);
            Stroke(image, 49, 14, 47, 21, 2, 0.8f, GoldDim);
            Stroke(image, 49, 14, 47, 20, 1, 0.4f, Gold);
            return left ? Flipped(image) : image;
        }

        static PixelImage Flipped(PixelImage image)
        {
            var other = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++) for (int x = 0; x < image.Width; x++) other[x, y] = image[x, image.Height - 1 - y];
            return other;
        }

        // A thin line to be drawn out along x: dark, light, dark.
        public static PixelImage Strand(int kind)
        {
            var image = new PixelImage(4, 3);
            var light = kind == 0 || kind == 3 ? Sea : kind == 1 ? GoldHot : BoltHot;
            for (int x = 0; x < 4; x++)
            {
                image[x, 0] = image[x, 2] = Ink.WithAlpha(150);
                image[x, 1] = light;
            }
            return image;
        }

        // The dark edging either side of a gap where the wedges meet.
        public static PixelImage Side()
        {
            var image = new PixelImage(46, 2);
            for (int x = 0; x < 46; x++) for (int y = 0; y < 2; y++) image[x, y] = Ink.WithAlpha(x > 38 ? 235 - 28 * (x - 38) : 235);
            return image;
        }

        // One of a pair of marks across the edges of the gap that shuts next.
        public static PixelImage Tick()
        {
            var image = new PixelImage(5, 11);
            for (int y = 0; y < 11; y++)
                for (int x = 0; x < 5; x++) image[x, y] = x == 0 || x == 4 || y == 0 || y == 10 ? Ink.WithAlpha(230) : x == 2 ? GoldHot : Gold;
            return image;
        }

        // ---- lightning_fall ----

        // Marks round the middle of a small circle, `lit` of the four burning: the time it has left.
        public static PixelImage Centre(int lit)
        {
            var image = new PixelImage(17, 17);
            for (int i = 0; i < 4; i++)
            {
                int dx = i == 1 ? 1 : i == 3 ? -1 : 0, dy = i == 0 ? -1 : i == 2 ? 1 : 0;
                bool on = i < lit;
                for (int k = 3; k <= 8; k++)
                    for (int s = -1; s <= 1; s++)
                    {
                        if (k == 8 && s != 0) continue;
                        image[8 + dx * k + dy * s, 8 + dy * k + dx * s] = s != 0 || k == 3 || k == 8 ? Ink.WithAlpha(on ? 235 : 150) : on ? Rgba.White : Gold.WithAlpha(90);
                    }
            }
            return image;
        }

        // The lozenge of light the crown's jewel and the place it calls down on share.
        public static PixelImage Lozenge()
        {
            const int w = 15, h = 23;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float off = Math.Abs(x - 7) / 7f + Math.Abs(y - 11) / 11f;
                    if (off > 1.02f) continue;
                    image[x, y] = off > 0.82f ? GoldDim : off > 0.58f ? Gold : off > 0.36f ? Sea : Rgba.White;
                }
            return image;
        }

        // A thin branch of lightning feeling its way down: its low end at the bottom of the picture.
        public static PixelImage Branch(int kind)
        {
            var image = new PixelImage(17, 27);
            Crooked(image, 8 + 5 * (Hash(kind, 1, 813) - 0.5f), 1, 8, 25, kind * 7 + 3, 3.4f, Bolt.WithAlpha(190), BoltHot);
            float side = kind % 2 == 0 ? 1 : -1;
            Crooked(image, 8, 12, 8 + 6 * side, 20, kind * 7 + 5, 1.4f, Bolt.WithAlpha(150), BoltHot);
            return image;
        }

        // ---- soul_lance, phantom_rush ----

        // The point of a spear, its two faces drawn in to it.
        public static PixelImage Point()
        {
            const int w = 40, h = 27;
            var image = new PixelImage(w, h);
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    float v = Math.Abs(y - 13), wide = x < 9 ? 3 + x * 1.05f : 12.6f * (1 - (x - 9) / (float)(w - 10));
                    if (v > wide) continue;
                    bool rim = v > wide - 1.6f;
                    image[x, y] = rim ? Ink.WithAlpha(235) : v < 1 ? GoldHot : v > wide - 3.4f ? Gold : (y < 13 ? Sea : Deep).WithAlpha(190);
                }
            return image;
        }

        // The way a line will be run: three small darts one behind another.
        public static PixelImage Darts()
        {
            var image = new PixelImage(29, 13);
            for (int k = 0; k < 3; k++)
                for (int y = 0; y < 13; y++)
                {
                    int x = k * 9 + 8 - Math.Abs(y - 6);
                    if (x < k * 9 + 2) continue;
                    image[x - 1, y] = image[x + 3, y] = Ink.WithAlpha(220);
                    image[x, y] = Gold.WithAlpha(120 + 60 * k);
                    image[x + 1, y] = image[x + 2, y] = GoldHot.WithAlpha(120 + 60 * k);
                }
            return image;
        }

        // Only the helm and the shoulders of a runner, dark, with a bright line round them where `lit`.
        public static PixelImage Bust(bool lit)
        {
            const int w = 34, h = 30;
            var image = new PixelImage(w, h);
            Rgba dark = new Rgba(16, 22, 32), plate = new Rgba(92, 120, 144);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - 17, wide = Math.Abs(dx), v = y + 0.5f;
                    // A round helm with its plume blown back, on a short neck.
                    bool head = wide < 4.6f && v > 4 && v < 14 - wide * 0.35f && (v >= 8 || dx * dx / 21 + (v - 8) * (v - 8) / 20 < 1) || wide < 3 && v > 12 && v < 16;
                    head |= dx > -9.5f && dx < 1.5f && Math.Abs(v - 2.2f - 0.075f * (dx - 1) * (dx - 1)) < 1.9f;
                    // Shoulder plates wider than the breast they stand over.
                    float top = wide < 9 ? 14.5f + Math.Max(0, wide - 4) * 0.32f : 16.1f + (wide - 9) * (wide - 9) * 0.16f;
                    float half = v < 21 ? 14 : v < 23.5f ? 14 - (v - 21) * 1.6f : 7.6f - (v - 23.5f) * 0.35f;
                    if (!head && (v <= top || wide >= half)) continue;
                    bool rim = v > 16 && v < 22 && Math.Abs(wide - 7.2f - (v - 16) * 0.12f) < 0.5f || wide < 0.6f && v > 18 || v > 17 && v < 18 && wide > 8.5f && wide < 12;
                    image[x, y] = rim ? plate : dark;
                }
            // The slit it looks out of.
            for (int x = 16; x <= 20; x++) image[x, 9] = Flame;
            return lit ? image.Outlined(GoldHot) : image;
        }

        // A runner's coat, all behind it: torn strips streaming back to the left from its shoulders at the right.
        public static PixelImage Tails(int frame)
        {
            const int w = 58, h = 24;
            var image = new PixelImage(w, h);
            for (int strip = 0; strip < 4; strip++)
            {
                float root = 6 + strip * 4, reach = 30 + 24 * Hash(strip, frame, 815);
                for (int k = 0; k < reach; k++)
                {
                    float u = k / reach, y = root + (strip - 1.5f) * 2.2f * u + 2.2f * u * MathF.Sin(k * 0.21f + strip * 1.7f + frame * 2.1f), half = 2.6f * (1 - u) + 0.4f;
                    for (int s = (int)MathF.Floor(y - half); s <= y + half; s++)
                    {
                        var color = Math.Abs(s - y) > half - 1 ? GoldDim : strip % 2 == 0 ? Gold : Sea;
                        if (image.Inside(w - 1 - k, s)) image[w - 1 - k, s] = color.WithAlpha((int)(235 * (1 - 0.75f * u)));
                    }
                }
            }
            return image;
        }

        // ---- crown_ring, storm_brand ----

        // A dark line just inside a round of safe floor of `radius` pixels.
        public static PixelImage Hem(int radius)
        {
            int side = radius * 2 + 2;
            var image = new PixelImage(side, side);
            float mid = side / 2f;
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float r = MathF.Sqrt((x + 0.5f - mid) * (x + 0.5f - mid) + (y + 0.5f - mid) * (y + 0.5f - mid));
                    if (r <= radius - 1 && r > radius - 3.4f) image[x, y] = Ink.WithAlpha(225);
                    else if (r <= radius - 3.4f && r > radius - 5) image[x, y] = Ink.WithAlpha(100);
                }
            return image;
        }

        // The crown's points laid down outward round a circle of `radius` pixels, as far apart as when it stood (CrownWraithArt.Seat).
        public const int LaidOver = 13;
        public static PixelImage Laid(int radius)
        {
            int side = 2 * (radius + LaidOver), count = Math.Max(10, (int)MathF.Round(radius * 6.28f / 17));
            var image = new PixelImage(side, side);
            float mid = side / 2f;
            for (int k = 0; k < count; k++)
            {
                float a = 2 * MathF.PI * k / count, c = MathF.Cos(a), s = MathF.Sin(a), far = (k & 1) == 0 ? 11 : 7, root = radius + 1;
                Stroke(image, mid + c * root, mid + s * root, mid + c * (root + far), mid + s * (root + far), 3.4f, 0.9f, Ink);
                Stroke(image, mid + c * root, mid + s * root, mid + c * (root + far - 1), mid + s * (root + far - 1), 2.2f, 0.4f, GoldDim);
                Stroke(image, mid + c * root, mid + s * root, mid + c * (root + far - 2), mid + s * (root + far - 2), 1, 0.4f, Gold);
            }
            return image;
        }

        // The stone in the middle of the crown, in its setting.
        public static PixelImage Jewel()
        {
            const int w = 17, h = 19;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float off = Math.Abs(x - 8) / 8f + Math.Abs(y - 9) / 9f;
                    if (off > 1.05f) continue;
                    image[x, y] = off > 0.92f ? Ink : off > 0.68f ? (x + y < 17 ? Gold : GoldDim) : off > 0.52f ? Ink : x < 8 && y < 9 ? Pale : (x + y < 17 ? new Rgba(60, 206, 184) : new Rgba(14, 84, 86));
                }
            return image;
        }

        // A sixteenth of the line round the storm's eye, `radius` pixels, about the middle of it: the piece round +x.
        public const int EyeParts = 24;
        public static PixelImage EyeLine(int radius)
        {
            int high = (int)MathF.Ceiling(radius * MathF.Tan(MathF.PI / EyeParts)) * 2 + 2;
            var image = new PixelImage(radius + 2, high);
            for (int y = 0; y < high; y++)
                for (int x = 0; x < radius + 2; x++)
                {
                    float dx = x + 0.5f, dy = y + 0.5f - high / 2f, r = MathF.Sqrt(dx * dx + dy * dy);
                    if (Math.Abs(MathF.Atan2(dy, dx)) > MathF.PI / EyeParts + 0.012f) continue;
                    if (r <= radius && r > radius - 2.4f) image[x, y] = new Rgba(240, 250, 255);
                    else if (r <= radius - 2.4f && r > radius - 3.8f) image[x, y] = new Rgba(62, 92, 168, 210);
                }
            return image;
        }

        // Small electricity splitting from the middle of a brand to come.
        public static PixelImage Split(int kind)
        {
            var image = new PixelImage(31, 31);
            for (int i = 0; i < 3; i++)
            {
                float a = (i / 3f + 0.21f * kind + 0.1f * Hash(kind, i, 817)) * 2 * MathF.PI, far = 9 + 5 * Hash(kind, i, 819), mx = 15.5f + MathF.Cos(a) * far * 0.55f, my = 15.5f + MathF.Sin(a) * far * 0.55f;
                Crooked(image, 15.5f, 15.5f, mx, my, kind * 5 + i, 1, Bolt.WithAlpha(170), BoltHot);
                for (int side = -1; side <= 1; side += 2)
                    Crooked(image, mx, my, 15.5f + MathF.Cos(a + 0.5f * side) * far, 15.5f + MathF.Sin(a + 0.5f * side) * far, kind * 5 + i + 9 * side + 20, 0.8f, Bolt.WithAlpha(130), BoltHot);
            }
            return image;
        }

        // ---- procession ----

        // One of the two that face each other across the way in: a bracket open to +x.
        public static PixelImage Bracket()
        {
            const int w = 13, h = 25;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool Body(int bx, int by) => bx >= 1 && bx < w - 1 && by >= 1 && by < h - 1 && (bx < 5 || by < 5 || by > h - 6);
                    if (Body(x, y)) image[x, y] = Rgba.White;
                    else if (Body(x - 1, y) || Body(x + 1, y) || Body(x, y - 1) || Body(x, y + 1)) image[x, y] = Ink;
                }
            return image;
        }

        // A shoe's print, toe to +x.
        public static PixelImage Shoe(bool lit)
        {
            var image = new PixelImage(15, 9);
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 15; x++)
                {
                    float sole = (x - 9.5f) * (x - 9.5f) / 20 + (y - 4) * (y - 4) / 9f, heel = (x - 2.5f) * (x - 2.5f) / 5 + (y - 4) * (y - 4) / 5f;
                    float inside = Math.Min(sole, heel);
                    if (inside < 0.62f) image[x, y] = lit ? GoldHot : Gold.WithAlpha(210);
                    else if (inside < 1.12f) image[x, y] = Ink.WithAlpha(210);
                }
            return image;
        }

        // A small, dim print to walk in: only the sole and the heel.
        public static PixelImage Print(bool lit)
        {
            var image = new PixelImage(9, 5);
            var color = lit ? Gold.WithAlpha(230) : GoldDim.WithAlpha(190);
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 9; x++)
                    if ((x - 5.8f) * (x - 5.8f) / 7 + (y - 2) * (y - 2) / 3.2f < 1 || x < 2 && y > 0 && y < 4) image[x, y] = color;
            return image;
        }

        // ---- sunken_hands ----

        // A drowned hand under the water, seen from over it: the palm and five fingers spread, `size` pixels across.
        public static PixelImage Hand(int size)
        {
            var image = new PixelImage(size, size);
            float mid = size / 2f, k = size / 48f;
            void Limb(float turn, float from, float to, float half, float bend)
            {
                float a = turn * MathF.PI / 180, b = (turn + bend) * MathF.PI / 180, kx = mid + MathF.Cos(a) * (from + to) * 0.55f * k, ky = mid + 4 * k - MathF.Sin(a) * (from + to) * 0.55f * k;
                float far = (to - (from + to) * 0.55f) * k;
                for (int pass = 0; pass < 2; pass++)
                {
                    float more = pass == 0 ? 1.3f : 0;
                    var color = pass == 0 ? Sea.WithAlpha(150) : Ink;
                    Stroke(image, mid + MathF.Cos(a) * from * k, mid + 4 * k - MathF.Sin(a) * from * k, kx, ky, half * k + more, half * k * 0.9f + more, color);
                    Stroke(image, kx, ky, kx + MathF.Cos(b) * far, ky - MathF.Sin(b) * far, half * k * 0.9f + more, 1 + more, color);
                }
            }
            Limb(200, 5, 21, 2.5f, -40);
            Limb(132, 6, 24, 2.3f, -16);
            Limb(100, 6, 26, 2.3f, -6);
            Limb(70, 6, 25, 2.3f, 8);
            Limb(38, 6, 22, 2.1f, 22);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - mid) / (9.5f * k), dy = (y + 0.5f - mid - 5 * k) / (10 * k);
                    bool wrist = y > mid + 10 * k && Math.Abs(x + 0.5f - mid) < 5.5f * k;
                    if (dx * dx + dy * dy < 1 || wrist && y < size - 3) image[x, y] = Ink;
                }
            return image;
        }

        // A bubble let go between its fingers.
        public static PixelImage Bubble(bool big)
        {
            int size = big ? 7 : 5;
            var image = new PixelImage(size, size);
            float mid = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = MathF.Sqrt((x + 0.5f - mid) * (x + 0.5f - mid) + (y + 0.5f - mid) * (y + 0.5f - mid));
                    if (r <= mid && r > mid - 1.3f) image[x, y] = new Rgba(196, 250, 244);
                    else if (r <= mid) image[x, y] = Sea.WithAlpha(90);
                }
            image[size / 2 - 1, size / 2 - 1] = Rgba.White;
            return image;
        }

        // ---- mirror, call_wisps ----

        // The wraith's own shape as the water has it before it is there: upside down, broken into bands that slide.
        public static PixelImage Shade(int frame)
        {
            const int w = 40, h = 46;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
            {
                // From its hem at the top to its crown at the bottom.
                float half = y < 26 ? 15 - y * 0.18f + 1.6f * MathF.Sin(y * 0.8f) : y < 31 ? 11 - (y - 26) * 1.3f : y < 41 ? 5.6f - Math.Abs(y - 35) * 0.25f : 0;
                float slide = 1.8f * MathF.Sin(y * 0.55f + frame * 1.6f);
                bool light = (y + frame * 2) % 7 == 0;
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - w / 2f - slide;
                    bool points = y >= 40 && y < 45 && Math.Abs(dx) < 6.5f && (y < 42 || ((int)MathF.Floor(dx + 40) & 3) != 0);
                    if (Math.Abs(dx) < half || points) image[x, y] = light ? Sea.WithAlpha(120) : (y >= 40 ? GoldDim : Ink).WithAlpha(205);
                }
            }
            return image;
        }

        // Mist off the water, thin at the top.
        public static PixelImage Veil(int frame)
        {
            const int w = 44, h = 40;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Math.Abs(x + 0.5f - w / 2f) / (w / 2f), up = 1 - y / (float)h;
                    // Round, so that no edge of the picture is seen.
                    float dy = (y - 24f) / (y < 24 ? 24 : 15);
                    float have = 1.25f - 1.35f * (dx * dx + dy * dy) - up * 0.2f + 0.9f * Math.Max(0, 1 - dx * dx - dy * dy) * (UltimateArt.Smooth(x * 0.13f + frame * 1.3f, y * 0.09f + frame * 5, 821) - 0.5f);
                    if (have < 0.24f) continue;
                    image[x, y] = new Rgba(176, 226, 226).WithAlpha(have > 0.66f ? 130 : have > 0.44f ? 92 : 54);
                }
            return image;
        }

        // A small flame in the colour of the wraith's head.
        public static PixelImage Lick(int frame)
        {
            const int w = 9, h = 13;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
            {
                float u = y / (float)(h - 1), half = u > 0.72f ? 3.4f * MathF.Sqrt(Math.Max(0, 1 - (u - 0.72f) * (u - 0.72f) * 12)) : 3.4f * u / 0.72f, sway = (1 - u) * 1.8f * MathF.Sin(frame * 2.1f + y * 0.5f);
                for (int x = 0; x < w; x++)
                {
                    float off = Math.Abs(x + 0.5f - w / 2f - sway);
                    if (off < half + 0.6f) image[x, y] = off < half * 0.4f && u > 0.4f ? Rgba.White : off < half * 0.75f ? Flame : new Rgba(38, 104, 178);
                }
            }
            return image;
        }

        // The flame a called wisp burns with, dark round it so it is seen over the marks.
        public static PixelImage Wick(int frame) => Lick(frame).Outlined(new Rgba(8, 12, 22));

        // A drop of the ring's light on its way.
        public static PixelImage Ember()
        {
            var image = new PixelImage(3, 3);
            for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) if (x == 1 || y == 1) image[x, y] = x == 1 && y == 1 ? Rgba.White : new Rgba(70, 214, 224);
            return image;
        }

        // A thin line of water light over the shoulders of an image, none round the rest of it: how many of them stand.
        public static PixelImage Shouldered(PixelImage body, float head)
        {
            var image = new PixelImage(body.Width, body.Height);
            image.Draw(body, 0, 0);
            int from = (int)head + 4, to = (int)head + 21;
            for (int y = Math.Max(1, from); y < Math.Min(body.Height, to); y++)
                for (int x = 1; x < body.Width - 1; x++)
                {
                    if (body[x, y].A > 60) continue;
                    if (body[x - 1, y].A > 60 || body[x + 1, y].A > 60 || body[x, Math.Min(body.Height - 1, y + 1)].A > 60) image[x, y] = new Rgba(132, 226, 240).WithAlpha(230);
                }
            return image;
        }

        // Half of a round of water drawn apart: the right half, open at the middle.
        public static PixelImage HalfRipple(int radius)
        {
            var image = new PixelImage(radius + 1, radius * 2 + 2);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    float dx = x + 0.5f, dy = y + 0.5f - image.Height / 2f, r = MathF.Sqrt(dx * dx + dy * dy), turn = MathF.Atan2(dy, dx);
                    float wave = r + 1.4f * MathF.Sin(turn * 7);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = radius - 2 - k * 6;
                        if (Math.Abs(wave - at) < 1.1f && Math.Abs(turn) < 1.35f - 0.18f * k) image[x, y] = (k == 0 ? Pale : Sea).WithAlpha(210 - 50 * k);
                    }
                }
            return image;
        }
    }
}

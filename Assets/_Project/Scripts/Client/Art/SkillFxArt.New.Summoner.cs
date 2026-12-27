using System;

namespace Game.Client
{
    // The summoner's great shapes (Docs/PlayerMotion.md 4): the horned king of the phantom beasts and the guardian that
    // is its kin, the round door in the floor as wide as the view, a beast at full run, a ring of will-o'-wisps, one
    // wisp with a face as long as a wagon, and the four furrows of a claw. All of it is ghost fire: living, never bone.
    static partial class SkillFxArt
    {
        // Frames. King, Guard and Wolf: the pose (0 at rest, 1 the left paw up, 2 the right, 3 roaring), +4 eyes shut, +8 per step
        // worn (0 to 3). Door: how far open (0 to 3), +4 per step worn. Run: the stride (0 gathered to 3), +4 per step worn, +16 going left.
        // The rest: which of four, +4 per step worn.
        public const int CallKing = 0, CallGuard = 64, CallDoor = 128, CallRun = 192, CallFires = 256, CallWraith = 320, CallClaw = 384, CallWolf = 448;

        public static int CallFrame(int kind, int variant, int worn) => kind + (variant & 3) + 4 * Math.Clamp(worn, 0, 3);

        public static int KingFrame(int kind, int pose, int worn, bool shut = false) => kind + (pose & 3) + (shut ? 4 : 0) + 8 * Math.Clamp(worn, 0, 3);

        static partial void SummonerArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            if (frame >= PaintBeastKing)
            {
                image = PaintedBeast(r, size, frame);
                return;
            }
            int kind = frame & ~63, variant = frame & 3, worn = frame >> 2 & 3;
            image = kind == CallKing || kind == CallGuard || kind == CallWolf ? KingBeast(r, size, variant, (frame & 4) != 0, frame >> 3 & 3, kind)
                : kind == CallDoor ? FloorDoor(r, size, variant, worn)
                : kind == CallRun ? RunningBeast(r, size, variant, worn, (frame & 16) != 0)
                : kind == CallFires ? CallFireRing(r, size, variant, worn)
                : kind == CallWraith ? Wraith(r, size, variant, worn)
                : ClawMarks(r, size, variant, worn);
        }

        // From the chest up and facing us, size its width (its height is three quarters of it). The king: a wolf's long
        // face under antlers that branch like a tree. The wolf is the same without them. The guardian: a broad bear's, round ears.
        static PixelImage KingBeast(Rgba[] r, int width, int pose, bool shut, int worn, int kind)
        {
            const float M = 112;
            bool guard = kind == CallGuard;
            var pale = Ramp5(kind == CallKing ? FxRamp.Spirit : FxRamp.Holy);
            var body = new FxSculpture(width / 224f);
            bool roar = pose == 3;
            // The mane: tongues of ghost fire streaming out and down from the skull, two rows, the hind one longer.
            for (int row = 0; row < 2; row++)
            {
                int count = row == 0 ? 17 : 14;
                for (int i = 0; i < count; i++)
                {
                    float a = (i - (count - 1) / 2f) * (row == 0 ? 17 : 18.5f), sin = (float)Math.Sin(a * Math.PI / 180), cos = (float)Math.Cos(a * Math.PI / 180);
                    float length = (row == 0 ? 50 : 36) + 13 * Noise(i, row, 271) + (guard ? 4 : 0), side = Math.Sign(sin);
                    float bx = M + sin * 15, by = 70 - cos * 12, mx = M + sin * length * 0.68f, my = 70 - cos * length * 0.62f, tx = M + sin * length * 1.05f, ty = 70 - cos * length * 0.86f + Math.Abs(sin) * 13;
                    body.Limb(bx, by, 9, mx, my, 6.4f, -24 + row * 9, row == 0 ? -0.18f : 0.02f).Limb(mx, my, 6.4f, tx + side * 2, ty, 0.7f, -24 + row * 9, row == 0 ? -0.08f : 0.16f);
                }
            }
            // A beam sweeping out and up, a tine rising from each bend.
            void Antlers()
            {
                body.Of(pale);
                float[] beam = { 102, 50, 90, 39, 72, 33, 53, 26, 40, 11 };
                for (int i = 0; i + 3 < beam.Length; i += 2)
                    body.Pair(M, beam[i], beam[i + 1], 4.6f - i * 0.4f, beam[i + 2], beam[i + 3], 4.2f - i * 0.4f, 16, 0.16f);
                body.Pair(M, 90, 39, 3, 86, 13, 0.8f, 15, 0.25f).Pair(M, 72, 33, 2.8f, 65, 9, 0.8f, 15, 0.25f).Pair(M, 53, 26, 2.4f, 33, 23, 0.8f, 15, 0.25f);
                body.Pair(M, 96, 45, 2.6f, 104, 24, 0.7f, 17, 0.3f).Pair(M, 63, 30, 2, 50, 38, 0.7f, 15, 0.1f);
                body.Of(null);
            }
            if (guard)
            {
                body.Pair(M, 90, 45, 10, 88, 43, 9.5f, 8, 0.02f).Of(pale).Pair(M, 90, 46, 5.2f, 89, 45, 5, 19, -0.1f).Of(null);
            }
            else
            {
                if (kind == CallKing) Antlers();
                // Ears: laid back under the antlers, or pricked.
                if (kind == CallWolf) body.PlatePair(M, 20, 0.36f, 107, 50, 84, 16, 80, 58).PlatePair(M, 21, 0.02f, 101, 49, 86, 26, 85, 54);
                else body.PlatePair(M, 6, 0.34f, 97, 58, 76, 50, 73, 57, 91, 70).PlatePair(M, 7, 0.08f, 94, 60, 80, 54, 79, 57, 91, 66);
            }
            // Chest and shoulders: a heavy barrel with a ruff down the front of it.
            body.Limb(M, 96, 24, M, 128, 30, -14, -0.16f);
            body.Pair(M, 74, 110, guard ? 27 : 24, 82, 136, 22, -8, -0.06f);
            // The ruff: locks falling from the jaw down the chest, each over the one below.
            for (int row = 3; row >= 0; row--)
            {
                for (int i = -2; i <= 2; i++)
                {
                    float lean = i * (0.62f - row * 0.06f), x = M + i * (11 - row * 1.4f), y = 88 + row * 13 - Math.Abs(i) * 5, length = 25 + 6 * Noise(i + 2, row, 284);
                    body.Limb(x, y, 8.4f - row * 0.5f, x + lean * length * 0.5f, y + length * 0.55f, 5.4f, 9 - row * 3, -0.1f + 0.05f * (i & 1)).Limb(x + lean * length * 0.5f, y + length * 0.55f, 5.4f, x + lean * length * 0.8f, y + length, 0.6f, 9 - row * 3, 0.1f);
                }
            }
            // Fur standing on the shoulders.
            for (int i = 0; i < 6; i++)
            {
                float a = (205 - i * 26) * (float)Math.PI / 180, cx = 68, cy = 108, near = 20, far = 33 + 8 * Noise(i, 5, 285);
                body.Pair(M, cx + (float)Math.Cos(a) * near, cy - (float)Math.Sin(a) * near, 7.5f, cx + (float)Math.Cos(a) * far, cy - (float)Math.Sin(a) * far, 0.6f, -4, 0.1f);
            }
            // The marks of the spirits burning across a limb.
            void Stripes(float x0, float y0, float x1, float y1, float reach, float z)
            {
                float dx = x1 - x0, dy = y1 - y0, length = (float)Math.Sqrt(dx * dx + dy * dy), nx = -dy / length, ny = dx / length;
                body.Of(pale);
                for (int i = 0; i < 3; i++)
                {
                    float k = 0.3f + 0.34f * i, x = x0 + dx * k, y = y0 + dy * k, h = reach * (0.62f - 0.1f * i);
                    body.Plate(z, 0.62f, x - nx * h, y - ny * h, x + dx / length * 4.4f, y + dy / length * 4.4f, x + nx * h, y + ny * h, x + dx / length * 1.2f, y + dy / length * 1.2f);
                }
                body.Of(null);
            }
            // The forelegs: planted, or a paw as big as the head flung up with its claws out.
            for (int side = 0; side < 2; side++)
            {
                bool up = pose == side + 1 || roar && !guard;
                float F(float x) => side == 0 ? x : 2 * M - x;
                if (up)
                {
                    body.Limb(F(62), 110, 18, F(38), 104, 13.5f, 4).Limb(F(38), 104, 13.5f, F(25), 76, 10.5f, 12).Ball(F(24), 66, 14, 16, 0.05f);
                    Stripes(F(62), 110, F(38), 104, 15, 22);
                    for (int i = 0; i < 3; i++) body.Limb(F(40 - i * 4), 108 - i * 11, 6, F(47 - i * 5), 122 - i * 12, 0.6f, 2, 0.05f);
                    for (int i = 0; i < 4; i++)
                    {
                        float k = (i - 1.5f) * 7.2f;
                        body.Ball(F(24 + k), 57 + Math.Abs(k) * 0.35f, 5, 24, 0.12f);
                        body.Of(pale).Limb(F(24 + k), 53 + Math.Abs(k) * 0.35f, 2.8f, F(24 + k * 1.55f - 2), 41 + Math.Abs(k) * 0.55f, 0.6f, 30, 0.35f).Of(null);
                    }
                }
                else
                {
                    float reach = guard ? 82 : 62;
                    body.Limb(F(62), 112, 18, F(reach - 8), 138, 14, 6, 0.02f).Ball(F(reach - 6), 150, 16, 14, 0.02f);
                    Stripes(F(62), 112, F(reach - 8), 138, 15, 24);
                    for (int i = 0; i < 3; i++) body.Limb(F(reach - 20 + i * 3), 122 + i * 7, 6, F(reach - 31 + i * 3), 132 + i * 8, 0.6f, 3, 0.05f);
                    for (int i = 0; i < 4; i++)
                    {
                        float k = (i - 1.5f) * 7;
                        body.Ball(F(reach - 6 + k), 156, 5, 24, 0.12f);
                        body.Of(pale).Limb(F(reach - 6 + k), 158, 2.4f, F(reach - 6 + k * 1.15f), 166, 0.7f, 30, 0.3f).Of(null);
                    }
                }
            }
            // The head: skull, cheeks thrown wide, a ridge from the brow to the nose, the long muzzle over its jaw.
            float wide = guard ? 1.22f : 1, drop = roar ? 13 : 0;
            float C(float x) => M - (M - x) * wide;
            body.Limb(M, 60, 17 * wide, M, 68, 16 * wide, 12, -0.02f).Pair(M, C(97), 74, 9.5f, C(101), 80, 7, 14, -0.04f);
            body.PlatePair(M, 13, 0.4f, C(92), 72, C(80), 84, C(91), 81, C(88), 92, C(99), 84);
            if (roar)
            {
                body.Limb(M, 88 + drop, 8 * wide, M, 95 + drop, 6.2f * wide, 14, -0.05f);
                body.Plate(37, -0.2f, C(103), 88, C(121), 88, C(119), 104, C(105), 104);
                body.Of(pale).Plate(38, 0.55f, C(108), 96, C(116), 96, C(114.5f), 103, C(109.5f), 103);
                body.PlatePair(M, 44, 1, C(103.5f), 88, C(107), 89, C(105.6f), 98).PlatePair(M, 44, 0.95f, C(105), 106, C(108), 106, C(106), 98).Of(null);
            }
            else
            {
                body.Limb(M, 90, 7.6f * wide, M, 93, 6.4f * wide, 16, -0.1f);
                body.Of(pale).PlatePair(M, 44, 0.9f, C(104), 91, C(106.6f), 91.5f, C(105.4f), 97).Of(null);
            }
            body.Limb(M, 70, 9.4f * wide, M, 86, 8 * wide, 24, 0.02f).Limb(M, 56, 3.6f, M, 80, 3.4f, 38, 0.1f);
            body.Pair(M, C(105), 61, 4.4f, C(96), 57, 3.4f, 28, 0.2f);
            body.Plate(46, -0.15f, C(107), 82, C(117), 82, C(115), 87, M, 89, C(109), 87);
            // Its third eye, a crescent on the brow, and the two that burn.
            body.Of(pale).PlatePair(M, 47, 0.85f, M, 50, M - 4.5f, 55, M - 2.4f, 60, M, 62, M - 1.6f, 56);
            if (!shut) body.PlatePair(M, 48, 1.1f, C(106), 69.5f, C(97.5f), 64, C(95), 65.5f, C(98.5f), 69.5f);
            else body.PlatePair(M, 48, 0.5f, C(106), 69.5f, C(97), 67, C(97), 68.2f, C(105), 70.8f);
            body.Of(null);
            return body.Draw(r, width, width * 3 / 4, 0.64f, 1, worn * 0.27f, 0.95f, pale);
        }

        // The door in the floor, size its diameter: a rim cut with signs, and two leaves like the halves of a moon drawn
        // apart from a seam. Between them is the night below, with stars going round in it and light welling up its sides.
        static PixelImage FloorDoor(Rgba[] r, int size, int open, int worn)
        {
            var image = new PixelImage(size, size);
            var night = Ramp5(FxRamp.Night);
            float R = size / 2f, half = open == 0 ? 0.02f : open == 1 ? 0.24f : open == 2 ? 0.52f : 0.76f;
            const float Rim = 0.86f;
            int signs = 24;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    if (worn > 0 && PixelNoise.Value(x / 4, y / 4, 272) * 0.7f + PixelNoise.Value(x, y, 273) * 0.3f < worn * 0.26f) continue;
                    double angle = Math.Atan2(v, u);
                    float px = 1 / R;
                    if (far > Rim)
                    {
                        float k = (float)(angle / (Math.PI * 2) * signs + signs), part = k - (int)k, deep = (far - Rim) / (1 - Rim);
                        int sign = (int)(Noise((int)k % signs, 3, 274) * 4);
                        if (far > 1 - 2 * px || far < Rim + 1.6f * px) image[x, y] = r[worn > 1 ? 2 : 1];
                        else if (far > 1 - 4 * px || far < Rim + 3.4f * px) image[x, y] = r[4];
                        else
                        {
                            // The signs are the moon's faces: full, half, crescent, new.
                            float a = (part - 0.5f) * 2, b = (deep - 0.5f) * 2, far2 = a * a * 1.35f + b * b * 1.9f;
                            bool lit = far2 < 0.62f && (sign == 0 || sign == 1 && a > 0 || sign == 2 && (a - 0.45f) * (a - 0.45f) * 1.35f + b * b * 1.9f > 0.5f || sign == 3 && far2 > 0.3f);
                            if (lit) image[x, y] = r[worn > 1 ? 2 : sign == 0 ? 0 : 1];
                            else Soft(image, x, y, r[4], 0.92f);
                        }
                        continue;
                    }
                    // The gap has the shape of an eye, so the leaves are moons.
                    float gap = half * (float)Math.Sqrt(Math.Max(0, 1 - v * v / (Rim * Rim)));
                    float side = Math.Abs(u) - gap;
                    if (side < 0)
                    {
                        // Below: arms of stars going round, light at the edges.
                        float whirl = (float)Math.Sin(angle * 3 - Math.Log(far + 0.06) * 4.4), lit = 0.5f * whirl * (0.4f + far) + 0.2f;
                        if (side > -2.2f * px || open == 0) image[x, y] = r[0];
                        else if (side > -4.5f * px) image[x, y] = r[1];
                        else if (Noise(x, y, 275) > 0.9935f - 0.012f * Math.Max(0, whirl)) image[x, y] = Noise(x, y, 276) > 0.5f ? r[0] : r[1];
                        else if (lit > 0.34f) image[x, y] = Thin(x, y, (lit - 0.34f) * 3.2f) ? r[2] : r[3];
                        else image[x, y] = Thin(x, y, Math.Clamp(0.5f + lit, 0, 1)) ? r[4] : night[4];
                        continue;
                    }
                    // A leaf: dark, its edges alight, ringed with lines that follow the round, a crescent cut in it.
                    float dim = 0.80f + 0.14f * far - 0.06f * v, line = far * 7;
                    float cu = Math.Abs(u) - 0.62f, moon = cu * cu + v * v, bite = (cu + 0.09f) * (cu + 0.09f) + v * v;
                    if (side < 3 * px) image[x, y] = r[side < 1.6f * px ? 0 : 2];
                    else if (open < 2 && moon < 0.036f && bite > 0.027f) image[x, y] = r[1];
                    else if (Math.Abs(line - (float)Math.Round(line)) < 7 * px * 0.8f && (int)Math.Round(line) % 2 == 1) image[x, y] = r[3];
                    else Soft(image, x, y, Shade5(r, dim, x, y), 0.94f);
                }
            }
            return image;
        }

        // A beast at full stretch going right, size its length (its height is six tenths): wolf's head, high shoulders,
        // legs that gather and reach by the stride, and a mane and a tail that are already fire.
        static PixelImage RunningBeast(Rgba[] r, int width, int stride, int worn, bool left)
        {
            var body = new FxSculpture(width / 160f);
            // 0 gathered under it, 1 the forelegs out, 2 full stretch, 3 the hind legs coming on.
            float reach = stride == 0 ? -0.5f : stride == 1 ? 0.5f : stride == 2 ? 1 : 0.1f, lift = stride == 2 ? 3 : stride == 0 ? -3 : 0;
            body.At(0, 4 - lift);
            // Tail and mane, streaming back.
            for (int i = 0; i < 5; i++)
                body.Limb(36, 44, 6.5f - i * 0.5f, 20 - i, 34 + i * 5, 6 - i * 0.5f, -6 + i, -0.08f + 0.06f * (i & 1)).Limb(20 - i, 34 + i * 5, 6 - i * 0.5f, 3 + (i & 1) * 6, 22 + i * 11, 0.6f, -6 + i, 0.14f);
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 10; i++)
                {
                    float bx = 126 - i * 6.6f, by = 23 + i * 1.5f + row * 11, length = 30 - i * 1.5f + 8 * Noise(i, stride + row * 7, 277);
                    body.Limb(bx, by + 4, 7.4f, bx - length * 0.5f, by - 3 + row * 3, 5, 14 - i + row * 3, -0.06f + 0.1f * (i & 1)).Limb(bx - length * 0.5f, by - 3 + row * 3, 5, bx - length, by - 9 + row * 9 - 5 * Noise(i, stride, 278), 0.6f, 14 - i + row * 3, 0.16f);
                }
            // Trunk: deep chest, a tucked belly, haunches.
            body.Limb(102, 44, 17, 74, 45, 13.5f).Limb(74, 45, 13.5f, 46, 46, 14.5f, 1).Limb(108, 38, 13, 124, 30, 10.5f, 3);
            // Legs, the far pair darker.
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? reach * 0.72f - 0.16f : reach, z = i == 0 ? -10 : 8, l = i == 0 ? -0.24f : 0;
                float kx = 112 + s * 16, ky = 63 - Math.Max(0, s) * 8, fx = 114 + s * 38, fy = 82 - Math.Max(0, s) * 17;
                body.Limb(105, 50, 11, kx, ky, 5.4f, z, l).Limb(kx, ky, 5, fx, fy, 3, z, l).Limb(fx, fy, 4.6f, fx + 6, fy + 1, 3, z + 2, l + 0.15f);
                float hx = 41 - s * 12, hy = 65 - Math.Max(0, s) * 5, gx = 42 - s * 36, gy = 83 - Math.Max(0, s) * 13;
                body.Limb(48, 49, 13, hx, hy, 5.6f, z, l).Limb(hx, hy, 5, gx, gy, 3, z, l).Limb(gx, gy, 4.4f, gx + 5, gy + 2, 3, z + 2, l + 0.15f);
            }
            WolfHead(body, 132, 27, 1);
            var image = body.Draw(r, width, width * 6 / 10, 0.8f, 1, worn * 0.27f);
            if (!left) return image;
            var turned = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++) turned[x, y] = image[image.Width - 1 - x, y];
            return turned;
        }

        // A wolf's head from the side, going right, its brow at x, y: jaws apart, ears up and back, an eye like a coal.
        static void WolfHead(FxSculpture body, float x, float y, float k)
        {
            var pale = Ramp5(FxRamp.Holy);
            float X(float v) => x + v * k;
            float Y(float v) => y + v * k;
            body.Ball(X(0), Y(1), 13 * k, 18 * k).Limb(X(5), Y(3), 8.4f * k, X(21), Y(3), 4.6f * k, 21 * k, 0.05f).Limb(X(0), Y(9), 8 * k, X(15), Y(17), 3.2f * k, 15 * k, -0.1f);
            body.Limb(X(-4), Y(7), 7 * k, X(-13), Y(16), 0.8f * k, 24 * k, 0.05f).Limb(X(-7), Y(2), 7 * k, X(-19), Y(8), 0.8f * k, 22 * k, 0.12f);
            body.Plate(32 * k, 0.5f, X(-1), Y(-8), X(-13), Y(-24), X(-12), Y(-4)).Plate(33 * k, 0.05f, X(-4), Y(-9), X(-11), Y(-18), X(-10), Y(-6)).Plate(15 * k, 0.3f, X(5), Y(-9), X(-3), Y(-22), X(-5), Y(-6));
            body.Plate(14 * k, -0.3f, X(6), Y(6), X(22), Y(6), X(14), Y(14), X(5), Y(12)).Plate(36 * k, -0.2f, X(21), Y(-2.5f), X(26.5f), Y(0), X(23), Y(4));
            body.Of(pale).Plate(36 * k, 1, X(16), Y(6), X(20), Y(6), X(18.4f), Y(12.5f)).Plate(36 * k, 1, X(9), Y(6.5f), X(12), Y(6.5f), X(11), Y(11)).Plate(36 * k, 0.9f, X(13), Y(14.5f), X(16), Y(15), X(14.6f), Y(9.5f));
            body.Plate(40 * k, 1.1f, X(1), Y(-4), X(9), Y(-0.6f), X(7), Y(1.6f), X(2), Y(-0.6f)).Of(null);
        }

        // A field of heat for flame shapes: each tongue a tapering line, warm at its root.
        static void Tongue(float[] heat, int size, float x0, float y0, float w0, float x1, float y1, float w1, float h0, float h1)
        {
            float reach = Math.Max(w0, w1) + 1, dx = x1 - x0, dy = y1 - y0, length = Math.Max(0.01f, dx * dx + dy * dy);
            for (int y = Math.Max(0, (int)(Math.Min(y0, y1) - reach)); y <= Math.Min(size - 1, (int)(Math.Max(y0, y1) + reach)); y++)
            {
                for (int x = Math.Max(0, (int)(Math.Min(x0, x1) - reach)); x <= Math.Min(size - 1, (int)(Math.Max(x0, x1) + reach)); x++)
                {
                    float k = Math.Clamp(((x + 0.5f - x0) * dx + (y + 0.5f - y0) * dy) / length, 0, 1), u = x + 0.5f - x0 - dx * k, v = y + 0.5f - y0 - dy * k;
                    float far = (float)Math.Sqrt(u * u + v * v) / Math.Max(0.5f, w0 + (w1 - w0) * k);
                    if (far < 1) heat[y * size + x] = Math.Max(heat[y * size + x], (1 - far * far * 0.75f) * (h0 + (h1 - h0) * k));
                }
            }
        }

        static PixelImage FromHeat(Rgba[] r, float[] heat, int size, int worn)
        {
            var image = new PixelImage(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float hot = heat[y * size + x];
                    if (hot <= 0.04f || worn > 0 && PixelNoise.Value(x / 3, y / 3, 279) * 0.7f + PixelNoise.Value(x, y, 280) * 0.3f < worn * 0.25f) continue;
                    hot -= worn * 0.13f;
                    if (hot > 0.78f) image[x, y] = r[0];
                    else if (hot > 0.55f) image[x, y] = r[Thin(x, y, (hot - 0.55f) * 4) ? 1 : 2];
                    else if (hot > 0.34f) image[x, y] = r[Thin(x, y, (hot - 0.34f) * 5) ? 2 : 3];
                    else Soft(image, x, y, r[3], 0.25f + hot * 2);
                }
            }
            return image;
        }

        // A ring of will-o'-wisps chasing each other, size its diameter: round heads, each with a tail bent along the round
        // and licking outward, and a thread of light that they run on.
        static PixelImage CallFireRing(Rgba[] r, int size, int variant, int worn)
        {
            var heat = new float[size * size];
            float middle = size / 2f, R = middle * 0.8f;
            int count = Math.Clamp(size / 16, 7, 18), bends = 7;
            float thick = Math.Min(middle * 0.105f, 9.5f), arc = 1.15f / count;
            for (int i = 0; i < count; i++)
            {
                double a = (i + variant * 0.25) / count * Math.PI * 2;
                float big = 0.75f + 0.45f * Noise(i, variant, 281), px = 0, py = 0, pw = 0;
                for (int k = 0; k <= bends; k++)
                {
                    float u = k / (float)bends;
                    double b = a - u * arc * Math.PI * 2;
                    float far = R + u * u * middle * 0.19f * (0.6f + 0.6f * Noise(i, k, 282)), w = thick * big * (1 - u) * (1 - 0.3f * u) + 0.6f;
                    float x = middle + (float)Math.Cos(b) * far, y = middle + (float)Math.Sin(b) * far;
                    if (k > 0) Tongue(heat, size, px, py, pw, x, y, w, 1 - 0.6f * (u - 1f / bends), 1 - 0.6f * u);
                    px = x; py = y; pw = w;
                }
            }
            var image = FromHeat(r, heat, size, worn);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - middle, v = y + 0.5f - middle, off = (float)Math.Sqrt(u * u + v * v) - R * 0.93f;
                    if (off > -1 && off < 1 && image[x, y].A == 0 && Noise(x / 3, y / 3, 283) > worn * 0.3f) image[x, y] = r[worn > 1 ? 3 : 2];
                    else if (off <= -1 && off > -middle * 0.12f && image[x, y].A == 0) Soft(image, x, y, r[3], (1 + off / (middle * 0.12f)) * 0.55f * (1 - worn * 0.3f));
                }
            return image;
        }

        // The spirit of a beast going right, size its length (it is drawn in a square): a wolf's head, and behind it nothing
        // but fire in waving ends. Variants 2 and 3 are head down, for one that is turned to fly left.
        static PixelImage Wraith(Rgba[] r, int size, int variant, int worn)
        {
            var heat = new float[size * size];
            float s = size / 100f, wave = (variant & 1) * 2.4f;
            for (int n = 0; n < 5; n++)
            {
                float px = 76, py = 50, pw = 14;
                for (int k = 1; k <= 12; k++)
                {
                    float u = k / 12f, x = 76 - u * (73 - 11 * Math.Abs(n - 2)), y = 50 + (n - 2) * 11 * u * (1.3f - 0.3f * u) + (float)Math.Sin(u * 5.4f + wave + n * 0.8f) * 7 * u, w = (13 - 2.4f * Math.Abs(n - 2)) * (1 - u) * (1 - 0.3f * u) + 0.4f;
                    Tongue(heat, size, px * s, py * s, pw * s, x * s, y * s, w * s, 0.86f - 0.55f * (u - 1 / 12f), 0.86f - 0.55f * u);
                    px = x; py = y; pw = w;
                }
            }
            var fire = FromHeat(r, heat, size, worn);
            var body = new FxSculpture(s);
            WolfHead(body, 74, 47, 0.92f);
            var head = body.Draw(r, size, size, 1, 1, worn * 0.27f);
            var image = new PixelImage(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    image[x, variant > 1 ? size - 1 - y : y] = head[x, y].A > 0 ? head[x, y] : fire[x, y];
            return image;
        }

        // Four furrows torn side by side, size their length, bowed and tapering at both ends, going right.
        static PixelImage ClawMarks(Rgba[] r, int size, int variant, int worn)
        {
            var heat = new float[size * size];
            float s = size / 100f;
            for (int n = 0; n < 4; n++)
            {
                float px = 0, py = 0, pw = 0, off = (n - 1.5f) * 17, from = 4 + 5 * Math.Abs(n - 1.3f), until = 97 - 6 * Math.Abs(n - 1.8f) - variant * 2;
                for (int k = 0; k <= 10; k++)
                {
                    float u = k / 10f, x = from + (until - from) * u, y = 50 + off * (0.55f + 0.45f * (float)Math.Sin(u * Math.PI)) + 13 * (float)Math.Sin(u * Math.PI) - 6, w = 6.2f * (float)Math.Sin((u * 0.95f + 0.025f) * Math.PI) * (worn > 1 ? 0.6f : 1) + 0.4f;
                    if (k > 0) Tongue(heat, size, px * s, py * s, pw * s, x * s, y * s, w * s, 0.55f + 0.5f * u, 0.6f + 0.5f * u);
                    px = x; py = y; pw = w;
                }
            }
            return FromHeat(r, heat, size, worn);
        }
    }
}

using System;

namespace Game.Client
{
    // The cryomancer's great shapes (Docs/PlayerMotion.md 4): the queen of the ice, a wall of ice as wide as the screen, a
    // stand of crystal as tall as a tree, the six-armed flake that opens over a floor, a crown of spikes bursting outward,
    // and the hand that closes. All of it is cut ice: long six-sided bars with a lit face, a pale one and a dark one.
    static partial class SkillFxArt
    {
        // Frames. The queen: her pose (0 bowed, 1 arms lifted, 2 palms pressed down, 3 the fist closed), +4 burning, +8 per step worn.
        public const int IceQueen = 0, IceBerg = 64, IceSpire = 128, IceFlake = 192, IceBurst = 256, IceHand = 320;

        // How tall a wall of ice is for its width.
        public const float BergTall = 0.42f;

        // The other shapes: which of four (a flake: how far grown; a hand: how far closed), and how far spent (0 whole to 3).
        public static int IceFrame(int kind, int variant, int spent) => kind + (variant & 3) + 4 * Math.Clamp(spent, 0, 3);

        static partial void CryomancerArt(ref PixelImage image, Rgba[] r, int size, int frame)
        {
            if (CryomancerFigureArt(ref image, size, frame)) return;
            int kind = frame & ~63, variant = frame & 3, spent = frame >> 2 & 3;
            image = kind == IceQueen ? Queen(r, size, variant, (frame & 4) != 0, frame >> 3 & 3)
                : kind == IceBerg ? Berg(r, size, variant, spent)
                : kind == IceSpire ? Spire(r, size, variant, spent)
                : kind == IceFlake ? Flake(r, size, variant, spent)
                : kind == IceBurst ? Burst(r, size, variant, spent)
                : Hand(r, size, variant, spent);
        }

        // One bar of ice from its foot to its point. Dim is how far into the dark it stands (0 near and lit to 1), fade how
        // much of its foot goes to nothing, spent how far it has cracked.
        static void Bar(PixelImage image, Rgba[] r, float bx, float by, float tx, float ty, float half, float dim, int seed, int spent, float fade = 0.2f, float solid = 0.96f)
        {
            float ax = tx - bx, ay = ty - by, length = (float)Math.Sqrt(ax * ax + ay * ay);
            if (length < 2 || half < 0.6f) return;
            ax /= length;
            ay /= length;
            float shoulder = 1 - Math.Min(0.4f, (1.5f + Noise(seed, 1, 261)) * half / length), ridge = -0.28f + 0.3f * Noise(seed, 2, 261), peak = -0.35f + 0.7f * Noise(seed, 3, 261);
            // The side turned to the light, up and to the left.
            float turned = ay * -0.45f + ax * 0.9f > 0 ? 1 : -1;
            if (Math.Abs(ax) < 0.4f) turned = 1;
            int left = Math.Max(0, (int)(Math.Min(bx, tx) - half - 1)), right = Math.Min(image.Width - 1, (int)(Math.Max(bx, tx) + half + 1));
            int top = Math.Max(0, (int)(Math.Min(by, ty) - half - 1)), bottom = Math.Min(image.Height - 1, (int)(Math.Max(by, ty) + half + 1));
            float thin = 1 / half;
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    float px = x + 0.5f - bx, py = y + 0.5f - by, k = (px * ax + py * ay) / length, s = (px * -ay + py * ax) / half * turned;
                    if (k < 0 || k > 1) continue;
                    float u = k <= shoulder ? 0 : (k - shoulder) / (1 - shoulder), low = -1 + (1 + peak) * u, high = 1 - (1 - peak) * u;
                    if (s < low || s > high) continue;
                    if (spent > 0 && Noise((int)(k * length) / 5 + seed, (int)((s + 1) * half) / 4, 262) * 0.7f + Noise(x, y, 263) * 0.3f < 0.24f * (spent - 1)) continue;
                    float seam = ridge + (peak - ridge) * u, light;
                    bool edge = s - low < thin || high - s < thin;
                    if (Math.Abs(s - seam) < thin * 0.7f && half > 2.5f) light = 0.98f;
                    else if (s < seam) light = u > 0 ? 0.95f : 0.76f - 0.3f * (1 - k) + 0.12f * (s < (low + seam) / 2 ? 1 : 0);
                    else light = u > 0 ? 0.52f : 0.36f - 0.2f * (1 - k) + (s > 0.55f ? 0.1f : 0);
                    // Planes inside it that catch the light, and the cracks once it is struck.
                    float band = Frac(k * length / (half * 5.5f + 6) + s * 0.35f + Noise(seed, 4, 261));
                    if (band < 0.09f && u <= 0) light += 0.22f;
                    if (spent > 0 && half > 3)
                    {
                        // One long crack climbing it, kinked, and a few short ones off it.
                        float way = k * length / (half * 1.1f) + Noise(seed, 5, 261) * 7, zig = Math.Abs(Frac(way * 0.5f) * 2 - 1) * 0.8f - 0.4f + 0.5f * (Noise((int)way, seed, 281) - 0.5f);
                        if (Math.Abs(s - zig) < thin * 1.1f || Noise((int)way, seed, 282) > 0.5f && s > zig && Math.Abs(Frac(way) - 0.2f - (s - zig) * 0.35f) < thin * 0.6f) light = 1;
                    }
                    float level = fade <= 0 ? 1 : Math.Min(1, k / fade);
                    if (edge) Soft(image, x, y, r[dim > 0.6f ? 2 : s < seam ? 0 : dim > 0.3f ? 2 : 1], level * solid);
                    else Soft(image, x, y, Shade5(r, Math.Min(0.99f, 0.96f - light + dim * 0.55f), x, y), level * solid);
                }
            }
        }

        static float Frac(float v) => v - (float)Math.Floor(v);

        // The queen from the waist up, size her width (her height is 0.8 of it): a fan of ice standing behind her, a tall
        // crown, hair falling past her shoulders, a gown that is spikes below.
        static PixelImage Queen(Rgba[] r, int width, int pose, bool burning, int worn)
        {
            const float M = 112;
            float nod = pose == 0 ? 4 : 0;
            var body = new FxSculpture(width / 224f).At(0, 6);
            void Blade(float x, float y, float angle, float length, float half, float z, float light)
            {
                float sin = (float)Math.Sin(angle * Math.PI / 180), cos = -(float)Math.Cos(angle * Math.PI / 180);
                float tx = x + sin * length, ty = y + cos * length, mx = x + sin * length * 0.62f, my = y + cos * length * 0.62f, nx = -cos * half, ny = sin * half;
                body.Plate(z, light, x - nx * 0.5f, y - ny * 0.5f, mx - nx, my - ny, tx, ty, x, y);
                body.Plate(z + 0.1f, light - 0.36f, x + nx * 0.5f, y + ny * 0.5f, mx + nx, my + ny, tx, ty, x, y);
            }
            // The fan: long blades and short ones between, wider the lower they lie.
            for (int i = -7; i <= 7; i++)
            {
                bool tall = (i & 1) == 0;
                Blade(M + i * 2.2f, 84, i * 15.5f, (tall ? 84 : 60) - Math.Abs(i) * (tall ? 1.6f : 0.4f), tall ? 6.5f : 5, tall ? -40 : -36, tall ? 0.52f : 0.38f);
            }
            // Hair: sheets of it cut like glass, falling past the shoulders to points.
            for (int side = -1; side <= 1; side += 2)
            {
                float H(float x) => M + side * x;
                body.Plate(-6, 0.3f, H(6), 34 + nod, H(16), 38 + nod, H(27), 66, H(33), 104, H(29), 128, H(22), 96, H(12), 66);
                body.Plate(17, 0.7f, H(8), 36 + nod, H(14.5f), 42 + nod, H(19), 64, H(23), 92, H(19), 126, H(15.5f), 92, H(11.5f), 62 + nod / 2);
                body.Plate(18, 0.44f, H(14.5f), 42 + nod, H(18), 50 + nod, H(24), 72, H(28), 100, H(25), 140, H(23), 92, H(19), 64);
                body.Plate(19, 0.9f, H(9.5f), 38 + nod, H(11.5f), 41 + nod, H(16.5f), 68, H(18.4f), 96, H(15), 68);
            }
            // Neck, chest, the narrow waist, the bodice cut to a point.
            body.Limb(M, 62 + nod / 2, 4.6f, M, 78, 5, 6, -0.12f);
            body.Pair(M, M - 4, 80, 8, 88, 83, 7, 4, 0.04f).Pair(M, 102, 96, 10.5f, 103, 99, 10, 10, -0.02f).Limb(M, 104, 15, M, 126, 11.5f, 2, -0.06f);
            body.Plate(24, 0.62f, M, 90, 104, 100, 107, 122, M, 134).Plate(24, 0.3f, M, 90, 120, 100, 117, 122, M, 134);
            body.Plate(26, 0.98f, M, 82, 108.5f, 87.5f, M, 93, 115.5f, 87.5f);
            // The gown, opening in blades.
            for (int i = -4; i <= 4; i++) Blade(M + i * 4.6f, 122, 180 - i * 15, 62 - Math.Abs(i) * 2, 9, 8 - Math.Abs(i) * 2, i <= 0 ? 0.56f : 0.44f);
            // Shoulders of ice.
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 4; i++) Blade(M + side * (25 + i * 2), 85 + i * 2, side * (22 + i * 25), 31 - i * 3, 4.6f, 20 - i, 0.72f - 0.06f * i);
            // The arms.
            for (int side = 0; side < 2; side++)
            {
                float F(float x) => side == 0 ? x : 2 * M - x;
                float hx, hy, way;
                if (pose == 0)
                {
                    // Folded, the hands met below the breast.
                    body.Limb(F(86), 86, 6, F(76), 110, 4.8f, 14).Limb(F(76), 110, 4.8f, F(101), 119, 3.4f, 28, 0.08f);
                    body.Limb(F(101), 119, 3.8f, F(108), 117, 3.4f, 32, 0.2f);
                    continue;
                }
                if (pose == 3 && side == 1)
                {
                    // The fist, held up beside her face.
                    body.Limb(F(86), 86, 6, F(66), 102, 5, 16).Limb(F(66), 102, 5, F(62), 74, 4, 30, 0.08f);
                    body.Ball(F(61), 66, 8.4f, 40, 0.16f);
                    for (int k = 0; k < 4; k++) body.Limb(F(55.5f + 4 * k), 62, 2.5f, F(56 + 3.7f * k), 68, 2.3f, 46, 0.3f);
                    body.Limb(F(68), 70, 2.6f, F(59), 71.5f, 2.3f, 48, 0.36f);
                    continue;
                }
                if (pose == 1)
                {
                    body.Limb(F(86), 86, 6, F(56), 88, 5, 14).Limb(F(56), 88, 5, F(36), 62, 3.6f, 22, 0.08f);
                    (hx, hy, way) = (34, 58, -28);
                }
                else
                {
                    body.Limb(F(86), 86, 6, F(60), 100, 5, 14).Limb(F(60), 100, 5, F(32), 108, 3.6f, 24, 0.08f);
                    (hx, hy, way) = (28, 109, pose == 3 ? -110 : -165);
                }
                // A long hand: five fingers opened, each ending in a point.
                body.Limb(F(hx), hy, 5, F(hx - 2), hy, 4.4f, 30, 0.18f);
                for (int k = 0; k < 5; k++)
                {
                    float a = (way + (k - 2) * 24) * (float)Math.PI / 180, sin = (float)Math.Sin(a), cos = -(float)Math.Cos(a), reach = k == 4 ? 10 : 15 - Math.Abs(k - 1.5f);
                    body.Limb(F(hx + sin * 3), hy + cos * 3, 2.2f, F(hx + sin * reach), hy + cos * reach, 0.9f, 31, 0.34f);
                }
            }
            // The head: a narrow face, brows, a straight nose, a small mouth; the crown grown out of the brow.
            float n = nod;
            body.Limb(M, 38 + n, 13, M, 44 + n, 12.4f, 4, 0.02f).Limb(M, 46 + n, 10.4f, M, 57 + n, 6, 14, 0.14f);
            body.PlatePair(M, 40, 0.42f, 103, 45.5f + n, 110, 47.6f + n, 110, 46.4f + n, 103, 43.8f + n);
            body.Limb(M, 47 + n, 1.4f, M, 54 + n, 1.7f, 26, 0.26f).Plate(41, 0.34f, 109, 59.4f + n, M, 58.6f + n, 115, 59.4f + n, M, 61 + n);
            if (pose == 0 && !burning) body.PlatePair(M, 41, 0.1f, 103.4f, 49.6f + n, 109.6f, 50.4f + n, 109.4f, 51.8f + n, 104, 51 + n);
            else body.PlatePair(M, 41, burning ? 1 : 0.02f, 102.6f, 47.2f + n, 109.8f, 50 + n, 109, 52 + n, 103.6f, 50.6f + n);
            for (int i = -3; i <= 3; i++) Blade(M + i * 3.7f, 38 + n + Math.Abs(i) * 1.2f, i * 11, i == 0 ? 36 : (i & 1) == 0 ? 25 - Math.Abs(i) : 17, i == 0 ? 4.4f : 3.2f, 34 - Math.Abs(i), 0.9f);
            body.Plate(43, 1, M, 32 + n, 109, 36.5f + n, M, 41 + n, 115, 36.5f + n);
            return body.Draw(r, width, width * 4 / 5, 0.72f, 1, worn * 0.26f);
        }

        // A wall of ice, size its width (BergTall is its height): three ranks of bars leaning out from the tallest.
        // Spent 1 is cracked through, 2 and 3 coming down.
        static PixelImage Berg(Rgba[] r, int width, int variant, int spent)
        {
            int height = (int)(width * BergTall);
            var image = new PixelImage(width, height);
            float s = width / 320f, crest = 0.4f + 0.2f * Noise(variant, 1, 264);
            for (int rank = 0; rank < 3; rank++)
            {
                int count = rank == 0 ? 11 : rank == 1 ? 13 : 17;
                for (int j = 0; j < count; j++)
                {
                    // From the ends to the middle, so the tallest stand in front.
                    int i = (j & 1) == 0 ? j / 2 : count - 1 - j / 2;
                    float at = (i + 0.2f + 0.6f * Noise(i, rank * 4 + variant, 265)) / count, off = at - crest, tall = 1 - 1.15f * Math.Abs(off) - 0.5f * off * off;
                    tall *= (rank == 0 ? 0.98f : rank == 1 ? 0.74f : 0.42f) * (0.72f + 0.36f * Noise(i, rank * 4 + variant, 266));
                    if (spent > 1) tall *= 1 - (0.12f + 0.4f * Noise(i, rank, 267)) * (spent - 1);
                    float half = (rank == 0 ? 17 : rank == 1 ? 14 : 9) * (0.7f + 0.6f * Noise(i, rank * 4 + variant, 268)) * s, foot = height * (rank == 0 ? 0.94f : rank == 1 ? 0.98f : 1);
                    float x = (0.07f + 0.86f * at) * width, lean = off * (0.35f + 0.2f * rank) * tall * height + (spent > 1 ? (Noise(i, rank, 269) - 0.5f) * 40 * s : 0);
                    Bar(image, r, x, foot, x + lean, Math.Max(1, foot - tall * height), half, rank == 0 ? 0.62f : rank == 1 ? 0.3f : 0.05f, i * 7 + rank * 31 + variant, spent, rank == 2 ? 0.3f : 0.18f);
                }
            }
            return image;
        }

        // A stand of crystal, size its height (its width is 0.75 of it): one great bar and its young round its foot.
        static PixelImage Spire(Rgba[] r, int height, int variant, int spent)
        {
            int width = height * 3 / 4;
            var image = new PixelImage(width, height);
            float mid = width / 2f, s = height / 128f, sway = (Noise(variant, 1, 270) - 0.5f) * 16 * s;
            for (int i = 0; i < 9; i++)
            {
                // Behind, the great one, then in front.
                bool front = i > 4;
                if (i == 4) { Bar(image, r, mid, height - 3 * s, mid + sway, 1, 12 * s, 0.02f, variant * 3 + 1, spent, 0.1f); continue; }
                float side = (i & 1) == 0 ? -1 : 1, rank = i < 4 ? i / 2 : (i - 5) / 2, tall = (front ? 0.4f - 0.1f * rank : 0.76f - 0.2f * rank) * (0.8f + 0.35f * Noise(i, variant, 271));
                float x = mid + side * ((front ? 9 : 7) + rank * 9) * s, lean = side * (front ? 15 + 12 * rank : 14 + 13 * rank) * s;
                Bar(image, r, x, height - (front ? 0 : 5) * s, x + lean, height - tall * height, (front ? 6.5f : 8) * (0.8f + 0.4f * Noise(i, variant, 272)) * s, front ? 0.05f : 0.42f, i * 5 + variant, spent, 0.16f);
            }
            return image;
        }

        // The flake that opens over a floor, size its width: six arms with their branches, plates of ice between them. Grown 0 to 3;
        // spent 1 is cracked, 2 and 3 are plates drifting apart.
        static PixelImage Flake(Rgba[] r, int size, int grown, int spent)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, reach = 0.4f + 0.2f * grown, line = Math.Max(0.9f, size / 150f) / R;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - R) / R, v = (y + 0.5f - R) / R, far = (float)Math.Sqrt(u * u + v * v);
                    if (far >= 1) continue;
                    double angle = Math.Atan2(v, u) + Math.PI / 6 + Math.PI * 4;
                    int arm = (int)(angle / (Math.PI / 3));
                    double off = angle - arm * Math.PI / 3 - Math.PI / 6;
                    // Along the nearest arm, and across it.
                    float along = far * (float)Math.Cos(off), across = Math.Abs(far * (float)Math.Sin(off)), light = 0, level = 0;
                    if (along < reach)
                    {
                        if (across < line * (2.6f - 1.7f * along / reach)) { light = 1; level = 1; }
                        // The branches, longest near the middle of the arm.
                        for (int k = 1; k < 7 && level < 1; k++)
                        {
                            float root = k * 0.135f, length = 0.05f + 0.24f * (float)Math.Sin(Math.Min(1, root / reach) * Math.PI * 0.86);
                            if (root > reach - 0.04f) break;
                            float bx = along - root, by = across, d = bx * 0.5f + by * 0.866f, e = Math.Abs(bx * 0.866f - by * 0.5f);
                            if (d > 0 && d < length && e < line * (1.7f - 0.9f * d / length)) { light = 0.8f; level = 0.95f; }
                        }
                        // A hexagon at its heart, and another half way.
                        float hex = far * (float)Math.Cos(off);
                        if (Math.Abs(hex - 0.17f) < line * 1.3f || reach > 0.7f && Math.Abs(hex - 0.52f) < line) { light = Math.Max(light, 0.75f); level = 0.95f; }
                    }
                    // Plates of ice under it: cut by straight cracks, their near edges lit.
                    float rim = Math.Min(0.99f, reach + 0.02f) * (0.86f + 0.12f * (float)Math.Cos(off * 6) + 0.1f * Noise((int)(angle * 7), 1, 273));
                    if (far < rim)
                    {
                        float first = 9, second = 9;
                        int whose = 0;
                        const float cell = 0.2f;
                        int cx = (int)Math.Floor(u / cell), cy = (int)Math.Floor(v / cell);
                        for (int j = -1; j <= 1; j++)
                            for (int i = -1; i <= 1; i++)
                            {
                                float qx = (cx + i + Noise(cx + i + 40, cy + j + 40, 274)) * cell - u, qy = (cy + j + Noise(cx + i + 40, cy + j + 40, 275)) * cell - v, d = (float)Math.Sqrt(qx * qx + qy * qy);
                                if (d < first) { second = first; first = d; whose = (cx + i + 40) * 97 + cy + j; }
                                else if (d < second) second = d;
                            }
                        float gap = second - first, wide = line * (spent == 0 ? 0.8f : 0.5f + 1.1f * spent), tone = Noise(whose, 2, 276);
                        if (spent > 1 && tone < 0.3f * (spent - 1)) { if (spent > 1) continue; }
                        if (gap < wide)
                        {
                            if (spent == 1) { light = 1; level = 1; }
                            else if (spent > 1) continue;
                            else if (level <= 0) { light = 0.62f; level = 0.75f; }
                        }
                        else if (level <= 0)
                        {
                            light = 0.2f + 0.26f * tone + (gap < wide + line * 1.4f ? 0.2f : 0) + (Frac((u + v) * 3.4f + tone) < 0.13f ? 0.2f : 0);
                            level = (0.5f + 0.3f * tone) * Math.Min(1, (rim - far) * 9 + 0.35f);
                        }
                    }
                    if (level > 0) Soft(image, x, y, Shade5(r, 0.98f - light, x, y), level);
                }
            }
            return image;
        }

        // A crown of spikes leaping outward from an empty middle, size its width; spent 1 cracked, 2 and 3 flying to pieces.
        static PixelImage Burst(Rgba[] r, int size, int variant, int spent)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f;
            const int count = 22;
            for (int rank = 0; rank < 2; rank++)
            {
                for (int j = 0; j < count; j++)
                {
                    // Those at the back first.
                    int i = (count * 3 / 4 + ((j & 1) == 0 ? j / 2 : count - 1 - j / 2)) % count;
                    if ((i & 1) != rank) continue;
                    float angle = (i + 0.7f * Noise(i, variant, 277)) / count * (float)Math.PI * 2, cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
                    float from = (rank == 0 ? 0.46f : 0.38f) + 0.1f * spent, to = (rank == 0 ? 0.99f : 0.78f) - 0.2f * Noise(i, variant, 278);
                    if (spent > 1) from = Math.Min(to - 0.12f, from + 0.12f * Noise(i, 3, 278));
                    float half = Math.Max(1.6f, size / 256f * (rank == 0 ? 9.5f : 7) * (0.7f + 0.6f * Noise(i, variant, 279)));
                    Bar(image, r, R + cos * from * R, R + sin * from * R, R + cos * to * R, R + sin * to * R, half, (sin < -0.2f ? 0.3f : 0.04f) + 0.1f * spent, i * 3 + variant, spent, spent > 1 ? 0 : 0.35f);
                }
            }
            return image;
        }

        // A hand of ice as big as a house, size its width (and height), its back to us: closed 0 open, 1 closing, 2 shut, 3 shut and cracked.
        static PixelImage Hand(Rgba[] r, int size, int closed, int spent)
        {
            var hand = new FxSculpture(size / 128f).At(0, 2);
            float shut = Math.Min(1, closed / 2f);
            // The wrist, in a cuff of spikes.
            hand.Limb(64, 96, 17, 64, 126, 19, -4, -0.1f);
            for (int i = -3; i <= 3; i++)
            {
                float x = 64 + i * 8.5f, tip = x + i * 5.5f, top = 90 + Math.Abs(i) * 3.5f;
                hand.Plate(30 - Math.Abs(i), 0.72f, x - 5.5f, 118, tip, top, x, 122).Plate(30.1f - Math.Abs(i), 0.32f, x + 5.5f, 118, tip, top, x, 122);
            }
            // The palm.
            hand.Limb(52, 80, 19, 52, 66, 16, 2, 0.02f).Limb(76, 80, 19, 76, 66, 15, 0, -0.04f).Limb(64, 72, 20, 64, 88, 18, 3);
            for (int k = 0; k < 4; k++)
            {
                float off = k - 1.5f, kx = 64 + off * 13.5f, ky = 54 + Math.Abs(off + 0.3f) * 3.2f, thick = k == 3 ? 6.4f : 7.6f;
                hand.Ball(kx, ky, thick + 1.6f, 14, 0.14f);
                if (closed < 2)
                {
                    // Straight and spread, then hooked.
                    float spread = off * (closed == 0 ? 15 : 7), length = (k == 3 ? 19 : k == 1 || k == 2 ? 26 : 23) * (1 - 0.32f * shut), a = spread * (float)Math.PI / 180, sin = (float)Math.Sin(a), cos = (float)Math.Cos(a);
                    float mx = kx + sin * length, my = ky - cos * length, bend = closed == 0 ? 0.3f : 1.6f, tx = mx + (float)Math.Sin(a * 0.4f) * length * 0.8f - off * bend * 3, ty = my - length * (closed == 0 ? 0.86f : 0.1f);
                    hand.Limb(kx, ky, thick, mx, my, thick * 0.84f, 10, 0.04f).Ball(mx, my, thick * 0.98f, 13, 0.16f).Limb(mx, my, thick * 0.8f, tx, ty, 1, closed == 0 ? 9 : 22, 0.14f);
                }
                else
                {
                    // Folded over: the knuckles above, the fingers' ends under them.
                    hand.Limb(kx, ky - 3, thick + 0.8f, kx, ky + 13, thick, 22, 0.08f).Limb(kx - off, ky + 17, thick - 0.4f, kx - off * 1.4f, ky + 24, thick - 1.4f, 26, -0.02f);
                }
            }
            // The thumb.
            if (closed == 0) hand.Limb(40, 84, 9.5f, 24, 66, 7.6f, 8, 0.04f).Ball(24, 66, 8, 11, 0.14f).Limb(24, 66, 7, 14, 44, 1.2f, 10, 0.14f);
            else if (closed == 1) hand.Limb(40, 84, 9.5f, 30, 64, 7.6f, 12, 0.04f).Limb(30, 64, 7.4f, 40, 46, 1.4f, 24, 0.16f);
            else hand.Limb(38, 86, 10, 34, 76, 8.4f, 24, 0.04f).Limb(34, 76, 8.4f, 62, 82, 6.4f, 40, 0.14f);
            if (closed == 3)
                for (int i = 0; i < 5; i++)
                {
                    float x = 36 + 13 * i, y = 50 + 9 * Noise(i, 1, 280);
                    hand.Plate(70, 1, x, y, x + 5, y + 14, x + 1, y + 27, x + 3.2f, y + 27, x + 7.5f, y + 14, x + 1.6f, y);
                }
            return hand.Draw(r, size, size, 0.78f, 1, spent * 0.24f);
        }
    }
}

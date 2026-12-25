using System;

namespace Game.Client
{
    // What the plague marshal does to his room (Docs/BossRework.md 4.5): the rotten floor tile by tile, the nests that
    // hold it, rats massed for a charge, the jaws that come up through the ground, mushrooms that swell and burst, and
    // the scars his blows leave.
    static partial class PlagueMarshalArt
    {
        public const int RotVariants = 6, RotFrames = 4;
        static readonly Rgba[] Muck = Tones("1A1A0C", "2A2B10", "3A3C14", "626A1C", "8C9A28", "C8D84A");

        // A tile of rotten floor. mask: which neighbours are rotten too (1 right, 2 up, 4 left, 8 down); where one is not,
        // the muck ends short of the edge, ragged, with a lip.
        public static PixelImage RotTile(int mask, int variant, int frame)
        {
            const int S = TileArt.Size;
            var image = new PixelImage(S, S);
            // How deep inside the muck a pixel is; below 0 it is clean floor.
            float Depth(int x, int y)
            {
                float right = (mask & 1) != 0 ? 99 : S - 1 - x, up = (mask & 2) != 0 ? 99 : y, left = (mask & 4) != 0 ? 99 : x, down = (mask & 8) != 0 ? 99 : S - 1 - y;
                float a = Math.Min(right, left), b = Math.Min(up, down);
                float d = a < 6 && b < 6 ? 6 - (float)Math.Sqrt((6 - a) * (6 - a) + (6 - b) * (6 - b)) : Math.Min(a, b);
                return d - 0.4f - 2.2f * PixelNoise.Value((x + y) / 3, (x - y + 40) / 3, 811 + variant);
            }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Depth(x, y);
                    if (d < 0) continue;
                    if (d < 1) { image[x, y] = Ink.WithAlpha(210); continue; }
                    // Dark and wet, no blade of anything: flat muck with a few clots in it.
                    float n = PixelNoise.Value((x + y) / 4, (x - y + 40) / 5, 821 + variant);
                    var tone = n < 0.3f ? Muck[0] : n < 0.8f ? Muck[1] : Muck[2];
                    if (d < 2.2f && Depth(x, y - 1) < 1) tone = Muck[4];
                    else if (PixelNoise.Value(x, y, 823 + variant) > 0.97f) tone = Muck[0];
                    image[x, y] = tone.WithAlpha(232);
                }
            // Pus standing in it: a pool with light along its upper edge.
            for (int k = 0; k < (variant % 3 == 0 ? 2 : variant % 3 == 1 ? 1 : 0); k++)
            {
                float px = 4.5f + (variant * 3 + k * 7) % 8, py = 5 + (variant * 5 + k * 6) % 7, rx = 3.6f - k, ry = 2.2f - k * 0.5f;
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x + 0.5f - px) / rx, dy = (y + 0.5f - py) / ry, d = dx * dx + dy * dy;
                        if (d > 1 || Depth(x, y) < 2) continue;
                        image[x, y] = d > 0.5f && dy < 0 && dx < 0.5f ? Muck[5] : dy > 0.35f ? Muck[3] : Muck[4];
                    }
            }
            // A bubble that comes up, stands and bursts.
            int bx = 4 + variant * 5 % 9, by = 4 + variant * 7 % 9, stage = (frame + variant) % RotFrames;
            if (variant != 1 && Depth(bx, by) > 2.5f)
            {
                if (stage == 1) image[bx, by] = Rot[3];
                else if (stage == 2)
                {
                    image[bx, by - 1] = Rot[4];
                    image[bx - 1, by] = Rot[3];
                    image[bx + 1, by] = Rot[2];
                    image[bx, by] = Rot[1];
                }
                else if (stage == 3)
                {
                    image[bx - 2, by] = image[bx + 2, by] = image[bx, by - 2] = Rot[3].WithAlpha(190);
                }
            }
            // Small caps on some of it.
            if (variant >= 4)
            {
                int cx = 11 - variant % 2 * 6, cy = 11;
                if (Depth(cx, cy) > 2.5f)
                {
                    image[cx, cy] = Brass[4];
                    image[cx, cy + 1] = Brass[3];
                    for (int x = -1; x <= 1; x++) image[cx + x, cy - 1] = x < 0 ? Rot[4] : Rot[3];
                    image[cx, cy - 2] = Rot[4];
                }
            }
            return image;
        }

        // ---- A nest: a burrow heaped up out of earth, rags and bones, mushrooms over it, eyes in its mouth. What holds the
        // rot; it stands still, low and wide, where a heap of the scattered body runs about. ----

        public const int NestWidth = 48, NestHeight = 42;

        public static PixelImage Nest(int number, int frame, bool aimed)
        {
            const int W = NestWidth, H = NestHeight;
            var image = new PixelImage(W, H);
            int ground = H - 5;
            float swell = aimed ? 2 + (frame & 1) : 0, high = 21 + swell, wide = 21;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - W / 2f) / wide, dy = (ground - y) / high;
                    float lump = 0.16f * PixelNoise.Value(x / 5, y / 4, 831 + number);
                    if (dy < -0.12f || dx * dx + (dy < 0 ? 9 * dy * dy : dy * dy) > 1 - lump) continue;
                    float n = PixelNoise.Value(x / 2, y / 2, 832 + number), l = 0.4f - dx * 0.26f + dy * 0.26f + (n - 0.5f) * 0.24f;
                    // Earth, and rags of the army's cloth trodden into it.
                    image[x, y] = PixelNoise.Value(x / 6, y / 4, 833 + number) > 0.72f ? Tone(Cloth, l + 0.12f) : Tone(Hide, l - 0.06f);
                }
            // The mouth of it.
            float mx = W / 2f - 2 + number % 3 * 2, my = ground - 7;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - mx) / 10.5f, dy = (y - my) / 7.2f, d = dx * dx + dy * dy;
                    if (d < 1) image[x, y] = aimed && d < 0.55f ? Rot[0] : Ink;
                    else if (d < 1.4f && image.IsSet(x, y)) image[x, y] = Tone(Hide, dy < 0 ? 0.28f : 0.7f);
                }
            for (int k = 0; k < 4; k++)
            {
                // Eyes, shut now and then.
                if ((frame + k * 3 + number) % 8 == 0) continue;
                int x = (int)(mx - 7 + k * 4), y = (int)(my - 2 + (k * 5 + number) % 4);
                image[x, y] = image[x + 2, y] = aimed ? new Rgba(255, 190, 90) : new Rgba(255, 84, 48);
            }
            // Bones about the mouth.
            for (int k = 0; k < 3; k++)
            {
                int x = (int)(mx - 13 + k * 12), y = ground - k % 2;
                for (int i = 0; i < 6; i++) image[x + i, y] = Horn[4];
                image[x, y - 1] = image[x + 5, y - 1] = Brass[4];
            }
            // Rats over the edge of it, more of them as it swells.
            int rats = aimed ? 7 : 4;
            for (int k = 0; k < rats; k++)
            {
                float turn = (k + 0.5f) / rats * 3.1416f + (frame / 6f - 0.5f) * (k % 2 == 0 ? 0.3f : -0.3f);
                image.Draw(SmallRat((frame + k) & 3, k % 2 != 0), (int)(W / 2f + Cos(turn) * wide * 0.72f - 7), (int)(ground - 5 - Sin(turn) * (high - 6)));
            }
            // Mushrooms growing out of the top: what a swing at it is to be seen by from afar.
            for (int k = 0; k < 5; k++)
            {
                int x = 8 + k * 8 + (number + k) % 2, tall = 5 + (k * 7 + number * 3) % 5 + (aimed ? 1 : 0), cap = 3 + (k + number) % 2;
                float dx = (x - W / 2f) / wide;
                int foot = (int)(ground - high * (float)Math.Sqrt(Math.Max(0, 0.85f - dx * dx)) + 2);
                for (int h = 0; h < tall; h++) { image[x, foot - h] = Brass[4]; image[x + 1, foot - h] = Brass[3]; }
                for (int dy = 0; dy < 4; dy++)
                    for (int ox = -cap; ox <= cap + 1; ox++)
                    {
                        if (dy == 0 && (ox < -cap + 2 || ox > cap - 1) || !image.Inside(x + ox, foot - tall - 3 + dy)) continue;
                        image[x + ox, foot - tall - 3 + dy] = dy == 3 ? Rot[1] : (ox + dy + k) % 4 == 0 ? Rot[4] : ox > cap - 2 ? Rot[2] : aimed ? Rot[4] : Rot[3];
                    }
            }
            return image.Outlined(Ink);
        }

        // ---- One pack of a herd, from above, running up the picture: short, so a file of them bends with its stream. ----

        public const int PackLength = 46;

        public static PixelImage Pack(int width, int frame)
        {
            var image = new PixelImage(width, PackLength);
            for (int y = 3; y < PackLength; y++)
                for (int x = 0; x < width; x++)
                {
                    float t = y / (float)PackLength, dx = (x + 0.5f - width / 2f) / (width / 2f), dy = 2 * t - 1;
                    // Dark between them, and ragged all round.
                    if (dx * dx + dy * dy * dy * dy > 0.92f - 0.5f * PixelNoise.Value(x / 3, (y + frame * 5) / 4, 846)) continue;
                    uint h = PixelNoise.Hash(x, y + frame * 3, 847);
                    image[x, y] = h % 17 == 0 ? Rot[1] : h % 3 == 0 ? Fur[1] : Fur[0];
                }
            int across = Math.Max(2, width / 7);
            for (int row = 0; row < 5; row++)
                for (int k = 0; k < across - (row == 0 || row == 4 ? 1 : 0); k++)
                {
                    int step = frame + k * 3 + row * 2, count = across - (row == 0 || row == 4 ? 1 : 0);
                    float x = width / 2f + (k - (count - 1) / 2f) * (width - 5f) / across + (PixelNoise.Value(k, row, 848) - 0.5f) * 3;
                    Runner(image, (int)(x - 3.5f), row * 8 + (int)(PixelNoise.Value(k, row, 849) * 4) - ((step & 2) != 0 ? 2 : 0), step & 3, 0, PixelNoise.Value(k, row, 850) < 0.3f);
                }
            return image;
        }

        // ---- Mould: what a stain leaves on the floor, a patch at a time, each grown out of the last. ----

        public const int MouldSize = 34, MouldSteps = 4;

        // step 0 a speck, 3 grown: black-green and matted at the heart, a pale furred rim, threads feeling out past it.
        public static PixelImage Mould(int number, int step)
        {
            const int S = MouldSize;
            var image = new PixelImage(S, S);
            float mid = S / 2f, grown = (step + 1) / (float)MouldSteps;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - mid, dy = (y + 0.5f - mid) * 1.25f, far = (float)Math.Sqrt(dx * dx + dy * dy), a = (float)Math.Atan2(dy, dx);
                    float edge = grown * (9.5f + 2.6f * Sin(3 * a + number * 2) + 1.7f * Sin(7 * a + number * 5) + 2.4f * PixelNoise.Value(x / 2, y / 2, 887 + number));
                    float d = edge - far;
                    if (d < 0)
                    {
                        // Threads.
                        if (d > -4.5f * grown && PixelNoise.Value((int)(a * 6 + 40), number, 888) > 0.62f) image[x, y] = Muck[3].WithAlpha(150);
                        continue;
                    }
                    float n = PixelNoise.Value(x, y, 889 + number);
                    var tone = d < 1.4f ? (n < 0.45f ? Rot[3] : Muck[4]) : d < 3.2f ? (n < 0.3f ? Muck[4] : Muck[2]) : n > 0.93f ? Rot[2] : n < 0.35f ? Muck[0] : Muck[1];
                    image[x, y] = tone.WithAlpha(d < 1.4f ? 200 : 225);
                }
            // Specks of fruit standing up in it.
            for (int k = 0; k < (step >= 2 ? 3 : 0); k++)
            {
                int x = (int)(mid + (PixelNoise.Value(k, number, 890) - 0.5f) * 13), y = (int)(mid + (PixelNoise.Value(k, number, 891) - 0.5f) * 10);
                image[x, y] = Brass[3];
                image[x, y - 1] = Rot[4];
                image[x + 1, y - 1] = Rot[3];
            }
            return image;
        }

        // ---- Jaws up through the floor: a head made of rats, as wide as the ring it was under. ----

        public const int MawWidth = 72, MawHeight = 92, MawSteps = 5;

        // 0 the ears and the eyes in the cracked ground; 1 risen, the mouth wide; 2 shut; 3 and 4 sinking.
        public static PixelImage Maw(int step)
        {
            const int W = MawWidth, H = MawHeight;
            float rise = step switch { 0 => 0.3f, 1 => 1, 2 => 0.78f, 3 => 0.5f, _ => 0.2f }, open = step == 1 ? 1 : step == 0 ? 0.3f : 0;
            var head = new PixelImage(W, H);
            const float mid = W / 2f;
            float top = 6;
            void Blob(float cx, float cy, float rx, float ry, Func<float, float, Rgba> colour)
            {
                for (int y = Math.Max(0, (int)(cy - ry)); y <= Math.Min(H - 1, cy + ry); y++)
                    for (int x = Math.Max(0, (int)(cx - rx)); x <= Math.Min(W - 1, cx + rx); x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1) head[x, y] = colour(dx, dy);
                    }
            }
            // Ears laid back: long, pointed, torn along the edge.
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 24; i++)
                {
                    float t = i / 23f, half = 6.5f * (1 - t * t) + 0.6f, cx = mid + side * (11 + 20 * t), cy = top + 15 - 15 * t + 5 * t * t;
                    for (int j = (int)-half; j <= half; j++)
                    {
                        if (j > half - 2 && PixelNoise.Value(i / 2, side + 3, 850) > 0.7f) continue;
                        int px = (int)(cx + side * j * 0.45f), py = (int)(cy + j);
                        for (int w = 0; w < 2; w++)
                            if (head.Inside(px + w, py)) head[px + w, py] = Math.Abs(j) > half - 2 || t > 0.86f ? FurAt(i * 0.3f, j * 0.4f, 0.5f - j * 0.05f, 851) : j < 0 ? new Rgba(84, 34, 36) : new Rgba(128, 62, 58);
                    }
                }
            // The neck under it all, then the skull, and the wedge of the face down from it.
            Blob(mid, top + 60, 22, 34, (dx, dy) => PixelNoise.Value((int)(dx * 9 + 20), (int)(dy * 14 + 20), 859) > 0.6f ? Hide[0] : Hide[1]);
            Blob(mid, top + 17, 18, 14, (dx, dy) => FurAt(dx * 5, dy * 3, 0.5f - dx * 0.22f - dy * 0.3f, 853));
            // The mouth: the gullet, green far down.
            float gape = 4 + 20 * open, mouth = top + 37;
            Blob(mid, mouth + gape * 0.45f, 14, 3 + gape * 0.75f, (dx, dy) => dx * dx + dy * dy < 0.3f ? Rot[1] : dx * dx + dy * dy < 0.6f ? new Rgba(84, 20, 22) : new Rgba(38, 10, 16));
            for (int y = 14; y < 38; y++)
            {
                // Narrowing to the nose.
                float t = (y - 14) / 24f, half = 16 - 10.5f * t;
                for (int x = (int)(mid - half); x < mid + half; x++)
                {
                    float dx = (x + 0.5f - mid) / half;
                    head[x, (int)top + y] = Math.Abs(dx) < 0.22f && y % 5 == 0 ? Fur[1] : FurAt(dx * 3, t * 4, 0.62f - dx * 0.3f + t * 0.12f - (Math.Abs(dx) > 0.75f ? 0.2f : 0), 854);
                }
            }
            Blob(mid, top + 37, 4.5f, 3, (dx, dy) => dy < -0.2f ? new Rgba(224, 150, 130) : new Rgba(150, 76, 68));
            Blob(mid, mouth + gape + 7, 10.5f, 7, (dx, dy) => FurAt(dx * 4, dy * 2, 0.46f - dx * 0.2f - dy * 0.2f, 855));
            // Teeth: two long ones above and below, small ones down the sides of the mouth.
            void Tooth(float x, float y, float width, float length, int down)
            {
                for (int i = 0; i < length; i++)
                    for (int j = 0; j < width; j++)
                    {
                        if (i > length - 3 && (j == 0 || j > width - 2)) continue;
                        int px = (int)(x + j), py = (int)(y + i * down);
                        if (head.Inside(px, py)) head[px, py] = j == 0 ? Horn[4] : j > width - 2 ? Horn[2] : Horn[3];
                    }
            }
            Tooth(mid - 5, top + 40, 5, 13, 1);
            Tooth(mid + 1, top + 40, 5, 13, 1);
            Tooth(mid - 4, mouth + gape + 4, 4, 11, -1);
            Tooth(mid + 1, mouth + gape + 4, 4, 11, -1);
            if (open > 0.5f)
                for (int k = 0; k < 3; k++)
                    foreach (int side in new[] { -1, 1 }) Tooth(mid + side * (12 - k) - 1, mouth + 2 + k * 6, 2, 4, 1);
            // Eyes, slanted in under heavy brows, lit.
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 9; i++)
                    for (int j = -3; j <= 3; j++)
                    {
                        int px = (int)mid + side * (4 + i), py = (int)(top + 19 - i * 0.6f) + j;
                        if (side < 0) px--;
                        head[px, py] = j <= -2 ? Fur[0] : j == 3 || i == 0 || i == 8 ? Ink : i > 2 && i < 6 && j < 2 ? new Rgba(255, 236, 150) : new Rgba(255, 72, 32);
                    }
            // Whiskers.
            foreach (int side in new[] { -1, 1 })
                for (int k = 0; k < 3; k++)
                    for (int i = 0; i < 11; i++)
                        if (head.Inside((int)(mid + side * (7 + i)), (int)(top + 33 + k * 2 + i * (k - 1) * 0.3f))) head[(int)(mid + side * (7 + i)), (int)(top + 33 + k * 2 + i * (k - 1) * 0.3f)] = Brass[4];
            for (int k = 0; k < 9; k++)
            {
                // Rot growing on the crown.
                int x = (int)(mid - 13 + k * 3.2f), y = (int)(top + 5 + Math.Abs(k - 4) * 1.2f);
                head[x, y] = head[x + 1, y] = Rot[3];
                head[x, y - 1] = Rot[4];
            }
            head = head.Outlined(Ink);
            // What is above the ground of it, and the ground thrown up about it.
            var image = new PixelImage(W, H);
            int floor = H - 9, sunk = (int)((1 - rise) * (floor - top));
            for (int y = 0; y < floor; y++)
                for (int x = 0; x < W; x++)
                {
                    float edge = floor - 3 * (1 - (x - mid) * (x - mid) / (mid * mid)) + 3 * PixelNoise.Value(x / 3, step, 856);
                    if (y >= sunk && y < edge && head.IsSet(x, y - sunk)) image[x, y] = head[x, y - sunk];
                }
            for (int k = 0; k < 26; k++)
            {
                float a = k / 26f * 6.2832f, far = 0.82f + 0.18f * PixelNoise.Value(k, step, 857);
                int x = (int)(mid + Cos(a) * (mid - 4) * far), y = (int)(floor + 1 + Sin(a) * 5 * far), size = 2 + (int)(PixelNoise.Value(k, 3, 858) * 3);
                if (Sin(a) < -0.2f && image.IsSet(x, y)) continue;
                for (int i = 0; i < size; i++)
                    for (int j = 0; j < size - 1; j++)
                        if (image.Inside(x + i, y + j)) image[x + i, y + j] = j == 0 ? Hide[2] : Hide[k % 2];
            }
            return image;
        }

        // ---- A mushroom that comes up under a warning, swells as it fills, and bursts. ----

        public const int SproutWidth = 18, SproutHeight = 20;

        // 0 to 2 growing, 3 swollen and lit, 4 bursting, 5 the stalk left, 6 it lying.
        public static PixelImage Sprout(int number, int step)
        {
            const int W = SproutWidth, H = SproutHeight;
            var image = new PixelImage(W, H);
            int mid = W / 2, ground = H - 3, tall = step switch { 0 => 1, 1 => 3, 2 => 5, 3 => 6, 4 => 6, 5 => 4, _ => 1 } + (step > 0 && step < 5 ? number % 3 : 0);
            for (int h = 0; h < tall; h++)
                for (int x = 0; x < 3; x++) image[mid - 1 + x + (step == 5 && h > 1 ? 1 : 0), ground - h] = x == 0 ? Brass[4] : x == 1 ? Brass[3] : Brass[2];
            float rx = step switch { 0 => 2, 1 => 3.5f, 2 => 5, 3 => 6.6f, _ => 0 }, ry = step switch { 0 => 1.6f, 1 => 2.6f, 2 => 3.8f, 3 => 5.4f, _ => 0 };
            float cy = ground - tall;
            for (int y = 0; y < H && rx > 0; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - mid - 0.5f) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy > 1 || dy > 0.35f) continue;
                    float l = 0.6f - dx * 0.26f - dy * 0.3f + (step == 3 ? 0.2f : 0);
                    image[x, y] = dy > 0.1f ? Rot[1] : PixelNoise.Value(x / 2, y / 2, 861 + number) > 0.8f ? Rot[4] : Tone(Rot, l);
                }
            if (step == 4)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * 0.3927f, far = 4 + 4.5f * PixelNoise.Value(k, number, 862);
                    int x = (int)(mid + Cos(a) * far), y = (int)(cy - 2 + Sin(a) * far * 0.8f);
                    if (image.Inside(x, y)) image[x, y] = k % 3 == 0 ? Rgba.White : Rot[4];
                    x = (int)(mid + Cos(a) * far * 0.6f);
                    y = (int)(cy - 2 + Sin(a) * far * 0.5f);
                    if (image.Inside(x, y)) image[x, y] = Rot[3];
                }
            if (step >= 5) for (int x = -4; x <= 4; x++) if (image.Inside(mid + x, ground + 1) && x % 3 != 0) image[mid + x, ground + 1] = Rot[2];
            return Rimmed(image);
        }

        // ---- What is left on the floor ----

        public const int ScarLength = 48;

        // A stretch of ground a mass of rats has gone down, left to right: claws' furrows and small feet.
        public static PixelImage ClawTracks(int width, int number, int along = ScarLength)
        {
            var image = new PixelImage(along, width);
            for (int k = 0; k < width / 3; k++)
            {
                int y = (int)(PixelNoise.Value(k, number, 871) * (width - 3)) + 1, x = (int)(PixelNoise.Value(k, number, 872) * along), length = 8 + (int)(PixelNoise.Value(k, number, 873) * 16);
                for (int i = 0; i < length; i++)
                {
                    int px = (x + i) % along, py = y + (i > length / 2 ? 1 : 0);
                    bool end = i < 2 || i > length - 3;
                    image[px, py] = Ink.WithAlpha(end ? 90 : 170);
                    if (!end && py + 1 < width) image[px, py + 1] = Hide[3].WithAlpha(110);
                }
            }
            for (int k = 0; k < width; k++)
            {
                int x = (int)(PixelNoise.Value(k, number, 874) * (along - 3)), y = (int)(PixelNoise.Value(k, number, 875) * (width - 3));
                image[x, y] = image[x + 2, y] = image[x + 1, y + 1] = Rot[0].WithAlpha(200);
            }
            return image;
        }

        // The spear's: one deep furrow, its lips thrown up, brass scraped off along it.
        public static PixelImage Furrow(int number)
        {
            var image = new PixelImage(ScarLength, 11);
            for (int x = 0; x < ScarLength; x++)
            {
                float half = 2 + 1.6f * PixelNoise.Value(x / 4, number, 881);
                for (int y = 0; y < 11; y++)
                {
                    float off = Math.Abs(y - 5);
                    if (off < half) image[x, y] = off < half - 1.4f ? Ink.WithAlpha(230) : Hide[0].WithAlpha(230);
                    else if (off < half + 1 + PixelNoise.Value(x / 2, y, 882)) image[x, y] = (y < 5 ? Hide[3] : Hide[2]).WithAlpha(200);
                }
                if (PixelNoise.Value(x / 2, number, 883) > 0.82f) image[x, 5] = Brass[4];
            }
            return image;
        }
    }
}

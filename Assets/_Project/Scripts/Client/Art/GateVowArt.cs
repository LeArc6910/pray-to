using System;

namespace Game.Client
{
    // The place of the vow at the gate (WorldView.GateTwins.Ultimates.cs): the threshold before the black gate, rings of dark
    // flagstone round an iron sill with the snow and the ash of both nights wound into them, and the two leaves that shut on it.
    static class GateVowArt
    {
        public const int Across = 4, Down = 3;
        const int Wide = Across * UltimateArt.ChunkSize, High = Down * UltimateArt.ChunkSize;

        public static readonly Rgba Night = new Rgba(10, 10, 15);

        static readonly Rgba[] Stone = { new Rgba(17, 17, 24), new Rgba(25, 25, 34), new Rgba(35, 35, 46), new Rgba(48, 48, 60), new Rgba(70, 70, 84) };
        static readonly Rgba[] Iron = { new Rgba(12, 12, 17), new Rgba(24, 24, 31), new Rgba(38, 38, 48), new Rgba(62, 62, 74), new Rgba(108, 108, 122), new Rgba(176, 176, 190) };
        // Kept nearly grey: the shafts of light are blue and red, and the floor must not read as either.
        static readonly Rgba SnowDust = new Rgba(118, 126, 140), AshDust = new Rgba(112, 100, 96);

        // Where the rings of flagstones part (pixels from the middle). The first is the sill's own edge (door's width 4.4).
        static readonly int[] Rings = { 70, 118, 170, 226, 290, 360 };

        public static PixelImage Floor(int across, int down)
        {
            var image = new PixelImage(UltimateArt.ChunkSize, UltimateArt.ChunkSize);
            for (int py = 0; py < image.Height; py++)
                for (int px = 0; px < image.Width; px++)
                {
                    float x = across * UltimateArt.ChunkSize + px + 0.5f - Wide / 2f, y = down * UltimateArt.ChunkSize + py + 0.5f - High / 2f;
                    float far = MathF.Sqrt(x * x + y * y), turn = MathF.Atan2(y, x) / (2 * MathF.PI) + 0.5f;
                    image[px, py] = far < Rings[0] ? Sill(x, y, far, turn) : Flags(x, y, far, turn);
                }
            return image;
        }

        static Rgba Flags(float x, float y, float far, float turn)
        {
            int ring = 1;
            while (ring < Rings.Length - 1 && far >= Rings[ring]) ring++;
            int count = 8 + ring * 5;
            float along = turn * count + ring * 0.37f;
            int slab = ((int)MathF.Floor(along) % count + count) % count;
            float part = along - MathF.Floor(along), pixels = 2 * MathF.PI * far / count;
            float side = MathF.Min(part, 1 - part) * pixels, inner = far - Rings[ring - 1], outer = Rings[ring] - far;
            float edge = MathF.Min(side, MathF.Min(inner, outer));
            if (edge < 1.1f) return Stone[0].Scale(0.6f);
            float worn = PixelNoise.Value(slab, ring, 711), grain = UltimateArt.Smooth(x / 9, y / 9, 713);
            int bayer = ((int)MathF.Floor(x) & 1) * 2 ^ ((int)MathF.Floor(y) & 1) * 3;
            int tone = Math.Clamp((int)MathF.Floor(0.2f + 1.3f * worn + 0.9f * grain + (bayer - 1.5f) / 8), 0, 2);
            var color = edge < 2.4f && outer < side + 1 ? Stone[Math.Min(tone + 1, 3)] : Stone[tone];
            // Two arms of drift wound about the sill, one of snow and one of ash.
            float arm = turn * 2 + far / 210f, wound = arm - MathF.Floor(arm);
            float wave = 0.5f + 0.5f * MathF.Cos((wound - 0.5f) * 4 * MathF.PI);
            float thick = wave * (0.45f + 0.75f * UltimateArt.Smooth(x / 22, y / 22, 717));
            uint speck = PixelNoise.Hash((int)MathF.Floor(x), (int)MathF.Floor(y), 719) % 100;
            if (speck < thick * 34 - 6) color = color.Mix(wound < 0.5f ? SnowDust : AshDust, 0.55f);
            return color;
        }

        // The iron let into the floor, under the vow itself: two halves of one plate, riveted round.
        static Rgba Sill(float x, float y, float far, float turn)
        {
            if (far > 67) return Iron[0];
            if (far > 65.5f) return Iron[4];
            if (MathF.Abs(x) < 1.2f) return Iron[0];
            float bolt = turn * 24 - MathF.Floor(turn * 24) - 0.5f, along = bolt * 2 * MathF.PI * 60 / 24;
            float rivet = MathF.Sqrt(along * along + (far - 60) * (far - 60));
            if (rivet < 2.4f) return y < 0 ? Iron[5] : Iron[4];
            if (rivet < 3.6f) return Iron[0];
            if (far > 54) return Iron[2];
            if (far > 52.5f) return Iron[0];
            // A cut in each half for the two of them: the same mark twice, turned about.
            float ax = MathF.Abs(x), cut = MathF.Abs(MathF.Abs(ax - 24) * 1.6f + MathF.Abs(y) - 26);
            if (cut < 1.6f) return Iron[4];
            if (cut < 3) return Iron[0];
            return UltimateArt.Smooth(x / 6, y / 6, 723) > 0.55f ? Iron[2] : Iron[1];
        }

        // ---- the leaves that shut on the hall ----

        public const int LeafWidth = 240, LeafHeight = 320;

        // One leaf, its meeting edge toward the middle: planks as black as the gate's, banded and studded with iron, and the
        // light of its own twin caught along the edge.
        // Where the ring to draw it by hangs: from the seam, and from the top.
        public const int RingIn = 54, RingDown = 178;

        public static PixelImage Leaf(bool right)
        {
            var image = new PixelImage(LeafWidth, LeafHeight);
            for (int y = 0; y < LeafHeight; y++)
                for (int x = 0; x < LeafWidth; x++)
                {
                    int seam = right ? x : LeafWidth - 1 - x;
                    image[x, y] = LeafPixel(seam, y, right);
                }
            return image;
        }

        static Rgba LeafPixel(int seam, int y, bool ember)
        {
            var light = ember ? new Rgba(255, 126, 60) : new Rgba(120, 196, 255);
            if (seam < 2) return light.Mix(Rgba.White, 0.55f);
            if (seam < 4) return light;
            // The post along the edge.
            if (seam < 18)
            {
                var post = seam < 6 ? Iron[4] : seam > 15 ? Iron[0] : Iron[2];
                return post.Mix(light, MathF.Max(0, 0.5f - seam / 36f));
            }
            int band = (y + 14) % 74;
            if (band < 22)
            {
                if (band < 2) return Iron[4];
                if (band > 19) return Iron[0];
                float bx = (seam - 18) % 32 - 16, by = band - 11, stud = MathF.Sqrt(bx * bx + by * by);
                if (stud < 4.5f) return bx + by < -1.5f ? Iron[5] : stud < 3 ? Iron[4] : Iron[3];
                if (stud < 6) return Iron[0];
                return Iron[2].Mix(light, MathF.Max(0, 0.22f - seam / 400f));
            }
            // The ring to draw it by.
            float rx = seam - RingIn, ry = y - RingDown, ring = MathF.Abs(MathF.Sqrt(rx * rx + ry * ry) - 16);
            if (ring < 2.6f) return ry < 0 ? Iron[5] : Iron[4];
            if (ring < 4.2f) return Iron[0];
            int plank = (seam - 18) / 30, within = (seam - 18) % 30;
            if (within < 2) return Iron[0].Scale(0.6f);
            float grain = UltimateArt.Smooth(seam / 3f, y / 34f + plank * 7, 731);
            var wood = grain > 0.62f ? new Rgba(34, 30, 38) : grain > 0.36f ? new Rgba(26, 23, 31) : new Rgba(19, 17, 24);
            return within == 2 ? new Rgba(48, 43, 54) : wood.Mix(light, MathF.Max(0, 0.16f - seam / 500f));
        }

        // ---- the name: cut in silver on the two leaves, whole once they shut, with both lights let through the seam ----

        static readonly float[] Apart = { 34, 12, 0, 0 };

        public static PixelImage Name(NameWords words, int frame)
        {
            var image = new PixelImage(words.Width, words.Height);
            float mid = words.Width / 2f, away = Apart[Math.Min(frame, Apart.Length - 1)];
            bool whole = frame >= Apart.Length - 1, struck = frame == Apart.Length - 2;
            int top = Math.Max(0, words.Top - 9), bottom = Math.Min(words.Height, words.Bottom + 10);
            for (int y = top; y < bottom; y++)
                for (int x = 0; x < words.Width; x++)
                {
                    bool right = x + 0.5f >= mid;
                    int from = (int)(x + (right ? -away : away));
                    if (right ? from + 0.5f < mid : from + 0.5f >= mid) continue;
                    int seam = (int)MathF.Abs(from + 0.5f - mid);
                    image[x, y] = Cut(words, from, y, seam, right, top, bottom, whole, struck);
                }
            return image;
        }

        static Rgba Cut(NameWords words, int x, int y, int seam, bool right, int top, int bottom, bool whole, bool struck)
        {
            var light = right ? new Rgba(255, 120, 56) : new Rgba(112, 190, 255);
            float down = words.Down(y);
            if (words[x, y])
            {
                if (struck) return Rgba.White;
                var silver = new Rgba(246, 248, 255).Mix(new Rgba(150, 152, 172), MathF.Min(1, down * 1.1f));
                if (words.In(x, y) < 1.6f) silver = down < 0.5f ? Rgba.White : new Rgba(98, 100, 122);
                // The light through the seam, along the letters nearest it.
                return whole ? silver.Mix(light, MathF.Max(0, 0.85f - seam / 70f)) : silver;
            }
            float outside = words.Out(x, y);
            if (outside <= 2.4f) return new Rgba(4, 4, 8);
            if (whole && seam < 3) return seam < 1 ? Rgba.White : light.Mix(Rgba.White, 0.35f);
            if (seam < 2) return Iron[4];
            // The leaf's own iron and planks about them.
            int edge = Math.Min(y - top, bottom - 1 - y);
            Rgba plate = edge < 1 ? Iron[4] : edge < 5 ? Iron[2] : edge < 6 ? Iron[0]
                : (seam + 6) % 26 < 2 ? Iron[0] : UltimateArt.Smooth(x / 3f, y / 24f, 741) > 0.55f ? new Rgba(32, 29, 37) : new Rgba(22, 20, 28);
            if (edge is >= 2 and <= 3 && seam % 18 is 9 or 10 && edge < 5) plate = Iron[5];
            return whole ? plate.Mix(light, MathF.Max(0, 0.6f - seam / 60f)) : plate;
        }
    }
}

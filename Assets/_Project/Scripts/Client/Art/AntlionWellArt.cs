using System;

namespace Game.Client
{
    // Where the antlion's maw is fought (WorldView.Antlion.Ultimates.cs, Docs/Bosses.md 개미지옥의 입): the bottom of its
    // pit, looked up out of. The walls go round and up in courses, black here at the bottom and lit only near the top; up
    // there is the sky, small and round, teeth all about it. It closes act by act (Sky) and at the last the teeth part.
    // Asked for by the pixel from the middle of the arena, y down.
    static class AntlionWellArt
    {
        public const int Across = 5, SkyAcross = 3, Skies = 3, Opens = 5;
        const int Size = UltimateArt.ChunkSize;

        static readonly Rgba[] Wall =
        {
            new Rgba(12, 9, 15), new Rgba(20, 14, 20), new Rgba(31, 22, 27), new Rgba(45, 32, 34), new Rgba(63, 45, 43),
            new Rgba(86, 63, 55), new Rgba(114, 88, 72), new Rgba(150, 126, 104),
        };
        public static readonly Rgba Beyond = Wall[0];
        static readonly Rgba[] Air = { new Rgba(64, 96, 128), new Rgba(78, 114, 146), new Rgba(96, 134, 162), new Rgba(122, 158, 180) };
        static readonly Rgba Cloud = new Rgba(168, 190, 200), CloudLow = new Rgba(136, 164, 182);
        static readonly Rgba Tooth = new Rgba(40, 24, 26), ToothLit = new Rgba(122, 88, 66), ToothDark = new Rgba(19, 12, 18);

        static float Smooth(float x, float y, int salt) => UltimateArt.Smooth(x, y, salt);
        static float Far(float x, float y) => MathF.Sqrt(x * x + y * y);

        static Rgba Tone(float light, int x, int y)
        {
            float level = Math.Clamp(light, 0, 0.999f) * (Wall.Length - 1), part = level - (int)level;
            return Wall[(int)level + (part > (((x ^ y) & 1) == 0 ? 0.42f : 0.62f) ? 1 : 0)];
        }

        public static PixelImage Floor(int cx, int cy)
        {
            var image = new PixelImage(Size, Size);
            int left = (int)((cx - Across / 2f) * Size), up = (int)((cy - Across / 2f) * Size);
            for (int py = 0; py < Size; py++)
                for (int px = 0; px < Size; px++) image[px, py] = At(left + px, up + py);
            return image;
        }

        static Rgba At(int x, int y)
        {
            float far = Far(x, y), around = MathF.Atan2(y, x);
            // The courses are wider the nearer they are, wound two about one another.
            float course = 4.4f * MathF.Log(1 + far / 34f) + around * 2 / (2 * MathF.PI) + 0.7f * (Smooth(x / 33f + 30, y / 29f + 30, 731) - 0.5f);
            float in_ = course - MathF.Floor(course), row = MathF.Floor(course);
            float light = 0.78f - far / 300f;
            // The brow of a course is turned up to the sky, what is under it is not.
            if (in_ < 0.1f) light += 0.12f;
            else if (in_ > 0.8f) light -= 0.17f;
            else light -= 0.09f * in_;
            light += 0.07f * (PixelNoise.Value((int)row, 3, 732) - 0.5f);
            // Sand coming down the walls in threads.
            float thread = Smooth(around * 41 + 0.02f * far + 200, far / 46f, 733);
            if (thread > 0.76f) light += 0.09f;
            // Stones stuck in it.
            float stone = Smooth(x / 7f + 40, y / 6f + 40, 734);
            if (stone > 0.86f) light += stone > 0.89f ? 0.08f : -0.1f;
            uint grain = PixelNoise.Hash(x, y, 735) % 113;
            if (grain < 2) light += 0.1f;
            return Tone(light, x, y).Mix(Beyond, Math.Clamp((far - 208) / 84, 0, 1));
        }

        // How wide the sky is and how far the teeth stand into it: act by act narrower, then opened at the last.
        static readonly float[] Wide = { 92, 78, 64, 86, 116, 148, 176, 194 };
        static readonly float[] Long = { 25, 29, 33, 27, 23, 18, 12, 6 };
        const int Teeth = 18;

        // The sky up there with its teeth: 0 to 2 for the acts, from 3 on as they part.
        public static PixelImage Sky(int cx, int cy, int step)
        {
            var image = new PixelImage(Size, Size);
            int left = (int)((cx - SkyAcross / 2f) * Size), up = (int)((cy - SkyAcross / 2f) * Size);
            float wide = Wide[step], reach = Long[step];
            for (int py = 0; py < Size; py++)
                for (int px = 0; px < Size; px++)
                {
                    int x = left + px, y = up + py;
                    float far = Far(x, y);
                    if (far > wide + 7) continue;
                    float around = MathF.Atan2(y, x) / (2 * MathF.PI) * Teeth + 40;
                    // Each a hook, bent the way the sand goes, no two as long.
                    float into = Math.Max(0, wide - far), bent = around + 0.5f * MathF.Pow(into / reach, 2) * 0.7f;
                    float tooth = MathF.Floor(bent), at = bent - tooth - 0.5f, long_ = reach * (0.68f + 0.5f * PixelNoise.Value((int)tooth % Teeth, 1, 741));
                    float half = 0.47f * (1 - into / long_);
                    if (into <= 0) { image[px, py] = far < wide + 3 ? ToothDark : Wall[2]; continue; }
                    if (half > 0 && MathF.Abs(at) < half)
                    {
                        float side = at / half;
                        image[px, py] = side > 0.6f ? ToothDark : side < -0.45f && into > 3 ? ToothLit : Tooth;
                        continue;
                    }
                    // Their shade on it, then blue, paler to one side, and thin cloud going over.
                    float light = 0.5f - 0.5f * (x * 0.4f + y * 0.9f) / wide + 0.24f * (Smooth(x / 44f + 60, y / 31f + 60, 742) - 0.5f);
                    float cloud = 0.66f * Smooth(x / 39f + 3, y / 13f + 50, 743) + 0.34f * Smooth(x / 11f + 3, y / 5f + 50, 744);
                    var colour = cloud > 0.66f ? Cloud : cloud > 0.6f ? CloudLow : Air[Math.Clamp((int)(light * 4), 0, 3)];
                    image[px, py] = into < 5 ? colour.Mix(Air[0], 0.55f) : colour;
                }
            return image;
        }

        // Where someone has walked and it has given way: a hole with its brow lit on the far side.
        public static PixelImage Hole(int kind)
        {
            const int W = 52, H = 46;
            var image = new PixelImage(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - W / 2f) / 23f, dy = (y + 0.5f - H / 2f) / 20f, d = Far(dx, dy) + 0.24f * (Smooth(x / 6f + 20 * kind, y / 5f, 745) - 0.5f);
                    if (d > 1) continue;
                    float in_ = MathF.Sin(d * 13 + 1.4f * Smooth(x / 8f, y / 8f + 9 * kind, 746));
                    image[x, y] = d > 0.9f ? dy > 0 ? Wall[6] : Wall[1] : d < 0.45f ? Wall[0] : in_ > 0.5f ? Wall[3] : Wall[1];
                }
            return image;
        }

        // ---- its name ----

        static readonly Rgba Pale = new Rgba(232, 244, 244), Sky1 = new Rgba(168, 206, 220), Sky2 = new Rgba(116, 164, 194), Earth = new Rgba(24, 15, 19), Loam = new Rgba(104, 74, 58), Loess = new Rgba(196, 156, 112);

        // How far each letter is still wound up, at each picture.
        static readonly float[] Wound = { 1, 0.62f, 0.34f, 0.13f, 0.03f, 0 };

        // Every letter wound up in a whirl of sand of its own, unwinding till it stands; the sky shows through them.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            float row = Math.Max(8, (words.Bottom - words.Top) / (float)words.Rows), wound = Wound[frame], reach = row * 0.74f;
            int cells = Math.Max(1, (int)MathF.Round(w / row));
            float cell = w / (float)cells;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float mx = (MathF.Floor(x / cell) + 0.5f) * cell, my = words.Top + (Math.Clamp(MathF.Floor((y - words.Top) / row), 0, words.Rows - 1) + 0.5f) * row;
                    float dx = x - mx, dy = y - my, d = Far(dx, dy) / reach, still = Math.Max(0, 1 - d);
                    float turn = wound * 7.5f * still, grown = 1 + 0.55f * wound * still;
                    (float sin, float cos) = (MathF.Sin(turn), MathF.Cos(turn));
                    int sx = (int)MathF.Round(mx + (dx * cos - dy * sin) * grown), sy = (int)MathF.Round(my + (dx * sin + dy * cos) * grown);
                    if (words[sx, sy])
                    {
                        float down = words.Down(sy), in_ = words.In(sx, sy);
                        image[x, y] = in_ < 1.5f ? Pale : down < 0.42f ? Sky1 : down < 0.5f && ((x ^ y) & 1) == 0 ? Sky1 : Sky2;
                        continue;
                    }
                    float away = words.Out(sx, sy);
                    if (away <= 2.1f) { image[x, y] = Earth; continue; }
                    if (away <= 3.3f && frame >= 3) { image[x, y] = Loam; continue; }
                    // The sand it comes out of, in arms.
                    if (wound < 0.1f || d > 1.12f) continue;
                    float arm = MathF.Sin(3 * MathF.Atan2(dy, dx) + 9 * d + frame * 1.7f), dust = Smooth(x / 3f, y / 3f + 11 * frame, 751);
                    if (arm > 1.3f - 1.1f * wound && dust > 0.36f) image[x, y] = dust > 0.7f ? Loess : Loam;
                }
            return image;
        }
    }
}

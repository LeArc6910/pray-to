using System;

namespace Game.Client
{
    // The place of the bell of noon (Docs/BossUltimate.md): the inside of the clock. Under everyone lies the plate its
    // works are set in; on it a great wheel turns, and six lesser ones round it tooth in tooth, a number for each toll.
    // Its name comes on wheels of its own, a letter to each, turned up one after the other.
    static partial class ColossusArt
    {
        // The great wheel's teeth stand this far from the middle, and the lesser ones' this far from their own (tiles);
        // they carry teeth as their sizes go, so that they stay in step.
        public const float GreatReach = 5.5f, LesserReach = 2.75f;
        const int GreatTeeth = 48, LesserTeeth = 24;
        public const int Lessers = 3;

        static readonly Rgba Pit = new Rgba(10, 9, 17);
        // The metal of the works: far darker than what fights on them.
        static readonly Rgba[] WorksPlate = { new Rgba(16, 14, 22), new Rgba(25, 21, 28), new Rgba(34, 27, 32), new Rgba(46, 35, 36), new Rgba(63, 47, 42) };
        static readonly Rgba[] WorksGold = { new Rgba(20, 14, 18), new Rgba(54, 37, 31), new Rgba(84, 58, 38), new Rgba(118, 84, 46), new Rgba(172, 127, 62) };
        static readonly Rgba[] WorksRed = { new Rgba(18, 12, 18), new Rgba(48, 27, 30), new Rgba(78, 40, 35), new Rgba(108, 56, 42), new Rgba(156, 88, 56) };
        static readonly Rgba[] WorksGreen = { new Rgba(12, 16, 20), new Rgba(27, 40, 41), new Rgba(41, 64, 60), new Rgba(58, 92, 82), new Rgba(92, 138, 118) };

        static float Far(float x, float y) => (float)Math.Sqrt(x * x + y * y);

        // Engine-turning: rows of small discs, each laid over a part of the last.
        static float Turned(int x, int y)
        {
            const int step = 9;
            int row = (int)Math.Floor(y / (float)step), shift = (row & 1) * step / 2, column = (int)Math.Floor((x + shift) / (float)step);
            float u = x + shift - column * step - 3, v = y - row * step - 3, far = Far(u, v);
            if (far > 7.4f) return -1;
            return ((int)(far * 0.9f) & 1) == 0 ? 0.4f : 0;
        }

        // The plate, and the toothed rim the lesser wheels run in.
        public static PixelImage Works(int cx, int cy)
        {
            var image = new PixelImage(UltimateArt.ChunkSize, UltimateArt.ChunkSize);
            for (int py = 0; py < image.Height; py++)
                for (int px = 0; px < image.Width; px++)
                {
                    int x = cx * UltimateArt.ChunkSize + px - UltimateArt.Whole / 2, y = UltimateArt.Whole / 2 - (cy * UltimateArt.ChunkSize + py);
                    float far = Far(x + 0.5f, y + 0.5f) / Tile, lit = (y - x) / (Tile * Math.Max(0.5f, far));
                    double round = Math.Atan2(y + 0.5, x + 0.5) / (2 * Math.PI) + 1;
                    // The rim: teeth turned inward, one for each a lesser wheel has room for.
                    const int teeth = (int)((GreatReach + 2 * LesserReach) / LesserReach) * LesserTeeth;
                    double tooth = round * teeth % 1;
                    float inner = Math.Abs(tooth - 0.5) < 0.24 ? GreatReach + 2 * LesserReach - 0.25f : GreatReach + 2 * LesserReach + 0.2f;
                    Rgba color;
                    if (far > inner) color = far < inner + 0.1f ? WorksGold[4] : far > 11.85f ? Pit : far > 11.75f ? WorksGold[lit > 0 ? 1 : 4] : WorksGold[lit > 0 ? 3 : 2];
                    else
                    {
                        float disc = Turned(x, y);
                        int tone = disc < 0 ? 0 : disc > 0 ? 2 : 1;
                        // Three bridges across it, from the middle out, with a screw at each end.
                        double third = (round * 3 + 0.25) % 1 - 0.5;
                        float across = Math.Abs((float)Math.Sin(third * 2 * Math.PI / 3) * far), edge = 1.15f + 0.05f * far;
                        bool bridge = Math.Abs(third) < 0.3 && across < edge && far < 10.3f;
                        color = WorksPlate[bridge ? tone + 1 : tone];
                        if (bridge && across > edge - 0.1f) color = WorksPlate[4];
                        else if (!bridge && Math.Abs(third) < 0.3 && across < edge + 0.16f && far < 10.5f) color = Pit;
                        foreach (float ring in new[] { 2.6f, GreatReach + LesserReach })
                            if (Math.Abs(far - ring) < 0.045f) color = WorksPlate[4];
                        if (far > inner - 0.3f) color = Pit;
                    }
                    if (PixelNoise.Hash(x, y, 741) % 61 == 0 && far < 11.75f) color = color.Scale(1.25f);
                    image[px, py] = color;
                }
            return image;
        }

        // The wheels, seen flat. The great one: a rim cut with a number's mark at each twelfth, and twelve arms like the
        // blades of a sun; its twelfth arm is of bright gold, so that how far it has gone can be seen.
        public static PixelImage GreatWheel() => WorksWheel(GreatReach, GreatTeeth, WorksGold, 12, true);
        public static PixelImage LesserWheel(int kind) => WorksWheel(LesserReach, LesserTeeth, kind == 0 ? WorksRed : kind == 1 ? WorksGreen : WorksGold, kind == 0 ? 5 : kind == 1 ? 4 : 6, false);

        static PixelImage WorksWheel(float reach, int teeth, Rgba[] c, int arms, bool great)
        {
            // Teeth of two that meet reach this far past the circle they roll on, and as far short of it.
            const float tall = 3.4f;
            float r = reach * Tile, m = r + tall + 2, rim = great ? 13 : 9, hub = great ? 30 : 11;
            int size = (int)Math.Ceiling(m) * 2;
            m = size / 2f;
            var image = new PixelImage(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x + 0.5f - m, v = m - y - 0.5f, far = Far(u, v), light = (v - u) / Math.Max(1, far);
                    double round = Math.Atan2(v, u) / (2 * Math.PI) + 1;
                    // The great one has a tooth due east and the lesser ones a gap there, so that they mesh.
                    double tooth = Math.Abs((round * teeth + (great ? 0.5 : 0)) % 1 - 0.5);
                    float edge = tooth < 0.27 - 0.045 * (far - r) / tall ? r + tall : r - tall;
                    if (far > edge) continue;
                    int tone;
                    double arm = (round * arms + 0.5) % 1 - 0.5;
                    float across = Math.Abs((float)Math.Sin(arm * 2 * Math.PI / arms) * far);
                    if (far > edge - 1.2f) tone = light > -0.2f ? 4 : 1;
                    else if (far > r - tall - rim)
                    {
                        float in0 = r - tall - far;
                        tone = in0 < 1.6f ? 2 : in0 > rim - 1.2f ? light > 0 ? 1 : 4 : light > 0.4f ? 3 : 2;
                        // A stud at each arm, a stroke between.
                        if (in0 is > 3 and < 9 && great && Math.Abs(arm) < 0.5 && Far(across, in0 - 6) < 2.4f) tone = Far(across, in0 - 6) < 1.3f ? 0 : 4;
                    }
                    else if (far < hub)
                    {
                        if (great && far < hub - 6) tone = far > hub - 7.5f ? 0 : 1;
                        else tone = far > hub - 1.3f ? light > 0 ? 4 : 1 : far < 3 ? 0 : 3;
                    }
                    else
                    {
                        // Arms: blades on the great one, bars on the others.
                        float t = (far - hub) / (r - tall - rim - hub), half = great ? 1.2f + 4.2f * (1 - t) * Math.Min(1, t * 5) : 2.4f + 1.4f * Math.Abs(t - 0.5f);
                        if (across > half)
                        {
                            if (across < half + 1.2f || far > r - tall - rim - 1.6f) image[x, y] = Pit.WithAlpha(190);
                            continue;
                        }
                        tone = across > half - 1 ? 1 : (arm > 0) == (light > 0) ? 4 : 3;
                        if (great && (int)Math.Floor(round * arms + 0.5) % arms == 3) { image[x, y] = Brass[tone == 1 ? 2 : tone]; continue; }
                    }
                    image[x, y] = c[tone];
                }
            return image;
        }

        // ---- Its name ----

        public const int NoonFrames = 9;

        public static PixelImage NoonName(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height, n = Math.Max(1, words.Letters);
            var image = new PixelImage(w, h);
            frame = Math.Max(0, Math.Min(NoonFrames - 1, frame));
            // Where each letter lies.
            var (left, right, top, bottom) = (new int[n], new int[n], new int[n], new int[n]);
            for (int i = 0; i < n; i++) (left[i], top[i], right[i], bottom[i]) = (w, h, -1, -1);
            int Of(int x, int y) => Math.Max(0, Math.Min(n - 1, (int)(words.Along(x, y) * n)));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (words[x, y])
                    {
                        int i = Of(x, y);
                        (left[i], right[i], top[i], bottom[i]) = (Math.Min(left[i], x), Math.Max(right[i], x), Math.Min(top[i], y), Math.Max(bottom[i], y));
                    }
            float row = (words.Bottom - words.Top) / (float)Math.Max(1, words.Rows), r = row * 0.66f;
            const int come = 6;
            // Every second wheel lies behind, and turns against those before it.
            for (int pass = 0; pass < 2; pass++)
                for (int i = pass; i < n; i += 2)
                {
                    if (right[i] < 0) continue;
                    float mx = (left[i] + right[i] + 1) / 2f, my = (top[i] + bottom[i] + 1) / 2f;
                    NameWheel(image, mx, my, r, frame, pass == 0, frame >= 7 ? 1 : 0);
                }
            for (int i = 0; i < n; i++)
            {
                if (right[i] < 0) continue;
                // The first is up in the second picture, the last in the seventh.
                int up = 1 + (n < 2 ? 0 : i * (come - 1) / (n - 1)), left0 = up - frame;
                if (left0 > 2) continue;
                float mx = (left[i] + right[i] + 1) / 2f, my = (top[i] + bottom[i] + 1) / 2f, turn = left0 <= 0 ? 0 : left0 == 1 ? 32 : 78;
                if ((i & 1) == 1) turn = -turn;
                double a = turn * Math.PI / 180;
                float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
                int reach = (int)(r * 1.2f);
                bool struck = left0 == 0 || frame == 7;
                for (int y = (int)my - reach; y <= my + reach; y++)
                    for (int x = (int)mx - reach; x <= mx + reach; x++)
                    {
                        float u = x + 0.5f - mx, v = y + 0.5f - my;
                        int sx = (int)Math.Floor(mx + u * cos + v * sin), sy = (int)Math.Floor(my - u * sin + v * cos);
                        if (x < 0 || y < 0 || x >= w || y >= h || sx < left[i] - 3 || sx > right[i] + 3 || sy < top[i] - 3 || sy > bottom[i] + 4) continue;
                        if (words[sx, sy])
                        {
                            if (Of(sx, sy) != i) continue;
                            float inside = words.In(sx, sy);
                            var color = struck ? Rgba.White : inside <= 1.1f && !words[sx - 1, sy - 1] ? Brass[5] : words.Down(sy) < 0.5f ? new Rgba(255, 236, 160) : inside <= 1.1f ? Brass[3] : Gold;
                            image[x, y] = left0 > 1 ? color.Mix(Brass[1], 0.6f) : left0 == 1 ? color.Mix(Brass[2], 0.25f) : color;
                        }
                        // A dark lip about it, thicker below, over the wheel it stands on.
                        else if (words.Out(sx, sy) < 2.3f || words[sx, sy - 3] || words[sx, sy - 2]) image[x, y] = Brass[0].Scale(0.6f);
                    }
            }
            return image;
        }

        static void NameWheel(PixelImage image, float mx, float my, float r, int frame, bool front, float hot)
        {
            const int teeth = 14, arms = 7;
            double turned = (front ? 1 : -1) * Math.Min(frame, 7) * 0.5;
            var c = front ? Bronze : Verdigris;
            for (int y = Math.Max(0, (int)(my - r - 2)); y <= my + r + 2 && y < image.Height; y++)
                for (int x = Math.Max(0, (int)(mx - r - 2)); x <= mx + r + 2 && x < image.Width; x++)
                {
                    float u = x + 0.5f - mx, v = my - y - 0.5f, far = Far(u, v), light = (v - u) / Math.Max(1, far);
                    double round = Math.Atan2(v, u) / (2 * Math.PI) + 1 + turned / teeth;
                    double tooth = Math.Abs(round * teeth % 1 - 0.5);
                    float edge = tooth < 0.27 ? r : r - 5;
                    if (far > edge + 1.6f) continue;
                    if (far > edge) { image[x, y] = Black; continue; }
                    int tone;
                    double arm = Math.Abs(round * arms % 1 - 0.5);
                    if (far > edge - 1.4f) tone = light > -0.3f ? 4 : 2;
                    else if (far > r - 13) tone = far < r - 11.5f ? 1 : light > 0.3f ? 3 : 2;
                    else tone = arm < 0.12 ? 2 : far > r - 14.5f ? 0 : 1;
                    var color = c[tone];
                    image[x, y] = hot > 0 && far > r - 13 ? color.Mix(Gold, 0.55f) : color.Scale(front ? 0.92f : 0.8f);
                }
        }
    }
}

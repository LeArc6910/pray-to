using System;

namespace Game.Client
{
    // Pieces only the black hydra's effects are put together from (EB9, Docs/BlackHydra.md, Art/BossFx.BlackHydra.cs):
    // teeth, water out of a throat, the wet its necks leave. Lake water is still and dark with one hard bright lip, so
    // none of these is a round lump or a plain ring, which are the sea serpent's.
    static partial class SkillFxArt
    {
        // A tooth pointing +x and hooked over at its tip, size its length. Frame 0 bone, 1 water, 2 the hole one leaves;
        // +4 hooked the other way.
        static PixelImage Fang(Rgba[] r, int size, int frame)
        {
            int high = Math.Max(5, (int)(size * 0.52f) | 1), kind = frame & 3;
            var image = new PixelImage(size, high);
            Rgba lit = kind == 0 ? Rgba.Hex("#FBF7DE") : r[0], mid = kind == 0 ? Rgba.Hex("#D6D3A8") : r[1], low = kind == 0 ? Rgba.Hex("#8E9A78") : r[2], rim = kind == 0 ? Rgba.Hex("#26382F") : r[4];
            if (kind == 2) (lit, mid, low, rim) = (r[4], r[4], A(r[4], 220), r[1]);
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, half = high * 0.36f * (float)Math.Pow(1 - u, 0.62f) * (float)Math.Sqrt(Math.Min(1, 0.25f + u * 9)) + 0.5f, middle = high * (0.33f + 0.52f * u * u * u);
                for (int y = 0; y < high; y++)
                {
                    float v = (y + 0.5f - middle) / half;
                    if (Math.Abs(v) > 1) continue;
                    bool edge = Math.Abs(y + 0.5f - middle) > half - 1;
                    var color = edge ? kind == 2 && v < 0 ? low : rim : v < -0.25f ? lit : v < 0.35f ? mid : low;
                    image[x, (frame & 4) != 0 ? high - 1 - y : y] = color;
                }
            }
            return image;
        }

        // A ripple on still water, seen as low as the floor is: an oval twice as wide as it is high, its near lip bright
        // and its far one dark, open at the sides. Size its width; frames 0 to 2 as it dies away.
        static PixelImage Ripple(Rgba[] r, int size, int frame)
        {
            int high = Math.Max(3, size / 2 | 1), old = Math.Clamp(frame, 0, 2);
            var image = new PixelImage(size, high);
            float cx = size / 2f, cy = high / 2f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f - cx) / (cx - 0.5f), s = 1 - u * u;
                if (s < 0.12f + 0.12f * old) continue;
                float bow = (cy - 0.6f) * (float)Math.Sqrt(s);
                int far = (int)(cy - bow), near = (int)(cy + bow);
                bool gap = old > 0 && Noise(x / 3, size, 61 + old) < 0.22f * old;
                if (gap) continue;
                if (near < high) image[x, near] = old == 0 ? r[Math.Abs(u) < 0.55f ? 0 : 1] : old == 1 ? r[1] : A(r[2], 200);
                if (size > 14 && old < 2 && near - 1 >= 0) image[x, near - 1] = A(r[3], 200);
                if (far >= 0) image[x, far] = A(old == 0 ? r[2] : r[3], 220);
                if (size > 22 && old == 0 && far + 1 < high) image[x, far + 1] = A(r[4], 170);
            }
            return image;
        }

        // The print of a wet neck dragged by: rows of scales, each a U lying open to the way it went (+x). Size its
        // length; frames 0 to 2 as it dries, from the edges in.
        static PixelImage Scales(Rgba[] r, int size, int frame)
        {
            int high = Math.Max(8, size / 2), dry = Math.Clamp(frame, 0, 2);
            const int wide = 8, tall = 7;
            var image = new PixelImage(size, high);
            for (int y = 0; y < high; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int row = y / tall, shift = (row & 1) * wide / 2, col = (x + shift) / wide;
                    float u = (x + shift) % wide - wide / 2f + 0.5f, v = y % tall - tall / 2f + 0.5f;
                    float ex = (x + 0.5f - size / 2f) / (size / 2f), ey = (y + 0.5f - high / 2f) / (high / 2f), out_ = ex * ex * ex * ex + ey * ey;
                    if (out_ > 1 - 0.22f * dry - 0.25f * Noise(col, row, 71)) continue;
                    if (Noise(col, row, 73) < 0.1f + 0.2f * dry) continue;
                    // The bow of a scale at its fore end, the gleam just inside it.
                    float bow = 3.3f - v * v * 0.38f;
                    if (Math.Abs(u - bow) < 0.75f) image[x, y] = dry == 0 ? r[Noise(col, row, 75) > 0.6f ? 1 : 2] : dry == 1 ? r[3] : A(r[3], 170);
                    else if (u < bow) image[x, y] = A(r[4], dry == 0 ? u > bow - 2 ? 210 : 170 : dry == 1 ? 130 : 70);
                }
            }
            return image;
        }

        // What a drop throws up off still water, seen from the side: a thin wall that opens in points, a drop off each, and
        // falls back. Size how wide it gets; frames 0 to 5 its life. It stands on the picture's lowest row.
        static PixelImage Crown(Rgba[] r, int size, int frame)
        {
            int high = Math.Max(6, (int)(size * 0.8f)), at = Math.Clamp(frame, 0, 5);
            var image = new PixelImage(size, high);
            float rise = new[] { 0.5f, 0.9f, 1f, 0.82f, 0.5f, 0.2f }[at], open = new[] { 0.55f, 0.72f, 0.86f, 0.95f, 1f, 1f }[at];
            int points = Math.Clamp(size / 14, 2, 6);
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f - size / 2f) / (size / 2f * open);
                if (Math.Abs(u) > 1) continue;
                // Points stand out where the wall is seen edge on; between them it dips. The far side's show over the near
                // side's dips, darker.
                float turn = (float)Math.Asin(u) / 3.14159f + 0.5f, near = turn * points % 1, far = (turn * points + 0.5f) % 1;
                float spike = 1 - Math.Abs(near - 0.5f) * 2, behind = 1 - Math.Abs(far - 0.5f) * 2;
                float lean = 0.72f + 0.28f * Math.Abs(u), wall = high * 0.72f * rise * (0.38f + 0.62f * (float)Math.Pow(spike, 1.6)) * lean, back = high * 0.72f * rise * (0.5f + 0.5f * (float)Math.Pow(behind, 1.6)) * lean;
                float foot = high * 0.13f * (float)Math.Sqrt(1 - u * u);
                for (int y = 0; y < high; y++)
                {
                    float up = high - 0.5f - y;
                    if (at >= 3 && Noise(x / 2, y / 2, 81 + at) < 0.17f * (at - 2)) continue;
                    if (up <= wall && up >= high * 0.13f - foot)
                    {
                        float k = up / Math.Max(1, wall);
                        image[x, y] = wall - up < 1.6f ? r[0] : Math.Abs(near - 0.5f) < 0.09f && k > 0.25f ? r[1] : k > 0.62f ? r[1] : k > 0.24f ? r[2] : r[3];
                    }
                    else if (up <= back && up > wall) image[x, y] = back - up < 1.2f ? r[2] : r[4];
                }
                // The drop thrown off its point.
                if (spike > (size > 40 ? 0.86f : 0.7f) && at >= 1 && at <= 4)
                {
                    int top = high - 1 - (int)(wall + high * 0.07f * at);
                    for (int k = 0; k < (size > 40 ? 3 : 2); k++) if (top + k >= 0 && top + k < high) image[x, top + k] = r[k == 0 ? 0 : 1];
                }
            }
            return image;
        }

        // A length of black water standing on end, size its width, ColumnTall high. Frame & 3
        // how it heaves; +4 its head, foaming over, +8 the thinned end of one falling; the lengths meet.
        public const int ColumnTall = 32;

        static PixelImage Column(Rgba[] r, int size, int frame)
        {
            int beat = frame & 3;
            bool head = (frame & 4) != 0, tail = (frame & 8) != 0;
            var image = new PixelImage(size, ColumnTall);
            for (int y = 0; y < ColumnTall; y++)
            {
                float down = (y + beat * 8) / (float)ColumnTall, sway = (float)Math.Sin(down * Math.PI * 2) * size * 0.05f;
                float half = size * 0.43f + (float)Math.Sin(down * Math.PI * 2 + 1) * size * 0.03f;
                if (tail) half *= 0.12f + 0.88f * (float)Math.Pow((y + 1f) / ColumnTall, 0.7f);
                if (head) half *= Math.Min(1, 0.35f + (float)Math.Sqrt(y / 12f) * 0.72f) * (y < 14 ? 1.12f : 1);
                float middle = size / 2f + sway;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - middle) / half;
                    if (Math.Abs(u) > 1) continue;
                    int falls = (y + beat * 8) & (ColumnTall - 1);
                    // Its edges are torn in threads, not drawn with a ruler.
                    if (half - Math.Abs(u) * half < 2.4f * Noise(u < 0 ? 1 : 2, falls / 3, 97)) continue;
                    float strand = Noise(x / 2, falls / 7, 91);
                    var color = Math.Abs(u) > 1 - 2.2f / half ? u < 0 ? r[1] : r[2] : u < -0.45f ? r[2] : u > 0.62f ? r[3] : r[4];
                    // Threads of light running down in it.
                    if (strand > 0.86f && Math.Abs(u) < 0.8f) color = u < 0 ? r[1] : r[2];
                    if (head && y < 9 + 5 * Noise(x / 2, beat, 93)) color = Noise(x, y, 95) > 0.3f ? r[0] : r[1];
                    image[x, y] = color;
                }
            }
            return image;
        }

        // Wet floor: a ragged dark patch with the light lying in short level lines on it. Size its width (it is as flat as
        // a ripple is); frame & 3 which, +4 and +8 as it dries in from its rim, +12 the wet alone, to run several together.
        static PixelImage Slick(Rgba[] r, int size, int frame)
        {
            int high = Math.Max(4, (int)(size * 0.6f)), kind = frame & 3, dry = (frame >> 2) % 3;
            bool bare = frame >= 12;
            var image = new PixelImage(size, high);
            for (int y = 0; y < high; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - size / 2f) / (size / 2f), v = (y + 0.5f - high / 2f) / (high / 2f), a = (float)Math.Atan2(v, u);
                    float edge = 0.78f + 0.13f * (float)Math.Sin(a * 3 + kind * 1.7f) + 0.09f * (float)Math.Sin(a * 7 + kind * 2.9f) - 0.16f * dry;
                    float d = (float)Math.Sqrt(u * u + v * v);
                    if (d > edge) continue;
                    bool rim = !bare && d > edge - 2.4f / size;
                    if (dry == 2 && !Thin(x, y, 0.62f)) continue;
                    if (rim) image[x, y] = v > 0.1f ? A(r[dry == 0 ? 1 : 2], 225) : A(r[3], 200);
                    else if (!bare && dry < 2 && y % 5 == 1 && Noise((x + y * 5) / 9, y, 101 + kind) > 0.84f + 0.06f * dry) image[x, y] = A(r[dry == 0 ? 0 : 1], 220);
                    else image[x, y] = A(r[4], d < edge * 0.7f ? 185 : 150);
                }
            }
            return image;
        }

        // The front of a wave coming on toward +x, seen from above: fingers of foam reaching over, the lit lip behind them,
        // then its dark back drawn out in streaks. Size how broad it is; frame & 3 its fingers' four beats.
        static PixelImage Crest(Rgba[] r, int size, int frame)
        {
            int deep = Math.Max(10, (int)(size * 0.62f)), beat = frame & 3;
            var image = new PixelImage(deep, size);
            for (int y = 0; y < size; y++)
            {
                float across = (y + 0.5f) / size, bow = 1 - (2 * across - 1) * (2 * across - 1);
                // Fingers of no one width: three swells of it that never fall in step.
                float finger = 0.5f + 0.27f * (float)Math.Sin(across * size * 0.115f + beat * 1.57f) + 0.17f * (float)Math.Sin(across * size * 0.29f + 2 + beat * 2.4f) + 0.12f * (Noise(y / 3, beat, 111) - 0.5f);
                float front = deep * (0.66f + 0.14f * bow) + deep * 0.2f * finger;
                float back = deep * (0.55f - 0.5f * bow * (0.5f + 0.5f * Noise(y / 2, 5, 113)));
                for (int x = 0; x < deep; x++)
                {
                    if (x > front || x < back) continue;
                    float gap = front - x;
                    // Hollow under the fingers: the wave curls over.
                    if (gap < 1.6f) image[x, y] = r[0];
                    else if (gap < deep * 0.13f) image[x, y] = finger > 0.55f ? r[0] : r[1];
                    else if (gap < deep * 0.24f) image[x, y] = r[1];
                    else if (gap < deep * 0.36f) image[x, y] = r[4];
                    else if (gap < deep * 0.6f) image[x, y] = Noise(x / 5, y, 115) > 0.75f ? r[1] : r[2];
                    else if (Noise(x / 6, y, 117) > 0.3f + 0.5f * (gap / deep - 0.6f)) image[x, y] = Noise(x / 6, y / 2, 119) > 0.6f ? r[2] : r[3];
                }
            }
            return image;
        }

        // Water shot out hard along +x: a white thread twisting in a dark skin, broken nowhere. Size its length; frame & 3
        // its twist, +4 to +16 thicker. Lengths of sixteen meet.
        static PixelImage Gush(Rgba[] r, int size, int frame)
        {
            int beat = frame & 3, thick = 7 + 6 * Math.Clamp(frame >> 2, 0, 4);
            var image = new PixelImage(size, thick);
            float middle = thick / 2f;
            for (int x = 0; x < size; x++)
            {
                float turn = (x - beat * 8) / 32f * (float)Math.PI * 2, thread = middle + (float)(Math.Sin(turn) * 0.13 + Math.Sin(turn * 2 + 1) * 0.05) * thick, half = middle - 0.4f - 0.5f * (float)(1 + Math.Sin(turn * 2 + 1)) * thick * 0.07f;
                for (int y = 0; y < thick; y++)
                {
                    float off = Math.Abs(y + 0.5f - middle);
                    if (off > half) continue;
                    float near = Math.Abs(y + 0.5f - thread);
                    image[x, y] = near < thick * (0.07f + 0.05f * (float)Math.Sin(turn + 2)) + 0.4f ? r[0] : off > half - 1.1f ? r[3] : near < thick * 0.26f ? r[1] : Noise((x - beat * 8 + 64) / 6, y, 121) > 0.72f ? r[1] : r[2];
                }
            }
            return image;
        }

        // What a jet dragged along the floor leaves: a groove full of black water, wet lips standing along both its sides.
        // Size its length, frame & 1 which, +2 and +4 as it dries. Lengths meet.
        static PixelImage Furrow(Rgba[] r, int size, int frame)
        {
            const int thick = 15;
            int kind = frame & 1, dry = Math.Clamp(frame >> 1, 0, 2);
            var image = new PixelImage(size, thick);
            for (int x = 0; x < size; x++)
            {
                float turn = x / 32f * (float)Math.PI * 2 + kind * 2;
                float groove = 3.6f + 0.7f * (float)Math.Sin(turn * 2) - 0.9f * dry, wet = groove + 2.6f + 0.9f * (float)Math.Sin(turn * 3 + 1) - 0.5f * dry;
                for (int y = 0; y < thick; y++)
                {
                    float v = y + 0.5f - thick / 2f, off = Math.Abs(v);
                    if (off > wet) continue;
                    if (dry == 2 && !Thin(x, y, 0.7f)) continue;
                    if (off < groove - 1) image[x, y] = dry == 0 && Noise(x / 6, y, 131 + kind) > 0.8f ? A(r[1], 230) : A(r[4], 225 - 50 * dry);
                    else if (off < groove) image[x, y] = v > 0 ? dry == 0 ? r[1] : r[2] : A(dry == 0 ? r[2] : r[3], 230);
                    else image[x, y] = A(r[4], 120 - 30 * dry);
                }
            }
            return image;
        }

        // Something of it under the water, coming up: frame 0 a head with its horns laid back and its neck behind it
        // (pointing +x), 1 the whole of its body with its three necks. Size its length. Its eyes are lit in frames 2 and 3.
        static PixelImage Murk(Rgba[] r, int size, int frame)
        {
            bool body = (frame & 1) != 0, lit = (frame & 2) != 0;
            int high = Math.Max(6, (int)(size * (body ? 0.74f : 0.42f)));
            var image = new PixelImage(size, high);
            void Blob(float x0, float y0, float x1, float y1, float w0, float w1)
            {
                for (int y = 0; y < high; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float px = (x + 0.5f) / size, py = (y + 0.5f - high / 2f) / size, dx = x1 - x0, dy = y1 - y0;
                        float t = Clamp01(((px - x0) * dx + (py - y0) * dy) / Math.Max(1e-5f, dx * dx + dy * dy)), ex = px - x0 - dx * t, ey = py - y0 - dy * t, w = w0 + (w1 - w0) * t;
                        float d = (float)Math.Sqrt(ex * ex + ey * ey) / w;
                        if (d > 1) continue;
                        if (d > 0.72f && !Thin(x, y, 0.55f)) continue;
                        if (d <= 0.72f || !image.IsSet(x, y)) image[x, y] = A(r[4], d > 0.72f ? 190 : 225);
                    }
                }
            }
            void Eye(float x, float y)
            {
                int ex = (int)(x * size), ey = (int)(high / 2f + y * size), wide = Math.Max(2, size / 14);
                for (int i = 0; i < wide; i++)
                {
                    if (image.Inside(ex + i, ey)) image[ex + i, ey] = Rgba.Hex(lit ? "#FFF3A0" : "#B8A948");
                    if (size > 30 && image.Inside(ex + i, ey + 1)) image[ex + i, ey + 1] = Rgba.Hex(lit ? "#E8C840" : "#7E7638");
                }
            }
            if (body)
            {
                Blob(0.3f, 0, 0.56f, 0, 0.15f, 0.17f);
                Blob(0.28f, 0, 0.02f, 0.06f, 0.09f, 0.015f);
                for (int k = -1; k <= 1; k++)
                {
                    Blob(0.6f, k * 0.07f, 0.8f, k * 0.2f, 0.06f, 0.045f);
                    Blob(0.8f, k * 0.2f, 0.93f, k * 0.24f, 0.05f, 0.035f);
                    Eye(0.87f, k * 0.24f - 0.025f);
                    Eye(0.87f, k * 0.24f + 0.02f);
                }
                foreach (int s in Two)
                {
                    Blob(0.5f, s * 0.14f, 0.6f, s * 0.3f, 0.04f, 0.035f);
                    Blob(0.28f, s * 0.12f, 0.2f, s * 0.28f, 0.045f, 0.035f);
                }
            }
            else
            {
                Blob(0.04f, 0.06f, 0.4f, -0.02f, 0.05f, 0.085f);
                Blob(0.4f, -0.02f, 0.62f, 0, 0.085f, 0.13f);
                Blob(0.62f, 0, 0.93f, 0, 0.14f, 0.055f);
                foreach (int s in Two)
                {
                    Blob(0.6f, s * 0.09f, 0.42f, s * 0.18f, 0.035f, 0.012f);
                    Eye(0.7f, s * 0.075f - (s < 0 ? 0 : 0.01f));
                }
            }
            return image;
        }

        static readonly int[] Two = { -1, 1 };

        // A drop on its way: round before, drawn out thin behind (it flies toward +x). Size its length; frames 0 to 2 paler
        // to darker.
        static PixelImage Bead(Rgba[] r, int size, int frame)
        {
            int high = Math.Max(2, size * 9 / 20), shade = Math.Clamp(frame, 0, 2);
            var image = new PixelImage(size, high);
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, half = high / 2f * (u > 0.6f ? (float)Math.Sqrt(Math.Max(0, 1 - (u - 0.6f) * (u - 0.6f) / 0.17f)) : 0.1f + 0.9f * u / 0.6f);
                for (int y = 0; y < high; y++)
                {
                    float v = y + 0.5f - high / 2f;
                    if (Math.Abs(v) > Math.Max(half, 0.5f)) continue;
                    image[x, y] = high > 3 && v > half - 1 ? r[Math.Min(4, shade + 2)] : u > 0.5f && u < 0.85f && v < 0 ? r[shade] : r[shade + 1];
                }
            }
            return image;
        }
    }
}

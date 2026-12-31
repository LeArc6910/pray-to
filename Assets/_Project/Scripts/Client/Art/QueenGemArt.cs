using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The place of the crystal queen's prison (Docs/BossUltimate.md): the inside of one great cut stone. Under her its
    // table, round that the facets, each a colour of its own out of the same deep blue, their edges alight; beyond them
    // the crystal closes in. The walls of light are laid over it (Wall), as they are in the room.
    static class QueenGemArt
    {
        static readonly Rgba Ink = new Rgba(7, 11, 30), Night = new Rgba(12, 24, 56), Sea = new Rgba(18, 52, 92), Sky = new Rgba(30, 88, 126), Violet = new Rgba(40, 28, 82), Rose = new Rgba(86, 36, 92);
        static readonly Rgba Edge = new Rgba(92, 164, 206), Bright = new Rgba(196, 238, 252), Pink = new Rgba(238, 156, 216), White = new Rgba(246, 253, 255);
        public static readonly Rgba Deep = new Rgba(6, 10, 28);

        sealed class Facet
        {
            public float Ax, Ay, Bx, By, Cx, Cy;
            public Rgba From, To;
            public int Seed;
            // How far inside each of its edges (pixels), negative outside.
            public float Inside(float x, float y)
            {
                float Off(float ax, float ay, float bx, float by) => ((bx - ax) * (y - ay) - (by - ay) * (x - ax)) / MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                float a = Off(Ax, Ay, Bx, By), b = Off(Bx, By, Cx, Cy), c = Off(Cx, Cy, Ax, Ay);
                return a >= 0 && b >= 0 && c >= 0 ? MathF.Min(a, MathF.Min(b, c)) : a <= 0 && b <= 0 && c <= 0 ? -MathF.Max(a, MathF.Max(b, c)) : -1;
            }
        }

        // Cut like a brilliant: the table, the star facets round it, then the long ones out to the wall. Turned a little,
        // and no two sides alike, so that no line of it is taken for one of the walls of light.
        static readonly List<Facet> Facets = Cut();

        static List<Facet> Cut()
        {
            var facets = new List<Facet>();
            const int Sides = 7;
            const float Turned = 0.31f;
            (float X, float Y)[] Ring(int count, float r, float turn, int salt)
            {
                var ring = new (float, float)[count];
                for (int i = 0; i < count; i++)
                {
                    float way = Turned + (i + turn + 0.34f * (PixelNoise.Value(i, salt, 411) - 0.5f)) * 2 * MathF.PI / count, far = r * (0.9f + 0.2f * PixelNoise.Value(i, salt, 412));
                    ring[i] = (MathF.Cos(way) * far, MathF.Sin(way) * far);
                }
                return ring;
            }
            var table = Ring(Sides, 60, 0, 1);
            var star = Ring(Sides, 116, 0.5f, 2);
            var girdle = Ring(Sides * 2, 300, 0.25f, 3);
            void Add((float X, float Y) a, (float X, float Y) b, (float X, float Y) c, bool flat = false)
            {
                int seed = facets.Count;
                float mx = (a.X + b.X + c.X) / 3, my = (a.Y + b.Y + c.Y) / 3, far = MathF.Sqrt(mx * mx + my * my), light = (-mx - my) / (far + 1) * 0.5f + 0.5f, chance = PixelNoise.Value(seed, 7, 413);
                var cool = Night.Mix(Sea, 0.35f + 0.65f * light);
                var from = chance < 0.24f ? Violet.Mix(Rose, 0.5f * light + 0.2f) : chance < 0.44f ? Sea.Mix(Sky, light) : cool;
                facets.Add(new Facet { Ax = a.X, Ay = a.Y, Bx = b.X, By = b.Y, Cx = c.X, Cy = c.Y, From = flat ? Night.Mix(Sea, 0.45f) : from, To = flat ? Night : from.Mix(Ink, 0.62f), Seed = seed });
            }
            for (int i = 0; i < Sides; i++)
            {
                int next = (i + 1) % Sides;
                Add((0, 0), table[i], table[next], true);
                Add(table[i], star[i], table[next]);
                Add(table[next], star[i], star[next]);
                Add(star[i], girdle[2 * i], girdle[2 * i + 1]);
                Add(star[i], girdle[2 * i + 1], star[next]);
                Add(star[next], girdle[2 * i + 1], girdle[(2 * i + 2) % (2 * Sides)]);
            }
            return facets;
        }

        public static PixelImage Floor(int across, int down)
        {
            const int S = UltimateArt.ChunkSize, W = UltimateArt.Whole;
            var image = new PixelImage(S, S);
            int last = 0;
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = across * S + i + 0.5f - W / 2f, y = down * S + j + 0.5f - W / 2f, far = MathF.Sqrt(x * x + y * y);
                    float inside = Facets[last].Inside(x, y);
                    for (int f = 0; f < Facets.Count && inside < 0; f++)
                    {
                        inside = Facets[f].Inside(x, y);
                        if (inside >= 0) last = f;
                    }
                    var facet = Facets[last];
                    // The table is one flat stone: its spokes are not cut.
                    bool table = last % 6 == 0;
                    if (table)
                    {
                        float ax = facet.Cx - facet.Bx, ay = facet.Cy - facet.By;
                        inside = MathF.Abs(ax * (y - facet.By) - ay * (x - facet.Bx)) / MathF.Sqrt(ax * ax + ay * ay);
                    }
                    int px = (int)(x + 999), py = (int)(y + 999);
                    float dither = PixelNoise.Value(px, py, 414) - 0.5f;
                    // Light along one side of each, in steps.
                    float way = 1.9f * PixelNoise.Value(facet.Seed, 3, 415) - 0.4f, run = (x * MathF.Cos(way) + y * MathF.Sin(way)) / 74 + PixelNoise.Value(facet.Seed, 4, 415);
                    float step = MathF.Floor((run - MathF.Floor(run)) * 5 + 0.5f * dither) / 4;
                    var color = facet.To.Mix(facet.From, Math.Clamp(table ? 0.35f + 0.3f * step : step, 0, 1));
                    // Gleams that run slant across a face, broken at its edges: it is glass, not paint.
                    float gleam = (x * 0.8f + y + 41 * PixelNoise.Value(facet.Seed, 5, 416)) / 58, gu = gleam - MathF.Floor(gleam);
                    if (inside > 3 && (gu < 0.075f || gu is > 0.12f and < 0.15f) && PixelNoise.Value(facet.Seed, (int)MathF.Floor(gleam) + 40, 417) < 0.42f) color = color.Mix(Edge, 0.15f);
                    if (inside < 0.75f) color = color.Mix(facet.Seed % 5 == 0 ? Pink : Edge, table ? 0.32f : 0.36f);
                    else if (inside < 1.8f) color = color.Mix(Edge, 0.16f);
                    else if (inside < 3.2f) color = color.Mix(Ink, 0.3f);
                    if (far < 46) color = color.Mix(Sky, 0.35f * MathF.Floor((1 - far / 46) * 5 + 0.6f * dither + 0.5f) / 5);
                    float speck = PixelNoise.Value(px, py, 418);
                    if (speck < 0.0011f) color = Bright.Mix(color, 0.35f);
                    else if (speck < 0.0018f) color = Pink.Mix(color, 0.4f);
                    image[i, j] = color;
                }
            return image;
        }

        // ---- The crystal that closes in round it: a point of it, looking down to its tip. ----

        public const int SpireWidth = 56, SpireHeight = 132, Spires = 3;

        public static PixelImage Spire(int variant)
        {
            var image = new PixelImage(SpireWidth, SpireHeight);
            float half = SpireWidth / 2f - 2 - 5 * variant, ridge = (variant - 1) * 5, shoulder = 34 + 10 * variant;
            for (int y = 0; y < SpireHeight; y++)
                for (int x = 0; x < SpireWidth; x++)
                {
                    float up = SpireHeight - 2 - y, wide = half * Math.Clamp(up / shoulder, 0, 1), dx = x + 0.5f - SpireWidth / 2f, line = ridge * Math.Clamp(up / shoulder, 0, 1);
                    if (up < 0 || MathF.Abs(dx) > wide) continue;
                    float side = MathF.Min(wide - MathF.Abs(dx), MathF.Abs(dx - line));
                    var face = dx < line ? (dx < line - half * 0.55f ? Sea : Sky) : dx > line + half * 0.5f ? Ink : Violet.Mix(Night, 0.4f);
                    if (up < shoulder) face = face.Mix(Edge, 0.18f);
                    float fade = Math.Clamp(y / 40f, 0, 1);
                    var color = Deep.Mix(face, 0.25f + 0.75f * fade);
                    if (side < 0.8f) color = color.Mix(dx < line + 1 ? Bright : Pink, 0.6f * fade);
                    else if (MathF.Abs(up - shoulder + 0.3f * MathF.Abs(dx - line)) < 0.7f) color = color.Mix(Edge, 0.6f * fade);
                    else if (dx < line && (x + y) % 23 < 2) color = color.Mix(Edge, 0.35f * fade);
                    image[x, y] = color;
                }
            return image;
        }

        // ---- One wall of light, from crystal to crystal: two threads with light between them. ----

        public const int WallHeight = 14, WallFrames = 4;

        public static PixelImage Wall(int length, int frame, bool blazing)
        {
            var image = new PixelImage(length, WallHeight);
            const float mid = WallHeight / 2f - 0.5f;
            for (int x = 0; x < length; x++)
                for (int y = 0; y < WallHeight; y++)
                {
                    float off = MathF.Abs(y - mid), ends = MathF.Min(1, MathF.Min(x, length - 1 - x) / 8f);
                    bool thread = off is > 2 and < 3;
                    int beat = (x + frame * 6 + (y > mid ? 11 : 0)) % 24;
                    if (thread) image[x, y] = (blazing || beat < 9 ? White : beat < 16 ? Bright : Edge).WithAlpha((int)(235 * (0.4f + 0.6f * ends)));
                    else if (off < 2) image[x, y] = (blazing ? White : (x + frame * 3) % 12 < 3 ? Bright : Edge).WithAlpha(blazing ? 190 : (x * 3 + y * 5 + frame * 3) % 12 < 3 ? 120 : 62);
                    else if (off < 4) image[x, y] = Edge.WithAlpha(blazing ? 150 : 60);
                    else if (off < 6 && (x + y) % 2 == 0) image[x, y] = Edge.WithAlpha(blazing ? 90 : 26);
                }
            return image;
        }

        // ---- Its name ----

        public const int NameFrames = 7;
        static readonly float[] Apart = { 58, 34, 17, 6, 0, 0, 0 };

        // A plate of crystal broken in six comes together, and what each piece holds of the word with it.
        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            frame = Math.Clamp(frame, 0, NameFrames - 1);
            float apart = Apart[frame], cx = w / 2f, cy = h / 2f, halfW = w / 2f - 8, halfH = h / 2f - 3, cut = MathF.Min(halfW * 0.4f, halfH);
            bool flash = frame == 4;
            // How far inside the plate, a long six-sided one.
            float Plate(float x, float y)
            {
                float ax = MathF.Abs(x - cx), ay = MathF.Abs(y - cy), slant = (halfW - ax - ay * cut / halfH) * halfH / MathF.Sqrt(halfH * halfH + cut * cut);
                return MathF.Min(halfH - ay, slant);
            }
            // The breaks run out from near its middle, none of them straight. Which piece, and how far from its nearest break.
            (int Piece, float Off) Broken(float x, float y)
            {
                float dx = (x - cx) / halfW, dy = (y - cy) / halfH, r = MathF.Sqrt(dx * dx + dy * dy);
                float way = MathF.Atan2(dy, dx) / (2 * MathF.PI) * 6 + 6.35f + 0.3f * MathF.Abs((r * 3.1f) % 2 - 1);
                float u = way - MathF.Floor(way);
                return ((int)MathF.Floor(way) % 6, MathF.Min(u, 1 - u) * MathF.PI / 3 * MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)));
            }
            for (int piece = 0; piece < 6; piece++)
            {
                float out_ = (piece + 0.15f) / 6 * 2 * MathF.PI, ox = MathF.Round(MathF.Cos(out_) * apart * 1.5f), oy = MathF.Round(MathF.Sin(out_) * apart * 0.55f);
                var glass = piece % 3 == 0 ? Sea : piece % 3 == 1 ? Night.Mix(Sea, 0.5f) : Violet.Mix(Sea, 0.3f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int sx = x - (int)ox, sy = y - (int)oy;
                        float rim = Plate(sx + 0.5f, sy + 0.5f);
                        if (rim < 0) continue;
                        var (which, off) = Broken(sx + 0.5f, sy + 0.5f);
                        if (which != piece) continue;
                        float near = words.Out(sx, sy);
                        Rgba color;
                        if (words[sx, sy])
                        {
                            float inside = words.In(sx, sy), at = words.Down(sy);
                            // Cut like a stone: a white upper edge, a clear face broken by one slant, a deep lower one.
                            float slant = at + 0.16f * MathF.Sin(sx * 0.23f + piece);
                            color = slant < 0.34f ? White : slant < 0.62f ? new Rgba(170, 230, 250) : new Rgba(108, 182, 232);
                            if (inside <= 1.2f) color = !words[sx, sy - 1] || !words[sx - 1, sy] ? White : new Rgba(232, 146, 214);
                            if (flash) color = Rgba.White;
                        }
                        else
                        {
                            float gleam = ((sx + sy * 1.3f) / 46) % 1;
                            color = glass.Mix(Ink, 0.25f + 0.45f * (sy / (float)h));
                            if (gleam < 0.1f || gleam is > 0.15f and < 0.18f) color = color.Mix(Edge, 0.28f);
                            if (rim < 7 && rim > 5.6f) color = color.Mix(Edge, 0.5f);
                            if (near < 4.2f) color = near < 1.6f ? new Rgba(8, 16, 44) : color.Mix(Ink, 0.75f);
                            if (flash) color = color.Mix(Bright, 0.55f);
                        }
                        // Its breaks are bright until they have closed, and are seen a little even then.
                        if (rim < 1.3f) color = sy < cy ? White : Edge;
                        else if (off < (frame < 4 ? 1.4f : 0.7f) && !(frame > 4 && words[sx, sy])) color = frame < 4 ? White : color.Mix(Bright, 0.5f);
                        image[x, y] = color.WithAlpha(words[sx, sy] || near < 4.2f || rim < 1.3f ? 255 : 232);
                    }
            }
            // Splinters knocked out as it shuts.
            if (frame >= 4)
                for (int k = 0; k < 26; k++)
                {
                    float way = PixelNoise.Value(k, 1, 421) * 2 * MathF.PI, far = 0.9f + 0.12f * (frame - 3) * (0.4f + PixelNoise.Value(k, 2, 421));
                    int x = (int)(cx + MathF.Cos(way) * halfW * far), y = (int)(cy + MathF.Sin(way) * halfH * far);
                    int size = k % 3 == 0 ? 2 : 1;
                    if (frame < 6 || k % 2 == 0) image.Fill(x, y, size, size, k % 4 == 0 ? Pink : White);
                }
            return image;
        }
    }
}

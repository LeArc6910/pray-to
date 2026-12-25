using System;

namespace Game.Client
{
    // The place of 하늘에서 지는 날개 (Docs/BossUltimate.md 5): the nave of a cathedral with no roof left, cold flags laid
    // askew, the stumps of its pillars round the edge, black feathers drifted against them, and the light of its great
    // rose window lying on the floor. And its name, which black feathers settle into. Every feather here is black and lies
    // down or falls: one that stands is a rule (WorldView.FallenApostle.Ultimates.cs).
    static partial class FallenApostleArt
    {
        static readonly Rgba[] Flags = { new Rgba(23, 25, 35), new Rgba(37, 40, 54), new Rgba(44, 48, 63), new Rgba(52, 57, 73), new Rgba(66, 72, 90) };

        // The stumps of the pillars, in tiles from the middle: just past the arena's floor.
        static readonly (float X, float Y, float R)[] Pillars =
        {
            (-11.5f, 2.6f, 0.85f), (11.5f, 2.6f, 0.85f), (-11.5f, -2.6f, 0.85f), (11.5f, -2.6f, 0.85f), (-8.6f, 8.2f, 0.9f), (8.6f, 8.2f, 0.9f), (-8.6f, -8.2f, 0.9f), (8.6f, -8.2f, 0.9f), (-3.4f, 11.5f, 0.75f), (3.4f, 11.5f, 0.75f),
        };

        // One of the nine pictures of its floor (UltimateArt).
        public static PixelImage Nave(int across, int down)
        {
            const int Size = UltimateArt.ChunkSize, SlabWide = 30, SlabTall = 20;
            var image = new PixelImage(Size, Size);
            for (int py = 0; py < Size; py++)
                for (int px = 0; px < Size; px++)
                {
                    int x = across * Size + px - UltimateArt.Whole / 2, y = down * Size + py - UltimateArt.Whole / 2;
                    // Flags in a running bond, a little out of true: each has its own tone and its own chipped corner.
                    int wx = x + 1000 + (int)(3 * UltimateArt.Smooth(x / 40f, y / 40f, 811)), wy = y + 1000 + (int)(3 * UltimateArt.Smooth(x / 40f, y / 40f, 812));
                    int row = wy / SlabTall, shift = row % 2 * SlabWide / 2, col = (wx + shift) / SlabWide, ix = (wx + shift) % SlabWide, iy = wy % SlabTall;
                    float tone = PixelNoise.Value(col, row, 813), r = (float)Math.Sqrt(x * x + y * y) / 16;
                    bool seam = ix == 0 || iy == 0 || Math.Min(ix, SlabWide - ix) + Math.Min(iy, SlabTall - iy) < 2 + (int)(PixelNoise.Value(col, row, 814) * 4);
                    var c = seam ? Flags[0] : tone < 0.28f ? Flags[1] : tone < 0.8f ? Flags[2] : Flags[3];
                    if (!seam && (ix == 1 || iy == 1)) c = c.Mix(Flags[4], 0.35f);
                    if (!seam && (ix == SlabWide - 1 || iy == SlabTall - 1)) c = c.Mix(Flags[0], 0.45f);
                    // Cracked across, here and there.
                    float crack = UltimateArt.Smooth(x / 26f, y / 26f, 815);
                    if (!seam && Math.Abs(crack - 0.5f) < 0.012f && tone > 0.4f) c = Flags[0];
                    // The aisle, worn smooth, runs up the middle of it between two lines of darker stone.
                    int aisle = Math.Abs(x);
                    if (aisle < 40) c = c.Mix(Flags[4], 0.12f);
                    else if (aisle < 44) c = Flags[0].Mix(Flags[1], 0.4f);
                    // Darker toward its walls, in steps.
                    float far = Math.Clamp((r - 8.6f + ((x + y) & 1) * 0.35f) / 3.2f, 0, 1);
                    c = c.Mix(new Rgba(13, 12, 22), 0.85f * (float)Math.Floor(far * 4) / 4);
                    c = Pillar(x / 16f, y / 16f, c);
                    // Feathers drifted against the walls, thinning toward the middle.
                    float heap = Math.Clamp((r - 9.4f) / 2.4f, 0, 1) * (0.35f + UltimateArt.Smooth(x / 22f, y / 22f, 816));
                    image[px, py] = c;
                    if (heap <= 0.25f) continue;
                    int fx = (int)Math.Floor(x / 7f), fy = (int)Math.Floor(y / 4f), lx = x - fx * 7, ly = y - fy * 4;
                    if (PixelNoise.Value(fx, fy, 817) > heap) continue;
                    int slant = PixelNoise.Value(fx, fy, 818) < 0.5f ? 1 : -1, on = ly - 1 - slant * (lx - 3) / 3;
                    if (on == 0) image[px, py] = lx > 4 ? BlackVane[3].Mix(BlackVane[1], 0.35f) : BlackVane[2];
                    else if (Math.Abs(on) == 1 && lx > 0 && lx < 6) image[px, py] = on < 0 ? BlackVane[1] : BlackVane[0];
                }
            return image;
        }

        // The stump of a pillar over the floor, from above and a little ahead: a broken top, its fluted side, its shadow.
        static Rgba Pillar(float x, float y, Rgba under)
        {
            foreach (var p in Pillars)
            {
                float dx = x - p.X, dy = y + p.Y, wide = p.R;
                if (Math.Abs(dx) > wide + 1 || Math.Abs(dy) > wide + 1.4f) continue;
                float top = dx * dx + (dy + 0.7f) * (dy + 0.7f) * 1.7f, foot = dx * dx + dy * dy * 1.7f;
                if (top < wide * wide) return top > wide * wide * 0.8f ? new Rgba(134, 142, 166) : PixelNoise.Value((int)(x * 4), (int)(y * 5), 819) < 0.3f ? new Rgba(74, 80, 100) : new Rgba(98, 105, 128);
                if (foot < wide * wide || Math.Abs(dx) < wide && dy > -0.7f && dy < 0)
                {
                    int flute = (int)Math.Floor((dx / wide + 1) * 4);
                    return flute % 2 == 0 ? new Rgba(62, 66, 86) : new Rgba(45, 48, 66);
                }
                if (dx * dx + (dy - 0.25f) * (dy - 0.25f) * 1.7f < (wide + 0.35f) * (wide + 0.35f)) return new Rgba(12, 11, 20);
            }
            return under;
        }

        // The light of the rose window, lying on the floor: a core, twelve petals about it and twelve lights beyond, the
        // lead between them dark. Whole and faint; it is only a glow that says where the middle is.
        public const int RoseSize = 160;
        public static PixelImage Rose()
        {
            var image = new PixelImage(RoseSize, RoseSize);
            const float Mid = (RoseSize - 1) / 2f;
            var glass = new[] { new Rgba(96, 140, 220), new Rgba(150, 118, 224), new Rgba(120, 178, 226), new Rgba(198, 176, 236) };
            for (int y = 0; y < RoseSize; y++)
                for (int x = 0; x < RoseSize; x++)
                {
                    float dx = x - Mid, dy = y - Mid, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    double turn = Math.Atan2(dy, dx) / (2 * Math.PI) * 12 + 12;
                    int petal = (int)Math.Floor(turn) % 12;
                    float aside = (float)Math.Abs(turn - Math.Floor(turn) - 0.5) * 2;
                    Rgba c;
                    if (r < 11) c = new Rgba(250, 226, 170);
                    else if (r < 13) continue;
                    else if (r < 47)
                    {
                        // A petal: pointed at the core, round at its end.
                        float u = (r - 13) / 34, wide = u < 0.72f ? 0.3f + 0.62f * u : 0.75f * (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow((u - 0.72f) / 0.28f, 2)));
                        if (aside > wide) continue;
                        c = glass[petal % 2 == 0 ? 0 : 1];
                    }
                    else if (r < 50) continue;
                    else if (r < 73)
                    {
                        // A round light between each two of them.
                        double at = (Math.Round(turn - 0.0001) / 12 - 1) * 2 * Math.PI;
                        float ox = dx - 61 * (float)Math.Cos(at), oy = dy - 61 * (float)Math.Sin(at);
                        if (ox * ox + oy * oy > 100) continue;
                        c = glass[(int)Math.Round(turn) % 2 == 0 ? 2 : 3];
                    }
                    else if (r < 76 || r > 78.5f) continue;
                    else c = glass[3];
                    if (((x + y) & 1) == 0) image[x, y] = c;
                }
            return image;
        }

        // ---- Its name ----

        public static readonly float[] FeatherNameComes = { 0, 0.07f, 0.14f, 0.21f, 0.28f, 0.36f, 0.78f, 0.86f, 0.93f };
        const int FeatherNameWhole = 5;

        // The name black feathers settle into: more of it at each picture, the last of them still in the air over it, then
        // whole; and at the end a few that let go of it and fly off.
        public static PixelImage FeatherName(NameWords words, int frame)
        {
            var image = new PixelImage(words.Width, words.Height);
            float settled = frame >= FeatherNameWhole ? 2 : (frame + 0.6f) / FeatherNameWhole;
            bool There(int x, int y) => words[x, y] && words.Along(x, y) * 0.55f + PixelNoise.Value(x / 7, y / 5, 821) * 0.45f < settled;
            for (int y = 0; y < words.Height; y++)
                for (int x = 0; x < words.Width; x++)
                {
                    if (There(x, y))
                    {
                        // Barbs laid down and back across the strokes, no lighter than reads as black.
                        int barb = ((x + 2 * y) % 11 + 11) % 11;
                        image[x, y] = !There(x, y - 1) ? BlackVane[2] : barb == 0 ? new Rgba(48, 40, 72) : barb < 4 ? BlackVane[1] : BlackVane[0];
                    }
                    else if (There(x - 1, y - 2) || There(x, y - 1)) image[x, y] = new Rgba(120, 112, 160, 150);
                }
            // Those in the air: coming down on where they will lie, or going up and away from it.
            for (int i = 0; i < 16; i++)
            {
                float a = PixelNoise.Value(i, 1, 822), b = PixelNoise.Value(i, 2, 822), c = PixelNoise.Value(i, 3, 822);
                float gone = frame > FeatherNameWhole ? (frame - FeatherNameWhole) * (0.6f + 0.4f * c) : -1, fell = Math.Clamp(settled * 1.1f - a * 0.5f, 0, 1.3f);
                if (gone < 0 && fell >= 1 || gone >= 0 && i % 2 == 0) continue;
                float x = words.Width * (0.04f + 0.92f * (i * 0.618f % 1)), rests = words.Top + (words.Bottom - words.Top) * b;
                if (gone >= 0) (x, rests) = (x + gone * 9, (c < 0.5f ? words.Top - 3 : rests) - gone * (8 + 8 * a));
                else rests = -6 + (rests + 6) * fell;
                NamePlume(image, words, x, rests, c < 0.5f ? 1 : -1, 9 + (int)(5 * a), gone >= 0);
            }
            return image;
        }

        // One small feather of the name's, aslant; kept off the letters, so that nothing breaks them up.
        static void NamePlume(PixelImage image, NameWords words, float x, float y, int slant, int length, bool clear)
        {
            for (int i = 0; i < length; i++)
            {
                float u = (i + 0.5f) / length, wide = u < 0.2f ? 0 : 2.6f * (float)Math.Sin(Math.PI * (u - 0.2f) / 0.8f);
                int px = (int)(x + i - length / 2f), py = (int)(y + slant * (i - length / 2f) * 0.45f);
                for (int v = -3; v <= 3; v++)
                {
                    if (Math.Abs(v) > wide && v != 0) continue;
                    int qx = px, qy = py + v;
                    if (qx < 0 || qy < 0 || qx >= image.Width || qy >= image.Height || words.Out(qx, qy) <= (clear ? 3 : 1)) continue;
                    image[qx, qy] = v == 0 ? BlackVane[2] : BlackVane[0];
                }
            }
        }
    }
}

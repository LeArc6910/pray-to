using System;
using System.Collections.Generic;

namespace Game.Client
{
    // What stands in the dream's hall (Docs/EndgameBosses.md EB5): the throne on its steps, braziers of violet fire,
    // the broken stained glass, three things a child remembers, the mirrors of the last ring; and what goes with his
    // blows: the lantern, the crown over a head, the black lance, the long shadow at his feet, the starless sky.
    static partial class OldDemonKingArt
    {
        public const int ThroneWidth = 92, ThroneHeight = 104;
        public const int BrazierWidth = 26, BrazierHeight = 44;
        public const int WindowWidth = 26, WindowHeight = 42;
        public const int MemoryWidth = 26, MemoryHeight = 32;
        public const int MirrorWidth = 42, MirrorHeight = 62;
        public const int LanternWidth = 17, LanternHeight = 25;
        public const int CrownWidth = 17, CrownHeight = 13;
        public const int LanceWidth = 16, LanceHeight = 78;
        public const int LongWidth = 60, LongHeight = 132;
        // The seat of the throne over its foot, where the shadow child sits.
        public const int SeatHeight = 30;
        public const int FireFrames = 4;
        // The sky under the hall, in tiles each way from its middle.
        public const int SkyReach = 14;

        static readonly Rgba[] Stone = Tones("0E0A14", "1C1626", "2E263C", "463C58", "665A7C");
        static readonly Rgba[] Violet = Tones("2A1048", "5A2A9C", "9A5CE8", "DCB4FF");
        static readonly Rgba[] Velvet = Tones("24060E", "4A0E1C", "7A1C2C", "A83440");

        static void Box(PixelImage image, int x0, int y0, int x1, int y1, Func<int, int, Rgba> color)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (image.Inside(x, y)) image[x, y] = color(x, y);
        }

        // Noise that is smooth over so many pixels.
        static float Cloud(int x, int y, int cell, int salt)
        {
            int gx = (int)Math.Floor(x / (float)cell), gy = (int)Math.Floor(y / (float)cell);
            float u = x / (float)cell - gx, v = y / (float)cell - gy;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            float top = PixelNoise.Value(gx, gy, salt) * (1 - u) + PixelNoise.Value(gx + 1, gy, salt) * u;
            return top * (1 - v) + (PixelNoise.Value(gx, gy + 1, salt) * (1 - u) + PixelNoise.Value(gx + 1, gy + 1, salt) * u) * v;
        }

        static PixelImage Inked(PixelImage image) => image.Outlined(Ink);

        // Fire in a picture of its own: its root at a place, its width there.
        static void Fire(PixelImage image, float cx, float cy, float r, int frame, int salt, Func<float, Rgba> tone)
        {
            int reach = (int)(r * 4) + 2;
            for (int y = -reach; y <= (int)r + 1; y++)
                for (int x = -(int)(r * 1.8f) - 1; x <= (int)(r * 1.8f) + 1; x++)
                {
                    float f = FlameAt(x, -y, r, frame, salt);
                    int px = (int)Math.Floor(cx) + x, py = (int)Math.Floor(cy) + y;
                    if (f >= 0.06f && image.Inside(px, py)) image[px, py] = tone(f);
                }
        }

        static Rgba VioletTone(float heat) => heat < 0.16f ? Violet[0] : heat < 0.34f ? Violet[1] : heat < 0.58f ? Violet[2] : Violet[3];

        // The throne of black stone on three steps: horns either side of its high back, a worn red seat, a violet eye
        // of glass at its top that glows while someone sits there.
        public static PixelImage Throne(bool lit)
        {
            var image = new PixelImage(ThroneWidth, ThroneHeight);
            const int cx = ThroneWidth / 2, foot = ThroneHeight - 2;
            // Three steps.
            for (int s = 0; s < 3; s++)
            {
                int half = 43 - s * 7, top = foot - 7 - s * 7;
                Box(image, cx - half, top, cx + half - 1, top + 7, (x, y) =>
                {
                    int down = y - top;
                    float across = Math.Abs(x - cx + 0.5f) / half;
                    if (down == 0) return Stone[4].Mix(Stone[3], across);
                    if (down < 3) return Stone[3].Mix(Stone[2], across * 0.8f);
                    if (down == 3) return Stone[0];
                    // The carpet runs down the middle of them.
                    return (PixelNoise.Hash(x / 5, y / 7 + s, 911) & 7) == 0 ? Stone[2] : Stone[1];
                });
                Box(image, cx - 9 + s, top, cx + 8 - s, top + 7, (x, y) =>
                {
                    int down = y - top, side = Math.Abs(x * 2 - cx * 2 + 1) / 2;
                    if (side >= 8 - s) return down < 3 ? new Rgba(196, 140, 66) : new Rgba(122, 78, 40);
                    return down == 0 ? Velvet[3] : down < 3 ? Velvet[2] : down == 3 ? Velvet[0] : Velvet[1];
                });
            }
            int seat = foot - 21;
            // The back: a tall slab that narrows to a point, its edge raised.
            for (int y = 8; y < seat; y++)
            {
                float v = (y - 8) / (float)(seat - 8);
                int half = (int)(v < 0.22f ? 3 + 13 * v / 0.22f : 16 + 1.6f * v);
                for (int x = cx - half; x < cx + half; x++)
                {
                    int side = Math.Abs(x * 2 - cx * 2 + 1) / 2;
                    bool left = x < cx;
                    var c = side >= half - 1 ? (left ? Stone[4] : Stone[2]) : side >= half - 3 ? (left ? Stone[3] : Stone[1])
                        : side == half - 4 ? Stone[0] : Stone[1];
                    // The padded back, buttoned.
                    if (side < half - 4 && y > 34 && y < seat - 4)
                    {
                        int bx = ((x - cx + 100) + ((y / 6 & 1) == 0 ? 0 : 4)) % 8, by = y % 6;
                        c = bx == 0 && by == 0 ? Velvet[0] : bx < 3 && by < 3 ? Velvet[3] : bx > 5 || by > 4 ? Velvet[1] : Velvet[2];
                        if (side > half - 7) c = Velvet[1];
                    }
                    image[x, y] = c;
                }
            }
            // The glass eye.
            for (int y = -6; y <= 6; y++)
                for (int x = -4; x <= 3; x++)
                {
                    float d = Math.Abs(x + 0.5f) / 4.2f + Math.Abs(y) / 7f;
                    if (d > 1) continue;
                    var glow = lit ? d < 0.35f ? Violet[3] : d < 0.7f ? Violet[2] : Violet[1] : d < 0.4f ? Violet[1] : Violet[0];
                    image[cx + x, 24 + y] = x < -1 && y < 0 && d < 0.75f ? glow.Mix(new Rgba(255, 255, 255), 0.35f) : glow;
                }
            // Horns off its shoulders, curving in over it.
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 60; i++)
                {
                    float t = i / 59f, hx = 15 + 12 * (float)Math.Sin(t * 2.5f), hy = 44 - 42 * t, r = 3.6f * (1 - t) + 0.5f;
                    for (int y = -4; y <= 4; y++)
                        for (int x = -4; x <= 4; x++)
                        {
                            if (x * x + y * y > r * r) continue;
                            int px = (int)Math.Round(cx - 0.5f + side * hx + x), py = (int)Math.Round(hy + y);
                            if (!image.Inside(px, py)) continue;
                            float l = 0.5f - (x * 0.5f + y * 0.4f) / Math.Max(1, r);
                            image[px, py] = HornTone[l > 0.8f ? 3 : l > 0.45f ? 2 : l > 0.1f ? 1 : 0];
                        }
                }
            // Arms that end in claws, and the seat.
            for (int side = -1; side <= 1; side += 2)
                Box(image, side < 0 ? cx - 21 : cx + 14, seat - 14, side < 0 ? cx - 15 : cx + 20, seat - 1, (x, y) =>
                {
                    int down = y - (seat - 14), across = x - (side < 0 ? cx - 21 : cx + 14);
                    return down == 0 ? Stone[4] : down < 3 ? Stone[3] : across < 2 ? Stone[3] : across > 5 ? Stone[0] : (down & 3) == 0 ? Stone[0] : Stone[1];
                });
            Box(image, cx - 14, seat - 10, cx + 13, seat - 1, (x, y) =>
            {
                int down = y - (seat - 10);
                return down < 2 ? Velvet[3] : down < 5 ? Velvet[2] : down == 5 ? Velvet[0] : (x - cx + 28) % 7 == 0 ? Stone[0] : Stone[1];
            });
            return Inked(image);
        }

        // An iron bowl on a stem, violet fire in it; or gone cold with the hall.
        public static PixelImage Brazier(int frame, bool lit)
        {
            var image = new PixelImage(BrazierWidth, BrazierHeight);
            const int cx = BrazierWidth / 2, foot = BrazierHeight - 2;
            for (int side = -1; side <= 1; side++)
                for (int i = 0; i < 7; i++)
                {
                    int x = cx - 1 + side * i, y = foot - 6 + i;
                    if (!image.Inside(x, y)) continue;
                    image[x, y] = side <= 0 ? Stone[3] : Stone[1];
                    if (image.Inside(x + 1, y)) image[x + 1, y] = Stone[1];
                }
            for (int y = foot - 18; y < foot - 5; y++)
            {
                image[cx - 1, y] = Stone[4];
                image[cx, y] = (y & 3) == 0 ? Stone[3] : Stone[1];
            }
            for (int y = 0; y < 8; y++)
            {
                int half = y == 0 ? 10 : y < 3 ? 9 : 9 - (y - 2) * 3 / 2;
                for (int x = cx - half; x < cx + half; x++)
                {
                    float across = (x - cx + half + 0.5f) / (2f * half);
                    image[x, foot - 26 + y] = y == 0 ? across < 0.5f ? Stone[4] : Stone[3] : across < 0.25f ? Stone[3] : across > 0.75f ? Stone[0] : y == 3 && (x & 3) == 0 ? new Rgba(150, 92, 46) : Stone[1];
                }
            }
            image = Inked(image);
            if (lit)
            {
                Fire(image, cx - 0.5f, foot - 28, 5.6f, frame, 3, VioletTone);
                for (int x = cx - 7; x < cx + 7; x++) image[x, foot - 26] = (x + frame & 3) == 0 ? Violet[3] : Violet[2];
            }
            else
                for (int x = cx - 7; x < cx + 7; x++) image[x, foot - 26] = (PixelNoise.Hash(x, 1, 917) & 3) == 0 ? Violet[1] : Stone[0];
            return image;
        }

        // A tall window of stained glass in the hall's north wall: a hero with a light, a king with a crown, a child
        // between them. Pieces of it are out, and a sky without stars is behind.
        public static PixelImage Glass(int which)
        {
            which = (which % 3 + 3) % 3;
            var image = new PixelImage(WindowWidth, WindowHeight);
            const float cx = WindowWidth / 2f;
            for (int y = 0; y < WindowHeight; y++)
                for (int x = 0; x < WindowWidth; x++)
                {
                    float u = x + 0.5f - cx;
                    float arch = y < 12 ? 12 - (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow(1 - y / 12f, 1.7))) * 12 : 0;
                    float half = cx - 1 - arch;
                    if (half <= 0.5f || Math.Abs(u) > half || y > WindowHeight - 2) continue;
                    if (Math.Abs(u) > half - 2 || y > WindowHeight - 4)
                    {
                        image[x, y] = u < 0 ? Stone[4] : Stone[2];
                        continue;
                    }
                    // The panes: a warped lattice, its lead between them.
                    float gx = x + 2.2f * (float)Math.Sin(y * 0.33f + which), gy = y + 1.6f * (float)Math.Sin(x * 0.5f + which * 2);
                    int px = (int)Math.Floor(gx / 5.5f), py = (int)Math.Floor(gy / 7f);
                    bool lead = gx - px * 5.5f < 1 || gy - py * 7f < 1;
                    uint pane = PixelNoise.Hash(px, py + which * 31, 919);
                    var c = (pane & 3) == 0 ? new Rgba(86, 40, 140) : (pane & 3) == 1 ? new Rgba(52, 34, 108) : (pane & 3) == 2 ? new Rgba(120, 32, 74) : new Rgba(66, 30, 92);
                    // The figure.
                    bool head = u * u + (y - 13) * (y - 13) < 11, body = y > 15 && Math.Abs(u) < 2.5f + (y - 15) * 0.22f && y < 36;
                    if (which == 0)
                    {
                        if (body) c = new Rgba(206, 206, 226);
                        if (head) c = new Rgba(244, 206, 170);
                        if (Math.Abs(u - 5.5f) < 1 && y > 8 && y < 26) c = new Rgba(255, 238, 160);
                    }
                    else if (which == 1)
                    {
                        if (body) c = new Rgba(150, 26, 44);
                        if (head) c = new Rgba(236, 180, 156);
                        if (y > 6 && y < 11 && Math.Abs(u) < 4.5f && (y > 8 || ((int)(u + 20) & 1) == 0)) c = new Rgba(244, 176, 66);
                    }
                    else
                    {
                        if (y > 21 && y < 36 && Math.Abs(u) < 2 + (y - 21) * 0.25f) c = new Rgba(236, 160, 70);
                        if (u * u + (y - 19) * (y - 19) < 9) c = new Rgba(228, 224, 246);
                        if (u * u + (y - 8) * (y - 8) < 5) c = new Rgba(255, 232, 140);
                    }
                    if (lead) c = Ink;
                    // The light through it is higher up; some panes are out, their rims caught by it.
                    c = c.Scale(1.05f - y * 0.011f);
                    if ((pane >> 5) % 6 == 0 && !(head && which < 2)) c = lead ? new Rgba(90, 76, 116) : new Rgba(8, 5, 16);
                    image[x, y] = c;
                }
            // A long crack from a corner.
            float cy = 4;
            for (int x = 5; x < WindowWidth - 3; x++)
            {
                cy += (PixelNoise.Hash(x, which, 929) % 100) / 38f;
                if (cy < WindowHeight - 5 && image.IsSet(x, (int)cy)) image[x, (int)cy] = new Rgba(196, 180, 226);
            }
            return Inked(image);
        }

        // One of the three things she remembers, on a low plinth, grey till it is touched: pancakes, a wooden sword,
        // a crayon picture of two people holding hands.
        public static PixelImage Memory(int which, bool lit, int frame)
        {
            which = (which % 3 + 3) % 3;
            var image = new PixelImage(MemoryWidth, MemoryHeight);
            const int cx = MemoryWidth / 2;
            int top = MemoryHeight - 12;
            Box(image, cx - 8, top, cx + 7, top + 9, (x, y) =>
            {
                int down = y - top;
                bool left = x < cx - 4;
                return down == 0 ? Stone[4] : down < 3 ? Stone[3] : down == 3 ? Stone[0] : left ? Stone[3] : x > cx + 3 ? Stone[1] : Stone[2];
            });
            Box(image, cx - 10, top + 8, cx + 9, top + 10, (x, y) => y == top + 8 ? Stone[4] : Stone[1]);
            void Dot(int x, int y, string color)
            {
                if (image.Inside(x, y)) image[x, y] = Rgba.Hex(color);
            }
            if (which == 0)
            {
                for (int x = -7; x <= 6; x++)
                {
                    Dot(cx + x, top - 1, x < 0 ? "#E8E4F0" : "#B8B0C8");
                    if (x > -6 && x < 5)
                        for (int layer = 0; layer < 3; layer++)
                        {
                            Dot(cx + x, top - 2 - layer * 2, "#A8642C");
                            Dot(cx + x, top - 3 - layer * 2, x < -2 ? "#F6C878" : "#E0A050");
                        }
                }
                for (int x = -4; x <= 3; x++) Dot(cx + x, top - 8, x < 1 ? "#F8D48C" : "#ECB468");
                Dot(cx - 1, top - 9, "#FFF6C0");
                Dot(cx, top - 9, "#FFE88C");
                Dot(cx - 1, top - 8, "#FFE88C");
                Dot(cx + 3, top - 7, "#C06A1E");
                Dot(cx + 3, top - 6, "#D88028");
                Dot(cx + 3, top - 5, "#C06A1E");
                Dot(cx - 4, top - 6, "#D88028");
            }
            else if (which == 1)
            {
                // Stood up in the stone, its grip bound with a rag.
                for (int y = 0; y < 13; y++)
                {
                    Dot(cx - 1, top - 1 - y, "#E2B274");
                    Dot(cx, top - 1 - y, y % 5 == 2 ? "#8C5A2C" : "#B4803F");
                }
                for (int x = -4; x <= 3; x++)
                {
                    Dot(cx + x, top - 13, "#D09A58");
                    Dot(cx + x, top - 12, "#8C5A2C");
                }
                for (int y = 14; y < 19; y++)
                {
                    Dot(cx - 1, top - y, (y & 1) == 0 ? "#E06060" : "#F09088");
                    Dot(cx, top - y, (y & 1) == 0 ? "#A83444" : "#C84C54");
                }
            }
            else
            {
                Box(image, cx - 8, top - 14, cx + 7, top - 1, (x, y) => (x + y & 7) == 0 ? new Rgba(236, 226, 200) : new Rgba(250, 244, 222));
                void Line(int x, int y, int w, int h, string color) => Box(image, cx + x, top + y, cx + x + w - 1, top + y + h - 1, (px, py) => (PixelNoise.Hash(px, py, 937) & 7) == 0 ? new Rgba(250, 244, 222) : Rgba.Hex(color));
                Line(3, -13, 3, 2, "#F0B428");
                Line(-7, -2, 14, 1, "#6CB04C");
                Line(-5, -10, 3, 3, "#8C5A34");
                Line(-5, -7, 3, 4, "#4878C8");
                Line(-5, -3, 1, 1, "#4878C8");
                Line(-3, -3, 1, 1, "#4878C8");
                Line(1, -8, 2, 2, "#8C84B8");
                Line(1, -6, 2, 3, "#E07830");
                Line(-2, -5, 3, 1, "#3C3448");
            }
            image = Inked(image);
            if (!lit)
            {
                // Forgotten: grey and dim, a thread of violet at its edge now and then.
                for (int y = 0; y < MemoryHeight; y++)
                    for (int x = 0; x < MemoryWidth; x++)
                    {
                        if (!image.IsSet(x, y)) continue;
                        var c = image[x, y];
                        int l = (int)(c.R * 0.3f + c.G * 0.59f + c.B * 0.11f);
                        if (y < top) image[x, y] = new Rgba((byte)(20 + l * 0.42f), (byte)(16 + l * 0.38f), (byte)(34 + l * 0.5f));
                    }
                return image;
            }
            var lifted = image.Copy();
            for (int i = 0; i < 5; i++)
            {
                int x = 3 + (int)(PixelNoise.Hash(i, which, 941) % 20), y = top - 2 - (int)((PixelNoise.Hash(i, which, 947) + frame * 5) % 18);
                if (lifted.Inside(x, y) && !lifted.IsSet(x, y)) lifted[x, y] = i % 2 == 0 ? new Rgba(255, 240, 170) : new Rgba(255, 206, 96);
            }
            return lifted;
        }

        // A tall mirror of the last ring, a thing that was loved in it: the hut in the wood (0), the village (1), Kyle
        // standing with his back turned (2). Broken 1 is cracked, 2 has gone black.
        public static PixelImage Mirror(int which, int broken)
        {
            which = (which % 3 + 3) % 3;
            var image = new PixelImage(MirrorWidth, MirrorHeight);
            const float cx = MirrorWidth / 2f;
            for (int y = 0; y < MirrorHeight - 6; y++)
                for (int x = 0; x < MirrorWidth; x++)
                {
                    float u = x + 0.5f - cx, arch = y < 20 ? 18 - (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow(1 - y / 20f, 2))) * 18 : 0;
                    float half = cx - 1 - arch;
                    if (half <= 0.4f || Math.Abs(u) > half) continue;
                    if (Math.Abs(u) > half - 4 || y > MirrorHeight - 11)
                    {
                        float rim = half - Math.Abs(u);
                        image[x, y] = rim > 3 && y < MirrorHeight - 10 ? Stone[0] : u < 0 ? rim < 1 ? Stone[4] : Stone[3] : rim < 1 ? Stone[2] : Stone[1];
                        if (y % 9 == 4 && rim > 1 && rim < 3) image[x, y] = Copper[3];
                        continue;
                    }
                    image[x, y] = broken > 1 ? new Rgba(9, 5, 16).Mix(new Rgba(46, 22, 66), 0.6f * Math.Max(0, 1 - Math.Abs(u + y * 0.4f - 14) / 3)) : Seen(which, u, y);
                    // The glass takes the light across it.
                    float gleam = u * 0.9f + y * 0.55f - 9;
                    if (broken < 2 && gleam > 0 && gleam < 3) image[x, y] = image[x, y].Mix(new Rgba(255, 255, 255), 0.28f);
                }
            Box(image, 4, MirrorHeight - 7, MirrorWidth - 5, MirrorHeight - 2, (x, y) => y == MirrorHeight - 7 ? Stone[4] : x < 12 ? Stone[3] : Stone[1]);
            if (broken > 0)
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * 1.05f + 0.4f + which, x = cx + 2, y = 27;
                    for (int k = 0; k < 22; k++)
                    {
                        x += (float)Math.Cos(angle);
                        y += (float)Math.Sin(angle);
                        if (k % 6 == 5) angle += (PixelNoise.Hash(i, k, 953) % 100 - 50) / 60f;
                        int px = (int)x, py = (int)y;
                        if (Math.Abs(px + 0.5f - cx) > cx - 6 || py < 5 || py > MirrorHeight - 12 || !image.IsSet(px, py)) break;
                        image[px, py] = broken > 1 ? new Rgba(120, 84, 168) : new Rgba(240, 236, 255);
                    }
                }
            return Inked(image);
        }

        // What a mirror shows at a place of its glass: across from its middle, down from its top.
        static Rgba Seen(int which, float u, int y)
        {
            float dusk = y / 50f;
            var sky = new Rgba(120, 150, 206).Mix(new Rgba(248, 196, 140), Math.Min(1, dusk * 1.7f));
            var grass = (PixelNoise.Hash((int)(u + 40), y, 961) & 7) == 0 ? new Rgba(110, 160, 88) : new Rgba(78, 124, 74);
            var c = y > 38 ? grass : sky;
            if (which == 0)
            {
                // Trees, and the hut with its window lit.
                if (y > 20 && y < 39 && Math.Sin(u * 1.3f + 1) * 4 + 24 < y) c = new Rgba(46, 78, 66);
                if (y >= 30 && y < 42 && Math.Abs(u - 1) < 9) c = (y & 3) == 0 ? new Rgba(112, 74, 44) : new Rgba(150, 102, 60);
                if (y >= 21 && y < 31 && Math.Abs(u - 1) < 2 + (y - 21) * 1.05f) c = (y & 1) == 0 ? new Rgba(196, 152, 82) : new Rgba(166, 122, 62);
                if (y >= 33 && y < 38 && u > -5 && u < -1) c = new Rgba(255, 230, 130);
                if (y >= 34 && y < 42 && u > 3 && u < 7) c = new Rgba(74, 44, 30);
                if (y > 12 && y < 21 && Math.Abs(u - 6 - (float)Math.Sin(y * 0.7f)) < 1.2f) c = c.Mix(new Rgba(255, 255, 255), 0.55f);
            }
            else if (which == 1)
            {
                for (int i = 0; i < 3; i++)
                {
                    float at = -9 + i * 9;
                    int top = 27 - (i == 1 ? 7 : 0);
                    if (y >= top + 6 && y < 40 && Math.Abs(u - at) < 4.4f) c = new Rgba(222, 204, 172);
                    if (y >= top && y < top + 7 && Math.Abs(u - at) < 1 + (y - top) * 0.8f) c = i == 1 ? new Rgba(78, 108, 168) : new Rgba(184, 78, 60);
                    if (y >= top + 8 && y < top + 11 && Math.Abs(u - at) < 1.4f) c = new Rgba(255, 226, 120);
                }
                if (y > 40 && Math.Abs(u) < 2 + (y - 40) * 0.6f) c = new Rgba(206, 178, 128);
            }
            else
            {
                // His cloak, his head, the sword at his back; he does not turn round.
                if (y > 19 && y < 46 && Math.Abs(u) < 4.5f + (y - 19) * 0.16f) c = u < -1 ? new Rgba(92, 122, 178) : u > 3 ? new Rgba(44, 62, 104) : new Rgba(66, 92, 146);
                if (u * u + (y - 15) * (y - 15) < 17) c = y < 18 ? (u < 0 ? new Rgba(150, 104, 60) : new Rgba(112, 74, 42)) : new Rgba(238, 190, 156);
                if (Math.Abs(u * 0.7f + (y - 29) * 0.5f) < 1 && y > 17 && y < 42) c = new Rgba(214, 220, 236);
            }
            return c;
        }

        // The lantern Lou leaves in the last night: iron and yellow glass, a real flame.
        public static PixelImage Lantern(int frame)
        {
            var image = new PixelImage(LanternWidth, LanternHeight);
            const int cx = LanternWidth / 2;
            for (int a = 0; a < 24; a++)
            {
                double w = Math.PI * a / 23;
                image[cx + (int)Math.Round(4 * Math.Cos(w)), 5 - (int)Math.Round(4 * Math.Sin(w))] = new Rgba(150, 128, 96);
            }
            for (int x = -4; x <= 4; x++)
            {
                image[cx + x, 6] = x < 0 ? new Rgba(196, 164, 104) : new Rgba(116, 88, 54);
                image[cx + x, 21] = x < 0 ? new Rgba(170, 138, 84) : new Rgba(96, 70, 44);
                image[cx + x, 22] = new Rgba(74, 52, 36);
            }
            for (int x = -2; x <= 2; x++) image[cx + x, 5] = new Rgba(150, 120, 74);
            for (int y = 7; y < 21; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float d = Math.Abs(x) / 4.5f;
                    image[cx + x, y] = Math.Abs(x) == 4 ? (x < 0 ? new Rgba(150, 120, 74) : new Rgba(86, 62, 40)) : new Rgba(255, 214, 110).Mix(new Rgba(214, 128, 40), d * 0.9f);
                }
            Fire(image, cx + 0.5f, 18.5f, 2.6f, frame, 5, f => f < 0.2f ? new Rgba(255, 190, 70) : f < 0.45f ? new Rgba(255, 236, 150) : new Rgba(255, 255, 236));
            return Inked(image);
        }

        // The little black crown that hangs over a head the mirror crown has chosen, its points alight.
        public static PixelImage CrownMark(int frame)
        {
            var image = new PixelImage(CrownWidth, CrownHeight);
            const int cx = CrownWidth / 2;
            for (int x = -6; x <= 6; x++)
            {
                int point = Math.Abs(x) == 6 ? 3 : Math.Abs(x) == 3 || x == 0 ? x == 0 ? 6 : 4 : Math.Abs(x) == 5 || Math.Abs(x) == 1 ? 2 : 1;
                for (int y = 11 - point - 2; y < 12; y++)
                    image[cx + x, y] = y > 9 ? (x & 1) == 0 ? Copper[3] : Copper[2] : x < 0 ? new Rgba(70, 44, 96) : new Rgba(40, 24, 58);
                if (point > 2)
                {
                    int tip = 11 - point - 3;
                    image[cx + x, tip + 1] = FlameTone(0.9f);
                    if (image.Inside(cx + x, tip)) image[cx + x, tip] = FlameTone((x / 3 + frame & 1) == 0 ? 0.55f : 0.72f);
                    if ((x / 3 + frame & 1) == 0 && image.Inside(cx + x, tip - 1)) image[cx + x, tip - 1] = FlameTone(0.4f);
                }
            }
            return Inked(image);
        }

        // A lance of black glass out of the sky, its point down at the foot of the picture. gone 1 is only ash.
        public static PixelImage Lance(float gone)
        {
            var image = new PixelImage(LanceWidth, LanceHeight);
            const float cx = LanceWidth / 2f;
            for (int y = 1; y < LanceHeight - 1; y++)
                for (int x = 1; x < LanceWidth - 1; x++)
                {
                    float up = (LanceHeight - 2 - y) / (float)(LanceHeight - 3), u = x + 0.5f - cx;
                    float half = up < 0.3f ? 0.6f + up / 0.3f * 5 : up < 0.36f ? 5.6f - (up - 0.3f) / 0.06f * 3.6f : 1.7f;
                    // A guard of two thorns.
                    if (up > 0.36f && up < 0.42f) half = 6.4f - (up - 0.36f) / 0.06f * 4.6f;
                    if (up > 0.94f) half = 1.7f * (1 - up) / 0.06f + 0.5f;
                    if (Math.Abs(u) > half) continue;
                    if (gone > 0 && (PixelNoise.Hash(x, y, 967) % 100) / 100f < gone * 1.5f - (1 - up) * 0.5f) continue;
                    float edge = half - Math.Abs(u);
                    var c = u < 0 ? edge < 1 ? new Rgba(156, 112, 206) : new Rgba(58, 36, 82) : edge < 1 ? new Rgba(116, 28, 66) : new Rgba(28, 14, 42);
                    if (up < 0.3f && Math.Abs(u) < 0.6f) c = FlameTone(0.42f + up);
                    if (gone > 0.25f) c = c.Mix(new Rgba(74, 66, 88), gone * 0.7f);
                    image[x, y] = c;
                }
            return gone > 0.5f ? image : Inked(image);
        }

        // The shadow at his feet, three times his height, lying toward the bottom of the picture from its top: his
        // gown, his shoulders and hands that are not where his are, a crown with too many horns. It never lies still.
        public static PixelImage LongShadow(int frame)
        {
            var image = new PixelImage(LongWidth, LongHeight);
            for (int y = 0; y < LongHeight; y++)
            {
                float v = y / (float)(LongHeight - 1), beat = frame / 8f * 2 * (float)Math.PI;
                float cx = LongWidth / 2f + (float)Math.Sin(v * 7 - beat) * 5 * v + (float)Math.Sin(v * 15 + beat) * 1.6f * v;
                float half = v < 0.52f ? 9 + 5 * (float)Math.Sin(v / 0.52f * 2.4f) : v < 0.68f ? 14 + 3 * (float)Math.Sin((v - 0.52f) / 0.16f * Math.PI) - (v - 0.52f) * 34
                    : v < 0.72f ? 4.5f : v < 0.86f ? 4 + 4.5f * (float)Math.Sin((v - 0.72f) / 0.14f * Math.PI) : 0;
                for (int x = 0; x < LongWidth; x++)
                {
                    float u = x + 0.5f - cx;
                    bool inside = Math.Abs(u) < half;
                    // Crown: five horns that lean and wave.
                    if (v >= 0.8f)
                        for (int h = -2; h <= 2 && !inside; h++)
                        {
                            float rise = (v - 0.82f) / 0.17f, lean = h * (3.4f + rise * 3.2f) + (float)Math.Sin(beat * (h % 2 == 0 ? 1 : -1) + h) * 2 * rise;
                            if (rise >= 0 && rise < 1 - Math.Abs(h) * 0.12f && Math.Abs(u - lean) < 2.3f * (1 - rise)) inside = true;
                        }
                    // Hands: long, spread, reaching out from the shoulders and back.
                    if (v > 0.4f && v < 0.62f)
                        for (int side = -1; side <= 1 && !inside; side += 2)
                        {
                            float w = (v - 0.4f) / 0.22f, reach = 25 - 13 * w + 2.5f * (float)Math.Sin(beat + side), thick = 1.4f + 1.4f * w;
                            if (Math.Abs(u - side * reach) < thick || w < 0.3f && Math.Abs(Math.Abs(u - side * reach) - (0.3f - w) * 14) < 0.8f) inside = true;
                        }
                    if (!inside) continue;
                    float edge = half - Math.Abs(u), a = 0.72f - 0.22f * v;
                    if (edge < 1.5f && ((x + y + frame) & 1) == 0) a *= 0.55f;
                    image[x, y] = new Rgba(10, 4, 20, (byte)(255 * a));
                }
            }
            // Eyes in it, far down, that open once in a while.
            if (frame % 8 > 1)
            {
                float v = 0.785f, beat = frame / 8f * 2 * (float)Math.PI;
                float cx = LongWidth / 2f + (float)Math.Sin(v * 7 - beat) * 5 * v + (float)Math.Sin(v * 15 + beat) * 1.6f * v;
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 3; i++) image[(int)(cx + side * (2 + i)), (int)(v * LongHeight) - (i == 2 ? 1 : 0)] = new Rgba(232, 66, 72, 230);
            }
            return image;
        }

        // The hands that drag on a player's own shadow as it gets up: a ragged pool at its feet.
        public static PixelImage ShadePool(int frame)
        {
            const int w = 34, h = 16;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f - w / 2f) / (w / 2f), v = (y + 0.5f - h / 2f) / (h / 2f), a = (float)Math.Atan2(v, u);
                    float r = 0.74f + 0.2f * (float)Math.Sin(a * 5 + frame * 0.8f) * (float)Math.Sin(a * 3 - frame * 1.6f + 1);
                    float d = (float)Math.Sqrt(u * u + v * v);
                    if (d < r) image[x, y] = d > r - 0.16f ? new Rgba(96, 30, 92, 190) : new Rgba(8, 4, 16, 215);
                }
            return image;
        }

        // What makes a shadow one that walks: smoke standing round it with a violet rim, its feet in the pool. The body
        // itself is its owner's own picture in black (WorldView.DrawDreamProp), this is behind it.
        public static PixelImage ShadeSmoke(int frame)
        {
            const int w = 26, h = 38;
            var image = new PixelImage(w, h);
            float beat = frame / 8f * 2 * (float)Math.PI;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y / (float)(h - 1), sway = (float)Math.Sin(v * 6 + beat) * 3 * (1 - v) * (1 - v);
                    float half = v < 0.3f ? 1 + 24 * v * (0.8f + 0.2f * (float)Math.Sin(beat * 2 + x)) : v < 0.86f ? 8.2f + 1.6f * (float)Math.Sin((v - 0.3f) * 9 + beat) : 9.5f - (v - 0.86f) * 34;
                    float edge = half - Math.Abs(x + 0.5f - w / 2f - sway);
                    if (edge <= 0) continue;
                    image[x, y] = edge < 1.2f ? new Rgba(186, 120, 255, 255) : edge < 2.4f ? new Rgba(104, 48, 176, 235) : new Rgba(26, 10, 44, 215);
                }
            return image;
        }

        // The pale eyes of it.
        public static PixelImage ShadeEyes()
        {
            var image = new PixelImage(7, 2);
            foreach (int x in new[] { 0, 1, 5, 6 }) image[x, x == 0 || x == 6 ? 0 : 1] = image[x, 0] = new Rgba(240, 226, 255);
            return image;
        }

        // A boot's print pointing up, burnt into the floor; lit while he calls on the way it is part of.
        public static PixelImage Footprint(bool lit)
        {
            string[] rows = { ".###.", "#####", "#####", "#####", ".###.", ".....", ".###.", ".###.", ".##.." };
            var image = new PixelImage(7, 11);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 5; x++)
                    if (rows[y][x] == '#') image[x + 1, y + 1] = lit ? new Rgba(232, 200, 255) : new Rgba(8, 3, 14, 235);
            return image.Outlined(lit ? new Rgba(158, 74, 255) : new Rgba(150, 92, 224, 230));
        }

        public const int CurlFrames = 7;

        // A flame of the spiral, size pixels across: one dark comma winding in from the right of the picture, its angles
        // falling (up is up), tongues of fire along its back. It winds in (frames 0 to 2), turns and comes apart (4 to 6).
        public static PixelImage Curl(int size, int frame)
        {
            var image = new PixelImage(size, size);
            float R = size / 2f, k = size / 100f, wound = Math.Min(1, (frame + 1) / 3f), gone = Math.Max(0, (frame - 3) / 4f);
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    float x = px + 0.5f - R, y = R - py - 0.5f, r = (float)Math.Sqrt(x * x + y * y);
                    double angle = Math.Atan2(y, x) * 180 / Math.PI + 14 * frame;
                    float deep = -1;
                    for (int turn = -1; turn <= 2; turn++)
                    {
                        float p = (float)((60 - angle + 360 * turn) / 430);
                        if (p < 0 || p > wound) continue;
                        // Fat behind its head, a point at both ends; the back of it is licked up into tongues.
                        float fat = R * 0.2f * (float)Math.Pow(1 - p, 0.8) * Math.Min(1, p / 0.07f) * Math.Min(1, (wound - p) / 0.1f + (wound >= 1 ? 1 : 0.15f));
                        float off = r - R * (0.74f - 0.62f * p), lick = p * 26 % 1;
                        deep = Math.Max(deep, off > 0 ? fat * (0.55f + 0.95f * (1 - lick)) - off : fat * 0.8f + off);
                    }
                    if (deep <= 0 || gone > 0 && Cloud(px, py + 3 * frame, 5, 613) * 0.9f + 0.05f < gone) continue;
                    image[px, py] = deep < 1.3f ? new Rgba(214, 160, 255) : deep < 2.8f ? new Rgba(126, 58, 208) : deep < 4.6f * Math.Max(1, k) ? new Rgba(50, 20, 88) : new Rgba(12, 5, 24);
                }
            return image;
        }

        public const int HandFrames = 9, HandSlams = 3;

        // The hand of his shadow, reaching up the picture out of a print, size pixels across: it opens (frames 0 to 2, while
        // the mark burns), slams down spread (3), shuts (4 to 6) and comes apart (7, 8).
        public static PixelImage ShadowHand(int size, int frame)
        {
            var image = new PixelImage(size, size);
            float k = size / 100f, shut = frame <= HandSlams ? 0 : Math.Min(1, (frame - HandSlams) / 3f), open = frame == 0 ? 0.45f : frame == 1 ? 0.7f : frame == 2 ? 0.86f : 1;
            float Deep(float x, float y, (float X0, float Y0, float X1, float Y1, float R0, float R1) bone)
            {
                float dx = bone.X1 - bone.X0, dy = bone.Y1 - bone.Y0, u = Math.Max(0, Math.Min(1, ((x - bone.X0) * dx + (y - bone.Y0) * dy) / Math.Max(0.01f, dx * dx + dy * dy)));
                float ex = x - bone.X0 - dx * u, ey = y - bone.Y0 - dy * u;
                return bone.R0 + (bone.R1 - bone.R0) * u - (float)Math.Sqrt(ex * ex + ey * ey);
            }
            // The wrist and the palm out to each knuckle; then four fingers and the thumb, three bones each, seen from
            // above: as it shuts the farther two turn over and come back toward the palm.
            var knuckles = new[] { (X: 35f, Y: 51f, Way: -24f, Long: 14f), (X: 45f, Y: 46f, Way: -7f, Long: 16f), (X: 56f, Y: 46f, Way: 9f, Long: 15f), (X: 66f, Y: 52f, Way: 26f, Long: 12f), (X: 36f, Y: 71f, Way: -64f, Long: 11f) };
            var palm = new List<(float, float, float, float, float, float)> { (50, 99, 50, 74, 7 + 2 * open, 9) };
            var fingers = new List<(float, float, float, float, float, float)[]>();
            for (int f = 0; f < knuckles.Length; f++)
            {
                var (x, y, way, length) = knuckles[f];
                palm.Add((50, 74, x, y, 9, 6.5f));
                double a = way * (0.75f + 0.45f * open - 0.3f * shut) * Math.PI / 180;
                var finger = new (float, float, float, float, float, float)[3];
                for (int b = 0; b < 3; b++)
                {
                    float reach = length * open * (float)Math.Cos((b == 0 ? 35 : b == 1 ? 115 : 165) * shut * Math.PI / 180) * (b == 2 ? 1.05f : 1);
                    float nx = x + (float)Math.Sin(a) * reach, ny = y - (float)Math.Cos(a) * reach;
                    finger[b] = (x, y, nx, ny, 5.6f - 0.7f * b, b == 2 ? 0.4f : 4.9f - 0.7f * b);
                    (x, y) = (nx, ny);
                }
                fingers.Add(finger);
            }
            float gone = frame <= 6 ? 0 : (frame - 6) / 3f;
            Rgba Dark(float deep) => deep < 1.3f ? new Rgba(206, 146, 255) : deep < 2.5f ? new Rgba(112, 50, 190) : deep < 4 ? new Rgba(44, 18, 76) : new Rgba(12, 5, 24);
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    float x = (px + 0.5f) / k, y = (py + 0.5f) / k, deep = -1;
                    foreach (var bone in palm) deep = Math.Max(deep, Deep(x, y, bone));
                    // The wrist is smoke where it comes out of the floor; at the end all of it is.
                    float thin = Math.Max(gone, (y - 80) / 20);
                    if (thin > 0 && Cloud(px, py + frame * 3, 5, 977) * 0.9f + 0.05f < thin) continue;
                    if (deep > 0) image[px, py] = Dark(deep * k);
                    foreach (var finger in fingers)
                    {
                        float over = -1;
                        foreach (var bone in finger) over = Math.Max(over, Deep(x, y, bone));
                        // An open finger grows out of the palm; one folded over it has an edge of its own.
                        if (over > 0 && (deep <= 0 || shut > 0.5f || over > deep)) image[px, py] = shut <= 0.5f ? Dark(Math.Max(over, deep) * k) : Dark(over * k);
                    }
                }
            return image;
        }

        // Black fire burning on a pool of the floor, some pixels across.
        public static PixelImage FirePool(int size, int frame, int seed)
        {
            var image = new PixelImage(size, size + 12);
            float r = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - r) / r, v = (y + 0.5f - r) / r, a = (float)Math.Atan2(v, u), d = (float)Math.Sqrt(u * u + v * v);
                    float edge = 0.88f + 0.07f * (float)Math.Sin(a * 6 + seed) + 0.05f * (float)Math.Sin(a * 11 + frame * 1.57f);
                    if (d > edge) continue;
                    float n = Cloud(x + seed * 7, y - frame * 2, 6, 971);
                    var c = d > edge - 0.09f ? FlameTone(0.42f + 0.2f * n) : d > edge - 0.2f ? FlameTone(0.24f + 0.12f * n) : FlameTone(n > 0.66f ? 0.2f : 0.05f);
                    image[x, y + 12] = c.WithAlpha((byte)(d > edge - 0.2f ? 225 : 170));
                }
            int flames = Math.Max(3, size / 9);
            for (int i = 0; i < flames; i++)
            {
                float a = (i + (PixelNoise.Hash(i, seed, 977) % 100) / 160f) * 2 * (float)Math.PI / flames, k = i % 3 == 0 ? 0.35f : 0.72f;
                Fire(image, r + (float)Math.Cos(a) * r * k, 12 + r + (float)Math.Sin(a) * r * k * 0.95f, 2.2f + (PixelNoise.Hash(i, seed, 983) & 3) * 0.45f, frame, i * 3 + seed, FlameTone);
            }
            return image;
        }

        // The sky of a dream with no stars in it, under the hall where its floor has gone; what a child drew with
        // crayons hangs in it, faint, and the broken floor has a lit rim. open says which tiles are gone.
        public static PixelImage Sky(bool[,] open)
        {
            int wide = open.GetLength(0), high = open.GetLength(1), size = TileArt.Size;
            var image = new PixelImage(wide * size, high * size);
            for (int ty = 0; ty < high; ty++)
                for (int tx = 0; tx < wide; tx++)
                {
                    if (!open[tx, ty]) continue;
                    bool north = ty + 1 < high && !open[tx, ty + 1];
                    bool west = tx > 0 && !open[tx - 1, ty], east = tx + 1 < wide && !open[tx + 1, ty], south = ty > 0 && !open[tx, ty - 1];
                    for (int j = 0; j < size; j++)
                        for (int i = 0; i < size; i++)
                        {
                            int x = tx * size + i, y = (high - 1 - ty) * size + j;
                            float n = Cloud(x, y, 38, 991) * 0.65f + Cloud(x, y, 13, 997) * 0.35f;
                            int band = (int)(n * 6 + ((x + y & 1) == 0 ? 0.25f : 0));
                            var c = band < 2 ? new Rgba(9, 6, 18) : band == 2 ? new Rgba(15, 9, 29) : band == 3 ? new Rgba(24, 13, 42) : band == 4 ? new Rgba(35, 18, 56) : new Rgba(48, 24, 70);
                            // The cut side of the floor above it, falling away in broken bits.
                            if (north && j < 9 - (int)(PixelNoise.Hash(x / 3, ty, 1009) % 5)) c = j == 0 ? new Rgba(86, 74, 112) : j < 4 ? new Rgba(48, 38, 66) : new Rgba(28, 20, 42);
                            if (west && i == 0 || east && i == size - 1 || south && j == size - 1) c = new Rgba(74, 58, 104);
                            image[x, y] = c;
                        }
                }
            // The drawings: a house, a sun, a flower, two people, a crown; kept to the open tiles.
            void Crayon(string[] rows, int left, int top, Rgba color, int k)
            {
                for (int y = 0; y < rows.Length * k; y++)
                    for (int x = 0; x < rows[0].Length * k; x++)
                    {
                        if (rows[y / k][x / k] != '#' || !image.IsSet(left + x, top + y) || (PixelNoise.Hash(x + left, y + top, 1013) & 3) == 0) continue;
                        var under = image[left + x, top + y];
                        if (under.R < 60) image[left + x, top + y] = under.Mix(color, 0.62f);
                    }
            }
            string[] house = { "....#....", "...#.#...", "..#...#..", ".#.....#.", "#########", ".#.....#.", ".#.##..#.", ".#.##..#.", ".#######." };
            string[] sun = { "#...#...#", ".#.....#.", "...###...", "..#...#..", "#.#...#.#", "..#...#..", "...###...", ".#.....#.", "#...#...#" };
            string[] pair = { ".##....#..", ".##...###.", "..#....#..", ".####.##..", "#.#..#.#..", "..#....#..", ".#.#..#.#.", ".#.#..#.#." };
            string[] flower = { "..#..", ".#.#.", "#.#.#", ".#.#.", "..#..", "..#..", ".##..", "..##.", "..#.." };
            string[] crown = { "#...#...#", "##.###.##", "#.#...#.#", "#.......#", "#########" };
            int half = wide * size / 2;
            Crayon(house, half - 204, 40, new Rgba(240, 150, 90), 7);
            Crayon(sun, half + 124, 30, new Rgba(250, 214, 96), 7);
            Crayon(pair, half - 210, 186, new Rgba(130, 176, 240), 8);
            Crayon(flower, half + 140, 180, new Rgba(236, 130, 170), 9);
            Crayon(crown, half - 206, 344, new Rgba(214, 90, 90), 7);
            Crayon(house, half + 126, 336, new Rgba(140, 210, 150), 7);
            return image;
        }
    }
}

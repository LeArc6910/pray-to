using System;

namespace Game.Client
{
    // The room the void lord breaks (사건 붕괴, Docs/BossUltimate.md 5): a floor of square slabs over nothing, each a few
    // pixels out of its place so that what is cut into them no longer meets, square stars in what is open between them, and
    // door frames standing about with nothing behind them. The same slabs again as they were once, every line whole, for the
    // instant it all falls back together. Nothing here is round: a frame cut it all.
    static class VoidCollapseArt
    {
        public static readonly Rgba Night = new Rgba(11, 8, 20);
        static readonly Rgba Deep = new Rgba(6, 4, 12), Under = new Rgba(20, 15, 34), Rim = new Rgba(78, 64, 118), Ink = new Rgba(12, 8, 24);
        static readonly Rgba Low = new Rgba(44, 39, 62), High = new Rgba(63, 57, 86), Lit = new Rgba(104, 96, 138), Carved = new Rgba(92, 82, 128);
        static readonly Rgba Violet = new Rgba(168, 116, 255), VioletDeep = new Rgba(92, 52, 168), Ice = new Rgba(196, 226, 255), IceDeep = new Rgba(108, 158, 224);

        // ---- the floor: slabs of three tiles, some cut in four or in two ----

        const int Cell = 48;

        public static PixelImage Floor(int cx, int cy, bool whole)
        {
            const int Size = UltimateArt.ChunkSize, Half = UltimateArt.Whole / 2;
            var image = new PixelImage(Size, Size);
            int left = cx * Size - Half, top = cy * Size - Half;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) image[x, y] = Void(left + x, top + y);
            // The undersides first, so that a slab hides what hangs under the one over it.
            for (int pass = 0; pass < 2; pass++)
                for (int gy = FloorDiv(top - 12); gy <= FloorDiv(top + Size + 12); gy++)
                    for (int gx = FloorDiv(left - 12); gx <= FloorDiv(left + Size + 12); gx++)
                    {
                        float cut = PixelNoise.Value(gx, gy, 311);
                        int across = cut < 0.26f || cut > 0.82f ? 2 : 1, down = cut < 0.26f || cut > 0.64f && cut <= 0.82f ? 2 : 1;
                        for (int v = 0; v < down; v++)
                            for (int u = 0; u < across; u++)
                                Slab(image, left, top, gx * Cell + u * Cell / across, gy * Cell + v * Cell / down, Cell / across, Cell / down, whole, pass == 0);
                    }
            return image;
        }

        static int FloorDiv(int at) => (int)MathF.Floor(at / (float)Cell);

        // What is under it all: next to black, with stars cut square.
        static Rgba Void(int x, int y)
        {
            int sx = (int)MathF.Floor(x / 2f), sy = (int)MathF.Floor(y / 2f);
            float star = PixelNoise.Value(sx, sy, 312);
            if (star > 0.988f) return star > 0.996f ? IceDeep : VioletDeep;
            return Deep.Mix(Night, UltimateArt.Smooth(x / 40f, y / 40f, 313));
        }

        static void Slab(PixelImage image, int left, int top, int x0, int y0, int w, int h, bool whole, bool under)
        {
            int sx = x0, sy = y0;
            float far = MathF.Max(MathF.Abs(x0 + w / 2f), MathF.Abs(y0 + h / 2f)) / (UltimateArt.Whole / 2f);
            // Past the arena more and more of them are gone altogether.
            if (far > 0.86f && PixelNoise.Value(x0, y0, 314) < (far - 0.8f) * (whole ? 1.5f : 3)) return;
            if (!whole)
            {
                float loose = 3.2f + 5 * far;
                sx += (int)MathF.Round((PixelNoise.Value(x0, y0, 315) - 0.5f) * 2 * loose);
                sy += (int)MathF.Round((PixelNoise.Value(x0, y0, 316) - 0.5f) * 2 * loose);
            }
            var body = Low.Mix(High, PixelNoise.Value(x0, y0, 317) * 0.8f);
            int gap = 1;
            for (int y = 0; y < h + 6; y++)
                for (int x = 0; x < w; x++)
                {
                    int px = sx + x - left, py = sy + y - top;
                    if (!image.Inside(px, py) || x < gap || x >= w - gap || y < gap) continue;
                    if (under)
                    {
                        // Its thickness, going into the dark.
                        if (y >= h - gap) image[px, py] = Under.Mix(Deep, (y - h) / 6f);
                        continue;
                    }
                    if (y >= h - gap) continue;
                    var c = body;
                    float grain = PixelNoise.Value(x0 + x, y0 + y, 318);
                    if (grain > 0.93f) c = c.Scale(0.9f);
                    // What was cut into the floor as one: squares one within the other, and four ways out of the middle.
                    int wx = x0 + x, wy = y0 + y, d = Math.Max(Math.Abs(wx), Math.Abs(wy)), n = Math.Min(Math.Abs(wx), Math.Abs(wy));
                    bool line = d is >= 30 and < 33 || d is >= 38 and < 40 || d is >= 88 and < 92 || d is >= 97 and < 99 || d is >= 144 and < 148 || n < 2 && d is >= 40 and < 88 || n is >= 30 and < 32 && d is >= 98 and < 144;
                    if (line) c = whole ? Ice.Mix(Violet, 0.35f) : Carved;
                    else if (whole && d < 148) c = c.Mix(VioletDeep, 0.18f);
                    // The one crack that runs through two of them, over nothing and healed alike: what tells they are the same.
                    bool marked = x0 == 48 && y0 == -96 || x0 == -96 && y0 == 48;
                    if (marked && Math.Abs(x - (w / 2 + (y / 5 % 2 == 0 ? y % 5 : 5 - y % 5) - 2 + (y - h / 2) / 4)) < 1) c = whole ? VioletDeep.Mix(Violet, 0.5f) : Ink;
                    // Lit from over it, and dark under: which side is up is to be seen even as it falls.
                    if (y is > 1 and < 5 && !whole) c = c.Mix(Lit, 0.12f);
                    if (x == gap || y == gap) c = whole ? Violet.Mix(Ice, 0.4f) : Rim;
                    else if (x == w - gap - 1 || y == h - gap - 1) c = whole ? VioletDeep : body.Scale(0.62f);
                    image[px, py] = c;
                }
        }

        // ---- a slab struck out of its place (its middle is that of the picture), and the hole it leaves ----

        public const int SlabSize = 40;
        public static PixelImage Loose(int kind)
        {
            var image = new PixelImage(SlabSize, SlabSize + 8);
            for (int y = 0; y < SlabSize + 8; y++)
                for (int x = 0; x < SlabSize; x++)
                {
                    if (y >= SlabSize)
                    {
                        image[x, y] = Under.Mix(VioletDeep, 0.3f);
                        continue;
                    }
                    int edge = Math.Min(Math.Min(x, SlabSize - 1 - x), Math.Min(y, SlabSize - 1 - y));
                    var c = High.Mix(Violet, 0.16f + 0.1f * PixelNoise.Value(x / 5, y / 5, 320 + kind));
                    if (edge < 2) c = y < 2 ? Rim.Mix(Violet, 0.35f) : x < 2 ? Rim : Under.Mix(Rim, 0.4f);
                    else if (kind == 1 && Math.Abs(x - y) < 2 || kind == 2 && (x is 13 or 14 || y is 24 or 25)) c = Ink;
                    else if (edge is 7 or 8) c = Carved.Mix(Violet, 0.4f);
                    image[x, y] = c;
                }
            return image;
        }

        public const int HoleSize = 48;
        public static PixelImage Hole(int kind)
        {
            var image = new PixelImage(HoleSize, HoleSize);
            for (int y = 0; y < HoleSize; y++)
                for (int x = 0; x < HoleSize; x++)
                {
                    float star = PixelNoise.Value(x / 2, y / 2, 330 + kind);
                    image[x, y] = star > 0.985f ? star > 0.993f ? Ice : Violet : Deep;
                }
            return image;
        }

        // ---- the frames of doors, and nothing in them ----

        public const int FrameWidth = 44, FrameHeight = 76;
        public static PixelImage Frame(int kind)
        {
            var image = new PixelImage(FrameWidth, FrameHeight);
            const int Post = 8;
            for (int y = 0; y < FrameHeight; y++)
                for (int x = 0; x < FrameWidth; x++)
                {
                    bool lintel = y < 11, sill = y >= FrameHeight - 7, post = x is >= 3 and < 3 + Post || x is >= FrameWidth - 3 - Post and < FrameWidth - 3;
                    if (!lintel && !sill && !post) continue;
                    // One with a post broken through, one with a corner of the lintel gone.
                    if (kind == 1 && x > FrameWidth / 2 && y > 40 + (x % 5) && y < 53 - (x % 3) * 2) continue;
                    if (kind == 2 && lintel && x < 13 - y) continue;
                    int inner = lintel ? y : sill ? y - (FrameHeight - 7) : x < FrameWidth / 2 ? x - 3 : x - (FrameWidth - 3 - Post);
                    var c = High.Mix(Low, inner / 9f);
                    if (inner == 0) c = Lit;
                    if (lintel && y >= 9 || !lintel && !sill && inner == Post - 1) c = Under;
                    // Its inner edge is still lit by what it opened on.
                    if (!lintel && !sill && (x == 2 + Post || x == FrameWidth - 3 - Post)) c = kind == 0 ? VioletDeep : IceDeep.Scale(0.7f);
                    if (lintel && y is 4 or 5 && x % 9 is > 2 and < 6) c = kind == 0 ? VioletDeep : IceDeep.Scale(0.7f);
                    image[x, y] = c;
                }
            return image.Outlined(Ink);
        }

        // ---- its name: letters cut into squares, none in its place, and all at once in it ----

        public static PixelImage Name(NameWords words, int frame)
        {
            int w = words.Width, h = words.Height;
            var image = new PixelImage(w, h);
            const int Piece = 12;
            float loose = frame == 0 ? 11 : frame == 1 ? 6 : 0;
            void Layer(int kind)
            {
                for (int gy = 0; gy * Piece < h; gy++)
                    for (int gx = 0; gx * Piece < w; gx++)
                    {
                        int ox = (int)MathF.Round((PixelNoise.Value(gx, gy, 341) - 0.5f) * 2 * loose), oy = (int)MathF.Round((PixelNoise.Value(gx, gy, 342) - 0.5f) * 2 * loose);
                        for (int y = gy * Piece; y < Math.Min(h, gy * Piece + Piece); y++)
                            for (int x = gx * Piece; x < Math.Min(w, gx * Piece + Piece); x++)
                            {
                                if (!image.Inside(x + ox, y + oy)) continue;
                                float off = words.Out(x, y);
                                if (kind == 0 && off <= 3.2f) image[x + ox, y + oy] = Ink;
                                else if (kind == 0 && frame == 3 && (off <= 4.4f || words.Out(x, y - 3) <= 3.2f)) image[x + ox, y + oy] = VioletDeep;
                                if (kind == 0 || !words[x, y]) continue;
                                var c = Ice.Mix(Rgba.White, 0.5f).Mix(Violet, MathF.Max(0, words.Down(y) - 0.3f) * 0.9f);
                                if (frame == 2) c = Rgba.White;
                                else if (!words[x, y - 1] || !words[x - 1, y]) c = Rgba.White;
                                else if (words.In(x, y) <= 1.5f && !words[x, y + 1]) c = Violet;
                                image[x + ox, y + oy] = frame < 2 ? c.Scale(frame == 0 ? 0.72f : 0.86f) : c;
                            }
                    }
            }
            Layer(0);
            Layer(1);
            // As they meet: the lines of the squares run out past the letters, over the band only.
            if (frame is 2 or 3)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (words.Out(x, y) > 5 && (x % (Piece * 2) == 0 || y % (Piece * 2) == 0)) image[x, y] = frame == 2 ? Violet : VioletDeep.Scale(0.55f);
            return image;
        }
    }
}

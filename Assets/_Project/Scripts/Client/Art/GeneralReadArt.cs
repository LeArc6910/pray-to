using System;

namespace Game.Client
{
    // The small signs of the mad general's orders (WorldView.General.Reads.cs): the horned sigil of his banner, the same
    // sigil in black torn down its middle, and the shadow of two spears crossed.
    static class GeneralReadArt
    {
        static readonly Rgba Red = new Rgba(196, 40, 46), RedDark = new Rgba(112, 18, 28), Hem = new Rgba(226, 170, 78), Ink = new Rgba(24, 14, 22), Fray = new Rgba(150, 214, 190);

        // Two horns, a brow and a jaw.
        static readonly string[] Sigil =
        {
            "#.....#",
            "##...##",
            ".#####.",
            ".#.#.#.",
            ".#####.",
            "..#.#..",
        };

        public const int EmblemWidth = 15, EmblemHeight = 19;

        // The cloth with its hem on top and three torn ends.
        static bool Cloth(int x, int y) => x >= 1 && x <= 13 && y >= 1 && y < 18 - (x % 5 == 3 ? 0 : x % 5 == 2 || x % 5 == 4 ? 2 : 5);

        static bool Marked(int x, int y) => y >= 5 && y < 11 && x >= 4 && x < 11 && Sigil[y - 5][x - 4] == '#';

        public static PixelImage Emblem()
        {
            var image = new PixelImage(EmblemWidth, EmblemHeight);
            for (int y = 0; y < EmblemHeight; y++)
                for (int x = 0; x < EmblemWidth; x++)
                    if (Cloth(x, y)) image[x, y] = Marked(x, y) ? Ink : y < 3 ? Hem : !Cloth(x, y + 1) || x == 1 || x == 13 ? RedDark : Red;
            return image;
        }

        // Half of it in black, its torn edge pale: 0 the left one, 1 the right.
        public static PixelImage Torn(int half)
        {
            var image = new PixelImage(EmblemWidth, EmblemHeight);
            for (int y = 0; y < EmblemHeight; y++)
            {
                int tear = 7 + (y % 4 < 2 ? 1 : -1) * (1 + y / 7);
                for (int x = 0; x < EmblemWidth; x++)
                {
                    if (!Cloth(x, y) || (x < tear) != (half == 0)) continue;
                    bool edge = half == 0 ? x == tear - 1 : x == tear;
                    image[x, y] = edge ? Fray : Marked(x, y) ? RedDark : Ink;
                }
            }
            return image;
        }

        public const int CrossedSize = 45;

        // Two spears lying over one another, points up: a shadow with a thin pale edge on the side of the light.
        public static PixelImage Crossed()
        {
            var image = new PixelImage(CrossedSize, CrossedSize);
            void Dab(int x, int y, Rgba c)
            {
                if (image.Inside(x, y)) image[x, y] = c;
            }
            for (int way = -1; way <= 1; way += 2)
            {
                int At(int d) => way > 0 ? d : CrossedSize - 1 - d;
                for (int d = 3; d < CrossedSize - 3; d++)
                {
                    int y = CrossedSize - 1 - d;
                    Dab(At(d), y, Ink);
                    Dab(At(d) + 1, y, Ink);
                    Dab(At(d), y - 1, Fray);
                }
                // The leaf of the head.
                for (int k = 0; k < 9; k++)
                {
                    int d = CrossedSize - 12 + k, wide = k < 4 ? k / 2 + 1 : (9 - k) / 2;
                    for (int s = -wide; s <= wide; s++) Dab(At(d + s), CrossedSize - 1 - d + s, s == 0 ? Fray : Ink);
                }
            }
            return image;
        }
    }
}

using System;

namespace Game.Client
{
    // The small marks laid by the shrine samurai's warnings (WorldView.ShrineSamurai.Signs.cs), each with a dark edge so that it is
    // read over blossom and light alike.
    internal static class SamuraiSignArt
    {
        static readonly Rgba Dark = new Rgba(22, 14, 26, 225), Steel = new Rgba(226, 240, 250), Rose = new Rgba(255, 150, 190), Moonlit = new Rgba(176, 220, 255);

        static PixelImage Edged(PixelImage image)
        {
            var edged = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    if (image.IsSet(x, y)) edged[x, y] = image[x, y];
                    else if (Set(x - 1, y) || Set(x + 1, y) || Set(x, y - 1) || Set(x, y + 1)) edged[x, y] = Dark;
                }
            return edged;
            bool Set(int x, int y) => x >= 0 && y >= 0 && x < image.Width && y < image.Height && image.IsSet(x, y);
        }

        // Where two blades are to meet: four nicks round an empty middle, each running thin outward.
        public static PixelImage Nicks()
        {
            const int size = 19, c = size / 2;
            var image = new PixelImage(size, size);
            for (int i = 3; i < 9; i++)
                foreach (int sx in new[] { -1, 1 })
                    foreach (int sy in new[] { -1, 1 })
                    {
                        if (i > 7) continue;
                        image[c + sx * i, c + sy * i] = i < 6 ? Rgba.White : Rose;
                        if (i < 6) image[c + sx * (i + 1), c + sy * i] = i < 5 ? Steel : Rose;
                    }
            return Edged(image);
        }

        // A thin waning moon, open to the left.
        public static PixelImage Moon()
        {
            const int size = 17;
            var image = new PixelImage(size, size);
            for (int y = 1; y < size - 1; y++)
                for (int x = 1; x < size - 1; x++)
                {
                    float dx = x - 8, dy = y - 8, ex = dx + 3.2f, ey = dy + 1.4f;
                    if (dx * dx + dy * dy > 49 || ex * ex + ey * ey < 46) continue;
                    image[x, y] = dx * dx + dy * dy > 34 ? Rgba.White : Moonlit;
                }
            return Edged(image);
        }

        // A blade's light running on (to the right), its tail thinning behind it.
        public static PixelImage Runner()
        {
            var image = new PixelImage(15, 5);
            for (int x = 1; x < 14; x++)
            {
                image[x, 2] = x > 6 ? Rgba.White : Rose;
                if (x > 9 && x < 13) image[x, 1] = image[x, 3] = x > 10 ? Steel : Rose;
            }
            return Edged(image);
        }

        // A sword's point (to the right).
        public static PixelImage Tip()
        {
            var image = new PixelImage(11, 7);
            for (int x = 1; x < 10; x++)
                for (int y = 1; y < 6; y++)
                    if (Math.Abs(y - 3) <= (9 - x) * 0.4f) image[x, y] = y < 3 ? Rgba.White : y == 3 ? Steel : new Rgba(168, 190, 208);
            return Edged(image);
        }

        // The two notches at the feet a flash step comes to.
        public static PixelImage Notches()
        {
            var image = new PixelImage(35, 7);
            for (int x = 1; x < 34; x++)
                for (int y = 1; y < 6; y++)
                    if (Math.Abs(x - 17) > 7 && Math.Abs(y - 3) <= (Math.Abs(x - 17) - 6) * 0.3f) image[x, y] = Math.Abs(x - 17) > 14 ? Rose : Rgba.White;
            return Edged(image);
        }

        // Where two marks' sides meet.
        public static PixelImage Corner()
        {
            var image = new PixelImage(7, 7);
            for (int y = 1; y < 6; y++)
                for (int x = 1; x < 6; x++)
                    if (Math.Abs(x - 3) + Math.Abs(y - 3) < 3) image[x, y] = Math.Abs(x - 3) + Math.Abs(y - 3) == 2 ? Moonlit : Rgba.White;
            return Edged(image);
        }

        // One petal of the three by her scabbard: narrow at its foot, broad above, notched at the tip.
        public static PixelImage Petal()
        {
            string[] rows = { "..o.o..", ".oo.oo.", "ooo.ooo", "oopppoo", "oopppoo", ".opppo.", ".oopoo.", "..opo..", "...w..." };
            var image = new PixelImage(9, 11);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 7; x++)
                    if (rows[y][x] != '.') image[x + 1, y + 1] = rows[y][x] == 'o' ? new Rgba(255, 122, 172) : rows[y][x] == 'p' ? new Rgba(255, 186, 212) : Rgba.White;
            return Edged(image);
        }

        // A quarter of the flower cut by the second blade (0 to 3, from the upper right, counter-clockwise).
        public static PixelImage Quarter(int quarter)
        {
            var whole = EffectArt.SakuraSign(0);
            var image = new PixelImage(whole.Width, whole.Height);
            int cx = whole.Width / 2, cy = whole.Height / 2;
            for (int y = 0; y < whole.Height; y++)
                for (int x = 0; x < whole.Width; x++)
                {
                    if (!whole.IsSet(x, y) || x == cx || y == cy) continue;
                    int of = y < cy ? x > cx ? 0 : 1 : x < cx ? 2 : 3;
                    if (of == quarter) image[x, y] = Math.Abs(x - cx) == 1 || Math.Abs(y - cy) == 1 ? Rgba.White : whole[x, y];
                }
            return image;
        }

        // The counter's flower shut again, its heart out.
        public static PixelImage Shut()
        {
            var image = new PixelImage(9, 11);
            for (int y = 1; y < 10; y++)
                for (int x = 1; x < 8; x++)
                {
                    float wide = y < 4 ? 0.6f + (y - 1) * 0.9f : 3 - (y - 4) * 0.35f;
                    if (Math.Abs(x - 4) <= wide) image[x, y] = x == 4 && y > 2 ? new Rgba(150, 66, 104) : Math.Abs(x - 4) > wide - 1 ? new Rgba(226, 150, 182) : new Rgba(196, 108, 146);
                }
            return Edged(image);
        }
    }
}

using System;

namespace Game.Client
{
    // The druid's pieces (FxShape.Sprig, Docs/ClassW2/druid.md "그림"): what grows and what claws. Each kind is eight
    // frames apart; the frame within a kind is its variant.
    static partial class SkillFxArt
    {
        // A leaf blade pointing +x (variant 1 turned over, its pale side down).
        public const int SprigLeaf = 0;
        // A thorned vine waving along +x (variants are different waves).
        public const int SprigVine = 8;
        // A root, thick at its foot and tapering to +x, brown with a bud or two.
        public const int SprigRoot = 16;
        // A paw print, toes up: variant 1 a bear's, with claws.
        public const int SprigPaw = 24;
        // A claw's cut bowed along +x: variant 1 a heavier one.
        public const int SprigSlash = 32;

        static readonly Rgba BarkDark = Rgba.Hex("#4E321C"), BarkMid = Rgba.Hex("#8E6238"), BarkLight = Rgba.Hex("#C0905A");

        static PixelImage Sprig(Rgba[] r, int size, int frame)
        {
            int kind = frame / 8, variant = frame % 8;
            switch (kind)
            {
                case 0: return LeafBlade(r, Math.Max(3, size), variant);
                case 1: return Vine(r, Math.Max(4, size), variant);
                case 2: return Root(r, Math.Max(4, size), variant);
                case 3: return Paw(r, Math.Max(6, size), variant);
                default: return Slash(r, Math.Max(6, size), variant);
            }
        }

        static PixelImage LeafBlade(Rgba[] r, int length, int variant)
        {
            int half = Math.Max(1, length / 4);
            var image = new PixelImage(length, 2 * half + 1);
            for (int x = 0; x < length; x++)
            {
                // Widest two fifths along, a point at the tip.
                float u = (x + 0.5f) / length;
                float reach = u < 0.4f ? half * (0.35f + 0.65f * u / 0.4f) : half * (1 - (u - 0.4f) / 0.6f);
                int rows = (int)Math.Round(reach);
                for (int dy = -rows; dy <= rows; dy++)
                {
                    bool up = (dy < 0) == (variant % 2 == 0);
                    image[x, half + dy] = x == 0 ? r[0] : x == length - 1 ? r[3] : dy == 0 ? (length >= 7 ? r[0] : r[1]) : up ? r[2] : r[1];
                }
            }
            return image;
        }

        static PixelImage Vine(Rgba[] r, int length, int variant)
        {
            const int Middle = 5;
            var image = new PixelImage(length, 2 * Middle + 1);
            for (int x = 0; x < length; x++)
            {
                int y = Middle + (int)Math.Round(2 * Math.Sin(x * 0.55f + variant * 1.7f));
                image[x, y] = x >= length - 2 ? r[2] : r[1];
                if (x < length - 1) image[x, y + 1] = r[0];
                // A thorn every five pixels, on one side then the other.
                if ((x + variant) % 5 == 2 && x < length - 2)
                {
                    int way = (x + variant) / 5 % 2 == 0 ? -1 : 1;
                    int foot = way < 0 ? y - 1 : y + 2;
                    image[x, foot] = r[2];
                    image[x + 1, foot + way] = r[3];
                }
            }
            return image;
        }

        static PixelImage Root(Rgba[] r, int length, int variant)
        {
            int thick = Math.Clamp(length / 5, 2, 5);
            int middle = thick + 3;
            var image = new PixelImage(length, 2 * middle + 1);
            for (int x = 0; x < length; x++)
            {
                float u = x / (float)length;
                int wide = Math.Max(1, (int)Math.Round(thick * Math.Pow(1 - u, 0.8)));
                int y = middle + (int)Math.Round(1.6f * Math.Sin(x * 0.45f + variant * 2.1f) * u) - wide / 2;
                for (int i = 0; i < wide; i++)
                    image[x, y + i] = i == 0 && wide > 1 ? BarkLight : i == wide - 1 && wide > 2 ? BarkDark : BarkMid;
                if (x == length - 1) image[x, y] = r[2];
                // Buds along it.
                if (length >= 12 && (x == length * 11 / 20 || x == length * 17 / 20))
                {
                    bool over = x == length * 11 / 20;
                    int bud = over ? y - 1 : y + wide;
                    image[x, bud] = r[1];
                    image[Math.Min(length - 1, x + 1), bud + (over ? -1 : 1)] = r[2];
                }
            }
            return image;
        }

        static PixelImage Paw(Rgba[] r, int width, int variant)
        {
            var image = new PixelImage(width, width);
            float cx = (width - 1) / 2f, cy = width * 0.68f;
            float rx = width * 0.3f, ry = width * 0.23f, toe = Math.Max(1f, width * 0.11f);
            float[] turns = { -58, -20, 20, 58 };
            for (int y = 0; y < width; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = (x - cx) / rx, py = (y - cy) / ry;
                    float pad = px * px + py * py;
                    if (pad <= 1)
                    {
                        image[x, y] = pad < 0.3f ? r[2] : r[1];
                        continue;
                    }
                    foreach (float turn in turns)
                    {
                        double a = turn * Math.PI / 180;
                        float sin = (float)Math.Sin(a), cos = (float)Math.Cos(a);
                        float tx = cx + sin * width * 0.36f, ty = cy - width * 0.1f - cos * width * 0.4f;
                        float d = (x - tx) * (x - tx) + (y - ty) * (y - ty);
                        if (d <= toe * toe) image[x, y] = r[1];
                        // A bear's claws: a pale pixel past each toe.
                        else if (variant == 1 && Math.Abs(x - (tx + sin * (toe + 1))) < 0.6f && Math.Abs(y - (ty - cos * (toe + 1))) < 0.6f) image[x, y] = r[3];
                    }
                }
            }
            return image;
        }

        static PixelImage Slash(Rgba[] r, int length, int variant)
        {
            float bow = length / 6f, widest = variant == 1 ? 2.2f : 1.3f;
            int pad = (int)Math.Ceiling(widest) + 1;
            var image = new PixelImage(length, (int)Math.Ceiling(bow) + 2 * pad + 1);
            for (int x = 0; x < length; x++)
            {
                float u = (x + 0.5f) / length;
                float line = pad + bow * (2 * u - 1) * (2 * u - 1);
                // Thin where it begins, widest past the middle, a point where it ends.
                float reach = widest * (float)Math.Sin(Math.PI * Math.Pow(u, 0.7));
                int from = (int)Math.Round(line - reach), to = (int)Math.Round(line + reach);
                for (int y = from; y <= to; y++)
                    image[x, y] = to - from >= 2 && y != from && y != to ? r[3] : y == from ? (u > 0.35f ? r[3] : r[2]) : to > from ? r[1] : r[2];
            }
            return image;
        }
    }
}

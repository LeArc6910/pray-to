using System;
using Game.Core;

namespace Game.Client
{
    // Small pieces laid over the old demon king's warnings and blows (WorldView.OldDemonKing.Reads.cs).
    static partial class OldDemonKingArt
    {
        // A four-pointed light, its long way up.
        public static PixelImage Spark(bool gold)
        {
            var image = new PixelImage(11, 11);
            Rgba hot = gold ? new Rgba(255, 246, 206) : new Rgba(250, 244, 255), warm = gold ? new Rgba(236, 178, 76) : new Rgba(196, 150, 250);
            for (int i = -5; i <= 5; i++)
            {
                image[5, 5 + i] = Math.Abs(i) < 3 ? hot : warm;
                if (Math.Abs(i) < 4) image[5 + i, 5] = Math.Abs(i) < 2 ? hot : warm;
            }
            image[4, 4] = image[6, 4] = image[4, 6] = image[6, 6] = warm;
            return image;
        }

        // A fighter's face from the side, looking right.
        public static PixelImage Profile()
        {
            string[] rows = { "....ssss....", "..ssssssss..", ".ssssssssss.", ".ssssssssss.", ".sssssssss..", ".sssssseess.", ".sssssssssss", "..sssssssss.", "..ssssssms..", "...ssssss...", "....ssss....", "...sssss....", "..sssssss...", "............" };
            var image = new PixelImage(12, 14);
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 12; x++)
                {
                    char c = rows[y][x];
                    if (c == '.') continue;
                    image[x, y] = c == 's' ? new Rgba(66, 34, 104) : new Rgba(226, 204, 255);
                }
            return image.Outlined(new Rgba(150, 96, 214));
        }

        // The child as she was, awake: in front, or her head turned the way he was looking (right).
        public static PixelImage LouAwake(bool turned) => PeopleArt.Look("girl", new Rgba(232, 226, 244), 0, turned ? PersonView.Side : PersonView.Front).Outlined(new Rgba(34, 14, 48));

        // The edge of the lantern's light, r pixels out: a warm line with a dark one on either side of it, to be seen on fire.
        public static PixelImage LampRim(int r)
        {
            int side = 2 * r + 7;
            var image = new PixelImage(side, side);
            float middle = side / 2f;
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float dx = x + 0.5f - middle, dy = y + 0.5f - middle, off = MathF.Sqrt(dx * dx + dy * dy) - r;
                    if (off is < -2.2f or > 2.4f) continue;
                    image[x, y] = off is > -1.2f and < 1.1f ? new Rgba(255, 226, 150) : new Rgba(22, 10, 30, 190);
                }
            return image;
        }

        // The way to a light beyond the edge of the view, pointing right.
        public static PixelImage LampWay()
        {
            var image = new PixelImage(13, 11);
            for (int x = 0; x < 11; x++)
                for (int y = 0; y < 11; y++)
                    if (Math.Abs(y - 5) <= (10 - x) * 0.5f && !(x < 4 && Math.Abs(y - 5) < 2 - x / 2)) image[x + 1, y] = x > 6 ? new Rgba(255, 246, 206) : new Rgba(246, 196, 96);
            return image.Outlined(new Rgba(30, 14, 34));
        }

        // Dark cloth gone flat on the floor behind something pale.
        public static PixelImage DarkCloth()
        {
            const int w = 58, h = 40;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f - w / 2f) / (w / 2f), v = (y + 0.5f - h / 2f) / (h / 2f), d = MathF.Sqrt(u * u + v * v) + 0.06f * MathF.Sin(MathF.Atan2(v, u) * 7);
                    if (d < 0.94f) image[x, y] = new Rgba(17, 8, 26, (byte)(d < 0.62f ? 235 : d < 0.8f ? 170 : 90));
                }
            return image;
        }

        // The prongs of his crown with one line of gold, standing at the root of the first lance.
        public static PixelImage LanceCrown()
        {
            var image = new PixelImage(23, 20);
            for (int i = 0; i < 5; i++)
            {
                int x = 2 + i * 4 + (i > 2 ? 1 : 0), tall = i == 2 ? 15 : i % 2 == 1 ? 10 : 6;
                for (int y = 0; y < tall; y++)
                    for (int k = -1; k <= 1; k++)
                        if (Math.Abs(k) <= (y < 3 ? 0 : 1)) image[x + k + 1, 16 - tall + y] = k < 0 ? new Rgba(96, 62, 140) : new Rgba(26, 14, 42);
                image[x + 1, 15 - tall] = new Rgba(206, 146, 255);
            }
            for (int x = 1; x < 22; x++)
            {
                image[x, 16] = new Rgba(222, 164, 74);
                image[x, 17] = new Rgba(40, 20, 52);
            }
            return image.Outlined(Ink);
        }
    }
}

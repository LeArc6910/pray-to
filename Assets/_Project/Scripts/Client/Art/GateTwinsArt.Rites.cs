using System;

namespace Game.Client
{
    // Small pieces that say which way to read the two finishers' marks (WorldView.GateTwins.Rites.cs) and whose a sign is.
    static partial class GateTwinsArt
    {
        // Behind the sign over a head: a dark plate, with a short tail to the one who wears it.
        public const int BackHigh = 27;

        public static PixelImage SignBack(bool ember)
        {
            const int w = 21;
            var image = new PixelImage(w, BackHigh);
            for (int y = 0; y < BackHigh; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x - 10, dy = y - 9.5f, far = MathF.Sqrt(dx * dx + dy * dy);
                    float tail = y > 17 ? (BackHigh - 1 - y) * 0.55f - MathF.Abs(dx) : -1;
                    if (far > 9.6f && tail < 0) continue;
                    bool edge = far > 8.4f && (tail < 1 || y > 20);
                    image[x, y] = edge ? Plain(ember) : new Rgba(12, 11, 20, 225);
                }
            return image.Outlined(new Rgba(6, 5, 10));
        }

        // A notch, the same at the mouth of a cell and at one's own feet: it points up.
        public static PixelImage Entry(bool ember)
        {
            const int w = 17, h = 11;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = y - MathF.Abs(x - 8) * 0.75f;
                    if (d < 0 || d >= 4) continue;
                    image[x, y] = d < 2 ? Rgba.White : Bright(ember);
                }
            return image.Outlined(Ink(ember));
        }

        // An iron hinge of the disc before the gate; a pin of light in it once its cell counts.
        public static PixelImage Hinge(bool ember, bool lit)
        {
            const int w = 21, h = 11;
            var image = new PixelImage(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float side = MathF.Abs(x - 10);
                    // The barrel, in three knuckles, and a strap to either side of it.
                    bool barrel = y >= 3 && y <= 7, strap = y > 7 && side > 2 && side < 9 - (y - 8);
                    if (!barrel && !strap) continue;
                    var iron = y == 3 ? new Rgba(150, 148, 162) : y < 6 ? new Rgba(96, 94, 108) : new Rgba(58, 56, 68);
                    if (barrel && (x == 6 || x == 14)) iron = new Rgba(24, 22, 30);
                    if (barrel && side < 3) iron = lit ? y == 3 || y == 7 ? Plain(ember) : y == 5 ? Rgba.White : Bright(ember) : iron.Mix(Plain(ember), 0.55f);
                    image[x, y] = iron;
                }
            return image.Outlined(new Rgba(12, 10, 16));
        }

        // A small flaw in the glass: a star of three cracks, longer to one side.
        public static PixelImage Flaw(bool ember)
        {
            const int w = 21, h = 17;
            var image = new PixelImage(w, h);
            void Crack(int x, int y, int dx, int dy, int steps)
            {
                for (int i = 0; i < steps; i++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) return;
                    image[x, y] = i < steps / 2 ? Rgba.White : Bright(ember);
                    x += dx;
                    if (i % 2 == 0) y += dy;
                }
            }
            Crack(7, 9, 1, -1, 13);
            Crack(7, 9, 1, 1, 8);
            Crack(7, 9, -1, 1, 7);
            Crack(7, 9, -1, -1, 5);
            Crack(12, 7, 1, 1, 5);
            return image.Outlined(Ink(ember));
        }
    }
}

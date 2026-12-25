namespace Game.Client
{
    // What the places of the finishers (WorldView.Ultimate.cs) are laid out by: the sizes their pictures come in, the cut
    // one parts along, and the edge that lets a colour in round the arena.
    static class UltimateArt
    {
        // The floor: Chunks by Chunks pictures of ChunkSize pixels about the middle of the arena.
        public const int ChunkSize = 128, Chunks = 3, Whole = ChunkSize * Chunks, ShoreHeight = 28;

        // Which half of a parted floor a pixel is of: 0 over the cut, 1 under it (x and y from the middle, y down).
        public static int HalfOf(float x, float y, float slope) => y < x * slope ? 0 : 1;

        // Whether any of a chunk is in that half.
        public static bool Holds(int across, int down, int half, float slope)
        {
            for (int corner = 0; corner < 4; corner++)
                if (HalfOf((across + (corner & 1)) * ChunkSize - Whole / 2f, (down + (corner >> 1)) * ChunkSize - Whole / 2f, slope) == half) return true;
            return false;
        }

        // Whole at the top and let through more and more toward the bottom; white, for the colour it is given.
        public static PixelImage Shore()
        {
            var image = new PixelImage(ChunkSize, ShoreHeight);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    int bayer = ((x & 1) * 2 ^ (y & 1) * 3) * 4 + ((x >> 1 & 1) * 2 ^ (y >> 1 & 1) * 3);
                    if (1 - (y + 0.5f) / image.Height > (bayer + 0.5f) / 16) image[x, y] = Rgba.White;
                }
            return image;
        }

        // Noise that runs smoothly from one whole number to the next, 0 to 1.
        public static float Smooth(float x, float y, int salt)
        {
            int left = (int)System.MathF.Floor(x), top = (int)System.MathF.Floor(y);
            float u = x - left, v = y - top;
            (u, v) = (u * u * (3 - 2 * u), v * v * (3 - 2 * v));
            float a = PixelNoise.Value(left, top, salt), b = PixelNoise.Value(left + 1, top, salt), c = PixelNoise.Value(left, top + 1, salt), d = PixelNoise.Value(left + 1, top + 1, salt);
            return (a + (b - a) * u) * (1 - v) + (c + (d - c) * u) * v;
        }
    }
}

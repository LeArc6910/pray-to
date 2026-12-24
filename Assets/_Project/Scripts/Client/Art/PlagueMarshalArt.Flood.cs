using System;

namespace Game.Client
{
    // The plague marshal's flood (AttackShape.Wave): rats from above, rank on rank, running up the picture, their eyes
    // and their backs' rot lit; laid as the sea serpent's wall of water is (ForceArt.WaveBand).
    static partial class PlagueMarshalArt
    {
        public const int FloodHeight = 22;
        public const int FloodEndWidth = 10;
        const int FloodPeriod = 32;

        // One from above, its nose up the picture: two frames, turned over for the other two.
        static readonly string[][] Runners =
        {
            new[] { "...p...", "..k4k..", ".pe3ep.", ".k343k.", "kk232k.", "k22g22k", "k12322k", ".12g21k", ".k121kk", "..k1k..", "...t...", "..t....", "..t...." },
            new[] { "...p...", "..k4k..", ".pe3ep.", ".k343k.", ".k232kk", "k22g22k", "k22321k", "k12g21.", "kk121k.", "..k1k..", "...t...", "....t..", "....t.." },
        };

        static void Runner(PixelImage image, int left, int top, int frame, int wrap, bool dark)
        {
            var rows = Runners[(frame >> 1) & 1];
            bool turned = (frame & 1) != 0;
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < 7; x++)
                {
                    char c = rows[y][turned ? 6 - x : x];
                    if (c == '.') continue;
                    int px = left + x, py = top + y;
                    if (wrap > 0) px = ((px % wrap) + wrap) % wrap;
                    if (px < 0 || px >= image.Width || py < 0 || py >= image.Height) continue;
                    var colour = RatColors[c];
                    image[px, py] = dark && c != 'e' && c != 'g' ? colour.Mix(Ink, 0.45f) : colour;
                }
        }

        static readonly PixelImage[] _floodTiles = new PixelImage[4];

        static PixelImage FloodTile(int frame)
        {
            frame &= 3;
            if (_floodTiles[frame] != null) return _floodTiles[frame];
            var image = new PixelImage(FloodPeriod, FloodHeight);
            // The ground under them, brown with their backs and green with what they carry.
            for (int y = 5; y < FloodHeight; y++)
                for (int x = 0; x < FloodPeriod; x++)
                {
                    uint h = PixelNoise.Hash(x, (y + FloodHeight - frame * 2) % FloodHeight, 771);
                    // No rank is dressed: its front and its tail run out in tongues.
                    int front = 5 + (int)(1.6f + 1.6f * Math.Sin(x * Math.PI / 8 + 1)), tail = (int)(2.5f + 2.5f * Math.Sin(x * Math.PI / 16 + frame * Math.PI / 2));
                    int edge = Math.Min(y - front, FloodHeight - 1 - tail - y);
                    if (edge < 0 || edge < 3 && h % 4 > edge) continue;
                    image[x, y] = (h % 11 == 0 ? Rot[2] : h % 3 == 0 ? Fur[1] : Fur[0]).WithAlpha(edge < 2 ? 170 : 235);
                }
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 5; k++)
                {
                    int left = (int)(k * 6.4f) + row * 3, step = frame + k * 3 + row;
                    int top = 11 - row * 5 - (row == 0 ? 1 : 0) + (int)(PixelNoise.Hash(k, row, 772) % 4) - ((step & 2) != 0 ? 1 : 0);
                    Runner(image, left, Math.Max(0, top), step & 3, FloodPeriod, row == 0);
                }
            return _floodTiles[frame] = image;
        }

        public static PixelImage Flood(int lengthPx, int frame)
        {
            var tile = FloodTile(frame);
            var image = new PixelImage(Math.Max(1, lengthPx), FloodHeight);
            for (int y = 0; y < FloodHeight; y++)
                for (int x = 0; x < image.Width; x++) image[x, y] = tile[x % FloodPeriod, y];
            return image;
        }

        // The flood's right end at the gap (turned over for the left): two of them shying off from the cap.
        public static PixelImage FloodEnd(int frame)
        {
            var image = new PixelImage(FloodEndWidth, FloodHeight);
            Runner(image, 1, 9, frame & 3, 0, true);
            Runner(image, -1, 2 + (frame & 1), (frame + 2) & 3, 0, false);
            return image;
        }
    }
}

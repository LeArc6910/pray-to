using System;

namespace Game.Client
{
    // The floor of the cave warden's fallen shrine where it was struck (Docs/Bosses.md 동굴 수호자).
    static partial class WardenArt
    {
        const int TempleTile = 12;

        static readonly Rgba TileInk = new Rgba(24, 22, 17), TileDark = new Rgba(52, 52, 42), TileFace = new Rgba(92, 95, 79), TilePale = new Rgba(150, 151, 128);

        // What it leaves: the temple's square tiles come through the dirt, laid straight as they were, some broken across,
        // some tipped at a corner, some gone; moss in the joints. Whole tiles, so its edge is square and not a burn.
        public static void TempleScar(HazardField field, int seed, byte[] buffer, bool flip)
        {
            int w = field.Width, h = field.Height;
            for (int i = 3; i < w * h * 4; i += 4) buffer[i] = 0;
            for (int ty = 0; ty * TempleTile < h; ty++)
                for (int tx = 0; tx * TempleTile < w; tx++)
                {
                    int left = tx * TempleTile, top = ty * TempleTile, cx = Math.Min(w - 1, left + TempleTile / 2), cy = Math.Min(h - 1, top + TempleTile / 2);
                    int deep = field.Depth[cy * w + cx];
                    if (deep < 5) continue;
                    int kind = (int)(PixelNoise.Hash(tx, ty, seed) % 100);
                    // Fewer toward the edge of it.
                    if (kind >= (deep < 16 ? 38 : 62)) continue;
                    bool broken = kind % 3 == 0, tipped = kind % 3 == 1, gone = kind % 9 == 2, mossy = PixelNoise.Value(tx, ty, seed + 7) > 0.55f;
                    float slope = PixelNoise.Value(tx, ty, seed + 11) * 1.4f - 0.7f;
                    int corner = kind & 3;
                    for (int y = 0; y < TempleTile; y++)
                        for (int x = 0; x < TempleTile; x++)
                        {
                            int px = left + x, py = top + y;
                            if (px >= w || py >= h || field.Depth[py * w + px] < 2) continue;
                            bool jointX = x == 0, jointY = y == 0;
                            Rgba c;
                            float a;
                            if (jointX || jointY)
                            {
                                // Moss grown along the joints, and spilling over the corners.
                                bool green = mossy && PixelNoise.Value(px >> 1, py >> 1, seed + 3) > 0.35f;
                                (c, a) = green ? (PixelNoise.Value(px, py, seed + 5) > 0.6f ? ColumnMossLight : ColumnMossDark, 0.85f) : (TileInk, 0.8f);
                            }
                            else if (mossy && x + y < 5 && PixelNoise.Value(px, py, seed + 9) > 0.3f) (c, a) = (Moss, 0.8f);
                            else if (gone) (c, a) = (y < 3 || x < 2 ? TileInk : TileDark, 0.6f);
                            else
                            {
                                float cross = y - TempleTile / 2f - slope * (x - TempleTile / 2f);
                                int tilt = (corner & 1) == 0 ? x : TempleTile - x, rise = (corner & 2) == 0 ? y : TempleTile - y;
                                if (broken && Math.Abs(cross) < 0.8f) (c, a) = (TileInk, 0.85f);
                                else if (broken && cross > 0) (c, a) = (TileDark, 0.5f);
                                else if (tipped && tilt + rise < 8) (c, a) = (TilePale, 0.62f);
                                else if (x == 1 || y == 1) (c, a) = (TilePale, 0.45f);
                                else if (x == TempleTile - 1 || y == TempleTile - 1) (c, a) = (TileDark, 0.6f);
                                else (c, a) = (TileFace, 0.42f);
                            }
                            int at = ((flip ? h - 1 - py : py) * w + px) * 4;
                            (buffer[at], buffer[at + 1], buffer[at + 2], buffer[at + 3]) = (c.R, c.G, c.B, (byte)(a * 255));
                        }
                }
        }
    }
}

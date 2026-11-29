using System;

namespace Game.Client
{
    // The waypoint's magic circle, drawn (WaypointArt): seen from above, carved flat into the paving. A double rim, a
    // band of runes between the rims, a six-pointed star inside and a lit core. Everything is measured from the centre,
    // so the picture is the same left and right, up and down.
    static partial class WaypointArt
    {
        static PixelImage DrawCircle()
        {
            var image = new PixelImage(Size, Size);
            var groove = Rgba.Hex("#1A1410");
            var dark = Rgba.Hex("#2A4A8A");
            var mid = Rgba.Hex("#3A6ACA");
            var main = Rgba.Hex("#5A9AF0");
            var bright = Rgba.Hex("#8AC8FF");
            var light = Rgba.Hex("#E0F4FF");
            float c = (Size - 1) / 2f;

            // The star: two triangles, their points on the inner rim.
            const float StarRadius = 10f;
            var points = new (float X, float Y)[6];
            for (int i = 0; i < 6; i++)
            {
                float angle = MathF.PI / 2f + i * MathF.PI / 3f;
                points[i] = (MathF.Cos(angle) * StarRadius, MathF.Sin(angle) * StarRadius);
            }

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - c, dy = y - c;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d > 15.6f) continue;

                    // The outer rim: a dark edge and a lit line inside it.
                    if (d > 14.6f) { image[x, y] = dark; continue; }
                    if (d > 13.6f) { image[x, y] = main; continue; }

                    // The band of runes: a faint groove cut in the stone, with glyphs in it.
                    if (d > 11.4f)
                    {
                        image[x, y] = Rune(dx, dy) ? bright : groove.WithAlpha(110);
                        continue;
                    }

                    // The inner rim.
                    if (d > 10.4f) { image[x, y] = mid; continue; }

                    // The core and its glow.
                    if (d <= 1.6f) { image[x, y] = light; continue; }
                    if (d <= 2.6f) { image[x, y] = bright; continue; }
                    if (d <= 3.6f) { image[x, y] = main.WithAlpha(150); continue; }

                    // The star's lines, brighter at the points and where the two triangles cross.
                    float line = float.MaxValue;
                    for (int i = 0; i < 6; i++)
                        line = MathF.Min(line, Distance(dx, dy, points[i], points[(i + 2) % 6]));
                    if (line <= 0.5f)
                    {
                        image[x, y] = d > 9.2f ? bright : main;
                        continue;
                    }

                    // The floor inside: a faint wash, a little deeper toward the centre.
                    image[x, y] = dark.WithAlpha(d <= 5.8f ? 60 : 30);
                }
            return image;
        }

        // Whether a pixel of the rune band is part of a glyph. Thirty-two slots round the ring, every other one a glyph
        // two pixels deep; a pixel is left out of a glyph now and then, hashed from the distances to the centre, so no two
        // glyphs in a quarter are alike and the four quarters mirror.
        static bool Rune(float dx, float dy)
        {
            float turn = MathF.Atan2(MathF.Abs(dy), MathF.Abs(dx)) / (MathF.PI / 2f); // 0..1 over a quarter
            int slot = Math.Min(7, (int)(turn * 8f));
            if (slot % 2 == 1) return false;
            return PixelNoise.Hash((int)MathF.Abs(dx), (int)MathF.Abs(dy), 7741) % 4 != 0;
        }

        // How far a point is from the line between two others.
        static float Distance(float px, float py, (float X, float Y) a, (float X, float Y) b)
        {
            float vx = b.X - a.X, vy = b.Y - a.Y;
            float t = Math.Clamp(((px - a.X) * vx + (py - a.Y) * vy) / (vx * vx + vy * vy), 0f, 1f);
            float ex = px - (a.X + vx * t), ey = py - (a.Y + vy * t);
            return MathF.Sqrt(ex * ex + ey * ey);
        }
    }
}

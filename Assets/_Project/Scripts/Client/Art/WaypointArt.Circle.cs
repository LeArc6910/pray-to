using System;

namespace Game.Client
{
    // The waypoint's magic circle, drawn (WaypointArt).
    static partial class WaypointArt
    {
        static PixelImage DrawCircle()
        {
            var image = new PixelImage(Size, Size);
            var dark = Rgba.Hex("#2A4A8A");
            var main = Rgba.Hex("#5A9AF0");
            var light = Rgba.Hex("#E0F4FF");
            float c = (Size - 1) / 2f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = MathF.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    if (d > 14.5f && d <= 15.5f) image[x, y] = dark;
                    else if (d > 13.5f && d <= 14.5f) image[x, y] = main;
                    else if (d > 9.5f && d <= 10.5f) image[x, y] = main;
                    else if (d <= 2.5f) image[x, y] = light;
                }
            return image;
        }
    }
}

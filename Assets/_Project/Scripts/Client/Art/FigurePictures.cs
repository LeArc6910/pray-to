using System;
using System.Collections.Generic;

namespace Game.Client
{
    // How one part of a figure stands: moved (in the figure's own pixels, down is more), turned about its pivot (degrees,
    // clockwise), or left out.
    readonly struct FigurePart
    {
        public readonly float X, Y, Turn;
        public readonly bool Off;

        public FigurePart(float x, float y, float turn = 0, bool off = false)
        {
            X = x;
            Y = y;
            Turn = turn;
            Off = off;
        }

        public static readonly FigurePart Still = default, Gone = new FigurePart(0, 0, 0, true);
        public static FigurePart Turned(float degrees) => new FigurePart(0, 0, degrees);
        public static FigurePart Moved(float x, float y) => new FigurePart(x, y);
    }

    // The great figures that are painted, not built of shapes (Docs/FigureArt.md): a hawk, a beast's head. Each is a baked
    // file (Resources/Figures, made by DevTools/ArtImport/LocalAi/figure_bake.py) of a few parts that move, one palette for
    // them all. Drawn at any size, by averaging down and going back to the palette's colours, so it stays pixel art.
    static class FigurePictures
    {
        // How a figure's file is read, by its name; the game and the tools each set their own.
        public static Func<string, byte[]> Read { get; set; }

        sealed class Part
        {
            public int X, Y, Width, Height, PivotX, PivotY;
            public byte[] Pixels;
        }

        sealed class Figure
        {
            public int Width, Height;
            // 1 on; 0 is nothing there.
            public Rgba[] Colours;
            public Part[] Parts;
            // A colour of 15 bits to the nearest of the palette, found when first asked; 0 not yet.
            public readonly byte[] Nearest = new byte[32768];
        }

        static readonly Dictionary<string, Figure> Figures = new Dictionary<string, Figure>();

        static Figure Of(string name)
        {
            if (Figures.TryGetValue(name, out var figure)) return figure;
            return Figures[name] = Unpack(Read?.Invoke(name));
        }

        public static bool Has(string name) => Of(name) != null;

        static Figure Unpack(byte[] file)
        {
            if (file == null || file.Length < 10 || file[0] != 'F' || file[1] != 'I' || file[2] != 'G' || file[3] != '1') return null;
            int at = 4;
            int Short() { at += 2; return (short)(file[at - 2] | file[at - 1] << 8); }
            var figure = new Figure { Width = Short(), Height = Short(), Colours = new Rgba[file[at++] + 1] };
            figure.Parts = new Part[file[at++]];
            for (int i = 1; i < figure.Colours.Length; i++, at += 3) figure.Colours[i] = new Rgba(file[at], file[at + 1], file[at + 2]);
            for (int i = 0; i < figure.Parts.Length; i++)
            {
                var part = figure.Parts[i] = new Part { X = Short(), Y = Short(), Width = Short(), Height = Short(), PivotX = Short(), PivotY = Short() };
                int length = file[at] | file[at + 1] << 8 | file[at + 2] << 16 | file[at + 3] << 24, end = at + 4 + length, put = 0;
                part.Pixels = new byte[part.Width * part.Height];
                // A run: its colour in the low five bits, its length over them; 0 there, the length less 8 is the next byte.
                for (at += 4; at < end;)
                {
                    int one = file[at++], run = one >> 5;
                    if (run == 0) run = file[at++] + 8;
                    for (byte colour = (byte)(one & 31); run > 0; run--) part.Pixels[put++] = colour;
                }
            }
            return figure;
        }

        // How tall a figure is at a width.
        public static int HeightOf(string name, int width) => Of(name) is Figure f ? 2 * (int)(width * f.Height / (2f * f.Width) + 0.5f) : width;

        // The figure this wide, its middle in the middle of a picture so tall, its parts as they stand (those not given are
        // still). In another ramp's colours, brightest first, if one is given. Zoom makes it smaller or larger in its room.
        public static PixelImage Draw(string name, int width, int height, Rgba[] ramp, float zoom, params FigurePart[] stand)
        {
            var image = new PixelImage(width, height);
            var figure = Of(name);
            if (figure == null) return image;
            var colours = ramp == null ? figure.Colours : In(figure.Colours, ramp);
            float scale = width * zoom / figure.Width, step = 1 / scale;
            // How many places are looked at along each side of a pixel.
            int looks = step < 1.05f ? 2 : step < 2.1f ? 3 : 4, all = looks * looks;
            // The parts in front first: a place is the colour of the first that has something there.
            int count = figure.Parts.Length, shown = 0;
            var parts = new Part[count];
            var turn = new (float Cos, float Sin, float X, float Y, float Left, float Top, float Right, float Bottom)[count];
            for (int i = count - 1; i >= 0; i--)
            {
                var part = figure.Parts[i];
                var how = i < stand.Length ? stand[i] : FigurePart.Still;
                if (how.Off) continue;
                float cos = (float)Math.Cos(how.Turn * Math.PI / 180), sin = (float)Math.Sin(how.Turn * Math.PI / 180);
                float toX = part.PivotX + how.X, toY = part.PivotY + how.Y, left = float.MaxValue, top = float.MaxValue, right = float.MinValue, bottom = float.MinValue;
                for (int corner = 0; corner < 4; corner++)
                {
                    float cx = part.X + (corner & 1) * part.Width - part.PivotX, cy = part.Y + (corner >> 1) * part.Height - part.PivotY;
                    float x = toX + cx * cos - cy * sin, y = toY + cx * sin + cy * cos;
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                }
                parts[shown] = part;
                turn[shown++] = (cos, sin, toX, toY, left, top, right, bottom);
            }
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int red = 0, green = 0, blue = 0, found = 0;
                    for (int look = 0; look < all; look++)
                    {
                        float fx = (x + (look % looks + 0.5f) / looks - width * 0.5f) * step + figure.Width * 0.5f, fy = (y + (look / looks + 0.5f) / looks - height * 0.5f) * step + figure.Height * 0.5f;
                        for (int i = 0; i < shown; i++)
                        {
                            var t = turn[i];
                            if (fx < t.Left || fx >= t.Right || fy < t.Top || fy >= t.Bottom) continue;
                            var part = parts[i];
                            float dx = fx - t.X, dy = fy - t.Y;
                            int px = (int)Math.Floor(dx * t.Cos + dy * t.Sin + part.PivotX) - part.X, py = (int)Math.Floor(dy * t.Cos - dx * t.Sin + part.PivotY) - part.Y;
                            if (px < 0 || py < 0 || px >= part.Width || py >= part.Height) continue;
                            byte one = part.Pixels[py * part.Width + px];
                            if (one == 0) continue;
                            var c = figure.Colours[one];
                            red += c.R;
                            green += c.G;
                            blue += c.B;
                            found++;
                            break;
                        }
                    }
                    if (found * 2 < all) continue;
                    image[x, y] = colours[Near(figure, red / found, green / found, blue / found)];
                }
            return image;
        }

        static int Near(Figure figure, int red, int green, int blue)
        {
            int key = red >> 3 << 10 | green >> 3 << 5 | blue >> 3;
            if (figure.Nearest[key] != 0) return figure.Nearest[key];
            int best = 1, least = int.MaxValue;
            for (int i = 1; i < figure.Colours.Length; i++)
            {
                var c = figure.Colours[i];
                int r = c.R - red, g = c.G - green, b = c.B - blue, far = 3 * r * r + 6 * g * g + b * b;
                if (far < least) (best, least) = (i, far);
            }
            return figure.Nearest[key] = (byte)best;
        }

        // The palette in another ramp: each colour as light as it was; what is darker than the ramp goes on down to black.
        static Rgba[] In(Rgba[] colours, Rgba[] ramp)
        {
            static float Light(Rgba c) => c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;
            var other = new Rgba[colours.Length];
            for (int i = 1; i < colours.Length; i++)
            {
                float light = Light(colours[i]);
                int last = ramp.Length - 1, k = last;
                while (k > 0 && Light(ramp[k - 1]) <= light) k--;
                if (k == 0) other[i] = ramp[0];
                else if (k == last && light < Light(ramp[last])) other[i] = ramp[last].Scale(light / Math.Max(1, Light(ramp[last])));
                else other[i] = ramp[k].Mix(ramp[k - 1], (light - Light(ramp[k])) / Math.Max(1, Light(ramp[k - 1]) - Light(ramp[k])));
            }
            return other;
        }
    }
}

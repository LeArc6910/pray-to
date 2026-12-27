using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Game.Client
{
    // --piece Shape:Ramp:size:frame,... lays those pictures side by side on a dim floor and says how long each took to draw.
    static partial class SkillStage
    {
        static int Pieces(string list, string path)
        {
            var images = new List<PixelImage>();
            foreach (string one in list.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var w = one.Trim().Split(':');
                var shape = Enum.Parse<FxShape>(w[0]);
                var ramp = Enum.Parse<FxRamp>(w[1]);
                int size = int.Parse(w[2]), frame = int.Parse(w[3]);
                SkillFxArt.Draw(shape, ramp, size, frame);
                var clock = Stopwatch.StartNew();
                var image = SkillFxArt.Draw(shape, ramp, size, frame);
                Console.WriteLine($"{one.Trim()}: {image.Width}x{image.Height} {clock.Elapsed.TotalMilliseconds:0.0}ms");
                images.Add(image);
            }
            int width = 4, x = 4, y = 4, row = 0;
            var at = new List<(int X, int Y)>();
            foreach (var image in images)
            {
                if (x > 4 && x + image.Width > 1100) { x = 4; y += row + 4; row = 0; }
                at.Add((x, y));
                x += image.Width + 4;
                width = Math.Max(width, x);
                row = Math.Max(row, image.Height);
            }
            var sheet = new PixelImage(width, y + row + 4);
            var floor = Rgba.Hex("#3A3A44");
            for (int j = 0; j < sheet.Height; j++) for (int i = 0; i < sheet.Width; i++) sheet[i, j] = floor;
            for (int n = 0; n < images.Count; n++)
                for (int j = 0; j < images[n].Height; j++)
                    for (int i = 0; i < images[n].Width; i++)
                    {
                        var p = images[n][i, j];
                        if (p.A == 0) continue;
                        var under = sheet[at[n].X + i, at[n].Y + j];
                        byte Mix(byte a, byte b) => (byte)((a * p.A + b * (255 - p.A)) / 255);
                        sheet[at[n].X + i, at[n].Y + j] = new Rgba(Mix(p.R, under.R), Mix(p.G, under.G), Mix(p.B, under.B));
                    }
            Png.Save(sheet, path);
            return 0;
        }
    }
}

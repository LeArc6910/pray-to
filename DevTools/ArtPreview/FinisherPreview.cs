using System.IO;


namespace Game.Client
{
    // --only finisher: the boss finisher's name band (F1, Docs/BossFinishers.md 3) as drawn, tinted three bosses'
    // colours the way the screen tints it, and shrunk to the small band under the boss's bar; the two shared sounds
    // beside it with their lengths, peaks and how loud each quarter is.
    static class FinisherPreview
    {
        public static bool Write(string folder)
        {
            Directory.CreateDirectory(folder);
            var band = FinisherArt.Band();
            var backdrop = Rgba.Hex("#14121C");
            var tints = new[] { Rgba.Hex("#FF6A2A"), Rgba.Hex("#9B6BFF"), Rgba.Hex("#5FD0E6") };
            const int Scale = 3;
            int width = band.Width * Scale + 16;
            var sheet = new PixelImage(width, (band.Height * Scale + 8) * 4 + 8 + 3 * 28);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, backdrop);
            int y = 8;
            sheet.Draw(SkillFxPreview.Scaled(band, Scale), 8, y);
            y += band.Height * Scale + 8;
            foreach (var tint in tints)
            {
                sheet.Draw(SkillFxPreview.Scaled(Tinted(band, tint), Scale), 8, y);
                y += band.Height * Scale + 8;
            }
            // Under the bar: one to one, three quarters and half size, picked dot by dot as a point-filtered texture is.
            for (int i = 0; i < 3; i++)
            {
                int x = 8;
                foreach (float size in new[] { 1f, 0.75f, 0.5f })
                {
                    sheet.Draw(Shrunk(Tinted(band, tints[i]), size), x, y);
                    x += (int)(band.Width * size) + 12;
                }
                y += 28;
            }
            Png.Save(sheet, Path.Combine(folder, "sheet.png"));
            Png.Save(SkillFxPreview.Scaled(band, 4), Path.Combine(folder, "band.png"));
            foreach (var sound in new[] { Sound.FinisherGather, Sound.FinisherRelease })
            {
                var samples = SoundArt.Make(sound);
                Wav.Save(samples, SoundArt.SampleRate, Path.Combine(folder, sound.ToString().ToLowerInvariant() + ".wav"));
                float peak = 0;
                var quarters = new float[4];
                for (int i = 0; i < samples.Length; i++)
                {
                    peak = System.Math.Max(peak, System.Math.Abs(samples[i]));
                    int q = System.Math.Min(3, i * 4 / samples.Length);
                    quarters[q] = System.Math.Max(quarters[q], System.Math.Abs(samples[i]));
                }
                System.Console.WriteLine($"finisher: {sound} {samples.Length / (float)SoundArt.SampleRate:0.00}s peak {peak:0.00} quarters {quarters[0]:0.00} {quarters[1]:0.00} {quarters[2]:0.00} {quarters[3]:0.00}");
            }
            System.Console.WriteLine($"finisher: {Path.Combine(folder, "sheet.png")}");
            return true;
        }

        static PixelImage Tinted(PixelImage image, Rgba tint)
        {
            var result = new PixelImage(image.Width, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var c = image[x, y];
                    if (c.A > 0) result[x, y] = new Rgba(c.R * tint.R / 255, c.G * tint.G / 255, c.B * tint.B / 255, c.A);
                }
            return result;
        }

        static PixelImage Shrunk(PixelImage image, float size)
        {
            var result = new PixelImage((int)(image.Width * size), (int)(image.Height * size));
            for (int y = 0; y < result.Height; y++)
                for (int x = 0; x < result.Width; x++)
                    result[x, y] = image[(int)((x + 0.5f) / size), (int)((y + 0.5f) / size)];
            return result;
        }
    }
}

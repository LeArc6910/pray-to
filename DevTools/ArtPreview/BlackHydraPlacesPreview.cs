using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Client
{
    // The places and the names of the black hydra's finishers by themselves (BlackHydraArt.Ultimates.cs), drawn small:
    // --only black_hydra places. In the fight they are seen in the film (PatternStage).
    static class BlackHydraPlacesPreview
    {
        public static int Write(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (var (name, floor) in new (string, Func<int, int, PixelImage>)[] { ("mirror", HydraWaterArt.MirrorFloor), ("whirl", HydraWaterArt.WhirlFloor) })
            {
                var whole = new PixelImage(HydraWaterArt.Chunks * UltimateArt.ChunkSize, HydraWaterArt.Chunks * UltimateArt.ChunkSize);
                for (int y = 0; y < HydraWaterArt.Chunks; y++)
                    for (int x = 0; x < HydraWaterArt.Chunks; x++) whole.Draw(floor(x, y), x * UltimateArt.ChunkSize, y * UltimateArt.ChunkSize);
                Png.Save(whole, Path.Combine(folder, $"place_{name}.png"));
            }
            var parts = new List<PixelImage>();
            for (int i = 0; i < HydraWaterArt.PillarFrames; i++) parts.Add(HydraWaterArt.Pillar(i));
            for (int i = 0; i < HydraWaterArt.RingFrames; i++) parts.Add(HydraWaterArt.Ring(i));
            parts.Add(HydraWaterArt.Swell());
            parts.Add(HydraWaterArt.Arm());
            parts.Add(HydraWaterArt.LeeStone(30));
            parts.Add(HydraWaterArt.LeeStone(20));
            parts.Add(HydraWaterArt.Stump(true));
            parts.Add(HydraWaterArt.Stump(false));
            parts.Add(HydraWaterArt.Lier());
            for (int i = 0; i < 3; i++) parts.Add(HydraWaterArt.Wet(BlackHydraArt.DrawRiser(i, 1, -0.75f, 24, 1)));
            Row(parts, Path.Combine(folder, "place_parts.png"));
            string assets = Path.Combine(folder, "..", "..", "..", "..", "..", "Assets", "_Project");
            FinisherLetters.Read = style => File.ReadAllBytes(Path.Combine(assets, "Resources", "Letters", style + ".bytes"));
            Names("검은 물기둥", LetterStyle.Serif, HydraWaterArt.MirrorName, HydraWaterArt.MirrorNameFrames, 24, 28, Path.Combine(folder, "name_mirror.png"));
            Names("어미의 해일", LetterStyle.Heavy, HydraWaterArt.FallsName, HydraWaterArt.FallsNameFrames, 28, 22, Path.Combine(folder, "name_falls.png"));
            Console.WriteLine($"Wrote the places and the names in {folder}");
            return 0;
        }

        static void Names(string name, LetterStyle style, Func<NameWords, int, PixelImage> paint, int frames, int marginX, int marginY, string path)
        {
            var all = new List<PixelImage>();
            for (int rows = 1; rows <= 2; rows++)
                for (int i = rows == 1 ? 0 : frames - 1; i < frames; i++) all.Add(paint(FinisherLetters.Lay(name, style, rows, marginX, marginY), i));
            int wide = 0, high = 0;
            foreach (var image in all) (wide, high) = (Math.Max(wide, image.Width), high + image.Height + 4);
            var sheet = new PixelImage(wide, high);
            sheet.Fill(0, 0, wide, high, new Rgba(18, 32, 36));
            int y = 0;
            foreach (var image in all)
            {
                sheet.Draw(image, 0, y);
                y += image.Height + 4;
            }
            Png.Save(sheet, path);
        }

        static void Row(List<PixelImage> parts, string path)
        {
            int wide = 0, high = 0;
            foreach (var image in parts) (wide, high) = (wide + image.Width + 4, Math.Max(high, image.Height));
            var sheet = new PixelImage(wide, high);
            sheet.Fill(0, 0, wide, high, new Rgba(10, 20, 24));
            int x = 0;
            foreach (var image in parts)
            {
                sheet.Draw(image, x, 0);
                x += image.Width + 4;
            }
            Png.Save(sheet, path);
        }
    }
}

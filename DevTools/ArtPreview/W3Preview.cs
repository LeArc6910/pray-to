using System.Collections.Generic;
using System.IO;

namespace Game.Client
{
    // What the gunner and the hunter set down (out/w3/traps.png): every pile, stake, keg, trap and decoy as it wears, a
    // cover and a fence stood in rows as the world lays them, and a hero beside them for size.
    static class W3Preview
    {
        public static int Write(string folder, PixelImage floor)
        {
            Directory.CreateDirectory(folder);
            var sheet = new PixelImage(250, 150);
            for (int ty = 0; ty < sheet.Height; ty++)
                for (int tx = 0; tx < sheet.Width; tx++) sheet[tx, ty] = floor[tx % floor.Width, ty % floor.Height];

            int at = 4;
            void Put(PixelImage image, int x, int bottom)
            {
                for (int iy = 0; iy < image.Height; iy++)
                    for (int ix = 0; ix < image.Width; ix++)
                        if (image[ix, iy].A > 0 && sheet.Inside(x + ix, bottom - image.Height + iy)) sheet.Blend(x + ix, bottom - image.Height + iy, image[ix, iy]);
            }
            void Next(PixelImage image, int bottom)
            {
                Put(image, at, bottom);
                at += image.Width + 3;
            }

            for (int worn = 0; worn < 3; worn++) Next(TrapArt.CoverPile(worn, worn, false), 26);
            for (int worn = 0; worn < 3; worn++) Next(TrapArt.CoverPile(worn, worn, true), 26);
            Next(TrapArt.Keg(false), 26);
            Next(TrapArt.Keg(true), 26);
            for (int wounds = 0; wounds < 3; wounds++) Next(TrapArt.Decoy(wounds), 30);
            at = 4;
            Next(TrapArt.Snare(), 52);
            Next(TrapArt.BearTrap(false), 52);
            Next(TrapArt.BearTrap(true), 54);
            Next(TrapArt.BlastTrap(false), 52);
            Next(TrapArt.BlastTrap(true), 52);
            for (int look = 0; look < 3; look++) Next(TrapArt.Stake(look, false), 52);
            for (int look = 0; look < 3; look++) Next(TrapArt.Stake(look, true), 52);
            // Stood in rows: across, up and aslant.
            void Line(int x, int y, float dx, float dy, int count, System.Func<int, PixelImage> one)
            {
                var order = new List<int>();
                for (int i = 0; i < count; i++) order.Add(i);
                order.Sort((a, b) => (dy * a).CompareTo(dy * b));
                foreach (int i in order) { var image = one(i); Put(image, x + (int)(dx * i) - image.Width / 2, y + (int)(dy * i)); }
            }
            Line(14, 90, 9.6f, 0, 5, i => TrapArt.CoverPile(i, 0, false));
            Line(80, 72, 0, 9.6f, 5, i => TrapArt.CoverPile(i, 0, true));
            Line(104, 80, 7, 7, 5, i => TrapArt.CoverPile(i, 1, false));
            Line(14, 130, 8, 0, 9, i => TrapArt.Stake(i, false));
            Line(110, 146, 6, -4, 9, i => TrapArt.Stake(i, true));
            Line(180, 80, 0, 8, 8, i => TrapArt.Stake(i, false));
            Put(HeroArt.Figure(HeroArt.Draw(Look.Down, HeroMove.Stand, 0, HeroGear.None, Rgba.Hex("#C08A52"))), 190, 60);

            Png.Save(SkillFxPreview.Scaled(sheet, 4), Path.Combine(folder, "traps.png"));
            System.Console.WriteLine($"w3: {Path.Combine(folder, "traps.png")}");
            return 0;
        }
    }
}

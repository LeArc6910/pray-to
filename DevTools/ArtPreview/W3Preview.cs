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
            W3AlchemistPreview.Write(folder, floor);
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
            Turrets(folder, floor);
            return 0;
        }

        // The artillerist's guns (out/w3/turrets.png): a row for each kind through its sixteen ways, then each folding open,
        // thrown back as it fires, fed, supplied and with its forks, and all five stood about a hero for size.
        static void Turrets(string folder, PixelImage floor)
        {
            const int Wide = 1000;
            var sheet = new PixelImage(Wide, 640);
            for (int y = 0; y < sheet.Height; y++)
                for (int x = 0; x < sheet.Width; x++) sheet[x, y] = floor[x % floor.Width, y % floor.Height];
            void Put(PixelImage image, int x, int y, int footX, int footY)
            {
                for (int iy = 0; iy < image.Height; iy++)
                    for (int ix = 0; ix < image.Width; ix++)
                        if (image[ix, iy].A > 0 && sheet.Inside(x - footX + ix, y - footY + iy)) sheet.Blend(x - footX + ix, y - footY + iy, image[ix, iy]);
            }
            void Gun(int kind, int x, int y, int turn, int recoil = 0, int open = 3, int look = 0, int fed = 0, bool supplied = false)
            {
                var (_, _, fx, fy) = TurretArt.Frame(kind);
                Put(TurretArt.Draw(kind, turn, recoil, open, look, fed, supplied), x, y, fx, fy);
            }
            int row = 36;
            foreach (int kind in new[] { TurretArt.Gun, TurretArt.Mortar, TurretArt.Scatter, TurretArt.Small })
            {
                for (int turn = 0; turn < TurretArt.Turns; turn++) Gun(kind, 30 + turn * 58, row, turn);
                row += 46;
                int at = 30;
                for (int open = 0; open < 3; open++, at += 50) Gun(kind, at, row, 0, open: open);
                for (int recoil = 0; recoil < 3; recoil++, at += 50) Gun(kind, at, row, 0, recoil);
                for (int recoil = 0; recoil < 3; recoil++, at += 50) Gun(kind, at, row, 13, recoil);
                Gun(kind, at, row, 0, fed: 1);
                Gun(kind, at + 50, row, 0, fed: 2, supplied: true);
                at += 100;
                if (kind != TurretArt.Small)
                    for (int look = 1; look < 4; look++)
                    {
                        Gun(kind, at, row, 1, look: look);
                        Gun(kind, at + 54, row, 13, look: look);
                        at += 108;
                    }
                row += 48;
            }
            row += 20;
            for (int turn = 0; turn < TurretArt.Turns; turn += 2) Gun(TurretArt.Siege, 56 + turn / 2 * 108, row, turn);
            row += 96;
            for (int open = 0; open < 3; open++) Gun(TurretArt.Siege, 56 + open * 100, row, 1, open: open);
            for (int recoil = 0; recoil < 3; recoil++) Gun(TurretArt.Siege, 366 + recoil * 108, row, 1, recoil, fed: recoil == 2 ? 1 : 0);
            for (int i = 0; i < 4; i++)
            {
                Put(TurretArt.Crate(false, i, i), 30 + i * 44, row + 48, TurretArt.CrateX, TurretArt.CrateY);
                Put(TurretArt.Crate(true, i, i), 220 + i * 44, row + 48, TurretArt.CrateX, TurretArt.CrateY);
            }
            // Beside a hero.
            var hero = HeroArt.Figure(HeroArt.Draw(Look.Down, HeroMove.Stand, 0, HeroGear.None, Rgba.Hex("#C08A52")));
            Put(hero, 740, row, hero.Width / 2, hero.Height - 1);
            Gun(TurretArt.Gun, 775, row, 0);
            Gun(TurretArt.Mortar, 812, row, 2);
            Gun(TurretArt.Scatter, 775, row + 32, 14);
            Gun(TurretArt.Small, 735, row + 32, 11);
            Gun(TurretArt.Siege, 890, row, 15);
            Png.Save(SkillFxPreview.Scaled(sheet, 2), Path.Combine(folder, "turrets.png"));
            System.Console.WriteLine($"w3: {Path.Combine(folder, "turrets.png")}");
        }
    }
}

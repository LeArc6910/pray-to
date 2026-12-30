using System.IO;

namespace Game.Client
{
    // The alchemist's bottles and pools (out/w3/flasks.png): every bottle as it turns, every pool as it spreads, lies and
    // dries (a row each), pools laid over one another with a hero among them, and the great circle.
    static class W3AlchemistPreview
    {
        public static int Write(string folder, PixelImage floor)
        {
            Directory.CreateDirectory(folder);
            var sheet = new PixelImage(880, 640);
            for (int y = 0; y < sheet.Height; y++)
                for (int x = 0; x < sheet.Width; x++) sheet[x, y] = floor[x % floor.Width, y % floor.Height];
            void Put(PixelImage image, int cx, int cy)
            {
                for (int y = 0; y < image.Height; y++)
                    for (int x = 0; x < image.Width; x++)
                    {
                        int sx = cx - image.Width / 2 + x, sy = cy - image.Height / 2 + y;
                        if (image[x, y].A > 0 && sheet.Inside(sx, sy)) sheet.Blend(sx, sy, image[x, y]);
                    }
            }
            for (int kind = 0; kind < FlaskArt.Bottles; kind++)
                for (int turn = 0; turn < FlaskArt.Turns; turn++) Put(FlaskArt.Bottle(kind, turn), 12 + turn * 22 + kind % 3 * 190, 14 + kind / 3 * 24);
            int[] looks = { 0, 1, 2, 3, 4, 6, 8, 10, 12, 13, 14, 15 };
            for (int kind = 0; kind < 5; kind++)
                for (int i = 0; i < looks.Length; i++) Put(FlaskArt.Pool(kind, 35, looks[i]), 38 + i * 73, 122 + kind * 74);
            var hero = HeroArt.Figure(HeroArt.Draw(Look.Down, HeroMove.Stand, 0, HeroGear.None, Rgba.Hex("#C08A52")));
            Put(FlaskArt.Pool(FlaskArt.Heal, 35, 5), 620, 25);
            Put(FlaskArt.Pool(FlaskArt.Power, 35, 5), 660, 40);
            Put(FlaskArt.Pool(FlaskArt.Guard, 35, 5), 700, 25);
            Put(FlaskArt.Pool(FlaskArt.Haste, 35, 5), 740, 45);
            Put(FlaskArt.Pool(FlaskArt.Acid, 24, 5), 780, 25);
            Put(hero, 660, 40);
            for (int i = 0; i < 4; i++) Put(FlaskArt.Pool(FlaskArt.Grand, 88, i == 0 ? 1 : i == 1 ? 4 : i == 2 ? 8 : 13), 95 + i * 185, 548);
            Put(hero, 280, 548);
            Png.Save(SkillFxPreview.Scaled(sheet, 2), Path.Combine(folder, "flasks.png"));
            System.Console.WriteLine($"w3: {Path.Combine(folder, "flasks.png")}");
            return 0;
        }
    }
}

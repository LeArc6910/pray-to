using System.IO;

namespace Game.Client
{
    // The necromancer's bodies on one sheet (out/w2/necromancer.png): the skeleton soldier's and the skeleton mage's
    // two steps beside the spirit they used to borrow and a slime for size, and the three bone piles a corpse lies as.
    static partial class W2Preview
    {
        public static void WriteNecromancer(string folder, PixelImage floor)
        {
            Directory.CreateDirectory(folder);
            const int scale = 6;
            var sheet = new PixelImage(132, 56);
            for (int ty = 0; ty < sheet.Height; ty++)
                for (int tx = 0; tx < sheet.Width; tx++)
                    sheet[tx, ty] = floor[tx % floor.Width, ty % floor.Height];

            void Put(PixelImage image, int x, int bottom)
            {
                int top = bottom - image.Height;
                for (int iy = 0; iy < image.Height; iy++)
                    for (int ix = 0; ix < image.Width; ix++)
                        if (image[ix, iy].A > 0 && sheet.Inside(x + ix, top + iy)) sheet.Blend(x + ix, top + iy, image[ix, iy]);
            }

            var bone = CreatureArt.MinionColor("raise_skeleton", Rgba.Hex("#FFFFFF"));
            for (int f = 0; f < 2; f++) Put(CreatureArt.Minion("raise_skeleton", bone, f), 4 + f * 18, 24);
            for (int f = 0; f < 2; f++) Put(CreatureArt.Minion("skeleton_mage", bone, f), 44 + f * 18, 24);
            Put(CreatureArt.Minion(null, bone, 0), 84, 24);
            Put(CreatureArt.Monster("slime", Rgba.Hex("#6CC860"), 0), 100, 24);
            for (int look = 0; look < CreatureArt.CorpseLooks; look++) Put(CreatureArt.Corpse(look), 4 + look * 22, 48);
            Put(CreatureArt.Minion("army_of_dead", bone, 0), 76, 50);
            Put(CreatureArt.Corpse(0), 96, 50);

            Png.Save(SkillFxPreview.Scaled(sheet, scale), Path.Combine(folder, "necromancer.png"));
            System.Console.WriteLine($"w2: {Path.Combine(folder, "necromancer.png")}");
        }
    }
}

using System;
using System.IO;

namespace Game.Client
{
    // The red dragon (EB8, RedDragonArt): at rest from eight sides (dragon_look.png).
    static partial class Motions
    {
        public static bool RedDragon(string folder, string only)
        {
            Directory.CreateDirectory(folder);
            if (only == null || only == "look") DragonLooks(folder);
            return true;
        }

        static readonly float[] DragonSides = { -90, -45, 0, 45, 90, 135, 180, -135 };

        static void DragonLooks(string folder)
        {
            var sheet = new PixelImage(RedDragonArt.Width * 4, RedDragonArt.Height * 2);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, new Rgba(92, 96, 104));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 8; i++) sheet.Draw(RedDragonArt.Draw(DragonPose.Stand(), DragonSides[i] * MathF.PI / 180, DragonLook.Whole), i % 4 * RedDragonArt.Width, (1 - i / 4) * RedDragonArt.Height);
            Console.WriteLine("dragon: " + watch.ElapsedMilliseconds / 8 + " ms a picture");
            Png.Save(sheet, Path.Combine(folder, "dragon_look.png"));
            sheet.Fill(0, 0, sheet.Width, sheet.Height, new Rgba(92, 96, 104));
            // Its parts broken one after another, and all laid bare; its fire gathered.
            var looks = new[] { new DragonLook { Broken = 0x1FF, Lit = -1 }, new DragonLook { Broken = 0x3FF, Bared = 0x200, Lit = -1 }, new DragonLook { Heat = 1, Fire = 1 }, new DragonLook { Bared = 0x3FF, Lit = -1 } };
            for (int i = 0; i < 8; i++) sheet.Draw(RedDragonArt.Draw(DragonPose.Stand(), (i < 4 ? -45 : 10) * MathF.PI / 180, looks[i % 4]), i % 4 * RedDragonArt.Width, (1 - i / 4) * RedDragonArt.Height);
            Png.Save(sheet, Path.Combine(folder, "dragon_parts.png"));
        }
    }
}

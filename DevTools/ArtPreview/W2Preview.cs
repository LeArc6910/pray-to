using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // --only w2 (2026-12-03, Docs/ClassW2/README.md "남은 것"): the W2 classes' pictures for looking at while drawing
    // them. out/w2/icons.png has each class's thirteen icons in a row at six times; the other sheets are written by
    // the parts below.
    static partial class W2Preview
    {
        public static readonly string[] Classes = { "rogue", "samurai", "necromancer", "druid" };

        public static bool Write(string folder, PixelImage floor, ClassData classes)
        {
            Directory.CreateDirectory(folder);
            const int scale = 6, gap = 2;
            var rows = Classes.Select(id => classes.Find(id)).Where(c => c != null).ToList();
            int columns = rows.Max(c => c.Skills.Count);
            var sheet = new PixelImage(gap + columns * (SkillArt.Size + gap), gap + rows.Count * (SkillArt.Size + gap));
            sheet.Fill(0, 0, sheet.Width, sheet.Height, Rgba.Hex("#2A2622"));
            for (int row = 0; row < rows.Count; row++)
                for (int column = 0; column < rows[row].Skills.Count; column++)
                    sheet.Draw(SkillArt.Icon(rows[row].Skills[column]), gap + column * (SkillArt.Size + gap), gap + row * (SkillArt.Size + gap));
            Png.Save(SkillFxPreview.Scaled(sheet, scale), Path.Combine(folder, "icons.png"));
            Png.Save(sheet, Path.Combine(folder, "icons_1x.png"));
            System.Console.WriteLine($"w2: {Path.Combine(folder, "icons.png")}");
            return WriteMore(folder, floor, classes);
        }

        static bool WriteMore(string folder, PixelImage floor, ClassData classes)
        {
            WriteNecromancer(folder, floor);
            WriteDruid(folder, floor);
            return true;
        }
    }
}

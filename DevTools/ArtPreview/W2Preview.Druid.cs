using System.IO;
using Game.Core;

namespace Game.Client
{
    // The druid's form bodies on one sheet over the floor (Docs/ClassW2/druid.md "그림"): a person beside the wolf,
    // the bear, the treant and the dragon, a row for each way they face (side, front, back) with both steps, and a
    // last row with the ranger's wild wolf beside the druid's for telling them apart. out/w2/druid_forms.png.
    static partial class W2Preview
    {
        public static void WriteDruid(string folder, PixelImage floor)
        {
            const int Scale = 5;
            Directory.CreateDirectory(folder);
            var sheet = new PixelImage(250, 150);
            for (int ty = 0; ty < sheet.Height; ty++)
                for (int tx = 0; tx < sheet.Width; tx++)
                    sheet[tx, ty] = floor[tx % floor.Width, ty % floor.Height];

            void Put(PixelImage image, int x, int feet)
            {
                int top = feet - image.Height;
                for (int iy = 0; iy < image.Height; iy++)
                    for (int ix = 0; ix < image.Width; ix++)
                        if (image[ix, iy].A > 0 && sheet.Inside(x + ix, top + iy)) sheet.Blend(x + ix, top + iy, image[ix, iy]);
            }

            var tunic = Rgba.Hex("#4E9A46");
            int row = 0;
            foreach (var look in new[] { Look.Side, Look.Down, Look.Up })
            {
                int feet = 34 + row * 36;
                Put(HeroArt.Figure(HeroArt.Draw(look, HeroMove.Stand, 0, HeroGear.None, tunic)), 4, feet);
                int x = 26;
                for (int form = DruidForms.Wolf; form <= DruidForms.Dragon; form++)
                {
                    for (int step = 0; step < DruidFormArt.Steps; step++)
                    {
                        var body = DruidFormArt.Draw(form, look, step);
                        Put(body, x, feet);
                        x += body.Width + 3;
                    }
                }
                row++;
            }

            // The druid's wolf beside the ranger's wild one, and a slime for scale.
            int last = 34 + row * 36;
            Put(DruidFormArt.Draw(DruidForms.Wolf, Look.Side, 0), 4, last);
            Put(CreatureArt.Minion("beast_call", Rgba.Hex("#A8744A"), 0), 34, last);
            Put(CreatureArt.Monster("slime", Rgba.Hex("#6CC860"), 0), 56, last);
            Put(DruidFormArt.Draw(DruidForms.Wolf, Look.Side, 0).FlippedX(), 80, last);
            Put(DruidFormArt.Draw(DruidForms.Bear, Look.Side, 0).FlippedX(), 106, last);
            Put(DruidFormArt.Draw(DruidForms.Treant, Look.Side, 0).FlippedX(), 134, last);
            Put(DruidFormArt.Draw(DruidForms.Dragon, Look.Side, 0).FlippedX(), 162, last);

            string path = Path.Combine(folder, "druid_forms.png");
            Png.Save(SkillFxPreview.Scaled(sheet, Scale), path);
            System.Console.WriteLine($"w2 druid: {path}");
        }
    }
}

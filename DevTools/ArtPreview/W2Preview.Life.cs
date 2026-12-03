using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The life skills' icons (Docs/LifeSkills.md, 2026-12-03): out/<folder>/life.png has a row for each skill, its own
    // icon and then its five passives', at six times; life_1x.png is the same at the size the game draws from.
    // False when a skill or passive in the sheet has no picture of its own or two look the same.
    static partial class W2Preview
    {
        public static bool WriteLife(string folder, LifeSkillData life)
        {
            Directory.CreateDirectory(folder);
            const int scale = 6, gap = 2;
            bool fine = true;
            int columns = 1 + life.Skills.Max(s => s.Passives.Count);
            var sheet = new PixelImage(gap + columns * (SkillArt.Size + gap), gap + life.Skills.Count * (SkillArt.Size + gap));
            sheet.Fill(0, 0, sheet.Width, sheet.Height, Rgba.Hex("#2A2622"));
            var seen = new Dictionary<string, string>();
            for (int row = 0; row < life.Skills.Count; row++)
            {
                var skill = life.Skills[row];
                var ids = new[] { skill.Id }.Concat(skill.Passives.Select(p => p.Id)).ToList();
                for (int column = 0; column < ids.Count; column++)
                {
                    string id = ids[column];
                    var icon = SkillArt.Life(skill.Skill, id);
                    if (!SkillArt.HasLifePicture(id))
                    {
                        System.Console.Error.WriteLine($"life {id}: no picture of its own in SkillArt");
                        fine = false;
                    }
                    // The picture alone (the tile's colour apart), so the same drawing under two skills is caught too.
                    var blank = SkillArt.Life(skill.Skill, "");
                    string key = string.Concat(Enumerable.Range(0, icon.Width * icon.Height).Select(i =>
                    {
                        var dot = icon[i % icon.Width, i / icon.Width];
                        var under = blank[i % icon.Width, i / icon.Width];
                        return dot.R == under.R && dot.G == under.G && dot.B == under.B ? "." : dot.R.ToString("X2") + dot.G.ToString("X2");
                    }));
                    string whole = string.Concat(Enumerable.Range(0, icon.Width * icon.Height).Select(i => icon[i % icon.Width, i / icon.Width].R.ToString("X2")));
                    foreach (string k in new[] { key, whole })
                    {
                        if (seen.TryGetValue(k, out string same) && same != id)
                        {
                            System.Console.Error.WriteLine($"life {id}: looks the same as {same}");
                            fine = false;
                        }
                        seen[k] = id;
                    }
                    sheet.Draw(icon, gap + column * (SkillArt.Size + gap), gap + row * (SkillArt.Size + gap));
                }
            }
            Png.Save(SkillFxPreview.Scaled(sheet, scale), Path.Combine(folder, "life.png"));
            Png.Save(sheet, Path.Combine(folder, "life_1x.png"));
            System.Console.WriteLine($"life: {Path.Combine(folder, "life.png")}");
            return fine;
        }
    }
}

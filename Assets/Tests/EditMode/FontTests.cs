using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Every letter the sheets and the rules' texts show is in the game's font: one that is not draws as an empty box.
    public class FontTests
    {
        const string Font = "Assets/_Project/Resources/Fonts/Galmuri11Bold-Game.ttf";

        [Test]
        public void TheFontHasEveryLetterTheSheetsShow()
        {
            var font = File.ReadAllBytes(RepoFile.Find(Font));
            // A clone without the large files has a note of a few lines in its place. The test run on GitHub fetches the font.
            if (font.Length < 1000) Assert.Ignore("the font is not here: git lfs pull --include " + Font);
            var letters = Letters(font);
            Assert.Greater(letters.Count, 2000);
            Assert.IsTrue(letters.Contains('가') && letters.Contains('◆') && !letters.Contains('★'));
            string data = Path.GetDirectoryName(Path.GetDirectoryName(RepoFile.Find("Assets/_Project/Data/Loot/" + LootSheets.BasesFile)));
            var missing = new List<string>();
            foreach (var file in Directory.GetFiles(data, "*.csv", SearchOption.AllDirectories).OrderBy(f => f))
            {
                int number = 0;
                foreach (var line in File.ReadLines(file))
                {
                    number++;
                    if (line.StartsWith("#")) continue;
                    foreach (char c in line.Where(c => c >= ' ' && c != '\uFEFF' && !letters.Contains(c)).Distinct()) missing.Add($"{Path.GetFileName(file)}:{number} '{c}'");
                }
            }
            foreach (var change in SkillForkRules.AllTexts) foreach (char c in change.Where(c => c >= ' ' && !letters.Contains(c)).Distinct()) missing.Add($"SkillForks '{change}' '{c}'");
            CollectionAssert.IsEmpty(missing);
        }

        // The characters of a TrueType font's cmap (formats 4 and 12).
        static HashSet<int> Letters(byte[] font)
        {
            int U16(int at) => font[at] << 8 | font[at + 1];
            int U32(int at) => U16(at) << 16 | U16(at + 2);
            var letters = new HashSet<int>();
            int cmap = -1;
            for (int i = 0; i < U16(4); i++)
                if (Encoding.ASCII.GetString(font, 12 + i * 16, 4) == "cmap") cmap = U32(12 + i * 16 + 8);
            Assert.GreaterOrEqual(cmap, 0);
            for (int i = 0; i < U16(cmap + 2); i++)
            {
                int table = cmap + U32(cmap + 4 + i * 8 + 4);
                if (U16(table) == 4)
                {
                    int segments = U16(table + 6) / 2, ends = table + 14, starts = ends + segments * 2 + 2, deltas = starts + segments * 2, offsets = deltas + segments * 2;
                    for (int s = 0; s < segments; s++)
                    {
                        int start = U16(starts + s * 2), end = U16(ends + s * 2), delta = U16(deltas + s * 2), offset = U16(offsets + s * 2);
                        for (int c = start; c <= end && c < 0xFFFF; c++)
                        {
                            int glyph = offset == 0 ? c + delta & 0xFFFF : U16(offsets + s * 2 + offset + (c - start) * 2);
                            if (glyph != 0) letters.Add(c);
                        }
                    }
                }
                else if (U16(table) == 12)
                {
                    for (int g = 0; g < U32(table + 12); g++)
                        for (int c = U32(table + 16 + g * 12); c <= U32(table + 20 + g * 12); c++) letters.Add(c);
                }
            }
            return letters;
        }
    }
}

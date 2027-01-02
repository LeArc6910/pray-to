using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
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
            var letters = FontLetters();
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

        // In the code but not drawn with the font: the names of languages the string sheet has no column for yet, which
        // need a font of their own (Docs/Strings.md), the last Hangul syllable as the end of a range, a file's first mark.
        static readonly Dictionary<string, string> NotDrawn = new Dictionary<string, string>
        {
            ["Strings.cs"] = "简体中文日本語",
            ["Codex.cs"] = "\uD7A3",
            ["World.Gates.cs"] = "\uD7A3",
            ["CsvTable.cs"] = "\uFEFF",
        };

        // The screens' own words are in the code. Outside comments and quotes it is plain ASCII, so whole lines are read.
        [Test]
        public void TheFontHasEveryLetterTheCodeShows()
        {
            var letters = FontLetters();
            string scripts = Path.Combine(Path.GetDirectoryName(RepoFile.Find("VERSION")), "Assets/_Project/Scripts");
            var missing = new List<string>();
            foreach (var file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories).OrderBy(f => f))
            {
                if (file.Replace('\\', '/').Contains("/Editor/")) continue;
                string name = Path.GetFileName(file);
                NotDrawn.TryGetValue(name, out string allowed);
                int number = 0;
                foreach (var line in File.ReadLines(file))
                {
                    number++;
                    foreach (char c in Shown(line).Where(c => c >= ' ' && !letters.Contains(c) && (allowed == null || allowed.IndexOf(c) < 0)).Distinct())
                        missing.Add($"{name}:{number} '{c}'");
                }
            }
            CollectionAssert.IsEmpty(missing);
        }

        [Test]
        public void ACommentIsNotShownAndAnEscapeIs()
        {
            Assert.AreEqual("T(\"\u2605\"); ", Shown("T(\"\\u2605\"); // \u2212"));
            Assert.AreEqual("\"https://a\" + \"\u2605\"", Shown("\"https://a\" + \"\u2605\""));
        }

        // The line without its comment (the // of an address follows a colon) and with its \u escapes read.
        static string Shown(string line) => Regex.Replace(Regex.Replace(line, @"(?<!:)//.*$", ""), @"\\u([0-9a-fA-F]{4})",
            m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());

        static HashSet<int> FontLetters()
        {
            var font = File.ReadAllBytes(RepoFile.Find(Font));
            // A clone without the large files has a note of a few lines in its place. The test run on GitHub fetches the font.
            if (font.Length < 1000) Assert.Ignore("the font is not here: git lfs pull --include " + Font);
            return Letters(font);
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

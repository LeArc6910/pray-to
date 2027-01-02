using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Every character of the game's text is in its pixel font (Galmuri11Bold-Game.ttf): one that is not draws as an
    // empty box. The font is in Git LFS and CI checks out without it, so the text is held against the list that
    // make-pixel-font.py writes beside itself, and the list against the font wherever the font is.
    public class FontCharacterTests
    {
        const string ListPath = "DevTools/Fonts/pixel-font-characters.txt";
        const string FontPath = "Assets/_Project/Resources/Fonts/Galmuri11Bold-Game.ttf";

        // In the code but not drawn with the font, by file.
        static readonly Dictionary<string, string> NotDrawn = new Dictionary<string, string>
        {
            // The names of languages the string sheet has no column for yet; they need a font of their own (Docs/Strings.md).
            ["Strings.cs"] = "简体中文日本語",
            // The last Hangul syllable, the end of a range.
            ["Codex.cs"] = "\uD7A3",
            ["World.Gates.cs"] = "\uD7A3",
            // The mark at the start of a file.
            ["CsvTable.cs"] = "\uFEFF",
        };

        static string Root => Path.GetDirectoryName(RepoFile.Find("VERSION"));

        static HashSet<int> Listed()
        {
            var codes = new HashSet<int>();
            foreach (string line in File.ReadAllLines(RepoFile.Find(ListPath)))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                var ends = line.Split('-').Select(x => int.Parse(x, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
                for (int code = ends[0]; code <= ends[1]; code++) codes.Add(code);
            }
            return codes;
        }

        [Test]
        public void TheSheetsUseOnlyCharactersTheFontHas()
        {
            var font = Listed();
            var missing = new List<string>();
            foreach (string path in Directory.GetFiles(Path.Combine(Root, "Assets/_Project/Data"), "*.csv", SearchOption.AllDirectories))
            {
                int number = 0;
                foreach (string line in File.ReadAllLines(path))
                {
                    number++;
                    if (!line.StartsWith("#")) Check(line, path, number, font, missing);
                }
            }
            AssertNone(missing);
        }

        [Test]
        public void TheCodesTextUsesOnlyCharactersTheFontHas()
        {
            var font = Listed();
            var missing = new List<string>();
            foreach (string path in Directory.GetFiles(Path.Combine(Root, "Assets/_Project/Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                if (path.Replace('\\', '/').Contains("/Editor/")) continue;
                int number = 0;
                foreach (string line in File.ReadAllLines(path))
                {
                    number++;
                    Check(Spoken(line), path, number, font, missing);
                }
            }
            AssertNone(missing);
        }

        // A list left behind by a new font would let a missing character through.
        [Test]
        public void TheListIsTheFontsOwn()
        {
            byte[] font = File.ReadAllBytes(RepoFile.Find(FontPath));
            if (font.Length < 1000) Assert.Ignore("The font is a Git LFS pointer here (git lfs pull).");
            CollectionAssert.AreEquivalent(Characters(font), Listed(), $"Run make-pixel-font.py again: it writes {ListPath}.");
        }

        [Test]
        public void TheCheckSeesTextAndNotComments()
        {
            Assert.AreEqual("T(\"\u2212\"); ", Spoken("T(\"\\u2212\"); // \u2212"));
            Assert.AreEqual("\"https://a\" + \"\u2212\"", Spoken("\"https://a\" + \"\u2212\""));
            var missing = new List<string>();
            Check("방어도 \u221230%", "skills.csv", 7, Listed(), missing);
            Assert.AreEqual(1, missing.Count);
            StringAssert.Contains("skills.csv:7", missing[0]);
        }

        // The line without its comment, its \u escapes read. What is left outside quotes is plain ASCII, so the
        // strings need no finding of their own. The // of an address follows a colon and starts no comment.
        static string Spoken(string line)
        {
            string code = Regex.Replace(line, @"(?<!:)//.*$", "");
            return Regex.Replace(code, @"\\u([0-9a-fA-F]{4})", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
        }

        static void Check(string text, string path, int line, HashSet<int> font, List<string> missing)
        {
            string file = Path.GetFileName(path);
            NotDrawn.TryGetValue(file, out string allowed);
            for (int i = 0; i < text.Length; i++)
            {
                int code = char.IsSurrogatePair(text, i) ? char.ConvertToUtf32(text, i++) : text[i];
                if (code < 0x20 || font.Contains(code) || (allowed != null && code < 0x10000 && allowed.IndexOf((char)code) >= 0)) continue;
                missing.Add($"{file}:{line} '{char.ConvertFromUtf32(code)}' U+{code:X4}");
            }
        }

        static void AssertNone(List<string> missing) => Assert.IsEmpty(missing,
            "Not in the game's font, drawn as an empty box. Use a character it has (- for a minus), or make the font again (DevTools/Fonts):\n"
            + string.Join("\n", missing.Take(40)));

        // The characters a TrueType font maps to a glyph, from its format 4 table (the basic plane, all Galmuri has).
        static HashSet<int> Characters(byte[] font)
        {
            int U16(int at) => (font[at] << 8) | font[at + 1];
            int U32(int at) => (U16(at) << 16) | U16(at + 2);
            int cmap = -1;
            for (int i = 0; i < U16(4); i++)
            {
                int entry = 12 + i * 16;
                if (System.Text.Encoding.ASCII.GetString(font, entry, 4) == "cmap") cmap = U32(entry + 8);
            }
            Assert.Greater(cmap, 0, "The font has no cmap table.");
            int table = -1;
            for (int i = 0; i < U16(cmap + 2); i++)
            {
                int at = cmap + U32(cmap + 4 + i * 8 + 4);
                if (U16(at) == 4) table = at;
            }
            Assert.Greater(table, 0, "The font has no format 4 character table.");

            var codes = new HashSet<int>();
            int size = U16(table + 6); // twice the segments
            int ends = table + 14, starts = ends + size + 2, deltas = starts + size, offsets = deltas + size;
            for (int s = 0; s < size; s += 2)
            {
                int offset = U16(offsets + s);
                for (int code = U16(starts + s); code <= U16(ends + s) && code != 0xFFFF; code++)
                {
                    int glyph = offset == 0 ? code : U16(offsets + s + offset + 2 * (code - U16(starts + s)));
                    if (offset == 0 || glyph != 0) glyph = (glyph + U16(deltas + s)) & 0xFFFF;
                    if (glyph != 0) codes.Add(code);
                }
            }
            return codes;
        }
    }
}

using System;
using System.IO;
using System.Linq;

namespace Game.Client
{
    // The finishers' names in the letters they are painted in (Client/Art/FinisherLetters.cs, Docs/BossUltimate.md 3):
    // every name in boss_attacks.csv, or the names given, each in the three hands, in one line and in two. For choosing
    // a hand and for seeing how a new name sits; how a boss paints its own is seen in the film (PatternStage).
    static class LettersPreview
    {
        public static bool Write(string folder, string[] names)
        {
            string assets = Path.Combine(folder, "..", "..", "..", "Assets", "_Project");
            FinisherLetters.Read = style => File.ReadAllBytes(Path.Combine(assets, "Resources", "Letters", style + ".bytes"));
            if (names.Length == 0)
            {
                var lines = File.ReadAllLines(Path.Combine(assets, "Data", "Bosses", "boss_attacks.csv")).Select(line => line.Split(',')).ToArray();
                int warn = Array.IndexOf(lines[0], "warn");
                names = lines.Where(cells => warn > 0 && cells.Length > warn && cells[warn] == "strong").Select(cells => cells[2].Trim()).Distinct().ToArray();
            }
            var hands = (LetterStyle[])Enum.GetValues(typeof(LetterStyle));
            var fills = new[] { Ramp.Of("#E8E2F4"), Ramp.Of("#F0A048"), Ramp.Of("#F4DC8C") };
            var rows = names.Select(name => hands.SelectMany((hand, i) => new[] { 1, 2 }.Where(n => FinisherLetters.Lines(name, n).Length == n)
                .Select(n => FinisherLetters.Plain(FinisherLetters.Lay(name, hand, n, 8, 6), fills[i], new Rgba(20, 10, 24)))).ToArray()).ToArray();
            var sheet = new PixelImage(rows.Max(row => row.Sum(image => image.Width)), rows.Sum(row => row.Max(image => image.Height)));
            sheet.Fill(0, 0, sheet.Width, sheet.Height, new Rgba(52, 46, 66));
            int y = 0;
            foreach (var row in rows)
            {
                int x = 0;
                foreach (var image in row)
                {
                    sheet.Draw(image, x, y);
                    x += image.Width;
                }
                y += row.Max(image => image.Height);
            }
            Directory.CreateDirectory(folder);
            Png.Save(sheet, Path.Combine(folder, "letters.png"));
            bool whole = true;
            foreach (string name in names)
                foreach (var hand in hands)
                {
                    string lacks = new string(name.Where(letter => !FinisherLetters.Has(hand, letter)).ToArray());
                    if (lacks.Length == 0) continue;
                    whole = false;
                    Console.WriteLine($"{name}: {hand} has no {lacks}");
                }
            Console.WriteLine($"Wrote letters.png, {names.Length} names");
            return whole;
        }
    }
}

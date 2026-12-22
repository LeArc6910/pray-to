using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Client
{
    // The endings for a person to look at and hear (--only endings, EB7): each scene's picture four times its size, all of
    // them on one sheet, the old king of the watchers from every side and with every expression, and the four tunes with
    // how loud each is (level.txt). Fails if a scene has no picture of its own.
    static class EndingPreview
    {
        public static bool Write(string folder)
        {
            Directory.CreateDirectory(folder);
            bool well = true;
            var sheet = new PixelImage(EndingArt.Width * 2 + 4, (EndingArt.Height + 4) * 3);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, Rgba.Hex("#14121C"));
            for (int i = 0; i < EndingArt.Scenes.Length; i++)
            {
                string name = EndingArt.Scenes[i];
                var scene = EndingArt.Scene(name);
                if (scene.Width != EndingArt.Width || scene.Height != EndingArt.Height || name != "gate" && scene == EndingArt.Scene("gate"))
                {
                    Console.Error.WriteLine($"The ending scene '{name}' has no picture of its own.");
                    well = false;
                }
                Png.Save(SkillFxPreview.Scaled(scene, 4), Path.Combine(folder, name + ".png"));
                sheet.Draw(scene, i % 2 * (EndingArt.Width + 4), i / 2 * (EndingArt.Height + 4));
            }
            Png.Save(SkillFxPreview.Scaled(sheet, 3), Path.Combine(folder, "scenes.png"));

            var color = Rgba.Hex("#6A5AA0");
            var king = new PixelImage(260, 84);
            king.Fill(0, 0, king.Width, king.Height, Rgba.Hex("#5A6A58"));
            int x = 4;
            foreach (var view in new[] { PersonView.Front, PersonView.Side, PersonView.Back })
                for (int step = 0; step < 3; step++, x += 19) king.Draw(PeopleArt.Look("king", color, 0, view, step), x, 4);
            x = 4;
            foreach (var expression in PortraitArt.Expressions)
            {
                var face = PortraitArt.Of("old_king_voice", "king", color, expression);
                king.Draw(face, x, king.Height - face.Height);
                x += face.Width + 1;
            }
            Png.Save(SkillFxPreview.Scaled(king, 4), Path.Combine(folder, "king.png"));

            var levels = new List<string>();
            foreach (var tune in new[] { Tune.EndingDawn, Tune.EndingKing, Tune.EndingBlade, Tune.EndingIron })
            {
                var samples = MusicArt.Make(tune);
                string name = tune.ToString().ToLowerInvariant();
                Wav.Save(samples, SoundArt.SampleRate, Path.Combine(folder, name + ".wav"));
                levels.Add(FormattableString.Invariant($"{name}: {samples.Length / (float)SoundArt.SampleRate:0.0}s peak {samples.Max(Math.Abs):0.00} rms {Math.Sqrt(samples.Average(s => (double)s * s)):0.000}"));
            }
            File.WriteAllLines(Path.Combine(folder, "level.txt"), levels);
            foreach (string line in levels) Console.WriteLine(line);
            return well;
        }
    }
}

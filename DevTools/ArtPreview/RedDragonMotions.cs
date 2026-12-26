using System;
using System.Collections.Generic;
using System.Globalization;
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
            foreach (string name in DragonFilms)
            {
                if (only == null || only == "film" || only == name) DragonFilm(folder, name);
            }
            return true;
        }

        static readonly string[] DragonFilms =
        {
            "enter", "idle", "walk", "turn", "roar", "stun", "fall", "dragon_claw", "dragon_tail", "dragon_breath", "star_draw", "dragon_dive",
            "dragon_meteor", "star_chain", "dragon_heart", "star_rain", "red_nova",
        };

        // One thing it does, start to end: strip_<name>.png (pictures of it a little apart) and <name>.gif at the pace of the game, from before and from its side. The blows come from the sheet, told as the game tells them.
        static void DragonFilm(string folder, string name)
        {
            const float step = 1f / 60, shown = 1f / 15;
            var tells = new List<(float Told, string Beat, int Run, float Lands, float Way)>();
            float length = 3;
            foreach (string line in File.ReadLines(FindSheet("Assets/_Project/Data/Bosses/boss_beats.csv")))
            {
                var at = line.Split(',');
                if (at.Length < 20 || at[0] != "red_dragon" || at[1] != name) continue;
                float Number(int i, float or) => at[i].Length == 0 ? or : float.Parse(at[i], CultureInfo.InvariantCulture);
                int again = (int)Number(16, 1);
                for (int run = 0; run < again; run++)
                {
                    float told = Number(4, 0) + run * Number(17, 0);
                    float way = at[3] == "neck" ? Number(9, 0) + run * Number(18, 0) : at[3].StartsWith("maw") ? 20 : at[3] == "wing" ? 90 : at[3] == "cave" ? -90 : at[3] == "choke" ? 50 : 0;
                    tells.Add((told, at[3], run, Number(5, 0), way));
                    length = MathF.Max(length, told + Number(5, 0) + 1.1f);
                }
            }
            var moves = new DragonMotion();
            float walked = 0, turned = 0;
            switch (name)
            {
                case "enter": moves.Begin(DragonMotion.Whole.Asleep, 1); moves.Begin(DragonMotion.Whole.Enter, 4.6f); length = 5.2f; break;
                case "roar": moves.Begin(DragonMotion.Whole.Roar, 1.6f); length = 2.2f; break;
                case "stun": moves.Begin(DragonMotion.Whole.Stun, 5); length = 5.4f; break;
                case "fall": moves.Begin(DragonMotion.Whole.Fall, 4); length = 4.4f; break;
                case "idle": length = 9; break;
                case "walk": walked = 2.6f; length = 2.6f; break;
                case "turn": turned = 80; length = 2.6f; break;
            }
            tells.Sort((a, b) => a.Told.CompareTo(b.Told));
            const int across = 6;
            int w = RedDragonArt.Width, h = RedDragonArt.Height;
            var pictures = new List<PixelImage>();
            var gif = new List<(Rgba[], int)>();
            float yaw = -38, next = 0, still = name == "idle" ? 0.3f : name == "star_rain" || name == "red_nova" ? 0.25f : 0.13f, nextStill = 0;
            int told_ = 0;
            for (float t = 0; t < length; t += step)
            {
                while (told_ < tells.Count && tells[told_].Told <= t)
                {
                    var tell = tells[told_++];
                    moves.Tell(tell.Beat, tell.Run, tell.Lands, tell.Way);
                }
                if ((name == "roar" || name == "stun" || name == "enter") && moves.Doing != DragonMotion.Whole.None && moves.WholeShare >= 1) moves.Begin(DragonMotion.Whole.None, 1);
                moves.Step(step, walked * step, turned * step, 0, walked > 0);
                yaw += turned * step;
                PixelImage Shot(float way)
                {
                    var room = new PixelImage(w, h + 40);
                    room.Fill(0, 0, w, h + 40, new Rgba(92, 96, 104));
                    for (int x = 0; x < w; x += 16) room.Fill(x, h + 40 - RedDragonArt.Floor, 8, 1, new Rgba(70, 74, 82));
                    room.Draw(RedDragonArt.Draw(moves.Pose, way * MathF.PI / 180, new DragonLook { Lit = -1, Fire = moves.Fire, Heat = moves.Heat }), 0, 40 - (int)(moves.High * 10));
                    return room;
                }
                bool film = t + 0.001f >= next, print = t + 0.001f >= nextStill;
                if (!film && !print) continue;
                var fore = Shot(yaw);
                if (film)
                {
                    next += shown;
                    var side = Shot(yaw + 38);
                    var both = new PixelImage(w * 2, h + 40);
                    both.Draw(fore, 0, 0);
                    both.Draw(side, w, 0);
                    gif.Add((Rows(both), 7));
                }
                if (print)
                {
                    nextStill += still;
                    pictures.Add(fore);
                }
            }
            if (pictures.Count % across != 0) while (pictures.Count % across != 0) pictures.Add(new PixelImage(w, h + 40));
            const int cw = 296, ch = 216;
            var sheet = new PixelImage(cw * across, ch * (pictures.Count / across));
            for (int i = 0; i < pictures.Count; i++)
            {
                for (int y = 0; y < ch; y++)
                {
                    for (int x = 0; x < cw; x++) sheet[i % across * cw + x, i / across * ch + y] = pictures[i][x + (w - cw) / 2, y + h + 40 - ch - 52];
                }
            }
            Png.Save(sheet, Path.Combine(folder, "strip_" + name + ".png"));
            Gif.Save(Path.Combine(folder, name + ".gif"), w * 2, h + 40, gif);
        }

        static Rgba[] Rows(PixelImage image)
        {
            var rows = new Rgba[image.Width * image.Height];
            for (int y = 0; y < image.Height; y++) for (int x = 0; x < image.Width; x++) rows[y * image.Width + x] = image[x, y];
            return rows;
        }

        static string FindSheet(string path)
        {
            for (var at = new DirectoryInfo(AppContext.BaseDirectory); at != null; at = at.Parent)
            {
                string full = Path.Combine(at.FullName, path);
                if (File.Exists(full)) return full;
            }
            throw new FileNotFoundException(path);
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

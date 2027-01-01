using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game.Core;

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
            // In front of a page only, not among the rest: a few thousand pictures.
            if (only == "clips") DragonClips(Path.Combine(folder, "clips"));
            return true;
        }

        static readonly string[] DragonFilms =
        {
            "enter", "idle", "walk", "turn", "roar", "stun", "tired", "fall", "dragon_claw", "dragon_tail", "dragon_breath", "star_draw", "dragon_dive",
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
                case "tired": moves.Begin(DragonMotion.Whole.Tired, Game.Core.World.GroggySeconds); length = 4.6f; break;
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
                if ((name == "roar" || name == "stun" || name == "tired" || name == "enter") && moves.Doing != DragonMotion.Whole.None && moves.WholeShare >= 1) moves.Begin(DragonMotion.Whole.None, 1);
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

        // ---- As the game shows it ----

        // What it is doing before and after each, so that how one goes into the next is there to see: it walks up, stands,
        // is told its blows and goes back to its guard. `stun` strikes it down that long after the start.
        static readonly (string Name, float Walks, float Stands, float After, float Stun)[] DragonReels =
        {
            ("enter", 0, 0.6f, 1.2f, 0), ("idle", 0, 9, 0, 0), ("walk", 3.4f, 0.6f, 1.0f, 0), ("turn", 0, 0.6f, 1.2f, 0), ("roar", 0, 0.6f, 1.2f, 0),
            ("stun", 0, 0.6f, 1.2f, 0), ("fall", 0, 0.6f, 0.4f, 0), ("dragon_claw", 0.8f, 0.3f, 1.6f, 0), ("dragon_tail", 0.8f, 0.3f, 1.6f, 0),
            ("dragon_breath", 0.8f, 0.3f, 1.6f, 0), ("star_draw", 0.8f, 0.3f, 1.6f, 0), ("dragon_dive", 0.8f, 0.3f, 1.6f, 0), ("dragon_meteor", 0.8f, 0.3f, 1.6f, 0),
            ("star_chain", 0.8f, 0.3f, 1.6f, 0), ("dragon_heart", 0.8f, 0.3f, 1.6f, 0), ("star_rain", 0.8f, 0.3f, 1.6f, 0), ("red_nova", 0.8f, 0.3f, 1.6f, 0),
            // One cut short by another: struck down with its paw up, and out of the air.
            ("cut_claw", 0.8f, 0, 1.2f, 1.45f), ("cut_rain", 0.8f, 0, 1.2f, 4.0f),
        };

        const float DragonStep = 1f / 60, DragonClip = 1f / 30;

        // Pictures thirty a second, its side and its front next to each other, for a page that sets two states of the code
        // by each other (<name>/<nnn>.png), and when each of its blows is told and lands (<name>.csv).
        static void DragonClips(string folder)
        {
            string wanted = Environment.GetEnvironmentVariable("DRAGON_ROWS");
            foreach (var reel in DragonReels)
            {
                if (!string.IsNullOrEmpty(wanted) && Array.IndexOf(wanted.Split(','), reel.Name) < 0) continue;
                DragonClipOf(folder, reel.Name, reel.Walks, reel.Stands, reel.After, reel.Stun);
            }
        }

        static void DragonClipOf(string folder, string name, float walks, float stands, float after, float stun)
        {
            string into = Path.Combine(folder, name);
            if (Directory.Exists(into)) Directory.Delete(into, true);
            Directory.CreateDirectory(into);
            string blows = name == "cut_claw" ? "dragon_claw" : name == "cut_rain" ? "star_rain" : name;
            var tells = DragonTells(blows, out float last);
            float begins = name == "walk" || name == "idle" ? 0 : walks + stands, does;
            switch (name)
            {
                case "enter": does = 4.6f; break;
                case "roar": does = 1.6f; break;
                case "stun": does = 5; break;
                case "fall": does = 4; break;
                case "idle": case "walk": does = 0; break;
                case "turn": does = 2.25f; break;
                default: does = stun > 0 ? stun - begins + 3 : last; break;
            }
            float length = (tells.Count == 0 ? walks + stands : begins) + does + after;
            var lines = new List<string> { "seconds,beat" };
            if (tells.Count == 0 && does > 0) { lines.Add(FormattableString.Invariant($"{begins:0.000},begin")); lines.Add(FormattableString.Invariant($"{begins + does:0.000},end")); }
            foreach (var tell in tells)
                if (stun == 0 || begins + tell.Told < stun) lines.Add(FormattableString.Invariant($"{begins + tell.Told + tell.Lands:0.000},{tell.Beat}{(tell.Run > 0 ? ":" + tell.Run : "")}"));
            if (stun > 0) lines.Add(FormattableString.Invariant($"{stun:0.000},stun"));

            var moves = new DragonMotion();
            // It has stood there a while already.
            for (int i = 0; i < 90; i++) moves.Step(DragonStep, 0, 0, 0, false);
            if (name == "enter") for (int i = 0; i < 60; i++) { moves.Do(BossState.Dormant, false, 1, 1); moves.Step(DragonStep, 0, 0, 0, false); }
            float yaw = 0, walked = 0, drawn = -1, look = blows == name && tells.Count == 0 ? 0 : 35;
            PixelImage side = null, front = null;
            int told = 0, taken = 0;
            for (int frame = 0; frame * DragonStep < length; frame++)
            {
                float t = frame * DragonStep;
                bool cut = stun > 0 && t >= stun, on = t >= begins && t < begins + does;
                var state = cut ? t < stun + 3 ? BossState.Stun : BossState.Approach
                    : name == "enter" ? t < begins ? BossState.Dormant : on ? BossState.Enter : BossState.Approach
                    : on && name == "roar" ? BossState.Roar : on && name == "stun" ? BossState.Stun : on && tells.Count > 0 ? BossState.Telegraph : BossState.Approach;
                bool falls = name == "fall" && t >= begins;
                if (falls) moves.Begin(DragonMotion.Whole.Fall, 4);
                else moves.Do(state, false, name == "enter" ? 4.6f : 1.6f, cut ? 3 : 5);
                bool landed = false;
                foreach (var tell in tells) landed |= !cut && t >= begins + tell.Told + tell.Lands && t - DragonStep < begins + tell.Told + tell.Lands;
                while (!cut && told < tells.Count && begins + tells[told].Told <= t)
                {
                    var tell = tells[told++];
                    moves.Tell(tell.Beat, tell.Run, tell.Lands, tell.Way);
                }
                bool walking = t < walks;
                float turned = name == "turn" && on ? 80 * DragonStep : 0;
                float gone = walking ? 2.2f * DragonStep : 0;
                walked += gone;
                yaw += turned;
                moves.Step(DragonStep, gone, turned, name == "idle" ? 40 * MathF.Sin(t * 0.7f) : look, walking);
                if (landed || drawn < 0 || t - drawn > DragonApart(moves) - 0.001f)
                {
                    drawn = t;
                    side = DragonShot(moves, yaw, walked, 76);
                    front = DragonShot(moves, yaw - 70, 0, 104);
                }
                if (frame % 2 != 0) continue;
                var both = new PixelImage(side.Width * 2, side.Height);
                both.Draw(side, 0, 0);
                both.Draw(front, side.Width, 0);
                Png.Save(both, Path.Combine(into, $"{taken++:0000}.png"));
            }
            File.WriteAllLines(Path.Combine(folder, name + ".csv"), lines);
        }

        // As the game takes it (WorldView.RedDragon), about ten milliseconds to a picture.
        static float DragonApart(DragonMotion moves) => moves.Apart(0.01f);

        // As large as the page needs it, the ground running back under it as it walks. `under`: how much of the picture is below its
        // feet; its head comes down that way seen from in front.
        static PixelImage DragonShot(DragonMotion moves, float yaw, float walked, int under)
        {
            const int across = 340, tall = 372;
            var room = new PixelImage(across, tall);
            room.Fill(0, 0, across, tall, new Rgba(92, 96, 104));
            int ground = tall - under, run = (int)(walked * 16) % 32;
            for (int row = -2; row <= 6; row++)
                for (int x = -32 - run + (row & 1) * 16; x < across; x += 32) room.Fill(x, ground + row * 14, 12, 1, new Rgba(76, 80, 88));
            int w = RedDragonArt.Width, h = RedDragonArt.Height;
            int high = (int)(moves.High * 16);
            room.Fill(across / 2 - 40 + high / 6, ground + 2, 80 - high / 3, 7, new Rgba(66, 69, 77));
            room.Draw(RedDragonArt.Draw(moves.Pose, yaw * MathF.PI / 180, new DragonLook { Lit = -1, Fire = moves.Fire, Heat = moves.Heat }), (across - w) / 2, ground + 6 - (h - RedDragonArt.Floor) - high);
            return room;
        }

        static List<(float Told, string Beat, int Run, float Lands, float Way)> DragonTells(string name, out float length)
        {
            var tells = new List<(float Told, string Beat, int Run, float Lands, float Way)>();
            length = 0;
            foreach (string line in File.ReadLines(FindSheet("Assets/_Project/Data/Bosses/boss_beats.csv")))
            {
                var at = line.Split(',');
                if (at.Length < 20 || at[0] != "red_dragon" || at[1] != name) continue;
                float Number(int i, float or) => at[i].Length == 0 ? or : float.Parse(at[i], CultureInfo.InvariantCulture);
                int again = (int)Number(16, 1);
                for (int run = 0; run < again; run++)
                {
                    float told = Number(4, 0) + run * Number(17, 0);
                    float way = at[3] == "neck" ? Number(9, 0) + run * Number(18, 0) : at[3] == "wing" ? 90 : at[3] == "cave" ? -90 : at[3] == "choke" ? 50 : 0;
                    tells.Add((told, at[3], run, Number(5, 0), way));
                    length = MathF.Max(length, told + Number(5, 0));
                }
            }
            tells.Sort((a, b) => a.Told.CompareTo(b.Told));
            return tells;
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

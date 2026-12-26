using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Client
{
    // The old demon king's pictures to look over: his sides, his poses turned about, every motion as a film.
    static partial class Motions
    {
        static readonly (BossView View, bool Flip)[] DemonWays =
        {
            (BossView.Side, false), (BossView.FrontSide, false), (BossView.Front, false), (BossView.FrontSide, true),
            (BossView.Side, true), (BossView.BackSide, true), (BossView.Back, false), (BossView.BackSide, false),
        };

        // The middle hundred pixels across.
        static PixelImage DemonCrop(PixelImage image)
        {
            var made = new PixelImage(100, image.Height);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < 100; x++) made[x, y] = image[x + image.Width / 2 - 50, y];
            return made;
        }

        static bool DemonSounds(string folder)
        {
            Directory.CreateDirectory(folder);
            bool fine = true;
            foreach (Sound sound in Enum.GetValues(typeof(Sound)))
            {
                if (!sound.ToString().StartsWith("Demon")) continue;
                var samples = SoundArt.Make(sound);
                float peak = samples.Length == 0 ? 0 : samples.Max(Math.Abs);
                if (samples.Length == 0 || peak < 0.05f || peak > 1.0001f || samples.Any(float.IsNaN))
                {
                    Console.WriteLine($"demon sound {sound}: bad (length {samples.Length}, peak {peak:0.00})");
                    fine = false;
                }
                Wav.Save(samples, SoundArt.SampleRate, Path.Combine(folder, sound.ToString().Substring(5) + ".wav"));
            }
            return fine;
        }

        public static bool OldDemonKing(string folder, bool quick)
        {
            Directory.CreateDirectory(folder);
            var ground = new Rgba(92, 88, 104);
            var groundDark = new Rgba(78, 74, 90);
            int H = OldDemonKingArt.Height;
            var views = new[] { BossView.Side, BossView.FrontSide, BossView.Front, BossView.BackSide, BossView.Back };
            var look = new PixelImage(views.Length * 100 * 4, H * 8);
            for (int v = 0; v < views.Length; v++)
            {
                TwinBlit(look, TwinScaled(DemonCrop(OldDemonKingArt.Draw(views[v], DemonKingPose.Idle, 0)), 4), v * 400, 0, v % 2 == 0 ? ground : groundDark);
                TwinBlit(look, TwinScaled(DemonCrop(OldDemonKingArt.Draw(views[v], DemonKingPose.Glide, 2)), 4), v * 400, H * 4, v % 2 == 0 ? groundDark : ground);
            }
            Png.Save(look, Path.Combine(folder, "demon_look.png"));
            bool heard = DemonSounds(Path.Combine(folder, "sounds"));
            if (!quick) Wav.Save(MusicArt.Make(Song.Of("old_demon_king", 1)), SoundArt.SampleRate, Path.Combine(folder, "sounds", "Music.wav"));
            var rows = DemonSequences();
            int W = OldDemonKingArt.Width;
            const int side = 9, front = 6;
            var sheet = new PixelImage((side + front) * W, rows.Length * H);
            for (int r = 0; r < rows.Length; r++)
            {
                float total = rows[r].Steps.Sum(f => f.Seconds);
                for (int k = 0; k < side + front; k++)
                {
                    bool fromFront = k >= side;
                    int n = fromFront ? front : side, i = fromFront ? k - side : k;
                    var (pose, frame) = DemonAt(rows[r].Steps, total * i / (n - 0.999f) * 0.999f);
                    TwinBlit(sheet, OldDemonKingArt.Draw(fromFront ? BossView.Front : BossView.Side, pose, frame), k * W, r * H, (r + k) % 2 == 0 ? ground : groundDark);
                }
            }
            Png.Save(sheet, Path.Combine(folder, "demon_sheet.png"));

            // The key poses turned eight ways: the last of each wind-up and the frame the blow lands.
            var keys = new List<(DemonKingPose, int)>();
            foreach (var blow in new[] { DemonKingPose.Fire, DemonKingPose.Gesture, DemonKingPose.Spear, DemonKingPose.Spiral, DemonKingPose.Shade, DemonKingPose.CrownCall, DemonKingPose.LouBreak, DemonKingPose.Steps, DemonKingPose.DawnCall })
            {
                var wind = OldDemonKingArt.WindUpOf(blow);
                keys.Add((wind, OldDemonKingArt.FramesOf(wind) - 1));
                keys.Add((blow, OldDemonKingArt.StrikeFrame(blow)));
            }
            keys.Add((DemonKingPose.Dazzled, 2));
            var turn = new PixelImage(DemonWays.Length * W, keys.Count * H);
            for (int r = 0; r < keys.Count; r++)
                for (int w = 0; w < DemonWays.Length; w++)
                    TwinBlit(turn, Flip(OldDemonKingArt.Draw(DemonWays[w].View, keys[r].Item1, keys[r].Item2), DemonWays[w].Flip), w * W, r * H, (r + w) % 2 == 0 ? ground : groundDark);
            Png.Save(turn, Path.Combine(folder, "demon_turn.png"));
            DemonHall(Path.Combine(folder, "demon_hall.png"), Path.Combine(folder, "demon_sky.png"));
            if (quick) return heard;

            DemonMotions(Path.Combine(folder, "motion"), rows, ground);
            int jumps = DemonContinuity(Path.Combine(folder, "demon_continuity.txt"), rows);
            Console.WriteLine($"old demon king continuity: {jumps} jumps (demon_continuity.txt)");
            return heard;
        }

        // Everything that stands in the hall and goes with his blows, three times its size, row by row; and the sky.
        static void DemonHall(string path, string sky)
        {
            var rows = new[]
            {
                new[] { OldDemonKingArt.Throne(true), OldDemonKingArt.Throne(false), OldDemonKingArt.Brazier(0, true), OldDemonKingArt.Brazier(2, true), OldDemonKingArt.Brazier(0, false), OldDemonKingArt.Glass(0), OldDemonKingArt.Glass(1), OldDemonKingArt.Glass(2) },
                new[]
                {
                    OldDemonKingArt.Memory(0, false, 0), OldDemonKingArt.Memory(0, true, 0), OldDemonKingArt.Memory(1, false, 0), OldDemonKingArt.Memory(1, true, 1), OldDemonKingArt.Memory(2, false, 0),
                    OldDemonKingArt.Memory(2, true, 2), OldDemonKingArt.Lantern(0), OldDemonKingArt.Lantern(2), OldDemonKingArt.CrownMark(0), OldDemonKingArt.CrownMark(1), OldDemonKingArt.ShadePool(0),
                },
                new[] { OldDemonKingArt.Mirror(0, 0), OldDemonKingArt.Mirror(1, 0), OldDemonKingArt.Mirror(2, 0), OldDemonKingArt.Mirror(0, 1), OldDemonKingArt.Mirror(2, 2), OldDemonKingArt.Lance(0), OldDemonKingArt.Lance(0.3f), OldDemonKingArt.Lance(0.6f), OldDemonKingArt.ShadowChild(false), OldDemonKingArt.ShadowChild(true) },
                new[] { OldDemonKingArt.ShadowHand(96, 0), OldDemonKingArt.ShadowHand(96, 1), OldDemonKingArt.ShadowHand(96, 2), OldDemonKingArt.ShadowHand(96, 3), OldDemonKingArt.ShadowHand(96, 4), OldDemonKingArt.ShadowHand(96, 5), OldDemonKingArt.ShadowHand(96, 6), OldDemonKingArt.ShadowHand(96, 7) },
                new[] { OldDemonKingArt.Curl(88, 0), OldDemonKingArt.Curl(88, 1), OldDemonKingArt.Curl(88, 2), OldDemonKingArt.Curl(88, 3), OldDemonKingArt.Curl(88, 4), OldDemonKingArt.Curl(88, 5), OldDemonKingArt.Curl(88, 6) },
                new[] { OldDemonKingArt.Footprint(false), OldDemonKingArt.Footprint(true), OldDemonKingArt.ShadeSmoke(0), OldDemonKingArt.ShadeSmoke(3), OldDemonKingArt.ShadeEyes() },
                new[] { OldDemonKingArt.LongShadow(0), OldDemonKingArt.LongShadow(2), OldDemonKingArt.LongShadow(5), OldDemonKingArt.FirePool(38, 0, 1), OldDemonKingArt.FirePool(64, 1, 2) },
            };
            var sheet = new PixelImage(rows.Max(r => r.Sum(i => i.Width * 3 + 12)), rows.Sum(r => r.Max(i => i.Height) * 3 + 12));
            int y = 0;
            for (int r = 0; r < rows.Length; r++)
            {
                int tall = rows[r].Max(i => i.Height), x = 0;
                foreach (var image in rows[r])
                {
                    var cell = new PixelImage(image.Width + 4, tall + 4);
                    cell.Draw(image, 2, tall + 2 - image.Height);
                    TwinBlit(sheet, TwinScaled(cell, 3), x, y, new Rgba(74, 66, 92));
                    x += cell.Width * 3;
                }
                y += tall * 3 + 12;
            }
            Png.Save(sheet, path);
            const int wide = OldDemonKingArt.SkyReach * 2 + 1;
            var open = new bool[wide, wide];
            for (int b = 1; b < wide - 1; b++)
                for (int a = 1; a < wide - 1; a++)
                    open[a, b] = Math.Abs(a - OldDemonKingArt.SkyReach) > 6;
            Png.Save(OldDemonKingArt.Sky(open), sky);
        }

        static (string Name, (DemonKingPose Pose, int Frame, float Seconds)[] Steps)[] DemonSequences()
        {
            (DemonKingPose, int, float)[] Run(DemonKingPose pose, float seconds, int from = 0, int to = -1)
            {
                int last = to < 0 ? OldDemonKingArt.FramesOf(pose) - 1 : to;
                return Enumerable.Range(from, last - from + 1).Select(f => (pose, f, seconds)).ToArray();
            }
            (DemonKingPose, int, float)[] Blow(DemonKingPose pose) => Enumerable.Range(0, OldDemonKingArt.FramesOf(pose)).Select(f => (pose, f, OldDemonKingArt.FrameSeconds(pose, f))).ToArray();
            var rest = new[] { (DemonKingPose.Idle, 0, 0.3f) };
            (string, (DemonKingPose, int, float)[]) Attack(string id, float windUp)
            {
                OldDemonKingArt.PosesOf(id, out var wind, out var blow);
                return (id, rest.Concat(Run(wind, windUp / OldDemonKingArt.FramesOf(wind))).Concat(Blow(blow)).ToArray());
            }
            return new (string, (DemonKingPose, int, float)[])[]
            {
                ("enter", Blow(DemonKingPose.Enter).Concat(rest).ToArray()),
                ("idle", Run(DemonKingPose.Idle, OldDemonKingArt.IdleSeconds).Concat(Run(DemonKingPose.Tic, OldDemonKingArt.TicSeconds)).ToArray()),
                // The shadow sent ahead, along it, and still.
                ("glide", rest.Concat(Run(DemonKingPose.Beckon, OldDemonKingArt.BeckonSeconds)).Concat(Run(DemonKingPose.Glide, 0.08f)).Concat(Run(DemonKingPose.Halt, OldDemonKingArt.HaltSeconds)).Concat(rest).ToArray()),
                ("hurt", rest.Concat(Blow(DemonKingPose.Hurt)).ToArray()),
                ("roar", rest.Concat(Run(DemonKingPose.Roar, 0.06f, 0, OldDemonKingArt.RoarFrom - 1)).Concat(Run(DemonKingPose.Roar, 0.08f, OldDemonKingArt.RoarFrom)).Concat(Run(DemonKingPose.Roar, 0.08f, OldDemonKingArt.RoarFrom)).ToArray()),
                Attack("black_fire", 0.9f),
                Attack("gesture", 0.8f),
                Attack("spear", 0.8f),
                Attack("spiral", 0.8f),
                Attack("my_shade", 1.2f),
                Attack("mirror_crown", 1.5f),
                Attack("lou_face", 2.6f),
                Attack("past_steps", 1.5f),
                (Attack("dawn", 1.6f).Item1, Attack("dawn", 1.6f).Item2.Concat(Run(DemonKingPose.Dazzled, 0.12f)).Concat(Run(DemonKingPose.Dazzled, 0.12f)).ToArray()),
                // Broken by a finisher got through (Docs/BossUltimate.md).
                ("broken", rest.Concat(Blow(DemonKingPose.Broken)).ToArray()),
                ("fall", Run(DemonKingPose.Dazzled, 0.1f).Concat(Blow(DemonKingPose.Fall)).ToArray()),
            };
        }

        static (DemonKingPose Pose, int Frame) DemonAt((DemonKingPose Pose, int Frame, float Seconds)[] steps, float at)
        {
            foreach (var f in steps)
            {
                if (at < f.Seconds) return (f.Pose, f.Frame);
                at -= f.Seconds;
            }
            return (steps[steps.Length - 1].Pose, steps[steps.Length - 1].Frame);
        }

        static void DemonMotions(string folder, (string Name, (DemonKingPose Pose, int Frame, float Seconds)[] Steps)[] rows, Rgba ground)
        {
            Directory.CreateDirectory(folder);
            int W = OldDemonKingArt.Width, H = OldDemonKingArt.Height, width = 2 * W;
            System.Threading.Tasks.Parallel.ForEach(rows, row =>
            {
                var frames = new List<(Rgba[] Pixels, int Centiseconds)>();
                var drawn = new Dictionary<(DemonKingPose, int), Rgba[]>();
                float total = row.Steps.Sum(f => f.Seconds);
                for (float time = 0; time < total; time += 0.03f)
                {
                    var key = DemonAt(row.Steps, time);
                    if (!drawn.TryGetValue(key, out var pixels))
                    {
                        var canvas = new PixelImage(width, H);
                        canvas.Fill(0, 0, width, H, ground);
                        TwinBlit(canvas, OldDemonKingArt.Draw(BossView.Side, key.Pose, key.Frame), 0, 0, ground);
                        TwinBlit(canvas, OldDemonKingArt.Draw(BossView.Front, key.Pose, key.Frame), W, 0, ground);
                        pixels = new Rgba[width * H];
                        for (int y = 0; y < H; y++)
                            for (int x = 0; x < width; x++) pixels[y * width + x] = canvas[x, y];
                        drawn[key] = pixels;
                    }
                    frames.Add((pixels, 3));
                }
                Gif.Save(Path.Combine(folder, row.Name + ".gif"), width, H, frames);
            });
        }

        static int DemonContinuity(string path, (string Name, (DemonKingPose Pose, int Frame, float Seconds)[] Steps)[] rows)
        {
            int jumps = 0;
            var report = new System.Text.StringBuilder();
            foreach (var row in rows)
                foreach (var view in new[] { BossView.Side, BossView.Front })
                {
                    report.AppendLine($"## {row.Name} ({view})");
                    OldDemonKingArt.Joints? last = null;
                    foreach (var step in row.Steps)
                    {
                        var j = OldDemonKingArt.JointsOf(view, step.Pose, step.Frame);
                        string line = $"{step.Pose}{step.Frame,-3} head {j.HeadX,5:0} {j.HeadY,5:0} right {j.RightX,5:0} {j.RightY,5:0} left {j.LeftX,5:0} {j.LeftY,5:0}";
                        if (last is OldDemonKingArt.Joints l)
                        {
                            bool swing = OldDemonKingArt.Swinging(step.Pose, step.Frame);
                            float head = Distance(j.HeadX - l.HeadX, j.HeadY - l.HeadY), hand = Math.Max(Distance(j.RightX - l.RightX, j.RightY - l.RightY), Distance(j.LeftX - l.LeftX, j.LeftY - l.LeftY));
                            bool jump = head > (swing ? 12 : 5) || hand > (swing ? 24 : 8);
                            line += $"   move head {head,4:0.0} hand {hand,4:0.0}" + (jump ? "   <<< JUMP" : "");
                            if (jump) jumps++;
                        }
                        report.AppendLine(line);
                        last = j;
                    }
                }
            report.Insert(0, $"jumps: {jumps}\n\n");
            File.WriteAllText(path, report.ToString());
            return jumps;
        }
    }
}

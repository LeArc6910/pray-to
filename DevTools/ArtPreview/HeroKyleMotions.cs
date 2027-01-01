using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Client
{
    // Hero Kyle's motions (2026-12-22, HeroKyleArt): his guard large from the five sides (kyle_look.png), a sheet of
    // every motion sampled along its time, side and front (kyle_sheet.png), the key poses turned eight ways
    // (kyle_turn.png), every motion moving (motion/*.gif, for the check page), and how far the head and the hand go
    // from frame to frame (kyle_continuity.txt).
    static partial class Motions
    {
        static (string Name, (KylePose Pose, int Frame, float Seconds)[] Steps)[] KyleSequences()
        {
            (KylePose, int, float)[] Run(KylePose pose, float seconds, int from = 0, int to = -1)
            {
                int last = to < 0 ? HeroKyleArt.FramesOf(pose) - 1 : to;
                return Enumerable.Range(from, last - from + 1).Select(f => (pose, f, seconds)).ToArray();
            }
            (KylePose, int, float)[] Blow(KylePose pose) => Enumerable.Range(0, HeroKyleArt.FramesOf(pose)).Select(f => (pose, f, HeroKyleArt.FrameSeconds(pose, f))).ToArray();
            var rest = new[] { (KylePose.Idle, 0, 0.3f) };
            (string, (KylePose, int, float)[]) Attack(string id, float windUp)
            {
                HeroKyleArt.PosesOf(id, out var wind, out var blow);
                return (id, rest.Concat(Run(wind, windUp / HeroKyleArt.FramesOf(wind))).Concat(Blow(blow)).ToArray());
            }
            var cuts = rest.Concat(Run(KylePose.CutAim, 0.7f / HeroKyleArt.FramesOf(KylePose.CutAim)))
                .Concat(Enumerable.Range(0, HeroKyleArt.StrikeFrame(KylePose.Cut) + 1).Select(f => (KylePose.Cut, f, HeroKyleArt.FrameSeconds(KylePose.Cut, f))))
                .Concat(Run(KylePose.CutBackAim, 0.35f / HeroKyleArt.FramesOf(KylePose.CutBackAim))).Concat(Blow(KylePose.CutBack)).ToArray();
            return new (string, (KylePose, int, float)[])[]
            {
                ("enter", Run(KylePose.Asleep, 0.14f).Concat(Blow(KylePose.Enter)).Concat(rest).ToArray()),
                ("idle", Run(KylePose.Idle, 0.12f)),
                ("walk", Run(KylePose.Walk, 0.08f, 24, 29).Concat(Run(KylePose.Walk, 0.08f, 18, 23)).Concat(Run(KylePose.Walk, 0.08f, 0, 11)).Concat(Run(KylePose.Halt, HeroKyleArt.HaltSeconds)).Concat(rest).ToArray()),
                // Aside and up again with the sword already back, then the cut from there (BeatFrom.Step).
                ("roll", rest.Concat(Run(KylePose.Roll, 0.05f)).Concat(Run(KylePose.CutAim, 0.4f / HeroKyleArt.FramesOf(KylePose.CutAim))).Concat(Blow(KylePose.Cut)).ToArray()),
                ("sidle", Run(KylePose.Sidle, 0.08f).Concat(Run(KylePose.Sidle, 0.08f)).ToArray()),
                ("step", rest.Concat(Run(KylePose.Step, 0.065f, 0, 3)).Concat(Run(KylePose.Step, 0.065f, 4, 7)).Concat(rest).ToArray()),
                ("stunned", rest.Concat(Run(KylePose.Reel, HeroKyleArt.ReelSeconds)).Concat(Run(KylePose.Spent, 0.2f)).Concat(Run(KylePose.Rally, HeroKyleArt.RallySeconds)).Concat(rest).ToArray()),
                ("regrip", rest.Concat(Run(KylePose.Regrip, HeroKyleArt.HabitSeconds / HeroKyleArt.HabitFrames)).Concat(rest).ToArray()),
                ("jolt", rest.Concat(Run(KylePose.Jolt, 0.04f)).Concat(rest).ToArray()),
                ("hurt", rest.Concat(Blow(KylePose.Hurt)).ToArray()),
                ("roar", rest.Concat(Run(KylePose.Roar, 0.06f, 0, HeroKyleArt.RoarFrom - 1)).Concat(Run(KylePose.Roar, 0.08f, HeroKyleArt.RoarFrom)).Concat(Run(KylePose.Roar, 0.08f, HeroKyleArt.RoarFrom)).ToArray()),
                Attack("thrust", 0.7f),
                ("cuts", cuts),
                Attack("noto", 1.2f),
                Attack("read", 0.9f),
                Attack("echo_general", 1.3f),
                Attack("echo_samurai", 0.9f),
                Attack("echo_knight", 1.5f),
                Attack("echo_titan", 1.6f),
                Attack("echo_void", 1.2f),
                Attack("flash", 2f),
                (Attack("last_day", 2.4f).Item1, Attack("last_day", 2.4f).Item2.Concat(Run(KylePose.Spent, 0.12f)).Concat(Run(KylePose.Spent, 0.12f)).ToArray()),
                // Broken by a finisher got through (Docs/BossUltimate.md).
                ("broken", rest.Concat(Blow(KylePose.Broken)).ToArray()),
                ("yield", rest.Concat(Blow(KylePose.Yield)).ToArray()),
            };
        }

        static (KylePose Pose, int Frame) KyleAt((KylePose Pose, int Frame, float Seconds)[] steps, float at)
        {
            var step = steps[0];
            foreach (var f in steps)
            {
                step = f;
                if (at < f.Seconds) break;
                at -= f.Seconds;
            }
            return (step.Pose, step.Frame);
        }

        static int KylePhase(string name) => name == "last_day" ? 3 : 1;

        // The clearing's things: the three dummies whole and cut, in the colours of the five echoes, the ring of the noto stance, the mist, his cottage
        // dark and lit, the castle gate whole and breaking.
        static void KyleLair(string path)
        {
            var ground = new Rgba(78, 95, 76);
            var sheet = new PixelImage(400, 350);
            sheet.Fill(0, 0, 400, 350, ground);
            for (int v = 0; v < 3; v++)
            {
                TwinBlit(sheet, HeroKyleArt.Dummy(v), 4 + v * 100, 4, ground);
                TwinBlit(sheet, HeroKyleArt.Dummy(v, HeroKyleArt.DummyPart.Upper), 36 + v * 100, 4, ground);
                TwinBlit(sheet, HeroKyleArt.Dummy(v, HeroKyleArt.DummyPart.Lower), 68 + v * 100, 4, ground);
                TwinBlit(sheet, HeroKyleArt.Mist(v), 4 + v * 76, 48, ground);
            }
            TwinBlit(sheet, HeroKyleArt.NotoRing(0), 310, 4, ground);
            TwinBlit(sheet, HeroKyleArt.NotoRing(3), 310, 48, ground);
            for (int step = 0; step < 4; step++) TwinBlit(sheet, HeroKyleArt.HabitMark(step), 236 + step * 18, 100, ground);
            TwinBlit(sheet, HeroKyleArt.House(0), 4, 90, ground);
            TwinBlit(sheet, HeroKyleArt.House(1), 116, 90, ground);
            TwinBlit(sheet, HeroKyleArt.Castle(0), 4, 180, ground);
            TwinBlit(sheet, HeroKyleArt.Castle(5), 200, 180, ground);
            var tints = new[] { KyleTint.General, KyleTint.Samurai, KyleTint.Knight, KyleTint.Titan, KyleTint.Void };
            for (int i = 0; i < tints.Length; i++) TwinBlit(sheet, HeroKyleArt.Dummy(i % 3, HeroKyleArt.DummyPart.Whole, tints[i]), 4 + i * 36, 304, ground);
            Png.Save(TwinScaled(sheet, 3), path);
        }

        static bool KyleSounds(string folder)
        {
            Directory.CreateDirectory(folder);
            bool fine = true;
            foreach (Sound sound in Enum.GetValues(typeof(Sound)))
            {
                if (!sound.ToString().StartsWith("Kyle")) continue;
                var samples = SoundArt.Make(sound);
                float peak = samples.Length == 0 ? 0 : samples.Max(Math.Abs);
                if (samples.Length == 0 || peak < 0.05f || peak > 1.0001f || samples.Any(float.IsNaN))
                {
                    Console.WriteLine($"kyle sound {sound}: bad (length {samples.Length}, peak {peak:0.00})");
                    fine = false;
                }
                Wav.Save(samples, SoundArt.SampleRate, Path.Combine(folder, sound.ToString().Substring(4) + ".wav"));
            }
            return fine;
        }

        public static bool HeroKyle(string folder, bool quick)
        {
            Directory.CreateDirectory(folder);
            var ground = new Rgba(92, 104, 84);
            var groundDark = new Rgba(80, 92, 74);
            int W = HeroKyleArt.Width, H = HeroKyleArt.Height;
            var views = new[] { BossView.Side, BossView.FrontSide, BossView.Front, BossView.BackSide, BossView.Back };
            var look = new PixelImage(views.Length * W * 3, H * 6);
            for (int v = 0; v < views.Length; v++)
            {
                TwinBlit(look, TwinScaled(HeroKyleArt.Draw(views[v], KylePose.Idle, 0), 3), v * W * 3, 0, v % 2 == 0 ? ground : groundDark);
                TwinBlit(look, TwinScaled(HeroKyleArt.Draw(views[v], KylePose.Walk, 2), 3), v * W * 3, H * 3, v % 2 == 0 ? groundDark : ground);
            }
            Png.Save(look, Path.Combine(folder, "kyle_look.png"));
            KyleLair(Path.Combine(folder, "kyle_lair.png"));
            bool heard = KyleSounds(Path.Combine(folder, "sounds"));
            if (!quick) Wav.Save(MusicArt.Make(Song.Of("hero_kyle", 1)), SoundArt.SampleRate, Path.Combine(folder, "sounds", "Music.wav"));

            var rows = KyleSequences();
            const int side = 9, front = 6;
            var sheet = new PixelImage((side + front) * W, rows.Length * H);
            for (int r = 0; r < rows.Length; r++)
            {
                float total = rows[r].Steps.Sum(f => f.Seconds);
                for (int k = 0; k < side + front; k++)
                {
                    bool fromFront = k >= side;
                    int n = fromFront ? front : side, i = fromFront ? k - side : k;
                    var (pose, frame) = KyleAt(rows[r].Steps, total * i / (n - 0.999f) * 0.999f);
                    TwinBlit(sheet, HeroKyleArt.Draw(fromFront ? BossView.Front : BossView.Side, pose, frame, KylePhase(rows[r].Name)), k * W, r * H, (r + k) % 2 == 0 ? ground : groundDark);
                }
            }
            Png.Save(sheet, Path.Combine(folder, "kyle_sheet.png"));

            // The key poses: the last of each wind-up, the frame before the blow lands and the frame it lands.
            var ways = new (BossView View, bool Flip)[]
            {
                (BossView.Side, false), (BossView.FrontSide, false), (BossView.Front, false), (BossView.FrontSide, true),
                (BossView.Side, true), (BossView.BackSide, true), (BossView.Back, false), (BossView.BackSide, false),
            };
            var blows = new[] { KylePose.Thrust, KylePose.Cut, KylePose.CutBack, KylePose.NotoCut, KylePose.ReadCut, KylePose.GeneralCall, KylePose.SamuraiCut, KylePose.KnightSmash, KylePose.TitanPlant, KylePose.VoidRewind, KylePose.FlashCut, KylePose.LastCuts };
            var keys = new List<(KylePose, int)>();
            foreach (var blow in blows)
            {
                var wind = HeroKyleArt.WindUpOf(blow);
                keys.Add((wind, HeroKyleArt.FramesOf(wind) - 1));
                keys.Add((blow, HeroKyleArt.StrikeFrame(blow)));
            }
            keys.Add((KylePose.Asleep, 0));
            keys.Add((KylePose.Yield, HeroKyleArt.YieldLends + 2));
            keys.Add((KylePose.Spent, 2));
            keys.Add((KylePose.Broken, 4));
            var turn = new PixelImage(ways.Length * W, keys.Count * H);
            for (int r = 0; r < keys.Count; r++)
                for (int w = 0; w < ways.Length; w++)
                    TwinBlit(turn, Flip(HeroKyleArt.Draw(ways[w].View, keys[r].Item1, keys[r].Item2), ways[w].Flip), w * W, r * H, (r + w) % 2 == 0 ? ground : groundDark);
            Png.Save(turn, Path.Combine(folder, "kyle_turn.png"));
            if (quick) return heard;

            KyleMotions(Path.Combine(folder, "motion"), rows, ground);
            int jumps = KyleContinuity(Path.Combine(folder, "kyle_continuity.txt"), rows);
            Console.WriteLine($"hero kyle continuity: {jumps} jumps (kyle_continuity.txt)");
            return heard;
        }

        static void KyleMotions(string folder, (string Name, (KylePose Pose, int Frame, float Seconds)[] Steps)[] rows, Rgba ground)
        {
            Directory.CreateDirectory(folder);
            int W = HeroKyleArt.Width, H = HeroKyleArt.Height, width = 2 * W;
            System.Threading.Tasks.Parallel.ForEach(rows, row =>
            {
                var frames = new List<(Rgba[] Pixels, int Centiseconds)>();
                var drawn = new Dictionary<(KylePose, int), Rgba[]>();
                float total = row.Steps.Sum(f => f.Seconds);
                for (float time = 0; time < total; time += 0.03f)
                {
                    var key = KyleAt(row.Steps, time);
                    if (!drawn.TryGetValue(key, out var pixels))
                    {
                        var canvas = new PixelImage(width, H);
                        canvas.Fill(0, 0, width, H, ground);
                        TwinBlit(canvas, HeroKyleArt.Draw(BossView.Side, key.Pose, key.Frame, KylePhase(row.Name)), 0, 0, ground);
                        TwinBlit(canvas, HeroKyleArt.Draw(BossView.Front, key.Pose, key.Frame, KylePhase(row.Name)), W, 0, ground);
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

        static int KyleContinuity(string path, (string Name, (KylePose Pose, int Frame, float Seconds)[] Steps)[] rows)
        {
            int jumps = 0;
            var report = new System.Text.StringBuilder();
            foreach (var row in rows)
                foreach (var view in new[] { BossView.Side, BossView.Front })
                {
                    report.AppendLine($"## {row.Name} ({view})");
                    HeroKyleArt.Joints? last = null;
                    (KylePose, int) lastStep = default;
                    foreach (var step in row.Steps)
                    {
                        var j = HeroKyleArt.JointsOf(view, step.Pose, step.Frame);
                        string line = $"{step.Pose}{step.Frame,-3} head {j.HeadX,5:0} {j.HeadY,5:0} hand {j.HandX,5:0} {j.HandY,5:0} tip {j.TipX,5:0} {j.TipY,5:0}";
                        if (last is HeroKyleArt.Joints l && lastStep != (step.Pose, step.Frame))
                        {
                            bool swing = HeroKyleArt.Swinging(step.Pose, step.Frame);
                            float head = Distance(j.HeadX - l.HeadX, j.HeadY - l.HeadY), hand = Distance(j.HandX - l.HandX, j.HandY - l.HandY);
                            bool jump = head > (swing ? 12 : 5) || hand > (swing ? 24 : 8);
                            line += $"   move head {head,4:0.0} hand {hand,4:0.0}" + (jump ? "   <<< JUMP" : "");
                            if (jump) jumps++;
                        }
                        report.AppendLine(line);
                        last = j;
                        lastStep = (step.Pose, step.Frame);
                    }
                }
            report.Insert(0, $"jumps: {jumps}\n\n");
            File.WriteAllText(path, report.ToString());
            return jumps;
        }
    }
}

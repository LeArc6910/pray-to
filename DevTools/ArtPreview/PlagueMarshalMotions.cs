using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Client
{
    // The plague marshal's motions (2026-12-22, PlagueMarshalArt): his guard large from the five sides
    // (marshal_look.png), a sheet of every motion sampled along its time, side and front (marshal_sheet.png), the key
    // poses turned eight ways (marshal_turn.png), the warren's things (marshal_lair.png), every motion moving
    // (motion/*.gif, for the check page) and his sounds.
    static partial class Motions
    {
        static (string Name, (MarshalPose Pose, int Frame, float Seconds)[] Steps)[] MarshalSequences()
        {
            (MarshalPose, int, float)[] Run(MarshalPose pose, float seconds, int times = 1) =>
                Enumerable.Range(0, PlagueMarshalArt.FramesOf(pose) * times).Select(f => (pose, f % PlagueMarshalArt.FramesOf(pose), seconds)).ToArray();
            (MarshalPose, int, float)[] Blow(MarshalPose pose) =>
                Enumerable.Range(0, PlagueMarshalArt.FramesOf(pose)).Select(f => (pose, f, PlagueMarshalArt.FrameSeconds(pose, f))).ToArray();
            var rest = new[] { (MarshalPose.Idle, 0, 0.3f) };
            (string, (MarshalPose, int, float)[]) Attack(string id, float windUp, MarshalPose between = MarshalPose.Idle)
            {
                PlagueMarshalArt.PosesOf(id, out var wind, out var blow);
                var steps = rest.Concat(Run(wind, windUp / PlagueMarshalArt.FramesOf(wind)));
                if (between != MarshalPose.Idle) steps = steps.Concat(Run(between, 0.055f, 2));
                return (id, steps.Concat(Blow(blow)).ToArray());
            }
            return new (string, (MarshalPose, int, float)[])[]
            {
                ("enter", Run(MarshalPose.Asleep, 0.12f).Concat(Blow(MarshalPose.Enter)).Concat(rest).ToArray()),
                ("idle", Run(MarshalPose.Idle, 0.15f, 2).Concat(Run(MarshalPose.Tic, 0.075f)).ToArray()),
                ("walk", Run(MarshalPose.Walk, 0.09f)),
                ("roar", rest.Concat(Run(MarshalPose.Roar, 0.08f)).ToArray()),
                Attack("spear_thrust", 0.8f),
                Attack("rat_charge", 1f, MarshalPose.Charge),
                Attack("call_rats", 1f),
                Attack("spore_breath", 1f),
                (Attack("swarm", 1f).Item1, Attack("swarm", 1f).Item2.Concat(Run(MarshalPose.Build, 0.06f)).Concat(Blow(MarshalPose.Gather)).Concat(rest).ToArray()),
                Attack("plague_banner", 2.2f),
                Attack("rat_flood", 2.2f),
                ("order", rest.Concat(Blow(MarshalPose.Order)).ToArray()),
                ("drive", Run(MarshalPose.Herd, 0.11f).Concat(Blow(MarshalPose.Drive)).Concat(Run(MarshalPose.Herd, 0.11f)).ToArray()),
                ("frays", Blow(MarshalPose.Scatter).Concat(Blow(MarshalPose.Rise)).Concat(rest).ToArray()),
                ("stun", Run(MarshalPose.Stun, 0.12f)),
                ("broken", rest.Concat(Blow(MarshalPose.Broken)).Concat(Run(MarshalPose.Stun, 0.12f)).ToArray()),
                ("fall", rest.Concat(Blow(MarshalPose.Fall)).ToArray()),
            };
        }

        static (MarshalPose Pose, int Frame) MarshalAt((MarshalPose Pose, int Frame, float Seconds)[] steps, float at)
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

        static int MarshalPhase(string name) => name == "rat_flood" || name == "fall" ? 3 : 1;

        // The warren's things: the heaps with and without the helm, whole and about to spring, the caps by number
        // lit, dark and wilted, the nests at rest and swelling, the banner, a small rat; then
        // the rotten floor in patches, the jaws, the mass, mushrooms bursting, scars.
        static void MarshalLair(string path)
        {
            var ground = new Rgba(74, 78, 60);
            var sheet = new PixelImage(430, 430);
            sheet.Fill(0, 0, 430, 430, ground);
            for (int n = 1; n <= 3; n++)
            {
                TwinBlit(sheet, PlagueMarshalArt.Heap(n, true, n, false), 4 + (n - 1) * 56, 4, ground);
                TwinBlit(sheet, PlagueMarshalArt.Heap(n, false, n, true), 4 + (n - 1) * 56, 54, ground);
                TwinBlit(sheet, PlagueMarshalArt.Cap(n, true, n, false), 180 + (n - 1) * 50, 4, ground);
                TwinBlit(sheet, PlagueMarshalArt.Cap(n, false, n, false), 180 + (n - 1) * 50, 54, ground);
                TwinBlit(sheet, PlagueMarshalArt.Cap(n, false, n, true), 180 + (n - 1) * 50, 104, ground);
            }
            for (int f = 0; f < 4; f++)
            {
                TwinBlit(sheet, PlagueMarshalArt.Nest(f, f, f % 2 != 0), 220 + f * 50, 160, ground);
                TwinBlit(sheet, PlagueMarshalArt.Pack(40, f), 4 + f * 50, 335, ground);
                TwinBlit(sheet, PlagueMarshalArt.Mould(f, f), 4 + f * 50, 385, ground);
                TwinBlit(sheet, PlagueMarshalArt.SmallRat(f), 4 + f * 18, 138, ground);
                TwinBlit(sheet, PlagueMarshalArt.SmallRat(f, true), 90 + f * 18, 138, ground);
                TwinBlit(sheet, PlagueMarshalArt.BannerStand(f * 2), 4 + f * 52, 160, ground);
            }
            for (int m = 0; m < PlagueMarshalArt.MawSteps; m++) TwinBlit(sheet, PlagueMarshalArt.Maw(m), 4 + m * 76, 236, ground);
            for (int m = 0; m < 7; m++) TwinBlit(sheet, PlagueMarshalArt.Sprout(m, m), 210 + m * 20, 335, ground);
            for (int m = 0; m < 3; m++)
            {
                TwinBlit(sheet, PlagueMarshalArt.ClawTracks(44, m), 210 + m * 48, 360, ground);
                TwinBlit(sheet, PlagueMarshalArt.Furrow(m), 210 + m * 48, 410, ground);
            }
            // A patch of rot, ragged.
            bool Spoilt(int x, int y) => x >= 0 && y >= 0 && x < 13 && y < 6 && (x - 6) * (x - 6) / 36f + (y - 2.5f) * (y - 2.5f) / 7f < 1.05f && (x * 7 + y * 5) % 11 != 0;
            for (int y = 0; y < 6; y++)
                for (int x = 0; x < 13; x++)
                    if (Spoilt(x, y))
                        TwinBlit(sheet, PlagueMarshalArt.RotTile((Spoilt(x + 1, y) ? 1 : 0) | (Spoilt(x, y - 1) ? 2 : 0) | (Spoilt(x - 1, y) ? 4 : 0) | (Spoilt(x, y + 1) ? 8 : 0), (x * 5 + y * 3) % PlagueMarshalArt.RotVariants, (x + y) % 4), 215 + x * 16, 206 + y * 16, ground);
            TwinBlit(sheet, PlagueMarshalArt.HelmPicture(true), 340, 10, ground);
            TwinBlit(sheet, PlagueMarshalArt.HelmPicture(false), 340, 50, ground);
            TwinBlit(sheet, PlagueMarshalArt.HelmPicture(false, true), 340, 90, ground);
            Png.Save(TwinScaled(sheet, 3), path);
        }

        static bool MarshalSounds(string folder)
        {
            Directory.CreateDirectory(folder);
            bool fine = true;
            foreach (Sound sound in Enum.GetValues(typeof(Sound)))
            {
                if (!sound.ToString().StartsWith("Marshal")) continue;
                var samples = SoundArt.Make(sound);
                float peak = samples.Length == 0 ? 0 : samples.Max(Math.Abs);
                if (samples.Length == 0 || peak < 0.05f || peak > 1.0001f || samples.Any(float.IsNaN))
                {
                    Console.WriteLine($"marshal sound {sound}: bad (length {samples.Length}, peak {peak:0.00})");
                    fine = false;
                }
                Wav.Save(samples, SoundArt.SampleRate, Path.Combine(folder, sound.ToString().Substring(7) + ".wav"));
            }
            return fine;
        }

        public static bool PlagueMarshal(string folder, bool quick)
        {
            Directory.CreateDirectory(folder);
            var ground = new Rgba(86, 90, 70);
            var groundDark = new Rgba(74, 78, 60);
            int W = PlagueMarshalArt.Width, H = PlagueMarshalArt.Height;
            var views = new[] { BossView.Side, BossView.FrontSide, BossView.Front, BossView.BackSide, BossView.Back };
            // Large, cut to the body.
            const int cut = 120, large = 4;
            var look = new PixelImage(views.Length * cut * large, H * large);
            for (int v = 0; v < views.Length; v++)
            {
                var one = new PixelImage(cut, H);
                TwinBlit(one, PlagueMarshalArt.Draw(views[v], MarshalPose.Idle, 0), -(W - cut) / 2, 0, v % 2 == 0 ? ground : groundDark);
                TwinBlit(look, TwinScaled(one, large), v * cut * large, 0, ground);
            }
            Png.Save(look, Path.Combine(folder, "marshal_look.png"));
            MarshalLair(Path.Combine(folder, "marshal_lair.png"));
            bool heard = MarshalSounds(Path.Combine(folder, "sounds"));
            if (!quick) Wav.Save(MusicArt.Make(Song.Of("plague_marshal", 1)), SoundArt.SampleRate, Path.Combine(folder, "sounds", "Music.wav"));

            var rows = MarshalSequences();
            const int side = 8, front = 5;
            var sheet = new PixelImage((side + front) * W, rows.Length * H);
            for (int r = 0; r < rows.Length; r++)
            {
                float total = rows[r].Steps.Sum(f => f.Seconds);
                for (int k = 0; k < side + front; k++)
                {
                    bool fromFront = k >= side;
                    int n = fromFront ? front : side, i = fromFront ? k - side : k;
                    var (pose, frame) = MarshalAt(rows[r].Steps, total * i / (n - 0.999f) * 0.999f);
                    TwinBlit(sheet, PlagueMarshalArt.Draw(fromFront ? BossView.Front : BossView.Side, pose, frame, MarshalPhase(rows[r].Name)), k * W, r * H, (r + k) % 2 == 0 ? ground : groundDark);
                }
            }
            Png.Save(sheet, Path.Combine(folder, "marshal_sheet.png"));

            var ways = new (BossView View, bool Flip)[]
            {
                (BossView.Side, false), (BossView.FrontSide, false), (BossView.Front, false), (BossView.FrontSide, true),
                (BossView.Side, true), (BossView.BackSide, true), (BossView.Back, false), (BossView.BackSide, false),
            };
            var keys = new List<(MarshalPose, int)>();
            foreach (var id in new[] { "spear_thrust", "rat_charge", "call_rats", "spore_breath", "swarm", "plague_banner", "rat_flood" })
            {
                PlagueMarshalArt.PosesOf(id, out var wind, out var blow);
                keys.Add((wind, PlagueMarshalArt.FramesOf(wind) - 1));
                keys.Add((blow, Math.Max(0, PlagueMarshalArt.StrikeFrame(blow))));
            }
            keys.Add((MarshalPose.Charge, 2));
            keys.Add((MarshalPose.Stun, 0));
            var turn = new PixelImage(ways.Length * W, keys.Count * H);
            for (int r = 0; r < keys.Count; r++)
                for (int w = 0; w < ways.Length; w++)
                    TwinBlit(turn, Flip(PlagueMarshalArt.Draw(ways[w].View, keys[r].Item1, keys[r].Item2), ways[w].Flip), w * W, r * H, (r + w) % 2 == 0 ? ground : groundDark);
            Png.Save(turn, Path.Combine(folder, "marshal_turn.png"));
            if (!quick) MarshalMotions(Path.Combine(folder, "motion"), rows, ground);
            return heard;
        }

        static void MarshalMotions(string folder, (string Name, (MarshalPose Pose, int Frame, float Seconds)[] Steps)[] rows, Rgba ground)
        {
            Directory.CreateDirectory(folder);
            int W = PlagueMarshalArt.Width, H = PlagueMarshalArt.Height, width = 2 * W;
            System.Threading.Tasks.Parallel.ForEach(rows, row =>
            {
                var frames = new List<(Rgba[] Pixels, int Centiseconds)>();
                var drawn = new Dictionary<(MarshalPose, int), Rgba[]>();
                float total = row.Steps.Sum(f => f.Seconds);
                for (float time = 0; time < total; time += 0.03f)
                {
                    var key = MarshalAt(row.Steps, time);
                    if (!drawn.TryGetValue(key, out var pixels))
                    {
                        var canvas = new PixelImage(width, H);
                        canvas.Fill(0, 0, width, H, ground);
                        TwinBlit(canvas, PlagueMarshalArt.Draw(BossView.Side, key.Pose, key.Frame, MarshalPhase(row.Name)), 0, 0, ground);
                        TwinBlit(canvas, PlagueMarshalArt.Draw(BossView.Front, key.Pose, key.Frame, MarshalPhase(row.Name)), W, 0, ground);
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
    }
}

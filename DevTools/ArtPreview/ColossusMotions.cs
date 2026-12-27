using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The royal colossus's motions (2026-12-22, ColossusArt): a sheet of every motion sampled along its time
    // (royal_colossus.png), the arms all the way round (arms.png), each motion playing (motion/*.gif) and its sounds
    // (sound/*.wav).
    static partial class Motions
    {
        static readonly Rgba HallFloor = new Rgba(58, 56, 66);

        static readonly (string Name, float WindUp, ColossusPose[] Poses)[] ColossusSequences =
        {
            ("chained_enter", 0, new[] { ColossusPose.Chained, ColossusPose.Enter }),
            ("idle", 0, new[] { ColossusPose.Idle, ColossusPose.Idle, ColossusPose.Idle }),
            ("hurt", 0, new[] { ColossusPose.Hurt }),
            ("chime", 0, new[] { ColossusPose.Idle, ColossusPose.Chime }),
            ("jam", 0, new[] { ColossusPose.Idle, ColossusPose.Jam, ColossusPose.Free }),
            ("roar", 0, new[] { ColossusPose.Roar }),
            ("hour_bell", 1.2f, new[] { ColossusPose.BellGather, ColossusPose.BellRing }),
            ("arm_slam", 0.95f, new[] { ColossusPose.SlamRaise, ColossusPose.SlamDrop }),
            ("cog_shot", 1.0f, new[] { ColossusPose.CogAim, ColossusPose.CogShoot }),
            ("wind_back", 1.0f, new[] { ColossusPose.WindTremble, ColossusPose.WindTurn }),
            ("noon_bell", 2.6f, new[] { ColossusPose.NoonGather, ColossusPose.NoonToll, ColossusPose.NoonToll, ColossusPose.NoonToll, ColossusPose.NoonToll, ColossusPose.NoonToll, ColossusPose.NoonToll }),
            ("time_stop", 2.6f, new[] { ColossusPose.StopWind, ColossusPose.StopSweep }),
            ("broken", 0, new[] { ColossusPose.Broken, ColossusPose.Wake }),
            ("die", 0, new[] { ColossusPose.Die }),
        };

        // The frames of a sequence with how long each shows; the wind-up stretched to its telegraph, the blows after it.
        static (ColossusPose Pose, int Frame, float Seconds)[] ColossusSteps((string Name, float WindUp, ColossusPose[] Poses) sequence)
        {
            var steps = new List<(ColossusPose, int, float)>();
            for (int i = 0; i < sequence.Poses.Length; i++)
            {
                var pose = sequence.Poses[i];
                float each = i == 0 && sequence.WindUp > 0 ? sequence.WindUp / ColossusArt.FramesOf(pose) : ColossusArt.FrameSeconds(pose);
                for (int f = 0; f < ColossusArt.FramesOf(pose); f++) steps.Add((pose, f, each));
            }
            return steps.ToArray();
        }

        static PixelImage ColossusOn(PixelImage whole, int scale, int cut = 0)
        {
            var sheet = new PixelImage(whole.Width * scale, (whole.Height - cut) * scale);
            for (int y = 0; y < sheet.Height; y++)
                for (int x = 0; x < sheet.Width; x++)
                {
                    var c = whole[x / scale, y / scale];
                    sheet[x, y] = HallFloor.Mix(c.WithAlpha(255), c.A / 255f);
                }
            return sheet;
        }

        public static bool Colossus(string folder)
        {
            Directory.CreateDirectory(Path.Combine(folder, "motion"));
            const int cols = 8, w = ColossusArt.WholeWidth, h = ColossusArt.WholeHeight;
            var sheet = new PixelImage(cols * w, ColossusSequences.Length * h);
            for (int row = 0; row < ColossusSequences.Length; row++)
            {
                var steps = ColossusSteps(ColossusSequences[row]);
                int phase = ColossusSequences[row].Name is "time_stop" or "broken" ? 3 : ColossusSequences[row].Name is "wind_back" or "noon_bell" ? 2 : 1;
                for (int i = 0; i < cols; i++)
                {
                    var (pose, frame, _) = steps[i * (steps.Length - 1) / (cols - 1)];
                    sheet.Draw(ColossusOn(ColossusArt.Whole(pose, frame, phase, 60 - i * 7, 300 - i * 12, 180 - i * 18), 1), i * w, row * h);
                }
                var frames = new List<(Rgba[], int)>();
                float at = 0;
                foreach (var (pose, frame, seconds) in steps)
                {
                    // The hands go on with the clock: a tick each half second.
                    float tick = (float)Math.Floor(at * 2) / 2;
                    bool still = pose is ColossusPose.Chained or ColossusPose.Die;
                    var image = ColossusOn(ColossusArt.Whole(pose, frame, phase, still ? 270 : 60 - tick * 15, still ? 270 : 300 - tick * 30, 180 - at * 75), 2);
                    var pixels = new Rgba[image.Width * image.Height];
                    for (int y = 0; y < image.Height; y++) for (int x = 0; x < image.Width; x++) pixels[y * image.Width + x] = image[x, y];
                    frames.Add((pixels, Math.Max(3, (int)Math.Round(seconds * 100))));
                    at += seconds;
                }
                Gif.Save(Path.Combine(folder, "motion", ColossusSequences[row].Name + ".gif"), w * 2, h * 2, frames);
            }
            Png.Save(sheet, Path.Combine(folder, "royal_colossus.png"));
            var arms = new PixelImage(6 * w, 2 * h);
            for (int i = 0; i < 12; i++)
                arms.Draw(ColossusOn(ColossusArt.Whole(ColossusPose.Idle, 0, i < 4 ? 1 : i < 8 ? 2 : 3, i * 30, i * 30 + 135, i * 30 + 60), 1), i % 6 * w, i / 6 * h);
            Png.Save(arms, Path.Combine(folder, "arms.png"));
            Png.Save(ColossusOn(ColossusArt.Whole(ColossusPose.Idle, 0, 1, 210, 330, 0), 5), Path.Combine(folder, "front.png"));
            ColossusLair(Path.Combine(folder, "lair.png"));
            ColossusBeats(Path.Combine(folder, "beats.png"));
            return ColossusSounds(Path.Combine(folder, "sound"));
        }

        // What its beats are drawn with (Docs/BossRework.md 4.4), of gold, ice and old bronze: the hands hung over what it
        // holds, the numbers they fall by, the wheels, and the face over the hall.
        static void ColossusBeats(string path)
        {
            var sheet = new PixelImage(3 * 240, 650);
            for (int y = 0; y < sheet.Height; y++) for (int x = 0; x < sheet.Width; x++) sheet[x, y] = HallFloor;
            for (int i = 0; i < 3; i++)
            {
                var stuff = (ClockStuff)i;
                sheet.Draw(ColossusArt.Halo(108, stuff), i * 240 + 10, 10);
                sheet.Draw(ColossusArt.Needle(220, stuff), i * 240 + 10, 240);
                for (int n = 1; n <= 12; n++) sheet.Draw(ColossusArt.Number(n, stuff), i * 240 + 10 + (n - 1) % 7 * 32, 275 + (n - 1) / 7 * 32);
                sheet.Draw(ColossusArt.Wheel(48, stuff), i * 240 + 10, 345);
                sheet.Draw(ColossusArt.Wheel(30, stuff), i * 240 + 130, 365);
            }
            sheet.Draw(ColossusArt.Pendulum(500), 10, 460);
            // The strokes it leaves, of a wedge and of a round mark.
            int right = 520;
            foreach (var field in new[] { HazardArt.Field(HazardForm.Cone, 10, 30, 0), HazardArt.Field(HazardForm.Circle, 3, 0, 0) })
            {
                var scar = field.Buffer();
                ColossusArt.TickScar(field, 7, scar, false);
                for (int y = 0; y < field.Height; y++)
                    for (int x = 0; x < field.Width; x++)
                        if (scar[(y * field.Width + x) * 4 + 3] is byte a && a > 0)
                            sheet.Blend(right + x, 460 + y, new Rgba(scar[(y * field.Width + x) * 4], scar[(y * field.Width + x) * 4 + 1], scar[(y * field.Width + x) * 4 + 2], a));
                right += field.Width + 6;
            }
            Png.Save(sheet, path);
        }

        // The hall's clock with every way its plates stand, two hands out and the colossus in the middle, as drawn in play.
        static void ColossusLair(string path)
        {
            const int size = ColossusArt.FaceSize, c = size / 2;
            var sheet = new PixelImage(size, size + 60);
            for (int y = 0; y < sheet.Height; y++) for (int x = 0; x < size; x++) sheet[x, y] = HallFloor;
            sheet.Draw(ColossusArt.Face(), 0, 0);
            sheet.Draw(ColossusArt.Ring(), 0, 0);
            for (int hour = 0; hour < World.DialPlates; hour++)
            {
                double way = hour * Math.PI / 6;
                var plate = ColossusArt.Plate(hour, hour is 0 or 1 ? 1 : hour == 2 ? 0.5f : 0, hour is 3 or 4, hour is 8 or 10 ? 1 : 0);
                sheet.Draw(plate, c + (int)Math.Round(Math.Sin(way) * World.DialPlateReach * 16) - plate.Width / 2, c - (int)Math.Round(Math.Cos(way) * World.DialPlateReach * 16) - plate.Height / 2);
            }
            sheet.Draw(ColossusArt.FloorHand(0, 150, 26, 1, false), c, c - 13);
            sheet.Draw(ColossusArt.FloorHand(2, 160, 18, 2, false), c, c + 30);
            sheet.Draw(ColossusArt.FloorHand(1, 160, 22, 0, true), c, c + 60);
            sheet.Draw(ColossusArt.Whole(ColossusPose.Idle, 0, 1, 0, 200, 0), c - ColossusArt.WholeWidth / 2, c - ColossusArt.WholeHeight + ColossusArt.WholeFloor);
            for (int i = 0; i < 14; i++)
            {
                var link = ColossusArt.Link(i % 2 == 1);
                sheet.Draw(link, 20 + i * 8, size + 20);
            }
            for (int i = 0; i < 2; i++)
            {
                var stake = new PixelImage(32, 32);
                ColossusArt.Stake(stake, i == 1, 0);
                sheet.Draw(stake, 180 + i * 50, size + 16);
            }
            Png.Save(sheet, path);
        }

        static bool ColossusSounds(string folder)
        {
            Directory.CreateDirectory(folder);
            bool good = true;
            for (var sound = Sound.ColossusTick; sound <= Sound.ColossusFall; sound++)
            {
                var samples = SoundArt.Make(sound);
                Wav.Save(samples, SoundArt.SampleRate, Path.Combine(folder, sound.ToString().ToLowerInvariant() + ".wav"));
                float peak = samples.Max(v => Math.Abs(v));
                double loud = Math.Sqrt(samples.Average(v => (double)v * v));
                Console.WriteLine($"colossus sound {sound}: {samples.Length / (float)SoundArt.SampleRate:0.00}s peak {peak:0.00} rms {loud:0.000} end {Math.Abs(samples[samples.Length - 1]):0.000}");
                if (samples.Length == 0 || float.IsNaN(peak) || peak < 0.1f || peak > 1) good = false;
            }
            return good;
        }
    }
}

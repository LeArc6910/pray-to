using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.Core;

namespace Game.Client
{
    // LookPage giantcheck <file>: every picture of the four giants (each way, pose, frame and phase) as a line with its sum,
    // so that two checkouts can be told apart to the pixel, and what a picture costs. LOOK_PLAIN=1 draws them the old way.
    // LOOK_GIANT=<name> takes only that one.
    static partial class Looks
    {
        static void GiantCheck(Shots shots)
        {
            string to = Environment.GetCommandLineArgs().Last();
            bool plain = Environment.GetEnvironmentVariable("LOOK_PLAIN") == "1";
            string only = Environment.GetEnvironmentVariable("LOOK_GIANT");
            foreach (var type in new[] { typeof(LavaTitanArt), typeof(VeinEaterArt), typeof(SerpentArt), typeof(ColossusArt) })
                if (plain) type.GetField("Detailed", BindingFlags.Public | BindingFlags.Static)?.SetValue(null, false);
            var views = (BossView[])Enum.GetValues(typeof(BossView));
            IEnumerable<(string, Func<PixelImage>)> All<TPose>(Func<TPose, int> frames, Func<BossView, TPose, int, int, PixelImage> draw, int phases) where TPose : Enum =>
                from TPose pose in Enum.GetValues(typeof(TPose)) from v in views from f in Enumerable.Range(0, frames(pose)) from ph in Enumerable.Range(1, phases)
                select ($"{pose} {v} {f} {ph}", (Func<PixelImage>)(() => draw(v, pose, f, ph)));
            var sets = new Dictionary<string, IEnumerable<(string Name, Func<PixelImage> Draw)>>
            {
                ["lavatitan"] = All<LavaTitanPose>(LavaTitanArt.FramesOf, (v, p, f, ph) => LavaTitanArt.Draw(v, p, f, ph), 3),
                ["veineater"] = All<VeinPose>(VeinEaterArt.FramesOf, (v, p, f, ph) => VeinEaterArt.Draw(v, p, f, ph, ph == 3 && f % 2 == 1, (VeinOre)(f % 4)), 3),
                ["tideserpent"] = All<SerpentPose>(SerpentArt.FramesOf, (v, p, f, ph) => SerpentArt.Draw(v, p, f, ph), 3)
                    .Concat(from f in Enumerable.Range(0, 8) from ph in Enumerable.Range(1, 3) select ($"Loop {f} {ph}", (Func<PixelImage>)(() => SerpentArt.Loop(f, ph))))
                    .Concat(from f in Enumerable.Range(0, 8) from ph in Enumerable.Range(1, 3) select ($"Knot {f} {ph}", (Func<PixelImage>)(() => SerpentArt.Knot(f, ph))))
                    .Concat(from l in (SerpentArt.BackLayer[])Enum.GetValues(typeof(SerpentArt.BackLayer)) from way in Enumerable.Range(0, SerpentArt.BackWays) from part in Enumerable.Range(0, 3) from ph in Enumerable.Range(1, 3)
                            select ($"Back {l} {way} {part} {ph}", (Func<PixelImage>)(() => SerpentArt.Back(l, way, part, 1, 1, ph))))
                    .Concat(from way in Enumerable.Range(0, 8) from part in Enumerable.Range(0, 3) select ($"Crest {way} {part}", (Func<PixelImage>)(() => SerpentArt.Crest(way, part, 1)))),
                ["royalcolossus"] = (from ColossusPose pose in Enum.GetValues(typeof(ColossusPose)) from f in Enumerable.Range(0, ColossusArt.FramesOf(pose)) from ph in Enumerable.Range(1, 4)
                        select ($"{pose} {f} {ph}", (Func<PixelImage>)(() => ColossusArt.Draw(pose, f, ph))))
                    .Concat(from hand in Enumerable.Range(0, 3) from turn in Enumerable.Range(0, 48) from lift in Enumerable.Range(0, 3) select ($"Arm {hand} {turn} {lift}", (Func<PixelImage>)(() => ColossusArt.Arm(hand, turn, lift, turn % 5 == 0))))
            };
            using var log = new StreamWriter(to);
            foreach (var (boss, set) in sets)
            {
                if (only != null && only != boss) continue;
                var watch = new Stopwatch();
                int n = 0;
                foreach (var (name, draw) in set)
                {
                    if (n == 40) watch.Restart();
                    watch.Start();
                    var picture = draw();
                    watch.Stop();
                    n++;
                    ulong sum = 14695981039346656037;
                    for (int y = 0; y < picture.Height; y++)
                        for (int x = 0; x < picture.Width; x++) { var c = picture[x, y]; foreach (byte b in new[] { c.R, c.G, c.B, c.A }) sum = (sum ^ b) * 1099511628211; }
                    log.WriteLine($"{boss} {name} {sum:x16}");
                }
                Console.WriteLine($"{boss} {n} pictures, {watch.Elapsed.TotalMilliseconds / Math.Max(1, n - 40):0.000} ms each");
            }
        }
    }
}

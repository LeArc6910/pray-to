using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Client
{
    // The gate twins' motions (2026-12-22, GateTwinsArt), Frost and Ember each: a sheet of every motion sampled along
    // its time, side and front (gate_twins_<frost|ember>.png), the same playing (gate_twins.gif), the key poses turned
    // eight ways for both (gate_twins_turn.png), what they leave in the hall (gate_twins_fx.png), their sounds
    // (sound/*.wav), and how far the helm, the hand and the body move from frame to frame (gate_twins_continuity.txt).
    static partial class Motions
    {
        static (string Name, (GateTwinsPose Pose, int Frame, float Seconds)[] Steps)[] TwinSequences(bool ember)
        {
            (GateTwinsPose, int, float)[] Run(GateTwinsPose pose, float seconds, int from = 0, int to = -1)
            {
                int last = to < 0 ? GateTwinsArt.FramesOf(pose) - 1 : to;
                return Enumerable.Range(from, last - from + 1).Select(f => (pose, f, seconds)).ToArray();
            }
            (GateTwinsPose, int, float)[] Blow(GateTwinsPose pose) =>
                Enumerable.Range(0, GateTwinsArt.FramesOf(pose)).Select(f => (pose, f, GateTwinsArt.FrameSeconds(pose, f))).ToArray();
            (GateTwinsPose, int, float)[] Goes(int foot) =>
                Run(GateTwinsPose.Walk, (ember ? 0.4f : 0.32f) / GateTwinsArt.StepGoes, foot * GateTwinsArt.StepFrames, foot * GateTwinsArt.StepFrames + GateTwinsArt.StepGoes - 1);
            var rest = new[] { (GateTwinsPose.Idle, 0, 0.3f) };
            (string, (GateTwinsPose, int, float)[]) Attack(string id, float windUp)
            {
                GateTwinsArt.PosesOf(id, out var wind, out var blow);
                return (id, rest.Concat(Run(wind, windUp / GateTwinsArt.FramesOf(wind))).Concat(Blow(blow)).ToArray());
            }
            var rows = new List<(string, (GateTwinsPose, int, float)[])>
            {
                ("asleep, enter", new[] { (GateTwinsPose.Asleep, 0, 0.5f) }.Concat(Blow(GateTwinsPose.Enter)).Concat(rest).ToArray()),
                ("idle", Run(GateTwinsPose.Idle, (ember ? 2.9f : 3.6f) / GateTwinsArt.IdleFrames)),
                // Three steps, one foot and the other, and checked.
                ("walk", Goes(0).Concat(Goes(1)).Concat(Goes(0)).Concat(Run(GateTwinsPose.Walk, GateTwinsArt.SettleSeconds, GateTwinsArt.StepGoes, GateTwinsArt.StepFrames - 1)).ToArray()),
                ("hurt", rest.Concat(Blow(GateTwinsPose.Hurt)).ToArray()),
                ("roar", rest.Concat(Run(GateTwinsPose.Roar, 0.06f, 0, GateTwinsArt.RoarRise - 1)).Concat(Run(GateTwinsPose.Roar, 0.08f, GateTwinsArt.RoarRise)).Concat(Run(GateTwinsPose.Roar, 0.08f, GateTwinsArt.RoarRise)).ToArray()),
                ("downed (0 to 1)", Run(GateTwinsPose.Downed, 10f / GateTwinsArt.FramesOf(GateTwinsPose.Downed))),
                ("revive", new[] { (GateTwinsPose.Downed, 0, 0.3f) }.Concat(Blow(GateTwinsPose.Revive)).ToArray()),
                ("broken (a finisher dodged)", rest.Concat(Run(GateTwinsPose.Broken, 0.06f, 0, GateTwinsArt.BrokenFall - 1)).Concat(Run(GateTwinsPose.Broken, 0.16f, GateTwinsArt.BrokenFall)).ToArray()),
                ("die", rest.Concat(Blow(GateTwinsPose.Die)).ToArray()),
            };
            if (!ember)
            {
                rows.Add(Attack("ice_lance", 0.7f));
                rows.Add(Attack("frost_rush", 0.8f));
                rows.Add(Attack("frost_sweep", 0.6f));
                rows.Add(Attack("ice_shard", 0.9f));
                rows.Add(Attack("frost_mirror", 1.6f));
            }
            else
            {
                rows.Add(Attack("ember_spiral", 0.8f));
                rows.Add(Attack("fire_wall", 0.9f));
                rows.Add(Attack("ember_sweep", 0.6f));
                rows.Add(Attack("cinder_fall", 1.0f));
            }
            rows.Add(Attack("bound_cord", 0.8f));
            rows.Add(Attack("mirror_step", 0.7f));
            rows.Add(Attack("ice_and_ash", 1.0f));
            rows.Add(Attack("door_vow", 2.2f));
            return rows.ToArray();
        }

        static (GateTwinsPose Pose, int Frame) TwinAt((GateTwinsPose Pose, int Frame, float Seconds)[] steps, float at)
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

        static void TwinBlit(PixelImage sheet, PixelImage image, int ox, int oy, Rgba ground)
        {
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var c = image[x, y];
                    if (!sheet.Inside(ox + x, oy + y)) continue;
                    sheet[ox + x, oy + y] = c.A == 255 ? c : c.A == 0 ? ground : ground.Mix(c.WithAlpha(255), c.A / 255f);
                }
        }

        static PixelImage TwinScaled(PixelImage image, int scale)
        {
            var result = new PixelImage(image.Width * scale, image.Height * scale);
            for (int y = 0; y < result.Height; y++)
                for (int x = 0; x < result.Width; x++) result[x, y] = image[x / scale, y / scale];
            return result;
        }

        public static bool GateTwins(string folder)
        {
            Directory.CreateDirectory(folder);
            var ground = new Rgba(58, 54, 62);
            var groundDark = new Rgba(46, 43, 50);
            int W = GateTwinsArt.Width, H = GateTwinsArt.Height;
            int jumps = 0;
            var report = new System.Text.StringBuilder();
            var gifRows = new List<((GateTwinsPose, int, float)[] Steps, bool Ember)>();
            foreach (bool ember in new[] { false, true })
            {
                var rows = TwinSequences(ember);
                // The sheet: each motion sampled at nine moments of its time from the side, then five from the front.
                const int side = 9, front = 5;
                var sheet = new PixelImage((side + front) * W, rows.Length * H);
                for (int r = 0; r < rows.Length; r++)
                {
                    float total = rows[r].Steps.Sum(f => f.Seconds);
                    for (int k = 0; k < side + front; k++)
                    {
                        bool fromFront = k >= side;
                        int n = fromFront ? front : side, i = fromFront ? k - side : k;
                        var (pose, frame) = TwinAt(rows[r].Steps, total * i / (n - 0.999f) * 0.999f);
                        TwinBlit(sheet, GateTwinsArt.Draw(fromFront ? BossView.Front : BossView.Side, pose, frame, ember), k * W, r * H, (r + (fromFront ? 1 : 0)) % 2 == 0 ? ground : groundDark);
                    }
                }
                Png.Save(sheet, Path.Combine(folder, $"gate_twins_{(ember ? "ember" : "frost")}.png"));
                foreach (var row in rows) gifRows.Add((row.Steps, ember));

                // Continuity: how far things move between frames on a fixed view.
                foreach (var row in rows)
                    foreach (var view in new[] { BossView.Side, BossView.Front })
                    {
                        report.AppendLine($"## {(ember ? "ember" : "frost")} {row.Name} ({view})");
                        GateTwinsArt.Joints? last = null;
                        (GateTwinsPose, int) lastStep = default;
                        foreach (var step in row.Steps)
                        {
                            var j = GateTwinsArt.JointsOf(view, step.Pose, step.Frame, ember);
                            string line = $"{step.Pose}{step.Frame,-3} head {j.HeadX,5:0} {j.HeadY,5:0} hand {j.HandX,5:0} {j.HandY,5:0} tip {j.TipX,5:0} {j.TipY,5:0} body {j.Left}-{j.Right} {j.Top}-{j.Bottom}";
                            if (last is GateTwinsArt.Joints l && lastStep != (step.Pose, step.Frame) && j.Bottom >= 0 && l.Bottom >= 0)
                            {
                                float head = Distance(j.HeadX - l.HeadX, j.HeadY - l.HeadY), hand = Distance(j.HandX - l.HandX, j.HandY - l.HandY);
                                bool swing = GateTwinsArt.Swinging(step.Pose, step.Frame);
                                bool changing = step.Pose == GateTwinsPose.Die || step.Pose == GateTwinsPose.Downed && step.Frame == 0;
                                bool jump = head > (swing ? 12 : 5) || hand > (swing ? 24 : 8) || !changing && Math.Abs(j.Top - l.Top) > (swing ? 14 : 6);
                                line += $"   move head {head,4:0.0} hand {hand,4:0.0}" + (jump ? "   <<< JUMP" : "");
                                if (jump) jumps++;
                            }
                            report.AppendLine(line);
                            last = j;
                            lastStep = (step.Pose, step.Frame);
                        }
                    }
            }
            report.Insert(0, $"jumps: {jumps}\n\n");
            File.WriteAllText(Path.Combine(folder, "gate_twins_continuity.txt"), report.ToString());
            Console.WriteLine($"gate twins continuity: {jumps} jumps (gate_twins_continuity.txt)");

            TwinTurn(Path.Combine(folder, "gate_twins_turn.png"), ground, groundDark);
            TwinFx(Path.Combine(folder, "gate_twins_fx.png"), ground);
            TwinDuo(Path.Combine(folder, "gate_twins_duo.png"), ground);
            TwinGif(Path.Combine(folder, "gate_twins.gif"), ground);
            TwinMotions(Path.Combine(folder, "motion"), ground);
            return TwinSounds(Path.Combine(folder, "sound"));
        }

        // Both twins, the key poses turned eight ways (the way WorldView picks a view and mirrors it).
        static void TwinTurn(string path, Rgba ground, Rgba groundDark)
        {
            var ways = new (BossView View, bool Flip)[]
            {
                (BossView.Side, false), (BossView.FrontSide, false), (BossView.Front, false), (BossView.FrontSide, true),
                (BossView.Side, true), (BossView.BackSide, true), (BossView.Back, false), (BossView.BackSide, false),
            };
            int Last(GateTwinsPose pose) => GateTwinsArt.FramesOf(pose) - 1;
            int Strike(GateTwinsPose pose) => GateTwinsArt.StrikeFrame(pose);
            var poses = new (GateTwinsPose Pose, int Frame, bool Ember)[]
            {
                (GateTwinsPose.Idle, 0, false), (GateTwinsPose.Idle, 0, true), (GateTwinsPose.Walk, 2, false), (GateTwinsPose.Walk, 2, true),
                (GateTwinsPose.Asleep, 0, false), (GateTwinsPose.Asleep, 0, true), (GateTwinsPose.Downed, 60, false), (GateTwinsPose.Downed, 60, true),
                (GateTwinsPose.LanceAim, Last(GateTwinsPose.LanceAim), false), (GateTwinsPose.LanceThrust, Strike(GateTwinsPose.LanceThrust), false),
                (GateTwinsPose.SweepBack, Last(GateTwinsPose.SweepBack), true), (GateTwinsPose.SweepCut, Strike(GateTwinsPose.SweepCut) - 1, true),
                (GateTwinsPose.ShardPlant, Strike(GateTwinsPose.ShardPlant), false), (GateTwinsPose.CinderFall, Strike(GateTwinsPose.CinderFall), true),
                (GateTwinsPose.MirrorBeam, Strike(GateTwinsPose.MirrorBeam), false), (GateTwinsPose.WallBack, Last(GateTwinsPose.WallBack), true),
                (GateTwinsPose.VowCross, Last(GateTwinsPose.VowCross), false), (GateTwinsPose.VowCross, Last(GateTwinsPose.VowCross), true),
                (GateTwinsPose.Broken, GateTwinsArt.BrokenFall, false), (GateTwinsPose.Broken, GateTwinsArt.BrokenFall, true),
            };
            int W = GateTwinsArt.Width, H = GateTwinsArt.Height;
            var turn = new PixelImage(ways.Length * W, poses.Length * H);
            for (int r = 0; r < poses.Length; r++)
                for (int w = 0; w < ways.Length; w++)
                    TwinBlit(turn, Flip(GateTwinsArt.Draw(ways[w].View, poses[r].Pose, poses[r].Frame, poses[r].Ember), ways[w].Flip), w * W, r * H, (r + w) % 2 == 0 ? ground : groundDark);
            Png.Save(turn, path);
        }

        // The two together as the hall shows them: asleep back to back, the cord caught between the sword points, the
        // vow with the swords crossed, the fall with the points met.
        static void TwinDuo(string path, Rgba ground)
        {
            int W = GateTwinsArt.Width, H = GateTwinsArt.Height;
            var scenes = new (GateTwinsPose Pose, int Frame, int Apart, bool Outward)[]
            {
                (GateTwinsPose.Asleep, 0, 22, true),
                (GateTwinsPose.CordBind, GateTwinsArt.StrikeFrame(GateTwinsPose.CordBind), 96, false),
                (GateTwinsPose.VowCross, GateTwinsArt.FramesOf(GateTwinsPose.VowCross) - 1, 34, false),
                (GateTwinsPose.VowRelease, GateTwinsArt.StrikeFrame(GateTwinsPose.VowRelease), 34, false),
                (GateTwinsPose.Die, GateTwinsArt.FallKnelt + 4, 62, false),
                (GateTwinsPose.Downed, 62, 70, false),
            };
            const int cell = 224;
            var sheet = new PixelImage(scenes.Length * cell, H + 8);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, ground);
            for (int s = 0; s < scenes.Length; s++)
            {
                var (pose, frame, apart, outward) = scenes[s];
                int middle = s * cell + cell / 2;
                // Frost on the left facing right, Ember on the right facing left (outward: the other way, back to back).
                var frost = Flip(GateTwinsArt.Draw(BossView.Side, pose, frame, false), outward);
                var emberPose = pose == GateTwinsPose.Downed ? GateTwinsPose.Idle : pose;
                var ember = Flip(GateTwinsArt.Draw(BossView.Side, emberPose, pose == GateTwinsPose.Downed ? 0 : frame, true), !outward);
                var layer = new PixelImage(cell, H);
                layer.Draw(frost, cell / 2 - apart / 2 - W / 2, 0);
                layer.Draw(ember, cell / 2 + apart / 2 - W / 2, 0);
                if (pose == GateTwinsPose.CordBind)
                {
                    var a = GateTwinsArt.JointsOf(BossView.Side, pose, frame, false);
                    int from = cell / 2 - apart / 2 - W / 2 + (int)a.TipX, to = cell / 2 + apart / 2 - W / 2 + (W - 1 - (int)a.TipX);
                    var cord = GateTwinsArt.Cord(1);
                    for (int x = from; x <= to; x++)
                        for (int y = 0; y < GateTwinsArt.CordHeight; y++)
                            layer.Blend(x, (int)a.TipY - GateTwinsArt.CordHeight / 2 + y, cord[(x - from) % GateTwinsArt.CordWidth, y]);
                }
                TwinBlit(sheet, layer, middle - cell / 2, 4, ground);
            }
            Png.Save(sheet, path);
        }

        static void TwinFx(string path, Rgba ground)
        {
            const int scale = 3;
            var sheet = new PixelImage(560, 300);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, ground);
            void Put(PixelImage image, int x, int y, int by = scale) => TwinBlit(sheet, TwinScaled(image, by), x, y, ground);
            // The cord: four frames, each laid three tiles long; then drawn tight.
            for (int f = 0; f < GateTwinsArt.CordFrames; f++)
            {
                var strip = new PixelImage(GateTwinsArt.CordWidth * 2, GateTwinsArt.CordHeight);
                for (int k = 0; k < 2; k++) strip.Draw(GateTwinsArt.Cord(f, f == 3 ? 0 : 0), k * GateTwinsArt.CordWidth, 0);
                Put(strip, 8 + (f % 2) * 204, 8 + (f / 2) * 40);
            }
            var tight = new PixelImage(GateTwinsArt.CordWidth * 2, GateTwinsArt.CordHeight);
            for (int k = 0; k < 2; k++) tight.Draw(GateTwinsArt.Cord(0, 1), k * GateTwinsArt.CordWidth, 0);
            Put(tight, 8, 88);
            // Ice wall cells: four cuts in a row as a wall, then cracking.
            for (int v = 0; v < 4; v++) Put(GateTwinsArt.IceWall(v), 8 + v * 16 * scale, 136);
            for (int v = 0; v < 3; v++) Put(GateTwinsArt.IceWall(v, 0.4f + 0.3f * v), 216 + v * (16 * scale + 6), 136);
            // Breaking.
            for (int k = 0; k < 6; k++) Put(GateTwinsArt.IceWallBreak(k / 5.5f), 8 + k * 68, 192, 2);
            // Mirrors: rising, standing, glinting, lit.
            Put(GateTwinsArt.Mirror(false, 0, 0.35f), 420, 4);
            Put(GateTwinsArt.Mirror(false, 0, 0.7f), 420 + 60, 4);
            Put(GateTwinsArt.Mirror(false, 3), 420, 128);
            Put(GateTwinsArt.Mirror(true, 2), 420 + 66, 128);
            Png.Save(sheet, path);

            // The hall: the gate dark, half lit and blazing; the wall down the middle, each shape as a run of cells
            // (ends finished) and a lone cell.
            var lair = new PixelImage(3 * (GateTwinsArt.GateWidth + 8) * 2 + 8 + 5 * 44, 2 * GateTwinsArt.GateHeight + 40);
            lair.Fill(0, 0, lair.Width, lair.Height, ground);
            for (int g = 0; g < 3; g++)
                TwinBlit(lair, TwinScaled(g == 0 ? GateTwinsArt.BlackGate() : GateTwinsArt.BlackGate(g * 0.5f), 2), 8 + g * (GateTwinsArt.GateWidth + 8) * 2, 20, ground);
            int wallX = 3 * (GateTwinsArt.GateWidth + 8) * 2 + 16;
            for (int run = 0; run < 4; run++)
            {
                int cells = run == 3 ? 1 : 5;
                var column = new PixelImage(16, 16 * cells + 14);
                for (int c = 0; c < cells; c++)
                    column.Draw(GateTwinsArt.IceWall(run == 3 ? 1 : run + c, c > 0, c < cells - 1), 0, c * 16);
                TwinBlit(lair, TwinScaled(column, 2), wallX + run * 44, 8, ground);
            }
            Png.Save(lair, path.Replace("_fx.png", "_lair.png"));

            TwinMarks(path.Replace("_fx.png", "_marks.png"), ground);

            // The ghosts of the step, both twins, fading.
            int W = GateTwinsArt.Width, H = GateTwinsArt.Height;
            var ghosts = new PixelImage(5 * W, 2 * H);
            for (int e = 0; e < 2; e++)
                for (int k = 0; k < 5; k++)
                    TwinBlit(ghosts, GateTwinsArt.StepGhost(BossView.Side, e == 1, k / 4.5f), k * W, e * H, ground);
            Png.Save(ghosts, path.Replace("_fx.png", "_ghost.png"));
        }

        // What the pair leave (Docs/BossRework.md 4.2): a row for each colour of brands, their rings and the floor's seal; the
        // ground of the two colours; then the blades, plumes, the lance and the door's leaves as they stand up.
        static void TwinMarks(string path, Rgba ground)
        {
            const int gap = 6;
            var rows = new List<List<PixelImage>>();
            foreach (bool ember in new[] { false, true })
            {
                rows.Add(new List<PixelImage> { GateTwinsArt.BrandSign(ember, 0), GateTwinsArt.BrandSign(ember, 1), GateTwinsArt.BrandRing(ember, 0, 0), GateTwinsArt.BrandRing(ember, 2, 0), GateTwinsArt.FloorSeal(ember, 0) });
                rows.Add(Enumerable.Range(0, 8).Select(k => GateTwinsArt.TintTile(ember, k < 4 ? 15 : k, k % 4, 0)).ToList());
                rows.Add(new List<PixelImage> { GateTwinsArt.DoorLeaf(ember, 2, 0), GateTwinsArt.DoorLeaf(ember, GateTwinsArt.LeafSteps - 1, 0), GateTwinsArt.DoorLeaf(ember, GateTwinsArt.LeafSteps - 1, 2) });
            }
            rows.Add(Enumerable.Range(0, 6).Select(k => GateTwinsArt.Blade(k % 4, k * 9 / 5)).ToList());
            rows.Add(Enumerable.Range(0, 6).Select(k => GateTwinsArt.Plume(k % 4, k * 9 / 5)).ToList());
            rows.Add(new List<PixelImage> { GateTwinsArt.Lance(0), GateTwinsArt.Lance(1) });
            // Its mirror (Docs/BossPersonality.md): the floor either side of the seam, the seam, a likeness, treads, breath, cinders.
            rows.Add(Enumerable.Range(-2, 4).Select(c => GateTwinsArt.HallPiece(c, 0, 0xFFFF, 8)).ToList());
            rows.Add(Enumerable.Range(0, 12).Select(k => GateTwinsArt.Seam(k % 4, k / 4)).ToList());
            rows.Add(new[] { false, true }.Select(e => GateTwinsArt.Likeness(GateTwinsArt.Draw(BossView.Side, GateTwinsPose.Idle, 0, e, 1), !e)).ToList());
            rows.Add(Enumerable.Range(0, 5).SelectMany(k => new[] { GateTwinsArt.SootStep(k, k % 4), GateTwinsArt.RimeStep(k, k % 4) }).ToList());
            rows.Add(Enumerable.Range(0, 8).Select(k => GateTwinsArt.Breath(k, 1)).ToList());
            rows.Add(Enumerable.Range(0, 9).Select(k => GateTwinsArt.Cinder(k % 4, 2 - k / 3, k % 4)).ToList());
            var sheet = new PixelImage(gap + rows.Max(row => row.Sum(i => i.Width * 2 + gap)), gap + rows.Sum(row => row.Max(i => i.Height) * 2 + gap));
            sheet.Fill(0, 0, sheet.Width, sheet.Height, ground);
            int y = gap;
            foreach (var row in rows)
            {
                int x = gap;
                foreach (var image in row)
                {
                    TwinBlit(sheet, TwinScaled(image, 2), x, y, ground);
                    x += image.Width * 2 + gap;
                }
                y += row.Max(i => i.Height) * 2 + gap;
            }
            Png.Save(sheet, path);
        }

        // Frost's motions on the left, Ember's on the right, each playing in turn, at twice the size.
        static void TwinGif(string path, Rgba ground)
        {
            int W = GateTwinsArt.Width, H = GateTwinsArt.Height;
            var frames = new List<(Rgba[] Pixels, int Centiseconds)>();
            var frost = TwinSequences(false);
            var ember = TwinSequences(true);
            int width = 4 * W, height = H;
            for (int r = 0; r < Math.Max(frost.Length, ember.Length); r++)
            {
                var a = frost[Math.Min(r, frost.Length - 1)].Steps;
                var b = ember[Math.Min(r, ember.Length - 1)].Steps;
                float longest = Math.Max(a.Sum(f => f.Seconds), b.Sum(f => f.Seconds));
                for (float time = 0; time < longest; time += 0.04f)
                {
                    var canvas = new PixelImage(width, height);
                    canvas.Fill(0, 0, width, height, ground);
                    var (pa, fa) = TwinAt(a, Math.Min(time, a.Sum(f => f.Seconds) - 0.001f));
                    var (pb, fb) = TwinAt(b, Math.Min(time, b.Sum(f => f.Seconds) - 0.001f));
                    TwinBlit(canvas, GateTwinsArt.Draw(BossView.Side, pa, fa, false), 0, 0, ground);
                    TwinBlit(canvas, GateTwinsArt.Draw(BossView.Front, pa, fa, false), W, 0, ground);
                    TwinBlit(canvas, GateTwinsArt.Draw(BossView.Side, pb, fb, true), 2 * W, 0, ground);
                    TwinBlit(canvas, GateTwinsArt.Draw(BossView.Front, pb, fb, true), 3 * W, 0, ground);
                    var pixels = new Rgba[width * height];
                    for (int y = 0; y < height; y++)
                        for (int x = 0; x < width; x++) pixels[y * width + x] = canvas[x, y];
                    frames.Add((pixels, 4));
                }
            }
            Gif.Save(path, width, height, frames);
        }

        // Each motion as a moving picture of its own at its true speed, from the side and the front (motion/), for the
        // check page the person ticks (Docs/EndgameHandover.md 6).
        static void TwinMotions(string folder, Rgba ground)
        {
            Directory.CreateDirectory(folder);
            int W = GateTwinsArt.Width, H = GateTwinsArt.Height, width = 2 * W;
            foreach (bool ember in new[] { false, true })
                foreach (var (name, steps) in TwinSequences(ember))
                {
                    var frames = new List<(Rgba[] Pixels, int Centiseconds)>();
                    float total = steps.Sum(f => f.Seconds);
                    for (float time = 0; time < total; time += 0.04f)
                    {
                        var canvas = new PixelImage(width, H);
                        canvas.Fill(0, 0, width, H, ground);
                        var (pose, frame) = TwinAt(steps, time);
                        TwinBlit(canvas, GateTwinsArt.Draw(BossView.Side, pose, frame, ember), 0, 0, ground);
                        TwinBlit(canvas, GateTwinsArt.Draw(BossView.Front, pose, frame, ember), W, 0, ground);
                        var pixels = new Rgba[width * H];
                        for (int y = 0; y < H; y++)
                            for (int x = 0; x < width; x++) pixels[y * width + x] = canvas[x, y];
                        frames.Add((pixels, 4));
                    }
                    Gif.Save(Path.Combine(folder, $"{(ember ? "ember" : "frost")}_{name.Split(' ', ',')[0]}.gif"), width, H, frames);
                }
        }

        static bool TwinSounds(string folder)
        {
            Directory.CreateDirectory(folder);
            var sounds = new (string Name, float[] Samples)[]
            {
                ("ice_crack_small", SoundArt.GateIceCrack(0.2f)), ("ice_crack_burst", SoundArt.GateIceCrack(1)),
                ("embers", SoundArt.GateEmbers()), ("embers_wall", SoundArt.GateEmbers(1.2f, 1)),
                ("cord_hum", SoundArt.GateCordHum()), ("cord_hum_strained", SoundArt.GateCordHum(1)),
                ("revive_pulse_0", SoundArt.GateRevivePulse(0)), ("revive_pulse_50", SoundArt.GateRevivePulse(0.5f)), ("revive_pulse_100", SoundArt.GateRevivePulse(1)),
                ("revived", SoundArt.GateRevived()), ("entrance", SoundArt.GateEntrance()),
                ("frost_mirror_charge", SoundArt.GateFrostMirrorCharge()), ("frost_mirror_fire", SoundArt.GateFrostMirrorFire()),
                ("likeness", SoundArt.GateLikenessRises()), ("ember_stride", SoundArt.GateEmberStride()),
                ("door_vow_charge", SoundArt.GateDoorVowCharge()), ("door_vow_release", SoundArt.GateDoorVowRelease()),
            };
            bool fine = true;
            foreach (var (name, samples) in sounds)
            {
                float peak = samples.Length == 0 ? 0 : samples.Max(Math.Abs);
                if (samples.Length == 0 || peak < 0.05f || peak > 1.0001f || samples.Any(float.IsNaN))
                {
                    Console.WriteLine($"gate twins sound {name}: bad (length {samples.Length}, peak {peak:0.00})");
                    fine = false;
                }
                Wav.Save(samples, SoundArt.SampleRate, Path.Combine(folder, name + ".wav"));
            }
            Console.WriteLine($"gate twins sounds: {sounds.Length} written" + (fine ? "" : " (some bad)"));
            return fine;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Client
{
    // The black-winged apostle's motions (EB10, FallenApostleArt): the rest large from the five sides
    // (apostle_look.png), every motion sampled along its time, side and front (apostle_sheet.png), the key poses from
    // the five sides (apostle_turn.png), the yard's things (apostle_lair.png), every motion moving (motion/*.gif, for
    // the check page), the sounds, and how far the head and the hand go from frame to frame (apostle_continuity.txt).
    static partial class Motions
    {
        static (string Name, (ApostlePose Pose, int Frame, float Seconds)[] Steps)[] ApostleSequences()
        {
            string bosses = Program.FindFolder(Path.Combine("Assets", "_Project", "Data", "Bosses")), beasts = Program.FindFolder(Path.Combine("Assets", "_Project", "Data", "Monsters"));
            string Read(string folder, string file) => File.ReadAllText(Path.Combine(folder, file));
            var monsters = Core.MonsterSheet.Parse(Read(beasts, Core.MonsterSheet.File), Read(beasts, Core.MonsterAttackSheet.File));
            var apostle = Core.BossSheet.Parse(Read(bosses, Core.BossSheet.BossesFile), Read(bosses, Core.BossSheet.AttacksFile), monsters, Read(bosses, Core.BossBeatSheet.BeatsFile)).Bosses.Single(b => b.Id == "fallen_apostle");
            (ApostlePose, int, float)[] Run(ApostlePose pose, float seconds, int from = 0, int to = -1)
            {
                int last = to < 0 ? FallenApostleArt.FramesOf(pose) - 1 : to;
                return Enumerable.Range(from, last - from + 1).Select(f => (pose, f, seconds)).ToArray();
            }
            (ApostlePose, int, float)[] Blow(ApostlePose pose, int to = -1) => Enumerable.Range(0, to < 0 ? FallenApostleArt.FramesOf(pose) : to).Select(f => (pose, f, FallenApostleArt.FrameSeconds(pose, f))).ToArray();
            var rest = new[] { (ApostlePose.Idle, 0, 0.3f) };
            (ApostlePose, int, float)[] All(params (ApostlePose, int, float)[][] parts) => parts.SelectMany(p => p).ToArray();
            // An attack as the sheet has it: each beat a stroke, sampled the way the view reads them.
            (string, (ApostlePose, int, float)[]) Attack(string id)
            {
                var attack = apostle.Attacks.Single(a => a.Id == id);
                var strokes = new List<ApostleStroke>();
                foreach (var beat in attack.Beats)
                {
                    if (beat.Id == "plume" || beat.Id == "cut4") continue;
                    var (aim, blow) = FallenApostleArt.BlowOfBeat(id, beat.Id);
                    for (int k = 0; k < Math.Max(1, beat.Again); k++) strokes.Add(new ApostleStroke(1, beat.Index, beat.At + k * beat.Every, beat.At + beat.Tell + k * beat.Every, aim, blow, default));
                }
                strokes.Sort((a, b) => a.Lands.CompareTo(b.Lands));
                var steps = new List<(ApostlePose, int, float)>(rest);
                float ends = strokes[^1].Lands + 0.7f;
                for (float t = 0; t < ends; t += 0.04f)
                {
                    var known = strokes.Where(b => b.Shown <= t && b.Lands > t - 1).ToList();
                    var at = attack.Shape == Core.AttackShape.Guard && t < attack.Telegraph ? (ApostlePose.GuardStance, FallenApostleArt.FrameAt(ApostlePose.GuardStance, t / attack.Telegraph))
                        : FallenApostleArt.StrokeFrame(known, t, out var pose, out int frame, out _) ? (pose, frame) : (ApostlePose.Idle, 0);
                    if (steps.Count > 1 && (steps[^1].Item1, steps[^1].Item2) == at) steps[^1] = (at.Item1, at.Item2, steps[^1].Item3 + 0.04f);
                    else steps.Add((at.Item1, at.Item2, 0.04f));
                }
                return (id, steps.ToArray());
            }
            return new (string, (ApostlePose, int, float)[])[]
            {
                ("enter", All(Blow(ApostlePose.Enter), rest)),
                ("idle", Run(ApostlePose.Idle, 0.13f)),
                ("walk", Run(ApostlePose.Walk, 0.09f)),
                ("hurt", All(rest, Blow(ApostlePose.Hurt))),
                ("roar", All(rest, Run(ApostlePose.Roar, 0.06f, 0, FallenApostleArt.RoarFrom - 1), Run(ApostlePose.Roar, 0.08f, FallenApostleArt.RoarFrom), Run(ApostlePose.Roar, 0.08f, FallenApostleArt.RoarFrom))),
                Attack("feather_fan"),
                Attack("chase_dash"),
                Attack("triple_slash"),
                Attack("feather_ring"),
                Attack("lamp_descend"),
                Attack("wing_guard"),
                Attack("feather_rain"),
                Attack("wing_charge"),
                Attack("snuff_lamp"),
                Attack("fallen_rain"),
                Attack("nameless_judgment"),
                ("spent", Run(ApostlePose.Spent, 0.13f)),
                ("death", All(rest, Blow(ApostlePose.Death))),
            };
        }

        static (ApostlePose Pose, int Frame) ApostleAt((ApostlePose Pose, int Frame, float Seconds)[] steps, float at)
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

        static int ApostlePhase(string name) => name is "snuff_lamp" or "nameless_judgment" ? 3 : 1;

        public static bool FallenApostle(string folder, string what)
        {
            Directory.CreateDirectory(folder);
            var ground = new Rgba(74, 78, 104);
            var groundDark = new Rgba(62, 66, 92);
            int W = FallenApostleArt.Width, H = FallenApostleArt.Height;
            bool all = what == null;
            var views = new[] { BossView.Side, BossView.FrontSide, BossView.Front, BossView.BackSide, BossView.Back };
            if (all || what == "look")
            {
                var look = new PixelImage(views.Length * W * 2, H * 4);
                for (int v = 0; v < views.Length; v++)
                {
                    TwinBlit(look, TwinScaled(FallenApostleArt.Draw(views[v], ApostlePose.Idle, 0), 2), v * W * 2, 0, v % 2 == 0 ? ground : groundDark);
                    TwinBlit(look, TwinScaled(FallenApostleArt.Draw(views[v], ApostlePose.Roar, FallenApostleArt.RoarFrom), 2), v * W * 2, H * 2, v % 2 == 0 ? groundDark : ground);
                }
                Png.Save(look, Path.Combine(folder, "apostle_look.png"));
            }
            var rows = ApostleSequences();
            if (all || what == "sheet")
            {
                const int side = 6, front = 5;
                var sheet = new PixelImage((side + front) * W, rows.Length * H);
                System.Threading.Tasks.Parallel.For(0, rows.Length, r =>
                {
                    float total = rows[r].Steps.Sum(f => f.Seconds);
                    for (int k = 0; k < side + front; k++)
                    {
                        bool fromFront = k >= side;
                        int n = fromFront ? front : side, i = fromFront ? k - side : k;
                        var (pose, frame) = ApostleAt(rows[r].Steps, total * i / (n - 0.999f) * 0.999f);
                        TwinBlit(sheet, FallenApostleArt.Draw(fromFront ? BossView.Front : BossView.Side, pose, frame, ApostlePhase(rows[r].Name)), k * W, r * H, (r + k) % 2 == 0 ? ground : groundDark);
                    }
                });
                Png.Save(sheet, Path.Combine(folder, "apostle_sheet.png"));
            }
            if (all || what == "turn")
            {
                // The key poses: the last of each wind-up and the frame its blow lands.
                var pairs = new (ApostlePose Aim, ApostlePose Blow)[]
                {
                    (ApostlePose.FanAim, ApostlePose.Fan), (ApostlePose.DashAim, ApostlePose.Dash), (ApostlePose.SlashAim, ApostlePose.Slash), (ApostlePose.SlashBackAim, ApostlePose.SlashBack),
                    (ApostlePose.SlashDownAim, ApostlePose.SlashDown), (ApostlePose.RingAim, ApostlePose.Ring), (ApostlePose.LeapAim, ApostlePose.LeapLand), (ApostlePose.GuardStance, ApostlePose.GuardParry),
                    (ApostlePose.RainAim, ApostlePose.Rain), (ApostlePose.GlideAim, ApostlePose.Glide), (ApostlePose.WhiteAim, ApostlePose.White), (ApostlePose.SnuffAim, ApostlePose.Snuff),
                    (ApostlePose.SkyGather, ApostlePose.SkyDive), (ApostlePose.JudgeGather, ApostlePose.Judge), (ApostlePose.GlareAim, ApostlePose.Glare),
                };
                var turn = new PixelImage(views.Length * 2 * W, pairs.Length * H);
                System.Threading.Tasks.Parallel.For(0, pairs.Length, r =>
                {
                    for (int v = 0; v < views.Length; v++)
                    {
                        TwinBlit(turn, FallenApostleArt.Draw(views[v], pairs[r].Aim, FallenApostleArt.FramesOf(pairs[r].Aim) - 1), v * W, r * H, (r + v) % 2 == 0 ? ground : groundDark);
                        TwinBlit(turn, FallenApostleArt.Draw(views[v], pairs[r].Blow, FallenApostleArt.StrikeFrame(pairs[r].Blow)), (v + views.Length) * W, r * H, (r + v) % 2 == 0 ? groundDark : ground);
                    }
                });
                Png.Save(turn, Path.Combine(folder, "apostle_turn.png"));
            }
            if (all || what == "lair")
            {
                // The name as it is written, the seal, the door by phase, a lantern dark and lit, feathers flying and stuck.
                var lair = new PixelImage(1100, 650);
                lair.Fill(0, 0, 1100, 650, ground);
                int at = 4;
                foreach (int f in new[] { 3, 9, 15, 20, FallenApostleArt.NameFrames - 1 })
                {
                    TwinBlit(lair, FallenApostleArt.Name(f), at, 4, groundDark);
                    at += FallenApostleArt.NameSize + 6;
                }
                TwinBlit(lair, FallenApostleArt.Seal(), 4, 190, groundDark);
                for (int open = 0; open < 4; open++) TwinBlit(lair, FallenApostleArt.Door(open), 180 + open * (FallenApostleArt.DoorWidth + 8), 190, groundDark);
                for (int lit = 0; lit < 2; lit++) TwinBlit(lair, TwinScaled(GroundArt.Gimmick(Core.PropKind.Lamp, lit == 1, 1, GimmickLook.Apostle), 3), 620 + lit * 130, 190, groundDark);
                for (int k = 0; k < 10; k++) TwinBlit(lair, TwinScaled(FallenApostleArt.Standing(k % 5 - 2, k >= 5, false), 3), 4 + k * 64, 380, groundDark);
                for (int k = 0; k < 5; k++) TwinBlit(lair, TwinScaled(FallenApostleArt.Standing(k - 2, false, true), 3), 650 + k * 64, 380, groundDark);
                for (int k = 0; k < 5; k++)
                    for (int pale = 0; pale < 2; pale++) TwinBlit(lair, TwinScaled(FallenApostleArt.Plume(7 + 2 * k, pale == 1), 4), 4 + k * 100, 470 + pale * 50, groundDark);
                for (int k = 0; k < 8; k++) TwinBlit(lair, TwinScaled(FallenApostleArt.LampPointer(k), 3), 540 + k * 64, 480, groundDark);
                for (int k = 1; k <= 4; k++) TwinBlit(lair, TwinScaled(FallenApostleArt.ShadeOf(k / 4f, k % 2), 2), 4 + (k - 1) * 100, 580, groundDark);
                for (int k = 0; k < 9; k++) TwinBlit(lair, TwinScaled(FallenApostleArt.LampGlint(k, k % 2 == 1), 3), 430 + k * 60, 590, groundDark);
                Png.Save(lair, Path.Combine(folder, "apostle_lair.png"));
            }
            if (all || what == "gif")
            {
                ApostleMotions(Path.Combine(folder, "motion"), rows, ground);
                int jumps = ApostleContinuity(Path.Combine(folder, "apostle_continuity.txt"), rows);
                Console.WriteLine($"fallen apostle continuity: {jumps} jumps (apostle_continuity.txt)");
            }
            return true;
        }

        static void ApostleMotions(string folder, (string Name, (ApostlePose Pose, int Frame, float Seconds)[] Steps)[] rows, Rgba ground)
        {
            Directory.CreateDirectory(folder);
            int W = FallenApostleArt.Width, H = FallenApostleArt.Height, width = 2 * W;
            System.Threading.Tasks.Parallel.ForEach(rows, row =>
            {
                var frames = new List<(Rgba[] Pixels, int Centiseconds)>();
                var drawn = new Dictionary<(ApostlePose, int), Rgba[]>();
                float total = row.Steps.Sum(f => f.Seconds);
                for (float time = 0; time < total; time += 0.03f)
                {
                    var key = ApostleAt(row.Steps, time);
                    if (!drawn.TryGetValue(key, out var pixels))
                    {
                        var canvas = new PixelImage(width, H);
                        canvas.Fill(0, 0, width, H, ground);
                        TwinBlit(canvas, FallenApostleArt.Draw(BossView.Side, key.Pose, key.Frame, ApostlePhase(row.Name)), 0, 0, ground);
                        TwinBlit(canvas, FallenApostleArt.Draw(BossView.Front, key.Pose, key.Frame, ApostlePhase(row.Name)), W, 0, ground);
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

        static int ApostleContinuity(string path, (string Name, (ApostlePose Pose, int Frame, float Seconds)[] Steps)[] rows)
        {
            int jumps = 0;
            var report = new System.Text.StringBuilder();
            foreach (var row in rows)
                foreach (var view in new[] { BossView.Side, BossView.Front })
                {
                    report.AppendLine($"## {row.Name} ({view})");
                    FallenApostleArt.Joints? last = null;
                    (ApostlePose, int) lastStep = default;
                    foreach (var step in row.Steps)
                    {
                        var j = FallenApostleArt.JointsOf(view, step.Pose, step.Frame);
                        string line = $"{step.Pose}{step.Frame,-3} head {j.HeadX,5:0} {j.HeadY,5:0} hand {j.HandX,5:0} {j.HandY,5:0} wing {j.WingRightX,5:0} {j.WingRightY,5:0}";
                        if (last is FallenApostleArt.Joints l && lastStep != (step.Pose, step.Frame))
                        {
                            bool swing = FallenApostleArt.Swinging(step.Pose, step.Frame) || step.Pose is ApostlePose.SkyUp or ApostlePose.SkyDive;
                            float head = Distance(j.HeadX - l.HeadX, j.HeadY - l.HeadY), hand = Distance(j.HandX - l.HandX, j.HandY - l.HandY), wing = Distance(j.WingRightX - l.WingRightX, j.WingRightY - l.WingRightY);
                            bool jump = !(step.Pose == ApostlePose.SkyDive && step.Frame == 0) && (head > (swing ? 16 : 6) || hand > (swing ? 26 : 9) || wing > (swing ? 40 : 14));
                            line += $"   move head {head,4:0.0} hand {hand,4:0.0} wing {wing,4:0.0}" + (jump ? "   <<< JUMP" : "");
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

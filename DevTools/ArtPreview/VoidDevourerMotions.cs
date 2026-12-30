using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    static partial class Motions
    {
        static PixelImage WhaleCrop(PixelImage image, int x, int y, int w, int h, Rgba ground)
        {
            var cut = new PixelImage(w, h);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    var c = image.Inside(x + i, y + j) ? image[x + i, y + j] : Rgba.Clear;
                    cut[i, j] = c.A == 255 ? c : c.A == 0 ? ground : ground.Mix(c.WithAlpha(255), c.A / 255f);
                }
            return cut;
        }

        public static bool VoidDevourer(string folder, string only)
        {
            Directory.CreateDirectory(folder);
            var ground = new Rgba(58, 54, 72);
            if (only == "sketch")
            {
                // One way first, then its eight ways.
                var side = WhalePose.Rest(0, MathF.PI + 0.5f);
                Png.Save(TwinScaled(WhaleCrop(VoidDevourerArt.Draw(side), 0, 60, 300, 230, ground), 3), Path.Combine(folder, "sketch.png"));
                var open = side;
                open.Mouth = 1;
                open.Maw = 0.8f;
                Png.Save(TwinScaled(WhaleCrop(VoidDevourerArt.Draw(open), 0, 60, 300, 230, ground), 3), Path.Combine(folder, "sketch_open.png"));
                var sheet = new PixelImage(4 * 380, 2 * 380);
                for (int k = 0; k < 8; k++)
                {
                    float f = k * MathF.PI / 4;
                    TwinBlit(sheet, WhaleCrop(VoidDevourerArt.Draw(WhalePose.Rest(f, f + MathF.PI + 0.25f)), 10, 10, 380, 380, ground), k % 4 * 380, k / 4 * 380, ground);
                }
                Png.Save(sheet, Path.Combine(folder, "sketch_turn.png"));
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var into = new PixelImage(VoidDevourerArt.Size, VoidDevourerArt.Size);
                for (int k = 0; k < 40; k++) VoidDevourerArt.Draw(open, into);
                Console.WriteLine($"{watch.ElapsedMilliseconds / 40f:0.0} ms a drawing");
                return true;
            }
            if (only == null || only == "sheet") WhaleSheet(folder, ground);
            if (only == null || only == "gif") WhaleGifs(folder);
            // Not with the rest: near two thousand pictures a way, for the comparison pages (Docs/BossMotion.md 7).
            if (only == "clips") WhaleClips(Path.Combine(folder, "clips"));
            if (only == null || only == "fx") WhaleEffects(folder, ground);
            return only != null && only != "sound" || WhaleSounds(folder);
        }

        // A motion as the game plays it: at rest a moment (Before), the wind-up over its time, the blow, worn out after it
        // (After), at rest again (Still). Enter comes out of its sleep. All of it goes through the game's own WhaleGait.
        static readonly (string Name, WhaleMotion Wind, float WindSeconds, WhaleMotion? Blow, float BlowSeconds, float Before, float After, float Still)[] WhaleRows =
        {
            ("enter", WhaleMotion.Enter, 4f, null, 0, 0.3f, 0, 0.8f),
            ("idle", WhaleMotion.Idle, 6.6f, null, 0, 0, 0, 0),
            ("spent", WhaleMotion.Spent, 3.7f, null, 0, 0.5f, 0, 1.6f),
            ("roar", WhaleMotion.Roar, 1.6f, null, 0, 0.5f, 0, 1f),
            ("star_passage", WhaleMotion.PassWind, 0.75f, WhaleMotion.Pass, 1f, 0.5f, 1.4f, 1f),
            ("star_scatter", WhaleMotion.ScatterWind, 0.9f, WhaleMotion.Scatter, 0.7f, 0.5f, 1.4f, 1f),
            ("tail_lash", WhaleMotion.TailWind, 0.8f, WhaleMotion.Tail, 0.85f, 0.5f, 1.4f, 1f),
            ("swallow_in", WhaleMotion.InhaleWind, 1f, WhaleMotion.Inhale, 0.6f, 0.5f, 1.4f, 1f),
            ("swallow", WhaleMotion.SwallowWind, 0.9f, WhaleMotion.Swallow, 1.1f, 0.5f, 1.4f, 1f),
            ("star_ring", WhaleMotion.RingWind, 0.9f, WhaleMotion.Ring, 0.9f, 0.5f, 1.4f, 1f),
            ("star_breath", WhaleMotion.BreathWind, 1.5f, WhaleMotion.Breath, WhaleSweeps * WhaleSweep + 1.2f, 0.5f, 1.4f, 1f),
            ("isle_crash", WhaleMotion.CrashWind, 1.8f, WhaleMotion.Crash, 1.2f, 0.5f, 1.6f, 1.2f),
            ("world_swallow", WhaleMotion.WorldWind, 1.8f, WhaleMotion.World, 1.8f, 0.5f, 1.6f, 1.2f),
            ("part_lost", WhaleMotion.PartLost, 0.6f, null, 0, 0.5f, 0, 1.2f),
            ("stun", WhaleMotion.Stun, 3.6f, null, 0, 0.5f, 0, 1.8f),
            ("die", WhaleMotion.Die, VoidDevourerArt.DieSeconds, null, 0, 0.5f, 0, 0),
        };

        // Its breath sweeps on so many times, so far apart, each drawn for again (boss_beats.csv star_breath/breath1).
        const int WhaleSweeps = 4;
        const float WhaleSweep = 0.65f;
        // How many moments a second it is moved on by, and how many of them make one picture of a clip.
        const int WhaleSteps = 50, WhaleShown = 2;

        // What it does so many seconds into a row and how far that is, as WorldView tells it (AnimateVoidDevourer).
        static (WhaleMotion Motion, float At) WhaleDoes(int r, float at)
        {
            var row = WhaleRows[r];
            if (at < row.Before) return (row.Wind == WhaleMotion.Enter ? WhaleMotion.Asleep : WhaleMotion.Idle, 0);
            at -= row.Before;
            if (at < row.WindSeconds) return (row.Wind, Math.Min(1, at / row.WindSeconds));
            at -= row.WindSeconds;
            if (row.Blow is WhaleMotion blow)
            {
                if (blow == WhaleMotion.Breath && at < WhaleSweeps * WhaleSweep)
                {
                    float into = at % WhaleSweep;
                    return into < 0.24f ? (blow, into) : (row.Wind, 1 - (WhaleSweep - into) / 1.2f);
                }
                if (blow == WhaleMotion.Breath) at -= WhaleSweeps * WhaleSweep;
                float over = blow == WhaleMotion.Breath ? 1.2f : row.BlowSeconds;
                if (at < over) return (blow, at);
                at -= over;
                if (at < row.After) return (WhaleMotion.Spent, 0);
            }
            return (WhaleMotion.Idle, 0);
        }

        static float WhaleSeconds(int r) => WhaleRows[r].Before + WhaleRows[r].WindSeconds + WhaleRows[r].BlowSeconds + WhaleRows[r].After + WhaleRows[r].Still;

        // A row from its first moment on, WhaleSteps poses a second: from the side, or coming at the one who looks.
        static List<(float At, WhaleMotion Motion, WhalePose Pose)> WhaleReel(int r, bool front)
        {
            var row = WhaleRows[r];
            float facing = front ? -MathF.PI / 2 + 0.3f : -0.35f;
            var gait = new WhaleGait(Vec2.FromAngle(facing + MathF.PI + (front ? 0.3f : 0.4f)));
            var reel = new List<(float, WhaleMotion, WhalePose)>();
            // A moment before the first, so nothing is still on its way when it begins.
            const int early = WhaleSteps;
            int count = (int)(WhaleSeconds(r) * WhaleSteps);
            for (int k = -early; k < count; k++)
            {
                float at = k / (float)WhaleSteps, time = at + 1;
                var (motion, far) = WhaleDoes(r, Math.Max(0, at));
                float held = at - row.Before - row.WindSeconds;
                // The breath turns as it pours out.
                float way = facing + (motion is WhaleMotion.Breath or WhaleMotion.BreathWind && held > 0 ? Math.Min(held, 2.8f) * 0.35f : held > 0 && row.Blow == WhaleMotion.Breath ? 2.8f * 0.35f : 0);
                var pose = motion == WhaleMotion.Die ? gait.Falls(far, time, 1f / WhaleSteps, 0) : gait.Next(motion, far, time, 1f / WhaleSteps, 1f / WhaleSteps, Vec2.FromAngle(way), 0, 2, 0);
                if (k >= 0) reel.Add((at, motion, pose));
            }
            return reel;
        }

        // One picture of a reel on the isle it hangs over.
        static PixelImage WhaleCell(int r, in (float At, WhaleMotion Motion, WhalePose Pose) shot, bool front)
        {
            const int W = 380, H = 330;
            var row = WhaleRows[r];
            var cell = new PixelImage(W, H);
            WhaleFloor(cell, W / 2, H / 2 + 10);
            // Crossing, it comes in from beyond the edge to where it stops.
            float gone = shot.Motion == WhaleMotion.Pass ? (shot.At - row.Before - row.WindSeconds) / row.BlowSeconds - 1 : 0;
            WhaleShow(cell, shot.Pose, (front ? 175 : 215) + gone * 560 * MathF.Cos(shot.Pose.Facing), (front ? 205 : 175) - gone * 560 * MathF.Sin(shot.Pose.Facing));
            return cell;
        }

        // As the game shows it: deeper down smaller and darker, lifted off its spot, thrust ahead.
        static void WhaleShow(PixelImage canvas, in WhalePose pose, float cx, float cy)
        {
            if (pose.Sunk >= 0.98f) return;
            var image = VoidDevourerArt.Draw(pose);
            float scale = 1 - VoidDevourerArt.SunkShrink * pose.Sunk;
            cx += MathF.Cos(pose.Facing) * pose.Surge * 16;
            cy -= MathF.Sin(pose.Facing) * pose.Surge * 16 + pose.Lift * 16;
            float half = VoidDevourerArt.Size / 2f;
            var deep = new Rgba(18, 14, 48);
            for (int y = 0; y < canvas.Height; y++)
                for (int x = 0; x < canvas.Width; x++)
                {
                    int ix = (int)MathF.Floor((x - cx) / scale + half), iy = (int)MathF.Floor((y - cy) / scale + half);
                    if (!image.Inside(ix, iy)) continue;
                    var c = image[ix, iy];
                    if (c.A == 0) continue;
                    c = c.Mix(deep.WithAlpha(c.A), 0.6f * pose.Sunk);
                    canvas[x, y] = canvas[x, y].Mix(c.WithAlpha(255), c.A / 255f * (1 - pose.Sunk));
                }
        }

        static void WhaleFloor(PixelImage canvas, int cx, int cy)
        {
            var isle = new Rgba(74, 70, 96);
            var rim = new Rgba(110, 104, 140);
            var dark = new Rgba(14, 11, 32);
            for (int y = 0; y < canvas.Height; y++)
                for (int x = 0; x < canvas.Width; x++)
                {
                    float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    canvas[x, y] = d < 97 ? isle : d < 99 ? rim : PixelNoise.Value(x, y, 5) > 0.997f ? new Rgba(120, 130, 190) : dark;
                }
        }

        // Every motion at eight moments of it.
        static void WhaleSheet(string folder, Rgba ground)
        {
            const int W = 300, H = 270, moments = 8;
            var half = new List<(int From, int To)> { (0, 9), (9, WhaleRows.Length) };
            for (int part = 0; part < half.Count; part++)
            {
                var (from, to) = half[part];
                var sheet = new PixelImage(moments * W, (to - from) * H);
                for (int r = from; r < to; r++)
                {
                    var row = WhaleRows[r];
                    var reel = WhaleReel(r, false);
                    float end = row.WindSeconds + row.BlowSeconds;
                    for (int k = 0; k < moments; k++)
                    {
                        // Half its moments in the wind-up, half in the blow.
                        float at = row.Before + (row.Blow == null ? end * k / (moments - 0.99f) : k < 4 ? row.WindSeconds * (k + 1) / 4.05f : row.WindSeconds + row.BlowSeconds * MathF.Pow((k - 4 + 0.35f) / 4f, 1.5f));
                        var cell = new PixelImage(W, H);
                        WhaleFloor(cell, 120, 130);
                        WhaleShow(cell, reel[Math.Min(reel.Count - 1, (int)(at * WhaleSteps))].Pose, 180, 140);
                        TwinBlit(sheet, cell, k * W, (r - from) * H, ground);
                    }
                }
                Png.Save(sheet, Path.Combine(folder, $"sheet{part + 1}.png"));
            }
        }

        // Each motion playing, from the side and coming at the one who looks.
        static void WhaleGifs(string folder)
        {
            const int W = 380, H = 330;
            for (int r = 0; r < WhaleRows.Length; r++)
            {
                var reels = new[] { WhaleReel(r, false), WhaleReel(r, true) };
                var frames = new List<(Rgba[], int)>();
                for (int k = 0; k < reels[0].Count; k += 4)
                {
                    var canvas = new PixelImage(2 * W, H);
                    for (int side = 0; side < 2; side++) TwinBlit(canvas, WhaleCell(r, reels[side][k], side == 1), side * W, 0, Rgba.Clear);
                    var pixels = new Rgba[2 * W * H];
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < 2 * W; x++) pixels[y * 2 * W + x] = canvas[x, y];
                    frames.Add((pixels, 8));
                }
                Gif.Save(Path.Combine(folder, $"motion_{WhaleRows[r].Name}.gif"), 2 * W, H, frames);
            }
        }

        // The same as pictures, twenty-five a second, side by side, for a page that sets two states of the code by each
        // other (<name>/<nnn>.png), and what it does from when (<name>.csv).
        static void WhaleClips(string folder)
        {
            const int W = 380, H = 330;
            string wanted = Environment.GetEnvironmentVariable("WHALE_ROWS");
            for (int r = 0; r < WhaleRows.Length; r++)
            {
                string name = WhaleRows[r].Name;
                if (!string.IsNullOrEmpty(wanted) && !wanted.Split(',').Contains(name)) continue;
                string into = Path.Combine(folder, name);
                if (Directory.Exists(into)) Directory.Delete(into, true);
                Directory.CreateDirectory(into);
                var reels = new[] { WhaleReel(r, false), WhaleReel(r, true) };
                var lines = new List<string> { "seconds,motion" };
                for (int k = 0; k < reels[0].Count; k += WhaleShown)
                {
                    var canvas = new PixelImage(2 * W, H);
                    for (int side = 0; side < 2; side++) TwinBlit(canvas, WhaleCell(r, reels[side][k], side == 1), side * W, 0, Rgba.Clear);
                    Png.Save(canvas, Path.Combine(into, $"{k / WhaleShown:000}.png"));
                    if (k == 0 || reels[0][k].Motion != reels[0][k - WhaleShown].Motion) lines.Add(FormattableString.Invariant($"{reels[0][k].At:0.00},{reels[0][k].Motion}"));
                }
                File.WriteAllLines(Path.Combine(folder, name + ".csv"), lines);
            }
        }

        // What lies round it and what it throws: the sea with its isles, the belly on a wide and a tall screen, the breath,
        // the scales' mark, the material, and its looks that no motion shows (awakened, full, parts gone).
        // What it does to the floor and what comes down on it (Docs/BossRework.md 4.6), on the isle's own colour.
        static void WhaleWorks(string folder)
        {
            var isle = new Rgba(74, 70, 96);
            var sheet = new PixelImage(760, 620);
            for (int y = 0; y < sheet.Height; y++) for (int x = 0; x < sheet.Width; x++) sheet[x, y] = isle;
            for (int step = 0; step < VoidDevourerArt.HoleSteps; step++) sheet.Draw(VoidDevourerArt.Hole(step, step), 2 + step * 74, 2);
            for (int variant = 0; variant < 3; variant++) sheet.Draw(VoidDevourerArt.IsleChunk(76 - variant * 14, variant), 310 + variant * 84, 2);
            for (int step = 0; step < 4; step++) sheet.Draw(VoidDevourerArt.Rubble(74, step), 2 + step * 78, 90);
            for (int gone = 0; gone < 4; gone++) sheet.Draw(VoidDevourerArt.BellyLight(gone, gone), 330 + gone * 40, 96);
            sheet.Draw(VoidDevourerArt.Fang(), 500, 96);
            sheet.Draw(VoidDevourerArt.Comet(0), 600, 96);
            sheet.Draw(VoidDevourerArt.Comet(1), 600, 110);
            int at = 330;
            foreach (int reach in new[] { 3, 5, 8, 13, 20 })
            {
                sheet.Draw(VoidDevourerArt.Star(reach, false), at, 134);
                sheet.Draw(VoidDevourerArt.Star(reach, true), at + reach * 2 + 3, 134);
                at += reach * 4 + 10;
            }
            sheet.Draw(VoidDevourerArt.LongTail(416, 22), 2, 176);
            for (int step = 0; step < VoidDevourerArt.PillarSteps; step++) sheet.Draw(VoidDevourerArt.StarPillar(step), 446 + step % 3 * 90, 180 + step / 3 * 190);
            for (int k = 0; k < 4; k++) sheet.Draw(VoidDevourerArt.StarRiver(70, 0, true), 2 + k * 64, 400);
            for (int k = 0; k < 4; k++) sheet.Draw(VoidDevourerArt.StarRiver(51, 0, false), 2 + k * 64, 480);
            sheet.Draw(VoidDevourerArt.StarThread(288, 0), 2, 540);
            sheet.Draw(VoidDevourerArt.StarThread(288, 2), 2, 556);
            Png.Save(TwinScaled(sheet, 2), Path.Combine(folder, "fx_works.png"));

            // What it does with its own tail, fins, spout, sky and jaws (Docs/BossPersonality.md 1).
            sheet = new PixelImage(860, 560);
            for (int y = 0; y < sheet.Height; y++) for (int x = 0; x < sheet.Width; x++) sheet[x, y] = isle;
            for (int step = 0; step < 6; step++) sheet.Draw(VoidDevourerArt.Spout(step), 2 + step * 142, 2);
            for (int k = 0; k < 4; k++) sheet.Draw(VoidDevourerArt.Aurora(58, k, false), 2 + k * 64, 160);
            for (int k = 0; k < 4; k++) sheet.Draw(VoidDevourerArt.Aurora(58, k, true), 270 + k * 64, 160);
            sheet.Draw(VoidDevourerArt.FinBlade(58), 540, 160);
            for (int k = 0; k < 4; k++) sheet.Draw(VoidDevourerArt.NightBand(64, k, false), 2 + k * 64, 240);
            for (int k = 0; k < 4; k++) sheet.Draw(VoidDevourerArt.NightBand(64, k, true), 270 + k * 64, 240);
            for (int k = 0; k < 3; k++) sheet.Draw(VoidDevourerArt.Jaw(), 2 + k * VoidDevourerArt.JawLength, 320);
            for (int sinks = 0; sinks < 3; sinks++) for (int k = 0; k < 2; k++) sheet.Draw(VoidDevourerArt.Footing(sinks, k), 300 + (sinks * 2 + k) * 66, 320);
            for (int step = 0; step < VoidDevourerArt.RippleSteps; step++) sheet.Draw(VoidDevourerArt.Ripple(step), 300 + step * 130, 400);
            Png.Save(TwinScaled(sheet, 2), Path.Combine(folder, "fx_stars.png"));
        }

        static void WhaleEffects(string folder, Rgba ground)
        {
            const int side = VoidDevourerArt.SeaReach * 2 + 1;
            var open = new bool[side, side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float dx = x - VoidDevourerArt.SeaReach, dy = y - VoidDevourerArt.SeaReach;
                    if (dx * dx + dy * dy > 17 * 17) continue;
                    bool isle = dx * dx + dy * dy < 5.5f * 5.5f;
                    for (int k = 0; k < 6; k++)
                    {
                        float ix = 11 * MathF.Cos(k * MathF.PI / 3), iy = 11 * MathF.Sin(k * MathF.PI / 3);
                        isle |= (dx - ix) * (dx - ix) + (dy - iy) * (dy - iy) < 3.2f * 3.2f;
                    }
                    open[x, y] = !isle;
                }
            Png.Save(WhaleCrop(VoidDevourerArt.Sea(open), 0, 0, side * 16, side * 16, new Rgba(74, 70, 96)), Path.Combine(folder, "fx_sea.png"));

            var bellies = new PixelImage(2 * 330 + 120, 230);
            var hall = new Rgba(96, 92, 120);
            for (int frame = 0; frame < 2; frame++) TwinBlit(bellies, WhaleCrop(VoidDevourerArt.Belly(320, 180, frame * 2), 0, 0, 320, 180, hall), frame * 330, 0, ground);
            TwinBlit(bellies, WhaleCrop(VoidDevourerArt.Belly(104, 225, 0), 0, 0, 104, 225, hall), 660, 0, ground);
            Png.Save(TwinScaled(bellies, 2), Path.Combine(folder, "fx_belly.png"));

            var small = new PixelImage(400, 110);
            for (int y = 0; y < small.Height; y++) for (int x = 0; x < small.Width; x++) small[x, y] = ground;
            for (int frame = 0; frame < 3; frame++) small.Draw(VoidDevourerArt.ThroatMark(frame), 4 + frame * 50, 6);
            small.Draw(VoidDevourerArt.Baleen(), 170, 20);
            Png.Save(TwinScaled(small, 3), Path.Combine(folder, "fx_small.png"));
            WhaleWorks(folder);

            const int W = 300, H = 270;
            var looks = new PixelImage(4 * W, 3 * H);
            for (int k = 0; k < 12; k++)
            {
                float facing = k % 2 == 0 ? -0.35f : -MathF.PI / 2 + 0.3f;
                float body = facing + MathF.PI + 0.3f;
                int step = k / 2;
                var pose = VoidDevourerArt.Pose(step is 1 or 2 ? WhaleMotion.SwallowWind : WhaleMotion.Idle, step is 1 or 2 ? 0.95f : 0.5f, 1, facing, body, step == 0 ? 3 : 2, step == 2 ? 5 : step == 0 ? 10 : 0);
                if (step == 3) pose.Full = true;
                if (step == 4) pose.Blind = pose.NoLeftFin = true;
                if (step == 5) pose.Blind = pose.NoLeftFin = pose.NoRightFin = pose.NoTail = true;
                var cell = new PixelImage(W, H);
                WhaleFloor(cell, 120, 130);
                WhaleShow(cell, pose, k % 2 == 0 ? 180 : 150, k % 2 == 0 ? 140 : 170);
                TwinBlit(looks, cell, k % 4 * W, k / 4 * H, ground);
            }
            Png.Save(looks, Path.Combine(folder, "fx_looks.png"));
            Png.Save(TwinScaled(WhaleCrop(VoidDevourerArt.Portrait(0, default, default), 0, 0, 200, 200, ground), 2), Path.Combine(folder, "fx_portrait.png"));
        }

        static bool WhaleSounds(string folder)
        {
            bool good = true;
            for (var sound = Sound.WhaleCall; sound <= Sound.WhaleStars; sound++)
            {
                var samples = SoundArt.Make(sound);
                Wav.Save(samples, SoundArt.SampleRate, Path.Combine(folder, sound.ToString().ToLowerInvariant() + ".wav"));
                float peak = samples.Max(v => Math.Abs(v));
                double loud = Math.Sqrt(samples.Average(v => (double)v * v));
                Console.WriteLine($"whale sound {sound}: {samples.Length / (float)SoundArt.SampleRate:0.00}s peak {peak:0.00} rms {loud:0.000} end {Math.Abs(samples[samples.Length - 1]):0.000}");
                if (samples.Length == 0 || float.IsNaN(peak) || peak < 0.1f || peak > 1) good = false;
            }
            return good;
        }
    }
}

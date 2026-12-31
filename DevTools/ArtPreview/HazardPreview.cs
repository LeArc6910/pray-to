using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;

namespace Game.Client
{
    // The boss's warnings and the blow that lands in their shape (out/hazard/, HazardArt, E1 of Docs/EffectsRework.md):
    // warn.png has a row a shape (circle, a place to gather, ring, wedge, line, a charge's path), filling from left to
    // right with its last two frames the blink; blast.png has the blow a frame at a time and what it leaves on each
    // floor. Each again in greys (_gray: a warning must read by value alone), and a report of sizes. grain_<shape>.png has the
    // same shape filled as everyone's is and then by each of the bosses' own ways (BossWarnArt, GreatMarkArt,
    // HydraMarkArt), and a check that all of them
    // fill from the same place the same way: ahead of the front nothing changes, and the front lies where everyone's does.
    // turned.png has the few the owner approved to fill another way (WarnFill), at the sizes they have in play, each held
    // to the way that was approved.
    static class HazardPreview
    {
        static readonly (string Name, HazardForm Form, float Size, float Width, float Degrees, WarnTone Tone)[] Rows =
        {
            ("circle", HazardForm.Circle, 2.5f, 0, 0, WarnTone.Danger),
            ("small circle", HazardForm.Circle, 1f, 0, 0, WarnTone.Danger),
            ("gather", HazardForm.Circle, 2f, 0, 0, WarnTone.Gather),
            ("ring", HazardForm.Donut, 3.6f, 1.7f, 0, WarnTone.Danger),
            ("wedge", HazardForm.Cone, 4.2f, 80, 20, WarnTone.Danger),
            ("line", HazardForm.Band, 7f, 1.3f, -25, WarnTone.Danger),
            ("path", HazardForm.Band, 6f, 1.5f, 0, WarnTone.Rush),
        };

        static readonly float[] Fills = { 0f, 0.2f, 0.45f, 0.7f, 0.84f, 0.9f, 0.94f };
        static readonly float[] Ages = { 0.02f, 0.07f, 0.11f, 0.16f, 0.22f, 0.28f, 0.34f, 0.4f };

        public static bool Write(string folder, PixelImage floor)
        {
            Directory.CreateDirectory(folder);
            var warn = new List<List<PixelImage>>();
            var blast = new List<List<PixelImage>>();
            var report = new List<string>();
            int n = 0;
            foreach (var row in Rows)
            {
                var field = HazardArt.Field(row.Form, row.Size, row.Width, row.Degrees * (float)Math.PI / 180);
                var buffer = field.Buffer();
                var cells = new List<PixelImage>();
                for (int i = 0; i < Fills.Length; i++)
                {
                    float p = (float)Math.Floor(Fills[i] * HazardArt.FillSteps) / HazardArt.FillSteps;
                    HazardArt.Warn(field, row.Tone, p, Fills[i] > HazardArt.BlinkFrom && i % 2 == 1, false, buffer, false);
                    cells.Add(Over(floor, field, buffer));
                }
                warn.Add(cells);
                cells = new List<PixelImage>();
                var ramp = HazardArt.Tone(row.Tone);
                foreach (float age in Ages)
                {
                    HazardArt.Blast(field, ramp, age, n, buffer, false);
                    cells.Add(Over(floor, field, buffer));
                }
                // What it leaves, on stone and on the floor of another biome.
                foreach (var stuff in new[] { FloorStuff.Stone, (FloorStuff)(1 + n % 6) })
                {
                    HazardArt.Scar(field, stuff, n, buffer, false);
                    cells.Add(Over(floor, field, buffer));
                }
                blast.Add(cells);
                report.Add($"{row.Name}: {field.Width}x{field.Height} pixels, scale {field.Scale}, blow {HazardArt.BlastSeconds(field.Form):0.00}s");
                n++;
            }
            var bits = new List<PixelImage>();
            for (int s = 0; s <= (int)FloorStuff.Void; s++)
            {
                for (int v = 0; v < HazardArt.Chunks; v++) bits.Add(HazardArt.Chunk((FloorStuff)s, v));
                bits.Add(HazardArt.Spark(HazardArt.Stuff((FloorStuff)s)[0], HazardArt.Stuff((FloorStuff)s)[1]));
            }
            bits.Add(HazardArt.Puff(7));
            bits.Add(HazardArt.Puff(9));
            var warnSheet = SkillFxPreview.Sheet(warn);
            var blastSheet = SkillFxPreview.Sheet(blast);
            Png.Save(SkillFxPreview.Scaled(warnSheet, 2), Path.Combine(folder, "warn.png"));
            Png.Save(SkillFxPreview.Scaled(SkillFxPreview.Grey(warnSheet), 2), Path.Combine(folder, "warn_gray.png"));
            Png.Save(SkillFxPreview.Scaled(blastSheet, 2), Path.Combine(folder, "blast.png"));
            Png.Save(SkillFxPreview.Scaled(SkillFxPreview.Grey(blastSheet), 2), Path.Combine(folder, "blast_gray.png"));
            Png.Save(SkillFxPreview.Scaled(SkillFxPreview.Sheet(new List<List<PixelImage>> { Padded(bits) }), 6), Path.Combine(folder, "pieces.png"));
            bool grows = Grains(folder, floor, report) & Turns(folder, report);
            File.WriteAllLines(Path.Combine(folder, "report.txt"), report);
            Console.WriteLine($"Wrote hazard/warn.png, warn_gray.png, blast.png, blast_gray.png, pieces.png and report.txt to {folder}");
            return grows;
        }

        static bool Grains(string folder, PixelImage floor, List<string> report)
        {
            bool good = true;
            foreach (var row in Rows)
            {
                if (row.Tone != WarnTone.Danger || row.Name == "small circle") continue;
                var field = HazardArt.Field(row.Form, row.Size, row.Width, row.Degrees * (float)Math.PI / 180);
                byte[] buffer = field.Buffer(), empty = field.Buffer();
                var sheet = new List<List<PixelImage>>();
                foreach (bool glass in new[] { false, true })
                {
                    foreach (WarnGrain grain in Enum.GetValues(typeof(WarnGrain)))
                    {
                        if (glass && grain == WarnGrain.Plain) continue;
                        var cells = new List<PixelImage>();
                        if (grain != WarnGrain.Plain) BossWarnArt.Warn(field, row.Tone, grain, 0, false, true, null, 0, 0, empty, false, glass);
                        for (int step = 0; step <= HazardArt.FillSteps; step++)
                        {
                            float p = step / (float)HazardArt.FillSteps;
                            if (grain == WarnGrain.Plain) HazardArt.Warn(field, row.Tone, p, false, false, buffer, false);
                            else
                            {
                                BossWarnArt.Warn(field, row.Tone, grain, p, false, true, null, 0, 0, buffer, false, glass);
                                int wrong = Strays(field, buffer, empty, (int)(p * 255), HazardArt.Tone(row.Tone)[1]);
                                if (wrong > 0)
                                {
                                    good = false;
                                    report.Add($"{row.Name}, {grain}{(glass ? " (glass)" : "")} at {p:0.00}: {wrong} pixels do not fill as everyone's do");
                                    Console.Error.WriteLine(report[report.Count - 1]);
                                }
                            }
                            if (step > 0 && step % (HazardArt.FillSteps / 5) == 0) cells.Add(Over(floor, field, buffer));
                        }
                        sheet.Add(cells);
                    }
                }
                // The ways the owner approved for a few blows (WarnWay): each the same rule, from its own place.
                foreach (WarnWay way in Enum.GetValues(typeof(WarnWay)))
                {
                    if (way == WarnWay.Out || BossWarnArt.WayOn(row.Form, way) != way) continue;
                    foreach (var (grain, glass) in way switch
                    {
                        WarnWay.In => new[] { (WarnGrain.Drop, false), (WarnGrain.Web, true) },
                        WarnWay.Round => new[] { (WarnGrain.Wind, false) },
                        WarnWay.Shut => new[] { (WarnGrain.Teeth, true) },
                        _ => new[] { (WarnGrain.Cross, true) },
                    })
                    {
                        var cells = new List<PixelImage>();
                        BossWarnArt.Warn(field, row.Tone, grain, 0, false, true, null, 0, 0, empty, false, glass, way);
                        for (int step = 0; step <= HazardArt.FillSteps; step++)
                        {
                            float p = step / (float)HazardArt.FillSteps;
                            BossWarnArt.Warn(field, row.Tone, grain, p, false, true, null, 0, 0, buffer, false, glass, way);
                            // What falls has its shadow growing in the middle all the while, so there only the front is looked at.
                            int wrong = Strays(field, buffer, grain == WarnGrain.Drop ? null : empty, (int)(p * 255), HazardArt.Tone(row.Tone)[1], way);
                            if (wrong > 0)
                            {
                                good = false;
                                report.Add($"{row.Name}, {grain} {way} at {p:0.00}: {wrong} pixels do not fill the way approved");
                                Console.Error.WriteLine(report[report.Count - 1]);
                            }
                            if (step > 0 && step % (HazardArt.FillSteps / 5) == 0) cells.Add(Over(floor, field, buffer));
                        }
                        sheet.Add(cells);
                    }
                }
                foreach (GreatStuff stuff in Enum.GetValues(typeof(GreatStuff)))
                    good &= Upwards(sheet, floor, field, row.Tone, $"{row.Name}, {stuff}", true, report, (p, over) => GreatMarkArt.Trail(field, HazardArt.Tone(row.Tone), p, stuff, null, over));
                // The hydra's safe ground. A fan's chevrons go out ahead of the front, so only the front is looked at.
                if (row.Form == HazardForm.Circle || row.Form == HazardForm.Cone)
                    good &= Upwards(sheet, floor, field, WarnTone.Safe, $"{row.Name}, safe", row.Form == HazardForm.Circle, report, (p, over) => HydraMarkArt.Safe(field, HazardArt.Tone(WarnTone.Safe), p, false, false, over));
                // The lava titan's and the void lord's. The arrows and the border of safe ground run by themselves.
                // (Those approved to fill another way are looked at by themselves: Turns.)
                foreach (WarnFill fill in Enum.GetValues(typeof(WarnFill)))
                    if (!WarnReadArt.Turned(fill)) good &= Upwards(sheet, floor, field, fill == WarnFill.Shelter ? WarnTone.Safe : row.Tone, $"{row.Name}, {fill}", fill != WarnFill.Shelter, report,
                        (p, over) => WarnReadArt.Draw(field, fill == WarnFill.Shelter ? WarnTone.Safe : row.Tone, fill, p, false, true, null, over, null));
                Png.Save(SkillFxPreview.Scaled(SkillFxPreview.Sheet(sheet), 2), Path.Combine(folder, $"grain_{row.Name}.png"));
            }
            return good;
        }

        // A row of the sheet, and the check, for what is painted over the shared warning with its rows upwards.
        static bool Upwards(List<List<PixelImage>> sheet, PixelImage floor, HazardField field, WarnTone tone, string name, bool ahead, List<string> report, Action<float, byte[]> paint)
        {
            bool good = true;
            byte[] up = field.Buffer(), buffer = field.Buffer(), empty = field.Buffer();
            void Fill(float p, byte[] into)
            {
                HazardArt.Warn(field, tone, p, false, false, up, true);
                paint(p, up);
                int row = field.Width * 4;
                for (int y = 0; y < field.Height; y++) Array.Copy(up, (field.Height - 1 - y) * row, into, y * row, row);
            }
            Fill(0, empty);
            var cells = new List<PixelImage>();
            for (int step = 0; step <= HazardArt.FillSteps; step++)
            {
                float p = step / (float)HazardArt.FillSteps;
                Fill(p, buffer);
                int wrong = Strays(field, buffer, ahead ? empty : null, (int)(p * 255), HazardArt.Tone(tone)[1]);
                if (wrong > 0)
                {
                    good = false;
                    report.Add($"{name} at {p:0.00}: {wrong} pixels do not fill as everyone's do");
                    Console.Error.WriteLine(report[report.Count - 1]);
                }
                if (step > 0 && step % (HazardArt.FillSteps / 5) == 0) cells.Add(Over(floor, field, buffer));
            }
            sheet.Add(cells);
            return good;
        }

        // The warnings approved to fill another way (WarnReadArt.Turned), as big as the blows they are for. Late is how far on in
        // its time a place should be reached, 0 to 1 (below 0: it should never change; NaN: not looked at).
        static readonly (WarnFill Fill, HazardForm Form, float Size, float Width, Func<HazardField, int, float> Late)[] Approved =
        {
            // The whole hall: from past the edge of the screen in to the middle.
            (WarnFill.FloodIn, HazardForm.Circle, 32f, 0, (f, i) => { var (u, v) = At(f, i); float r = (float)Math.Sqrt(u * u + v * v); return r > 208 ? float.NaN : 1 - r / 208; }),
            // Round the border from its foot, and nothing in the middle.
            (WarnFill.StillShelter, HazardForm.Circle, 2.6f, 0, (f, i) => { var (u, v) = At(f, i); return f.Depth[i] > 12 ? -1 : f.Depth[i] > 2 ? float.NaN : (float)(0.5 + Math.Atan2(u, v) / (2 * Math.PI)); }),
            // From both sides to the middle.
            (WarnFill.FingersIn, HazardForm.Cone, 24f, 80, (f, i) => { var (u, v) = At(f, i); return 1 - Math.Abs((float)Math.Atan2(v, u)) / (float)(40 * Math.PI / 180); }),
            (WarnFill.FingersIn, HazardForm.Cone, 24f, 64, (f, i) => { var (u, v) = At(f, i); return 1 - Math.Abs((float)Math.Atan2(v, u)) / (float)(32 * Math.PI / 180); }),
            // From the corners to the middle.
            (WarnFill.RaysIn, HazardForm.Band, 6f, 6f, (f, i) => Corner(f, i, 6)),
            (WarnFill.RaysIn, HazardForm.Band, 9f, 9f, (f, i) => Corner(f, i, 9)),
            // From both long sides to the line between them.
            (WarnFill.PairIn, HazardForm.Band, 20f, 10f, (f, i) => 1 - Math.Abs(At(f, i).V) / 80),
            (WarnFill.PairIn, HazardForm.Band, 9f, 9f, (f, i) => 1 - Math.Abs(At(f, i).V) / 72),
            // From the far end to the near one.
            (WarnFill.SandBack, HazardForm.Band, 8f, 3.4f, (f, i) => 1 - At(f, i).U / 128),
            (WarnFill.SandBack, HazardForm.Cone, 26f, 60, (f, i) => { var (u, v) = At(f, i); return 1 - (float)Math.Sqrt(u * u + v * v) / 416; }),
        };

        // A pixel's place from the field's origin, in pixels of the picture: along its facing (0 here) and to its left.
        static (float U, float V) At(HazardField f, int i) => ((i % f.Width + 0.5f - f.OriginX) * f.Scale, (f.OriginY - (i / f.Width + 0.5f)) * f.Scale);

        static float Corner(HazardField f, int i, float side)
        {
            var (u, v) = At(f, i);
            return 1 - (Math.Abs(u - side * 8) + Math.Abs(v)) / (side * 16);
        }

        // Whether each of those tells its time the way it was approved to: never back to what it was, never still for longer than
        // an eighth of its time, all of it at the end (but the marks that are there from the first), and the places in the order
        // they were approved in. Between two fingers the dark stays open a while after the tips have gone by, so there it is
        // the last time a place is reached that counts, and it may go back that once.
        static bool Turns(string folder, List<string> report)
        {
            const int bins = 5;
            bool good = true;
            var seen = new HashSet<WarnFill>();
            var sheet = new List<List<PixelImage>>();
            foreach (var row in Approved)
            {
                seen.Add(row.Fill);
                var field = HazardArt.Field(row.Form, row.Size, row.Width, 0);
                int w = field.Width, h = field.Height, steps = HazardArt.FillSteps, back = 0, still = 0, idle = 0, idles = 0, all = 0, came = 0;
                byte[] up = field.Buffer(), empty = field.Buffer();
                var first = new int[w * h];
                var again = new bool[w * h];
                var late = new float[w * h];
                var cells = new List<PixelImage>();
                for (int i = 0; i < late.Length; i++) late[i] = field.Depth[i] == 0 ? float.NaN : row.Late(field, i);
                WarnTone tone = row.Fill == WarnFill.StillShelter ? WarnTone.Safe : WarnTone.Danger;
                WarnReadArt.Draw(field, tone, row.Fill, 0, false, true, null, empty, null);
                for (int step = 1; step <= steps; step++)
                {
                    WarnReadArt.Draw(field, tone, row.Fill, step / (float)steps, false, true, null, up, null);
                    int more = 0;
                    for (int i = 0; i < late.Length; i++)
                    {
                        if (float.IsNaN(late[i])) continue;
                        int at = ((h - 1 - i / w) * w + i % w) * 4;
                        // (Its colour, or how strong it is.)
                        bool changed = false;
                        for (int k = 0; k < 4; k++) changed |= up[at + k] != empty[at + k];
                        if (late[i] < 0 && row.Fill == WarnFill.StillShelter) still += changed ? 1 : 0;
                        else if (changed && first[i] == 0) { first[i] = step; more++; }
                        else if (!changed && first[i] > 0)
                        {
                            if (row.Fill != WarnFill.FingersIn || again[i]) back++;
                            (first[i], again[i]) = (0, true);
                        }
                    }
                    idles = more == 0 ? idles + 1 : 0;
                    idle = Math.Max(idle, idles);
                    if (step % (steps / 5) != 0) continue;
                    var cell = new PixelImage(w, h);
                    cell.Fill(0, 0, w, h, Rgba.Hex("#3A3440"));
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            int at = ((h - 1 - y) * w + x) * 4;
                            if (up[at + 3] > 0) cell.Blend(x, y, new Rgba(up[at], up[at + 1], up[at + 2], up[at + 3]));
                        }
                    cells.Add(cell);
                }
                sheet.Add(cells);
                var sum = new double[bins];
                var count = new int[bins];
                for (int i = 0; i < late.Length; i++)
                {
                    if (float.IsNaN(late[i]) || late[i] < 0 && row.Fill == WarnFill.StillShelter) continue;
                    all++;
                    if (first[i] == 0) continue;
                    came++;
                    int bin = Math.Clamp((int)(late[i] * bins), 0, bins - 1);
                    sum[bin] += first[i];
                    count[bin]++;
                }
                bool order = true;
                string means = "";
                for (int b = 0; b < bins; b++)
                {
                    if (count[b] == 0 || b > 0 && sum[b] / count[b] <= sum[b - 1] / Math.Max(1, count[b - 1])) order = false;
                    means += $" {sum[b] / Math.Max(1, count[b]) / steps:0.00}";
                }
                string name = $"{row.Fill} {row.Form} {row.Size}x{row.Width}";
                report.Add($"{name}: reached at{means} of its time, {came * 100 / Math.Max(1, all)}% in all; went back {back}, longest still {idle} of {steps} steps, changed inside {still}");
                Console.WriteLine(report[report.Count - 1]);
                if (order && back == 0 && idle <= steps / 8 && still == 0 && came >= all * 0.85f) continue;
                good = false;
                report.Add($"{name}: does not fill the way approved");
                Console.Error.WriteLine(report[report.Count - 1]);
            }
            foreach (WarnFill fill in Enum.GetValues(typeof(WarnFill)))
            {
                if (!WarnReadArt.Turned(fill) || seen.Contains(fill)) continue;
                good = false;
                report.Add($"{fill}: fills another way and is not among those approved");
                Console.Error.WriteLine(report[report.Count - 1]);
            }
            Png.Save(SkillFxPreview.Sheet(sheet), Path.Combine(folder, "turned.png"));
            return good;
        }

        // How many pixels break the one rule of filling: changed before the front has come to them, or not its colour on it.
        static int Strays(HazardField field, byte[] buffer, byte[] empty, int filled, Rgba bright, WarnWay way = WarnWay.Out)
        {
            int wrong = 0;
            float extent = 1;
            for (int i = 0; i < field.Fill.Length; i++) if (field.Depth[i] > 0) extent = Math.Max(extent, BossWarnArt.Reach(field, i, field.Width));
            for (int i = 0; i < field.Fill.Length; i++)
            {
                if (field.Depth[i] <= 2) continue;
                int at = i * 4, due = BossWarnArt.Due(field, way, i, extent, out float wide);
                if (due > filled || filled == 0)
                {
                    for (int k = 0; empty != null && k < 4; k++) if (buffer[at + k] != empty[at + k]) { wrong++; break; }
                }
                else if (due > filled - field.Front * wide && (buffer[at] != bright.R || buffer[at + 1] != bright.G || buffer[at + 2] != bright.B)) wrong++;
            }
            return wrong;
        }

        static List<PixelImage> Padded(List<PixelImage> bits)
        {
            var cells = new List<PixelImage>();
            foreach (var bit in bits)
            {
                var cell = new PixelImage(11, 11);
                cell.Fill(0, 0, 11, 11, Rgba.Hex("#3A3440"));
                for (int y = 0; y < bit.Height; y++)
                    for (int x = 0; x < bit.Width; x++)
                        if (bit.IsSet(x, y)) cell.Blend(x + (11 - bit.Width) / 2, y + (11 - bit.Height) / 2, bit[x, y]);
                cells.Add(cell);
            }
            return cells;
        }

        // The picture laid over the floor, with a margin.
        static PixelImage Over(PixelImage floor, HazardField field, byte[] buffer)
        {
            const int margin = 4;
            var cell = new PixelImage(field.Width + margin * 2, field.Height + margin * 2);
            for (int y = 0; y < cell.Height; y++)
                for (int x = 0; x < cell.Width; x++)
                    cell[x, y] = floor[x % floor.Width, y % floor.Height];
            var image = HazardArt.Image(field, buffer);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (image.IsSet(x, y)) cell.Blend(x + margin, y + margin, image[x, y]);
            return cell;
        }
    }
}

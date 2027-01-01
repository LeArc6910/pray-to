using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game.Core;

namespace Game.Client
{
    // The black hydra (EB9, BlackHydraArt): at rest from eight sides (hydra_look.png) and with its necks cut and grown (hydra_heads.png),
    // and all it does (HydraFilm).
    static partial class Motions
    {
        public static bool BlackHydra(string folder, string only)
        {
            Directory.CreateDirectory(folder);
            if (only == null || only == "look") HydraLooks(folder);
            if (only == null || only == "riser") HydraRisers(folder);
            bool any = only == null || only == "look" || only == "riser";
            foreach (string name in HydraFilms)
            {
                if (only != null && only != "film" && only != name) continue;
                HydraFilm(folder, name);
                any = true;
            }
            if (!any) Console.WriteLine("black_hydra: look, riser, film, " + string.Join(", ", HydraFilms));
            return any;
        }

        static readonly string[] HydraFilms =
        {
            "idle", "sleep", "enter", "walk", "turn", "roar", "stun", "tired", "cut", "regrow", "fall", "hydra_bite", "hydra_jets", "black_rain", "hydra_sweep",
            "hydra_dive", "hydra_rope", "hydra_quarrel", "black_pillar", "mother_tide",
        };

        struct HydraMark
        {
            public float Told, Lands;
            public string Beat;
            public int Run, Nth;
        }

        // Where a mark lies from the middle of the body as it faces, much as World.BlackHydra.cs lays it: for some of them only which way.
        static readonly Dictionary<string, float[]> HydraWays = new Dictionary<string, float[]>
        {
            { "drop", new[] { 60f, 180, 300 } }, { "geyser", new[] { 60f, 180, 300 } }, { "hole", new[] { 60f, 180, 300 } }, { "channel", new[] { 0f } }, { "untwist", new[] { 90f, -90 } },
            { "untwist2", new[] { 90f, -90 } }, { "yank", new[] { 0f, 120, 240 } }, { "wave", new[] { 120f, 0, -120 } }, { "necks", new[] { 50f, 0, -50 } },
            { "neck", new[] { 0f, 120, -120 } }, { "drag", new[] { 22f, 142, -98 } }, { "fork", new[] { 74f, 14, 194, 134, -46, -106 } }, { "alone", new[] { 50f } },
            { "twin", new[] { 0f, 180 } }, { "four", new[] { 0f, 180, 90, -90 } }, { "split", new[] { 0f, 180, 60, 240, 120, 300 } },
            { "left", new[] { 68f } }, { "left2", new[] { 68f } }, { "right", new[] { -68f } },
        };

        // One thing it does, start to end: strip_<name>_a.png and _b.png (each blow as it is drawn back, as it lands and a little after,
        // from four sides; or pictures a little apart) and <name>.gif at the pace of the game, from before and from behind. What it
        // does goes through HydraGait as in the game, for as long as there; the blows come from the sheet, those of its second
        // phase (of its third for the last of them), told as the game tells them; a bite's spot is marked on the ground, and how far its head is from it is said.
        static void HydraFilm(string folder, string name)
        {
            const float step = 1f / 60, shown = 1f / 15;
            var marks = new List<HydraMark>();
            float length = 3, walked = 0, turned = 0;
            foreach (string line in File.ReadLines(FindSheet("Assets/_Project/Data/Bosses/boss_beats.csv")))
            {
                var at = line.Split(',');
                if (at.Length < 20 || at[0] != "black_hydra" || at[1] != name || at[2].Length > 0 && !at[2].Contains(name == "mother_tide" ? "3" : "2")) continue;
                float Number(int i, float or) => at[i].Length == 0 ? or : float.Parse(at[i], CultureInfo.InvariantCulture);
                for (int run = 0; run < (int)Number(16, 1); run++)
                {
                    float told = Number(4, 0) + run * Number(17, 0);
                    int many = HydraWays.TryGetValue(at[3], out var ways) && !(name == "hydra_dive" && at[3] == "wave") ? ways.Length : 1;
                    for (int n = 0; n < many; n++) marks.Add(new HydraMark { Told = told, Lands = told + Number(5, 0), Beat = at[3], Run = run, Nth = n });
                    length = MathF.Max(length, told + Number(5, 0) + 1.4f);
                }
            }
            marks.Sort((a, b) => a.Told != b.Told ? a.Told.CompareTo(b.Told) : a.Nth.CompareTo(b.Nth));
            bool blows = marks.Count > 0;
            var gait = new HydraGait();
            var moves = gait.Motion;
            // The state it is in from when on, for what is no blow.
            var state = BossState.Approach;
            float from = 0.2f, lasts = 0;
            const float enters = 4.8f;
            switch (name)
            {
                case "idle": length = 16; break;
                case "sleep": (state, from, lasts) = (BossState.Dormant, 0, 99); length = 9.6f; break;
                case "enter": (state, lasts) = (BossState.Enter, enters); length = 6; break;
                case "roar": (state, lasts) = (BossState.Roar, HydraGait.Roars); length = 2.8f; break;
                case "stun": (state, lasts) = (BossState.Stun, World.StunSeconds); length = 3; break;
                case "tired": (state, lasts) = (BossState.Groggy, World.GroggySeconds); length = 4.8f; break;
                case "cut": (state, from, lasts) = (BossState.Stun, 0.6f, World.HydraReel); length = 4; break;
                case "regrow": length = 3.4f; break;
                case "fall": length = HydraGait.Falls + 0.2f; break;
                case "walk": walked = 2.4f; length = 3.4f; break;
                case "turn": turned = 80; length = 3.2f; break;
                case "hydra_bite": turned = 22; break;
            }
            // When the pictures for the strips are taken.
            var stills = new List<float>();
            if (blows)
            {
                foreach (var mark in marks)
                {
                    if (mark.Nth > 0 || mark.Run > 1 && name != "black_pillar" && name != "mother_tide") continue;
                    if (mark.Beat == "hole") for (int i = 1; i <= 6; i++) stills.Add(mark.Told + i * 0.2f);
                    else { stills.Add(mark.Lands - 0.2f); stills.Add(mark.Lands); stills.Add(mark.Lands + 0.35f); }
                }
            }
            else for (int i = 0; i < (name == "idle" ? 24 : 18); i++) stills.Add((i + 0.5f) * length / (name == "idle" ? 24 : 18));
            stills.Sort();
            const int cw = 304, ch = 248;
            int w = BlackHydraArt.Width, h = BlackHydraArt.Height, across = blows ? 6 : 6;
            var views = blows ? new[] { new float[] { -48, 48 }, new float[] { -90, 180 } } : new[] { new float[] { -48 }, new float[] { 135 } };
            var sheets = new[] { new List<PixelImage>(), new List<PixelImage>() };
            var gif = new List<(Rgba[], int)>();
            // The ground: the body's place and way on it, the spots told of.
            float heading = 0, x = 0, y = 0, next = 0;
            var spots = new List<(HydraMark Mark, float X, float Y)>();
            int told_ = 0, still = 0, pictures = 0;
            float worst = 0, fastest = 0, fastestAt = 0;
            int fastestHead = 0;
            var were = new Bone3[3];
            var up = new List<(int Head, float Lands, float Stays)>();
            var lent = new[] { -99f, -99, -99 };
            var watch = new System.Diagnostics.Stopwatch();
            Bone3 Ahead(float way, float far) => new Bone3(MathF.Cos(way * MathF.PI / 180) * far, MathF.Sin(way * MathF.PI / 180) * far, 0);
            for (float t = 0; t < length; t += step)
            {
                while (told_ < marks.Count && marks[told_].Told <= t)
                {
                    var mark = marks[told_++];
                    // Whom it is after goes round it, now nearer, now farther.
                    float way = 40 * MathF.Sin(t * 1.3f + 0.6f), far = 6.4f + 1.8f * MathF.Sin(t * 2.1f);
                    if (mark.Beat == "drowsy" || mark.Beat == "drowsy_q") way = -48;
                    if (mark.Beat == "fierce_q") way = 60 - 25 * mark.Run;
                    var at = Ahead(way, far);
                    if (HydraWays.TryGetValue(mark.Beat, out var ways)) at = Ahead(ways[mark.Nth % ways.Length], mark.Beat == "geyser" || mark.Beat == "drop" ? 5.6f : 8);
                    else if (mark.Beat == "jet_l" || mark.Beat == "jet_r") at = Ahead((52 - 21 * mark.Run) * (mark.Beat == "jet_l" ? 1 : -1), 8);
                    else if (mark.Beat == "rope" || mark.Beat == "rope2" || mark.Beat == "splash" || mark.Beat == "snap") at = Ahead(way * 0.4f, 8);
                    else if (mark.Beat == "whip" || mark.Beat == "rim" || mark.Beat == "coil" || mark.Beat.StartsWith("whirl") || mark.Beat == "stem" || mark.Beat == "pour" || mark.Beat == "last" || mark.Beat == "fill" || mark.Beat == "fill2" || mark.Beat == "flood" || mark.Beat == "fall") at = default;
                    float a = heading * MathF.PI / 180;
                    spots.Add((mark, x + at.X * MathF.Cos(a) - at.Y * MathF.Sin(a), y + at.X * MathF.Sin(a) + at.Y * MathF.Cos(a)));
                    moves.Tell(mark.Beat, mark.Run, mark.Lands - t, at);
                    if (name != "black_pillar" || !HydraBites(mark.Beat) && mark.Beat != "stem" && mark.Beat != "twin" && mark.Beat != "four" && mark.Beat != "split") continue;
                    // WorldView.HydraSprouts: a head that bites comes up there itself, any other lends its neck if it is free.
                    int one = !HydraBites(mark.Beat) ? Array.FindIndex(lent, l => l < t + 0.05f) : mark.Beat[0] == 'f' ? 0 : mark.Beat[0] == 's' ? 1 : 2;
                    if (one < 0) continue;
                    lent[one] = mark.Lands;
                    up.Add((one, mark.Lands, HydraBites(mark.Beat) ? 0.75f : 0.6f));
                }
                // As WorldView.AnimateHydra: the state, the blows, the necks.
                if (name == "fall") moves.Begin(HydraMotion.Whole.Fall, HydraGait.Falls);
                else gait.Takes(name == "enter" && t < from ? BossState.Dormant : t >= from && t < from + lasts ? state : blows ? BossState.Telegraph : BossState.Approach, false, enters, name == "cut");
                gait.Necks(name == "cut" && t >= from ? 2 : name == "regrow" && t < 1.4f ? 3 : 0, true);
                for (int i = 0; i < up.Count; i++)
                {
                    // WorldView.GrowHydraNecks.
                    if (up[i].Lands - t > 0.25f) continue;
                    moves.Grows(up[i].Head, MathF.Max(0, up[i].Lands - t), up[i].Stays);
                    up.RemoveAt(i--);
                }
                bool goes = walked > 0 && t > 0.5f && t < 2.8f, turns = turned > 0 && (name != "turn" || t > 0.4f && t < 2.2f);
                float on = goes ? walked * step : 0, round = turns ? turned * step : 0;
                heading += round;
                x += on * MathF.Cos(heading * MathF.PI / 180);
                y += on * MathF.Sin(heading * MathF.PI / 180);
                moves.Step(step, on, round, name == "turn" && t < 2.2f ? MathF.Max(0, 2.2f - t) * turned * 0.6f : 0, goes);
                // The most any head goes in one picture of the game: a leap of tiles is a jump, not a blow.
                for (int i = 0; i < 3; i++)
                {
                    var head = new Bone3(moves.Pose[HydraJoint.HeadAhead, i], moves.Pose[HydraJoint.HeadSide, i], moves.Pose[HydraJoint.HeadUp, i]);
                    float gone = (head - were[i]).Length;
                    were[i] = head;
                    if (t > 0 && gone > fastest && !moves.Look.Has(i) && !moves.Under) (fastest, fastestAt, fastestHead) = (gone, t, i);
                }
                PixelImage Shot(float side)
                {
                    var room = new PixelImage(w, h);
                    room.Fill(0, 0, w, h, new Rgba(92, 96, 104));
                    int floor = h - BlackHydraArt.Floor;
                    float c = MathF.Cos(side * MathF.PI / 180), s = MathF.Sin(side * MathF.PI / 180);
                    void Dot(float gx, float gy, int half, Rgba ink)
                    {
                        float px = (gx * c - gy * s) * 16, py = (gx * s + gy * c) * 16 * Game.Core.World.DragonFlat;
                        room.Fill(w / 2 + (int)MathF.Round(px) - half, floor - (int)MathF.Round(py) - half / 2, half * 2, Math.Max(1, half), ink);
                    }
                    for (int gx = -12; gx <= 12; gx += 2) for (int gy = -12; gy <= 12; gy += 2) Dot(gx - x % 2, gy - y % 2, 1, new Rgba(70, 74, 82));
                    foreach (var spot in spots) if (HydraBites(spot.Mark.Beat) && t < spot.Mark.Lands + 0.6f) Dot(spot.X - x, spot.Y - y, 7, t >= spot.Mark.Lands - 0.01f ? new Rgba(220, 90, 80) : new Rgba(200, 180, 90));
                    watch.Start();
                    if (!moves.Under) room.Draw(BlackHydraArt.Draw(moves.Pose, (side + heading) * MathF.PI / 180, moves.Look), 0, 0);
                    pictures++;
                    watch.Stop();
                    for (int i = 0; i < 3 && moves.Look.Sunk; i++)
                    {
                        var riser = moves.Riser(i);
                        if (riser.Up <= 0) continue;
                        var hole = Ahead(60 + 120 * i + side, 5.4f);
                        room.Draw(BlackHydraArt.DrawRiser(i, riser.Up, MathF.Atan2(-hole.Y, -hole.X) + riser.Turn, riser.Jaw, riser.Water), w / 2 + (int)(hole.X * 16) - BlackHydraArt.RiserWidth / 2,
                            floor - (int)(hole.Y * 16 * Game.Core.World.DragonFlat) - BlackHydraArt.RiserHeight + BlackHydraArt.RiserFloor);
                    }
                    return room;
                }
                if (t + 0.001f >= next)
                {
                    next += shown;
                    var both = new PixelImage(w * 2, h);
                    both.Draw(Shot(-48), 0, 0);
                    both.Draw(Shot(128), w, 0);
                    gif.Add((Rows(both), 7));
                }
                while (still < stills.Count && t + 0.001f >= stills[still])
                {
                    still++;
                    for (int v = 0; v < 2; v++) foreach (float side in views[v]) sheets[v].Add(Shot(side));
                }
                // In the pillar those that bite come up there as necks of their own (Grows): the heads on the body are under water.
                foreach (var spot in spots)
                {
                    if (name == "black_pillar" || !HydraBites(spot.Mark.Beat) || t < spot.Mark.Lands - 0.001f || t - step >= spot.Mark.Lands - 0.001f) continue;
                    int head = spot.Mark.Beat[0] == 'f' ? 0 : spot.Mark.Beat[0] == 's' ? 1 : 2;
                    BlackHydraArt.Draw(moves.Pose, heading * MathF.PI / 180, moves.Look);
                    var skull = Bone3.Lerp(BlackHydraArt.Last.Head[head], BlackHydraArt.Last.Mouth[head], 0.5f);
                    float a = heading * MathF.PI / 180, sx = x + skull.X * MathF.Cos(a) - skull.Y * MathF.Sin(a), sy = y + skull.X * MathF.Sin(a) + skull.Y * MathF.Cos(a);
                    float off = MathF.Sqrt((sx - spot.X) * (sx - spot.X) + (sy - spot.Y) * (sy - spot.Y));
                    worst = MathF.Max(worst, off);
                    Console.WriteLine($"  {spot.Mark.Beat} {spot.Mark.Run}: {off:0.00} tiles off its spot, {skull.Z:0.00} up");
                }
            }
            for (int v = 0; v < 2; v++)
            {
                var all = sheets[v];
                // Of the blows, one row to each: all of it from one side, then from the other.
                if (blows)
                {
                    var rows = new List<PixelImage>();
                    for (int i = 0; i + 5 < all.Count; i += 6) for (int k = 0; k < 2; k++) for (int n = 0; n < 3; n++) rows.Add(all[i + n * 2 + k]);
                    all = rows;
                }
                var sheet = new PixelImage(cw * across, ch * ((all.Count + across - 1) / across));
                for (int i = 0; i < all.Count; i++)
                {
                    for (int py = 0; py < ch; py++) for (int px = 0; px < cw; px++) sheet[i % across * cw + px, i / across * ch + py] = px == 0 || py == 0 ? new Rgba(40, 42, 48) : all[i][px + (w - cw) / 2, py + 48];
                }
                Png.Save(sheet, Path.Combine(folder, "strip_" + name + (v == 0 ? "_a.png" : "_b.png")));
            }
            Gif.Save(Path.Combine(folder, name + ".gif"), w * 2, h, gif);
            Console.WriteLine($"{name}: {watch.ElapsedMilliseconds / (float)Math.Max(1, pictures):0.0} ms a picture" + (worst > 0 ? $", at most {worst:0.00} tiles off a spot" : "") + $", at most {fastest:0.00} tiles in a sixtieth (head {fastestHead} at {fastestAt:0.00})");
        }

        static bool HydraBites(string beat) => beat.StartsWith("fierce") || beat.StartsWith("sly") || beat.StartsWith("drowsy");

        // One neck by itself coming up out of its hole: each head from under to up, then with its jaws open, its throat full and looking other ways.
        static void HydraRisers(string folder)
        {
            const int w = BlackHydraArt.RiserWidth, h = BlackHydraArt.RiserHeight;
            var shown = new (float Up, float Yaw, float Jaw, float Water)[] { (0.25f, -90, 20, 0), (0.5f, -90, 40, 0), (0.8f, -90, 50, 0), (1, -90, 10, 0), (1, -45, 50, 1), (0.85f, 0, 8, 1), (1, 45, 20, 0), (1, 90, 20, 0), (1, 180, 44, 0.5f) };
            var sheet = new PixelImage(w * shown.Length, h * 3);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, new Rgba(92, 96, 104));
            for (int head = 0; head < 3; head++)
            {
                for (int i = 0; i < shown.Length; i++)
                {
                    sheet.Fill(i * w + 40, (head + 1) * h - BlackHydraArt.RiserFloor, 80, 1, new Rgba(70, 74, 82));
                    sheet.Draw(BlackHydraArt.DrawRiser(head, shown[i].Up, shown[i].Yaw * MathF.PI / 180, shown[i].Jaw, shown[i].Water), i * w, head * h);
                }
            }
            Png.Save(sheet, Path.Combine(folder, "hydra_riser.png"));
        }

        static void HydraLooks(string folder)
        {
            const int w = BlackHydraArt.Width, h = BlackHydraArt.Height;
            var sheet = new PixelImage(w * 4, h * 2);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, new Rgba(216, 218, 220));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 8; i++) sheet.Draw(BlackHydraArt.Draw(HydraPose.Stand(), DragonSides[i] * MathF.PI / 180, HydraLook.Whole), i % 4 * w, (1 - i / 4) * h);
            Console.WriteLine("hydra: " + watch.ElapsedMilliseconds / 8 + " ms a picture");
            Png.Save(sheet, Path.Combine(folder, "hydra_look.png"));
            sheet.Fill(0, 0, sheet.Width, sheet.Height, new Rgba(92, 96, 104));
            var rope = HydraPose.Stand();
            rope[HydraJoint.Twist] = 1;
            for (int i = 0; i < 3; i++)
            {
                rope[HydraJoint.HeadAhead, i] = 7.4f;
                rope[HydraJoint.HeadSide, i] = (1 - i) * 1.2f;
                rope[HydraJoint.HeadUp, i] = 1.6f;
                rope[HydraJoint.HeadYaw, i] = (1 - i) * 12;
            }
            var sunk = HydraPose.Stand();
            sunk[HydraJoint.Up] = -1.6f;
            HydraLook Look(int gone, float one, float two, float water, bool sinks) => new HydraLook { Gone = gone, Lit = water > 0.5f ? 1 << 1 : 0, Grown0 = one, Grown1 = 1, Grown2 = two, Water0 = water, Water1 = water, Water2 = water, Glow = water, Sunk = sinks };
            var shown = new (HydraPose Pose, HydraLook Look)[]
            {
                (HydraPose.Stand(), Look(2, 1, 1, 0, false)), (HydraPose.Stand(), Look(5, 1, 1, 0, false)), (HydraPose.Stand(), Look(0, 0.4f, 0.75f, 0, false)), (rope, Look(0, 1, 1, 0.6f, false)),
            };
            for (int i = 0; i < 8; i++)
            {
                var (pose, look) = i == 6 ? (sunk, Look(0, 1, 1, 1, true)) : shown[i % 4];
                sheet.Draw(BlackHydraArt.Draw(pose, (i < 4 ? -45 : 0) * MathF.PI / 180, look), i % 4 * w, (1 - i / 4) * h);
            }
            Png.Save(sheet, Path.Combine(folder, "hydra_heads.png"));
        }
    }
}

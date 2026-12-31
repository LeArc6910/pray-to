using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The crystal queen cut from real crystal (Docs/BossLook.md): the pictures of her abdomen, head and crown keep
    // their colours and shapes, but every patch of colour becomes a flat face with a direction of its own; her legs
    // are prisms whose faces run slantwise from joint to joint; and all of her is lit at once from the upper left,
    // what is nearer shading what is behind. The skeleton, the poses and every point other code reads (JointsOf) are
    // CrystalQueenArt.cs's own. With Traits at None the older picture comes out, dot for dot.
    static partial class CrystalQueenArt
    {
        [Flags]
        public enum Trait
        {
            None = 0,
            // The parts of the picture lose the black line round each; ink only where one stands clear of another.
            Joined = 1,
            // One light over the whole body, and shadows cast across it.
            Light = 2,
            // Legs swelling and narrowing from joint to joint, spurs at the knees, small crystals grown on the back.
            Rough = 4,
            // The cut faces, their bright edges and the light held inside them.
            Grain = 8,
            All = Joined | Light | Rough | Grain,
        }

        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        enum Hue : byte
        {
            None,
            Ice,
            Rose,
            Crown,
        }

        struct Cell
        {
            // How near the viewer, the way its face looks on the screen (right, down, toward the viewer), lightness of
            // its own in steps of the ramp, how much of the light it takes (an eye takes little), a gleam on top of all
            // that, and how hot the light inside burns.
            public float Z, X, Y, N, Tone, Take, Gleam, Heat;
            public Hue Hue;
            public sbyte Part;
        }

        const int WaistPart = 20, AbdomenPart = 21, HeadPart = 22, CrownPart = 23, GrowthPart = 24, FangPart = 25;

        [ThreadStatic] static Cell[] cells;

        static readonly Rgba[] IceRamp =
        {
            new Rgba(26, 36, 82), new Rgba(40, 70, 122), new Rgba(58, 108, 158), new Rgba(88, 150, 194), new Rgba(130, 196, 223), new Rgba(178, 227, 241), new Rgba(215, 247, 252), new Rgba(254, 254, 254),
        };
        static readonly Rgba[] RoseRamp =
        {
            new Rgba(70, 20, 78), new Rgba(116, 38, 108), new Rgba(164, 70, 144), new Rgba(204, 110, 172), new Rgba(230, 146, 192), new Rgba(243, 184, 218), new Rgba(253, 222, 243), new Rgba(254, 254, 254),
        };
        static readonly Rgba[] CrownRamp =
        {
            new Rgba(52, 6, 48), new Rgba(104, 16, 72), new Rgba(150, 32, 104), new Rgba(192, 66, 142), new Rgba(230, 124, 184), new Rgba(246, 184, 220), new Rgba(254, 226, 247), new Rgba(254, 254, 254),
        };

        // ---- The pictures cut into faces. ----

        sealed class Cut
        {
            public int Width, Height;
            // Z holds how far the face stands out (0 at the rim, 1 in the middle).
            public Cell[] Cells;
        }

        static readonly Dictionary<(BossView, int, Trait), Cut> Cuts = new Dictionary<(BossView, int, Trait), Cut>();

        static float Luma(Rgba c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

        static Cut CutOf(BossView view, int part)
        {
            lock (Cuts)
            {
                if (Cuts.TryGetValue((view, part, Traits), out var cut)) return cut;
                cut = Carve(PartOf(view, part), part, (int)view * 3 + part);
                Cuts[(view, part, Traits)] = cut;
                return cut;
            }
        }

        static Cut Carve(PixelImage source, int part, int salt)
        {
            int w = source.Width, h = source.Height;
            var solid = new bool[w * h];
            bool Clear(int x, int y) => x < 0 || y < 0 || x >= w || y >= h || source[x, y].A == 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (Clear(x, y)) continue;
                    // The black line round the part goes; black inside it stays as a deep cleft.
                    bool rim = Luma(source[x, y]) < 16 && (Clear(x - 1, y) || Clear(x + 1, y) || Clear(x, y - 1) || Clear(x, y + 1) || Clear(x - 1, y - 1) || Clear(x + 1, y - 1) || Clear(x - 1, y + 1) || Clear(x + 1, y + 1));
                    solid[y * w + x] = !rim;
                }
            KeepLargest(solid, w, h);

            int minX = w, maxX = 0, minY = h, maxY = 0;
            for (int i = 0; i < solid.Length; i++)
            {
                if (!solid[i]) continue;
                minX = Math.Min(minX, i % w);
                maxX = Math.Max(maxX, i % w);
                minY = Math.Min(minY, i / w);
                maxY = Math.Max(maxY, i / w);
            }
            float midX = (minX + maxX) / 2f, midY = (minY + maxY) / 2f, rx = (maxX - minX) / 2f + 0.8f, ry = (maxY - minY) / 2f + 0.8f;

            // The faces: one broad table up toward the light, a ring round it, and a narrower ring at the rim.
            var seeds = new List<(float X, float Y)> { (-0.16f, -0.2f) };
            int inner = part == 0 ? 5 : 4, outer = part == 0 ? 8 : 6;
            for (int k = 0; k < inner; k++) seeds.Add(Around(k, inner, 0.5f, salt));
            for (int k = 0; k < outer; k++) seeds.Add(Around(k + 0.5f, outer, 0.86f, salt + 40));

            var cut = new Cut { Width = w, Height = h, Cells = new Cell[w * h] };
            var face = new int[w * h];
            var pink = new float[seeds.Count];
            var tone = new float[seeds.Count];
            var count = new int[seeds.Count];
            for (int i = 0; i < solid.Length; i++)
            {
                if (!solid[i]) continue;
                float u = (i % w - midX) / rx, v = (i / w - midY) / ry;
                float r = Math.Min(0.999f, (float)Math.Sqrt(u * u + v * v));
                // Unrolled, so that the faces near the rim are seen narrower.
                float open = r < 0.01f ? 1 : (float)(Math.Asin(r) / (Math.PI / 2)) / r;
                u *= open;
                v *= open;
                float best = float.MaxValue;
                for (int k = 0; k < seeds.Count; k++)
                {
                    float d = (u - seeds[k].X) * (u - seeds[k].X) + (v - seeds[k].Y) * (v - seeds[k].Y);
                    if (d >= best) continue;
                    best = d;
                    face[i] = k;
                }
                var c = source[i % w, i / w];
                if (Luma(c) < 96) continue;
                count[face[i]]++;
                tone[face[i]] += Luma(c);
                if (c.R > c.B - 8 && c.R > c.G) pink[face[i]]++;
            }
            for (int i = 0; i < solid.Length; i++)
            {
                if (!solid[i]) continue;
                int x = i % w, y = i / w, f = face[i];
                var c = source[x, y];
                float luma = Luma(c), u = (x - midX) / rx, v = (y - midY) / ry, r2 = Math.Min(0.98f, u * u + v * v);
                ref var cell = ref cut.Cells[i];
                cell.Z = (float)Math.Sqrt(1 - r2);
                cell.Take = 1;
                bool rosy = c.R > c.B - 8 && c.R > c.G;
                if (part == 2)
                {
                    // The crown is cut finely in the picture already: its own light and dark are its faces.
                    cell.Hue = Hue.Crown;
                    cell.Tone = Step(CrownRamp, luma) - 3.6f;
                    cell.X = u * 0.5f;
                    cell.Y = -0.25f + v * 0.35f;
                    cell.N = (float)Math.Sqrt(Math.Max(0.1f, 1 - cell.X * cell.X - cell.Y * cell.Y));
                    cell.Take = 0.55f;
                    continue;
                }
                if (luma < 96)
                {
                    // Eyes, and the clefts between the gems.
                    cell.Hue = Hue.Crown;
                    cell.Tone = Step(CrownRamp, luma);
                    cell.N = 1;
                    cell.Take = 0;
                    continue;
                }
                if (x > 0 && y > 0 && x < w - 1 && part == 1 && Luma(source[x - 1, y]) < 96 && Luma(source[x + 1, y]) < 96 && Luma(source[x, y - 1]) < 96)
                {
                    // A pupil: a point of light ringed in dark.
                    cell.Hue = Hue.Crown;
                    cell.Tone = 5;
                    cell.N = 1;
                    cell.Take = 0;
                    continue;
                }
                int n = Math.Max(1, count[f]);
                cell.Hue = (Is(Trait.Grain) ? pink[f] / n > 0.5f : rosy) ? Hue.Rose : Hue.Ice;
                float mean = tone[f] / n;
                float su = Is(Trait.Grain) ? seeds[f].X : u, sv = Is(Trait.Grain) ? seeds[f].Y : v;
                float sr = Math.Min(0.96f, (float)Math.Sqrt(su * su + sv * sv));
                float bend = sr < 0.01f ? 0 : (float)Math.Sin(sr * Math.PI / 2 * 0.95f) / sr;
                cell.X = su * bend + (PixelNoise.Hash(f, 3, salt) % 100 / 100f - 0.5f) * 0.3f;
                cell.Y = sv * bend + (PixelNoise.Hash(f, 7, salt) % 100 / 100f - 0.5f) * 0.3f;
                cell.N = (float)Math.Cos(sr * Math.PI / 2 * 0.95f) + 0.15f;
                float length = (float)Math.Sqrt(cell.X * cell.X + cell.Y * cell.Y + cell.N * cell.N);
                cell.X /= length;
                cell.Y /= length;
                cell.N /= length;
                cell.Tone = (mean - 190) / 60f + (luma - mean) / (Is(Trait.Grain) ? 400f : 45f);
                if (!Is(Trait.Grain)) continue;
                // No two faces side by side are quite as clear; a slanting gleam crosses the broad one.
                cell.Tone += f == 0 ? -0.1f : f % 2 == 0 ? 0.4f : -0.4f;
                float slant = (x - midX) + (y - midY) * 0.8f + rx * 0.28f;
                if (f == 0 && part == 0 && slant > -1.4f && slant < 0.9f) cell.Gleam = 1;
                // Where two faces meet: the edge toward the light catches it, the one away is a thin dark seam.
                int up = y > 0 && solid[i - w] ? face[i - w] : f, left = x > 0 && solid[i - 1] ? face[i - 1] : f;
                if (up != f || left != f)
                {
                    int other = up != f ? up : left;
                    float mine = -seeds[f].X - seeds[f].Y, its = -seeds[other].X - seeds[other].Y;
                    cell.Gleam = mine < its ? 1.3f : 0;
                }
            }
            return cut;
        }

        static (float X, float Y) Around(float k, int of, float out_, int salt)
        {
            float a = (k + (PixelNoise.Hash((int)(k * 2), 1, salt) % 100 / 100f - 0.5f) * 0.55f) * 2 * (float)Math.PI / of;
            float r = out_ + (PixelNoise.Hash((int)(k * 2), 2, salt) % 100 / 100f - 0.5f) * 0.16f;
            return (r * (float)Math.Cos(a), r * (float)Math.Sin(a));
        }

        // Which step of a ramp is as light as this.
        static float Step(Rgba[] ramp, float luma)
        {
            for (int k = 1; k < ramp.Length; k++)
            {
                float a = Luma(ramp[k - 1]), b = Luma(ramp[k]);
                if (luma <= b) return k - 1 + Math.Max(0, (luma - a) / (b - a));
            }
            return ramp.Length - 1;
        }

        // Specks standing apart from the part (loose glints with a black line round them) are left out.
        static void KeepLargest(bool[] solid, int w, int h)
        {
            var group = new int[solid.Length];
            var stack = new Stack<int>();
            int groups = 0, best = 0, most = 0;
            for (int i = 0; i < solid.Length; i++)
            {
                if (!solid[i] || group[i] != 0) continue;
                groups++;
                int size = 0;
                stack.Push(i);
                group[i] = groups;
                while (stack.Count > 0)
                {
                    int at = stack.Pop();
                    size++;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int x = at % w + dx, y = at / w + dy;
                            if (x < 0 || y < 0 || x >= w || y >= h || !solid[y * w + x] || group[y * w + x] != 0) continue;
                            group[y * w + x] = groups;
                            stack.Push(y * w + x);
                        }
                }
                if (size <= most) continue;
                most = size;
                best = groups;
            }
            for (int i = 0; i < solid.Length; i++) solid[i] = solid[i] && group[i] == best;
        }

        // ---- Putting her together. ----

        static void Set(Cell[] into, int x, int y, in Cell cell)
        {
            if (x < 1 || y < 1 || x >= Width - 1 || y >= Height - 1) return;
            into[y * Width + x] = cell;
        }

        static void Place(Cell[] into, Cut cut, float midX, float midY, float cx, float cy, float scale, float z, float depth, int part, float glow)
        {
            int halfW = (int)Math.Ceiling(cut.Width * scale), halfH = (int)Math.Ceiling(cut.Height * scale);
            int baseX = (int)Math.Round(cx - midX), baseY = (int)Math.Round(cy - midY);
            bool same = Math.Abs(scale - 1) < 0.005f;
            for (int y = (int)(cy - halfH); y <= (int)(cy + halfH); y++)
                for (int x = (int)(cx - halfW); x <= (int)(cx + halfW); x++)
                {
                    int sx = same ? x - baseX : (int)Math.Floor(midX + (x - (baseX + midX)) / scale + 0.5f);
                    int sy = same ? y - baseY : (int)Math.Floor(midY + (y - (baseY + midY)) / scale + 0.5f);
                    if (sx < 0 || sy < 0 || sx >= cut.Width || sy >= cut.Height) continue;
                    var cell = cut.Cells[sy * cut.Width + sx];
                    if (cell.Hue == Hue.None) continue;
                    // Light held in the crystal shows most where it is thickest.
                    if (glow > 0 && cell.Hue != Hue.Ice) cell.Heat = part == CrownPart ? glow : glow * (0.4f + 0.6f * cell.Z * cell.Z);
                    cell.Z = z + cell.Z * depth;
                    cell.Part = (sbyte)part;
                    Set(into, x, y, cell);
                }
        }

        // One length of crystal from a to b, so wide at each end, with three faces along it; the ridge between them runs
        // slantwise from side to side (cross -1 or 1) or straight (0).
        static void Prism(Cell[] into, float ax, float ay, float az, float bx, float by, float bz, float from, float to, float cross, float tone, Hue hue, int part)
        {
            float dx = bx - ax, dy = by - ay, length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.05f) return;
            dx /= length;
            dy /= length;
            // The side nearer the light.
            float px = dy, py = -dx;
            if (px * -0.52f + py * -0.66f < 0)
            {
                px = -px;
                py = -py;
            }
            float most = Math.Max(from, to) + 1;
            for (int y = (int)Math.Floor(Math.Min(ay, by) - most); y <= (int)Math.Ceiling(Math.Max(ay, by) + most); y++)
                for (int x = (int)Math.Floor(Math.Min(ax, bx) - most); x <= (int)Math.Ceiling(Math.Max(ax, bx) + most); x++)
                {
                    float along = (x - ax) * dx + (y - ay) * dy;
                    if (along < -0.5f || along > length + 0.5f) continue;
                    float u = Math.Max(0, Math.Min(1, along / length));
                    float radius = Math.Max(0.5f, from + (to - from) * u);
                    float across = ((x - ax) * px + (y - ay) * py) / radius;
                    if (Math.Abs(across) > 1) continue;
                    float ridge = Is(Trait.Grain) ? cross * (u - 0.5f) * 1.1f : 0;
                    var cell = new Cell { Hue = hue, Part = (sbyte)part, Take = 1, Tone = tone, Z = az + (bz - az) * u + radius * (1 - Math.Abs(across)) };
                    float side = across > ridge + 0.28f ? 0.86f : across < ridge - 0.42f ? -0.82f : 0.12f;
                    float slope = (from - to) / length;
                    cell.X = px * side + dx * slope;
                    cell.Y = py * side + dy * slope;
                    cell.N = (float)Math.Sqrt(Math.Max(0.05f, 1 - side * side));
                    // The ridge itself, a thin line of light.
                    if (Is(Trait.Grain) && radius > 1.1f && Math.Abs(across - ridge - 0.28f) * radius < 0.42f) cell.Gleam = 0.9f;
                    Set(into, x, y, cell);
                }
        }

        // One leg of crystal: a thigh that swells and narrows, a gem at the knee with a spur behind it, and a shin
        // stepping down at a broken collar to a needle.
        static void Limb(Cell[] into, int leg, Dot hip, Dot knee, Dot foot, bool far, int phase)
        {
            bool rough = Is(Trait.Rough);
            float dim = far ? -0.5f : 0.35f;
            void Length(Dot a, Dot b, (float At, float Radius, float Tone)[] cuts, int turn)
            {
                for (int k = 1; k < cuts.Length; k++)
                {
                    float u = cuts[k - 1].At, v = cuts[k].At;
                    Prism(into, a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u, a.Deep + (b.Deep - a.Deep) * u, a.X + (b.X - a.X) * v, a.Y + (b.Y - a.Y) * v, a.Deep + (b.Deep - a.Deep) * v,
                        cuts[k - 1].Radius, k == cuts.Length - 1 || cuts[k].Tone > -5 ? cuts[k].Radius : cuts[k - 1].Radius, (k + turn) % 2 == 0 ? 1 : -1, cuts[k].Tone + dim, Hue.Ice, leg);
                }
            }
            int pair = leg % 4;
            float big = pair == 0 ? 1.08f : pair == 3 ? 1.04f : 0.95f;
            if (rough)
            {
                Length(hip, knee, new[] { (0f, 1.5f * big, 0f), (0.34f, 2.4f * big, -0.2f), (0.86f, 1.35f * big, 0.2f), (1f, 1.6f * big, -0.6f) }, pair);
                Length(knee, foot, new[] { (0f, 1.5f * big, -0.3f), (0.2f, 2.05f * big, 0.2f), (0.52f, 1.25f * big, -0.1f), (0.6f, 1.6f * big, 0.6f), (0.86f, 0.8f, 0f), (1f, 0.4f, -0.6f) }, pair + 1);
            }
            else
            {
                Length(hip, knee, new[] { (0f, 1.9f, 0f), (1f, 1.6f, 0f) }, 0);
                Length(knee, foot, new[] { (0f, 1.7f, 0f), (1f, 0.45f, 0f) }, 1);
            }
            // The knee.
            float ox = knee.X - hip.X, oy = (knee.Y - hip.Y) * 0.8f, o = (float)Math.Sqrt(ox * ox + oy * oy);
            if (rough && o > 3)
            {
                float reach = pair == 0 ? 3.8f : pair == 3 ? 3.2f : 2.6f;
                Prism(into, knee.X, knee.Y, knee.Deep, knee.X + ox / o * reach, knee.Y + oy / o * reach, knee.Deep, 1.4f, 0.3f, 0, 0.3f + dim, Hue.Ice, leg);
            }
            int kx = (int)Math.Round(knee.X), ky = (int)Math.Round(knee.Y);
            float heat = phase >= 3 ? 1.6f : phase >= 2 ? 0.8f : 0;
            void Gem(int x, int y, float tone) => Set(into, x, y, new Cell { Hue = Hue.Crown, Part = (sbyte)leg, N = 1, Tone = Math.Min(6.6f, tone + heat + dim), Z = knee.Deep + 2.2f });
            Gem(kx, ky, 4.2f);
            Gem(kx + 1, ky, 2.6f);
            Gem(kx, ky + 1, 2.2f);
            Gem(kx, ky - 1, far ? 3.6f : 5.6f);
            if (!far) Gem(kx - 1, ky, 4.4f);
        }

        // A lump of clear crystal between the parts, cut in a few faces.
        static void Knot(Cell[] into, float cx, float cy, float rx, float ry, float z, float depth, int part)
        {
            for (int y = (int)(cy - ry); y <= (int)(cy + ry + 1); y++)
                for (int x = (int)(cx - rx); x <= (int)(cx + rx + 1); x++)
                {
                    float u = (x - cx) / rx, v = (y - cy) / ry, d = u * u + v * v;
                    if (d > 1) continue;
                    var cell = new Cell { Hue = Hue.Ice, Part = (sbyte)part, Take = 1, Tone = -0.7f, Z = z + depth * (float)Math.Sqrt(1 - d) };
                    cell.X = u < -0.25f ? -0.6f : u > 0.3f ? 0.65f : 0;
                    cell.Y = v < -0.2f ? -0.6f : v > 0.35f ? 0.7f : 0.1f;
                    cell.N = (float)Math.Sqrt(Math.Max(0.1f, 1 - cell.X * cell.X - cell.Y * cell.Y));
                    Set(into, x, y, cell);
                }
        }

        // Small crystals grown on the back of the abdomen, no two alike.
        static readonly (float Angle, float Out, float Length, float Wide, bool Rosy)[] Growths =
        {
            (-2.8f, 0.8f, 2.6f, 1.4f, false), (-2.3f, 0.72f, 5f, 2f, true), (-1.8f, 0.86f, 2.8f, 1.4f, false), (-1f, 0.8f, 3.8f, 1.7f, false),
        };

        static void Compose(PixelImage image, BossView view, Rig rig, List<(float Deep, int What)> order, Dot[] hips, Dot[] knees, Dot[] feet, Pose p, int phase, float cos, float sin,
            (float X, float Y, float Deep) chest, (float X, float Y) head, (float X, float Y, float Deep) abdomen, (float X, float Y) mouth, (float X, float Y) crownAt, float gemGlow, float crownGlow)
        {
            var into = cells ??= new Cell[Width * Height];
            Array.Clear(into, 0, into.Length);
            bool faceHidden = view == BossView.Back || view == BossView.BackSide;
            foreach (var (_, what) in order)
            {
                if (what < 8)
                {
                    Limb(into, what, hips[what], knees[what], feet[what], hips[what].Deep < chest.Deep - 0.5f, phase);
                    continue;
                }
                if (what == 8)
                {
                    float scale = 1 + p.Swell, rx = 11 * scale, ry = 8 * scale;
                    Knot(into, (head.X + abdomen.X) / 2, (head.Y + abdomen.Y) / 2 + 1, 4.4f, 3.8f, (chest.Deep + abdomen.Deep) / 2, 3, WaistPart);
                    if (p.Spike > 0.02f) Bristling(into, abdomen, rx, ry, p.Spike, true);
                    Place(into, CutOf(view, 0), rig.AbMidX, rig.AbMidY, abdomen.X, abdomen.Y, scale, abdomen.Deep, 8, AbdomenPart, gemGlow);
                    if (Is(Trait.Rough))
                        foreach (var (angle, far, length, wide, rosy) in Growths)
                        {
                            float ax = (float)Math.Cos(angle), ay = (float)Math.Sin(angle), bx = abdomen.X + ax * rx * far, by = abdomen.Y + ay * ry * far;
                            Prism(into, bx, by, abdomen.Deep + 4, bx + ax * length * 0.8f, by + ay * length - 0.6f, abdomen.Deep + 3, wide * scale, 0.3f, 0, rosy ? 0.5f + gemGlow : 0.2f, rosy ? Hue.Rose : Hue.Ice, GrowthPart);
                        }
                    if (p.Spike > 0.02f) Bristling(into, abdomen, rx, ry, p.Spike, false);
                    continue;
                }
                Knot(into, head.X, head.Y + 1, 6.8f, 5.4f, chest.Deep - 1, 3, WaistPart);
                if (view == BossView.BackSide) Hooks(into, mouth.X, mouth.Y, chest.Deep, cos, sin, p);
                Place(into, CutOf(view, 1), rig.HdMidX, rig.HdMidY, head.X, head.Y, 1, chest.Deep + 1, 6, HeadPart, 0);
                if (!faceHidden) Hooks(into, mouth.X, mouth.Y, chest.Deep + 5, cos, sin, p);
                var crown = CutOf(view, 2);
                Place(into, crown, (crown.Width - 1) / 2f, crown.Height - 1, crownAt.X, crownAt.Y + 1, 1, chest.Deep + 5, 4, CrownPart, crownGlow);
            }
            Lit(image, into, chest.Deep);
        }

        // The shards bristling out of the abdomen, where Spikes puts them.
        static void Bristling(Cell[] into, (float X, float Y, float Deep) abdomen, float rx, float ry, float amount, bool behind)
        {
            for (int k = 0; k < 9; k++)
            {
                float a = -2.6f + k * 0.65f, ax = (float)Math.Cos(a), ay = (float)Math.Sin(a);
                if ((ay < -0.2f) != behind) continue;
                float bx = abdomen.X + rx * 0.8f * ax, by = abdomen.Y + ry * 0.8f * ay, length = (5 + 3.5f * (k % 3 == 1 ? 1 : 0.45f)) * amount;
                Prism(into, bx, by, abdomen.Deep + (behind ? 1 : 6), bx + length * ax, by + length * ay - 2 * amount, abdomen.Deep + (behind ? 0 : 5), 1.9f, 0.3f, 0, 0.7f, k % 2 == 0 ? Hue.Ice : Hue.Rose, GrowthPart);
            }
        }

        // The fangs, where Fangs puts them: a stout root and a bright needle.
        static void Hooks(Cell[] into, float mx, float my, float z, float cos, float sin, Pose p)
        {
            float rx = -sin, ry = cos * Deep, ax = cos, ay = sin * Deep;
            for (int side = -1; side <= 1; side += 2)
            {
                float bx = mx + rx * side * 2.2f, by = my + ry * side * 2.2f;
                float spread = 0.4f + 2.2f * p.Fang, reach = 0.5f + 2.6f * p.Fang, drop = 3.4f - 0.7f * p.Fang;
                float tx = bx + rx * side * spread + ax * reach, ty = by + ry * side * spread + ay * reach + drop;
                float hx = (bx + tx) / 2 + rx * side * 0.8f, hy = (by + ty) / 2;
                Prism(into, bx, by - 1, z, hx, hy, z, 1.2f, 0.9f, 0, -1.4f, Hue.Crown, FangPart);
                Prism(into, hx, hy, z, tx, ty, z, 0.7f, 0.4f, 0, 1.2f + p.Fang, Hue.Crown, FangPart);
            }
        }

        // The cocoon she sleeps in, its prisms where Cocoon puts them: each cut slantwise along its length and at its
        // point, splinters about their feet, the near ones shading the far.
        static void Shelled(PixelImage image, float cx, float cy, float size, float crack)
        {
            var into = cells ??= new Cell[Width * Height];
            Array.Clear(into, 0, into.Length);
            var prisms = new (float Dx, float Dy, float Lean, float Tall, float Wide, bool Pink, float Z)[]
            {
                (-14, 8, -0.5f, 18, 4.6f, false, 0), (14, 8, 0.5f, 18, 4.6f, false, 0), (-8, 6, -0.25f, 26, 5.6f, true, 3), (8, 6, 0.25f, 25, 5.6f, true, 3), (0, 7, 0, 32, 6.6f, false, 7),
                (-19, 12, -0.7f, 11, 3.6f, true, 9), (19, 12, 0.7f, 11, 3.6f, true, 9), (-11, 12.5f, -0.45f, 8, 2.2f, false, 11), (12, 13, 0.4f, 7, 2, false, 11), (-4, 12, -0.1f, 16, 4.6f, true, 12), (5, 12, 0.12f, 15, 4.6f, false, 13),
                (0.5f, 13.5f, 0.15f, 6, 1.9f, true, 16),
            };
            for (int k = 0; k < prisms.Length; k++)
            {
                var (dx, dy, lean, tall, wide, pink, z) = prisms[k];
                // At the last the ones in the middle part, and the light in it shows between them.
                float parts = Math.Max(0, crack - 0.65f) / 0.35f;
                if (Math.Abs(dx) <= 5 && k != 4) dx += (dx < 0 ? -2.5f : 2.5f) * parts;
                if (k == 9 || k == 10) lean += (dx < 0 ? -0.22f : 0.22f) * parts;
                float bx = cx + dx * size, by = cy + dy, h = tall * size, half = wide * size, tx = bx + lean * h, ty = by - h;
                // Where the shaft ends and the point begins, a little to one side.
                float neck = 0.3f + 0.05f * (k % 3), nx = tx + (bx - tx) * neck, ny = ty + (by - ty) * neck;
                var hue = pink ? Hue.Rose : Hue.Ice;
                float mx = (bx + nx) / 2, my = (by + ny) / 2;
                Prism(into, bx, by, z, mx, my, z, half * 0.9f, half, k % 2 == 0 ? 0.7f : -0.7f, pink ? -0.3f : 0, hue, 30 + k);
                Prism(into, mx, my, z, nx, ny, z, half, half * 0.94f, k % 2 == 0 ? -0.5f : 0.6f, pink ? 0 : 0.3f, hue, 30 + k);
                Prism(into, nx, ny, z, tx + (k % 2 == 0 ? 0.8f : -0.8f), ty, z, half * 0.94f, 0.4f, k % 2 == 0 ? 1.2f : -1.2f, 0.6f, hue, 30 + k);
            }
            if (crack > 0)
                for (int i = 0; i < into.Length; i++)
                {
                    int k = into[i].Part - 30;
                    if (into[i].Hue == Hue.None || k < 0 || k >= prisms.Length) continue;
                    // The blue light goes from the outermost to the one in the middle, each brightest as it comes.
                    float turn = 1 - Math.Abs(prisms[k].Dx) / 19, now = crack * 1.25f - turn;
                    if (into[i].Hue == Hue.Rose) into[i].Heat = Math.Max(0, Math.Min(0.6f, now * 1.5f));
                    else into[i].Gleam += now <= 0 ? 0 : 0.9f + 1.4f * Math.Max(0, 1 - now * 4);
                }
            Lit(image, into, 6);
        }

        static void Lit(PixelImage image, Cell[] into, float middle)
        {
            const float lx = -0.52f, ly = -0.66f, lz = 0.54f;
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int at = y * Width + x;
                    ref var cell = ref into[at];
                    if (cell.Hue == Hue.None)
                    {
                        if (into[at - 1].Hue != Hue.None || into[at + 1].Hue != Hue.None || into[at - Width].Hue != Hue.None || into[at + Width].Hue != Hue.None) image[x, y] = Ink;
                        continue;
                    }
                    float gap = 0;
                    void Beside(int other)
                    {
                        if (into[other].Hue == Hue.None || into[other].Part == into[at].Part) return;
                        gap = Math.Max(gap, into[other].Z - into[at].Z);
                    }
                    Beside(at - 1);
                    Beside(at + 1);
                    Beside(at - Width);
                    Beside(at + Width);
                    if (gap > (Is(Trait.Joined) ? 7 : 0.6f))
                    {
                        image[x, y] = Ink;
                        continue;
                    }
                    float light = cell.X * lx + cell.Y * ly + cell.N * lz;
                    float level = 2.5f + 3.5f * Math.Max(-0.3f, light);
                    // Light that went in at the top comes out low on the far side.
                    if (Is(Trait.Grain) && light < 0.05f) level += 0.9f * Math.Min(1, 0.05f - light);
                    if (Is(Trait.Light))
                    {
                        float shade = 0;
                        for (int step = 2; step <= 9; step++)
                        {
                            int sx = (int)Math.Round(x + lx * step), sy = (int)Math.Round(y + ly * step);
                            if (sx < 0 || sy < 0) break;
                            ref var other = ref into[sy * Width + sx];
                            if (other.Hue == Hue.None || other.Part == cell.Part) continue;
                            float above = other.Z - (cell.Z + lz * step);
                            if (above > 0.3f && above < 16) shade = Math.Max(shade, 1 - (step - 2) / 12f);
                        }
                        level -= shade * 1.2f;
                        level -= Math.Max(0, Math.Min(1.1f, (middle - cell.Z - 3) * 0.09f));
                    }
                    level = cell.Tone + (cell.Take <= 0 ? 0 : cell.Take < 1 ? 3.6f + (level - 4) * cell.Take : level);
                    // Only an edge or a gleam goes white.
                    if (cell.Take >= 1) level = Math.Min(5.6f, level);
                    level += cell.Gleam + cell.Heat * (cell.Part == CrownPart ? 1.1f : 0.9f);
                    if (gap > 0.9f && cell.Take > 0) level -= Math.Min(4, 1.2f + 0.5f * gap);
                    var ramp = cell.Hue == Hue.Ice ? IceRamp : cell.Hue == Hue.Rose ? RoseRamp : CrownRamp;
                    var color = ramp[Math.Max(0, Math.Min(ramp.Length - 1, (int)Math.Round(level)))];
                    if (cell.Heat > 0 && cell.Part != CrownPart && cell.Gleam <= 0) color = color.Mix(GemHot, Math.Min(0.5f, cell.Heat * 0.42f));
                    image[x, y] = color;
                }
        }
    }
}

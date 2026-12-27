using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The druid's forms with joints (Docs/PlayerMotion.md 2 "변신한 몸"): one body a form, posed by where its hips, chest,
    // head, four paws, tail and wings are, and drawn from the side, the front and the back out of the same pose. The heads
    // are pictures (level, up, down, the mouth open); the rest is laid between the joints in the form's own colours, so a
    // crouch, a leap or a howl is a few numbers and what lies between two of them comes by itself.
    // Pixels: F forward, U up from the ground. The motions are in DruidFormArt.Moves.cs.
    static partial class DruidFormArt
    {
        // Where the feet are on the drawn canvas: roomier than the two-step pictures', for leaps and wings.
        public const int MoveFeetX = 38, MoveFeetY = 50;
        // The drawn part: the outline adds a pixel all round.
        const int OriginX = MoveFeetX - 1, OriginY = MoveFeetY - 1, MoveWidth = MoveFeetX * 2 - 2, MoveHeight = MoveFeetY + 8;

        // What a pose is made of, each a place in its row of numbers.
        const int Go = 0, Lift = 1, HipF = 2, HipU = 3, ChestF = 4, ChestU = 5, HeadF = 6, HeadU = 7, Nod = 8, Jaw = 9,
            NearFore = 10, FarFore = 12, NearHind = 14, FarHind = 16, TailF = 18, TailU = 19, Sway = 20, Shut = 21, Claw = 22,
            Wing = 23, Spread = 24, Puff = 25, Joints = 26;

        // The names a pose is written with. go: along the ground the way it faces; lift: all of it off the ground; head: from
        // the chest; nod: 1 up, -1 down; near and far: the paws nearer to and farther from the viewer from the side; sway:
        // the chest and head to its right; wing: the leading edge's angle; puff: the mane or the leaves on end.
        static class Words
        {
            public static readonly Dictionary<string, int> Names = new Dictionary<string, int>
            {
                ["go"] = Go, ["lift"] = Lift, ["hip"] = HipF, ["chest"] = ChestF, ["head"] = HeadF, ["nod"] = Nod, ["jaw"] = Jaw,
                ["nf"] = NearFore, ["ff"] = FarFore, ["nh"] = NearHind, ["fh"] = FarHind, ["tail"] = TailF, ["sway"] = Sway, ["shut"] = Shut,
                ["claw"] = Claw, ["wing"] = Wing, ["spread"] = Spread, ["puff"] = Puff,
            };
        }

        // A pose from another one with some of it changed: "hip -6 4, chest 3 5, nod 1".
        static float[] Pose(float[] from, string changes)
        {
            var pose = (float[])from.Clone();
            foreach (string change in changes.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var words = change.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                int at = Words.Names[words[0]];
                for (int i = 1; i < words.Length; i++) pose[at + i - 1] = float.Parse(words[i], CultureInfo.InvariantCulture);
            }
            return pose;
        }

        static float[] Between(float[] from, float[] to, float share)
        {
            var pose = new float[Joints];
            for (int i = 0; i < Joints; i++) pose[i] = from[i] + (to[i] - from[i]) * share;
            return pose;
        }

        // How a four-legged form is built.
        sealed class Build
        {
            public float HipR, ChestR, NeckR, Leg, HindOut, ForeOut;
            // How much broader it is seen from the front than from the side, and how high the head is held there.
            public float Broad, Held, ManeBroad;
            public int LegWidth;
            // The far legs' two colours, the belly's, the paw's and the claws'.
            public char Far, FarDark, Belly, Paw, Nail;
            // How far along the back the green starts (0 the hips, 1 the chest) and how deep it lies.
            public float ManeFrom, ManeDeep;
            public string[][] Side, Front, Back;
        }

        static string[] Rows(params string[] rows) => rows;

        // Heads: level, the mouth open, up, down.
        static readonly Build WolfBuild = new Build
        {
            HipR = 2.1f, ChestR = 2.7f, NeckR = 2, Leg = 7, HindOut = 3.6f, ForeOut = 3, Broad = 1.35f, Held = 1.6f, ManeBroad = 1.1f, LegWidth = 2,
            Far = 'd', FarDark = 'd', Belly = 'L', Paw = 'L', Nail = 'L', ManeFrom = 0.35f, ManeDeep = 2,
            Side = new[]
            {
                Rows("...L.L..", "..gMLML.", ".ggMMMM.", "GgMMeMMM", "ggMMMMMn", "gMMMLLL.", ".MMmL..."),
                Rows("..L.L....", ".gMLMLM..", "ggMMMMMMn", "GgMMeMMMM", "ggMMMLnL.", "gMMMnnn..", ".MMMLLL..", "..mm....."),
                Rows(".....M.L", "....MMnL", "..LMMMnL", ".LMMeMLL", "LMMMMML.", "gGMMMLL.", "GgGMMLm.", ".gGgMm.."),
                Rows(".LL.....", ".MMLML..", "gMMMMMM.", "GgMMMMMM", "gGgMMeMM", ".ggMMLMM", "...mLLLn"),
            },
            Front = new[]
            {
                Rows(".LL......LL.", ".LML....LML.", ".MMMMMMMMMM.", ".MMMMMMMMMM.", ".MeeMMMMeeM.", ".MMMLLLLMMM.", "ggMMLnnLMMgg", "GggLLLLLLggG"),
                Rows(".LL......LL.", ".LML....LML.", ".MMMMMMMMMM.", ".MeMMMMMMeM.", ".MeeMnnMeeM.", ".MMLLLLLLMM.", "ggMLnnnnLMgg", "GggMLnnLMggG", ".GggLLLLggG."),
                Rows(".....nn.....", "....MnnM....", ".L..MMMM..L.", ".LMMMLLMMML.", ".MMeMLLMeMM.", "gMMMLLLLMMMg", "ggMLLLLLLMgg", "GggLLLLLLggG"),
                Rows(".LL......LL.", ".LMMMMMMMML.", ".MMMMMMMMMM.", ".MMMMggMMMM.", ".MMMMMMMMMM.", ".MeeMMMMeeM.", "ggMMLLLLMMgg", ".ggMLnnLMgg."),
            },
            Back = new[]
            {
                Rows(".LL......LL.", ".LML....LML.", ".MMMMMMMMMM.", ".MMMMggMMMM.", ".MMMgGGgMMM.", "ggMMMggMMMgg", "GgggGggGgggG"),
                Rows(".LL......LL.", ".LML....LML.", ".MMMMMMMMMM.", ".MMMMggMMMM.", ".MMMgGGgMMM.", "ggMMMggMMMgg", "GgggGggGgggG"),
                Rows("....MMMM....", "...MMMMMM...", ".LMMMMMMMML.", ".LMMggggMML.", ".MMgGggGgMM.", "ggMggGGggMgg", "GgggGggGgggG"),
                Rows(".LL......LL.", ".LMMMMMMMML.", ".MMMMggMMMM.", ".MMMgGGgMMM.", "ggMMgggGMMgg", "GgggGggGgggG"),
            },
        };

        static readonly Build BearBuild = new Build
        {
            HipR = 4.8f, ChestR = 5, NeckR = 3.8f, Leg = 9, HindOut = 5, ForeOut = 5.6f, Broad = 1.5f, Held = 2.6f, ManeBroad = 3.4f, LegWidth = 4,
            Far = 'm', FarDark = 'd', Belly = 'L', Paw = 'd', Nail = 'c', ManeFrom = -0.4f, ManeDeep = 2.4f,
            Side = new[]
            {
                Rows("..mm..mm.", ".mMMMMMm.", "MMMMMMMM.", "MMMMMeMM.", "MMMMMMccc", "MMMMMcccn", "MMMMMLcc."),
                Rows("..mm..mm..", ".mMMMMMMn.", "MMMMMMMccc", "MMMMeMcccc", "MMMMMccnc.", "MMMMMnnn..", "MMMMMcnnc.", "mMMMMccc..", ".mMMMm...."),
                Rows("......cnc", ".....ccnc", "..mMMcccc", ".mmMMeMc.", "mmMMMMMM.", "MMMMMMMm.", "MMMMMMm.."),
                Rows(".mm..mm..", "mMMMMMMm.", "MMMMMMMM.", "MMMMMMMMM", "MMMMMMeMc", ".MMMMMccc", "..mMMMccn", "....mmcc."),
            },
            Front = new[]
            {
                Rows(".mm..........mm.", "mMLm........mLMm", "mMMMMMMMMMMMMMMm", ".mMMMMMMMMMMMMm.", "..MMeeMMMMeeMM..", "..MMMMccccMMMM..", ".gMMMccnnccMMMg.", "ggGMMccccccMMGgg"),
                Rows(".mm..........mm.", "mMLm........mLMm", "mMMMMMMMMMMMMMMm", ".mMMeMMMMMMeMMm.", "..MMeecnnceeMM..", "..MMMccccccMMM..", ".gMMMcnnnncMMMg.", "ggGMMcnnnncMMGgg", "gGggMMcnncMMggGg", ".ggGgMccccMgGgg."),
                Rows(".....ccnncc.....", "mm...ccnncc...mm", "mLMMMMccccMMMMLm", ".MMMeMMccMMeMMM.", ".MMMMMMMMMMMMMM.", "..MMMMMLLMMMMM..", ".gMMMMLLLLMMMMg.", "ggGMMMLLLLMMMGgg"),
                Rows(".mm..........mm.", "mMMMMMMMMMMMMMMm", "mMMMMMMMMMMMMMMm", ".MMMMMMMMMMMMMM.", ".MMMMMMMMMMMMMM.", "..MMeeMMMMeeMM..", "..MMMMccccMMMM..", ".gMMMccnnccMMMg."),
            },
            Back = new[]
            {
                Rows(".mm..........mm.", "mMLm........mLMm", "mMMMMMMMMMMMMMMm", ".mMMMMMMMMMMMMm.", "..MMMMMMMMMMMM..", "..MMMMMMMMMMMM..", ".gMMMMggggMMMMg."),
                Rows(".mm..........mm.", "mMLm........mLMm", "mMMMMMMMMMMMMMMm", ".mMMMMMMMMMMMMm.", "..MMMMMMMMMMMM..", "..MMMMMMMMMMMM..", ".gMMMMggggMMMMg."),
                Rows("....mMMMMMMm....", ".mmMMMMMMMMMMmm.", "mMLMMMMMMMMMMLMm", ".mMMMMMMMMMMMMm.", "..MMMMggggMMMM..", ".gMMMggGGggMMMg."),
                Rows(".mm..........mm.", "mMMMMMMMMMMMMMMm", ".mMMMMMMMMMMMMm.", ".MMMMMggggMMMMM.", ".gMMMggGGggMMMg."),
            },
        };

        static readonly Build DragonBuild = new Build
        {
            HipR = 3.5f, ChestR = 3.2f, NeckR = 1.9f, Leg = 7, HindOut = 4.4f, ForeOut = 3.4f, Broad = 1.6f, Held = 1.2f, ManeBroad = 1.1f, LegWidth = 2,
            Far = 'm', FarDark = 'd', Belly = 'c', Paw = 'y', Nail = 'y', ManeFrom = 0.2f, ManeDeep = 1.2f,
            Side = new[]
            {
                Rows("..y.y...", "..yMyM..", ".MMMMMM.", "MMMMeMMM", "MMMMMMMn", "MMMcLLL."),
                Rows(".y.y.....", ".yMyMM...", "MMMMMMMn.", "MMMeMMMMM", "MMMMnLnL.", "MMMnyyw..", "MMMnnyyw.", "mMMccLLL."),
                Rows("y....Mn..", ".y..MMyL.", "y.yMMMyL.", ".yMMeMwL.", "..MMMMLL.", ".MMMMcc..", ".MMMcc..."),
                Rows("y.y......", ".yMyM....", ".MMMMMM..", "MMMMMMMM.", ".MMMMeMMM", "..mMMMMMn", "....ccLL."),
            },
            Front = new[]
            {
                Rows(".y........y.", ".yy......yy.", ".yMMMMMMMMy.", ".MMMMMMMMMM.", ".MeeMMMMeeM.", ".MMMMMMMMMM.", "..MMLnnLMM..", "...MMLLMM..."),
                Rows(".y........y.", ".yy......yy.", ".yMMMMMMMMy.", ".MeMMMMMMeM.", ".MeeMnnMeeM.", ".MMLLLLLLMM.", "..MnyyyynM..", "..MnywwynM..", "..MMnyynMM..", "...MLLLLM..."),
                Rows(".y........y.", ".yy..nn..yy.", "..yMMyyMMy..", "..MMMwwMMM..", ".MeMMLLMMeM.", ".MMMMccMMMM.", "..MMccccMM..", "...MccccM..."),
                Rows(".y........y.", ".yy......yy.", ".yMMMggMMMy.", ".MMMMGgMMMM.", ".MMMMMMMMMM.", ".MeeMMMMeeM.", "..MMMMMMMM..", "...MLnnLM..."),
            },
            Back = new[]
            {
                Rows(".y........y.", ".yy......yy.", ".yMMMggMMMy.", ".MMMMgGMMMM.", ".MMMMggMMMM.", ".MMMMGgMMMM.", "..MMMggMMM.."),
                Rows(".y........y.", ".yy......yy.", ".yMMMggMMMy.", ".MMMMgGMMMM.", ".MMMMggMMMM.", ".MMMMGgMMMM.", "..MMMggMMM.."),
                Rows("....MMMM....", ".y.MMMMMM.y.", ".yyMMggMMyy.", "..yMMgGMMy..", ".MMMMggMMMM.", "..MMMGgMMM..", "...MMggMM..."),
                Rows(".y........y.", ".yyMMggMMyy.", ".MMMMGgMMMM.", ".MMMMggMMMM.", "..MMMgGMMM..", "...MMggMM..."),
            },
        };

        // The picture being made, a letter a pixel.
        sealed class Sheet
        {
            readonly char[,] _cells = new char[MoveWidth, MoveHeight];

            public char this[int x, int y]
            {
                get => x < 0 || y < 0 || x >= MoveWidth || y >= MoveHeight ? '\0' : _cells[x, y];
                set
                {
                    if (x >= 0 && y >= 0 && x < MoveWidth && y < MoveHeight) _cells[x, y] = value;
                }
            }

            public PixelImage Picture(Dictionary<char, Rgba> colors)
            {
                var image = new PixelImage(MoveWidth, MoveHeight);
                for (int y = 0; y < MoveHeight; y++)
                    for (int x = 0; x < MoveWidth; x++)
                        if (_cells[x, y] != '\0') image[x, y] = colors[_cells[x, y]];
                return image;
            }
        }

        // From the pose's pixels to the canvas's: x to the right of the feet, up from the ground.
        static int Px(float x) => (int)MathF.Floor(OriginX + x);
        static int Py(float up) => (int)MathF.Floor(OriginY - up);

        static void Stamp(Sheet sheet, string[] rows, float x, float up)
        {
            int left = (int)MathF.Round(OriginX + x - rows.Max(r => r.Length) / 2f), top = (int)MathF.Round(OriginY - up - rows.Length / 2f);
            for (int r = 0; r < rows.Length; r++)
                for (int i = 0; i < rows[r].Length; i++)
                    if (rows[r][i] != '.') sheet[left + i, top + r] = rows[r][i];
        }

        // A limb from its joint to its paw, bent at the knee when they are closer than it is long. bend: which way the knee
        // goes, 1 forward. Its left edge is a shade darker; the paw at the end with its claws out if asked.
        static void Limb(Sheet sheet, Build build, float x, float up, float px, float pup, float bend, bool far, bool claws, float reach)
        {
            float dx = px - x, dy = pup - up, far2 = dx * dx + dy * dy, length = MathF.Sqrt(far2);
            float slack = MathF.Sqrt(MathF.Max(0, build.Leg * build.Leg - far2)) / 2 * 0.6f;
            if (length < 0.01f) length = 0.01f;
            float kx = (x + px) / 2 - dy / length * slack * bend, ky = (up + pup) / 2 + dx / length * slack * bend * 0.4f;
            int w = build.LegWidth;
            char main = far ? build.Far : 'M', dark = far ? build.FarDark : 'm';
            for (int pass = 0; pass < 2; pass++)
                for (int half = 0; half < 2; half++)
                {
                    float ax = half == 0 ? x : kx, ay = half == 0 ? up : ky, bx = half == 0 ? kx : px, by = half == 0 ? ky : pup;
                    int steps = (int)(MathF.Max(MathF.Abs(bx - ax), MathF.Abs(by - ay)) * 2) + 1;
                    for (int i = 0; i <= steps; i++)
                    {
                        int cx = Px(ax + (bx - ax) * i / steps - w / 2f + 0.5f), cy = Py(ay + (by - ay) * i / steps + 1);
                        for (int ox = pass; ox < w; ox++)
                            for (int oy = 0; oy < Math.Min(2, w); oy++)
                                if (cy - oy <= OriginY + 8) sheet[cx + ox, cy - oy] = pass == 0 ? dark : main;
                    }
                }
            int fx = Px(px - w / 2f + 0.5f), fy = Py(pup + 1);
            for (int ox = 0; ox < w; ox++) if (!far || w > 2) sheet[fx + ox, fy] = far ? build.FarDark : build.Paw;
            if (!claws) return;
            // Three claws ahead of the paw, the way it reaches.
            for (int i = 0; i < 3; i++)
            {
                int cx = reach == 0 ? fx - 1 + i * (w / 2 + 1) : fx + (reach > 0 ? w : -1), cy = reach == 0 ? fy + 1 : fy - 1 + i;
                sheet[cx, cy] = build.Nail;
                if (i == 1) sheet[reach == 0 ? cx : cx + (reach > 0 ? 1 : -1), reach == 0 ? cy + 1 : cy] = build.Nail;
            }
        }

        // The trunk between hips and chest as one round shape: green on the back, light under the belly, dark at the lower
        // edge, whichever way it is tipped.
        static void Trunk(Sheet sheet, Build build, float ax, float ay, float bx, float by, bool side, bool front, float puff)
        {
            float broad = side ? 1 : build.Broad, dx = (bx - ax) / broad, dy = by - ay, length = MathF.Max(0.01f, MathF.Sqrt(dx * dx + dy * dy));
            float reach = MathF.Max(build.HipR, build.ChestR) * broad + 1;
            for (int y = Py(MathF.Max(ay, by) + reach); y <= Py(MathF.Min(ay, by) - reach); y++)
                for (int x = Px(MathF.Min(ax, bx) - reach); x <= Px(MathF.Max(ax, bx) + reach); x++)
                {
                    float cx = (x + 0.5f - OriginX - ax) / broad, cy = OriginY - y - 0.5f - ay;
                    float along = (cx * dx + cy * dy) / (length * length), t = Math.Clamp(along, 0, 1);
                    float r = build.HipR + (build.ChestR - build.HipR) * t - (side ? 0.5f * MathF.Sin(t * MathF.PI) : 0);
                    float ox = cx - dx * t, oy = cy - dy * t, off = MathF.Sqrt(ox * ox + oy * oy);
                    if (off > r) continue;
                    char cell = 'M';
                    if (side)
                    {
                        // Out to the back's side of the line from hips to chest.
                        float back = (cy * dx - cx * dy) / length;
                        if (back > r - build.ManeDeep - puff && along > build.ManeFrom) cell = ((x * 7 + y * 5) % 4 == 0) ? 'G' : 'g';
                        else if (back < -r + 1) cell = 'm';
                        else if (back < -r + 2.4f && along > 0.12f && along < 0.95f) cell = build.Belly;
                        else if (cx < -build.HipR + 1) cell = 'm';
                    }
                    else
                    {
                        float across = MathF.Abs(ox);
                        if (front ? across < r * 0.52f && cy < dy + 1 : false) cell = build.Belly;
                        else if (!front && across < build.ManeBroad * MathF.Sin(Math.Clamp(0.25f + along * 0.6f, 0, 1) * MathF.PI) + puff * 0.7f) cell = ((x + y) % 3 == 0) ? 'G' : 'g';
                        else if (oy < -r + 1.2f || across > r - 0.9f || front && along < 0.35f) cell = 'm';
                    }
                    sheet[x, y] = cell;
                }
        }

        static void Tube(Sheet sheet, float ax, float ay, float bx, float by, float ra, float rb, char main, char edge, char under)
        {
            float reach = MathF.Max(ra, rb), dx = bx - ax, dy = by - ay, square = MathF.Max(0.01f, dx * dx + dy * dy), length = MathF.Sqrt(square);
            for (int y = Py(MathF.Max(ay, by) + reach); y <= Py(MathF.Min(ay, by) - reach); y++)
                for (int x = Px(MathF.Min(ax, bx) - reach); x <= Px(MathF.Max(ax, bx) + reach); x++)
                {
                    float cx = x + 0.5f - OriginX - ax, cy = OriginY - y - 0.5f - ay, t = Math.Clamp((cx * dx + cy * dy) / square, 0, 1), r = ra + (rb - ra) * t;
                    float ox = cx - dx * t, oy = cy - dy * t;
                    if (ox * ox + oy * oy > r * r) continue;
                    float back = (cy * dx - cx * dy) / length;
                    sheet[x, y] = back > r - 1.1f ? edge : back < -r + 1.3f ? under : main;
                }
        }

        // A tail from the hips: thick at the root for a wolf, long and thinning for a dragon, its last bit in another colour.
        static void Tail(Sheet sheet, int form, float x, float up, float tx, float tup)
        {
            bool dragon = form == DruidForms.Dragon;
            float mx = (x + tx) / 2 + (dragon ? 0 : -0.6f), mup = (dragon ? MathF.Min(up, tup) - 1.5f : MathF.Min(up, tup) + 0.2f);
            const int steps = 26;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, a = (1 - t) * (1 - t), b = 2 * t * (1 - t), c = t * t;
                float cx = a * x + b * mx + c * tx, cy = a * up + b * mup + c * tup, w = dragon ? 3.6f - 2.8f * t : 1.7f + 0.7f * MathF.Sin(t * MathF.PI);
                char main = dragon ? (t > 0.9f ? 'd' : 'M') : t > 0.72f ? 'g' : 'M', low = dragon ? 'm' : t > 0.72f ? 'G' : 'm';
                for (int o = 0; o < (int)MathF.Ceiling(w); o++) sheet[Px(cx), Py(cy + w / 2 - o)] = o == (int)MathF.Ceiling(w) - 1 && w > 1 ? low : main;
            }
        }

        // A wing: a fan of three fingers from the shoulder, the skin scalloped between them. way: 1 to the right, -1 to the
        // left; edge: the leading edge's angle up from there; spread 0 folded to 1 open.
        static void Fan(Sheet sheet, float x, float up, float way, float edge, float spread, float size, bool far)
        {
            float width = 22 + 82 * spread, length = size * (0.62f + 0.38f * spread), gap = width / 3;
            int reach = (int)length + 2;
            for (int oy = -reach; oy <= reach; oy++)
                for (int ox = -reach; ox <= reach; ox++)
                {
                    float r = MathF.Sqrt(ox * ox + oy * oy);
                    if (r > length + 0.5f) continue;
                    float angle = MathF.Atan2(-oy, ox * way) * 180 / MathF.PI, into = edge - angle;
                    while (into < -90) into += 360;
                    while (into > 270) into -= 360;
                    float soft = 40 / MathF.Max(3, r);
                    if (into < -soft || into > width + soft * 0.5f) continue;
                    float cell = Math.Clamp(into, 0, width) / gap, near = MathF.Abs(cell - MathF.Round(cell)) * gap * MathF.PI / 180 * r;
                    float hang = MathF.Sin((cell - MathF.Floor(cell)) * MathF.PI), limit = length * (1 - 0.06f * MathF.Round(cell)) - hang * length * 0.15f;
                    if (r > limit) continue;
                    char c = into < soft * 1.1f ? 'm' : near < 0.45f ? 'x' : r > limit - 0.7f ? 'x' : far ? 'x' : 'w';
                    if (far && c != 'm' && near >= 0.45f) c = 'x';
                    else if (far) c = 'm';
                    sheet[Px(x) + ox, Py(up) + oy] = c;
                }
        }

        static string[] HeadOf(string[][] heads, float[] p)
        {
            var head = p[Nod] > 0.5f ? heads[2] : p[Jaw] > 0.5f ? heads[1] : p[Nod] < -0.5f ? heads[3] : heads[0];
            return p[Shut] > 0.5f ? head.Select(r => r.Replace('e', 'm')).ToArray() : head;
        }

        static PixelImage Beast(int form, Look look, float[] p)
        {
            var build = form == DruidForms.Wolf ? WolfBuild : form == DruidForms.Bear ? BearBuild : DragonBuild;
            var sheet = new Sheet();
            if (look == Look.Down || look == Look.Up) BeastAlong(sheet, build, form, look == Look.Down, p);
            else BeastAcross(sheet, build, form, p);
            return sheet.Picture(form == DruidForms.Wolf ? WolfColors : form == DruidForms.Bear ? BearColors : DragonColors).Outlined(Line);
        }

        // From the side, facing right.
        static void BeastAcross(Sheet sheet, Build build, int form, float[] p)
        {
            bool dragon = form == DruidForms.Dragon, claws = p[Claw] > 0.5f;
            float go = p[Go], lift = p[Lift], hx = p[HipF] + go, hu = p[HipU] + lift, cx = p[ChestF] + go, cu = p[ChestU] + lift, low = build.ChestR * 0.35f;
            float headX = cx + p[HeadF], headU = cu + p[HeadU];
            if (dragon) Fan(sheet, cx - 0.5f, cu + 2, -1, 180 - p[Wing] + 20, p[Spread], 14, true);
            Limb(sheet, build, hx + 2, hu - low, p[FarHind] + go, p[FarHind + 1] + lift, -1, true, false, 0);
            Limb(sheet, build, cx + 1.4f, cu - low, p[FarFore] + go, p[FarFore + 1] + lift, 1, true, claws && p[FarFore + 1] > 1.5f, 1);
            if (form != DruidForms.Bear) Tail(sheet, form, hx - build.HipR + 0.8f, hu + (dragon ? 0 : 0.8f), p[TailF] + go, p[TailU] + lift);
            Trunk(sheet, build, hx, hu, cx, cu, true, false, p[Puff]);
            if (form == DruidForms.Bear) Stamp(sheet, Rows("mm", "mm"), hx - build.HipR, hu + 1.5f);
            Limb(sheet, build, hx - 0.6f, hu - low, p[NearHind] + go, p[NearHind + 1] + lift, -1, false, false, 0);
            Tube(sheet, cx + 0.6f, cu + 1, headX - (dragon ? 1.5f : 1), headU - (dragon ? 1.5f : 0), build.NeckR + (dragon ? 0.6f : 0.4f), build.NeckR, 'M', 'g', dragon ? 'c' : 'M');
            Limb(sheet, build, cx - 0.6f, cu - low, p[NearFore] + go, p[NearFore + 1] + lift, 1, false, claws && p[NearFore + 1] > 1.5f, 1);
            if (dragon) Fan(sheet, cx - 2, cu + 1.6f, -1, 180 - p[Wing], p[Spread], 15, false);
            Stamp(sheet, HeadOf(build.Side, p), headX, headU);
        }

        // From the front (towards the viewer) or the back: what is nearer to the viewer lies lower.
        static void BeastAlong(Sheet sheet, Build build, int form, bool front, float[] p)
        {
            bool dragon = form == DruidForms.Dragon, claws = p[Claw] > 0.5f;
            float toward = front ? -1 : 1, right = front ? -1 : 1;
            // Along the ground it goes nearly as far as from the side; the body's own length is foreshortened.
            float base0 = p[Go] * 0.75f * toward + p[Lift] + (form == DruidForms.Wolf ? 0.6f : 1.2f);
            float At(float forward, float up) => up + base0 + forward * 0.34f * toward;
            float sway = p[Sway] * right, hu = At(p[HipF], p[HipU]), cu = At(p[ChestF], p[ChestU]), low = build.ChestR * 0.4f;
            float headX = sway * 1.4f, headU = At(p[ChestF] + p[HeadF], p[ChestU] + p[HeadU]) + (front ? build.Held - 0.4f : -1.2f);
            // Hung low it is still before the chest, not under it.
            if (front) headU = MathF.Max(headU, cu + build.ChestR * 0.35f);
            // The paws of a pair stand side by side: only what they are out of their stand counts.
            var stand = form == DruidForms.Wolf ? WolfStand : form == DruidForms.Bear ? BearStand : DragonStand;
            float Along(int paw)
            {
                int pair = paw < NearHind ? NearFore : NearHind;
                return At(p[paw] - stand[paw] + (stand[pair] + stand[pair + 2]) / 2, p[paw + 1]);
            }
            void Hinds()
            {
                Limb(sheet, build, right * build.HindOut * 0.8f, hu - low, right * build.HindOut, Along(NearHind), right, front, false, 0);
                Limb(sheet, build, -right * build.HindOut * 0.8f, hu - low, -right * build.HindOut, Along(FarHind), -right, front, false, 0);
            }
            void Fores()
            {
                // A paw reached out comes in towards the middle; one held high stands out to the side.
                float Out(int paw) => build.ForeOut * (p[paw + 1] > 5 ? 1.25f : 1) - Math.Clamp((p[paw] - 7) * 0.35f, 0, build.ForeOut * 0.8f);
                Limb(sheet, build, sway + right * build.ForeOut * 0.8f, cu - low, sway * 0.5f + right * Out(NearFore), Along(NearFore), right, !front, claws && p[NearFore + 1] > 1.5f, 0);
                Limb(sheet, build, sway - right * build.ForeOut * 0.8f, cu - low, sway * 0.5f - right * Out(FarFore), Along(FarFore), -right, !front, claws && p[FarFore + 1] > 1.5f, 0);
            }
            void Head() => Stamp(sheet, HeadOf(front ? build.Front : build.Back, p), headX, headU);
            void Wings()
            {
                for (int way = -1; way <= 1; way += 2) Fan(sheet, sway + way * 3.2f, cu + 2, way, 180 - p[Wing] - 34, p[Spread], 13, false);
            }
            float tailX = -sway * 0.8f + (p[TailU] - p[HipU]) * 0.3f, tailU = At(p[TailF], p[TailU]);
            if (front)
            {
                if (dragon) Wings();
                if (dragon) Tail(sheet, form, 2, hu, 9 + tailX, hu - 1);
                Hinds();
                Trunk(sheet, build, 0, hu, sway, cu, false, true, p[Puff]);
                if (dragon) Tube(sheet, sway, cu, headX, headU - 2, build.NeckR + 1, build.NeckR, 'c', 'c', 'c');
                Fores();
                Head();
                return;
            }
            Head();
            if (dragon) Tube(sheet, headX, headU - 2, sway, cu, build.NeckR, build.NeckR + 1, 'g', 'M', 'M');
            Fores();
            Trunk(sheet, build, sway, cu, 0, hu, false, false, p[Puff]);
            if (dragon) Wings();
            Hinds();
            if (form == DruidForms.Bear) Stamp(sheet, Rows(".mm.", "mMMm", ".mm."), 0, hu + 0.5f);
            else Tail(sheet, form, 0, hu + 0.5f, tailX + (dragon ? 5 : 0), dragon ? hu - 6 : MathF.Max(1.5f, tailU - 1));
        }

        // The treant: the crown, the trunk with its face, two arms of wood and roots for feet. head: the crown from its
        // place; near and far fore: the hands; sway: the trunk leaning; lift below nought: sunk into the ground; near and far
        // hind (up): a root lifted; jaw: the mouth wide.
        static PixelImage Wood(Look look, float[] p)
        {
            var sheet = new Sheet();
            bool front = look == Look.Down, back = look == Look.Up, side = !front && !back;
            var rows = front ? TreantFront : back ? TreantBack : TreantSide;
            float go = side ? p[Go] : 0, along = side ? 0 : p[Go] * 0.75f * (front ? -1 : 1), lean = side ? p[Sway] + p[ChestF] : back ? p[Sway] : -p[Sway];
            float tall = rows.Length + p[ChestU], up = p[Lift] + along;
            void Arm(int hand, bool near)
            {
                float turn = side ? 1 : (hand == NearFore) == front ? -1 : 1;
                float sx = go + lean * 0.7f + (side ? near ? 0.5f : 2 : turn * 4), su = tall - 6 + up, x = go + (side ? p[hand] : turn * p[hand]), y = p[hand + 1] + up;
                float mx = (sx + x) / 2 + (side ? -1 : turn) * 1.2f, my = (su + y) / 2 - 1.6f;
                for (int i = 0; i <= 30; i++)
                {
                    float t = i / 30f, a = (1 - t) * (1 - t), b = 2 * t * (1 - t), c = t * t;
                    int cx = Px(a * sx + b * mx + c * x), cy = Py(a * su + b * my + c * y);
                    sheet[cx, cy] = near ? 'M' : 'm';
                    sheet[cx, cy + 1] = near ? 'm' : 'd';
                    if (t < 0.5f) sheet[cx + 1, cy + 1] = near ? 'm' : 'd';
                }
                // The hand: three twigs the way the arm goes, a few leaves at the wrist.
                float dx = x - mx, dy = y - my, l = MathF.Max(0.1f, MathF.Sqrt(dx * dx + dy * dy));
                for (int f = -1; f <= 1; f++)
                {
                    float angle = MathF.Atan2(dy, dx) + f * 0.75f;
                    for (int s = 1; s <= 3; s++) sheet[Px(x + MathF.Cos(angle) * s), Py(y + MathF.Sin(angle) * s)] = s == 3 ? 'L' : near ? 'M' : 'm';
                }
                int lx = Px(x - dx / l * 1.5f), ly = Py(y - dy / l * 1.5f);
                foreach (var (ox, oy, leaf) in new[] { (0, -1, 'g'), (-1, 0, 'G'), (1, -1, 'h'), (-1, -1, 'g'), (1, 0, 'G') }) sheet[lx + ox, ly + oy] = leaf;
            }
            if (side) Arm(FarFore, false);
            if (back) { Arm(NearFore, true); Arm(FarFore, true); }
            // The trunk, row by row, leaning more the higher it is; its own drawn arms are left out for the jointed ones.
            for (int r = 0; r < rows.Length; r++)
            {
                string row = rows[r];
                bool foot = r >= rows.Length - 3;
                float height = rows.Length - 1 - r;
                int extra = r == 8 ? Math.Max(0, (int)MathF.Round(p[ChestU])) : 0, less = Math.Max(0, (int)MathF.Round(-p[ChestU]));
                if (r >= 7 && r < 7 + less) continue;
                float level = height + (r <= 8 ? MathF.Round(p[ChestU]) : 0);
                for (int e = 0; e <= extra; e++)
                    for (int i = 0; i < row.Length; i++)
                    {
                        if (row[i] == '.' || !foot && r < 9 && (i < 6 || i > 15)) continue;
                        char c = row[i];
                        if (c == 'e' && p[Shut] > 0.5f) c = 'd';
                        float x = i - 11 + go + lean * height / 12, lifted = 0;
                        if (foot && i < 11 && p[NearHind + 1] > 0.3f) { lifted = p[NearHind + 1]; x += p[NearHind]; }
                        if (foot && i >= 11 && p[FarHind + 1] > 0.3f) { lifted = p[FarHind + 1]; x += p[FarHind]; }
                        sheet[Px(x + 0.5f), Py(level - e + 0.5f + up + lifted)] = c;
                    }
            }
            if (p[Jaw] > 0.5f && !back)
            {
                // The mouth wide open under the eyes.
                float mx = go + lean * 0.8f + (side ? 1.5f : 0), mu = tall - 6 + up;
                Stamp(sheet, Rows(".ddd.", "ddddd", "ddddd", ".ddd."), mx - 0.3f, mu);
            }
            var crown = TreantCrown;
            float crownX = go + lean + p[HeadF] * (side || back ? 1 : -1), crownU = tall + 5 + p[HeadU] + up;
            Stamp(sheet, crown, crownX, crownU);
            if (p[Puff] > 0.5f)
                for (int i = 0; i < 9; i++)
                {
                    float at = i * 0.7f + 0.2f;
                    sheet[Px(crownX + MathF.Cos(at) * (11 + p[Puff])), Py(crownU + MathF.Sin(at) * (5 + p[Puff]))] = i % 2 == 0 ? 'h' : 'g';
                }
            if (side) Arm(NearFore, true);
            if (front) { Arm(NearFore, true); Arm(FarFore, true); }
            // What is still under the ground is not seen.
            if (p[Lift] < 0)
                for (int y = Py(along); y < MoveHeight; y++)
                    for (int x = 0; x < MoveWidth; x++) sheet[x, y] = '\0';
            return sheet.Picture(TreantColors).Outlined(Line);
        }
    }
}

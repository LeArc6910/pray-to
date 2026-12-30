using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The void lord's cape and robe (Docs/BossLook.md). He keeps his shape, his stance and his colours: night above,
    // burning to violet down the hem. Each dot of his pictures is read once for what it is of, how far down that burning
    // it is and how it lies to the light; Render puts the dots where the pose takes them, as it always did, and when he
    // stands whole they are lit together.
    static partial class VoidLordArt
    {
        // What his look is made of, each for itself. With none of it, he is drawn as he was, dot for dot.
        [Flags]
        public enum Trait
        {
            None = 0,
            // A sleeve hangs from the raised arm to his shoulder, cape goes on behind the empty arm, no pinholes in the hem.
            Joined = 1,
            // Lit as one body: his collar, head and arms throw shadows, black lines only round the whole.
            Light = 2,
            // The hem torn in tongues of all lengths, coming off by strips, and not in dots.
            Rough = 4,
            // Folds in the cape, broad and narrow, and quiet places between them; knuckles on the great hand.
            Grain = 8,
            All = Joined | Light | Rough | Grain,
        }

        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        enum Stuff : byte
        {
            Nothing,
            Line,
            Cloth,
            // The collar's horns.
            Trim,
            // The crown, the ice on his chest, his face: drawn as they are, only shadowed.
            Kept,
        }

        struct Dot
        {
            public Stuff Stuff;
            // How far from night to burning violet, 0 to 5; how light it is there, -1 to 1; which way it faces.
            public float Burn, Tone, X, Y;
            public Rgba Own;
        }

        sealed class Woven
        {
            public ViewData Data;
            public Dot[,] Dots;
            // The cape behind the empty arm.
            public Dot[,] Under;
            // The lowest row of the hem in each column.
            public int[] Ends;
        }

        // Which dot of the picture lies at a dot of the canvas, and how near what it is of stands.
        struct Mark
        {
            public byte X, Y, Near;
            public bool Under;
        }

        const byte NearBody = 1, NearSleeve = 2, NearArm = 3, NearHead = 4;

        static readonly Dictionary<(BossView, Trait), Woven> Weaves = new Dictionary<(BossView, Trait), Woven>();

        static readonly Rgba Black = new Rgba(0, 0, 1);

        // From the night of his shoulders to the fire of his hem.
        static readonly Rgba[] Burning =
        {
            new Rgba(16, 16, 43), new Rgba(30, 11, 67), new Rgba(47, 10, 93), new Rgba(63, 11, 122), new Rgba(85, 15, 170), new Rgba(116, 21, 239),
        };

        static readonly Rgba[] BurningDeep =
        {
            new Rgba(5, 5, 17), new Rgba(12, 5, 32), new Rgba(23, 6, 52), new Rgba(36, 8, 78), new Rgba(52, 10, 110), new Rgba(72, 13, 156),
        };

        static readonly Rgba[] BurningLit =
        {
            new Rgba(51, 66, 92), new Rgba(58, 54, 112), new Rgba(76, 44, 140), new Rgba(98, 46, 178), new Rgba(124, 62, 220), new Rgba(160, 92, 255),
        };

        static readonly Rgba[] TrimRamp =
        {
            new Rgba(8, 6, 20), new Rgba(24, 18, 56), new Rgba(43, 34, 93), new Rgba(72, 48, 130), new Rgba(103, 59, 173), new Rgba(136, 81, 214),
        };

        static float Bright(Rgba c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

        static bool Is(Rgba c, int r, int g, int b) => c.R == r && c.G == g && c.B == b;

        static Rgba Step(Rgba[] ramp, float at)
        {
            float t = (float)Math.Round(Math.Max(0, Math.Min(ramp.Length - 1, at)) * 2) / 2;
            int k = Math.Min(ramp.Length - 2, (int)t);
            return t <= k ? ramp[k] : ramp[k].Mix(ramp[k + 1], t - k);
        }

        static Rgba Woof(float burn, float tone)
        {
            // Few steps, as the picture has.
            float s = (float)Math.Round(Math.Max(-1, Math.Min(1, tone)) * 4) / 4;
            var c = Step(Burning, burn);
            return s < 0 ? c.Mix(Step(BurningDeep, burn), -s) : s > 0 ? c.Mix(Step(BurningLit, burn), s) : c;
        }

        // How far the cloth stands out at a dot, -1 to 1: folds that fall from the shoulders and open toward the hem.
        static float Fold(float x, float y, ViewData data, int salt)
        {
            float down = Math.Max(0, Math.Min(1, (y - data.Top - 10) / Math.Max(1f, data.Bottom - data.Top - 10)));
            float at = (x - data.MiddleX) / (0.62f + 0.5f * down) * 0.31f + 0.4f * (float)Math.Sin(y * 0.09f + salt) + 40;
            int k = (int)Math.Floor(at);
            float u = at - k, a = PixelNoise.Value(k, salt, 131), b = PixelNoise.Value(k + 1, salt, 131);
            float broad = a + (b - a) * u * u * (3 - 2 * u);
            float thin = PixelNoise.Value((int)Math.Floor(x + 0.9f * Math.Sin(y * 0.17f + salt)), salt + (int)(y / 11), 132);
            // The narrow ones only down where the cloth is thin.
            float fine = 0.12f + 0.3f * down;
            return 2 * ((1 - fine) * broad + fine * thin) - 1;
        }

        static float BurnOf(Rgba c)
        {
            float best = float.MaxValue, at = 0;
            for (int k = 0; k < Burning.Length; k++)
            {
                var b = Burning[k];
                float d = (c.R - b.R) * (c.R - b.R) + (c.G - b.G) * (c.G - b.G) * 2 + (c.B - b.B) * (c.B - b.B) * 0.5f;
                if (d < best) (best, at) = (d, k);
            }
            return at;
        }

        static Woven WovenOf(BossView view)
        {
            var key = (view, Traits);
            if (Weaves.TryGetValue(key, out var known)) return known;
            var plain = ViewOf(view);
            var data = new ViewData
            {
                Image = new PixelImage(64, 64), Parts = (Part[,])plain.Parts.Clone(), AheadX = plain.AheadX, AheadY = plain.AheadY, Top = plain.Top, Bottom = plain.Bottom, HemTop = plain.HemTop,
                MiddleX = plain.MiddleX, HalfWidth = plain.HalfWidth, ShoulderX = plain.ShoulderX, ShoulderY = plain.ShoulderY, OffShoulderX = plain.OffShoulderX, OffShoulderY = plain.OffShoulderY,
                HandX = plain.HandX, HandY = plain.HandY, ArmLength = plain.ArmLength, OffLength = plain.OffLength, CrownX = plain.CrownX, CrownY = plain.CrownY, HeadX = plain.HeadX, HeadY = plain.HeadY,
                OrbBehind = plain.OrbBehind, HasOff = plain.HasOff, ArmSide = plain.ArmSide, OffSide = plain.OffSide,
            };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++) data.Image[x, y] = plain.Image[x, y];
            if (Is(Trait.Rough)) Tear(data);
            var woven = new Woven { Data = data, Dots = new Dot[64, 64], Under = new Dot[64, 64], Ends = new int[64] };
            var (image, parts, dots) = (data.Image, data.Parts, woven.Dots);
            for (int x = 0; x < 64; x++)
            {
                woven.Ends[x] = -1;
                for (int y = 0; y < 64; y++)
                    if (parts[x, y] == Part.Hem) woven.Ends[x] = y;
            }
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var c = image[x, y];
                    var part = parts[x, y];
                    if (part == Part.None || c.A == 0) continue;
                    var d = new Dot { Own = c };
                    bool ice = c.G > c.R + 25 && Bright(c) > 60;
                    if (part == Part.Crown || part == Part.Head || part == Part.Eye || ice) d.Stuff = Stuff.Kept;
                    else if (Bright(c) < 4) d.Stuff = Stuff.Line;
                    else if (Is(c, 43, 34, 93) || Is(c, 72, 48, 130) || Is(c, 103, 59, 173) || Is(c, 136, 81, 214))
                    {
                        d.Stuff = y < data.HemTop - 8 ? Stuff.Trim : Stuff.Cloth;
                        d.Tone = Is(c, 43, 34, 93) ? 2 : Is(c, 72, 48, 130) ? 3 : Is(c, 103, 59, 173) ? 4 : 5;
                        if (d.Stuff == Stuff.Cloth) (d.Burn, d.Tone) = (d.Tone, 0.4f);
                    }
                    else
                    {
                        // The slate dots are night cloth where it catches light.
                        bool slate = Is(c, 31, 36, 61) || Is(c, 51, 69, 87) || Is(c, 72, 98, 117);
                        d.Stuff = Stuff.Cloth;
                        d.Burn = slate ? 0 : BurnOf(c);
                        d.Tone = Is(c, 31, 36, 61) ? 0.3f : slate ? 0.65f : 0;
                    }
                    dots[x, y] = d;
                }
            // Black with cloth all round it is no line but the deep of a fold.
            for (int y = 1; y < 63; y++)
                for (int x = 1; x < 63; x++)
                {
                    if (dots[x, y].Stuff != Stuff.Line || parts[x, y] == Part.Arm) continue;
                    bool open = false;
                    float burn = 0;
                    int cloth = 0;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            if (dots[x + i, y + j].Stuff == Stuff.Nothing) open = true;
                            if (dots[x + i, y + j].Stuff != Stuff.Cloth || dots[x + i, y + j].Own.A == 0) continue;
                            burn += dots[x + i, y + j].Burn;
                            cloth++;
                        }
                    if (!open) dots[x, y] = new Dot { Stuff = Stuff.Cloth, Burn = cloth > 0 ? burn / cloth * 0.6f : 0, Tone = -1.3f };
                }
            Drape(woven);
            Behind(woven);
            Weaves[key] = woven;
            return woven;
        }

        // The fire of the hem evened out of its straight streaks and laid along the folds again; how the cloth lies.
        static void Drape(Woven woven)
        {
            var (dots, parts, data) = (woven.Dots, woven.Data.Parts, woven.Data);
            var burn = new float[64, 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (dots[x, y].Stuff != Stuff.Cloth) continue;
                    float sum = 0, all = 0;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -2; i <= 2; i++)
                        {
                            int px = x + i, py = y + j;
                            if (px < 0 || py < 0 || px > 63 || py > 63 || dots[px, py].Stuff != Stuff.Cloth) continue;
                            float w = 1f / (1 + Math.Abs(i) + Math.Abs(j));
                            sum += dots[px, py].Burn * w;
                            all += w;
                        }
                    burn[x, y] = sum / all;
                }
            var left = new int[64];
            var right = new int[64];
            for (int y = 0; y < 64; y++)
            {
                (left[y], right[y]) = (64, -1);
                for (int x = 0; x < 64; x++)
                    if (parts[x, y] == Part.Body || parts[x, y] == Part.Hem || parts[x, y] == Part.Off) (left[y], right[y]) = (Math.Min(left[y], x), Math.Max(right[y], x));
            }
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    ref var d = ref dots[x, y];
                    if (d.Stuff == Stuff.Nothing || d.Stuff == Stuff.Kept) continue;
                    if (parts[x, y] == Part.Arm)
                    {
                        // A thin round arm: light along its upper side.
                        bool over = y == 0 || parts[x, y - 1] != Part.Arm, below = y == 63 || parts[x, y + 1] != Part.Arm;
                        d.Y = over ? -1 : below ? 1 : 0;
                        continue;
                    }
                    float half = Math.Max(3, (right[y] - left[y]) / 2f), at = (x - (left[y] + right[y]) / 2f) / half;
                    d.X = Math.Max(-1, Math.Min(1, at)) * 0.8f;
                    if (d.Stuff != Stuff.Cloth || !Is(Trait.Grain)) continue;
                    int salt = parts[x, y] == Part.Off ? 5 : 2;
                    float fold = Fold(x, y, data, salt), next = Fold(x + 1, y, data, salt) - Fold(x - 1, y, data, salt);
                    // Folds are plain to see where the cape is lit and lost where it hangs in the dark.
                    float quiet = 0.45f + 0.55f * PixelNoise.Value((int)(x / 9), (int)(y / 12), 133);
                    if (d.Tone > -1) d.Burn = d.Burn * 0.4f + burn[x, y] * 0.6f + fold * 0.75f * Math.Min(1, burn[x, y] * 0.6f);
                    d.Tone += (0.55f * fold - 0.1f) * quiet;
                    d.X = Math.Max(-1, Math.Min(1, d.X - next * 0.5f));
                }
        }

        // The cape goes on behind the empty arm: as the row beside it is, only darker.
        static void Behind(Woven woven)
        {
            var (dots, parts, data) = (woven.Dots, woven.Data.Parts, woven.Data);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    if (parts[x, y] != Part.Off && parts[x, y] != Part.Arm) continue;
                    float burn = 0, all = 0;
                    for (int k = 1; k <= 12; k++)
                        foreach (int px in new[] { x - k, x + k })
                        {
                            if (px < 0 || px > 63 || parts[px, y] != Part.Body && parts[px, y] != Part.Hem || dots[px, y].Stuff != Stuff.Cloth) continue;
                            burn += dots[px, y].Burn / k;
                            all += 1f / k;
                        }
                    woven.Under[x, y] = new Dot { Stuff = Stuff.Cloth, Burn = all > 0 ? burn / all : 0, Tone = -0.5f + 0.3f * Fold(x, y, data, 2) };
                }
        }

        // Tongues of the hem pulled longer, each to its own length and width, coming to a point.
        static void Tear(ViewData data)
        {
            var (image, parts) = (data.Image, data.Parts);
            var ends = new int[66];
            // Where cloth was added: only that is given an edge along its sides, as only the ends had one.
            var added = new bool[64, 64];
            for (int x = 0; x < 64; x++)
                for (int y = 0; y < 64; y++)
                    if (parts[x, y] == Part.Hem) ends[x] = y;
            for (int x = 3; x < 60; x++)
            {
                if (ends[x] == 0 || ends[x] < ends[x - 1] || ends[x] <= ends[x + 1]) continue;
                // Most as they were, a few much longer.
                int more = (int)(PixelNoise.Hash(x, data.Top, 134) % 5) - 1;
                // Not lower than his lowest point: where he stands is measured from it.
                more = Math.Min(more + (more > 0 ? 1 : 0), data.Bottom - 1 - ends[x]);
                if (more <= 0) continue;
                for (int i = -1; i <= 1; i++)
                {
                    // No wider than he is.
                    if (ends[x + i] == 0 || ends[x] - ends[x + i] > 4) continue;
                    // Its sides stop short of its point, one before the other.
                    int to = ends[x] + (i == 0 ? more : i < 0 ? more - 2 : more - 3);
                    int from = Math.Min(ends[x + i], ends[x] - 1);
                    var cloth = image[x, ends[x] - 3];
                    if (cloth.A == 0 || Bright(cloth) < 8) cloth = Burning[4];
                    for (int y = from; y <= to; y++)
                        if (y < 63) (image[x + i, y], parts[x + i, y], added[x + i, y]) = (cloth, Part.Hem, true);
                }
                x++;
            }
            // Its edge.
            var edge = new List<(int X, int Y)>();
            for (int y = data.HemTop; y <= data.Bottom; y++)
                for (int x = 1; x < 63; x++)
                {
                    if (image[x, y].A != 0) continue;
                    foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        if (y + j > 63 || parts[x + i, y + j] != Part.Hem || Bright(image[x + i, y + j]) < 4 || j != -1 && !added[x + i, y + j]) continue;
                        edge.Add((x, y));
                        break;
                    }
                }
            foreach (var (x, y) in edge) (image[x, y], parts[x, y]) = (Black, Part.Hem);
            // A dot of nothing shut in between two tongues is dark, not a ring.
            for (int y = data.HemTop; y < data.Bottom; y++)
                for (int x = 1; x < 63; x++)
                {
                    int down = y;
                    while (down <= data.Bottom && image[x, down].A == 0) down++;
                    if (down == y || down > data.Bottom || down - y > 3) continue;
                    for (int k = y; k < down; k++) (image[x, k], parts[x, k]) = (Black, Part.Hem);
                }
        }

        // The sleeve that hangs from the raised arm, open toward the hand, its lining burning.
        static void Sleeve(PixelImage canvas, Mark[,] marks, Func<float, (float X, float Y)> along, float flow)
        {
            const float Mouth = 0.74f;
            int last = int.MinValue, lastEnd = 0;
            for (float u = 0.12f; u <= Mouth; u += 0.02f)
            {
                var (x, y) = along(u);
                int px = R(x), py = R(y);
                if (px == last) continue;
                float open = u / Mouth;
                int hang = R(1.2f + 4.6f * open * open + 0.7f * (float)Math.Sin(flow + u * 5) * open + 1.6f * (PixelNoise.Value(px - R(along(0).X) + 20, 3, 135) - 0.5f) * open);
                for (int k = 0; k <= hang; k++)
                {
                    int qy = py + k;
                    if (!canvas.Inside(px, qy)) break;
                    if (marks[px, qy].Near == NearHead) continue;
                    bool edge = k == hang;
                    canvas[px, qy] = edge ? Black : Woof(open * open * 3.6f * k / Math.Max(1, hang), k < 1 ? 0.3f : (R(u * 50) / 4 % 2 == 0 ? -0.1f : -0.55f));
                    marks[px, qy] = new Mark { Near = NearSleeve };
                }
                // No gap in its black edge where the next column hangs shorter or longer.
                if (last != int.MinValue)
                {
                    int end = py + hang;
                    for (int qy = Math.Min(end, lastEnd) + 1; qy < Math.Max(end, lastEnd); qy++)
                    {
                        int qx = end > lastEnd ? last : px;
                        if (canvas.Inside(qx, qy) && canvas[qx, qy].A == 0) (canvas[qx, qy], marks[qx, qy]) = (Black, new Mark { Near = NearSleeve });
                    }
                }
                (last, lastEnd) = (px, py + hang);
            }
            // The mouth's own edge.
            if (last == int.MinValue) return;
            var (mx, my) = along(Mouth + 0.02f);
            int side = R(mx) >= R(along(0.4f).X) ? 1 : -1;
            for (int qy = R(my) + 1; qy < lastEnd; qy++)
                if (canvas.Inside(last + side, qy) && canvas[last + side, qy].A == 0) (canvas[last + side, qy], marks[last + side, qy]) = (Black, new Mark { Near = NearSleeve });
        }

        static void Light(PixelImage canvas, Mark[,] marks, Woven woven, int phase)
        {
            bool light = Is(Trait.Light);
            if (Is(Trait.Joined))
                for (int y = 1; y < Height - 1; y++)
                    for (int x = 2; x < Width - 2; x++)
                    {
                        // Slits a spread hem opens between its columns, shut above and below; tears open downward stay.
                        if (canvas[x, y].A != 0 || marks[x, y - 1].Near != NearBody) continue;
                        if (marks[x - 1, y].Near == 0 && marks[x - 2, y].Near == 0 || marks[x + 1, y].Near == 0 && marks[x + 2, y].Near == 0) continue;
                        bool shut = false;
                        for (int k = 1; k <= 6 && y + k < Height && !shut; k++) shut = marks[x, y + k].Near != 0;
                        if (!shut) continue;
                        canvas[x, y] = canvas[x, y - 1];
                        marks[x, y] = marks[x, y - 1];
                    }
            Dot DotAt(in Mark m) => m.Near == NearSleeve ? default : m.Under ? woven.Under[m.X, m.Y] : woven.Dots[m.X, m.Y];
            int Stands(int x, int y)
            {
                if (x < 0 || y < 0) return 0;
                ref var m = ref marks[x, y];
                if (m.Near == 0) return 0;
                // The collar and the ice stand over the cape, the empty arm before it.
                int raise = m.Near != NearBody || m.Under ? 0 : woven.Dots[m.X, m.Y].Stuff == Stuff.Trim || woven.Dots[m.X, m.Y].Stuff == Stuff.Kept ? 2 : woven.Data.Parts[m.X, m.Y] == Part.Off ? 1 : 0;
                return m.Near * 3 + raise;
            }
            bool Bare(int x, int y) => !canvas.Inside(x, y) || canvas[x, y].A == 0;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var m = marks[x, y];
                    if (m.Near == 0 || m.Near == NearSleeve) continue;
                    var d = DotAt(m);
                    if (d.Stuff == Stuff.Nothing || d.Stuff == Stuff.Kept) continue;
                    bool rim = Bare(x - 1, y) || Bare(x + 1, y) || Bare(x, y - 1) || Bare(x, y + 1);
                    if (d.Stuff == Stuff.Line)
                    {
                        if (rim && Is(Trait.Rough) && woven.Data.Parts[m.X, m.Y] == Part.Hem)
                        {
                            // An edge whose cloth has come away goes with it.
                            bool alone = true;
                            for (int j = -1; j <= 1 && alone; j++)
                                for (int i = -1; i <= 1; i++)
                                    if (canvas.Inside(x + i, y + j) && marks[x + i, y + j].Near != 0 && DotAt(marks[x + i, y + j]).Stuff != Stuff.Line) alone = false;
                            if (alone) canvas[x, y] = default;
                        }
                        if (!light || rim) continue;
                        // Inside him a line is the dark of the fold it runs down; black only before what lies behind.
                        bool parted = false;
                        float burn = 0;
                        foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            var n = marks[x + i, y + j];
                            if (n.Near != 0 && n.Near != m.Near) parted = true;
                            var other = DotAt(n);
                            if (n.Near != 0 && other.Stuff == Stuff.Cloth) burn = Math.Max(burn, other.Burn);
                        }
                        if (!parted) canvas[x, y] = Woof(burn * 0.8f, m.Near == NearArm ? -0.4f : -1);
                        continue;
                    }
                    float tone = d.Tone, lit = 0;
                    if (light)
                    {
                        lit = -(d.X * 0.6f + d.Y * 0.8f) * 0.42f;
                        int own = Stands(x, y);
                        // Light does not come down into the deep of a fold.
                        if (tone < -0.8f && lit > 0) lit = 0;
                        float shade = 0;
                        for (int k = 1; k <= 4 && shade == 0; k++)
                            if (Stands(x - (k + 1) / 2, y - k) > own) shade = k < 3 ? 1 : 0.55f;
                        lit -= shade * 0.55f;
                        // The far edge of him is caught by the void behind.
                        if (d.Stuff == Stuff.Cloth && m.Near == NearBody && Bare(x + 2, y) && !Bare(x + 1, y)) lit += 0.3f;
                    }
                    if (d.Stuff == Stuff.Trim)
                    {
                        canvas[x, y] = Step(TrimRamp, tone + lit * 2);
                        continue;
                    }
                    var c = Woof(d.Burn, tone + lit);
                    // In the last phase the fire of his hem burns hotter.
                    if (phase >= 3 && d.Burn > 3.2f)
                    {
                        float v = (m.Y - woven.Data.HemTop) / (float)Math.Max(1, woven.Data.Bottom - woven.Data.HemTop);
                        c = c.Mix(VoidLight, v > 0.8f ? 0.3f : v > 0.65f ? 0.15f : 0);
                    }
                    // Where a strip has come away the cloth ends in the same black.
                    if (Is(Trait.Rough) && m.Near == NearBody && !m.Under && Bare(x, y + 1) && woven.Data.Parts[m.X, m.Y] == Part.Hem) c = Black;
                    canvas[x, y] = c;
                }
        }

        // The great hand as one thing of flesh and bone: every ball it is built of stands out by its roundness, the nearest
        // is seen, and all of it is lit from over his left shoulder.
        sealed class Hand
        {
            const int Across = 176, Off = 56;
            readonly float[,] high = new float[Across, Across];
            readonly sbyte[,] piece = new sbyte[Across, Across];
            readonly float[,] claw = new float[Across, Across], tone = new float[Across, Across];
            int left = Across, right = -1, top = Across, bottom = -1;

            // A ball of the wrist (0), the palm (1) or a finger (2 to 5); it hides what lies lower.
            public void Ball(float x, float y, float r, int of, float lift, float nail, float shade)
            {
                int around = R(r) + 1;
                for (int j = -around; j <= around; j++)
                    for (int i = -around; i <= around; i++)
                    {
                        if (i * i + j * j > r * r + 0.3f) continue;
                        int px = R(x + i) + Off, py = R(y + j) + Off;
                        if (px < 1 || py < 1 || px >= Across - 1 || py >= Across - 1) continue;
                        float z = lift + (float)Math.Sqrt(Math.Max(0, r * r + 0.5f - i * i - j * j)) + 0.01f;
                        if (z <= high[px, py]) continue;
                        (high[px, py], piece[px, py], claw[px, py], tone[px, py]) = (z, (sbyte)of, nail, shade);
                        (left, right, top, bottom) = (Math.Min(left, px), Math.Max(right, px), Math.Min(top, py), Math.Max(bottom, py));
                    }
            }

            public void Draw(Action<float, float, Rgba> put, Rgba tip, bool light)
            {
                for (int y = top - 1; y <= bottom + 1; y++)
                    for (int x = left - 1; x <= right + 1; x++)
                    {
                        float z = high[x, y];
                        if (z == 0)
                        {
                            if (high[x - 1, y] > 0 || high[x + 1, y] > 0 || high[x, y - 1] > 0 || high[x, y + 1] > 0) put(x - Off, y - Off, VoidDeep);
                            continue;
                        }
                        // Before a finger that stands over it, a dark line.
                        bool under = false;
                        foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                            if (high[x + i, y + j] > z + 0.25f && piece[x + i, y + j] != piece[x, y] && piece[x + i, y + j] > 1 && piece[x, y] > 1) under = true;
                        float Z(int px, int py) => high[px, py] > 0 ? high[px, py] : z - 1.2f;
                        float slopeX = Z(x + 1, y) - Z(x - 1, y), slopeY = Z(x, y + 1) - Z(x, y - 1);
                        float t = tone[x, y] + (light ? Math.Max(-1, Math.Min(1, (slopeX * 0.55f + slopeY * 0.8f) * 0.42f)) : 0);
                        t = (float)Math.Round(t * 4) / 4;
                        var c = under ? VoidDeep : t < 0 ? VoidMain.Mix(VoidDark, Math.Min(1, -t * 1.25f)) : VoidMain.Mix(VoidLight, Math.Min(1, t) * 0.75f);
                        if (!under && claw[x, y] > 0) c = c.Mix(t < -0.6f ? tip.Mix(VoidMain, 0.5f) : tip, claw[x, y]);
                        put(x - Off, y - Off, c);
                    }
            }
        }
    }
}

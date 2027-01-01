using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The wraith's cloak, armour and bone (Docs/BossLook.md). Each dot of its pictures is read once for what it is of,
    // which way it faces and how light it is; Render puts the dots where the pose takes them, as it always did, and
    // when head, crown and arms all stand they are lit together: the light from over its left shoulder also on an arm
    // that has been turned, the arm's shadow on the cloak behind it, and whole cloak where the arm had hung.
    static partial class CrownWraithArt
    {
        // What its look is made of, each for itself. With none of it, it is drawn as it was, dot for dot.
        [Flags]
        public enum Trait
        {
            None = 0,
            // The cloak goes on, in its folds and to its own edge, behind an arm that has moved.
            Joined = 1,
            // Lit as one body: shadows thrown by crown, head, shoulders and arms, black lines only round the whole.
            Light = 2,
            // Points broken out of the shoulder plates, tears of all sizes in the cloak.
            Rough = 4,
            // Folds in the cloak, scratches and green rust on the plates, sockets round the eyes.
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
            Metal,
            Bone,
        }

        struct Dot
        {
            public Stuff Stuff;
            // Which way it faces (right, down), and how light it is, 0 to 1 along what it is made of.
            public float X, Y, Tone;
        }

        sealed class Woven
        {
            // The pictures with the points and tears added to them, and what each dot is.
            public ViewData Data;
            public Dot[,] Dots;
            // The cloak behind the arms.
            public Dot[,] Under;
        }

        // Which dot of the picture lies at a dot of the canvas, and how near what it is of stands.
        struct Mark
        {
            public byte X, Y, Near;
            public bool Under;
        }

        const byte NearBody = 1, NearHead = 2, NearCrown = 3, NearArm = 4;

        static readonly Dictionary<(BossView, Trait), Woven> Weaves = new Dictionary<(BossView, Trait), Woven>();

        static readonly Rgba[] ClothRamp =
        {
            new Rgba(2, 5, 10), new Rgba(6, 15, 22), new Rgba(8, 25, 32), new Rgba(7, 37, 42), new Rgba(12, 49, 52), new Rgba(26, 63, 62), new Rgba(48, 81, 79), new Rgba(79, 100, 98), new Rgba(104, 124, 123), new Rgba(133, 150, 150), new Rgba(171, 183, 174), new Rgba(224, 239, 226),
        };

        static readonly Rgba[] MetalRamp =
        {
            new Rgba(11, 7, 12), new Rgba(25, 13, 11), new Rgba(41, 21, 10), new Rgba(62, 35, 13), new Rgba(84, 52, 20), new Rgba(94, 72, 34), new Rgba(108, 94, 54), new Rgba(128, 122, 76), new Rgba(147, 150, 103), new Rgba(172, 177, 134), new Rgba(204, 214, 190), new Rgba(230, 240, 226),
        };

        static readonly Rgba[] BoneRamp =
        {
            new Rgba(7, 7, 14), new Rgba(24, 22, 31), new Rgba(48, 46, 50), new Rgba(84, 80, 78), new Rgba(122, 118, 108), new Rgba(156, 152, 138), new Rgba(190, 188, 172), new Rgba(226, 222, 204), new Rgba(240, 242, 228),
        };

        static Rgba[] RampOf(Stuff stuff) => stuff == Stuff.Metal ? MetalRamp : stuff == Stuff.Bone ? BoneRamp : ClothRamp;

        static float Bright(Rgba c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

        // Where along a ramp a colour of that light lies.
        static float ToneIn(Rgba[] ramp, Rgba c)
        {
            float bright = Bright(c);
            for (int k = 1; k < ramp.Length; k++)
            {
                float low = Bright(ramp[k - 1]), up = Bright(ramp[k]);
                if (bright <= up) return (k - 1 + Math.Max(0, (bright - low) / (up - low))) / (ramp.Length - 1);
            }
            return 1;
        }

        static Rgba Shade(Rgba[] ramp, float tone)
        {
            // In half steps: few colours, as the picture has.
            float t = (float)Math.Round(Math.Max(0, Math.Min(1, tone)) * (ramp.Length - 1) * 2) / 2;
            int k = Math.Min(ramp.Length - 2, (int)t);
            return t <= k ? ramp[k] : ramp[k].Mix(ramp[k + 1], t - k);
        }

        // The broken crest of its shoulder plate: where, which way it stands out, how high.
        static (int X, int Y, int DX, int DY, int Size)[] PointsOf(BossView view) => view switch
        {
            BossView.Front => new[] { (22, 13, 0, -1, 2), (18, 17, -1, -1, 1) },
            BossView.FrontSide => new[] { (22, 17, 0, -1, 3), (18, 22, -1, -1, 1) },
            BossView.Side => new[] { (22, 25, -1, -1, 1) },
            BossView.BackSide => new[] { (37, 24, 1, 0, 1) },
            _ => new[] { (43, 16, 0, -1, 2), (46, 19, 1, -1, 1) },
        };

        // The torn edges down the cloak's sides: at which row, on which side, how far they hang out.
        static (int Y, int Side, int Size)[] TearsOf(BossView view) => view switch
        {
            BossView.Front => new[] { (44, -1, 2), (40, 1, 3) },
            BossView.FrontSide => new[] { (45, -1, 3), (41, 1, 1) },
            BossView.Side => new[] { (47, -1, 2) },
            BossView.BackSide => new[] { (45, -1, 2), (46, 1, 3) },
            _ => new[] { (43, -1, 3), (47, 1, 2) },
        };

        // The folds of the cloak at a dot: how far the cloth stands out there, -1 to 1. They run down, some broad, some
        // narrow, drifting a little on the way.
        static float Fold(float x, float y, int salt)
        {
            float at = x * 0.36f + 0.55f * (float)Math.Sin(y * 0.11f + salt) + y * 0.012f;
            int k = (int)Math.Floor(at);
            float u = at - k, a = PixelNoise.Value(k, salt, 121), b = PixelNoise.Value(k + 1, salt, 121);
            float broad = a + (b - a) * u * u * (3 - 2 * u);
            float thin = PixelNoise.Value((int)Math.Floor(x + 0.8f * Math.Sin(y * 0.19f + salt)), salt + (int)(y / 13), 122);
            return 2 * (0.72f * broad + 0.28f * thin) - 1;
        }

        static Woven WovenOf(BossView view)
        {
            var key = (view, Traits);
            if (Weaves.TryGetValue(key, out var known)) return known;
            var plain = ViewOf(view);
            var data = new ViewData
            {
                Image = new PixelImage(64, 64), Parts = (Part[,])plain.Parts.Clone(), AheadX = plain.AheadX, AheadY = plain.AheadY, Top = plain.Top, Base = plain.Base, Bottom = plain.Bottom,
                MiddleX = plain.MiddleX, HeadX = plain.HeadX, HeadY = plain.HeadY, CrownBottom = plain.CrownBottom, PivotX = plain.PivotX, PivotY = plain.PivotY, HandX = plain.HandX,
                HandY = plain.HandY, Reach = plain.Reach, RestAngle = plain.RestAngle, Out = plain.Out, Facing = plain.Facing, NeckX = plain.NeckX, NeckY = plain.NeckY, Shoulder = plain.Shoulder,
            };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++) data.Image[x, y] = plain.Image[x, y];
            Mend(data);
            if (Is(Trait.Rough)) Tear(data, view);
            var woven = new Woven { Data = data, Dots = new Dot[64, 64], Under = new Dot[64, 64] };
            var (image, parts, dots) = (data.Image, data.Parts, woven.Dots);
            bool Metal(int x, int y)
            {
                if (x < 0 || y < 0 || x > 63 || y > 63) return false;
                var c = image[x, y];
                return c.A > 0 && c.R > c.B + 10;
            }
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var c = image[x, y];
                    if (c.A == 0 || parts[x, y] == Part.None) continue;
                    var stuff = Bright(c) < 4 ? Stuff.Line : Stuff.Cloth;
                    if (stuff != Stuff.Line)
                    {
                        int plates = 0;
                        for (int j = -1; j <= 1; j++)
                            for (int i = -1; i <= 1; i++)
                                if (Metal(x + i, y + j)) plates++;
                        bool pale = Bright(c) > 165;
                        if (parts[x, y] == Part.Head && (pale || c.R > c.G + 3 || c.R > 100)) stuff = Stuff.Bone;
                        else if (parts[x, y] != Part.Tail && (Metal(x, y) || pale && plates > 2)) stuff = Stuff.Metal;
                    }
                    dots[x, y] = new Dot { Stuff = stuff, Tone = stuff == Stuff.Line ? 0 : ToneIn(RampOf(stuff), c) };
                }
            // Black that is no line but the deep of the cloak: cloth, only dark.
            var deep = new List<(int X, int Y)>();
            for (int y = 1; y < 63; y++)
                for (int x = 1; x < 63; x++)
                {
                    if (dots[x, y].Stuff != Stuff.Line) continue;
                    int dark = 0, bare = 0;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                            if (dots[x + i, y + j].Stuff == Stuff.Line) dark++;
                            else if (dots[x + i, y + j].Stuff == Stuff.Nothing) bare++;
                    if (dark >= 5 && bare == 0) deep.Add((x, y));
                }
            foreach (var (x, y) in deep) dots[x, y] = new Dot { Stuff = Stuff.Cloth, Tone = 0.07f };
            Faces(dots, parts);
            if (Is(Trait.Grain)) Wear(dots, parts, view);
            Hang(woven, view);
            Weaves[key] = woven;
            return woven;
        }

        // Slivers of a forearm's plate that the picture's map gives to the body go back to the arm they lie against.
        static void Mend(ViewData data)
        {
            var (image, parts) = (data.Image, data.Parts);
            bool Plate(int x, int y) => x >= 0 && y >= 0 && x < 64 && y < 64 && image[x, y].A > 0 && image[x, y].R > image[x, y].B + 10;
            var seen = new bool[64, 64];
            var next = new Stack<(int X, int Y)>();
            var chip = new List<(int X, int Y)>();
            for (int y0 = 34; y0 < 50; y0++)
                for (int x0 = 0; x0 < 64; x0++)
                {
                    if (seen[x0, y0] || parts[x0, y0] != Part.Body || !Plate(x0, y0)) continue;
                    chip.Clear();
                    var of = Part.None;
                    next.Push((x0, y0));
                    while (next.Count > 0)
                    {
                        var (x, y) = next.Pop();
                        if (!Plate(x, y) || seen[x, y]) continue;
                        if (parts[x, y] == Part.Arm1 || parts[x, y] == Part.Arm2) of = parts[x, y];
                        if (parts[x, y] != Part.Body) continue;
                        seen[x, y] = true;
                        chip.Add((x, y));
                        foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) next.Push((x + i, y + j));
                    }
                    if (of == Part.None || chip.Count > 24) continue;
                    foreach (var (x, y) in chip) parts[x, y] = of;
                }
        }

        // Points on the shoulders, tears down the cloak's sides and tatters of all lengths along its hem.
        static void Tear(ViewData data, BossView view)
        {
            var (image, parts) = (data.Image, data.Parts);
            var ink = new Rgba(0, 0, 1);
            bool Bare(int x, int y) => x < 0 || y < 0 || x > 63 || y > 63 || image[x, y].A == 0;
            void Lay(int x, int y, Rgba c, Part part)
            {
                if (x < 1 || y < 1 || x > 62 || y > 62) return;
                image[x, y] = c;
                parts[x, y] = part;
            }
            void Edge(List<(int X, int Y)> laid, Part part)
            {
                foreach (var (x, y) in laid)
                    foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        if (Bare(x + i, y + j)) Lay(x + i, y + j, ink, part);
            }
            foreach (var (fx, fy, dx, dy, size) in PointsOf(view))
            {
                int x = fx, y = fy, guard = 0;
                // Out to the edge from there, or in to it.
                while (!Bare(x, y) && guard++ < 8) (x, y) = (x + dx, y + dy);
                while (Bare(x, y) && guard++ < 16) (x, y) = (x - dx, y - dy);
                if (Bare(x, y)) continue;
                var of = parts[x, y];
                if (of != Part.Body && of != Part.Arm1 && of != Part.Arm2) continue;
                var laid = new List<(int X, int Y)>();
                // Wide at its foot, broken off slanting at its top.
                for (int k = 0; k <= size; k++)
                    for (int o = 0; o <= size + 1 - k; o++)
                    {
                        int along = o + k / 2 - size / 2, px = dy == 0 ? x + dx * k : x + along + dx * k / 2, py = dy == 0 ? y + along : y + dy * k;
                        if (!Bare(px, py) && Bright(image[px, py]) > 12) continue;
                        Lay(px, py, o == 0 ? Palette['q'] : o == size + 1 - k ? Palette['g'] : Palette['i'], of);
                        laid.Add((px, py));
                    }
                Edge(laid, of);
            }
            foreach (var (row, side, size) in TearsOf(view))
            {
                var laid = new List<(int X, int Y)>();
                var of = Part.Body;
                for (int k = 0; k <= 3 * size + 2; k++)
                {
                    int y = row + k, x = side < 0 ? 0 : 63;
                    while (x >= 0 && x < 64 && parts[x, y] != Part.Body && parts[x, y] != Part.Tail) x -= side;
                    if (x < 0 || x > 63) continue;
                    of = parts[x, y];
                    // Slowly out from the cloak's own edge, then cut off slanting: only its point hangs on.
                    int wide = Math.Min(size, (k + 2) / 3), from = Math.Max(0, k - 3 * size);
                    for (int o = from; o <= wide; o++)
                    {
                        int px = x + side * o;
                        if (px < 1 || px > 62 || o > 0 && !Bare(px, y) && Bright(image[px, y]) > 12) continue;
                        Lay(px, y, o == wide ? Palette['h'] : Palette['e'], of);
                        laid.Add((px, y));
                    }
                }
                Edge(laid, of);
            }
            // Tatters: from the hem's own ends down.
            var ends = new List<(int X, int Y)>();
            for (int x = 2; x < 62; x++)
                for (int y = 61; y > 40; y--)
                {
                    if (parts[x, y] != Part.Tail) continue;
                    if (y < 58 && PixelNoise.Value(x, (int)view, 123) > 0.62f) ends.Add((x, y));
                    break;
                }
            foreach (var (x, y) in ends)
            {
                int longer = 1 + (int)(3.6f * PixelNoise.Value(x, (int)view, 124)), sway = PixelNoise.Value(x, (int)view, 125) < 0.5f ? -1 : 1;
                var c = Bright(image[x, y]) > 12 ? image[x, y] : Bright(image[x, y - 1]) > 12 ? image[x, y - 1] : Palette['e'];
                for (int k = 0; k <= longer; k++)
                {
                    int px = x + (k > 2 ? sway : 0);
                    if (k > 0 && !Bare(px, y + k)) break;
                    Lay(px, y + k, k == longer ? ink : c, Part.Tail);
                }
            }
        }

        // Which way each dot faces: the round of the plate, bone or cloak it is on, and the slope of its own light.
        static void Faces(Dot[,] dots, Part[,] parts)
        {
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    ref var d = ref dots[x, y];
                    if (d.Stuff == Stuff.Nothing || d.Stuff == Stuff.Line) continue;
                    var stuff = d.Stuff;
                    var part = parts[x, y];
                    int most = stuff == Stuff.Cloth ? 16 : 7, l = x, r = x, u = y, b = y;
                    bool Whole(int i, int j) => i >= 0 && j >= 0 && i < 64 && j < 64 && (stuff == Stuff.Cloth ? dots[i, j].Stuff != Stuff.Nothing : dots[i, j].Stuff == stuff) && parts[i, j] == part;
                    while (x - l < most && Whole(l - 1, y)) l--;
                    while (r - x < most && Whole(r + 1, y)) r++;
                    while (y - u < most && Whole(x, u - 1)) u--;
                    while (b - y < most && Whole(x, b + 1)) b++;
                    d.X = r > l ? (2f * x - l - r) / (r - l + 1) : 0;
                    d.Y = b > u ? (2f * y - u - b) / (b - u + 1) : 0;
                    if (stuff == Stuff.Cloth) d.Y *= 0.3f;
                }
        }

        // Folds where the cloak was flat, less where the picture has its own; the plates scratched, dented and green in
        // their seams; the bone dark round the eyes.
        static void Wear(Dot[,] dots, Part[,] parts, BossView view)
        {
            var flat = new float[64, 64];
            for (int y = 1; y < 63; y++)
                for (int x = 2; x < 62; x++)
                {
                    float low = 1, up = 0;
                    for (int i = -2; i <= 2; i++)
                    {
                        if (dots[x + i, y].Stuff != Stuff.Cloth) continue;
                        low = Math.Min(low, dots[x + i, y].Tone);
                        up = Math.Max(up, dots[x + i, y].Tone);
                    }
                    flat[x, y] = Math.Max(0, 1 - (up - low) * 3.2f);
                }
            for (int y = 1; y < 63; y++)
                for (int x = 1; x < 63; x++)
                {
                    ref var d = ref dots[x, y];
                    if (d.Stuff == Stuff.Cloth && parts[x, y] != Part.Head)
                    {
                        // Drawn tight over the shoulders, loose toward the hem.
                        float loose = Math.Max(0.25f, Math.Min(1, (y - 18) / 22f)), deep = d.Tone < 0.12f ? 0.5f : 1;
                        float fold = Fold(x, y, (int)view);
                        d.Tone += fold * 0.15f * loose * deep * (0.25f + 0.75f * flat[x, y]);
                        d.X += (Fold(x + 1, y, (int)view) - Fold(x - 1, y, (int)view)) * -0.3f * loose * flat[x, y];
                        // Worn thin: a few holes low down, a lighter thread beside them.
                        if (y > 38 && flat[x, y] > 0.5f && PixelNoise.Value(x, y / 2, 126) > 0.965f) d.Tone = 0.02f;
                    }
                    else if (d.Stuff == Stuff.Metal)
                    {
                        float patch = PixelNoise.Value(x / 3, y / 2, 127);
                        if (patch > 0.75f) d.Tone += 0.05f;
                        else if (patch < 0.22f) d.Tone -= 0.06f;
                        // A dent: a dark dot, light on its lower lip.
                        if (PixelNoise.Value(x, y, 128) > 0.955f && dots[x, y + 1].Stuff == Stuff.Metal)
                        {
                            d.Tone -= 0.17f;
                            dots[x, y + 1].Tone += 0.09f;
                        }
                    }
                }
            // The brow dark over the eyes and the bone sunk between them: they look out from under it.
            for (int y = 1; y < 63; y++)
                for (int x = 1; x < 63; x++)
                {
                    if (parts[x, y] != Part.Eye) continue;
                    if (parts[x, y - 1] == Part.Head) dots[x, y - 1].Tone = 0.12f;
                    bool two = false;
                    for (int i = 2; i <= 3; i++)
                    {
                        if (parts[x + i, y] != Part.Eye) continue;
                        two = true;
                        for (int k = 1; k < i; k++) (dots[x + k, y].Tone, dots[x + k, y - 1].Tone) = (0.36f, 0.12f);
                    }
                    if (!two && view == BossView.Side) (dots[x - 1, y].Tone, dots[x - 1, y - 1].Tone) = (0.4f, 0.2f);
                }
        }

        // The cloak behind the arms: from the shoulder it falls out to where it hangs beside the arm, in the same folds.
        static void Hang(Woven woven, BossView view)
        {
            var (parts, dots, under) = (woven.Data.Parts, woven.Dots, woven.Under);
            var left = new int[64];
            var right = new int[64];
            for (int y = 0; y < 64; y++)
            {
                (left[y], right[y]) = (64, -1);
                for (int x = 0; x < 64; x++)
                    if (parts[x, y] == Part.Body || parts[x, y] == Part.Tail || parts[x, y] == Part.Head) (left[y], right[y]) = (Math.Min(left[y], x), Math.Max(right[y], x));
            }
            // No step in its edge: above a wider row it narrows by a dot every other row.
            float l = 64, r = -1;
            var wideL = new int[64];
            var wideR = new int[64];
            for (int y = 63; y >= 0; y--)
            {
                (l, r) = right[y] < 0 ? (l, r) : (Math.Min(l + 0.5f, left[y]), Math.Max(r - 0.5f, right[y]));
                (wideL[y], wideR[y]) = right[y] < 0 ? (64, -1) : (R(l), R(r));
            }
            bool Arm(int x, int y) => parts[x, y] == Part.Arm1 || parts[x, y] == Part.Arm2;
            for (int y = 1; y < 63; y++)
                for (int x = Math.Max(1, wideL[y]); x <= Math.Min(62, wideR[y]); x++)
                {
                    if (!Arm(x, y)) continue;
                    bool edge = x < left[y] && x == wideL[y] || x > right[y] && x == wideR[y];
                    if (edge)
                    {
                        under[x, y] = new Dot { Stuff = Stuff.Line };
                        continue;
                    }
                    // As light as the cloak below it and beside it, whichever is nearer.
                    float sum = 0, all = 0;
                    void Ask(int dx, int dy)
                    {
                        for (int k = 1; k < 26; k++)
                        {
                            int i = x + dx * k, j = y + dy * k;
                            if (i < 0 || j < 0 || i > 63 || j > 63) return;
                            if (Arm(i, j)) continue;
                            if (dots[i, j].Stuff == Stuff.Line || dots[i, j].Stuff == Stuff.Metal) continue;
                            if (dots[i, j].Stuff == Stuff.Nothing) return;
                            sum += Math.Min(0.42f, dots[i, j].Tone) / k;
                            all += 1f / k;
                            return;
                        }
                    }
                    Ask(-1, 0);
                    Ask(1, 0);
                    Ask(0, 1);
                    float tone = all > 0 ? 0.4f * sum / all + 0.6f * 0.24f : 0.24f, fold = Fold(x, y, (int)view);
                    under[x, y] = new Dot { Stuff = Stuff.Cloth, Tone = tone + fold * 0.17f, X = (Fold(x + 1, y, (int)view) - Fold(x - 1, y, (int)view)) * -0.3f };
                }
        }

        // All that stands, lit as one. `turns` is how far each arm has been turned (cosine, sine).
        static void Light(PixelImage canvas, Mark[,] marks, Woven woven, (float Cos, float Sin)[] turns)
        {
            bool light = Is(Trait.Light);
            Dot DotAt(in Mark m) => m.Under ? woven.Under[m.X, m.Y] : woven.Dots[m.X, m.Y];
            // The plates lie over the cloak.
            int Stands(int x, int y)
            {
                if (x < 0 || y < 0) return 0;
                ref var m = ref marks[x, y];
                return m.Near == 0 ? 0 : m.Near * 2 + (m.Near == NearBody && DotAt(m).Stuff == Stuff.Metal ? 1 : 0);
            }
            bool Bare(int x, int y) => !canvas.Inside(x, y) || canvas[x, y].A == 0;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var m = marks[x, y];
                    if (m.Near == 0 || m.Near == NearCrown) continue;
                    var d = DotAt(m);
                    if (d.Stuff == Stuff.Nothing) continue;
                    if (d.Stuff == Stuff.Line)
                    {
                        if (!light || Bare(x - 1, y) || Bare(x + 1, y) || Bare(x, y - 1) || Bare(x, y + 1)) canvas[x, y] = ClothRamp[0];
                        else
                        {
                            // Inside the body a line is the dark of what it runs through; black only before what is behind.
                            var beside = Stuff.Cloth;
                            bool parted = false;
                            foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                            {
                                var n = marks[x + i, y + j];
                                if (n.Near == 0) continue;
                                if (n.Near != m.Near) parted = true;
                                else if (DotAt(n).Stuff == Stuff.Metal) beside = Stuff.Metal;
                            }
                            canvas[x, y] = parted ? ClothRamp[0] : Shade(RampOf(beside), 0.09f);
                        }
                        continue;
                    }
                    float tone = d.Tone;
                    if (light)
                    {
                        float nx = d.X, ny = d.Y;
                        if (m.Near >= NearArm)
                        {
                            var (ca, sa) = turns[m.Near - NearArm];
                            (nx, ny) = (nx * ca + ny * sa, -nx * sa + ny * ca);
                        }
                        float at = -(nx * 0.55f + ny * 0.75f);
                        tone += at * (d.Stuff == Stuff.Metal ? 0.17f : d.Stuff == Stuff.Bone ? 0.1f : 0.12f);
                        // What stands nearer, up toward the light, throws its shadow here.
                        int own = Stands(x, y);
                        float shade = 0;
                        for (int k = 1; k <= 4 && shade == 0; k++)
                            if (Stands(x - (k + 1) / 2, y - k) > own) shade = k < 3 ? 1 : 0.55f;
                        // The face under the crown must stay plain to see.
                        if (d.Stuff == Stuff.Bone) shade *= 0.3f;
                        tone -= shade * (0.04f + 0.4f * Math.Min(0.45f, tone));
                        // A thin cold light from behind along its right side.
                        if (d.Stuff == Stuff.Cloth && !m.Under && m.Near == NearBody && Bare(x + 2, y) && !Bare(x + 1, y)) tone += 0.12f;
                    }
                    canvas[x, y] = Shade(RampOf(d.Stuff), tone);
                }
        }
    }
}

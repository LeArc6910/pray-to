using System;
using System.Collections.Generic;

namespace Game.Client
{
    // The antlion with a shell of its own (Docs/BossLook.md): the picture still says where the abdomen, thorax and head
    // lie and where the bands run, but the bands are plates now, each lapping over the next, uneven in width, nicked and
    // dusted with sand; bristles of every length stand off the sides; and the legs and the two jaws, which were loose
    // dots, are shaped from root to tip. Everything is lit at once from the upper left. The poses, the sand and every
    // point other code reads are AntlionArt.cs's own. With Traits at None the older picture comes out, dot for dot.
    static partial class AntlionArt
    {
        [Flags]
        public enum Trait
        {
            None = 0,
            // The parts lose the black line round each; ink only where one stands clear of another.
            Joined = 1,
            // One light over the whole body, and shadows cast across it.
            Light = 2,
            // Bristles, teeth of different sizes, the scalloped edge of the plates.
            Rough = 4,
            // Uneven bands, nicks, scratches, sand in the seams.
            Grain = 8,
            All = Joined | Light | Rough | Grain,
        }

        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        enum Hue : byte
        {
            None,
            Gold,
            Brown,
            Horn,
            Dust,
            Eye,
        }

        struct Cell
        {
            // How near the viewer, the way the surface looks on the screen (right, down, toward the viewer), lightness of
            // its own in steps of the ramp, a gleam on top of the light, and how bloody it is.
            public float Z, X, Y, N, Tone, Gleam, Stain;
            public Hue Hue;
            public Part Part;
        }

        // One bristle: from a point of the rim, so far out.
        struct Bristle
        {
            public float X, Y, ToX, ToY;
            public Part Part;
        }

        sealed class Shell
        {
            public readonly Cell[] Cells = new Cell[64 * 64];
            public readonly List<Bristle> Bristles = new List<Bristle>();
            // Where its abdomen begins and ends, back along the body (HindShare).
            public float TailFrom, TailTo;
        }

        [ThreadStatic] static Cell[] cells;

        static readonly Dictionary<(BossView, Trait), Shell> Shells = new Dictionary<(BossView, Trait), Shell>();

        static readonly Rgba[] GoldRamp =
        {
            new Rgba(46, 24, 32), new Rgba(84, 48, 42), new Rgba(126, 80, 52), new Rgba(168, 116, 66), new Rgba(204, 150, 82), new Rgba(230, 182, 106), new Rgba(248, 214, 146), new Rgba(255, 238, 190),
        };
        static readonly Rgba[] BrownRamp =
        {
            new Rgba(18, 10, 22), new Rgba(38, 22, 32), new Rgba(60, 37, 38), new Rgba(86, 54, 46), new Rgba(114, 75, 56), new Rgba(146, 102, 70), new Rgba(184, 138, 92), new Rgba(220, 180, 126),
        };
        static readonly Rgba[] HornRamp =
        {
            new Rgba(26, 13, 22), new Rgba(56, 30, 30), new Rgba(92, 54, 40), new Rgba(130, 82, 52), new Rgba(168, 116, 68), new Rgba(204, 154, 90), new Rgba(236, 200, 134), new Rgba(255, 240, 200),
        };
        static readonly Rgba ShellInk = new Rgba(8, 3, 8);
        static readonly Rgba EyeFire = new Rgba(255, 186, 74);

        // ---- What a view needs beside its picture (in the picture's own pixels). ----

        struct Leg
        {
            public Part Side;
            public float HipX, HipY, KneeX, KneeY, FootX, FootY;
            // Behind the body, seen past its back.
            public bool Far;
        }

        struct Sickle
        {
            public float RootX, RootY, BendX, BendY, TipX, TipY, Wide;
        }

        struct Oval
        {
            public float X, Y, Along, Across;
        }

        sealed class Frame
        {
            // Where the three parts of the body lie, longer or shorter along the way it faces.
            public Oval Abdomen, Thorax, Head;
            public Leg[] Legs;
            public Sickle JawA, JawB;
            public (int X, int Y)[] Eyes;
            // Feelers: from the brow, out.
            public (float X, float Y, float ToX, float ToY)[] Feelers;
        }

        static Leg L(Part side, bool far, float hx, float hy, float kx, float ky, float fx, float fy) => new Leg { Side = side, Far = far, HipX = hx, HipY = hy, KneeX = kx, KneeY = ky, FootX = fx, FootY = fy };

        static Oval O(float x, float y, float along, float across) => new Oval { X = x, Y = y, Along = along, Across = across };

        static Sickle J(float rx, float ry, float bx, float by, float tx, float ty, float wide) => new Sickle { RootX = rx, RootY = ry, BendX = bx, BendY = by, TipX = tx, TipY = ty, Wide = wide };

        static Frame FrameOf(BossView view)
        {
            const Part A = Part.LegA, B = Part.LegB;
            switch (view)
            {
                case BossView.Front:
                    return new Frame
                    {
                        Abdomen = O(30, 19.8f, 8.6f, 9), Thorax = O(33, 28, 4.4f, 6.4f), Head = O(34, 35.8f, 5.8f, 6), Eyes = new[] { (30, 37), (38, 37) },
                        JawB = J(30.5f, 40, 24.5f, 50, 33, 53, 2.4f), JawA = J(37.5f, 39.5f, 49.5f, 43, 43, 51.5f, 2.4f),
                        Legs = new[]
                        {
                            L(B, false, 29, 27, 21, 25.5f, 17, 31), L(B, false, 29, 30, 21, 31, 18, 37), L(B, false, 29, 32, 23, 36, 21, 43),
                            L(A, false, 37, 27, 43, 24.5f, 46, 30), L(A, false, 37, 30, 45, 30, 48, 36), L(A, false, 37, 32, 45, 35, 48, 42),
                        },
                        Feelers = new[] { (32f, 41f, 31f, 45f), (36f, 41f, 38f, 45f) },
                    };
                case BossView.FrontSide:
                    return new Frame
                    {
                        Abdomen = O(22.8f, 21.8f, 9.4f, 8.5f), Thorax = O(31.2f, 28.6f, 4.6f, 6.6f), Head = O(36.6f, 33.6f, 5.9f, 5.7f), Eyes = new[] { (32, 35), (41, 32) },
                        JawB = J(33.5f, 38, 29.5f, 50.5f, 42, 50, 2.6f), JawA = J(41, 35, 54, 35, 51, 46, 2.2f),
                        Legs = new[]
                        {
                            L(B, false, 26, 30, 18, 30, 14, 37), L(B, false, 27, 32, 21, 34, 18, 42), L(B, false, 29, 33, 25.5f, 37, 23, 46),
                            L(A, true, 34, 26, 38, 22, 42, 26), L(A, true, 36, 27, 41.5f, 24.5f, 45, 30), L(A, true, 38, 29, 44, 27.5f, 47, 34),
                        },
                        Feelers = new[] { (38f, 38f, 40f, 42f), (40f, 37f, 43f, 41f) },
                    };
                case BossView.Side:
                    return new Frame
                    {
                        Abdomen = O(18.8f, 25.4f, 9.4f, 8.2f), Thorax = O(30.8f, 28.4f, 4.8f, 6.6f), Head = O(38.4f, 32, 6, 5.5f), Eyes = new[] { (38, 34) },
                        JawB = J(38.5f, 36, 37.5f, 46.5f, 49, 46, 2.6f), JawA = J(42, 31, 50, 26, 55, 32, 2.1f),
                        Legs = new[]
                        {
                            L(B, false, 26, 31, 19, 35, 17, 43), L(B, false, 28, 32, 24, 37, 23, 46), L(B, false, 31, 33, 30.5f, 39, 32, 47),
                            L(A, true, 28, 25, 27, 20, 23.5f, 20), L(A, true, 32, 24, 33, 20, 36, 21), L(A, true, 35, 26, 38.5f, 22.5f, 42, 25.5f),
                        },
                        Feelers = new[] { (44f, 33f, 49f, 34f), (43f, 35f, 47f, 38f) },
                    };
                case BossView.BackSide:
                    return new Frame
                    {
                        Abdomen = O(22.6f, 34.2f, 10.2f, 9), Thorax = O(33, 27.6f, 4.8f, 6.4f), Head = O(39.4f, 25.6f, 5.8f, 5.6f), Eyes = new[] { (43, 26) },
                        JawA = J(38, 21, 38, 11.5f, 50, 17, 2.2f), JawB = J(43, 29, 55, 35, 54, 24, 2.5f),
                        Legs = new[]
                        {
                            L(B, false, 36, 30, 42, 34, 44, 41), L(B, false, 34, 32, 37, 37, 38, 45), L(B, false, 31, 34, 32, 42, 32, 49),
                            L(A, true, 30, 26, 27, 20.5f, 23, 23), L(A, true, 32, 24, 31, 19, 27.5f, 19), L(A, true, 35, 23, 35, 18.5f, 32, 17),
                        },
                        Feelers = new[] { (44f, 22f, 50f, 20f), (45f, 25f, 51f, 24f) },
                    };
                default:
                    return new Frame
                    {
                        Abdomen = O(30.2f, 40.6f, 11.2f, 8.2f), Thorax = O(32.2f, 27.4f, 4.6f, 6.2f), Head = O(33, 20.6f, 5, 6), Eyes = new[] { (28, 20), (38, 20) },
                        JawA = J(29.5f, 20, 19, 15.5f, 30.5f, 9.5f, 2.4f), JawB = J(37, 20.5f, 48.5f, 20, 42.5f, 11.5f, 2.4f),
                        Legs = new[]
                        {
                            L(A, false, 28, 26, 22, 25, 19, 30), L(A, false, 28, 29, 21, 31, 18, 37), L(A, false, 28, 31, 21, 37, 19, 44),
                            L(B, false, 37, 26, 43, 26, 47, 31), L(B, false, 37, 29, 43, 32, 45, 39), L(B, false, 36, 31, 41, 38, 43, 45),
                        },
                        Feelers = new[] { (32f, 17f, 32f, 10.5f), (35f, 17f, 38f, 12.5f) },
                    };
            }
        }

        // ---- The body, made once for each view. ----

        static float Dim(Rgba c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

        // Noise that runs smoothly from one corner of its grid to the next.
        static float Drift(float x, float y, int salt)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float a = PixelNoise.Value(ix, iy, salt), b = PixelNoise.Value(ix + 1, iy, salt), c = PixelNoise.Value(ix, iy + 1, salt), d = PixelNoise.Value(ix + 1, iy + 1, salt);
            return a + (b - a) * fx + (c + (d - c) * fx - a - (b - a) * fx) * fy;
        }

        static Shell ShellOf(BossView view, ViewData data)
        {
            lock (Shells)
            {
                if (Shells.TryGetValue((view, Traits), out var known)) return known;
                var shell = new Shell();
                var frame = FrameOf(view);
                Mould(shell, data, Part.Abdomen, frame.Abdomen);
                Mould(shell, data, Part.Thorax, frame.Thorax);
                Mould(shell, data, Part.Head, frame.Head);
                Face(shell, frame);
                Shells[(view, Traits)] = shell;
                return shell;
            }
        }

        // One part of the body: a solid where the picture has it, banded as the picture bands it, rounded up toward its
        // middle.
        static void Mould(Shell shell, ViewData data, Part part, Oval oval)
        {
            const int S = 64;
            bool In(bool[] m, int x, int y) => x >= 0 && y >= 0 && x < S && y < S && m[y * S + x];
            float ax_ = data.AheadX, ay_ = data.AheadY, midX = oval.X, midY = oval.Y;
            var solid = new bool[S * S];
            for (int y = 1; y < S - 1; y++)
                for (int x = 1; x < S - 1; x++)
                {
                    float along = ((x - midX) * ax_ + (y - midY) * ay_) / oval.Along, across = (-(x - midX) * ay_ + (y - midY) * ax_) / oval.Across;
                    // The abdomen is an egg, its thick end behind.
                    if (part == Part.Abdomen) across *= 1 + 0.14f * along;
                    solid[y * S + x] = along * along + across * across <= 1;
                }

            // How light the picture is, its black lines filled from beside them: that tells band from band.
            var light = new float[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    light[y * S + x] = -1;
                    if (solid[y * S + x] && data.Image[x, y].A > 0 && Dim(data.Image[x, y]) > 26) light[y * S + x] = Dim(data.Image[x, y]);
                }
            for (int pass = 0; pass < 6; pass++)
            {
                var next = (float[])light.Clone();
                for (int y = 1; y < S - 1; y++)
                    for (int x = 1; x < S - 1; x++)
                    {
                        if (light[y * S + x] >= 0) continue;
                        float sum = 0;
                        int n = 0;
                        for (int oy = -1; oy <= 1; oy++)
                            for (int ox = -1; ox <= 1; ox++)
                                if (light[(y + oy) * S + x + ox] >= 0)
                                {
                                    sum += light[(y + oy) * S + x + ox];
                                    n++;
                                }
                        if (n > 0) next[y * S + x] = sum / n;
                    }
                light = next;
            }
            float LightAt(float x, float y)
            {
                int ix = Math.Max(0, Math.Min(S - 2, (int)Math.Floor(x))), iy = Math.Max(0, Math.Min(S - 2, (int)Math.Floor(y)));
                float fx = Math.Max(0, Math.Min(1, x - ix)), fy = Math.Max(0, Math.Min(1, y - iy));
                float V(int ax, int ay) => Math.Max(0, light[ay * S + ax]);
                return (V(ix, iy) * (1 - fx) + V(ix + 1, iy) * fx) * (1 - fy) + (V(ix, iy + 1) * (1 - fx) + V(ix + 1, iy + 1) * fx) * fy;
            }

            float mean = 0;
            int count = 0;
            for (int i = 0; i < light.Length; i++)
                if (solid[i]) (mean, count) = (mean + Math.Max(0, light[i]), count + 1);
            mean /= Math.Max(1, count);

            // Pale plate or dark: where the picture has it, its edges wandering and nicked.
            var pale = new bool[S * S];
            bool banded = part == Part.Abdomen;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float along = (x - midX) * ax_ + (y - midY) * ay_, across = -(x - midX) * ay_ + (y - midY) * ax_;
                    if (!banded)
                    {
                        pale[y * S + x] = part == Part.Thorax;
                        continue;
                    }
                    float sway = Is(Trait.Grain) ? (Drift(across * 0.34f + 40, along * 0.16f + 40, 211) - 0.5f) * 2.2f + (Drift(across * 0.8f + 90, along * 0.2f + 90, 212) - 0.5f) * 0.9f : 0;
                    float v = LightAt(x + ax_ * sway, y + ay_ * sway);
                    // Some plates are worn paler than others.
                    if (Is(Trait.Grain)) v += (Drift(along * 0.22f + 70, across * 0.05f + 70, 213) - 0.5f) * 18 - (Drift(x * 0.6f, y * 0.6f, 214) > 0.9f ? 30 : 0);
                    pale[y * S + x] = v > 98;
                }

            // The edge steps in where one plate goes under the next, and swells at the middle of each.
            if (banded && Is(Trait.Rough))
            {
                var cut = (bool[])solid.Clone();
                for (int y = 1; y < S - 1; y++)
                    for (int x = 1; x < S - 1; x++)
                    {
                        bool edge = !solid[y * S + x - 1] || !solid[y * S + x + 1] || !solid[(y - 1) * S + x] || !solid[(y + 1) * S + x];
                        int hx = Math.Max(0, Math.Min(S - 1, (int)Math.Round(x + ax_ * 1.3f))), hy = Math.Max(0, Math.Min(S - 1, (int)Math.Round(y + ay_ * 1.3f)));
                        if (solid[y * S + x])
                        {
                            if (edge && pale[y * S + x] && !pale[hy * S + hx]) cut[y * S + x] = false;
                        }
                        else
                        {
                            bool beside = solid[y * S + x - 1] || solid[y * S + x + 1] || solid[(y - 1) * S + x] || solid[(y + 1) * S + x];
                            int tx = (int)Math.Round(x - ax_ * 1.5f), ty = (int)Math.Round(y - ay_ * 1.5f);
                            if (beside && !pale[y * S + x] && In(pale, tx, ty) && Drift(x * 0.7f, y * 0.7f, 215) > 0.35f) cut[y * S + x] = true;
                        }
                    }
                solid = cut;
            }

            // Round: how far in from the rim, swollen toward the middle.
            var deep = new float[S * S];
            float most = 1;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    if (!solid[y * S + x]) continue;
                    float best = 14;
                    for (int oy = -14; oy <= 14; oy++)
                        for (int ox = -14; ox <= 14; ox++)
                            if (ox * ox + oy * oy < best * best && !In(solid, x + ox, y + oy)) best = (float)Math.Sqrt(ox * ox + oy * oy);
                    deep[y * S + x] = best;
                    most = Math.Max(most, best);
                }
            var high = new float[S * S];
            float crown = part == Part.Head ? most * 0.62f : part == Part.Thorax ? most * 0.85f : most * 0.95f;
            for (int i = 0; i < high.Length; i++)
            {
                if (deep[i] <= 0) continue;
                float u = 1 - Math.Min(1, deep[i] / most);
                // The head is a flat plate with round edges.
                high[i] = crown * (part == Part.Head ? Math.Min(1, 1.35f * (float)Math.Sqrt(1 - u * u)) : (float)Math.Sqrt(1 - u * u));
            }
            for (int pass = 0; pass < 2; pass++)
            {
                var next = (float[])high.Clone();
                for (int y = 1; y < S - 1; y++)
                    for (int x = 1; x < S - 1; x++)
                    {
                        if (!solid[y * S + x]) continue;
                        float sum = 0;
                        for (int oy = -1; oy <= 1; oy++)
                            for (int ox = -1; ox <= 1; ox++) sum += high[(y + oy) * S + x + ox];
                        next[y * S + x] = sum / 9;
                    }
                high = next;
            }

            for (int y = 1; y < S - 1; y++)
                for (int x = 1; x < S - 1; x++)
                {
                    int at = y * S + x;
                    if (!solid[at]) continue;
                    float along = (x - midX) * ax_ + (y - midY) * ay_, across = -(x - midX) * ay_ + (y - midY) * ax_;
                    float gx = (high[at + 1] - high[at - 1]) / 2, gy = (high[at + S] - high[at - S]) / 2;
                    float n = 1 / (float)Math.Sqrt(gx * gx + gy * gy + 1);
                    var cell = new Cell { Part = part, Z = high[at], X = -gx * n, Y = -gy * n, N = n, Hue = pale[at] ? Hue.Gold : Hue.Brown };
                    bool Pale(float d) => In(solid, (int)Math.Round(x + ax_ * d), (int)Math.Round(y + ay_ * d)) ? pale[(int)Math.Round(y + ay_ * d) * S + (int)Math.Round(x + ax_ * d)] : pale[at];
                    if (banded)
                    {
                        cell.Tone = pale[at] ? 0.4f : -1.8f;
                        if (Is(Trait.Grain))
                        {
                            // The plate ahead laps over this one: its lip catches the light, and what comes after lies in its
                            // shade.
                            if (!pale[at] && Pale(-1)) cell.Tone += 1.2f;
                            else if (!pale[at] && Pale(1)) cell.Tone -= 0.6f;
                            if (pale[at] && !Pale(1)) cell.Tone -= 1.1f;
                            // Worn paler here than there; fine scratches running along it.
                            cell.Tone += (Drift(x * 0.24f, y * 0.24f, 216) - 0.5f) * (pale[at] ? 1.1f : 0.8f);
                            float scratch = PixelNoise.Value((int)Math.Round(across * 1.1f) + 60, (int)Math.Floor(along / 2.6f) + 60, 217);
                            if (scratch > 0.86f) cell.Tone += pale[at] ? -0.7f : 0.6f;
                            else if (pale[at] && scratch < 0.1f) cell.Tone += 0.7f;
                            // Pores, darkest low on the sides.
                            if (pale[at] && PixelNoise.Value(x, y, 218) > 0.94f) cell.Tone -= 1.3f;
                            // Sand lying in the seams of its back.
                            if (n > 0.8f && !Pale(1) && Drift(x * 0.42f, y * 0.42f, 219) > 0.62f && PixelNoise.Value(x, y, 220) > 0.35f) (cell.Hue, cell.Tone) = (Hue.Dust, -0.2f);
                        }
                    }
                    else if (part == Part.Thorax)
                    {
                        // A collar of three lobes: pale on the crown of its back, dark down the sides.
                        float side = Math.Abs(across) / Math.Max(1, most * 1.2f) + (Drift(x * 0.45f, y * 0.45f, 221) - 0.5f) * 0.5f;
                        if (side > 0.8f || y - midY > 1.4f + (Drift(x * 0.5f, y * 0.5f, 227) - 0.5f) * 3) cell.Hue = Hue.Brown;
                        cell.Tone = cell.Hue == Hue.Gold ? 0.3f : 0.3f;
                        if (Is(Trait.Grain))
                        {
                            cell.Tone += (Drift(x * 0.4f, y * 0.4f, 222) - 0.5f) * 1.4f;
                            float fold = along + 0.05f * across * across;
                            if ((int)Math.Floor(fold + 40) % 5 == 0) cell.Tone -= 1.1f;
                            else if ((int)Math.Floor(fold + 41) % 5 == 0) cell.Tone += 0.4f;
                            if (Math.Abs(across) < 0.6f) cell.Tone -= 0.8f;
                        }
                    }
                    else
                    {
                        // A flat plate of a head: a seam down the middle, a dark patch each side of it, worn at the brow.
                        cell.Tone = 0.1f + Math.Max(-0.8f, Math.Min(0.8f, (LightAt(x, y) - mean) / 26));
                        if (Is(Trait.Grain))
                        {
                            if (Math.Abs(across) < 0.6f && along < most * 0.6f) cell.Tone -= 1.1f;
                            else if (Math.Abs(across - 1) < 0.6f && along < most * 0.4f) cell.Tone += 0.6f;
                            // Fine ridges run back from the jaws.
                            cell.Tone += (PixelNoise.Value((int)Math.Round(across) + 40, (int)Math.Floor(along / 3.5f) + 40, 228) - 0.5f) * 1.1f;
                            float patch = Math.Abs(Math.Abs(across) - most * 0.55f) + 0.35f * Math.Abs(along + 1) + (Drift(x * 0.6f, y * 0.6f, 223) - 0.5f) * 2;
                            if (patch < 1.1f) cell.Tone -= 1;
                            if (PixelNoise.Value(x, y, 224) > 0.92f) cell.Tone -= 0.9f;
                            if (n > 0.85f && along < -most * 0.2f && Drift(x * 0.5f, y * 0.5f, 225) > 0.68f && PixelNoise.Value(x, y, 226) > 0.4f) (cell.Hue, cell.Tone) = (Hue.Dust, -0.6f);
                        }
                    }
                    shell.Cells[at] = cell;
                }

            if (!Is(Trait.Rough) || part == Part.Head) return;
            // Bristles off the rim, swept toward the tail, in tufts: long ones far apart and short ones between.
            for (int y = 1; y < S - 1; y++)
                for (int x = 1; x < S - 1; x++)
                {
                    int at = y * S + x;
                    if (!solid[at] || deep[at] > 1.05f) continue;
                    float roll = PixelNoise.Value(x, y, part == Part.Abdomen ? 231 : 232);
                    if (roll > (banded ? 0.4f : 0.3f)) continue;
                    float ox = x - midX, oy = y - midY, far = Math.Max(1, (float)Math.Sqrt(ox * ox + oy * oy));
                    float along = (ox * ax_ + oy * ay_) / far;
                    // None where the body goes on into the next part.
                    if (along > 0.62f || !banded && along < -0.5f) continue;
                    ox = ox / far - ax_ * 0.55f;
                    oy = oy / far - ay_ * 0.55f + 0.1f;
                    float norm = (float)Math.Sqrt(ox * ox + oy * oy), length = roll < 0.1f ? 4.4f + 12 * roll : roll < 0.22f ? 3 : 1.7f;
                    shell.Bristles.Add(new Bristle { X = x, Y = y, ToX = x + ox / norm * length, ToY = y + oy / norm * length, Part = part });
                }
        }

        // The eyes, small and sunk under a hard brow.
        static void Face(Shell shell, Frame frame)
        {
            foreach (var (ex, ey) in frame.Eyes)
                for (int oy = -2; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        ref var cell = ref shell.Cells[(ey + oy) * 64 + ex + ox];
                        if (cell.Hue == Hue.None) continue;
                        cell.Hue = Hue.Brown;
                        cell.Tone = oy == -2 ? 1.1f : ox == 0 || oy == 0 ? -2.6f : -1.6f;
                        if (ox == 0 && oy == 0) cell.Hue = Hue.Eye;
                    }
        }

        // ---- One frame. ----

        // The body, legs and jaws where the pose has them, over what the picture left on the canvas; parts gets the part
        // each pixel belongs to, for the sand line.
        static void Armoured(PixelImage canvas, Part[,] parts, BossView view, ViewData data, Pose p, int phase, float stretch, int ground, int down, Func<Part, (int X, int Y)> offset, Func<int, int, (int X, int Y)> bend)
        {
            var shell = ShellOf(view, data);
            var frame = FrameOf(view);
            var into = cells ??= new Cell[Width * Height];
            Array.Clear(into, 0, into.Length);
            bool behind = data.AheadY < -0.3f, side = Math.Abs(data.AheadY) <= 0.3f;
            // Which part stands nearer the viewer.
            float Rank(Part part) => part switch
            {
                Part.Head => behind ? 0.5f : side ? 5 : 8,
                Part.Thorax => behind ? 3 : side ? 2 : 4,
                Part.Abdomen => behind ? 6 : 0,
                _ => 0,
            };
            float turned = p.More == null ? 0 : p.More[Roll] * (float)Math.PI / 180 * (0.4f + 0.6f * Math.Abs(data.AheadY)), cos = (float)Math.Cos(turned), sin = (float)Math.Sin(turned);
            (float X, float Y) At(float x, float y)
            {
                // Fallen over to one side: turned about where its belly lies.
                if (turned != 0) (x, y) = (data.MiddleX + (x - data.MiddleX) * cos - (y - RollsAbout) * sin, RollsAbout + (x - data.MiddleX) * sin + (y - RollsAbout) * cos);
                return (x + Margin, ground - (ground - (y + Headroom)) * stretch);
            }

            // The neck and waist under the plates, so that nothing shows through where they part.
            {
                var head = offset(Part.Head);
                var tail = offset(Part.Abdomen);
                float hx = 0, hy = 0, tx = 0, ty = 0;
                int hn = 0, tn = 0;
                for (int i = 0; i < shell.Cells.Length; i++)
                {
                    if (shell.Cells[i].Hue == Hue.None) continue;
                    if (shell.Cells[i].Part == Part.Head) (hx, hy, hn) = (hx + i % 64, hy + i / 64, hn + 1);
                    if (shell.Cells[i].Part == Part.Abdomen) (tx, ty, tn) = (tx + i % 64, ty + i / 64, tn + 1);
                }
                if (hn > 0 && tn > 0)
                {
                    var a = At(tx / tn + tail.X, ty / tn + tail.Y - (p.More == null ? 0 : (p.More[TailUp] < 0 ? 0.9f : 0.35f) * p.More[TailUp]));
                    var b = At(hx / hn + head.X, hy / hn + head.Y);
                    Tube(into, a.X, a.Y, -2, b.X, b.Y, -2, 6, 4.2f, -0.9f, Hue.Brown, Part.Thorax, 0);
                }
            }

            for (int i = 0; i < frame.Legs.Length; i++)
            {
                if (p.More == null) Limb(into, frame.Legs[i], data, p, offset, bend, At, side);
                else Stepped(into, frame.Legs, i, data, p, down, offset, bend, At);
            }

            // The body itself.
            float swellX = 0, swellY = 0;
            int swellN = 0;
            for (int i = 0; i < shell.Cells.Length; i++)
                if (shell.Cells[i].Hue != Hue.None && shell.Cells[i].Part == Part.Abdomen) (swellX, swellY, swellN) = (swellX + i % 64, swellY + i / 64, swellN + 1);
            if (swellN > 0) (swellX, swellY) = (swellX / swellN, swellY / swellN);
            (float X, float Y) Placed(float x, float y, Part part)
            {
                var (dx, dy) = part == Part.Thorax ? bend((int)Math.Round(x), (int)Math.Round(y)) : offset(part);
                if (part == Part.Abdomen && p.Swell != 0) (x, y) = (swellX + (x - swellX) * (1 + p.Swell), swellY + (y - swellY) * (1 + p.Swell));
                // The tail end of it raised on its own, ring after ring.
                if (part == Part.Abdomen && p.More != null && p.More[TailUp] != 0) y -= p.More[TailUp] * HindShare(shell, data, x, y);
                return At(x + dx, y + dy);
            }
            void Put(int x, int y, in Cell cell)
            {
                if (x < 1 || y < 1 || x >= Width - 1 || y >= Height - 1) return;
                ref var old = ref into[y * Width + x];
                if (old.Hue == Hue.None || cell.Z >= old.Z) old = cell;
            }
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    var cell = shell.Cells[y * 64 + x];
                    if (cell.Hue == Hue.None) continue;
                    cell.Z += Rank(cell.Part);
                    var (px, py) = Placed(x, y, cell.Part);
                    int cx = R(px), cy = R(py);
                    Put(cx, cy, cell);
                    // Swollen or stretched, a pixel fills in beside and under itself; so does the bent thorax.
                    var under = cell;
                    under.Z -= 0.6f;
                    if (under.Hue == Hue.Eye) (under.Hue, under.Tone) = (Hue.Brown, -2);
                    if (stretch > 1.005f || cell.Part == Part.Thorax || cell.Part == Part.Abdomen && (p.Swell > 0.02f || p.More != null)) Put(cx, cy + 1, under);
                    if (cell.Part == Part.Abdomen && p.Swell > 0.02f || turned != 0) Put(cx + 1, cy, under);
                    if (turned != 0) Put(cx, cy + 1, under);
                }

            Horned(into, frame.JawA, Part.JawA, data, p, phase, behind, offset, At);
            Horned(into, frame.JawB, Part.JawB, data, p, phase, behind, offset, At);

            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++) (canvas[x, y], parts[x, y]) = (default, Part.None);
            Lit(canvas, parts, into);

            // Hair last, thin and without a line round it. Deep in the sand there is none to see.
            if (!Is(Trait.Rough) || p.Sink > 14) return;
            foreach (var hair in shell.Bristles)
            {
                var (ax, ay) = Placed(hair.X, hair.Y, hair.Part);
                Hair(canvas, parts, into, ax, ay, ax + hair.ToX - hair.X, ay + hair.ToY - hair.Y, hair.Part, false);
            }
            var brow = offset(Part.Head);
            foreach (var (fx, fy, tx, ty) in frame.Feelers)
            {
                var a = At(fx + brow.X, fy + brow.Y);
                Hair(canvas, parts, into, a.X, a.Y, a.X + tx - fx, a.Y + ty - fy, Part.Head, true);
            }
        }

        static void Hair(PixelImage canvas, Part[,] parts, Cell[] into, float ax, float ay, float bx, float by, Part part, bool club)
        {
            float length = (float)Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            int steps = Math.Max(1, (int)Math.Ceiling(length * 1.2f)), lastX = int.MinValue, lastY = 0;
            for (int i = 1; i <= steps; i++)
            {
                float u = i / (float)steps;
                // Bent a little under its own weight.
                int x = R(ax + (bx - ax) * u), y = R(ay + (by - ay) * u + 0.7f * u * u);
                if (x == lastX && y == lastY || !canvas.Inside(x, y)) continue;
                (lastX, lastY) = (x, y);
                if (into[y * Width + x].Hue != Hue.None) continue;
                canvas[x, y] = club && u > 0.82f ? GoldRamp[4] : u < 0.35f ? BrownRamp[1] : u < 0.75f ? BrownRamp[2] : BrownRamp[4];
                parts[x, y] = part;
            }
        }

        // One leg: a stout thigh, a knee that stands out, a shin half as thick and a hooked claw. The hip stays with the
        // body and the foot goes with the step.
        static void Limb(Cell[] into, in Leg leg, ViewData data, Pose p, Func<Part, (int X, int Y)> offset, Func<int, int, (int X, int Y)> bend, Func<float, float, (float X, float Y)> at, bool side)
        {
            var step = offset(leg.Side);
            var root = bend((int)leg.HipX, (int)leg.HipY);
            var (hx, hy) = at(leg.HipX + root.X, leg.HipY + root.Y);
            var (kx, ky) = at(leg.KneeX + root.X * 0.45f + step.X * 0.55f, leg.KneeY + root.Y * 0.45f + step.Y * 0.55f);
            var (fx, fy) = at(leg.FootX + step.X, leg.FootY + step.Y);
            LimbOf(into, leg.Side, leg.Far, data, hx, hy, kx, ky, fx, fy);
        }

        static void LimbOf(Cell[] into, Part part, bool far, ViewData data, float hx, float hy, float kx, float ky, float fx, float fy)
        {
            float z = far ? -5 : 1.5f, tone = far ? -1.3f : -0.5f;
            Tube(into, hx, hy, z, kx, ky, z + 1, 1.8f, 1.25f, tone, Hue.Brown, part, 0.5f);
            float tx = fx - kx, ty = fy - ky;
            float ax = kx + tx * 0.62f, ay = ky + ty * 0.62f;
            Tube(into, kx, ky, z + 1, ax, ay, z, 1.1f, 0.75f, tone + 0.35f, Hue.Brown, part, 0);
            Tube(into, ax, ay, z, fx, fy, z - 0.5f, 0.75f, 0.45f, tone + 0.6f, Hue.Horn, part, 0);
            // The knee.
            Tube(into, kx, ky, z + 1.4f, kx + 0.1f, ky + 0.1f, z + 1.4f, 1.3f, 1.3f, tone + 0.7f, Hue.Horn, part, 0);
            if (Is(Trait.Rough) && !far)
            {
                // Spurs behind the shin, for raking sand.
                float length = Math.Max(1, (float)Math.Sqrt(tx * tx + ty * ty)), nx = -ty / length, ny = tx / length;
                float back = nx * data.AheadX + ny * data.AheadY > 0 ? -1 : 1;
                Tube(into, kx + tx * 0.38f, ky + ty * 0.38f, z, kx + tx * 0.5f + nx * back * 1.7f, ky + ty * 0.5f + ny * back * 1.7f, z, 0.55f, 0.4f, tone + 0.6f, Hue.Horn, part, 0);
            }
        }

        // ---- What its own motions move beside the rest (Pose.More). Side A is its left, as it is drawn, and B its right; the
        // pairs are counted from the head. For each leg: the foot ahead, out from the body and up (pixels), and how far it is
        // folded under (0 to 1, the knee up and the claw in). Then the head and the tail to its right, the tail end of the
        // abdomen raised, the body rolled over (degrees), each jaw hanging, and the claws set over the edge of the hollow. ----

        const int SideA = 0, SideB = 1, Fore = 0, Mid = 1, Hind = 2;
        const int HeadAside = 24, TailAside = 25, TailUp = 26, Roll = 27, HangA = 28, HangB = 29, Grips = 30, Extras = 31;
        // How much of a way across the body shows, seen from its side; and the height it rolls about (pixels of its picture).
        const float Flat = 0.55f, RollsAbout = 38;

        // How far towards the tail end of the abdomen this lies, 0 where it joins the thorax.
        static float HindShare(Shell shell, ViewData data, float x, float y)
        {
            if (shell.TailTo <= shell.TailFrom)
            {
                (shell.TailFrom, shell.TailTo) = (float.MaxValue, float.MinValue);
                for (int i = 0; i < shell.Cells.Length; i++)
                {
                    if (shell.Cells[i].Hue == Hue.None || shell.Cells[i].Part != Part.Abdomen) continue;
                    float at = -(i % 64 * data.AheadX + i / 64 * data.AheadY);
                    (shell.TailFrom, shell.TailTo) = (Math.Min(shell.TailFrom, at), Math.Max(shell.TailTo, at));
                }
            }
            float u = Math.Max(0, Math.Min(1, (-(x * data.AheadX + y * data.AheadY) - shell.TailFrom) / Math.Max(1, shell.TailTo - shell.TailFrom)));
            return u * (0.4f + 0.6f * u);
        }

        // A leg that goes its own way: stepped, reached out, lifted or folded, each by itself.
        static void Stepped(Cell[] into, Leg[] legs, int index, ViewData data, Pose p, int down, Func<Part, (int X, int Y)> offset, Func<int, int, (int X, int Y)> bend, Func<float, float, (float X, float Y)> at)
        {
            var leg = legs[index];
            // Which of its side's three it is, counted from the head.
            int pair = 0;
            foreach (var other in legs)
                if (other.Side == leg.Side && other.HipX * data.AheadX + other.HipY * data.AheadY > leg.HipX * data.AheadX + leg.HipY * data.AheadY + 0.01f) pair++;
            int first = ((leg.Side == Part.LegA ? SideA : SideB) * 3 + pair) * 4;
            float ahead = p.More[first], outward = p.More[first + 1], raised = p.More[first + 2], fold = p.More[first + 3];
            bool grips = p.More[Grips] > pair + 0.5f;
            float side = leg.Side == Part.LegA ? -1 : 1, ox = -data.AheadY * side, oy = data.AheadX * Flat * side;
            var step = offset(leg.Side);
            var root = bend((int)leg.HipX, (int)leg.HipY);
            float sx = data.AheadX * ahead + ox * outward, sy = data.AheadY * Flat * ahead + oy * outward - raised;
            float hx = leg.HipX + root.X, hy = leg.HipY + root.Y;
            float fx = leg.FootX + step.X + sx, fy = leg.FootY + step.Y + sy - (grips ? down : 0);
            // The knee stands out between them, and up as the foot is drawn in under it.
            float kx = leg.KneeX + root.X * 0.45f + step.X * 0.55f + sx * 0.5f + ox * 2 * fold, ky = leg.KneeY + root.Y * 0.45f + step.Y * 0.55f + sy * 0.5f - (grips ? down * 0.2f : 0) - 3 * fold;
            // Out of the sand over the edge of the hollow: nothing of it is seen deeper than the sand.
            float shows = Ground - Math.Min(p.Sink, RiseOf(p)) - down;
            if (grips && hy > shows)
            {
                fy = Math.Max(shows - 10, Math.Min(shows + 10, fy));
                (hy, kx, ky) = (shows, (hx + fx) / 2, Math.Min(shows, fy) - 4);
            }
            (fx, fy) = (fx + (hx * 0.4f + kx * 0.6f - fx) * fold * 0.85f, fy + (Math.Max(hy, ky) + 3 - fy) * fold * 0.85f);
            var (ax, ay) = at(hx, hy);
            var (bx, by) = at(kx, ky);
            var (cx, cy) = at(fx, fy);
            LimbOf(into, grips ? Part.Claw : leg.Side, leg.Far, data, ax, ay, bx, by, cx, cy);
        }

        // One jaw: a sickle from its root in the head, thick there and dark, amber and thin at the tip, with teeth of three
        // sizes along the inside.
        static void Horned(Cell[] into, in Sickle jaw, Part part, ViewData data, Pose p, int phase, bool behind, Func<Part, (int X, int Y)> offset, Func<float, float, (float X, float Y)> at)
        {
            bool first = part == Part.JawA;
            float wx = first ? data.AwayAX : data.AwayBX, wy = first ? data.AwayAY : data.AwayBY, spread = p.Open / 40f * 9;
            var (dx, dy) = offset(part);
            var own = jaw;
            // Hanging from its root with no strength in it: seen from the side it has the furthest to fall. Below 0 the tip is held up.
            float hangs = p.More == null ? 0 : p.More[first ? HangA : HangB];
            hangs *= hangs > 0 ? 1 - 0.6f * Math.Abs(data.AheadY) : 1 + (data.AheadY > 0 ? 1.2f : 0.7f) * data.AheadY;
            (float X, float Y) Along(float u)
            {
                float v = 1 - u, push = spread * u * u;
                return at(own.RootX * v * v + 2 * own.BendX * u * v + own.TipX * u * u + dx + wx * push, own.RootY * v * v + 2 * own.BendY * u * v + own.TipY * u * u + dy + wy * push + hangs * u);
            }
            float Deep(float t) => behind ? -1.5f : 3 + 10 * Math.Min(1, t * 4.5f);
            const int Pieces = 14;
            // Teeth first, so the blade lies over their roots.
            if (Is(Trait.Rough))
                foreach (var (u, size) in new[] { (0.38f, 1f), (0.57f, 1.9f), (0.74f, 0.6f) })
                {
                    var a = Along(u);
                    var b = Along(u + 0.04f);
                    float tx = b.X - a.X, ty = b.Y - a.Y, length = Math.Max(0.01f, (float)Math.Sqrt(tx * tx + ty * ty));
                    tx /= length;
                    ty /= length;
                    // Inward: toward the hollow of the curve.
                    float nx = -ty, ny = tx;
                    var mid = Along(0.02f);
                    var end = Along(1);
                    if (nx * ((mid.X + end.X) / 2 - a.X) + ny * ((mid.Y + end.Y) / 2 - a.Y) < 0) (nx, ny) = (-nx, -ny);
                    float out_ = own.Wide * (1 - 0.7f * u) + size;
                    Tube(into, a.X, a.Y, Deep(u) - 0.5f, a.X + nx * out_ + tx * size * 0.4f, a.Y + ny * out_ + ty * size * 0.4f, Deep(u) - 0.5f, 1.3f, 0.5f, 0.5f, Hue.Horn, part, 0);
                }
            for (int i = 0; i < Pieces; i++)
            {
                float u = i / (float)Pieces, v = (i + 1) / (float)Pieces;
                var a = Along(u);
                var b = Along(v);
                float Thick(float t) => t < 0.12f ? own.Wide * (0.85f + 1.2f * t) : own.Wide * (1 - 0.8f * (t - 0.12f) / 0.88f);
                Tube(into, a.X, a.Y, Deep(u), b.X, b.Y, Deep(v), Thick(u), Thick(v), -1.3f + 2.3f * u, Hue.Horn, part, 0.8f, phase >= 3 && u > 0.45f ? 0.5f : 0);
            }
        }

        // A round length from a to b, so thick at each end, with a line of shine down the lit side.
        static void Tube(Cell[] into, float ax, float ay, float az, float bx, float by, float bz, float from, float to, float tone, Hue hue, Part part, float shine, float stain = 0)
        {
            float dx = bx - ax, dy = by - ay, square = Math.Max(0.0001f, dx * dx + dy * dy), most = Math.Max(from, to) + 1;
            for (int y = Math.Max(1, (int)Math.Floor(Math.Min(ay, by) - most)); y <= Math.Min(Height - 2, (int)Math.Ceiling(Math.Max(ay, by) + most)); y++)
                for (int x = Math.Max(1, (int)Math.Floor(Math.Min(ax, bx) - most)); x <= Math.Min(Width - 2, (int)Math.Ceiling(Math.Max(ax, bx) + most)); x++)
                {
                    float u = Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / square));
                    float radius = Math.Max(0.55f, from + (to - from) * u), ox = (x - ax - dx * u) / radius, oy = (y - ay - dy * u) / radius, off = ox * ox + oy * oy;
                    if (off > 1) continue;
                    float n = (float)Math.Sqrt(1 - off), z = az + (bz - az) * u + radius * n;
                    ref var old = ref into[y * Width + x];
                    if (old.Hue != Hue.None && old.Z > z) continue;
                    old = new Cell { Z = z, X = ox, Y = oy, N = Math.Max(0.2f, n), Tone = tone, Hue = hue, Part = part, Stain = stain };
                    float glance = ox * -0.62f + oy * -0.78f;
                    if (shine > 0 && radius > 1.1f && glance > 0.25f && glance < 0.75f && Is(Trait.Grain)) old.Gleam = shine;
                }
        }

        static void Lit(PixelImage canvas, Part[,] parts, Cell[] into)
        {
            const float lx = -0.5f, ly = -0.64f, lz = 0.58f;
            bool Body(Part part) => part == Part.Abdomen || part == Part.Thorax || part == Part.Head;
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int at = y * Width + x;
                    var cell = into[at];
                    if (cell.Hue == Hue.None)
                    {
                        int beside = into[at - 1].Hue != Hue.None ? at - 1 : into[at + 1].Hue != Hue.None ? at + 1 : into[at - Width].Hue != Hue.None ? at - Width : into[at + Width].Hue != Hue.None ? at + Width : -1;
                        if (beside >= 0) (canvas[x, y], parts[x, y]) = (ShellInk, into[beside].Part);
                        continue;
                    }
                    parts[x, y] = cell.Part;
                    if (cell.Hue == Hue.Eye)
                    {
                        canvas[x, y] = EyeFire;
                        continue;
                    }
                    float gap = 0;
                    void Beside(int other)
                    {
                        if (into[other].Hue == Hue.None || into[other].Part == cell.Part) return;
                        // Head, thorax and abdomen are one body.
                        float step = into[other].Z - cell.Z;
                        gap = Math.Max(gap, Is(Trait.Joined) && Body(cell.Part) && Body(into[other].Part) ? Math.Min(4, step * 0.6f) : step);
                    }
                    Beside(at - 1);
                    Beside(at + 1);
                    Beside(at - Width);
                    Beside(at + Width);
                    if (gap > (Is(Trait.Joined) ? 6 : 0.6f))
                    {
                        canvas[x, y] = ShellInk;
                        continue;
                    }
                    float light = cell.X * lx + cell.Y * ly + cell.N * lz;
                    float level = 1.7f + 3.4f * Math.Max(-0.25f, light);
                    if (Is(Trait.Light))
                    {
                        float shade = 0;
                        for (int step = 2; step <= 8; step++)
                        {
                            int sx = R(x + lx * step), sy = R(y + ly * step);
                            if (sx < 0 || sy < 0) break;
                            ref var other = ref into[sy * Width + sx];
                            if (other.Hue == Hue.None || other.Part == cell.Part) continue;
                            float above = other.Z - (cell.Z + lz * step);
                            if (above > 0.3f) shade = Math.Max(shade, 1 - (step - 2) / 11f);
                        }
                        level -= shade * 1.3f;
                    }
                    if (gap > 0.6f) level -= Math.Min(2.2f, 0.6f + 0.4f * gap);
                    level = Math.Min(5.8f, level + cell.Tone) + cell.Gleam;
                    // Light thrown up off the sand: its belly is never quite black.
                    if (Is(Trait.Light) && cell.Hue != Hue.Horn) level = Math.Max(level, cell.Y > 0.45f && cell.Tone > -2.2f ? 1.5f + 0.9f * cell.Y : 1);
                    var ramp = cell.Hue == Hue.Brown ? BrownRamp : cell.Hue == Hue.Horn ? HornRamp : GoldRamp;
                    var color = ramp[Math.Max(0, Math.Min(ramp.Length - 1, (int)Math.Round(level)))];
                    if (cell.Hue == Hue.Dust) color = color.Mix(SandMain, 0.55f);
                    if (cell.Stain > 0) color = color.Mix(Blood, cell.Stain);
                    canvas[x, y] = color;
                }
        }
    }
}

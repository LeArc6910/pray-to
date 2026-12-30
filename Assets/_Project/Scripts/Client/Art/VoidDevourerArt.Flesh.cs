using System;

namespace Game.Client
{
    // How the whale's flesh is laid and lit (the look trial, Docs/Bosses.md). Its body is one sheet of skin drawn over its
    // spine, swelling where there is a brow, a jaw or a shoulder under it, and its fins and flukes grow out of that skin.
    // Nothing is coloured while it is laid: each pixel only keeps which way it faces and where on the whale it lies. Only
    // when the whole of it is there is it lit, once, as one body (Lit), and its wrinkles, scars and wet back come out of
    // one map of its hide (VoidDevourerArt.Leather.cs).
    static partial class VoidDevourerArt
    {
        // The four parts of the look, each of which can be left out to be seen by itself. With none it is the whale it was.
        [Flags]
        public enum Trait { None = 0, OneBody = 1, Light = 2, Shape = 4, Leather = 8, All = 15 }
        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        // What lies at a pixel: the way it faces (in the world), how far along the whale or the fin, how far round it from
        // the top (radians; round a fin from its trailing edge).
        struct Fleck
        {
            public float X, Y, Z, L, A;
        }

        // A corner of the sheet: where it is, where it shows (pixels), how near.
        struct Knot
        {
            public V3 At, Out;
            public float X, Y, D, L, A;
        }

        static readonly V3[] Ends = new V3[Girth], Taut = new V3[RingsMost];
        static readonly Fleck[] Flecks = new Fleck[Size * Size];
        const int Girth = 49, RingsMost = 72;
        static readonly Knot[] Knots = new Knot[Girth * RingsMost];
        static readonly float[] RoundCos = Turns(true), RoundSin = Turns(false);
        // The part of the picture drawn into.
        static int _left, _right, _top, _bottom;

        static float[] Turns(bool cos)
        {
            var all = new float[Girth];
            for (int j = 0; j < Girth; j++) all[j] = (float)(cos ? Math.Cos(j * 2 * Math.PI / (Girth - 1)) : Math.Sin(j * 2 * Math.PI / (Girth - 1)));
            return all;
        }

        // ---- Its outline ----

        // Along it from the nose: how far its back, its belly and its sides stand from the spine, against a round slice.
        static readonly float[] StandAt = { -3.4f, -2.9f, -2.4f, -1.8f, -1.1f, -0.5f, 0.1f, 0.6f, 1.2f, 2.1f, 3.1f, 4.2f, 5.1f, 5.7f, 6.15f, 6.7f, 7.5f, 8.4f, 9.3f, 9.8f };
        static readonly float[] BackStands = { 0.80f, 0.80f, 0.72f, 0.70f, 0.74f, 0.84f, 0.98f, 0.98f, 0.97f, 1.03f, 1.05f, 1.0f, 0.98f, 1.05f, 1.17f, 1.04f, 1.12f, 1.25f, 1.3f, 1.3f };
        static readonly float[] BellyStands = { 1.0f, 1.04f, 1.12f, 1.17f, 1.18f, 1.13f, 1.05f, 0.98f, 0.95f, 0.98f, 0.95f, 0.9f, 0.86f, 0.86f, 0.87f, 0.9f, 1.0f, 1.18f, 1.2f, 1.2f };
        static readonly float[] SidesStand = { 0.78f, 0.78f, 0.82f, 0.88f, 0.94f, 1.0f, 1.03f, 1.02f, 1.0f, 1.03f, 1.02f, 0.98f, 0.93f, 0.91f, 0.89f, 0.86f, 0.8f, 0.74f, 0.8f, 0.8f };

        // A muscle or a bone under its skin: where along it and how high round it (-1 the belly, 1 the back), how far it
        // reaches each way, how much it stands out.
        readonly struct Swelling
        {
            public readonly float L, Up, Long, High, Out;
            public Swelling(float l, float up, float longs, float high, float stands) { L = l; Up = up; Long = 1 / longs; High = 1 / high; Out = stands; }
        }

        static readonly Swelling[] Swellings =
        {
            // The brow over its eye and the hollow the eye lies in, the bone running from the brow to the nose.
            new Swelling(0.15f, 0.47f, 0.62f, 0.13f, 0.12f), new Swelling(0.36f, 0.22f, 0.34f, 0.12f, -0.09f), new Swelling(-1.2f, 0.42f, 1.1f, 0.14f, 0.07f),
            // The corner of its jaw and the muscle behind it, the groove of its neck.
            new Swelling(0.35f, -0.2f, 0.5f, 0.24f, 0.10f), new Swelling(1.05f, -0.1f, 0.28f, 0.5f, -0.06f),
            // Its shoulder, over the root of its fin, and the blade behind it.
            new Swelling(2.2f, -0.12f, 0.75f, 0.32f, 0.12f), new Swelling(3.3f, 0.35f, 1f, 0.25f, 0.05f), new Swelling(3.5f, -0.3f, 0.5f, 0.3f, -0.05f),
            // The long muscles of its tail, over and under its flank.
            new Swelling(5.6f, 0.45f, 1.9f, 0.26f, 0.07f), new Swelling(5.8f, -0.02f, 2f, 0.14f, -0.05f), new Swelling(5.9f, -0.45f, 1.8f, 0.25f, 0.06f),
        };

        // Of each slice of the spine and each way round it: how much further out its skin is than on a round body.
        static readonly float[] StandsUp = new float[SpineLong * Girth], StandsAside = new float[SpineLong * Girth];
        static readonly bool Stood = StandsMade();

        static bool StandsMade()
        {
            for (int i = 0; i < SpineLong; i++)
                for (int j = 0; j < Girth; j++)
                    Stand(SpineFrom + i * SpineStep, RoundCos[j], RoundSin[j], out StandsUp[i * Girth + j], out StandsAside[i * Girth + j]);
            return true;
        }

        // Read off a row of it as a smooth curve through its points.
        static float Curve(float[] at, float[] of, float l)
        {
            int n = at.Length;
            if (l <= at[0]) return of[0];
            if (l >= at[n - 1]) return of[n - 1];
            int i = 1;
            while (at[i] < l) i++;
            float wide = at[i] - at[i - 1], t = (l - at[i - 1]) / wide;
            float a = i > 1 ? (of[i] - of[i - 2]) / (at[i] - at[i - 2]) * wide : 0, b = i < n - 1 ? (of[i + 1] - of[i - 1]) / (at[i + 1] - at[i - 1]) * wide : 0;
            float t2 = t * t, t3 = t2 * t;
            return of[i - 1] * (2 * t3 - 3 * t2 + 1) + a * (t3 - 2 * t2 + t) + of[i] * (3 * t2 - 2 * t3) + b * (t3 - t2);
        }

        // Where its skin is for so far along it and so far round it (up 1 its back, side 1 its left), in the thickness there.
        static void Stand(float l, float up, float side, out float high, out float wide)
        {
            float swell = 1;
            foreach (var s in Swellings)
            {
                float dl = (l - s.L) * s.Long, du = (up - s.Up) * s.High, far = dl * dl + du * du;
                if (far < 6) swell += s.Out * MathF.Exp(-far);
            }
            high = up * swell * (up > 0 ? Curve(StandAt, BackStands, l) : Curve(StandAt, BellyStands, l));
            wide = side * swell * Curve(StandAt, SidesStand, l);
        }

        // ---- Laying it ----

        static void Tie(ref Knot k, V3 at, V3 off, float l, float a)
        {
            k.At = at + off;
            Where(at, off, out k.X, out k.Y, out k.D);
            k.L = l;
            k.A = a;
        }

        // The sheet between the knots laid out: so many rows from its front to its back and so many round it, each seen only
        // from outside. Where it lies less than `melt` over the flesh already there the two run into each other.
        static void Sheet(int rows, int around, bool closed, Kind kind, float melt = 0, float melts = 1)
        {
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < around; j++)
                {
                    int at = i * Girth + j;
                    var along = Knots[Math.Min(i + 1, rows - 1) * Girth + j].At - Knots[Math.Max(i - 1, 0) * Girth + j].At;
                    int next = j + 1 < around ? j + 1 : closed ? 1 : j, before = j > 0 ? j - 1 : closed ? around - 2 : j;
                    var round = Knots[i * Girth + next].At - Knots[i * Girth + before].At;
                    Knots[at].Out = along.Cross(round).Unit;
                }
            for (int i = 0; i + 1 < rows; i++)
            {
                float soft = melt <= 0 ? 0 : melt * MathF.Max(0, 1 - i / (rows * melts));
                for (int j = 0; j + 1 < around; j++)
                {
                    int at = i * Girth + j;
                    Corners(ref Knots[at], ref Knots[at + Girth], ref Knots[at + 1], kind, soft);
                    Corners(ref Knots[at + Girth], ref Knots[at + Girth + 1], ref Knots[at + 1], kind, soft);
                }
            }
        }

        static void Corners(ref Knot a, ref Knot b, ref Knot c, Kind kind, float melt)
        {
            float bx = b.X - a.X, by = b.Y - a.Y, cx = c.X - a.X, cy = c.Y - a.Y, area = bx * cy - by * cx;
            if (area > -1e-4f) return;
            int x0 = Math.Max(2, (int)(MathF.Min(a.X, MathF.Min(b.X, c.X)) + 0.5f)), x1 = Math.Min(Size - 3, (int)(MathF.Max(a.X, MathF.Max(b.X, c.X)) + 0.5f));
            int y0 = Math.Max(2, (int)(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) + 0.5f)), y1 = Math.Min(Size - 3, (int)(MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) + 0.5f));
            if (x1 < x0 || y1 < y0) return;
            if (x0 < _left) _left = x0;
            if (x1 > _right) _right = x1;
            if (y0 < _top) _top = y0;
            if (y1 > _bottom) _bottom = y1;
            float per = 1 / area, vx = cy * per, vy = -cx * per, wx = -by * per, wy = bx * per;
            for (int y = y0; y <= y1; y++)
            {
                float py = y + 0.5f - a.Y, px = x0 + 0.5f - a.X, v = px * vx + py * vy, w = px * wx + py * wy;
                int i = y * Size + x0;
                for (int x = x0; x <= x1; x++, i++, v += vx, w += wx)
                {
                    float u = 1 - v - w;
                    if (u < -1e-4f || v < -1e-4f || w < -1e-4f) continue;
                    float depth = a.D * u + b.D * v + c.D * w, was = Near[i];
                    if (depth <= was - melt) continue;
                    ref var f = ref Flecks[i];
                    float nx = a.Out.X * u + b.Out.X * v + c.Out.X * w, ny = a.Out.Y * u + b.Out.Y * v + c.Out.Y * w, nz = a.Out.Z * u + b.Out.Z * v + c.Out.Z * w;
                    if (melt > 0 && depth < was + melt)
                    {
                        float h = 0.5f + 0.5f * (depth - was) / melt, g = 1 - h;
                        Near[i] = was * g + depth * h + melt * h * g;
                        f.X = f.X * g + nx * h; f.Y = f.Y * g + ny * h; f.Z = f.Z * g + nz * h;
                        if (h < 0.5f) continue;
                        What[i] = kind;
                        f.L = a.L * u + b.L * v + c.L * w;
                        f.A = a.A * u + b.A * v + c.A * w;
                        continue;
                    }
                    Near[i] = depth;
                    What[i] = kind;
                    f.X = nx; f.Y = ny; f.Z = nz;
                    f.L = a.L * u + b.L * v + c.L * w;
                    f.A = a.A * u + b.A * v + c.A * w;
                }
            }
        }

        static void DrawFlesh(in WhalePose p, PixelImage image)
        {
            Array.Fill(Near, float.MinValue);
            Array.Clear(What, 0, What.Length);
            (_left, _right, _top, _bottom) = (Size, 0, Size, 0);
            float open = Math.Clamp(p.Mouth, 0, 1);
            LaySpine(p);
            bool gapes = open > 0.02f;
            Trunk(gapes ? SpineHead + 1 : 3);
            if (gapes) Jaws(p, open);
            float melt = Is(Trait.OneBody) ? 0.55f : 0;
            FinGrown(p, -1, melt, p.NoLeftFin);
            FinGrown(p, 1, melt, p.NoRightFin);
            if (p.NoTail) TailTorn();
            else FlukesGrown(p, melt * 0.6f);
            if (gapes) FangsGrown(p, open);
            Lit(p);
            LightsOn(p);
            Edged(p, image);
        }

        const int NoseCap = 4;

        // Its body from so far along its spine to its flukes, its nose closed off round if it starts there.
        static void Trunk(int first)
        {
            int row = 0;
            bool shaped = Is(Trait.Shape), nose = first < SpineHead;
            for (int k = nose ? -NoseCap : 0; ; k++)
            {
                int i = Math.Min(first + Math.Max(0, k) * 2, SpineLong - 4);
                ref var s = ref Spine[i];
                float r = s.R, l = s.L;
                var at = s.At;
                if (k < 0)
                {
                    float turn = -k / (float)NoseCap * MathF.PI * 0.5f;
                    float ahead = MathF.Sin(turn) * 0.42f;
                    at = at - s.Back * ahead;
                    l -= ahead;
                    r *= MathF.Max(0.02f, MathF.Cos(turn));
                }
                for (int j = 0; j < Girth; j++)
                {
                    float up = shaped ? StandsUp[i * Girth + j] : RoundCos[j], side = shaped ? StandsAside[i * Girth + j] : RoundSin[j];
                    Tie(ref Knots[row * Girth + j], at, s.Up * (up * r) + s.Side * (side * r), l, j * 2 * MathF.PI / (Girth - 1));
                }
                row++;
                if (i >= SpineLong - 4) break;
            }
            if (nose && shaped) Eased(NoseCap + 27, Girth, SliceAt(Corner).Back * -1, false);
            Sheet(row, Girth, true, Kind.Back);
        }

        static void Skinned(float l, float up, float side, out float high, out float wide)
        {
            if (Is(Trait.Shape)) Stand(l, up, side, out high, out wide);
            else (high, wide) = (up, side);
        }

        // The mouth thrown open: each jaw a shell of its own, vaulted inside, the gullet between them and a web of skin
        // stretched at each corner.
        static void Jaws(in WhalePose p, float open)
        {
            float up = open * UpperSwing, down = open * LowerSwing;
            Shell(p, true, up, 0, 1);
            if (p.Split > 0.02f)
            {
                Shell(p, false, -down, 0.34f * p.Split * open, 0.8f);
                Shell(p, false, -down, -0.34f * p.Split * open, 0.8f);
            }
            else Shell(p, false, -down, 0, 1);
            // The gullet.
            var hinge = SliceAt(Corner);
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 25; j++)
                {
                    float turn = j * 2 * MathF.PI / 24, r = hinge.R * MathF.Max(0.02f, i / 4f) * 0.84f;
                    Tie(ref Knots[i * Girth + j], hinge.At + hinge.Back * (0.5f * (1 - i / 4f)), hinge.Up * (MathF.Cos(turn) * r) + hinge.Side * (MathF.Sin(turn) * r), Corner, MathF.Sin(turn) * i / 4f);
                }
            Sheet(5, 25, true, Kind.Tongue);
            const float web = 0.85f;
            for (int which = -1; which <= 1; which += 2)
            {
                float yaw = p.Split > 0.02f ? 0.34f * p.Split * open * which : 0;
                for (int i = 0; i < 5; i++)
                {
                    float l = Corner - web * (1 - i / 4f) * 0.9f - 0.02f, lip = LipLine(l), aside = MathF.Sqrt(1 - lip * lip) * which;
                    Skinned(l, lip, aside, out float high, out float wide);
                    var top = Tilted(p, SliceAt(l), Corner - l, up, 0);
                    var low = Tilted(p, SliceAt(l), Corner - l, -down, yaw);
                    var a = top.Up * (high * top.R) + top.Side * (wide * 0.97f * top.R);
                    var b = low.Up * (high * low.R) + low.Side * (wide * 0.97f * low.R);
                    for (int j = 0; j < 5; j++)
                    {
                        // Hollow at its free edge, and seen from within and without.
                        float t = which > 0 ? j / 4f : 1 - j / 4f, sag = 4 * t * (1 - t) * 0.5f * (1 - i / 4f);
                        Tie(ref Knots[i * Girth + j], top.At * (1 - t) + low.At * t, a * (1 - t) + b * t + hinge.Back * sag, l, t);
                    }
                }
                Sheet(5, 5, false, Kind.Web);
                for (int i = 0; i < 5; i++) for (int j = 0; j < 2; j++) (Knots[i * Girth + j], Knots[i * Girth + 4 - j]) = (Knots[i * Girth + 4 - j], Knots[i * Girth + j]);
                Sheet(5, 5, false, Kind.Web);
            }
        }

        // How much a point of a jaw so far ahead of its hinge stays where the shut head has it, from the lip (0) to the
        // forehead or the throat (1).
        static float Held(float far, float off) => (1 + (off - 1) * Smooth(0, 0.8f, far)) * (1 - Smooth(0.7f * off, 1.6f + 1.3f * off, far));

        static void Shell(in WhalePose p, bool upper, float pitch, float yaw, float thin)
        {
            const int rows = 16 + NoseCap, outer = 29, inner = 15;
            for (int part = 0; part < 2; part++)
            {
                int row = 0;
                for (int k = -NoseCap; k < 16; k++, row++)
                {
                    float l = Math.Min(Corner, Nose + Math.Max(0, k) * 0.2f), lip = LipLine(l), ahead = 0, small = thin;
                    var s = Tilted(p, SliceAt(l), Corner - l, pitch, yaw);
                    if (k < 0)
                    {
                        float turn = -k / (float)NoseCap * MathF.PI * 0.5f;
                        ahead = MathF.Sin(turn) * 0.42f;
                        small *= MathF.Max(0.02f, MathF.Cos(turn));
                    }
                    float r = s.R * small, from = MathF.Acos(lip);
                    var whole = yaw == 0 ? SliceAt(l) : default;
                    var at = s.At - s.Back * ahead;
                    if (part == 0)
                    {
                        for (int j = 0; j < outer; j++)
                        {
                            float t = j / (outer - 1f), a = upper ? from * (2 * t - 1) : from + (2 * MathF.PI - 2 * from) * t;
                            Skinned(l, MathF.Cos(a), MathF.Sin(a), out float high, out float wide);
                            var off = s.Up * (high * r) + s.Side * (wide * r);
                            if (k < 0 || whole.R <= 0) { Tie(ref Knots[row * Girth + j], at, off, l - ahead, a); continue; }
                            // Its forehead and its throat are stretched from the rest of it to the jaw, and not broken off.
                            float cos = MathF.Cos(a), held = Held(Corner - l, upper ? (cos - lip) / (1 - lip) : (lip - cos) / (lip + 1));
                            Tie(ref Knots[row * Girth + j], at * (1 - held) + whole.At * held, off * (1 - held) + (whole.Up * (high * r) + whole.Side * (wide * r)) * held, l - ahead, a);
                        }
                    }
                    else
                    {
                        Skinned(l, lip, MathF.Sqrt(1 - lip * lip), out float high, out float wide);
                        float deep = Smooth(Nose - 0.4f, Nose + 1, l - ahead);
                        for (int j = 0; j < inner; j++)
                        {
                            float across = (upper ? 1 : -1) * (1 - 2 * j / (inner - 1f)), arch = 1 - across * across;
                            // A roof with a ridge down its middle; a floor hollow like a spoon, its tongue lying in it.
                            float off = upper ? (0.34f - 0.6f * (1 - Smooth(0, 1.1f, Corner - l))) * arch - 0.16f * MathF.Exp(-across * across * 30) : -0.52f * arch + 0.26f * MathF.Exp(-across * across * 9) * Smooth(Nose + 0.5f, Nose + 1.4f, l);
                            float held = k < 0 || whole.R <= 0 ? 0 : Held(Corner - l, 0), tall = (high + off * deep) * r, broad = across * wide * r;
                            Tie(ref Knots[row * Girth + j], at * (1 - held) + whole.At * held, (s.Up * tall + s.Side * broad) * (1 - held) + (whole.Up * tall + whole.Side * broad) * held, l - ahead, across);
                        }
                    }
                }
                if (part == 0) Eased(rows, outer, SliceAt(Corner).Back * -1, true);
                Sheet(rows, part == 0 ? outer : inner, false, part == 1 ? (upper ? Kind.Palate : Kind.Tongue) : upper ? Kind.Back : Kind.Jaw);
            }
        }

        // The skin of a jaw drawn taut from its hinge (its last row) on: where the bend had folded it back over itself it is
        // pulled ahead, and its dents are eased out. Its lips stay where they are.
        static void Eased(int rows, int around, V3 ahead, bool jaw)
        {
            for (int j = jaw ? 1 : 0; j < (jaw ? around - 1 : around); j++)
            {
                float t = j / (around - 1f), free = jaw ? Smooth(0, 0.3f, MathF.Min(t, 1 - t)) : 0, most = 0;
                for (int i = 0; i < rows; i++) Taut[i] = Knots[i * Girth + j].At;
                for (int i = rows - 2; i > NoseCap; i--)
                {
                    float lack = 0.09f - (Taut[i] - Taut[i + 1]).Dot(ahead);
                    if (lack > 0) Taut[i] += ahead * lack;
                    most = MathF.Max(most, lack);
                }
                // A shut head is eased only where it is bent.
                if (!jaw) free = Smooth(0, 0.12f, most);
                if (free <= 0) continue;
                for (int pass = 0; pass < 6; pass++)
                    for (int i = rows - 2; i > NoseCap; i--)
                        Taut[i] = Taut[i] * 0.4f + (Taut[i - 1] + Taut[i + 1]) * 0.3f;
                for (int i = NoseCap + 1; i < rows - 1; i++)
                {
                    ref var k = ref Knots[i * Girth + j];
                    var by = (Taut[i] - k.At) * (free * Smooth(NoseCap, NoseCap + 5, i));
                    k.At += by;
                    Where(by, default, out float x, out float y, out float depth);
                    Where(default, default, out float x0, out float y0, out float depth0);
                    (k.X, k.Y, k.D) = (k.X + x - x0, k.Y + y - y0, k.D + depth - depth0);
                }
            }
        }

        // A fin or a fluke: rows of rings from its root to its tip, thick and round where it leaves the body and thinning to
        // a blade. Its front edge is knuckled, its back edge torn a little by the years.
        static void Grown(V3 from, V3 root, V3 way, V3 back, V3 bend, float length, float wide, float curve, V3 trails, Kind kind, float melt, bool fluke, float until)
        {
            const int around = 17;
            int rows = until < 1 ? 7 : fluke ? 18 : 26;
            var over = back.Cross(way).Unit;
            bool shaped = Is(Trait.Shape);
            var tip = default(V3);
            for (int i = 0; i < rows; i++)
            {
                float t = i / (rows - 1f) * until, end = t > 0.86f ? MathF.Sqrt(MathF.Max(0.0004f, 1 - (t - 0.86f) * (t - 0.86f) / 0.0196f)) : 1;
                float width = wide * (0.62f + 0.75f * t - 1.32f * t * t);
                float lead = width * 0.5f, trail = lead, thick = 0.07f, ahead = 0;
                if (shaped)
                {
                    float near = MathF.Max(0, 1 - t / 0.3f);
                    near *= near;
                    if (fluke)
                    {
                        // Swept: its front edge a long bow, its back edge drawn in toward the notch between the two.
                        lead = wide * (0.32f + 0.24f * MathF.Sin(t * 2.6f)) * (1 - t * 0.66f);
                        trail = wide * (0.36f - 0.46f * t + 0.34f * MathF.Sin(t * 3.1f)) - 0.05f * MathF.Max(0, MathF.Sin(t * 23)) * t;
                        thick = 0.05f + 0.2f * (1 - t) * (1 - t);
                        ahead = (0.16f * t * t - 0.12f * t) * length;
                    }
                    else
                    {
                        // An upper arm, an elbow that stands forward, a hand swept back to its tip.
                        lead += 0.34f * near + 0.24f * MathF.Exp(-(t - 0.46f) * (t - 0.46f) * 40) + Knuckle(t) * (1 - 0.5f * t);
                        // At its very root it starts inside the flank, so that no corner of it stands out of the body.
                        lead *= 0.3f + 0.7f * Smooth(0, 0.17f, t);
                        trail += 0.62f * near - 0.1f * MathF.Exp(-(t - 0.3f) * (t - 0.3f) * 50) + 0.05f * MathF.Sin(t * 19 + 1) * Smooth(0.35f, 0.6f, t) - (t > 0.68f && t < 0.72f ? 0.12f : 0);
                        thick = 0.055f + 0.3f * (1 - t) * (1 - t) + 0.3f * near;
                    }
                    if (lead + trail < 0.06f) trail = 0.06f - lead;
                }
                var mid = way * (t * length) + bend * (curve * t * t * length + ahead) + trails * (t * t * length);
                tip = mid;
                for (int j = 0; j < around; j++)
                {
                    float a = j * 2 * MathF.PI / (around - 1), cos = MathF.Cos(a), sin = MathF.Sin(a);
                    // Thickest a third of the way back from its front edge.
                    float b = (cos > 0 ? trail : lead) * cos * end, h = thick * sin * (0.8f - 0.45f * cos) * end;
                    // It reaches over the ground as far as it always has: only its thickness is seen as the camera sees a body.
                    Tie(ref Knots[i * Girth + j], from + mid + back * b, root + over * h, t * length, a);
                }
            }
            Sheet(rows, around, true, kind, melt, fluke ? 0.6f : 0.42f);
            if (until < 1) Torn((rows - 1) * Girth, around, from + tip, way, 0.22f);
        }

        // Where a part of it was torn off: the last ring of it (from so far in Knots) drawn in over a ragged wound.
        static void Torn(int ring, int around, V3 from, V3 way, float deep)
        {
            var middle = default(V3);
            for (int j = 0; j < around - 1; j++) middle += Ends[j] = Knots[ring + j].At - from;
            middle *= 1f / (around - 1);
            Ends[around - 1] = Ends[0];
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < around; j++)
                {
                    float t = i / 5f, own = PixelNoise.Value(j % (around - 1), i, 95) - 0.5f;
                    var at = Ends[j] * (1 - t) + middle * t + way * (deep * (i == 0 ? 0 : i == 1 ? 0.8f + own * 1.4f : 0.5f - 0.5f * t + own * 0.4f));
                    Tie(ref Knots[i * Girth + j], from, at, t, j * 2 * MathF.PI / (around - 1));
                }
            Sheet(6, around, true, Kind.Stump);
        }

        // The knuckles along the front of a fin, each smaller than the last.
        static float Knuckle(float t)
        {
            if (t < 0.36f || t > 0.95f) return 0;
            float f = (t - 0.36f) * 10.5f + MathF.Sin(t * 14) * 0.3f, wave = MathF.Sin(f * MathF.PI);
            return 0.075f * wave * wave;
        }

        // A blade turned on its own length a little toward the camera, so that it never shows as a bare line.
        static V3 Turned(V3 way, V3 back, V3 up)
        {
            if (!Is(Trait.Shape)) return back;
            var over = back.Cross(way);
            var face = (over.Dot(up) < 0 ? over * -1 : over) + Eye3 * 0.55f;
            var to = face.Cross(way).Unit;
            return to.Dot(back) < 0 ? to * -1 : to;
        }

        static void FinGrown(in WhalePose p, int which, float melt, bool torn)
        {
            var s = SliceAt(2.3f);
            var outward = s.Side * which;
            float raise = p.FinRaise + which * p.FinTilt - 0.32f + 0.12f * MathF.Sin(p.Swim + 0.6f);
            V3 level = new V3(-s.Back.Y, s.Back.X, 0).Unit, high = new V3(0, 0, 1);
            Rolled(p, s.L, ref level, ref high);
            var way = (outward * MathF.Cos(raise) + high * MathF.Sin(raise)).Unit;
            float sweep = 0.25f + 0.9f * (p.FinSweep + which * p.FinSkew);
            way = (way * MathF.Cos(sweep) + s.Back * MathF.Sin(sweep)).Unit;
            V3 bend = (s.Back - way * s.Back.Dot(way)).Unit, back = Turned(way, bend, high);
            Grown(s.At, outward * (s.R * 0.72f) - s.Up * (s.R * 0.5f), way, back, bend, 4.6f, 1.75f, 0.22f, high * (which < 0 ? p.FlexLeft : p.FlexRight), Kind.Fin, melt, false, torn ? 0.15f : 1);
        }

        static void TailTorn()
        {
            int last = SpineLong - 4;
            ref var s = ref Spine[last];
            for (int j = 0; j < 25; j++)
            {
                float turn = j * 2 * MathF.PI / 24;
                Skinned(s.L, MathF.Cos(turn), MathF.Sin(turn), out float high, out float wide);
                Tie(ref Knots[j], s.At, s.Up * (high * s.R) + s.Side * (wide * s.R), s.L, turn);
            }
            Torn(0, 25, s.At, s.Back, 0.3f);
        }

        static void FlukesGrown(in WhalePose p, float melt)
        {
            var s = SliceAt(TailRoot);
            float flap = 0.35f * MathF.Sin(p.Swim - TailRoot * 0.55f - 0.8f) * p.Beat + p.Fluke;
            for (int which = -1; which <= 1; which += 2)
            {
                var way = (s.Side * which * 0.86f + s.Back * 0.62f + s.Up * (0.15f + flap)).Unit;
                V3 bend = (s.Back - way * s.Back.Dot(way)).Unit, back = Turned(way, bend, s.Up);
                Grown(s.At, s.Back * -0.15f, way, back, bend, 2.7f, 1.45f, -0.02f, s.Up * (p.Fluke * 0.8f), Kind.Fluke, melt, true, 1);
            }
        }

        // The teeth of an open mouth: no two of a size, the longest a third of the way back, each bent a little inward.
        static void FangsGrown(in WhalePose p, float open)
        {
            for (int part = 0; part < 2; part++)
                for (int which = -1; which <= 1; which += 2)
                {
                    bool upper = part == 0;
                    float yaw = !upper && p.Split > 0.02f ? 0.34f * p.Split * open * which : 0;
                    int n = 0;
                    for (float l = Nose + 0.12f; l < Corner - 0.45f; n++)
                    {
                        float chance = PixelNoise.Value(n, part * 2 + which, 91), size = (0.65f + 0.7f * chance) * (1.15f - 0.55f * Smooth(Nose + 1.2f, Corner, l));
                        var s = Tilted(p, SliceAt(l), Corner - l, upper ? open * UpperSwing : -open * LowerSwing, yaw);
                        float thin = !upper && p.Split > 0.02f ? 0.8f : 1, lip = LipLine(l);
                        Skinned(l, lip, MathF.Sqrt(1 - lip * lip) * which, out float high, out float wide);
                        var root = s.Side * (wide * 0.93f * s.R * thin) + s.Up * (high * s.R * thin);
                        float tall = (upper ? 0.72f : 0.46f) * (0.6f + 0.4f * open) * size, broad = 0.17f * (0.7f + 0.5f * size);
                        for (float h = 0; h <= tall; h += 0.5f / Ppu)
                        {
                            float t = h / tall, half = broad * (1 - t * t * 0.4f - t * 0.6f), lean = 0.16f * t * t * size;
                            for (float b = -half; b <= half; b += 0.5f / Ppu)
                                Dot(s.At, root + s.Up * (upper ? -h : h) + s.Back * (b + lean) - s.Side * (which * lean * 0.6f), t > 0.8f ? Pale : b > half * 0.35f ? PleatDeep.Mix(Pleat, t) : t < 0.22f ? Pleat : Pale, Kind.Tooth, 0.06f);
                        }
                        l += 0.24f + 0.2f * size;
                    }
                }
        }
    }
}

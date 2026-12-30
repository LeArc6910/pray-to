using System;

namespace Game.Client
{
    // How the apostle's robe, its flesh and its feathers are laid and lit (the look trial, Docs/Bosses.md). No part paints
    // its own dots: it leaves what lies there (which way it faces, what it is made of), the robe and its sleeves are one
    // cloth from the neck to the hem, and only when everything lies there is it lit, as one body: the light on its
    // shoulders, the wings, the head and the arms throwing shadows over the cloth, the folds dark in their depths.
    // The poses, the bones, the sword and the lights about it are those of FallenApostleArt.cs and .Body.cs.
    static partial class FallenApostleArt
    {
        // The four parts of the new look, each of which can be left out to be seen by itself; none of them is the old look,
        // dot for dot.
        [Flags]
        public enum Trait { None = 0, OneBody = 1, Light = 2, Shape = 4, Weave = 8, All = 15 }
        public static Trait Traits = Trait.All;

        static bool Is(Trait trait) => (Traits & trait) != 0;

        // Dark to light. The cloth's shadows lean to violet and its light to a warm white; the feathers' to blue and violet.
        static readonly Rgba[] Cloth = Tones("2E2C6E", "4C4A96", "7674BC", "A5A4DA", "CFCEF0", "EDECFB", "FFFFFA");
        static readonly Rgba[] Lining = Tones("1E1C50", "2E2C6E", "45438C", "5E5CA6", "7674BC", "8E8CCC", "A5A4DA");
        static readonly Rgba[] Flesh = Tones("6A5288", "8E70A0", "B897B4", "DCBDC8", "F2DCDC", "FCEDE6", "FFF9F2");
        static readonly Rgba[] Locks = Tones("3E3C80", "6260A8", "8F8EC8", "BBBAE2", "DEDDF5", "F5F4FD", "FFFFFF");
        static readonly Rgba[] Quills = Tones("06050B", "0D0B15", "171422", "242033", "373050", "54497A", "7D6DB2");

        enum Coat : byte { None, Cloth, Lining, Flesh, Locks, Plume }

        // What lies at a dot: the way it faces on the screen (right, up, toward the eye), how much lighter or darker the
        // stuff itself is there, how white its feather has gone, and which piece laid it.
        struct Dot
        {
            public float X, Y, Z, Tone, White, Depth;
            public Coat Coat;
            public byte Piece;
        }

        // Kept from one picture to the next.
        [ThreadStatic] static Dot[] _dots;
        [ThreadStatic] static sbyte[] _tones;
        [ThreadStatic] static float[] _dark, _hides;
        [ThreadStatic] static Knot[] _knots;

        // A corner of the cloth: where it is on the screen and how it faces.
        struct Knot
        {
            public V3 At;
            public float SX, SY, SZ, X, Y, Z, Tone;
        }

        // The way to the light on the screen: from over its right shoulder as it faces us, and before it.
        const float LightX = -0.5f, LightY = 0.36f, LightZ = 0.788f;

        sealed partial class Loom
        {
            public readonly Sheet Sheet;
            public readonly Dot[] Dots = _dots ??= new Dot[Width * Height];
            int _left = Width, _top = Height, _right = -1, _low = -1;

            public Loom(Sheet sheet)
            {
                Sheet = sheet;
                Array.Clear(Dots, 0, Dots.Length);
            }

            // A way in the round, as it looks on the screen (the eye looks down on it a little).
            public (float X, float Y, float Z) Facing(V3 n)
            {
                float deep = Sheet.DeepOf(n), x = Sheet.XOf(n), y = 0.894f * n.U - 0.447f * deep, z = 0.894f * deep + 0.447f * n.U;
                float len = MathF.Sqrt(x * x + y * y + z * z);
                return len < 0.0001f ? (0, 0, 1) : (x / len, y / len, z / len);
            }

            public void Lay(int x, int y, float z, float nx, float ny, float nz, Coat coat, float tone, byte part, byte piece, float white = 0)
            {
                if (x < 1 || y < 1 || x >= Width - 1 || y >= Height - 1) return;
                int i = y * Width + x;
                if (z <= Sheet.Near[i]) return;
                Sheet.Near[i] = z;
                Sheet.Part[i] = part;
                ref var d = ref Dots[i];
                d.X = nx; d.Y = ny; d.Z = nz; d.Tone = tone; d.White = white; d.Depth = z; d.Coat = coat; d.Piece = piece;
                if (x < _left) _left = x;
                if (x > _right) _right = x;
                if (y < _top) _top = y;
                if (y > _low) _low = y;
            }

            // A sheet of cloth closed on itself, from its knots: rows down it, cols round it. Its other side is its lining.
            public void Weave(Knot[] knots, int rows, int cols, byte part, byte piece, float near = 0)
            {
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++)
                    {
                        ref var k = ref knots[r * cols + c];
                        (k.SX, k.SY, k.SZ) = Sheet.At(k.At);
                        k.SZ += near;
                        var down = knots[Math.Min(rows - 1, r + 1) * cols + c].At - knots[Math.Max(0, r - 1) * cols + c].At;
                        var round = knots[r * cols + (c + 1) % cols].At - knots[r * cols + (c + cols - 1) % cols].At;
                        (k.X, k.Y, k.Z) = Facing(new V3(down.R * round.U - down.U * round.R, down.U * round.F - down.F * round.U, down.F * round.R - down.R * round.F));
                    }
                for (int r = 0; r + 1 < rows; r++)
                    for (int c = 0; c < cols; c++)
                    {
                        int d = (c + 1) % cols;
                        ref var a = ref knots[r * cols + c];
                        ref var b = ref knots[r * cols + d];
                        ref var e = ref knots[(r + 1) * cols + c];
                        ref var f = ref knots[(r + 1) * cols + d];
                        Patch(a, b, e, part, piece);
                        Patch(b, f, e, part, piece);
                    }
            }

            void Patch(in Knot a, in Knot b, in Knot c, byte part, byte piece)
            {
                float area = (b.SX - a.SX) * (c.SY - a.SY) - (b.SY - a.SY) * (c.SX - a.SX);
                if (area > -0.0001f && area < 0.0001f) return;
                bool inside = area > 0;
                float per = 1 / area;
                int x0 = Math.Max(1, (int)MathF.Ceiling(MathF.Min(a.SX, MathF.Min(b.SX, c.SX)) - 0.5f)), x1 = Math.Min(Width - 2, (int)MathF.Floor(MathF.Max(a.SX, MathF.Max(b.SX, c.SX)) - 0.5f));
                int y0 = Math.Max(1, (int)MathF.Ceiling(MathF.Min(a.SY, MathF.Min(b.SY, c.SY)) - 0.5f)), y1 = Math.Min(Height - 2, (int)MathF.Floor(MathF.Max(a.SY, MathF.Max(b.SY, c.SY)) - 0.5f));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float v = ((px - a.SX) * (c.SY - a.SY) - (py - a.SY) * (c.SX - a.SX)) * per;
                        float w = ((b.SX - a.SX) * (py - a.SY) - (b.SY - a.SY) * (px - a.SX)) * per;
                        float u = 1 - v - w;
                        if (u < -0.001f || v < -0.001f || w < -0.001f) continue;
                        float z = a.SZ * u + b.SZ * v + c.SZ * w;
                        float nx = a.X * u + b.X * v + c.X * w, ny = a.Y * u + b.Y * v + c.Y * w, nz = a.Z * u + b.Z * v + c.Z * w;
                        if (inside) { nx = -nx; ny = -ny; nz = -nz; z -= 0.4f; }
                        if (nz < 0.05f) nz = 0.05f;
                        float len = 1 / MathF.Sqrt(nx * nx + ny * ny + nz * nz);
                        Lay(x, y, z, nx * len, ny * len, nz * len, inside ? Coat.Lining : Coat.Cloth, a.Tone * u + b.Tone * v + c.Tone * w, part, piece);
                    }
            }

            // Something round, from a to b: flesh, or the arm of a wing under its down.
            public void Rod(V3 a, V3 b, float ra, float rb, Coat coat, byte part, byte piece, float near = 0, float tone = 0, float white = 0)
            {
                var (x0, y0, z0) = Sheet.At(a);
                var (x1, y1, z1) = Sheet.At(b);
                float dx = x1 - x0, dy = y1 - y0, len2 = dx * dx + dy * dy, r = MathF.Max(ra, rb);
                int top = (int)(MathF.Min(y0, y1) - r), low = (int)(MathF.Max(y0, y1) + r), left = (int)(MathF.Min(x0, x1) - r), right = (int)(MathF.Max(x0, x1) + r);
                for (int y = top; y <= low; y++)
                    for (int x = left; x <= right; x++)
                    {
                        float px = x + 0.5f - x0, py = y + 0.5f - y0, t = len2 < 0.01f ? 1 : Clamp01((px * dx + py * dy) / len2);
                        float rad = ra + (rb - ra) * t, ox = (px - dx * t) / rad, oy = (py - dy * t) / rad, d2 = ox * ox + oy * oy;
                        if (d2 > 1) continue;
                        float bulge = MathF.Sqrt(1 - d2);
                        Lay(x, y, z0 + (z1 - z0) * t + bulge * rad + near, ox, -oy, bulge, coat, tone, part, piece, white);
                    }
            }

            // ---- All of it lying there: joined, lit, and lined. ----

            bool Has(int i) => Dots[i].Coat != Coat.None && Dots[i].Depth == Sheet.Near[i];

            public void End()
            {
                if (_right < 0) return;
                if (Is(Trait.OneBody)) Join();
                bool light = Is(Trait.Light);
                if (light) Darken();
                var tones = _tones ??= new sbyte[Width * Height];
                for (int y = _top - 1; y <= _low + 1; y++)
                    for (int x = _left - 1; x <= _right + 1; x++)
                    {
                        int i = y * Width + x;
                        tones[i] = -1;
                        if (!Has(i)) continue;
                        ref var d = ref Dots[i];
                        float l = LightOf(d, light, light ? _dark[i] : 0, light ? _hides[i] : 0);
                        tones[i] = (sbyte)Math.Max(0, Math.Min(6, (int)MathF.Floor(l * 7)));
                    }
                Settle(tones);
                for (int y = _top; y <= _low; y++)
                    for (int x = _left; x <= _right; x++)
                    {
                        int i = y * Width + x;
                        if (tones[i] < 0) continue;
                        ref var d = ref Dots[i];
                        var color = RampOf(d.Coat)[tones[i]];
                        if (d.White > 0) color = color.Mix(tones[i] > 4 ? Rgba.White : Lilac, Clamp01(d.White));
                        Sheet.Image[x, y] = color;
                    }
                Line(tones);
            }

            static Rgba[] RampOf(Coat coat) => coat switch { Coat.Cloth => Cloth, Coat.Lining => Lining, Coat.Flesh => Flesh, Coat.Locks => Locks, _ => Quills };

            static float LightOf(in Dot d, bool whole, float dark, float hides)
            {
                float lit = d.X * LightX + d.Y * LightY + d.Z * LightZ, on = MathF.Max(0, lit);
                if (!whole) return d.Coat == Coat.Plume ? 0.3f + 0.2f * on + d.Tone : 0.3f + 0.62f * on + d.Tone;
                // What is turned up takes the light of the sky, what is turned down only what the floor gives back.
                float sky = d.Y * 0.5f + 0.5f;
                switch (d.Coat)
                {
                    case Coat.Plume: return 0.23f + 0.35f * on + 0.12f * sky + d.Tone - 0.12f * dark - 0.08f * hides;
                    case Coat.Flesh: return 0.34f + 0.46f * on + 0.2f * sky + d.Tone - 0.24f * dark - 0.2f * hides;
                    case Coat.Locks: return 0.72f + 0.08f * on + d.Tone - 0.26f * dark - 0.16f * hides;
                    case Coat.Lining: return 0.2f + 0.3f * on + d.Tone - 0.3f * dark;
                    default: return 0.34f + 0.66f * on * (1 - 0.5f * dark) + 0.2f * sky + d.Tone - 0.16f * hides;
                }
            }

            // Where a sleeve comes out of the robe the cloth turns from the one into the other.
            void Join()
            {
                for (int y = _top; y <= _low; y++)
                    for (int x = _left; x <= _right; x++)
                    {
                        int i = y * Width + x;
                        if (Dots[i].Coat != Coat.Cloth || !Has(i)) continue;
                        bool meets = false;
                        for (int k = 0; k < 4 && !meets; k++)
                        {
                            int j = i + (k == 0 ? -1 : k == 1 ? 1 : k == 2 ? -Width : Width);
                            meets = Dots[j].Coat == Coat.Cloth && Dots[j].Piece != Dots[i].Piece && MathF.Abs(Dots[j].Depth - Dots[i].Depth) < Seam;
                        }
                        if (!meets) continue;
                        float nx = 0, ny = 0, nz = 0;
                        for (int oy = -2; oy <= 2; oy++)
                            for (int ox = -2; ox <= 2; ox++)
                            {
                                int px = x + ox, py = y + oy;
                                if (px < 1 || py < 1 || px >= Width - 1 || py >= Height - 1) continue;
                                ref var d = ref Dots[py * Width + px];
                                if (d.Coat != Coat.Cloth || MathF.Abs(d.Depth - Dots[i].Depth) > Seam + 1) continue;
                                nx += d.X; ny += d.Y; nz += d.Z;
                            }
                        float len = 1 / MathF.Max(0.001f, MathF.Sqrt(nx * nx + ny * ny + nz * nz));
                        ref var made = ref Dots[i];
                        made.X = nx * len; made.Y = ny * len; made.Z = nz * len;
                    }
            }

            const float Seam = 3.4f;

            // What stands in the light's way, and how deep between what is about it a dot lies.
            void Darken()
            {
                _dark ??= new float[Width * Height];
                _hides ??= new float[Width * Height];
                const float Across = LightX / 0.616f, Up = LightY / 0.616f, Toward = LightZ / 0.616f;
                var near = Sheet.Near;
                for (int y = _top; y <= _low; y++)
                    for (int x = _left; x <= _right; x++)
                    {
                        int i = y * Width + x;
                        if (!Has(i)) continue;
                        float z = near[i], shade = 0;
                        for (float d = 2; d < 13; d *= 1.32f)
                        {
                            int sx = (int)(x + 0.5f + Across * d), sy = (int)(y + 0.5f - Up * d);
                            if (sx < 0 || sy < 0 || sx >= Width) break;
                            float over = near[sy * Width + sx] - (z + Toward * d);
                            if (over > 0.6f && over < 16) { shade = MathF.Max(shade, Clamp01(over * 0.6f) * (1 - d / 13)); if (shade > 0.85f) break; }
                        }
                        _dark[i] = shade;
                        float deep = 0;
                        for (int k = 0; k < 8; k++)
                        {
                            int sx = x + RingX[k], sy = y + RingY[k];
                            if (sx < 0 || sy < 0 || sx >= Width || sy >= Height) continue;
                            float over = near[sy * Width + sx] - z - 1.4f;
                            if (over > 0) deep += MathF.Min(over, 3) / 3;
                        }
                        _hides[i] = deep / 8;
                    }
            }

            static readonly int[] RingX = { 2, 2, 0, -2, -2, -2, 0, 2 }, RingY = { 0, 2, 3, 2, 0, -2, -3, -2 };

            // A dot alone in its shade goes with those about it, so the light lies in clear patches.
            void Settle(sbyte[] tones)
            {
                for (int y = _top; y <= _low; y++)
                    for (int x = _left; x <= _right; x++)
                    {
                        int i = y * Width + x;
                        if (tones[i] < 0 || Dots[i].Coat == Coat.Locks) continue;
                        int same = 0, sum = 0, n = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            int j = i + (k == 0 ? -1 : k == 1 ? 1 : k == 2 ? -Width : Width);
                            if (tones[j] < 0 || Dots[j].Coat != Dots[i].Coat) continue;
                            if (tones[j] == tones[i]) same++;
                            sum += tones[j];
                            n++;
                        }
                        if (same == 0 && n >= 3) tones[i] = (sbyte)((sum + n / 2) / n);
                    }
            }

            // Lines only where one thing really hangs before another.
            void Line(sbyte[] tones)
            {
                var near = Sheet.Near;
                bool one = Is(Trait.OneBody);
                for (int y = _top; y <= _low; y++)
                    for (int x = _left; x <= _right; x++)
                    {
                        int i = y * Width + x;
                        if (tones[i] < 0) continue;
                        byte part = Sheet.Part[i], piece = Dots[i].Piece;
                        float gap = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            int j = i + (k == 0 ? -1 : k == 1 ? 1 : k == 2 ? -Width : Width);
                            if (Sheet.Part[j] == 0 || Sheet.Part[j] == part && Dots[j].Piece == piece) continue;
                            gap = MathF.Max(gap, near[j] - near[i]);
                        }
                        if (gap < (one ? Seam : 1)) continue;
                        var ramp = RampOf(Dots[i].Coat);
                        if (Dots[i].Coat == Coat.Plume) Sheet.Image[x, y] = ramp[0];
                        else Sheet.Image[x, y] = one ? ramp[gap > 6 ? 0 : 1] : Ink.Mix(ramp[1], 0.2f);
                    }
            }
        }

        static float Rise(float from, float to, float v)
        {
            v = Clamp01((v - from) / (to - from));
            return v * v * (3 - 2 * v);
        }

        // ---- The robe, one cloth from the neck to the hem. ----

        // A fold: where it runs round the body (degrees from straight ahead, to its right), how wide and how deep it is at
        // the hem, how far down from the waist it starts, and how far round it drifts on its way.
        static readonly (float At, float Wide, float Deep, float From, float Drift)[] Folds =
        {
            (-41, 15, 1.9f, 0.02f, -7), (-11, 9, 1.3f, 0.22f, 5), (19, 13, 1.7f, 0.12f, 9), (52, 8, 0.8f, 0.42f, 3), (84, 15, 1.9f, 0.05f, 8), (121, 9, 1f, 0.36f, -4),
            (152, 14, 1.8f, 0.03f, -8), (183, 8, 0.9f, 0.46f, 5), (212, 15, 1.9f, 0.1f, 6), (246, 8, 0.8f, 0.4f, -5), (283, 14, 1.6f, 0.08f, -9),
        };

        // How wide the robe is at each height over the hips (a share of the way to the chest): across, and front to back.
        static readonly (float At, float Across, float Through)[] Trunk =
        {
            (1.2f, 1.6f, 1.6f), (1.1f, 2.1f, 2f), (1.02f, 3.9f, 2.7f), (0.94f, 5.5f, 3.3f), (0.8f, 5.6f, 3.8f), (0.6f, 5f, 3.8f), (0.36f, 4.7f, 3.5f), (0.2f, 4.7f, 3.5f), (0.08f, 4f, 3f), (0, 4.5f, 3.4f),
        };

        static (float Across, float Through) TrunkAt(float h)
        {
            for (int i = 1; i < Trunk.Length; i++)
                if (h >= Trunk[i].At)
                {
                    float u = Rise(Trunk[i].At, Trunk[i - 1].At, h);
                    return (Trunk[i].Across + (Trunk[i - 1].Across - Trunk[i].Across) * u, Trunk[i].Through + (Trunk[i - 1].Through - Trunk[i].Through) * u);
                }
            return (Trunk[Trunk.Length - 1].Across, Trunk[Trunk.Length - 1].Through);
        }

        static void Robes(Loom loom, in Rig rig, in Pose p, float stirs)
        {
            const int Above = 20, Below = 30, Rows = Above + Below, Cols = 72;
            var knots = _knots ??= new Knot[Rows * Cols];
            bool shape = Is(Trait.Shape), weave = Is(Trait.Weave);
            float back = MathF.Max(-4, MathF.Min(10, p.Flow)), stride = MathF.Abs(p.RightF - p.LeftF) * 0.5f, apart = MathF.Abs(p.RightR - p.LeftR) * 0.5f;
            var hem = new V3((p.RightF + p.LeftF) * 0.5f - back * 0.7f, (p.RightR + p.LeftR) * 0.5f, MathF.Min(p.RightU, p.LeftU) + 2.1f + MathF.Abs(back) * 0.22f);
            hem.U = MathF.Min(hem.U, rig.Hip.U - 5);
            // Down on a knee, the cloth that has no room to hang lies about it.
            float heaped = Clamp01((15 - (rig.Hip.U - hem.U)) / 9);
            // Flying flat, the hem streams on behind and does not lift.
            float stand = Clamp01((rig.Hip.U - hem.U) / MathF.Max(1, MathF.Abs(hem.F - rig.Hip.F)) - 0.3f), lift = 0.3f * MathF.Max(0, back - 2) * stand;
            var ankleR = new V3(p.RightF, p.RightR, p.RightU + 1.8f);
            var ankleL = new V3(p.LeftF, p.LeftR, p.LeftU + 1.8f);
            var (kneeR, kneeL) = KneesUnder(rig, p);

            for (int r = 0; r < Rows; r++)
            {
                bool skirt = r >= Above;
                float v = skirt ? (r - Above + 1) / (float)Below : 0, h = skirt ? 0 : 1.16f * (1 - r / (float)Above);
                V3 centre;
                float a, b, turn;
                if (skirt)
                {
                    centre = Mix(rig.Hip, hem, v);
                    centre.F += back * 0.28f * MathF.Sin(v * 3.14f);
                    if (shape)
                    {
                        float hips = Rise(0, 0.22f, v), falls = Rise(0.1f, 1, v);
                        a = 4.4f + 0.7f * hips + 2.4f * falls + MathF.Max(0, apart - 3) * v * 0.7f + heaped * 3.4f * Rise(0.4f, 1, v);
                        b = 3.4f + 0.6f * hips + 2f * falls + MathF.Max(0, stride - 1.5f) * v * 0.85f + heaped * 3.2f * Rise(0.4f, 1, v);
                    }
                    else
                    {
                        a = 4.9f + 1.5f * v + MathF.Max(0, apart - 3) * v * 0.7f;
                        b = 3.8f + 1.2f * v + MathF.Max(0, stride - 1.5f) * v * 0.85f;
                    }
                    turn = rig.Twist * 0.4f * (1 - v);
                }
                else
                {
                    centre = Mix(rig.Hip, rig.Chest, h);
                    if (shape) (a, b) = TrunkAt(h);
                    else
                    {
                        float up = h / 1.16f;
                        a = up < 0.75f ? 4.7f + up * 2 : 6.2f - (up - 0.75f) * 15;
                        b = up < 0.75f ? 3.7f + up * 0.8f : 4.3f - (up - 0.75f) * 7;
                    }
                    turn = rig.Twist * (0.4f + 0.6f * h / 1.16f);
                }
                float cos = MathF.Cos(turn), sin = MathF.Sin(turn);
                for (int c = 0; c < Cols; c++)
                {
                    float ang = c * (2 * MathF.PI / Cols), degrees = c * (360f / Cols), ahead = MathF.Cos(ang), side = MathF.Sin(ang), swell = 0, tone = 0, drop = 0;
                    if (weave)
                    {
                        float deep = skirt ? FoldsAt(degrees, v, stirs, back, heaped) : Gathers(degrees, h, rig.Twist);
                        swell -= deep;
                        // The bottom of a fold sees no light: this is what draws it.
                        tone -= 0.42f * Rise(0.35f, 1.1f, deep);
                    }
                    float ra = a + swell, rb = b + swell;
                    var off = new V3(ahead * rb, side * ra, 0);
                    if (skirt && shape)
                    {
                        // What streams behind it, and the weight of the hem: a little longer behind, dipping where a fold hangs.
                        float behind = MathF.Max(0, -ahead);
                        off.F -= behind * v * v * MathF.Max(0, back) * 0.5f * stand;
                        drop = v * v * (0.9f * behind - 0.35f * swell - 0.5f + 0.5f * MathF.Sin(ang * 2 + 0.7f)) - behind * v * v * lift;
                    }
                    var at = centre + new V3(off.F * cos - off.R * sin, off.F * sin + off.R * cos, -drop);
                    if (skirt && shape)
                    {
                        at = Over(at, centre, kneeR, 1.3f);
                        at = Over(at, centre, kneeL, 1.3f);
                        if (v < 0.97f) { at = Over(at, centre, ankleR, 2.2f); at = Over(at, centre, ankleL, 2.2f); }
                    }
                    // The narrow dark border at the hem and the neck.
                    if (skirt && r == Rows - 1) tone = -0.5f;
                    if (!skirt && h > 1.06f) tone = -0.4f;
                    knots[r * Cols + c].At = at;
                    knots[r * Cols + c].Tone = tone;
                }
            }
            loom.Weave(knots, Rows, Cols, BodyPart, 1);
        }

        static float FoldsAt(float degrees, float v, float stirs, float back, float heaped)
        {
            float sum = 0;
            for (int i = 0; i < Folds.Length; i++)
            {
                ref var f = ref Folds[i];
                float grown = Rise(f.From, 1, v);
                if (grown <= 0) continue;
                float d = degrees - f.At - f.Drift * v - MathF.Sin(stirs + i * 1.7f + v * 2) * (2 + MathF.Abs(back) * 0.6f) * v;
                d -= 360 * MathF.Round(d / 360);
                d /= f.Wide * (0.75f + 0.25f * v);
                d *= d;
                if (d > 9) continue;
                sum += f.Deep * grown * (0.85f + 0.4f * heaped) / (1 + d * d);
            }
            return sum - 0.3f * v;
        }

        // The cloth over the chest: drawn in at the waist, falling a little over it, and pulled from the shoulders to it.
        static float Gathers(float degrees, float h, float twist)
        {
            float sum = 0, waist = 1 - Rise(0.1f, 0.62f, h), high = Rise(0.5f, 0.85f, h) * (1 - Rise(0.95f, 1.05f, h)), slant = twist * 57.3f * 0.5f * (1 - h);
            for (int i = 0; i < 7; i++)
            {
                float d = degrees - Pulls[i].At - Pulls[i].Drift * h - slant;
                d -= 360 * MathF.Round(d / 360);
                d /= Pulls[i].Wide;
                d *= d;
                if (d > 9) continue;
                sum += Pulls[i].Deep * (waist + 0.35f * high) / (1 + d * d);
            }
            return sum - 0.35f * waist * Rise(0.1f, 0.24f, h);
        }

        static readonly (float At, float Drift, float Wide, float Deep)[] Pulls =
        {
            (-22, -30, 11, 1f), (14, 34, 10, 0.9f), (47, 28, 9, 0.6f), (100, -10, 13, 0.9f), (160, 30, 11, 0.9f), (204, -34, 11, 1f), (262, 12, 12, 0.9f),
        };

        // Cloth over something that stands out under it: pushed out past it, less the farther round it is.
        static V3 Over(V3 at, V3 centre, V3 thing, float cover)
        {
            float away = MathF.Abs(at.U - thing.U);
            if (away > 11) return at;
            float tf = thing.F - centre.F, tr = thing.R - centre.R, far = MathF.Sqrt(tf * tf + tr * tr);
            if (far < 0.5f) return at;
            float of = at.F - centre.F, or = at.R - centre.R, on = MathF.Sqrt(of * of + or * or);
            if (on < 0.1f) return at;
            float along = (of * tf + or * tr) / (on * far);
            if (along < 0.3f) return at;
            float need = (far + cover) * along * (1 - away * away / 121);
            if (need <= on) return at;
            float s = need / on;
            return new V3(centre.F + of * s, centre.R + or * s, at.U);
        }

        static (V3 Right, V3 Left) KneesOf(in Rig rig, in Pose p)
        {
            V3 Knee(V3 hip, V3 foot, bool right, float kneel)
            {
                var knee = Bend(hip, foot + new V3(0, 0, 1.8f), 10f, 9.4f, new V3(1, right ? 0.3f : -0.3f, 0.1f));
                return kneel > 0 ? Mix(knee, new V3(hip.F + 2, hip.R, 2.4f), kneel) : knee;
            }
            return (Knee(rig.Hip + new V3(0, 2.2f, -1), new V3(p.RightF, p.RightR, p.RightU), true, 0), Knee(rig.Hip + new V3(0, -2.2f, -1), new V3(p.LeftF, p.LeftR, p.LeftU), false, p.Knee));
        }

        // The knees as the cloth has them. A leg that stands is all but straight under it: the little it bends would only
        // push the robe out ahead and make it look crouched. Down on a knee, or sunk low, it does stand out.
        static (V3 Right, V3 Left) KneesUnder(in Rig rig, in Pose p)
        {
            var (right, left) = KneesOf(rig, p);
            float low = MathF.Max(Rise(0, 0.6f, p.Knee), Rise(5, 9, p.Drop)), bent = 0.12f + 0.88f * low;
            var hip = rig.Hip;
            V3 Straight(V3 knee, float side, V3 foot) => Mix(Mix(hip + new V3(0, side, -1), foot + new V3(0, 0, 1.8f), 0.52f), knee, bent);
            return (Straight(right, 2.2f, new V3(p.RightF, p.RightR, p.RightU)), Straight(left, -2.2f, new V3(p.LeftF, p.LeftR, p.LeftU)));
        }

        // Its bare feet under the hem.
        static void Foot(Loom loom, V3 knee, V3 foot, bool right, float kneel)
        {
            var ankle = foot + new V3(0, 0, 1.8f);
            var toe = kneel > 0.5f ? new V3(-1.2f, 0, -1.2f) : new V3(2.7f, right ? 0.7f : -0.6f, -1.3f);
            byte piece = (byte)(right ? 2 : 3);
            loom.Rod(Mix(knee, ankle, 0.6f), ankle, 1.6f, 1.25f, Coat.Flesh, LegPart, piece, 0, -0.12f);
            loom.Rod(ankle + new V3(-0.5f, 0, -0.7f), ankle + toe, 1.35f, 1.2f, Coat.Flesh, LegPart, piece);
        }

        // ---- A sleeve: it falls from the arm by its own weight, widest at the wrist, creased where the arm bends. ----

        static V3 Cross(V3 a, V3 b) => new V3(a.R * b.U - a.U * b.R, a.U * b.F - a.F * b.U, a.F * b.R - a.R * b.F);

        static void Sleeve(Loom loom, V3 shoulder, V3 hand, bool right, byte part, float stirs)
        {
            const int Rows = 20, Cols = 30;
            var knots = _knots;
            bool shape = Is(Trait.Shape), weave = Is(Trait.Weave);
            byte piece = (byte)(right ? 4 : 5);
            var elbow = Bend(shoulder, hand, 7.8f, 7.8f, new V3(-0.35f, right ? 0.8f : -0.8f, -0.7f));
            var cuff = Mix(elbow, hand, 0.82f);
            // The cloth goes round the elbow in a curve.
            var bow = shape ? elbow + (elbow - (shoulder + cuff) * 0.5f) * 0.35f : elbow;
            float bent = Clamp01(1 - (shoulder - hand).Length / 15.6f);
            for (int r = 0; r < Rows; r++)
            {
                float t = r / (float)(Rows - 1), u = 1 - t;
                V3 at, way;
                if (shape)
                {
                    at = shoulder * (u * u) + bow * (2 * u * t) + cuff * (t * t);
                    way = ((bow - shoulder) * u + (cuff - bow) * t).Unit;
                }
                else
                {
                    at = t < 0.5f ? Mix(shoulder, elbow, t * 2) : Mix(elbow, cuff, t * 2 - 1);
                    way = (t < 0.5f ? elbow - shoulder : cuff - elbow).Unit;
                }
                // Down across the arm: where the cloth hangs. An arm that hangs itself lets it fall behind.
                var down = new V3(0, 0, -1) - way * -way.U;
                float hangs = down.Length;
                down = (down + new V3(-0.3f, 0, 0) - way * (way.F * -0.3f)).Unit;
                var round = Cross(down, way);
                float thick = shape ? 2.75f - 0.35f * Rise(0, 0.35f, t) + 0.35f * Rise(0.3f, 0.6f, t) + 0.75f * Rise(0.6f, 1, t) : 2.8f + 0.7f * Rise(0.6f, 1, t);
                float sag = shape ? (0.5f * Rise(0.1f, 0.5f, t) + 2.9f * Rise(0.45f, 1, t)) * hangs : 0;
                for (int c = 0; c < Cols; c++)
                {
                    float ang = c * (2 * MathF.PI / Cols), low = MathF.Cos(ang), side = MathF.Sin(ang), rad = thick;
                    if (weave)
                    {
                        // Long folds to the wrist, and short ones across the inside of the elbow.
                        float longs = MathF.Sin(ang * 2 + 0.6f + (right ? 0 : 1.1f)) * 0.5f + MathF.Sin(ang * 5 + t * 1.5f + (right ? 1.9f : 0.4f) + 0.3f * MathF.Sin(stirs)) * 0.5f;
                        rad += longs * 0.62f * Rise(0.35f, 1, t);
                        float near = (t - 0.52f) / 0.2f;
                        rad += MathF.Sin(t * 34 + side) * (0.22f + 0.5f * bent) * MathF.Exp(-near * near) * (0.6f - 0.4f * low);
                    }
                    var off = down * (low * rad + MathF.Max(0, low) * sag) + round * (side * rad);
                    ref var k = ref knots[r * Cols + c];
                    k.At = at + off;
                    k.Tone = r == Rows - 1 ? -0.42f : 0;
                }
            }
            loom.Weave(knots, Rows, Cols, part, piece, 0.2f);

            // The hand, out of the cuff: the back of it, the fingers and the thumb.
            var reach = (hand - elbow).Unit;
            loom.Rod(Mix(elbow, hand, 0.7f), hand, 1.05f, 1.15f, Coat.Flesh, part, (byte)(piece + 2), 0.6f, -0.04f);
            loom.Rod(hand - reach * 0.3f, hand + reach * 1.1f, 1.45f, 1.1f, Coat.Flesh, part, (byte)(piece + 2), 1.5f, 0.04f);
        }
    }
}

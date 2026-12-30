using System;
using System.Runtime.CompilerServices;

namespace Game.Client
{
    // How the dragon's flesh is laid and lit (the look trial, Docs/RedDragon.md 9). A limb does not paint its dots: it leaves
    // what lies there (which way it faces, how far round its limb, which coat) and flows into the flesh it grows out of.
    // Only when the whole body lies there is it lit, as one body: its back to the light, its belly away from it, its wings
    // and neck throwing shadows, and only then are its scales cut into it.
    static partial class RedDragonArt
    {
        // The four parts of the new look, each of which can be left out to be seen by itself.
        [Flags]
        public enum Trait { None = 0, OneBody = 1, Light = 2, Shape = 4, Scales = 8, All = 15 }
        public static Trait Traits = Trait.All;

        // From its darkest, a red violet, to its brightest, an orange.
        static readonly Rgba[] Flesh = Palette("11040f", "1d0716", "2f0b1c", "45101f", "601820", "802522", "a83a29", "d9643c", "ffa56c");
        static readonly Rgba[] Plates = Palette("22061a", "4a0c17", "861f12", "c23f0e", "ea640f", "ff8c1c", "ffb23a", "ffd666", "fff0ac");
        static readonly Rgba[] PlatesDim = Palette("180613", "2b0a17", "471119", "66191a", "85261a", "a53a1c", "c25626", "d97a3c", "f0a565");
        // Those under its trunk, without fire: a shade below its throat's.
        static readonly Rgba[] PlatesLow = Palette("1e0618", "3c0b18", "6c1912", "983212", "bd4c16", "d96a20", "e88a32", "f0a854", "f8cc88");
        static readonly Rgba[] Sail = Palette("14050f", "200713", "310b16", "460f17", "5e1517", "7b1f18", "9c301a", "c4481a", "ea701c");
        // Its eye: an ember, dark red at the corners.
        static readonly Rgba[] Iris = Palette("b01c0c", "e83a10", "ff7a24");
        static readonly Rgba[] Horn = Palette("16070f", "2a0f19", "451a21", "64292a", "864036", "a95d48", "c98262", "e6ae86", "ffdcb4");

        // How its scales lie: none, great plates (its back, its shoulders), those of its neck and tail, the small ones of its legs.
        enum Scaled : byte { Bare, Great, Row, Small }

        // What lies at a dot.
        struct Dot
        {
            public float X, Y, Z, V, U, Along, Tone, Far, Joint, Under;
            public Coat Coat;
            public Scaled Scaled;
            public sbyte Part;
            public byte Mass, Columns;
            public bool Belly, Lean, Plated;
        }

        // The same as MathF's, but laid straight into the loops that ask them for every dot: in the browser each of those is a
        // call of its own.
        static class Quick
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Max(float a, float b) => a > b ? a : b;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Min(float a, float b) => a < b ? a : b;
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Abs(float a) => a < 0 ? -a : a;
            // For what lies within an int.
            [MethodImpl(MethodImplOptions.AggressiveInlining)] public static float Floor(float a) { int whole = (int)a; return a < whole ? whole - 1 : whole; }
        }

        sealed partial class Canvas
        {
            readonly Dot[] _dots = new Dot[RedDragonArt.Width * RedDragonArt.Height];
            // How dark it is and how much stands in the light's way, worked out once for every two dots by two.
            readonly float[] _dark = new float[RedDragonArt.Width / 2 + 1], _shade = new float[RedDragonArt.Width / 2 + 1];
            readonly float[] _shadeDepth = new float[RedDragonArt.Width / 2 + 1];
            readonly int[] _shadeRow = new int[RedDragonArt.Width / 2 + 1];

            // What the next limbs are: which flesh they belong to (0 for none: horns, claws), how their scales lie,
            // how much they stand on the far side, and how deep they flow into what they grow out of (dots).
            public byte Mass = 1;
            public Scaled Scales = Scaled.Row;
            // How far it is seen from before, its breast to the eye.
            public float Before;
            public float Far, Melt = 11, Glint;

            // Which parts of the look are on, read once for a drawing.
            bool New, _one, _lights, _shape, _cut;
            // The light, and how far up a way goes, by the canvas itself.
            readonly float _lightX = Light.X, _lightY = Light.Y, _lightZ = Light.Z, _upR = UpR, _upF = UpF;

            void Choose()
            {
                New = Traits != Trait.None;
                _one = (Traits & Trait.OneBody) != 0;
                _lights = (Traits & Trait.Light) != 0;
                _shape = (Traits & Trait.Shape) != 0;
                _cut = (Traits & Trait.Scales) != 0;
            }

            public float AwayOf(float side) => Quick.Max(0, side * LeftAway);

            public override void Limb(Bone3 a, Bone3 b, float ra, float rb, Coat coat, int part, Bone3 back, float from, float to, float belly = -2, float near = 0)
            {
                if (New) Muscle(a, b, ra, rb, 0, 0.4f, coat, part, back, from, to, belly, near);
                else base.Limb(a, b, ra, rb, coat, part, back, from, to, belly, near);
            }

            // A limb that swells by so much where its muscle is thickest, `most` of the way along it.
            public void Muscle(Bone3 a, Bone3 b, float ra, float rb, float swell, float most, Coat coat, int part, Bone3 back, float from, float to, float belly = -2, float near = 0)
            {
                var p = On(a);
                var q = On(b);
                bool melts = Mass != 0 && (coat == Coat.Hide || coat == Coat.Dark) && _one;
                float wa = ra * Px, wb = rb * Px, ws = swell * Px, thick = Quick.Max(wa, wb) + Quick.Max(0, ws);
                float melt = melts ? Quick.Min(Melt, thick * 0.9f) : 0, skirt = melt * 0.55f, wide = thick + skirt;
                int x0 = Math.Max(1, (int)(Quick.Min(p.X, q.X) - wide)), x1 = Math.Min(Width - 2, (int)(Quick.Max(p.X, q.X) + wide) + 1);
                int y0 = Math.Max(1, (int)(Quick.Min(p.Y, q.Y) - wide)), y1 = Math.Min(Height - 2, (int)(Quick.Max(p.Y, q.Y) + wide) + 1);
                if (x1 < x0 || y1 < y0) return;
                Grow(x0, y0, x1, y1);
                float ex = q.X - p.X, ey = q.Y - p.Y, long2 = ex * ex + ey * ey, per = long2 < 0.01f ? 0 : 1 / long2;
                var seenBack = Seen(back.Unit);
                var seenSide = Seen(Bone3.Cross((b - a).Unit, back).Unit);
                byte mass = melts ? Mass : (byte)0;
                // As many scales round it as it is thick, so that they are of one size.
                byte columns = (byte)Math.Max(2, (int)(thick * 1.57f / (Scales == Scaled.Great ? 8.5f : Scales == Scaled.Small ? 3.6f : 6) + 0.5f));
                // How far along the body a dot is: where it lies on the limb itself, its round ends too.
                float whole3 = (b - a).Length * Px;
                var seenWay = whole3 < 0.5f ? default : Seen((b - a).Unit) * (1 / whole3);
                float steep = Quick.Abs(ey), reach = steep > 0.5f ? wide * MathF.Sqrt(long2) / steep + 1 : 0;
                float before = 1 / Quick.Max(0.05f, most), beyond = 1 / Quick.Max(0.05f, 1 - most);
                var depths = Depth;
                var dots = _dots;
                float wide2 = wide * wide, turn = wb - wa, down = q.Z - p.Z;
                bool swells = ws != 0, plated = belly > -1.9f;
                for (int y = y0; y <= y1; y++)
                {
                    float py = y + 0.5f - p.Y;
                    int row = y * Width, from0 = x0, to0 = x1;
                    if (steep > 0.5f)
                    {
                        // Only as far to each side as the limb is wide here, not over all the square it lies across.
                        float middle = p.X + py * ex / ey;
                        from0 = Math.Max(x0, (int)(middle - reach));
                        to0 = Math.Min(x1, (int)(middle + reach) + 1);
                    }
                    for (int x = from0; x <= to0; x++)
                    {
                        float px = x + 0.5f - p.X;
                        float t = (px * ex + py * ey) * per;
                        t = t < 0 ? 0 : t > 1 ? 1 : t;
                        float dx = px - ex * t, dy = py - ey * t, d2 = dx * dx + dy * dy;
                        if (d2 > wide2) continue;
                        float r = wa + turn * t;
                        if (swells)
                        {
                            float f = t < most ? 1 - t * before : (t - most) * beyond;
                            r += ws * (1 - f * f) * (1 - f * f);
                        }
                        if (r < 0.3f) continue;
                        int i = row + x;
                        float was = depths[i], axis = p.Z + down * t + near;
                        // Too far behind what lies there even at its nearest.
                        if (axis + r < was - melt) continue;
                        bool over = d2 > r * r;
                        float nx, ny, nz, depth, on;
                        if (over)
                        {
                            // Past its rim it runs down into the flesh behind it, and is nothing without it.
                            if (melt <= 0 || was < -1e8f || dots[i].Mass != mass || d2 > (r + skirt) * (r + skirt)) continue;
                            float d = MathF.Sqrt(d2);
                            depth = axis - (d - r) * 1.3f;
                            if (depth < was - melt) continue;
                            nx = dx / d * 0.8f; ny = -dy / d * 0.8f; nz = 0.6f;
                            on = t;
                        }
                        else
                        {
                            nx = dx / r; ny = -dy / r; nz = MathF.Sqrt(Quick.Max(0, 1 - nx * nx - ny * ny));
                            depth = axis + nz * r;
                            on = t + (nx * seenWay.X + ny * seenWay.Y + nz * seenWay.Z) * r;
                        }
                        float apart = depth - was, share = 1, joint = 0;
                        if (melt > 0 && was > -1e8f && dots[i].Mass == mass && apart < melt && apart > -melt)
                        {
                            float h = 1 - Quick.Abs(apart) / melt;
                            // Two links of one tail face the same way and are no joint: only where they do not is there one.
                            ref Dot there = ref dots[i];
                            joint = h * Quick.Min(1, Quick.Max(0, 0.94f - (nx * there.X + ny * there.Y + nz * there.Z)) * 4);
                            share = 0.5f + 0.5f * apart / melt;
                            depths[i] = Quick.Max(depth, was) + h * h * melt * 0.25f;
                        }
                        else if (apart <= 0) continue;
                        else depths[i] = depth;
                        ref Dot dot = ref dots[i];
                        float v = nx * seenBack.X + ny * seenBack.Y + nz * seenBack.Z, u = nx * seenSide.X + ny * seenSide.Y + nz * seenSide.Z;
                        // The root of its neck is a wide round: its plates go down it no quicker than down the breast beside it.
                        float along = from + (to - from) * (plated && on < 0 && from > 7 && to < from ? on * 0.35f : on), under = v - belly;
                        if (share < 1)
                        {
                            float kept = 1 - share;
                            nx = nx * share + dot.X * kept; ny = ny * share + dot.Y * kept; nz = nz * share + dot.Z * kept;
                            float whole = 1 / MathF.Sqrt(nx * nx + ny * ny + nz * nz + 1e-6f);
                            dot.X = nx * whole; dot.Y = ny * whole; dot.Z = nz * whole;
                            joint = Quick.Max(joint, dot.Joint * kept);
                            dot.Far = Far * share + dot.Far * kept;
                            dot.Joint = joint;
                            if (plated && dot.Plated)
                            {
                                // Neck and trunk wear one row of plates: where they meet, each is counted a little from both.
                                v = v * share + dot.V * kept;
                                u = (Quick.Abs(u) * share + Quick.Abs(dot.U) * kept) * ((share < 0.5f ? dot.U : u) < 0 ? -1 : 1);
                                along = along * share + dot.Along * kept;
                                under = under * share + dot.Under * kept;
                                if (share < 0.5f || over)
                                {
                                    dot.V = v; dot.U = u; dot.Along = along; dot.Under = under;
                                    dot.Belly = Bellied(under, along, u, to);
                                    continue;
                                }
                            }
                            if (share < 0.5f || over) continue;
                        }
                        else
                        {
                            dot.X = nx; dot.Y = ny; dot.Z = nz;
                            dot.Far = Far;
                            dot.Joint = 0;
                        }
                        dot.V = v; dot.U = u;
                        dot.Along = along;
                        dot.Under = under;
                        dot.Plated = plated;
                        dot.Belly = plated && Bellied(under, along, u, to);
                        dot.Coat = coat;
                        dot.Part = (sbyte)part;
                        dot.Mass = mass;
                        dot.Scaled = Scales;
                        dot.Columns = columns;
                        dot.Lean = thick < 5;
                        dot.Tone = Glint;
                    }
                }
            }

            // Which plate a dot lies on, and how far down it: they are as close on its breast as on its neck, and hang at
            // their middle. Seen from before it, where its neck comes straight out, that hang is taken back: or they would lie
            // about its snout in rings, like a collar.
            float Row(float along, float u)
            {
                float breast = (along - 7.3f) * 0.8f;
                return along * 1.2f + (0.42f - 1.7f * Before) * u * u + (breast < 0 ? 0 : breast > 1 ? 2 : breast * 2);
            }

            // Whether the dot beside one is on the plate over it.
            bool Begins(int beside, float row)
            {
                ref Dot dot = ref _dots[beside];
                return Depth[beside] > -1e8f && dot.Plated && dot.Belly && Quick.Floor(Row(dot.Along, dot.U)) == Quick.Floor(row) - 1;
            }

            // Whether so little of a plate is left at a dot, between a limb and the rim, that it would be only a bright thread.
            bool Sliver(int i) => Run(i, RedDragonArt.Width) < 4 || Run(i, 1) < 4;

            // How many dots of plate lie in one line through a dot, counted no further than is asked.
            int Run(int i, int step)
            {
                int run = 1;
                for (int k = 1; k < 4 && Plate(i - step * k); k++) run++;
                for (int k = 1; run < 4 && Plate(i + step * k); k++) run++;
                return run;
            }

            bool Plate(int i) => i >= 0 && i < Depth.Length && Depth[i] > -1e8f && _dots[i].Plated && _dots[i].Belly;

            // Whether a dot that lies so far round from its flank is one of its plates.
            bool Bellied(float under, float along, float u, float to)
            {
                // Its breast is the widest of it: the plates there do not reach so far round.
                under += 0.08f * Quick.Max(0, 1 - Quick.Abs(along - 8));
                // Seen from before it they are a column down its middle, with its hide on both sides.
                if (Before > 0 && along < 10) under = Quick.Max(under, (Quick.Abs(u) - 1 + 0.38f * Before) * 0.8f);
                if (under >= 0 || along <= 7.4f) return under < 0;
                // Each plate of its belly ends round against its flank.
                float plate = Row(along, u);
                plate = (plate - Quick.Floor(plate)) * 2 - 1.1f;
                return under < -0.1f * plate * plate - (to < 12.5f ? 1.2f * Quick.Max(0, along - 11.2f) : 0);
            }

            public override void Plate(Bone3 a, Bone3 b, Bone3 tip, Coat coat, int part, float near)
            {
                if (!New) { base.Plate(a, b, tip, coat, part, near); return; }
                Bone3 p = On(a), q = On(b), o = On(tip);
                int x0 = Math.Max(1, (int)Quick.Min(p.X, Quick.Min(q.X, o.X))), x1 = Math.Min(Width - 2, (int)Quick.Max(p.X, Quick.Max(q.X, o.X)) + 1);
                int y0 = Math.Max(1, (int)Quick.Min(p.Y, Quick.Min(q.Y, o.Y))), y1 = Math.Min(Height - 2, (int)Quick.Max(p.Y, Quick.Max(q.Y, o.Y)) + 1);
                float area = (q.X - p.X) * (o.Y - p.Y) - (o.X - p.X) * (q.Y - p.Y);
                if (Quick.Abs(area) < 0.8f || x1 < x0 || y1 < y0) return;
                Grow(x0, y0, x1, y1);
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f - p.X, py = y + 0.5f - p.Y;
                        float w1 = (px * (o.Y - p.Y) - (o.X - p.X) * py) / area, w2 = ((q.X - p.X) * py - px * (q.Y - p.Y)) / area;
                        if (w1 < -0.02f || w2 < -0.02f || w1 + w2 > 1.02f) continue;
                        float depth = p.Z + (q.Z - p.Z) * w1 + (o.Z - p.Z) * w2 + near;
                        int i = y * Width + x;
                        if (depth <= Depth[i]) continue;
                        Depth[i] = depth;
                        ref Dot dot = ref _dots[i];
                        dot = default;
                        dot.Coat = coat;
                        dot.Part = (sbyte)part;
                        dot.Far = Far;
                        dot.Along = w2 * 3;
                        dot.Lean = true;
                        // Dark where it grows from its back, lit along its fore edge.
                        dot.Tone = 1 + (_lights ? 0.13f + 0.12f * w2 + (w1 < 0.24f ? 0.3f : 0) : 0.05f + 0.75f * w2 + (w1 < 0.35f ? 0.12f : -0.08f));
                    }
                }
            }

            // A skin stretched between two fingers from the wrist, its free edge drawn in between them. `body` of it is
            // its flank's: there the skin takes on the hide it grows out of.
            public void Web(Bone3 root, Bone3 one, Bone3 two, float scallop, int part, bool torn, float seed, bool body = false)
            {
                if (!New) { WebOld(root, one, two, scallop, part, torn, seed); return; }
                Bone3 a = On(root), b = On(one), c = On(two);
                int x0 = Math.Max(1, (int)Quick.Min(a.X, Quick.Min(b.X, c.X))), x1 = Math.Min(Width - 2, (int)Quick.Max(a.X, Quick.Max(b.X, c.X)) + 1);
                int y0 = Math.Max(1, (int)Quick.Min(a.Y, Quick.Min(b.Y, c.Y))), y1 = Math.Min(Height - 2, (int)Quick.Max(a.Y, Quick.Max(b.Y, c.Y)) + 1);
                float area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
                if (Quick.Abs(area) < 0.5f || x1 < x0 || y1 < y0) return;
                Grow(x0, y0, x1, y1);
                var normal = Seen(Bone3.Cross(one - root, two - root).Unit);
                if (normal.Z < 0) normal = normal * -1;
                float offAt = 0.5f + 0.12f * Wave(seed * 5), light = Bone3.Dot(normal, Light), sag = body ? 0 : 3;
                bool lit = _lights;
                float per = 1 / area, w1On = (c.Y - a.Y) * per, w2On = -(b.Y - a.Y) * per;
                for (int y = y0; y <= y1; y++)
                {
                    // Only the dots of this row that lie between its three sides.
                    float py = y + 0.5f - a.Y, w1At = -(c.X - a.X) * py * per - (a.X - 0.5f) * w1On, w2At = (b.X - a.X) * py * per - (a.X - 0.5f) * w2On;
                    float low = x0, high = x1;
                    Within(w1At, w1On, ref low, ref high);
                    Within(w2At, w2On, ref low, ref high);
                    Within(1 - w1At - w2At, -w1On - w2On, ref low, ref high);
                    int last = Math.Min(x1, (int)high + 1);
                    for (int x = Math.Max(x0, (int)low); x <= last; x++)
                    {
                        float w1 = w1At + x * w1On, w2 = w2At + x * w2On;
                        if (w1 < 0 || w2 < 0) continue;
                        float r = w1 + w2;
                        if (r > 1) continue;
                        float u = r < 1e-4f ? 0.5f : w2 / r, bow = 4 * u * (1 - u), rim = 1 - scallop * bow;
                        if (r > rim) continue;
                        // A broken wing's skin has gone from its edge in.
                        if (torn && r > rim - 0.34f + 0.3f * PixelNoise.Value((int)(u * 9), (int)(seed * 7), 41) + 0.05f * PixelNoise.Value(x, y, 3)) continue;
                        // It hangs a little behind the fingers that hold it.
                        float depth = a.Z + (b.Z - a.Z) * w1 + (c.Z - a.Z) * w2 - sag * bow * r;
                        int i = y * Width + x;
                        if (depth <= Depth[i]) continue;
                        Depth[i] = depth;
                        ref Dot dot = ref _dots[i];
                        dot = default;
                        dot.X = normal.X; dot.Y = normal.Y; dot.Z = normal.Z;
                        dot.Coat = Coat.Skin;
                        dot.Part = (sbyte)part;
                        dot.Far = Far;
                        dot.U = u; dot.Along = r;
                        float vein = Quick.Abs(u - 0.5f - 0.1f * Wave(r * 9 + seed)) * r, tone, warm = -1;
                        if (lit)
                        {
                            // Folds run from the wrist out: one side of each lit and the other dark, deeper by the fingers.
                            float fold = Wave((u + 0.05f * Wave(r * 5 + seed)) * 9.4f + seed);
                            tone = 0.24f + 0.2f * Quick.Max(0, light) + 0.2f * bow * r + 0.09f * fold * Quick.Min(1, r * 1.6f) - (u < 0.14f || u > 0.86f ? 0.1f : 0) - (r < 0.3f && scallop > 0 ? (0.3f - r) * 0.4f : 0);
                            if (body) tone = 0.34f + 0.16f * Quick.Max(0, light) + 0.05f * fold - 0.12f * u;
                            // The light behind it comes through where it is thinnest, in a few places by its rim.
                            else if (scallop > 0)
                            {
                                float off = u - offAt, glow = 1 - off * off * 16 - (rim - r) * 7 + 0.5f * PixelNoise.Value((int)(u * 11), (int)(r * 13), (int)(seed * 13) + 5);
                                tone += 0.16f * Quick.Max(0, 1 - (rim - r) * 3.4f) * bow;
                                warm = glow;
                            }
                            if (vein < 0.016f && !body) tone += Look.Bare(part) ? 0.4f : -0.09f;
                        }
                        else
                        {
                            tone = 0.2f + 0.45f * light + 0.26f * bow - 0.2f * r;
                            if (vein < 0.018f) tone += Look.Bare(part) ? 0.4f : -0.18f;
                            warm = (r / rim - 0.72f) * 3.2f * bow - 0.35f + 0.5f * PixelNoise.Value((int)(u * 7), (int)(r * 6), (int)(seed * 13) + 5);
                        }
                        dot.Tone = tone;
                        dot.V = warm;
                    }
                }
            }

            // Draws a row in to where `at + x * on` is not under nothing.
            static void Within(float at, float on, ref float low, ref float high)
            {
                if (Quick.Abs(on) < 1e-6f) { if (at < 0) high = low - 2; return; }
                float x = -at / on;
                if (on > 0) low = Quick.Max(low, Quick.Min(x, 1e5f)); else high = Quick.Min(high, Quick.Max(x, -9));
            }

            // A sine near enough for the folds of a skin, a good deal quicker than a true one.
            static float Wave(float x)
            {
                x *= 0.1591549f;
                x -= Quick.Floor(x + 0.5f);
                return 8 * x - 16 * x * Quick.Abs(x);
            }

            // ---- Lit as one body ----

            const int Reaches = 11;
            // The places it looks through toward the light: how far left and up on the picture, and how much nearer the eye.
            static readonly int[] _reachX = new int[Reaches], _reachY = new int[Reaches];
            static readonly float[] _reachZ = new float[Reaches];

            static Canvas()
            {
                for (int k = 0; k < Reaches; k++)
                {
                    float far = 1.5f + (k + 1) * 3.1f;
                    _reachX[k] = (int)(Light.X * far - 0.5f);
                    _reachY[k] = (int)(Light.Y * far + 0.5f);
                    _reachZ[k] = Light.Z * far;
                }
            }

            // What stands between a dot and the light: 0 for nothing, 1 for all of it.
            float Shade(int x, int y, float depth)
            {
                float hit = 0;
                var depths = Depth;
                int[] acrosses = _reachX, ups = _reachY;
                var nearer = _reachZ;
                for (int k = 0; k < acrosses.Length; k++)
                {
                    int sx = x + acrosses[k], sy = y - ups[k];
                    // Past the last of the dragon nothing stands.
                    if (sx < _minX || sy < _minY) break;
                    float over = depths[sy * RedDragonArt.Width + sx] - (depth + nearer[k]);
                    if (over > 2.5f && over < 46) { hit += over > 5 ? 0.5f : 0.3f; if (hit >= 1) return 1; }
                }
                return hit;
            }

            // How much a dot lies in a hollow of what is about it.
            float Hollow(int i, float depth)
            {
                float sum = 0;
                var depths = Depth;
                var about = _about;
                for (int k = 0; k < about.Length; k++)
                {
                    int j = i + about[k];
                    if ((uint)j >= (uint)depths.Length) continue;
                    float over = depths[j] - depth - 1.5f;
                    if (over > 0) sum += over > 9 ? 9 : over;
                }
                return sum * (1 / 36f);
            }

            static readonly int[] _about =
            {
                -5, 5, -5 * RedDragonArt.Width, 5 * RedDragonArt.Width, -3 - 3 * RedDragonArt.Width, 3 - 3 * RedDragonArt.Width, -3 + 3 * RedDragonArt.Width, 3 + 3 * RedDragonArt.Width,
            };

            public override void End(PixelImage into, bool white)
            {
                if (!New) { base.End(into, white); return; }
                bool one = _one;
                const int wide = RedDragonArt.Width;
                var depths = Depth;
                var dots = _dots;
                var page = into.Pixels;
                var edge = white ? Rgba.White : Edge;
                Array.Clear(_shadeRow, 0, _shadeRow.Length);
                int x0 = Math.Max(1, _minX - 1), x1 = Math.Min(wide - 2, _maxX + 1), y1 = Math.Min(Height - 2, _maxY + 1);
                for (int y = Math.Max(1, _minY - 1); y <= y1; y++)
                {
                    int i = y * wide + x0;
                    float l = depths[i - 1], at = depths[i];
                    for (int x = x0; x <= x1; x++, i++)
                    {
                        float r = depths[i + 1], u = depths[i - wide], d = depths[i + wide], left = l, here = at;
                        l = at; at = r;
                        float across = left > r ? left : r, down = u > d ? u : d, near = across > down ? across : down;
                        if (here < -1e8f)
                        {
                            if (near > -1e8f) page[i] = edge;
                            continue;
                        }
                        if (white) { page[i] = edge; continue; }
                        ref Dot dot = ref dots[i];
                        float jump = near - here;
                        if (jump > 4)
                        {
                            if (one && dot.Mass != 0)
                            {
                                // Within one flesh only what truly stands apart is parted by a line.
                                int by = near == left ? i - 1 : near == r ? i + 1 : near == u ? i - wide : i + wide;
                                jump = dots[by].Mass == dot.Mass ? jump * 0.5f : jump * 0.9f;
                            }
                            if (jump > 7) { page[i] = edge; continue; }
                        }
                        var ink = Lit(ref dot, x, y, i, here, u < here - 7);
                        page[i] = jump > 4 ? ink.Mix(edge, 0.5f) : ink;
                    }
                }
            }

            static int Rung(float tone, int count)
            {
                int step = (int)(tone * count);
                return step < 0 ? 0 : step >= count ? count - 1 : step;
            }

            Rgba Lit(ref Dot dot, int x, int y, int i, float depth, bool rim)
            {
                float light = dot.X * _lightX + dot.Y * _lightY + dot.Z * _lightZ;
                bool lit = _lights;
                float dark = 0;
                if (lit)
                {
                    // Four dots share theirs, so long as they lie on one surface.
                    int at = x >> 1;
                    float shade;
                    if (_shadeRow[at] == (y >> 1) + 1 && Quick.Abs(_shadeDepth[at] - depth) < 4)
                    {
                        shade = _shade[at];
                        dark = _dark[at];
                    }
                    else
                    {
                        shade = Shade(x, y, depth);
                        dark = 0.13f * shade + 0.24f * Quick.Min(0.7f, Hollow(i, depth));
                        _shadeRow[at] = (y >> 1) + 1; _shadeDepth[at] = depth; _shade[at] = shade; _dark[at] = dark;
                    }
                    dark += 0.12f * dot.Far;
                    // In a shadow it is lit from no side.
                    if (light > 0) light *= 1 - 0.6f * shade;
                }
                int part = dot.Part;
                switch (dot.Coat)
                {
                    case Coat.Star: return _shape ? Iris[dot.Along < 0.2f ? 0 : dot.Along < 0.4f ? 1 : dot.Along < 0.7f ? 2 : 1] : Star[Step(light * 0.55f + 0.1f)];
                    case Coat.Tooth: return Bony[Math.Max(4, Step(light + 0.5f))];
                    case Coat.Mouth: return Paint(Coat.Mouth, part, light, 1, 0, dot.Along, false, x, y, 6);
                    case Coat.Nail:
                        return Marked(Nail[Step(light * 0.8f + 0.1f - dark * 0.9f)], part, Step(light), x, y, dot.U * 3, dot.Along);
                    case Coat.Skin:
                    {
                        if (!lit)
                        {
                            int rung = Step(dot.Tone);
                            var old = dot.V > 0.62f ? Belly[4] : dot.V > 0.42f ? Belly[3] : dot.V > 0.3f ? Skin[6] : Skin[Math.Min(rung, 5)];
                            return Marked(old, part, rung, x, y, dot.U * 5, dot.Along * 5);
                        }
                        float tone = dot.Tone - dark * 0.55f;
                        int step = Math.Min(6, Rung(tone, 9));
                        var color = dot.V > 1.12f && dark < 0.2f ? Plates[5] : dot.V > 0.86f ? Plates[dark < 0.2f ? 4 : 3] : dot.V > 0.62f ? Sail[7] : Sail[step];
                        return Marked(color, part, step, x, y, dot.U * 5, dot.Along * 5);
                    }
                    case Coat.Bony:
                    {
                        float ring = dot.Along * 3.2f - Quick.Floor(dot.Along * 3.2f);
                        if (!lit) return Marked(Bony[Step(dot.Tone > 0 ? dot.Tone - 1 : light * 0.85f + (ring < 0.3f ? -0.28f : 0.02f))], part, Step(light), x, y, dot.U * 3, dot.Along);
                        float tone = dot.Tone > 0 ? dot.Tone - 1 - dark + (rim ? 0.16f : 0) : (rim ? 0.42f : 0.3f) + 0.42f * light + (ring < 0.3f ? -0.16f : 0.03f) - dark;
                        int step = Rung(tone, 9);
                        return Marked(Horn[step], part, step * 6 / 8, x, y, dot.U * 3, dot.Along);
                    }
                }
                if (lit) dark -= dot.Tone + (rim && dark < 0.2f ? 0.15f : 0);
                return Hided(ref dot, light, dark, x, y, i);
            }

            // Its hide and the plates of its breast.
            Rgba Hided(ref Dot dot, float light, float dark, int x, int y, int i)
            {
                bool lit = _lights, cut = _cut;
                if (!lit && !cut) return Paint(dot.Coat, dot.Part, light, dot.V, dot.U, dot.Along, dot.Belly, x, y, dot.Lean ? 4 : 14);
                float up = dot.Y * _upR + dot.Z * _upF;
                if (dot.Belly && !(cut && lit && Sliver(i))) return Plated(ref dot, light, dark, up, x, y, i);
                // Its back toward the light and its belly away from it, whatever the light on each limb by itself.
                float tone = lit
                    ? 0.165f + 0.47f * Quick.Max(-0.15f, light) + 0.09f * up + 0.06f * dot.V - dark * 1.1f
                    : Math.Min(0.99f, (light - (dot.V < -0.2f ? 0.14f : 0)) * 0.76f + 0.13f);
                if (dot.Coat == Coat.Dark) tone -= 0.1f;
                if (lit && cut && dot.Mass != 0)
                {
                    // A crease where one muscle goes under the next, and on the crown of each a small hard gleam.
                    if (dot.Joint > 0.45f) tone -= Quick.Min(0.12f, (dot.Joint - 0.45f) * 0.4f);
                    if (light > 0.84f && dark < 0.12f) tone += Quick.Min(0.1f, (light - 0.84f) * 1.2f);
                }
                int part = dot.Part;
                bool open = part >= 0 && (Look.Has(part) || Look.Bare(part)) && Look.Lit != part;
                if (cut)
                {
                    bool seam = false;
                    float chance = 0;
                    if (dot.Scaled != Scaled.Bare || open) tone += Scale(ref dot, tone, out seam, out chance);
                    if (seam && open)
                    {
                        // Bared, the fire shows in every seam; broken, only in a crack here and there.
                        int rung = Math.Max(0, Rung(tone, 9));
                        if (Look.Has(part)) { if (chance > 0.66f) return Plates[Math.Min(4, 2 + rung / 3)]; }
                        else return Plates[Math.Min(6, 3 + rung / 2)];
                    }
                }
                else return Bricked(ref dot, tone, open, x, y);
                int step = Rung(tone, 9);
                return Marked((lit ? Flesh : HideNine)[step], part, step * 6 / 8, x, y, dot.U * 3, dot.Along);
            }

            // The reds it had, in as many steps as the new ones.
            static readonly Rgba[] HideNine = { Hide[0], Hide[1], Hide[2], Hide[3], Hide[4], Hide[4].Mix(Hide[5], 0.5f), Hide[5], Hide[5].Mix(Hide[6], 0.5f), Hide[6] };

            // The rows of scales it had, under the new light.
            Rgba Bricked(ref Dot dot, float tone, bool open, int x, int y)
            {
                float cell = dot.Along * 3.4f, row = Quick.Floor(cell), inRow = cell - row;
                float across = dot.U * (dot.Lean ? 2 : 3.4f) + (((int)row & 1) == 0 ? 0 : 0.5f), column = Quick.Floor(across), inColumn = across - column;
                bool seam = !dot.Lean && (inRow < 0.26f || inColumn < 0.18f);
                if (seam) tone -= 0.09f;
                else if (!dot.Lean && inRow > 0.62f && inColumn > 0.4f) tone += 0.06f;
                int step = Rung(tone, 9);
                if (seam && open)
                {
                    if (Look.Has(dot.Part)) { if (PixelNoise.Value((int)(row / 2), (int)column, 77) > 0.66f) return Plates[3]; }
                    else return Plates[Math.Min(6, 3 + step / 2)];
                }
                return Marked(Flesh[step], dot.Part, step * 6 / 8, x, y, dot.U * 3, dot.Along);
            }

            // Scales laid over one another toward its tail: what one adds to the light at this dot. Great ones on its back and
            // shoulders, a few along the ridge of its tail and neck, small ones in patches on its legs, and the rest left smooth.
            float Scale(ref Dot dot, float tone, out bool seam, out float chance)
            {
                var kind = dot.Scaled;
                float rows = dot.Part == 5 ? 0.85f : kind == Scaled.Small ? 3.6f : kind == Scaled.Great ? 1.75f : 2;
                // How far round its limb, from its back: an even measure of the angle without working one out.
                float sum = Quick.Abs(dot.U) + Quick.Abs(dot.V) + 1e-4f, round = dot.V >= 0 ? dot.U / sum : dot.U > 0 ? 2 - dot.U / sum : -2 - dot.U / sum;
                float cell = dot.Along * rows, row = Quick.Floor(cell), inRow = cell - row;
                float across = round * dot.Columns + (((int)row & 1) == 0 ? 0.5f : 0), column = Quick.Floor(across), off = across - column - 0.5f;
                // Each ends in a round tip over the next.
                float end = 1 - off * off * 1.6f;
                if (inRow > end)
                {
                    row += 1; inRow -= 1;
                    across = round * dot.Columns + (((int)row & 1) == 0 ? 0.5f : 0); column = Quick.Floor(across); off = across - column - 0.5f;
                    end = 1 - off * off * 1.6f;
                }
                float rest = end - inRow;
                chance = PixelNoise.Value((int)row, (int)column, 77);
                bool great = kind == Scaled.Great;
                seam = rest < (kind == Scaled.Small ? 0.24f : 0.15f);
                if (kind == Scaled.Bare) return 0;
                // Where they stop, they stop scale by scale.
                float patch = PixelNoise.Value((int)row >> 1, (int)column >> 1, 29);
                float shown = great ? dot.V + 0.2f : kind == Scaled.Row ? dot.V - 0.12f : dot.V * 0.5f + patch - 0.5f;
                float keep = Quick.Min(1, (shown + (chance - 0.5f) * 0.4f) * 6);
                if (keep <= 0) return 0;
                keep *= Quick.Max(0, 1 - dot.Joint * 0.3f) * (tone > 0.4f ? 1 : tone > 0.26f ? 0.85f : 0.7f);
                if (seam) return (great ? -0.3f : -0.2f) * keep;
                if (rest > (kind == Scaled.Small ? 0.55f : 0.42f)) return (chance - 0.5f) * 0.07f * keep;
                // In the shade only the tips are left of them, dim but as sharp as in the light.
                if (tone < 0.26f) return Quick.Min(0.42f, (patch > 0.45f ? 0.36f : 0.25f) - Quick.Min(tone, 0.12f)) * keep;
                // The tip of each stands up to the light; in a few clusters it catches it whole.
                return (tone > 0.36f && patch > (great ? 0.35f : 0.5f) ? 0.3f : 0.14f) * keep;
            }

            // The plates of its throat and breast, each broad and bright, hanging a little at its middle, dark where the next begins.
            Rgba Plated(ref Dot dot, float light, float dark, float up, int x, int y, int i)
            {
                bool cut = _cut, lit = _lights;
                float long_ = cut ? Row(dot.Along, dot.U) : dot.Along * 1.75f, band = long_ - Quick.Floor(long_);
                // Seen from before it the plates lie so close that the dark between two would fall between the dots.
                if (cut && band >= 0.17f && (Begins(i - RedDragonArt.Width, long_) || Begins(i - 1, long_) && Begins(i + RedDragonArt.Width - 1, long_) || Begins(i + 1, long_) && Begins(i + RedDragonArt.Width + 1, long_))) band = 0;
                // And where they bend away under it the dark would be a broad patch: it is only ever a line under the plate above.
                if (cut && Before > 0 && band < 0.17f && band > 0 && !Begins(i - RedDragonArt.Width * 2, long_) && !Begins(i - 2, long_) && !Begins(i + 2, long_)) band = 0.9f;
                // The fire climbs plate by plate: the topmost it has reached only begins to glow.
                float heat = !cut ? dot.Along - 7.2f + 7.4f * Look.Fire : Quick.Floor(long_) + 1 - Row(7.2f - 7.4f * Look.Fire, 0);
                bool burns = Look.Fire > 0 && heat > 0 || Look.Bare(9);
                // Under its body it glows no more.
                float under = (dot.Along - 7.5f) * 0.8f;
                under = under < 0 ? 0 : under > 1 ? 1 : under;
                float side = Quick.Abs(dot.U), tone = 0.5f + (lit ? 0.24f : 0.4f) * light - dark * (lit && cut ? 0.5f : 0.8f);
                if (cut)
                {
                    if (band < 0.17f) tone -= burns ? 0.55f : 0.55f - 0.3f * under;
                    else if (band > 0.8f) tone -= 0.1f;
                    else if (band < 0.5f) tone += 0.13f - 0.06f * under;
                    // A broad plate has a keel: one half of it a little toward the light.
                    if (under < 0.5f) tone += dot.X < 0.1f ? 0.04f : -0.05f;
                    if (Before > 0.3f && dot.U >= 0 != _dots[i - 1].U >= 0 && _dots[i - 1].Belly) tone -= 0.2f;
                }
                else tone += band < 0.2f ? -0.4f : band > 0.72f ? 0.1f : 0;
                // Dark at its sides, where it goes under the hide.
                if (cut) tone -= 0.2f * Quick.Max(0, side - 0.5f);
                else if (side > 0.9f) tone -= 0.2f;
                if (cut && dot.Under > -0.09f) tone -= 0.16f;
                // The ground it stands over throws some of its own fire back up at it.
                if (lit) tone += dot.Along > 12.5f ? under * -0.14f : under * (0.3f * Quick.Max(0, 0.35f - dot.Y) - 0.1f);
                // Its fire is brightest up its throat: the belly only smoulders, or it would be one flat band.
                if (burns && cut) tone -= 0.2f * under;
                int step = Rung(tone, 9);
                Rgba color;
                if (burns && cut && under > 0.5f && band < 0.17f) color = PlatesDim[Math.Min(step, 2)];
                else if (burns) color = Hot[Math.Min(6, step * 7 / 9 + 1)];
                else if (!lit) color = Belly[step * 7 / 9];
                else color = under > 0.5f ? PlatesLow[step] : Plates[step];
                return Marked(color, 9, step * 6 / 8, x, y, dot.U * 3, dot.Along);
            }
        }
    }
}

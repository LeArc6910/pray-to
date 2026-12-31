using System;

namespace Game.Client
{
    // What one of the silk mother's marks is made of: the same thing is drawn inside its filling, as it lands and on the
    // floor after it.
    enum SilkKind : byte
    {
        None,
        // A leg's point: a dark scratch at the middle, silk springing off one side of it.
        Claw,
        // A web spun out of one knot: six threads of unlike length, then joined.
        Web,
        // A bundle of slack threads from knot to knot, drawn tight at once, parting in the middle.
        Bundle,
        // The same, tied across like a net.
        Lace,
        // One thick thread hung from the roof, with fibres coming off it.
        Hung,
        // One thread of the great net: its knots light one after another.
        Hunt,
        // The way she runs or swings: one bowed thread she draws along.
        Path,
        // One cell of the web: threads that meet at both its ends, a shiver running along them.
        Cell,
        // One of her own legs laid over the floor: three joints and a claw.
        Leg,
        // A foreleg swung across: three long rips.
        Rake,
        // Her fangs shutting from both sides.
        Fangs,
        // A way of the great net: its cross-threads redden from the middle out and part.
        Net,
        // The way she tears out of it.
        Tear,
        // Venom that only splashes, and venom that stays.
        Splash,
        Slime,
        // Her own weight: eight feet round an empty middle.
        Fall,
        // All the floor but close round her.
        Quake,
    }

    // One mark as it is drawn: what it is, its size and width in tiles (as judged) and the way the blow came (degrees).
    readonly struct SilkMark
    {
        public readonly SilkKind Kind;
        public readonly float Size, Width, Way;
        public readonly int Seed;
        // The last of its row, or the heavier of two.
        public readonly bool Big;
        // Which side its silk springs to (1 or -1); a claw's lit notch goes by it too.
        public readonly int Side;
        // One of the bands that follow her eight legs: their claws show at its end, one after another as they did.
        public readonly bool Claws;

        public SilkMark(SilkKind kind, float size, float width, float way, int seed, bool big, int side, bool claws)
        {
            Kind = kind;
            (Size, Width, Way) = (size, width, way);
            (Seed, Big, Side, Claws) = (seed, big, side, claws);
        }
    }

    // The silk mother's marks, blows and scars, in place of the shared burning shape (Docs/EffectReview/silk_mother.md): no
    // sheet of light over the whole shape. The true edge is lit for a blink and cut away from its ends, a faint wash goes
    // from the middle first, and what is left is thread, claw or venom. Rows upwards, as a texture wants them.
    static class SilkBlowArt
    {
        static readonly Rgba White = new Rgba(244, 248, 248), Silk = new Rgba(204, 216, 220), Grey = new Rgba(142, 154, 166), Dim = new Rgba(92, 100, 114);
        static readonly Rgba Ink = new Rgba(22, 14, 32), Violet = new Rgba(62, 40, 88), Lilac = new Rgba(128, 96, 164);
        static readonly Rgba Sap = new Rgba(206, 246, 128), Venom = new Rgba(122, 190, 70), Moss = new Rgba(66, 118, 48), Bog = new Rgba(30, 62, 30);
        static readonly Rgba Red = new Rgba(255, 150, 120), Dust = new Rgba(150, 132, 112), Stone = new Rgba(84, 74, 78);

        // How long a blow's picture lasts, in seconds.
        public const float Seconds = 0.5f;

        static float U(float t, float from, float to) => Math.Clamp((t - from) / (to - from), 0, 1);
        static float Out(float u) => 1 - (1 - u) * (1 - u);
        static float Rnd(int seed, int i, int salt) => PixelNoise.Value(seed * 31 + i, i * 17 + salt, salt);
        static float Sin(float turn) => (float)Math.Sin(turn);
        static float Cos(float turn) => (float)Math.Cos(turn);
        const float Pi = (float)Math.PI;

        // A field's pixels by where they lie from the mark's own place (y up); only what is inside the shape is written.
        struct Cloth
        {
            public HazardField Field;
            public byte[] Buffer;
            // Nothing where the filling has not been yet (255 for all), nothing this near the edge.
            public int Filled, Edge;
            public float Tile;

            // A fixed width in art pixels as this field has it: the great shapes are drawn at half or a quarter of the size.
            public float Fine(float wide) => Math.Max(1, wide / Field.Scale);

            public void Dot(float x, float y, Rgba c, float alpha)
            {
                int px = (int)Math.Floor(Field.OriginX + x), py = (int)Math.Floor(Field.OriginY - y);
                if (px < 0 || py < 0 || px >= Field.Width || py >= Field.Height) return;
                int i = py * Field.Width + px;
                if (Field.Depth[i] < Edge || Field.Fill[i] > Filled) return;
                Lay(Buffer, ((Field.Height - 1 - py) * Field.Width + px) * 4, c, alpha);
            }

            public void Line(float x0, float y0, float x1, float y1, Rgba c, float alpha, float wide0 = 1, float wide1 = -1)
            {
                if (alpha <= 0) return;
                if (wide1 < 0) wide1 = wide0;
                float dx = x1 - x0, dy = y1 - y0, far = Math.Max(Math.Abs(dx), Math.Abs(dy));
                float long_ = (float)Math.Sqrt(dx * dx + dy * dy);
                if (long_ < 0.01f) { Dot(x0, y0, c, alpha); return; }
                float nx = -dy / long_, ny = dx / long_;
                int steps = (int)far + 1;
                if (wide0 > 1.5f || wide1 > 1.5f) steps = (int)(far * 1.5f) + 1;
                for (int i = 0; i <= steps; i++)
                {
                    float u = i / (float)steps, x = x0 + dx * u, y = y0 + dy * u, wide = wide0 + (wide1 - wide0) * u;
                    if (wide <= 1.5f) { Dot(x, y, c, alpha); continue; }
                    for (float v = -wide / 2; v <= wide / 2; v += 0.7f) Dot(x + nx * v, y + ny * v, c, alpha);
                }
            }

            // Along (from the mark's place) and across its way.
            public (float X, float Y) At(float along, float across) => (Field.Cos * along - Field.Sin * across, Field.Sin * along + Field.Cos * across);

            public void Run(float a0, float v0, float a1, float v1, Rgba c, float alpha, float wide0 = 1, float wide1 = -1)
            {
                var (x0, y0) = At(a0, v0);
                var (x1, y1) = At(a1, v1);
                Line(x0, y0, x1, y1, c, alpha, wide0, wide1);
            }

            public void Disc(float x, float y, float r, Rgba c, float alpha)
            {
                for (float dy = -r; dy <= r; dy++)
                    for (float dx = -r; dx <= r; dx++)
                        if (dx * dx + dy * dy <= r * r + 0.3f) Dot(x + dx, y + dy, c, alpha);
            }

            // A bubble: a thin rim with a light on its shoulder.
            public void Bubble(float x, float y, float r, Rgba c, float alpha)
            {
                for (float a = 0; a < 2 * Pi; a += 0.9f / Math.Max(1, r)) Dot(x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r, c, alpha);
                Dot(x - r * 0.4f, y + r * 0.4f, White, alpha);
            }
        }

        // Over what is there already, or alone where there is nothing.
        static void Lay(byte[] to, int at, Rgba c, float alpha)
        {
            if (alpha <= 0) return;
            alpha = Math.Min(1, alpha);
            float under = to[at + 3] / 255f, all = alpha + under * (1 - alpha), keep = under * (1 - alpha);
            to[at] = (byte)((c.R * alpha + to[at] * keep) / all);
            to[at + 1] = (byte)((c.G * alpha + to[at + 1] * keep) / all);
            to[at + 2] = (byte)((c.B * alpha + to[at + 2] * keep) / all);
            to[at + 3] = (byte)(255 * all);
        }

        // ---- While it fills ----

        // Over the shared warning, only where its front has already been: how it grows, its front and its edge stay as they are.
        public static void Warn(HazardField field, in SilkMark mark, float progress, byte[] buffer)
        {
            if (mark.Kind == SilkKind.None || progress <= 0) return;
            var cloth = new Cloth { Field = field, Buffer = buffer, Filled = (int)(progress * 255) - field.Front, Edge = 4, Tile = TileArt.Size / (float)field.Scale };
            if (cloth.Filled <= 0) return;
            float p = progress, R = mark.Size * cloth.Tile, W = mark.Width * cloth.Tile;
            // Slack, then tight at the end.
            float loose = 1 - U(p, 0.55f, 0.96f) * U(p, 0.55f, 0.96f);
            switch (mark.Kind)
            {
                case SilkKind.Claw: WarnClaw(cloth, mark, p, R); break;
                case SilkKind.Web: WarnWeb(cloth, mark, p, R); break;
                case SilkKind.Bundle:
                case SilkKind.Lace:
                    Strands(cloth, mark, R, W, loose, 0.75f, 0, p);
                    if (mark.Claws) ClawTips(cloth, R, W, p, 0.9f);
                    break;
                case SilkKind.Hung: WarnHung(cloth, mark, R, W, p); break;
                case SilkKind.Hunt: Knots(cloth, mark, R, W, p, 1); break;
                case SilkKind.Path: Bowed(cloth, mark, R, W, loose, p, 0.8f); break;
                case SilkKind.Cell: Cells(cloth, mark, R, W, loose * 0.8f, -1, 0.7f); break;
                case SilkKind.Leg: Leg(cloth, mark, R, W, 0.78f, 0.85f, 1); break;
                case SilkKind.Rake: Rips(cloth, mark, R, p, 0.55f, false); break;
                case SilkKind.Fangs: FangPair(cloth, mark, R, Half(field) * (0.86f - 0.52f * p), 0.85f, false); break;
                case SilkKind.Net:
                case SilkKind.Tear: CrossThreads(cloth, mark, R, p, -1, 0.8f); break;
                case SilkKind.Splash: WarnVenom(cloth, mark, R, p, false); break;
                case SilkKind.Slime: WarnVenom(cloth, mark, R, p, true); break;
                case SilkKind.Fall: Feet(cloth, mark, R, 0, p, 0.75f); break;
                case SilkKind.Quake: Rays(cloth, mark, R, W, 0, p, 0.6f); break;
            }
        }

        static float Half(HazardField field) => field.Turn / 2;

        // A small cross where the point will go in, and claws round it whose left and right light by turns.
        static void WarnClaw(Cloth cloth, SilkMark mark, float p, float R)
        {
            float arm = Math.Max(4, R * 0.16f);
            cloth.Line(-arm - 1, 0, arm + 1, 0, Ink, 0.9f, 3);
            cloth.Line(0, -arm - 1, 0, arm + 1, Ink, 0.9f, 3);
            cloth.Line(-arm, 0, arm, 0, White, 1);
            cloth.Line(0, -arm, 0, arm, White, 1);
            for (int side = -1; side <= 1; side += 2)
                for (int k = -1; k <= 1; k++)
                {
                    float turn = (side > 0 ? 0 : Pi) + k * 0.5f, far = R * 0.84f, near = R * (0.56f + 0.06f * Math.Abs(k));
                    bool lit = side == mark.Side;
                    cloth.Line(Cos(turn) * far, Sin(turn) * far, Cos(turn - side * 0.12f) * near, Sin(turn - side * 0.12f) * near, lit ? White : Violet, lit ? 0.95f : 0.8f, lit ? 3.2f : 2.4f, 1);
                }
        }

        static void WarnWeb(Cloth cloth, SilkMark mark, float p, float R)
        {
            for (int i = 0; i < 6; i++)
            {
                float way = WebWay(mark.Seed, i), far = R * WebReach(mark.Seed, i) * 0.95f, bend = 0.5f * (1 - p) * ((i & 1) == 0 ? 1 : -1);
                Curl(cloth, 0, 0, way, far, bend, i % 2 == 0 ? Silk : Grey, 0.7f, 1);
            }
            // The knot at its heart, lit only just before.
            float lit = U(p, 0.72f, 0.9f);
            cloth.Disc(0, 0, 2.2f + 1.6f * lit, Ink, 0.85f);
            cloth.Disc(0, 0, 1.2f + 1.5f * lit, lit > 0 ? White : Grey, 1);
        }

        static float WebWay(int seed, int i) => (i + 0.5f * (Rnd(seed, i, 401) - 0.5f)) * Pi / 3 + 6.2f * Rnd(seed, 0, 402);
        static float WebReach(int seed, int i) => 0.52f + 0.44f * Rnd(seed, i, 403);

        // A thread from a place, bending as it goes.
        static void Curl(Cloth cloth, float x, float y, float way, float length, float bend, Rgba c, float alpha, float wide)
        {
            const int parts = 5;
            for (int k = 0; k < parts; k++)
            {
                float turn = way + bend * (k / (float)parts - 0.3f), nx = x + Cos(turn) * length / parts, ny = y + Sin(turn) * length / parts;
                cloth.Line(x, y, nx, ny, c, alpha, wide * (1 - 0.4f * k / parts));
                x = nx;
                y = ny;
            }
        }

        // Threads of unlike thickness gathered at both ends and apart in the middle. broken: how much of the middle is gone.
        static void Strands(Cloth cloth, SilkMark mark, float L, float W, float loose, float alpha, float broken, float p)
        {
            bool lace = mark.Kind == SilkKind.Lace;
            int n = W < 3.2f * cloth.Tile ? 4 : 5, heavy = 1 + mark.Seed % (n - 2);
            int parts = Math.Clamp((int)(L / 8), 8, 44);
            // A short one has no room to hang.
            float give = Math.Min(W, L * 0.3f);
            for (int j = 0; j < n; j++)
            {
                float lie = 2f * j / (n - 1) - 1, own = Rnd(mark.Seed, j, 411), hang = (0.04f + 0.1f * own) * give * loose * ((j & 1) == 0 ? 1 : -1);
                var c = j == heavy ? White : j % 2 == 0 ? Silk : Grey;
                // Tight, they all but lie on the line. Each parts at its own place.
                float apart = lie * give * (0.08f + 0.26f * loose), split = 0.5f + 0.22f * (Rnd(mark.Seed, j, 413) - 0.5f), gone = broken * (0.7f + 0.6f * own);
                float last = 0, lastU = 0;
                for (int k = 1; k <= parts; k++)
                {
                    float u = k / (float)parts, belly = Sin(Pi * u);
                    float v = apart * belly * (1.5f - 0.5f * belly) + hang * Sin(Pi * u * (1.5f + own)) * belly;
                    if (Math.Abs((u + lastU) / 2 - split) * 2 >= gone) cloth.Run(L * lastU, last, L * u, v, c, alpha * (j == heavy ? 1 : 0.8f), j == heavy ? cloth.Fine(2) : 1);
                    last = v;
                    lastU = u;
                }
            }
            if (!lace) return;
            // Tied across, each tie bellied one way.
            float step = Math.Max(8, give * 0.4f);
            int tie = 0;
            for (float a = step; a < L - step * 0.6f; a += step, tie++)
            {
                float u = a / L, half = give * 0.3f * (0.3f + 0.7f * loose) * Sin(Pi * u);
                if (Math.Abs(u - 0.5f) * 2 < broken || Rnd(mark.Seed, tie, 412) < 0.2f) continue;
                float sag = step * 0.3f;
                cloth.Run(a, -half, a + sag, 0, Grey, alpha * 0.6f);
                cloth.Run(a + sag, 0, a, half, Grey, alpha * 0.6f);
            }
        }

        // A few torn lengths of thread left along a band.
        static void Lengths(Cloth cloth, SilkMark mark, float L, float W, int n, float alpha)
        {
            for (int i = 0; i < n; i++)
            {
                float a = L * (i + 0.2f + 0.6f * Rnd(mark.Seed, i, 414)) / n, v = (Rnd(mark.Seed, i, 415) - 0.5f) * W * 0.5f;
                var (x, y) = cloth.At(a, v);
                float way = (float)Math.Atan2(cloth.Field.Sin, cloth.Field.Cos) + (Rnd(mark.Seed, i, 416) - 0.5f) * 1.2f + (i % 2 == 0 ? 0 : Pi);
                Curl(cloth, x, y, way, cloth.Tile * (0.8f + 0.9f * Rnd(mark.Seed, i, 417)), (Rnd(mark.Seed, i, 418) - 0.5f) * 2.6f, i % 3 == 0 ? Silk : Grey, alpha, 1);
            }
        }

        // The narrowing claws at a band's end, left then right, as each leg's was.
        static void ClawTips(Cloth cloth, float L, float W, float p, float alpha)
        {
            for (int pair = 0; pair < 2; pair++)
                for (int side = -1; side <= 1; side += 2)
                {
                    bool lit = p > 0.35f + 0.15f * (pair * 2 + (side > 0 ? 1 : 0));
                    float tip = L * 0.985f - pair * W * 0.34f, back = tip - W * 0.3f;
                    cloth.Run(back, side * W * 0.38f, tip, side * W * 0.16f, lit ? Lilac : Violet, alpha, W * 0.07f + cloth.Fine(2), 1);
                    cloth.Run(back, side * W * 0.38f, tip, side * W * 0.16f, lit ? Silk : Ink, alpha, W * 0.055f, 1);
                }
        }

        // A single thick thread down the middle, and short fibres that all fall the same way.
        static void WarnHung(Cloth cloth, SilkMark mark, float L, float W, float p)
        {
            float shake = 1.5f * (1 - p);
            int parts = Math.Clamp((int)(L / 14), 8, 30);
            for (int k = 0; k < parts; k++)
                cloth.Run(L * k / parts, shake * Sin(k * 1.7f), L * (k + 1) / parts, shake * Sin((k + 1) * 1.7f), k % 4 == 3 ? Grey : Silk, 0.85f, cloth.Fine(1.8f));
            Fibres(cloth, mark, L, W, 0, 0.65f);
        }

        static void Fibres(Cloth cloth, SilkMark mark, float L, float W, float fallen, float alpha)
        {
            int n = Math.Clamp((int)(L / 18), 5, 26);
            for (int i = 0; i < n; i++)
            {
                float a = L * (i + 0.8f * Rnd(mark.Seed, i, 421)) / n, v = (Rnd(mark.Seed, i, 422) - 0.5f) * W * 0.75f;
                var (x, y) = cloth.At(a, v);
                float length = cloth.Tile * (0.35f + 0.4f * Rnd(mark.Seed, i, 423));
                y -= fallen * cloth.Tile;
                cloth.Line(x, y + length / 2, x + 1.5f, y - length / 2, i % 3 == 0 ? Silk : Grey, alpha);
            }
        }

        // The net's own knots along a line, lighting one after another as it fills.
        static void Knots(Cloth cloth, SilkMark mark, float L, float W, float p, float alpha)
        {
            float step = 2.1f * cloth.Tile, r = Math.Max(1.6f, cloth.Tile * 0.16f);
            cloth.Run(0, 0, L, 0, Silk, 0.75f * alpha, cloth.Fine(1.6f));
            int n = 0;
            for (float a = step; a < L; a += step, n++)
            {
                float lean = (n & 1) == 0 ? 1 : -1;
                cloth.Run(a - step * 0.35f, W * 0.42f * lean, a, 0, Grey, 0.7f * alpha);
                cloth.Run(a + step * 0.3f, -W * 0.42f * lean, a, 0, Grey, 0.7f * alpha);
                bool lit = a / L < p * p;
                var (x, y) = cloth.At(a, 0);
                cloth.Disc(x, y, r + 1, Ink, 0.85f * alpha);
                cloth.Disc(x, y, r, lit ? White : Grey, alpha);
            }
        }

        // One long bow from end to end that straightens as she comes.
        static void Bowed(Cloth cloth, SilkMark mark, float L, float W, float loose, float p, float alpha)
        {
            const int parts = 14;
            float bow = W * 0.36f * loose * mark.Side;
            for (int j = 0; j < 3; j++)
            {
                float off = (j - 1) * W * 0.11f, last = 0;
                for (int k = 1; k <= parts; k++)
                {
                    float u = k / (float)parts, v = (bow + off) * Sin(Pi * u);
                    cloth.Run(L * (k - 1) / parts, last, L * u, v, j == 1 ? White : Grey, alpha * (j == 1 ? 1 : 0.7f), j == 1 ? cloth.Fine(1.7f) : 1);
                    last = v;
                }
            }
        }

        // Three or four threads that meet at both ends; front (0 to 1, under 0 for none): where the shiver is now.
        static void Cells(Cloth cloth, SilkMark mark, float L, float W, float loose, float front, float alpha)
        {
            const int threads = 4, parts = 48;
            for (int j = 0; j < threads; j++)
            {
                // Behind the shiver only a couple are left.
                bool stays = j == 1 || j == 2;
                float lie = (j / (threads - 1f) - 0.5f) * W * 0.74f, last = 0;
                for (int k = 1; k <= parts; k++)
                {
                    float u = k / (float)parts, v = lie * Sin(Pi * u) - loose * W * 0.12f * Sin(Pi * u), near = 0;
                    if (front >= 0)
                    {
                        near = Math.Max(0, 1 - Math.Abs(u - front) / 0.22f);
                        v += near * near * W * 0.085f * Sin((u - front) * 26 + j * 0.7f);
                    }
                    float own = front < 0 ? alpha : u > front + 0.2f ? 0.25f * alpha : near > 0 ? alpha : stays ? alpha * 0.55f : 0;
                    cloth.Run(L * (k - 1) / parts, last, L * u, v, near > 0.5f ? White : stays ? Silk : Grey, own, near > 0.75f ? cloth.Fine(1.3f) : 1);
                    last = v;
                }
            }
            for (int end = 0; end <= 1; end++)
            {
                var (x, y) = cloth.At(end == 0 ? 5 : L - 5, 0);
                cloth.Disc(x, y, 2, front < 0 ? Grey : Silk, alpha);
            }
        }

        // One of her legs seen from above, from the body out: thigh, shin and claw, bent at two joints.
        static void Leg(Cloth cloth, SilkMark mark, float L, float W, float alpha, float edge, float shown)
        {
            float s = mark.Side, w = W;
            Span<float> a = stackalloc float[] { 0, 0.3f, 0.36f, 0.66f, 0.71f, 0.985f };
            Span<float> v = stackalloc float[] { -0.05f, 0.2f, 0.19f, -0.17f, -0.15f, 0 };
            Span<float> wide = stackalloc float[] { 0.2f, 0.26f, 0.34f, 0.17f, 0.25f, 0.02f };
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < 5; k++)
                {
                    if (a[k] > shown) break;
                    float grow = pass == 0 ? cloth.Fine(2.4f) : 0;
                    cloth.Run(L * a[k], w * v[k] * s, L * a[k + 1], w * v[k + 1] * s, pass == 0 ? Lilac : Ink, pass == 0 ? alpha * edge * 0.8f : alpha, w * wide[k] + grow, w * wide[k + 1] + grow);
                }
            // Hairs off the shin, and the claw's shadow narrowing at its end.
            for (int k = 0; k < 7; k++)
            {
                float u = 0.4f + 0.07f * k, at = w * (0.19f - 0.36f * (u - 0.36f) / 0.3f) * s, out_ = (k & 1) == 0 ? 1 : -1;
                if (u > shown) break;
                cloth.Run(L * u, at, L * (u + 0.03f), at + out_ * w * 0.2f, Violet, alpha, 1.4f, 1);
            }
            for (int side = -1; side <= 1; side += 2)
                cloth.Run(L * 0.86f, side * w * 0.3f, L * 0.985f, side * 1.5f, Violet, alpha * edge, 2.6f, 1);
        }

        // Three long rips the way the foreleg goes round. p: how much of the way it has gone.
        static void Rips(Cloth cloth, SilkMark mark, float R, float p, float alpha, bool struck)
        {
            float half = Half(cloth.Field), turn = (float)Math.Atan2(cloth.Field.Sin, cloth.Field.Cos);
            for (int j = 0; j < 3; j++)
            {
                float far = R * (0.5f + 0.17f * j), from = -half * (0.9f - 0.1f * j), to = from + (half * (1.75f - 0.1f * j)) * p;
                int parts = 16;
                for (int k = 0; k < parts; k++)
                {
                    float u0 = k / (float)parts, u1 = (k + 1f) / parts, a0 = turn + mark.Side * (from + (to - from) * u0), a1 = turn + mark.Side * (from + (to - from) * u1);
                    float r0 = far * (1 - 0.16f * u0) + 2 * Rnd(mark.Seed, k + j * 20, 431), r1 = far * (1 - 0.16f * u1) + 2 * Rnd(mark.Seed, k + 1 + j * 20, 431), wide = 1 + 3.6f * Sin(Pi * (0.1f + 0.85f * u0));
                    cloth.Line(Cos(a0) * r0, Sin(a0) * r0, Cos(a1) * r1, Sin(a1) * r1, Ink, alpha, wide + 1.6f);
                    cloth.Line(Cos(a0) * r0, Sin(a0) * r0, Cos(a1) * r1, Sin(a1) * r1, struck ? White : Violet, struck ? alpha : alpha * 0.9f, struck ? Math.Max(1, wide * 0.4f) : wide);
                }
            }
        }

        // A pair of fangs from the wedge's two sides, bent inward, open this far (radians from its middle).
        static void FangPair(Cloth cloth, SilkMark mark, float R, float open, float alpha, bool struck, bool faint = false)
        {
            float turn = (float)Math.Atan2(cloth.Field.Sin, cloth.Field.Cos);
            for (int side = -1; side <= 1; side += 2)
            {
                const int parts = 24;
                for (int pass = faint ? 1 : 0; pass < 2; pass++)
                    for (int k = 0; k < parts; k++)
                    {
                        float u0 = k / (float)parts, u1 = (k + 1f) / parts;
                        float r0 = R * (0.3f + 0.52f * u0), r1 = R * (0.3f + 0.52f * u1);
                        // Out from its root, then in to the point.
                        float a0 = turn + side * (open * (1 - 0.72f * u0 * u0) + 0.1f * Sin(Pi * u0)), a1 = turn + side * (open * (1 - 0.72f * u1 * u1) + 0.1f * Sin(Pi * u1));
                        // Rounded at its root, a needle at its end.
                        float thick = R * (faint ? 0.05f : 0.095f) * Math.Min(1, (float)Math.Sqrt(0.12f + u0 * 5)) * (1 - u0), rim = cloth.Fine(2.6f) * Math.Min(1, (1 - u0) * 3);
                        cloth.Line(Cos(a0) * r0, Sin(a0) * r0, Cos(a1) * r1, Sin(a1) * r1, pass == 0 ? (struck ? White : Lilac) : struck && u0 > 0.6f ? White : Ink, alpha, pass == 0 ? thick + rim : thick);
                    }
                float tip = turn + side * open * 0.28f;
                if (!faint) cloth.Disc(Cos(tip) * R * 0.82f, Sin(tip) * R * 0.82f, struck ? cloth.Fine(2.5f) : cloth.Fine(1.4f) * 0.8f, struck ? White : Sap, alpha);
            }
        }

        // The great net's cross-threads inside a wedge: silk, then red as the filling passes, then parted. gone: under 0 while
        // it fills; else seconds since it fell.
        static void CrossThreads(Cloth cloth, SilkMark mark, float R, float p, float gone, float alpha)
        {
            float half = Half(cloth.Field), turn = (float)Math.Atan2(cloth.Field.Sin, cloth.Field.Cos), step = 1.9f * cloth.Tile;
            const float way = Pi / 4;
            int ways = Math.Max(1, (int)Math.Round(2 * half / way));
            int n = 0;
            for (float r = step; r < R; r += step, n++)
            {
                float share = r / R, since = gone < 0 ? (p - share) * 2.2f : 1;
                float torn = gone < 0 ? U(since, 0.35f, 0.9f) * 0.45f : 0.3f + 0.7f * U(gone, 0.03f + 0.12f * share, 0.2f + 0.2f * share);
                var c = gone >= 0 ? (gone < 0.05f + 0.14f * share ? White : Grey) : since > 0.12f ? Red : Silk;
                float own = gone < 0 ? alpha * (1 - 0.35f * torn) * (cloth.Field.Scale > 2 ? 0.65f : 1) : alpha * (1 - U(gone, 0.16f, 0.42f));
                if (torn >= 1) continue;
                for (int i = 0; i < ways; i++)
                {
                    // From spoke to spoke, sagging in toward the middle; parted, its two ends curl back.
                    float from = turn - half + 2 * half * i / ways, wide = 2 * half / ways, part = 0.5f + 0.24f * (Rnd(mark.Seed, n * 9 + i, 441) - 0.5f);
                    const int parts = 8;
                    for (int k = 0; k < parts; k++)
                    {
                        float u0 = k / (float)parts, u1 = (k + 1f) / parts, mid = (u0 + u1) / 2;
                        if (Math.Abs(mid - part) < torn * 0.5f) continue;
                        float bend0 = r * (1 - 0.1f * Sin(Pi * u0)) - torn * step * 0.7f * U(1 - Math.Abs(u0 - part) * 2, 0.2f, 1), bend1 = r * (1 - 0.1f * Sin(Pi * u1)) - torn * step * 0.7f * U(1 - Math.Abs(u1 - part) * 2, 0.2f, 1);
                        float a0 = from + wide * u0, a1 = from + wide * u1;
                        cloth.Line(Cos(a0) * bend0, Sin(a0) * bend0, Cos(a1) * bend1, Sin(a1) * bend1, c, own, 1);
                    }
                }
            }
        }

        // How far venom reaches each way: lobes, longer the way it was thrown.
        static float Lobe(in SilkMark mark, float turn, float squash)
        {
            float wave = 0.09f * Sin(turn * 3 + mark.Seed) + 0.06f * Sin(turn * 5 + mark.Seed * 1.7f) + 0.03f * Sin(turn * 9 + mark.Seed * 0.6f);
            float along = Cos(turn - mark.Way * Pi / 180);
            return 1 + wave + squash * (along > 0 ? 0.55f * along * along * along : -0.22f * along * along) - squash * 0.18f * (1 - along * along);
        }

        // Slime creeping out behind the front, with bubbles of all sizes; where it will stay, its dark rim as well.
        static void WarnVenom(Cloth cloth, SilkMark mark, float R, float p, bool stays)
        {
            float reach = p * R;
            if (stays)
            {
                // The rim it will have, from the middle out as the filling goes.
                float shown = U(p, 0.45f, 1);
                for (float a = 0; a < 2 * Pi; a += 0.8f / R)
                {
                    // In runs of unlike length and depth, never a second ring beside the front.
                    float wave = Sin(a * 4 + mark.Seed) + 0.7f * Sin(a * 7 + mark.Seed * 0.3f), r = Math.Min(reach - 3, R * 0.86f) * (0.9f + 0.075f * wave);
                    if (wave < -0.55f) continue;
                    float deep = cloth.Fine(5) * Math.Min(1, wave + 0.6f) + 1;
                    cloth.Line(Cos(a) * (r - deep), Sin(a) * (r - deep), Cos(a) * r, Sin(a) * r, Bog, 0.8f * shown);
                    if (wave > 0.5f) cloth.Dot(Cos(a) * (r - deep - 1), Sin(a) * (r - deep - 1), Venom, 0.7f * shown);
                }
            }
            int n = (int)(5 + R * 0.12f);
            for (int i = 0; i < n; i++)
            {
                float a = 2.4f * i + mark.Seed, far = R * 0.85f * (float)Math.Sqrt((i + 0.6f) / n), grown = U(p, far / R, far / R + 0.3f);
                if (grown <= 0) continue;
                float r = (1 + 3.2f * Rnd(mark.Seed, i, 451)) * grown;
                cloth.Disc(Cos(a) * far, Sin(a) * far, r, i % 3 == 0 ? Venom : Moss, 0.8f);
                if (r > 2) cloth.Bubble(Cos(a) * far, Sin(a) * far, r + 0.6f, Bog, 0.8f);
                cloth.Dot(Cos(a) * far - 1, Sin(a) * far + 1, Sap, 0.95f);
            }
        }

        // Which way each of her eight feet comes down, and how far its thread and its crack go.
        static float FootWay(int i) => (i < 4 ? 0 : Pi) + (i < 4 ? 1 : -1) * ((i % 4) * 0.62f - 0.93f);
        static float FootReach(int seed, int i) => (i % 4 == 0 || i % 4 == 3 ? 0.94f : 0.7f) - 0.12f * Rnd(seed, i, 461);

        // gone 0: threads from the middle to where each foot will be. The heart of it is left clear.
        static void Feet(Cloth cloth, SilkMark mark, float R, float gone, float p, float alpha)
        {
            for (int i = 0; i < 8; i++)
            {
                float way = FootWay(i), far = R * FootReach(mark.Seed, i), bend = (1 - p) * 0.9f * ((i & 1) == 0 ? 1 : -1);
                Curl(cloth, Cos(way) * R * 0.22f, Sin(way) * R * 0.22f, way, far - R * 0.22f, bend, i % 2 == 0 ? Silk : Grey, alpha, cloth.Fine(1.4f));
                cloth.Line(Cos(way) * far, Sin(way) * far, Cos(way) * (far - 5), Sin(way) * (far - 5), Violet, alpha, 1, 3);
            }
        }

        // Threads out from the hole in the middle to the end of the floor; gone: how much of each has snapped away.
        static void Rays(Cloth cloth, SilkMark mark, float R, float hole, float gone, float p, float alpha)
        {
            const int n = 26;
            for (int i = 0; i < n; i++)
            {
                float way = (i + 0.6f * Rnd(mark.Seed, i, 471)) * 2 * Pi / n, from = hole + (R - hole) * gone * (0.8f + 0.2f * Rnd(mark.Seed, i, 472)), to = R * (0.55f + 0.45f * Rnd(mark.Seed, i, 473));
                if (from >= to) continue;
                bool torn = gone > 0;
                cloth.Line(Cos(way) * from, Sin(way) * from, Cos(way) * to, Sin(way) * to, i % 3 == 0 ? Silk : Grey, alpha * (i % 3 == 0 ? 0.7f : 0.4f));
                if (torn) Curl(cloth, Cos(way) * from, Sin(way) * from, way + Pi, cloth.Tile * 1.3f, 2.6f * ((i & 1) == 0 ? 1 : -1), Silk, alpha * 0.8f, 1);
            }
        }

        // ---- As it lands ----

        // The blow at an age in seconds; false once it is over.
        public static bool Blow(HazardField field, in SilkMark mark, float age, float strength, byte[] buffer)
        {
            Array.Clear(buffer, 0, field.Width * field.Height * 4);
            if (age >= Seconds) return false;
            bool venom = mark.Kind == SilkKind.Splash || mark.Kind == SilkKind.Slime;
            Shape(field, mark.Kind, age, strength, venom ? Sap : White, venom ? Bog : Ink, buffer);
            var cloth = new Cloth { Field = field, Buffer = buffer, Filled = 255, Edge = 3, Tile = TileArt.Size / (float)field.Scale };
            float R = mark.Size * cloth.Tile, W = mark.Width * cloth.Tile, fade = 1 - U(age, 0.22f, Seconds);
            switch (mark.Kind)
            {
                case SilkKind.Claw:
                {
                    if (mark.Big) Wave(cloth, mark, R, age);
                    Scratch(cloth, mark, R, fade, age);
                    break;
                }
                case SilkKind.Web:
                    Spun(cloth, mark, R, age, fade);
                    break;
                case SilkKind.Bundle:
                case SilkKind.Lace:
                    if (age < 0.09f) cloth.Run(0, 0, R, 0, White, 1, cloth.Fine(2.6f));
                    Strands(cloth, mark, R, W, 0.2f + 1.1f * U(age, 0.07f, 0.4f), 0.85f * fade, U(age, 0.1f, 0.42f), 1);
                    break;
                case SilkKind.Hung:
                    if (age < 0.09f) cloth.Run(0, 0, R, 0, White, 1, cloth.Fine(3));
                    else Ends(cloth, R, U(age, 0.09f, 0.34f), Silk, fade, cloth.Fine(1.8f));
                    Fibres(cloth, mark, R, W, 1.1f * U(age, 0, Seconds), 0.9f * fade);
                    break;
                case SilkKind.Hunt:
                    Knots(cloth, mark, R, W, 1, fade * (1 - 0.6f * U(age, 0.08f, 0.25f)));
                    if (age < 0.09f) cloth.Run(0, 0, R, 0, White, 1, cloth.Fine(2.2f));
                    break;
                case SilkKind.Path:
                    Bowed(cloth, mark, R, W, 0.5f * Sin(age * 40) * (1 - U(age, 0, 0.35f)), 1, fade);
                    break;
                case SilkKind.Cell:
                    Cells(cloth, mark, R, W, 0, U(age, 0, 0.16f) * 1.25f, fade);
                    break;
                case SilkKind.Leg:
                {
                    Leg(cloth, mark, R, W, 0.95f * fade, age < 0.06f ? 1.2f : 0.9f, U(age, 0, 0.05f) + 0.2f);
                    // What it does is done at its point.
                    var (x, y) = cloth.At(R * 0.95f, 0);
                    float burst = U(age, 0.02f, 0.2f);
                    for (int i = 0; i < 7; i++)
                    {
                        float way = (float)Math.Atan2(field.Sin, field.Cos) + Pi + (i / 6f - 0.5f) * 2.5f, far = cloth.Tile * (0.6f + 1.4f * Rnd(mark.Seed, i, 481)) * Out(burst);
                        Curl(cloth, x, y, way, far, (i - 3) * 0.5f * burst, i % 2 == 0 ? White : Silk, fade, cloth.Fine(1.6f));
                    }
                    if (age < 0.1f) cloth.Run(R * 0.62f, 0, R, 0, White, 1 - age * 5, 1, 4);
                    break;
                }
                case SilkKind.Rake:
                    Rips(cloth, mark, R, Out(U(age, 0, 0.09f)), fade, age < 0.13f);
                    Torn(cloth, mark, R, age, fade);
                    break;
                case SilkKind.Fangs:
                    Bite(cloth, mark, R, age, fade);
                    break;
                case SilkKind.Net:
                case SilkKind.Tear:
                    CrossThreads(cloth, mark, R, 1, age, mark.Kind == SilkKind.Tear ? 0.75f : 0.9f);
                    Front(cloth, mark, R, Out(U(age, 0, 0.26f)), age);
                    break;
                case SilkKind.Splash:
                case SilkKind.Slime:
                    Splashed(cloth, mark, R, age, fade);
                    break;
                case SilkKind.Fall:
                    Fallen(cloth, mark, R, age, fade);
                    break;
                case SilkKind.Quake:
                    Rays(cloth, mark, R, W, Out(U(age, 0.05f, 0.45f)), 1, fade * 0.9f);
                    Pushed(cloth, mark, R, W, age);
                    break;
            }
            return true;
        }

        // The judged shape itself: its line whole for a blink, then cut away (a band's and a cell's from both ends, the others'
        // in eight places), and one faint wash that empties from the middle.
        static void Shape(HazardField field, SilkKind kind, float age, float strength, Rgba line, Rgba under, byte[] buffer)
        {
            bool band = field.Form == HazardForm.Band, ends = kind == SilkKind.Leg;
            float whole = kind == SilkKind.Cell || kind == SilkKind.Path ? 0.045f : 0.07f, cut = kind == SilkKind.Cell || kind == SilkKind.Path ? U(age, whole, 0.09f) : U(age, whole, 0.2f);
            // Venom and thread light the floor less than her weight does.
            float wash = (kind == SilkKind.Quake || kind == SilkKind.Net ? 0.2f : kind == SilkKind.Leg ? 0.06f : 0.26f) * strength * (1 - U(age, 0.02f, 0.12f)), hollow = 255 * U(age, 0, 0.1f);
            if (cut >= 1 && wash <= 0) return;
            int w = field.Width, h = field.Height;
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w * 4;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, depth = field.Depth[i];
                    if (depth == 0) continue;
                    int at = row + x * 4;
                    if (depth > 2)
                    {
                        if (wash <= 0) continue;
                        // Along a thread it lights the thread; elsewhere the middle goes first.
                        float here = band ? wash * (1.2f - 1.15f * field.Core[i] / 255f) : (field.Form == HazardForm.Circle ? field.Core[i] : field.Fill[i]) >= hollow ? wash : 0;
                        if (here > 0) HazardArt.Put(buffer, at, line, here);
                        continue;
                    }
                    if (cut >= 1) continue;
                    if (cut > 0)
                    {
                        float left;
                        if (band)
                        {
                            float u = field.Fill[i] / 255f;
                            // A leg's two end lines stay the longest: they say where its row stops.
                            left = ends ? (u > 0.97f || u < 0.03f ? 1 : 2 * Math.Abs(u - 0.5f)) : 1 - 2 * Math.Abs(u - 0.5f);
                        }
                        else
                        {
                            float turn = (float)Math.Atan2(field.OriginY - (y + 0.5f), x + 0.5f - field.OriginX) / (Pi / 4);
                            left = 2 * Math.Abs(turn - (float)Math.Round(turn));
                        }
                        if (left < cut) continue;
                    }
                    HazardArt.Put(buffer, at, depth == 1 ? line : under, depth == 1 ? 1 : 0.8f);
                }
            }
        }

        // What is left of a line cut at its middle: two ends drawing back.
        static void Ends(Cloth cloth, float L, float cut, Rgba c, float alpha, float wide)
        {
            float left = L * 0.5f * (1 - cut);
            if (left < 2) return;
            cloth.Run(0, 0, left, 0, c, alpha, wide, 1);
            cloth.Run(L, 0, L - left, 0, c, alpha, wide, 1);
        }

        // Where a leg's point went in: a long dark nick with a paler lip, the floor torn on from it, silk off one side.
        static void Scratch(Cloth cloth, SilkMark mark, float R, float alpha, float age)
        {
            float s = mark.Side, long_ = mark.Big ? 0.86f : 0.66f, lean = (float)(Math.PI * (s > 0 ? 0.36 : 0.64)), shown = U(age, 0, 0.05f);
            float tx = Cos(lean) * R * long_, ty = Sin(lean) * R * long_;
            cloth.Line(tx, ty, tx * (1 - shown), ty * (1 - shown), Lilac, alpha * 0.8f, 1, 5.4f);
            cloth.Line(tx, ty, tx * (1 - shown), ty * (1 - shown), Ink, alpha, 1, 3.6f);
            // Ripped on beyond the point.
            float x = 0, y = 0, way = lean + Pi;
            for (int k = 0; k < 4; k++)
            {
                way += (Rnd(mark.Seed, k, 491) - 0.5f) * 1.1f;
                float nx = x + Cos(way) * R * 0.15f, ny = y + Sin(way) * R * 0.15f;
                cloth.Line(x, y, nx, ny, Ink, alpha, 3 - 0.6f * k, 2.4f - 0.6f * k);
                x = nx;
                y = ny;
            }
            for (int i = 0; i < 5; i++)
            {
                float own = (s > 0 ? Pi : 0) + s * (0.75f - 0.42f * i), u = Out(U(age, 0.02f, 0.2f)), far = R * (0.45f + 0.35f * Rnd(mark.Seed, i, 492)) * u;
                Curl(cloth, 0, 0, own, far, (i - 2) * 0.7f * U(age, 0.05f, 0.4f), i % 2 == 0 ? White : Silk, alpha * (age < 0.2f ? 1 : 0.75f), cloth.Fine(1.5f));
            }
            if (age < 0.07f) cloth.Line(tx, ty, -tx * 0.5f, -ty * 0.5f, White, 1, 1, 2.2f);
        }

        // Only the last of a row throws one: out from the point, in broken lengths.
        static void Wave(Cloth cloth, SilkMark mark, float R, float age)
        {
            float u = U(age, 0.02f, 0.26f), r = R * Out(u);
            if (u >= 1) return;
            for (int i = 0; i < 12; i++)
            {
                // Shreds of silk driven before it, no two alike.
                float a = (i + 0.7f * Rnd(mark.Seed, i, 501)) * Pi / 6, wide = 0.12f + 0.24f * Rnd(mark.Seed, i, 502), at = r * (0.84f + 0.16f * Rnd(mark.Seed, i, 503));
                float mid = a + wide / 2;
                cloth.Line(Cos(a) * at * 0.96f, Sin(a) * at * 0.96f, Cos(mid) * at, Sin(mid) * at, i % 2 == 0 ? White : Silk, 1 - u * u, 1, cloth.Fine(2.2f - u));
                cloth.Line(Cos(mid) * at, Sin(mid) * at, Cos(a + wide) * at * 0.95f, Sin(a + wide) * at * 0.95f, i % 2 == 0 ? White : Silk, 1 - u * u, cloth.Fine(2.2f - u), 1);
            }
        }

        // Six threads thrown out, each its own length, then tied to one another; the knot in the middle comes undone.
        static void Spun(Cloth cloth, SilkMark mark, float R, float age, float alpha)
        {
            float thrown = Out(U(age, 0, 0.12f)), tied = U(age, 0.1f, 0.22f);
            for (int i = 0; i < 6; i++)
            {
                float a = WebWay(mark.Seed, i), far = R * WebReach(mark.Seed, i) * thrown;
                cloth.Line(0, 0, Cos(a) * far, Sin(a) * far, age < 0.12f ? White : Silk, alpha, cloth.Fine(age < 0.12f ? 2.2f : 1.2f), 1);
            }
            if (tied > 0) Tied(cloth, mark, R, tied, Silk, Grey, alpha);
            // Undone: one turn wound off it, wider and thinner.
            float loose = U(age, 0.02f, 0.3f);
            float lx = 0, ly = 0;
            for (int k = 1; k <= 22; k++)
            {
                float a = k * 0.62f + mark.Seed, r = (1.5f + k * 0.42f) * (0.7f + 1.3f * loose) * Math.Min(1.4f, R / 40), x = Cos(a) * r, y = Sin(a) * r;
                cloth.Line(lx, ly, x, y, k < 12 ? White : Silk, alpha * (1 - 0.5f * loose), 1.6f - 0.6f * loose);
                (lx, ly) = (x, y);
            }
        }

        // From thread to thread at uneven heights, each tie bellied toward the middle.
        static void Tied(Cloth cloth, SilkMark mark, float R, float share, Rgba c, Rgba d, float alpha)
        {
            for (int turn = 0; turn < 3; turn++)
                for (int i = 0; i < 6; i++)
                {
                    if (Rnd(mark.Seed, turn * 7 + i, 511) < 0.18f) continue;
                    int j = (i + 1) % 6;
                    float a = WebWay(mark.Seed, i), b = WebWay(mark.Seed, j) + (j == 0 ? 2 * Pi : 0), at = 0.34f + 0.24f * turn;
                    float ra = R * WebReach(mark.Seed, i) * at, rb = R * WebReach(mark.Seed, j) * at, m = (a + b) / 2, rm = (ra + rb) / 2 * 0.76f;
                    float mx = Cos(m) * rm, my = Sin(m) * rm, ax = Cos(a) * ra, ay = Sin(a) * ra;
                    float half = Math.Min(1, share * 2);
                    cloth.Line(ax, ay, ax + (mx - ax) * half, ay + (my - ay) * half, turn == 1 ? c : d, alpha);
                    if (share > 0.5f) cloth.Line(mx, my, mx + (Cos(b) * rb - mx) * (share * 2 - 1), my + (Sin(b) * rb - my) * (share * 2 - 1), turn == 1 ? c : d, alpha);
                }
        }

        // Behind a swung foreleg: silk ripped up out of the floor, all of it to the side it went.
        static void Torn(Cloth cloth, SilkMark mark, float R, float age, float alpha)
        {
            float half = Half(cloth.Field), turn = (float)Math.Atan2(cloth.Field.Sin, cloth.Field.Cos), u = Out(U(age, 0.03f, 0.32f));
            for (int i = 0; i < 12; i++)
            {
                float a = turn + mark.Side * half * (-0.85f + 1.7f * (i + Rnd(mark.Seed, i, 521)) / 12), r = R * (0.42f + 0.5f * Rnd(mark.Seed, i, 522));
                Curl(cloth, Cos(a) * r, Sin(a) * r, a + mark.Side * (1.2f + 0.5f * u), cloth.Tile * (0.7f + 0.7f * Rnd(mark.Seed, i, 523)) * u, mark.Side * 1.9f * u, i % 3 == 0 ? White : Silk, alpha, cloth.Fine(1.3f));
            }
        }

        // The fangs meet: teeth all along the wedge's edge, two white blades crossing, then the pair of them left in the floor
        // over split, dripping venom.
        static void Bite(Cloth cloth, SilkMark mark, float R, float age, float alpha)
        {
            float half = Half(cloth.Field), turn = (float)Math.Atan2(cloth.Field.Sin, cloth.Field.Cos), shut = Out(U(age, 0, 0.07f));
            // Split floor with venom in it, from where they met.
            float bx = Cos(turn) * R * 0.62f, by = Sin(turn) * R * 0.62f, run = Out(U(age, 0.03f, 0.16f));
            for (int i = 0; i < 7; i++)
            {
                float way = turn + (i / 6f - 0.5f) * 4.6f, x = bx, y = by;
                int parts = 3 + i % 2;
                for (int k = 0; k < parts; k++)
                {
                    way += (Rnd(mark.Seed, i * 5 + k, 531) - 0.5f) * 1.2f;
                    float step = R * (0.07f + 0.05f * Rnd(mark.Seed, i * 5 + k, 532)) * run, nx = x + Cos(way) * step, ny = y + Sin(way) * step;
                    cloth.Line(x, y, nx, ny, Bog, alpha, 4 - k, 3 - k * 0.7f);
                    cloth.Line(x, y, nx, ny, k == 0 ? Sap : Venom, alpha, 1.4f);
                    x = nx;
                    y = ny;
                }
            }
            for (int i = 0; i < 16; i++)
            {
                float far = R * 0.34f * (float)Math.Sqrt(Rnd(mark.Seed, i, 533)) * run, a = 6.28f * Rnd(mark.Seed, i, 534), fall = cloth.Tile * 0.5f * U(age, 0.08f, 0.4f);
                float r = 0.6f + 2.1f * Rnd(mark.Seed, i, 535) * (1 - far / R);
                cloth.Disc(bx + Cos(a) * far, by + Sin(a) * far - fall, r, i % 3 == 0 ? Sap : Venom, alpha);
            }
            FangPair(cloth, mark, R, half * (0.62f - 0.5f * shut) + (age > 0.12f ? half * 0.18f * U(age, 0.12f, 0.2f) : 0), alpha, age < 0.1f);
            // Its edge, bitten: short teeth pointing in.
            int teeth = Math.Max(5, (int)(2 * half * R / (cloth.Tile * 1.7f)));
            float bitten = 1 - U(age, 0.14f, 0.34f), size = Math.Max(3, Math.Min(cloth.Tile * 0.8f, R * 0.13f));
            for (int i = 0; i < teeth; i++)
            {
                float a = turn + half * (2 * (i + 0.5f) / teeth - 1), x = Cos(a) * (R - 2), y = Sin(a) * (R - 2);
                cloth.Line(x, y, x - Cos(a) * size, y - Sin(a) * size, White, bitten, size * 0.5f, 1);
            }
            for (int side = -1; side <= 1; side += 2)
                for (float r = R * 0.35f; r < R - size; r += size * 2.2f)
                {
                    float a = turn + side * half, x = Cos(a) * r, y = Sin(a) * r;
                    cloth.Line(x, y, x + Sin(a) * side * size * 0.8f, y - Cos(a) * side * size * 0.8f, White, bitten, size * 0.45f, 1);
                }
        }

        // One front going out through the net, knots jumping on it; what it leaves behind is dark already.
        static void Front(Cloth cloth, SilkMark mark, float R, float share, float age)
        {
            if (share >= 1) return;
            float half = Half(cloth.Field), turn = (float)Math.Atan2(cloth.Field.Sin, cloth.Field.Cos), r = R * share, step = 6 / Math.Max(8, r);
            for (float a = -half; a < half; a += step)
            {
                float sway = r - 0.05f * R * Math.Abs(Sin((a + half) * 4)), next = r - 0.05f * R * Math.Abs(Sin((a + step + half) * 4));
                cloth.Line(Cos(turn + a) * sway, Sin(turn + a) * sway, Cos(turn + a + step) * next, Sin(turn + a + step) * next, White, 1 - share * share, cloth.Fine(2.2f));
            }
            for (float a = -half; a <= half + 0.01f; a += Pi / 8) cloth.Disc(Cos(turn + a) * r, Sin(turn + a) * r, 1.6f, Silk, 1 - share);
        }

        // Venom flung: one light at its heart, then drops, bigger near and few far out, longest the way it was thrown; froth
        // bursting round it. Nothing round, nothing twice.
        static void Splashed(Cloth cloth, SilkMark mark, float R, float age, float alpha)
        {
            bool stays = mark.Kind == SilkKind.Slime;
            float squash = stays ? 0 : 1, grown = Out(U(age, 0, 0.09f)), left = 1 - U(age, 0.12f, 0.36f), core = R * (stays ? 0.6f : 0.4f) * grown;
            for (float y = -core * 1.6f; y <= core * 1.6f; y++)
                for (float x = -core * 1.6f; x <= core * 1.6f; x++)
                {
                    float d = (float)Math.Sqrt(x * x + y * y), reach = core * Lobe(mark, (float)Math.Atan2(y, x), squash);
                    if (d > reach) continue;
                    // It thins from the middle.
                    if (d < reach * (1 - left) || reach < 1) continue;
                    float deep = reach - d;
                    var c = deep < 2 ? Bog : age < 0.07f && d < reach * 0.55f ? Sap : deep < 4.5f ? Moss : Venom;
                    cloth.Dot(x, y, c, (deep < 2 ? 0.9f : 0.62f) * alpha);
                }
            float turn = mark.Way * Pi / 180;
            int n = (int)Math.Clamp(12 + R * 0.24f, 14, 38);
            for (int i = 0; i < n; i++)
            {
                // More of them, and farther, ahead of it.
                float v = Rnd(mark.Seed, i, 541) * 2 - 1, a = stays ? 2.4f * i : turn + v * Math.Abs(v) * Pi, near = (float)Math.Pow(Rnd(mark.Seed, i, 542), 1.35);
                float ahead = stays ? 0.8f : 0.6f + 0.4f * Math.Max(0, Cos(a - turn)), far = R * (0.3f + 0.66f * near) * ahead * Out(U(age, 0.01f, 0.2f));
                float size = (1 - 0.75f * near) * (1.2f + R * 0.03f) * (0.6f + 0.7f * Rnd(mark.Seed, i, 543)), x = Cos(a) * far, y = Sin(a) * far - cloth.Tile * 0.3f * U(age, 0.15f, Seconds);
                // A drop in flight is drawn out behind.
                float tail = size * (2.4f * (1 - U(age, 0.05f, 0.24f)) + 0.6f);
                cloth.Line(x - Cos(a) * tail, y - Sin(a) * tail, x, y, i % 4 == 0 ? Venom : Moss, alpha, 1, size * 1.5f);
                cloth.Disc(x, y, size, i % 3 == 0 ? Sap : Venom, alpha);
            }
            for (int i = 0; i < 7; i++)
            {
                float own = U(age, 0.05f + 0.035f * i, 0.2f + 0.035f * i);
                if (own <= 0 || own >= 1) continue;
                float a = 2.4f * i + mark.Seed * 0.7f, far = R * (0.3f + 0.32f * Rnd(mark.Seed, i, 551));
                cloth.Bubble(Cos(a) * far, Sin(a) * far, (1.5f + 3 * Rnd(mark.Seed, i, 552)) * Out(own), own > 0.8f ? White : Sap, 1 - 0.4f * own);
            }
        }

        // She comes down: nothing in the middle; eight threads straight under her feet and slack again; cracks as long as each
        // leg is, stones and torn silk going outward.
        static void Fallen(Cloth cloth, SilkMark mark, float R, float age, float alpha)
        {
            float run = Out(U(age, 0, 0.1f)), slack = U(age, 0.1f, 0.42f);
            for (int i = 0; i < 8; i++)
            {
                float way = FootWay(i), far = R * FootReach(mark.Seed, i), near = R * (0.2f + 0.25f * U(age, 0.05f, 0.3f)), x = Cos(way) * near, y = Sin(way) * near, turn = way;
                int parts = 5;
                for (int k = 0; k < parts; k++)
                {
                    turn += (Rnd(mark.Seed, i * 7 + k, 561) - 0.5f) * 0.7f - (turn - way) * 0.6f;
                    float step = (far - R * 0.2f) / parts * run, nx = x + Cos(turn) * step, ny = y + Sin(turn) * step;
                    cloth.Line(x, y, nx, ny, Ink, alpha, 3.4f - 0.5f * k, 2.9f - 0.5f * k);
                    x = nx;
                    y = ny;
                }
                Curl(cloth, Cos(way) * near, Sin(way) * near + 2, way, (far - near) * (1 - 0.35f * slack), (0.35f + slack * 2.1f) * ((i & 1) == 0 ? 1 : -1), age < 0.1f && i % 2 == 0 ? White : Silk, alpha * (age < 0.1f ? 0.8f : 1), cloth.Fine(age < 0.1f ? 1.6f : 1.2f));
            }
            for (int i = 0; i < 18; i++)
            {
                float a = (i + Rnd(mark.Seed, i, 562)) * Pi / 9, u = Out(U(age, 0, 0.36f)), far = R * (0.35f + 0.6f * u * (0.7f + 0.3f * Rnd(mark.Seed, i, 563))), size = 1.2f + 2 * Rnd(mark.Seed, i, 564);
                float hop = cloth.Tile * 0.7f * 4 * u * (1 - u);
                cloth.Disc(Cos(a) * far, Sin(a) * far + hop - 1, size, Ink, alpha * 0.8f);
                cloth.Disc(Cos(a) * far, Sin(a) * far + hop, size * 0.8f, i % 3 == 0 ? Silk : i % 3 == 1 ? Dust : Stone, alpha);
            }
        }

        // The floor's jolt driven out to its end, gone from the middle first.
        static void Pushed(Cloth cloth, SilkMark mark, float R, float hole, float age)
        {
            float u = U(age, 0.02f, 0.34f);
            if (u >= 1) return;
            for (int ring = 0; ring < 2; ring++)
            {
                float r = hole + (R - hole) * (0.06f + 0.94f * Out(u)) - ring * cloth.Tile * 1.2f;
                if (r < hole) continue;
                int n = 34;
                for (int i = 0; i < n; i++)
                {
                    if (Rnd(mark.Seed, i + ring * 40, 571) < 0.25f) continue;
                    float a = i * 2 * Pi / n, b = a + 2 * Pi / n * 0.8f, off = cloth.Tile * 0.6f * (Rnd(mark.Seed, i, 572) - 0.5f);
                    cloth.Line(Cos(a) * (r + off), Sin(a) * (r + off), Cos(b) * (r + off), Sin(b) * (r + off), ring == 0 ? White : Dust, (ring == 0 ? 0.95f : 0.6f) * (1 - u), 3 - 2 * u);
                }
            }
        }

        // ---- What it leaves ----

        // Thin and dim, and broken: the next mark lies over it.
        public static void Scar(HazardField field, in SilkMark mark, byte[] buffer)
        {
            Array.Clear(buffer, 0, field.Width * field.Height * 4);
            var cloth = new Cloth { Field = field, Buffer = buffer, Filled = 255, Edge = 3, Tile = TileArt.Size / (float)field.Scale };
            float R = mark.Size * cloth.Tile, W = mark.Width * cloth.Tile;
            switch (mark.Kind)
            {
                case SilkKind.Claw:
                    Scratch(cloth, mark, R, 0.5f, 1);
                    break;
                case SilkKind.Web:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = WebWay(mark.Seed, i), far = R * WebReach(mark.Seed, i);
                        cloth.Line(0, 0, Cos(a) * far, Sin(a) * far, Grey, 0.55f);
                    }
                    Tied(cloth, mark, R, 1, Grey, Dim, 0.5f);
                    // The lump it came from, so it can be told which web was thrown where.
                    cloth.Disc(0, 0, 4, Ink, 0.7f);
                    cloth.Disc(0, 0, 3, Silk, 0.8f);
                    cloth.Dot(-1, 1, White, 1);
                    break;
                case SilkKind.Bundle:
                case SilkKind.Lace:
                    Lengths(cloth, mark, R, W, Math.Clamp((int)(R / cloth.Tile / 2.2f), 3, 12), 0.45f);
                    break;
                case SilkKind.Hung:
                    Fibres(cloth, mark, R, W, 0.5f, 0.45f);
                    break;
                case SilkKind.Hunt:
                    Fibres(cloth, mark, R, W, 0, 0.3f);
                    break;
                case SilkKind.Path:
                    // Eight feet's pricks along it, and what she tore.
                    for (float a = 8; a < R - 4; a += 13)
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var (x, y) = cloth.At(a + side * 3, side * W * 0.27f);
                            cloth.Line(x, y, x + 2, y + 3, Ink, 0.6f, 2, 1);
                        }
                    Lengths(cloth, mark, R, W, 5, 0.42f);
                    break;
                case SilkKind.Cell:
                    Cells(cloth, mark, R, W, 1, 1.3f, 0.6f);
                    break;
                case SilkKind.Leg:
                    // Its point's nick and the thread it tore, nothing of the leg.
                    Lengths(cloth, mark, R * 0.9f, W, 5, 0.4f);
                    for (int side = -1; side <= 1; side++)
                        cloth.Run(R * (0.88f - 0.03f * Math.Abs(side)), side * W * 0.2f, R * 0.985f, side * W * 0.05f, Ink, 0.6f, cloth.Fine(4), 1);
                    break;
                case SilkKind.Rake:
                    Rips(cloth, mark, R, 1, 0.5f, false);
                    break;
                case SilkKind.Fangs:
                    FangPair(cloth, mark, R, Half(field) * 0.3f, 0.35f, false, true);
                    break;
                case SilkKind.Net:
                case SilkKind.Tear:
                    for (int i = 0; i < 26; i++)
                    {
                        float a = (float)Math.Atan2(field.Sin, field.Cos) + (Rnd(mark.Seed, i, 581) - 0.5f) * 1.9f * Half(field), r = R * (float)Math.Sqrt(Rnd(mark.Seed, i, 582));
                        Curl(cloth, Cos(a) * r, Sin(a) * r, 6.3f * Rnd(mark.Seed, i, 583), cloth.Tile * 0.9f, 2.4f, Dim, 0.5f, 1);
                    }
                    break;
                case SilkKind.Splash:
                    for (int i = 0; i < 16; i++)
                    {
                        float a = mark.Way * Pi / 180 + (Rnd(mark.Seed, i, 591) - 0.5f) * 3.6f, near = Rnd(mark.Seed, i, 592), far = R * (0.1f + 0.75f * near);
                        cloth.Disc(Cos(a) * far, Sin(a) * far, 0.8f + 2.4f * (1 - near) * Rnd(mark.Seed, i, 593), i % 3 == 0 ? Moss : Bog, 0.6f);
                    }
                    break;
                case SilkKind.Fall:
                    for (int i = 0; i < 8; i++)
                    {
                        float way = FootWay(i), far = R * FootReach(mark.Seed, i), x = Cos(way) * R * 0.4f, y = Sin(way) * R * 0.4f, turn = way;
                        for (int k = 0; k < 4; k++)
                        {
                            turn += (Rnd(mark.Seed, i * 7 + k, 561) - 0.5f) * 0.7f - (turn - way) * 0.6f;
                            float step = (far - R * 0.4f) / 4, nx = x + Cos(turn) * step, ny = y + Sin(turn) * step;
                            cloth.Line(x, y, nx, ny, Ink, 0.6f, 2.6f - 0.5f * k, 2.1f - 0.5f * k);
                            x = nx;
                            y = ny;
                        }
                    }
                    break;
            }
        }

        // ---- What stays there, and what flies ----

        // A web lying where it burst: six threads of unlike length from one knot, a few ties between them, and a thin
        // broken thread at its true reach.
        public static PixelImage PoolWeb(int diameter, int kind)
        {
            var image = new PixelImage(diameter, diameter);
            float r = diameter / 2f - 1, c = diameter / 2f - 0.5f;
            void Put(float x, float y, Rgba color, int alpha)
            {
                int px = (int)Math.Round(x), py = (int)Math.Round(y);
                if (image.Inside(px, py) && image[px, py].A < alpha) image[px, py] = new Rgba(color.R, color.G, color.B, (byte)alpha);
            }
            void Thread(float x0, float y0, float x1, float y1, Rgba color, int alpha)
            {
                int steps = (int)(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) * 1.4f) + 1;
                for (int i = 0; i <= steps; i++) Put(x0 + (x1 - x0) * i / steps, y0 + (y1 - y0) * i / steps, color, alpha);
            }
            for (int y = 0; y < diameter; y++)
                for (int x = 0; x < diameter; x++)
                    if (((x + y) & 1) == 0 && (x - c) * (x - c) + (y - c) * (y - c) <= r * r) image[x, y] = new Rgba(196, 204, 214, 30);
            for (int i = 0; i < (int)(6.283f * r); i++)
            {
                float turn = i / r;
                if (PixelNoise.Value((int)(turn * 5), kind, 611) > 0.3f) Put(c + Cos(turn) * r, c + Sin(turn) * r, Silk, 170);
            }
            for (int i = 0; i < 6; i++)
            {
                float way = WebWay(kind, i), far = r * WebReach(kind, i), next = WebWay(kind, i + 1), other = r * WebReach(kind, (i + 1) % 6);
                Thread(c, c, c + Cos(way) * far, c + Sin(way) * far, i % 2 == 0 ? White : Silk, i % 2 == 0 ? 235 : 195);
                // Joined to the next by one or two ties hanging in toward the knot.
                for (int k = 0; k < 1 + i % 2; k++)
                {
                    float at = Math.Min(far, other) * (0.86f - 0.4f * k), mid = (way + next) / 2, sag = at * 0.74f;
                    Thread(c + Cos(way) * at, c + Sin(way) * at, c + Cos(mid) * sag, c + Sin(mid) * sag, Grey, 170);
                    Thread(c + Cos(mid) * sag, c + Sin(mid) * sag, c + Cos(next) * at, c + Sin(next) * at, Grey, 170);
                }
            }
            // The lump it burst from.
            for (int y = -3; y <= 3; y++)
                for (int x = -3; x <= 3; x++)
                {
                    int d = x * x + y * y;
                    if (d <= 11) image[(int)c + x, (int)c + y] = d > 6 ? new Rgba(62, 58, 84, 230) : x + y < 0 ? new Rgba(244, 248, 248, 240) : new Rgba(184, 192, 204, 240);
                }
            return image;
        }

        // The thin line at how far venom that stays truly reaches: there whole from the first, while the slime runs out to it.
        public static PixelImage PoolReach(int diameter)
        {
            var image = new PixelImage(diameter, diameter);
            float r = diameter / 2f - 1, c = diameter / 2f - 0.5f;
            for (int y = 0; y < diameter; y++)
                for (int x = 0; x < diameter; x++)
                {
                    float d = (float)Math.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    if (d <= r && d > r - 1.3f) image[x, y] = new Rgba(112, 168, 66, 215);
                }
            return image;
        }

        // Venom that stays (kind its lumps, frame its bubbles): a dark ragged slime, torn threads sunk in it and tinted by it,
        // and few bubbles.
        public static PixelImage PoolVenom(int diameter, int kind, int frame)
        {
            var image = new PixelImage(diameter, diameter);
            float r = diameter / 2f - 1, c = diameter / 2f - 0.5f, first = 6.3f * Rnd(kind, 0, 621);
            for (int y = 0; y < diameter; y++)
                for (int x = 0; x < diameter; x++)
                {
                    float dx = x - c, dy = y - c, d = (float)Math.Sqrt(dx * dx + dy * dy) / r, turn = (float)Math.Atan2(dy, dx);
                    if (d > 1) continue;
                    float edge = 0.86f + 0.06f * Sin(turn * 3 + first) + 0.05f * Sin(turn * 7 + 2 * first), n = UltimateArt.Smooth(x / 7f, y / 7f, 622 + kind);
                    if (d > edge) image[x, y] = ((x + y) & 1) == 0 ? new Rgba(30, 62, 30, 120) : Rgba.Clear;
                    else image[x, y] = d > edge - 0.12f ? new Rgba(28, 58, 30, 225) : n > 0.62f ? new Rgba(84, 142, 52, 195) : n > 0.36f ? new Rgba(62, 112, 46, 195) : new Rgba(44, 86, 40, 200);
                }
            // Threads sunk in it.
            for (int i = 0; i < 5; i++)
            {
                float way = 6.3f * Rnd(kind, i, 623), at = r * 0.55f * Rnd(kind, i, 624), x = c + Cos(way) * at, y = c + Sin(way) * at, turn = 6.3f * Rnd(kind, i, 625), bend = (Rnd(kind, i, 626) - 0.5f) * 0.3f;
                for (int k = 0; k < r * 0.6f; k++, turn += bend * 0.4f)
                {
                    x += Cos(turn);
                    y += Sin(turn);
                    if ((x - c) * (x - c) + (y - c) * (y - c) > r * r * 0.7f) break;
                    if ((k + frame) % 9 < 7) image[(int)x, (int)y] = i % 2 == 0 ? new Rgba(186, 220, 116, 220) : new Rgba(134, 176, 84, 210);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float way = 6.3f * Rnd(kind, i, 627), at = r * (0.3f + 0.45f * Rnd(kind, i, 628));
                int bx = (int)(c + Cos(way) * at), by = (int)(c + Sin(way) * at), age = (frame + i) % EffectArt.VenomFrames, wide = 1 + i % 2;
                if (age == 0) continue;
                for (int y = -age; y <= age; y++)
                    for (int x = -age * wide; x <= age * wide; x++)
                    {
                        float d = x * x / (float)(wide * wide) + y * y;
                        if (d <= age * age + 0.5f && image.Inside(bx + x, by + y) && image[bx + x, by + y].A > 0) image[bx + x, by + y] = age == 3 && d < 5 ? new Rgba(44, 86, 40, 220) : x < 0 && y < 0 ? new Rgba(214, 246, 140, 240) : new Rgba(122, 180, 72, 230);
                    }
            }
            return image;
        }

        // A dark line round a picture, a pixel wider than it was.
        public static PixelImage Ringed(PixelImage from)
        {
            var image = new PixelImage(from.Width + 4, from.Height + 4);
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var own = from[x - 2, y - 2];
                    if (own.A > 0) { image[x, y] = own; continue; }
                    bool near = false;
                    for (int j = -2; j <= 2 && !near; j++)
                        for (int i = -2; i <= 2; i++) near |= i * i + j * j <= 5 && from[x - 2 + i, y - 2 + j].A > 0;
                    if (near) image[x, y] = Ink;
                }
            return image;
        }
    }
}

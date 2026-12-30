using System;

namespace Game.Client
{
    // A picture made of bones whose flesh is one (the look trial, Docs/BossLook.md): as the red dragon's (RedDragonArt.Flesh.cs),
    // for whoever else is laid on a BoneCanvas. A limb does not paint its dots: it leaves what lies there (which way it faces,
    // how far round its limb, which coat) and flows into the flesh it grows out of. Only when the whole body lies there is it
    // lit, as one: its back to the light, its belly away from it, its necks and legs throwing shadows. How a dot so lit is
    // coloured is each one's own (Colour).
    abstract class FleshCanvas<TCoat> : BoneCanvas<TCoat>
    {
        // What lies at a dot.
        protected struct Dot
        {
            // Which way it faces; how far to its limb's back (V) and side (U); how far along the body; what is added to its light
            // (a plate's own light, and 1); how far it stands on the far side; how much of a joint it is.
            public float X, Y, Z, V, U, Along, Tone, Far, Joint;
            public TCoat Coat;
            public sbyte Part;
            public byte Mass, Columns, Grain;
            public bool Belly, Plate;
            // How thick its limb is, in dots.
            public byte Thick;
        }

        readonly Dot[] _dots;
        // How dark it is and how much stands in the light's way, worked out once for every two dots by two.
        readonly float[] _dark, _shade, _shadeDepth;
        readonly int[] _shadeRow, _about;

        // What the next limbs are: which fleshes they belong to (a bit for each; two flow into one another where they share
        // one; 0 for none: horns, claws), how their skin lies, how much they stand on the far side, how deep they flow into
        // what they grow out of (dots), and what is added to their light.
        public byte Mass = 1, Grain;
        public float Far, Melt = 11, Glint;

        // Off, all is drawn as it was, dot for dot.
        protected abstract bool Fresh { get; }
        // Whether a coat is flesh at all.
        protected abstract bool Melts(TCoat coat);
        // light: how much it faces the light; dark: how much of it is taken away; rim: nothing stands over it.
        protected abstract Rgba Colour(ref Dot dot, float light, float dark, bool rim, int x, int y);

        readonly Rgba _line;

        protected FleshCanvas(int width, int height, int floor, Rgba edge) : base(width, height, floor, edge)
        {
            _line = edge;
            _dots = new Dot[width * height];
            int half = width / 2 + 1;
            _dark = new float[half]; _shade = new float[half]; _shadeDepth = new float[half];
            _shadeRow = new int[half];
            _about = new[] { -5, 5, -5 * width, 5 * width, -3 - 3 * width, 3 - 3 * width, -3 + 3 * width, 3 + 3 * width };
        }

        // How far a thing on its left (1) or its right (-1) is on the far side.
        public float AwayOf(float side) => MathF.Max(0, side * LeftAway);

        public override void Limb(Bone3 a, Bone3 b, float ra, float rb, TCoat coat, int part, Bone3 back, float from, float to, float belly = -2, float near = 0)
        {
            if (Fresh) Muscle(a, b, ra, rb, 0, 0.4f, coat, part, back, from, to, belly, near);
            else base.Limb(a, b, ra, rb, coat, part, back, from, to, belly, near);
        }

        // A limb that swells by so much where its muscle is thickest, `most` of the way along it.
        public void Muscle(Bone3 a, Bone3 b, float ra, float rb, float swell, float most, TCoat coat, int part, Bone3 back, float from, float to, float belly = -2, float near = 0)
        {
            var p = On(a);
            var q = On(b);
            bool melts = Mass != 0 && Melts(coat);
            float wa = ra * Px, wb = rb * Px, ws = swell * Px, thick = MathF.Max(wa, wb) + MathF.Max(0, ws);
            float melt = melts ? MathF.Min(Melt, thick * 0.9f) : 0, skirt = melt * 0.55f, wide = thick + skirt;
            int x0 = Math.Max(1, (int)(MathF.Min(p.X, q.X) - wide)), x1 = Math.Min(Width - 2, (int)(MathF.Max(p.X, q.X) + wide) + 1);
            int y0 = Math.Max(1, (int)(MathF.Min(p.Y, q.Y) - wide)), y1 = Math.Min(Height - 2, (int)(MathF.Max(p.Y, q.Y) + wide) + 1);
            if (x1 < x0 || y1 < y0) return;
            Grow(x0, y0, x1, y1);
            float ex = q.X - p.X, ey = q.Y - p.Y, long2 = ex * ex + ey * ey, per = long2 < 0.01f ? 0 : 1 / long2;
            var seenBack = Seen(back.Unit);
            var seenSide = Seen(Bone3.Cross((b - a).Unit, back).Unit);
            byte mass = melts ? Mass : (byte)0, girth = (byte)MathF.Min(255, thick);
            byte columns = (byte)Math.Max(2, (int)(thick * 1.57f / 5 + 0.5f));
            // How far along the body a dot is: where it lies on the limb itself, its round ends too.
            float whole3 = (b - a).Length * Px;
            var seenWay = whole3 < 0.5f ? default : Seen((b - a).Unit) * (1 / whole3);
            float steep = MathF.Abs(ey), reach = steep > 0.5f ? wide * MathF.Sqrt(long2) / steep + 1 : 0;
            float before = 1 / MathF.Max(0.05f, most), beyond = 1 / MathF.Max(0.05f, 1 - most);
            var depths = Depth;
            var dots = _dots;
            float wide2 = wide * wide, turn = wb - wa, down = q.Z - p.Z;
            bool swells = ws != 0;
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
                        if (melt <= 0 || was < -1e8f || (dots[i].Mass & mass) == 0 || d2 > (r + skirt) * (r + skirt)) continue;
                        float d = MathF.Sqrt(d2);
                        depth = axis - (d - r) * 1.3f;
                        if (depth < was - melt) continue;
                        nx = dx / d * 0.8f; ny = -dy / d * 0.8f; nz = 0.6f;
                        on = t;
                    }
                    else
                    {
                        nx = dx / r; ny = -dy / r; nz = MathF.Sqrt(MathF.Max(0, 1 - nx * nx - ny * ny));
                        depth = axis + nz * r;
                        on = t + (nx * seenWay.X + ny * seenWay.Y + nz * seenWay.Z) * r;
                    }
                    if (Sunk && a.Z + (b.Z - a.Z) * t + (ny * UpR + nz * UpF) * r / Px < 0) continue;
                    float apart = depth - was, share = 1, joint = 0;
                    if (melt > 0 && was > -1e8f && (dots[i].Mass & mass) != 0 && apart < melt && apart > -melt)
                    {
                        float h = 1 - MathF.Abs(apart) / melt;
                        // Two links of one neck face the same way and are no joint: only where they do not is there one.
                        ref Dot there = ref dots[i];
                        joint = h * MathF.Min(1, MathF.Max(0, 0.94f - (nx * there.X + ny * there.Y + nz * there.Z)) * 4);
                        share = 0.5f + 0.5f * apart / melt;
                        depths[i] = MathF.Max(depth, was) + h * h * melt * 0.25f;
                    }
                    else if (apart <= 0) continue;
                    else depths[i] = depth;
                    ref Dot dot = ref dots[i];
                    float v = nx * seenBack.X + ny * seenBack.Y + nz * seenBack.Z, u = nx * seenSide.X + ny * seenSide.Y + nz * seenSide.Z;
                    if (share < 1)
                    {
                        float kept = 1 - share;
                        nx = nx * share + dot.X * kept; ny = ny * share + dot.Y * kept; nz = nz * share + dot.Z * kept;
                        float whole = 1 / MathF.Sqrt(nx * nx + ny * ny + nz * nz + 1e-6f);
                        dot.X = nx * whole; dot.Y = ny * whole; dot.Z = nz * whole;
                        dot.Far = Far * share + dot.Far * kept;
                        dot.Joint = MathF.Max(joint, dot.Joint * kept);
                        // The plates of its breast are not covered by what only flows over them.
                        if (share < 0.5f || over || dot.Belly && v >= belly && share < 0.8f) continue;
                    }
                    else
                    {
                        dot.X = nx; dot.Y = ny; dot.Z = nz;
                        dot.Far = Far;
                        dot.Joint = 0;
                    }
                    dot.V = v; dot.U = u;
                    dot.Along = from + (to - from) * on;
                    dot.Coat = coat;
                    dot.Part = (sbyte)part;
                    dot.Mass = mass;
                    dot.Belly = v < belly;
                    dot.Grain = Grain;
                    dot.Columns = columns;
                    dot.Plate = false;
                    dot.Thick = girth;
                    dot.Tone = Glint;
                }
            }
        }

        public override void Plate(Bone3 a, Bone3 b, Bone3 tip, TCoat coat, int part, float near)
        {
            if (!Fresh) { base.Plate(a, b, tip, coat, part, near); return; }
            Bone3 p = On(a), q = On(b), o = On(tip);
            int x0 = Math.Max(1, (int)MathF.Min(p.X, MathF.Min(q.X, o.X))), x1 = Math.Min(Width - 2, (int)MathF.Max(p.X, MathF.Max(q.X, o.X)) + 1);
            int y0 = Math.Max(1, (int)MathF.Min(p.Y, MathF.Min(q.Y, o.Y))), y1 = Math.Min(Height - 2, (int)MathF.Max(p.Y, MathF.Max(q.Y, o.Y)) + 1);
            float area = (q.X - p.X) * (o.Y - p.Y) - (o.X - p.X) * (q.Y - p.Y);
            if (MathF.Abs(area) < 0.8f || x1 < x0 || y1 < y0) return;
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
                    if (depth <= Depth[i] || Sunk && a.Z + (b.Z - a.Z) * w1 + (tip.Z - a.Z) * w2 < 0) continue;
                    Depth[i] = depth;
                    ref Dot dot = ref _dots[i];
                    dot = default;
                    dot.Coat = coat;
                    dot.Part = (sbyte)part;
                    dot.Far = Far;
                    dot.Along = w2 * 3;
                    dot.Plate = true;
                    // Dark where it grows from its back, lit along its fore edge.
                    dot.Tone = 0.13f + 0.12f * w2 + (w1 < 0.24f ? 0.3f : 0);
                }
            }
        }

        // What stands between a dot and the light: 0 for nothing, 1 for all of it.
        float Shade(int x, int y, float depth)
        {
            float hit = 0;
            for (int step = 1; step <= 11; step++)
            {
                float far = 1.5f + step * 3.1f;
                int sx = x + (int)(Light.X * far - 0.5f), sy = y - (int)(Light.Y * far + 0.5f);
                if (sx < 0 || sy < 0) break;
                float over = Depth[sy * Width + sx] - (depth + Light.Z * far);
                if (over > 2.5f && over < 46) { hit += over > 5 ? 0.5f : 0.3f; if (hit >= 1) return 1; }
            }
            return hit;
        }

        // How much a dot lies in a hollow of what is about it.
        float Hollow(int i, float depth)
        {
            float sum = 0;
            for (int k = 0; k < _about.Length; k++)
            {
                int j = i + _about[k];
                if (j < 0 || j >= Depth.Length) continue;
                float over = Depth[j] - depth - 1.5f;
                if (over > 0) sum += over > 9 ? 9 : over;
            }
            return sum * (1 / 36f);
        }

        public override void End(PixelImage into, bool white)
        {
            if (!Fresh) { base.End(into, white); return; }
            Array.Clear(_shadeRow, 0, _shadeRow.Length);
            for (int y = Math.Max(1, _minY - 1); y <= Math.Min(Height - 2, _maxY + 1); y++)
            {
                for (int x = Math.Max(1, _minX - 1); x <= Math.Min(Width - 2, _maxX + 1); x++)
                {
                    int i = y * Width + x;
                    float at = Depth[i];
                    float l = Depth[i - 1], r = Depth[i + 1], u = Depth[i - Width], d = Depth[i + Width];
                    float near = MathF.Max(MathF.Max(l, r), MathF.Max(u, d));
                    if (at < -1e8f)
                    {
                        if (near > -1e8f) into[x, y] = white ? Rgba.White : _line;
                        continue;
                    }
                    if (white) { into[x, y] = Rgba.White; continue; }
                    ref Dot dot = ref _dots[i];
                    float jump = near - at;
                    if (dot.Mass != 0)
                    {
                        // Within one flesh only what truly stands apart is parted by a line.
                        int by = near == l ? i - 1 : near == r ? i + 1 : near == u ? i - Width : i + Width;
                        jump = (_dots[by].Mass & dot.Mass) != 0 ? jump * 0.5f : jump * 0.9f;
                    }
                    if (jump > 7) { into[x, y] = _line; continue; }
                    // Four dots share their shadow, so long as they lie on one surface.
                    float shade, dark, light = dot.X * Light.X + dot.Y * Light.Y + dot.Z * Light.Z;
                    int half = x >> 1;
                    if (_shadeRow[half] == (y >> 1) + 1 && MathF.Abs(_shadeDepth[half] - at) < 4)
                    {
                        shade = _shade[half];
                        dark = _dark[half];
                    }
                    else
                    {
                        shade = Shade(x, y, at);
                        dark = 0.13f * shade + 0.24f * MathF.Min(0.7f, Hollow(i, at));
                        _shadeRow[half] = (y >> 1) + 1; _shadeDepth[half] = at; _shade[half] = shade; _dark[half] = dark;
                    }
                    // In a shadow it is lit from no side.
                    if (light > 0) light *= 1 - 0.6f * shade;
                    var ink = Colour(ref dot, light, dark + 0.12f * dot.Far, u < at - 7, x, y);
                    into[x, y] = jump > 4 ? ink.Mix(_line, 0.5f) : ink;
                }
            }
        }

        protected static float Up(ref Dot dot) => dot.Y * UpR + dot.Z * UpF;

        protected static int Rung(float tone, int count)
        {
            int step = (int)(tone * count);
            return step < 0 ? 0 : step >= count ? count - 1 : step;
        }
    }
}

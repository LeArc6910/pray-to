using System;

namespace Game.Client
{
    // What a part of a beast is made of: its shades from the darkest to the brightest and the line round it.
    sealed class BeastCoat
    {
        public BeastCoat(string edge, float bias, float contrast, params string[] shades)
        {
            Edge = Rgba.Hex(edge);
            Bias = bias;
            Contrast = contrast;
            Shades = Array.ConvertAll(shades, Rgba.Hex);
        }

        public Rgba Edge { get; }
        public Rgba[] Shades { get; }
        // How much brighter it lies than the rest under the same light, and how strongly it answers the light.
        public float Bias { get; }
        public float Contrast { get; }

        public Rgba At(float tone) => Shades[Math.Clamp((int)(tone * Shades.Length), 0, Shades.Length - 1)];
    }

    // A small beast's body modelled and then lit (the look trial, Docs/BossLook.md). Its parts leave how near they lie, not
    // paint: parts of one flesh run into each other, and only when all of it lies there is it lit, as one body, from above
    // its face. Everything is laid finer than the picture's own pixels (Fine each way) and gathered into them at the
    // end, so a lock of hair may be thinner than a pixel. Shapes are given in the resting picture's own pixels, y down; a
    // pose's squash is taken by the bands of rows and columns it may squeeze (Squeeze), so that nothing is cut or doubled.
    sealed class BeastCanvas
    {
        const int Fine = 3;
        const float Nothing = -1e9f;
        // Where the light stands: up, a little behind and toward us, before its face.
        const float LightX = 0.2f, LightY = -0.64f, LightZ = 0.74f;

        readonly int _width, _height, _w, _h;
        readonly float[] _x, _y, _depth, _under, _tone;
        readonly byte[] _coat, _flesh;
        readonly BeastCoat[] _coats;

        // How many columns and rows a pose adds to a big body (CreatureArt.Monster): crouched, reaching up, hit.
        public static (int Columns, int Rows) Posed(MonsterPose pose) => pose switch
        {
            MonsterPose.Windup => (4, -4),
            MonsterPose.Strike => (-3, 3),
            MonsterPose.Hurt => (3, -3),
            _ => (0, 0),
        };

        // The resting picture's size, how many columns and rows the pose adds, and where it takes them; rows above the
        // resting picture's top, if this one needs more.
        public BeastCanvas(int width, int height, int columns, int rows, (float From, float To) across, (float From, float To) down, BeastCoat[] coats, int above = 0)
        {
            _width = width + columns;
            _height = height + rows + above;
            _w = _width * Fine;
            _h = _height * Fine;
            _coats = coats;
            _x = Squeeze(_w, columns, across, 0);
            _y = Squeeze(_h, rows, down, above);
            int all = _w * _h;
            _depth = new float[all];
            _under = new float[all];
            _tone = new float[all];
            _coat = new byte[all];
            _flesh = new byte[all];
            Array.Fill(_depth, Nothing);
        }

        // Which flesh the next parts are of (0: none, they stand by themselves), what they are made of, how far they
        // run into what they grow out of, and how much brighter they are.
        public byte Flesh = 1, Coat;
        public float Melt = 3, Tone;

        static float[] Squeeze(int count, int added, (float From, float To) band, int above)
        {
            var at = new float[count];
            float wide = band.To - band.From, now = wide + added;
            for (int i = 0; i < count; i++)
            {
                float p = (i + 0.5f) / Fine - above;
                at[i] = p < band.From ? p : p < band.From + now ? band.From + (p - band.From) * wide / now : p - added;
            }
            return at;
        }

        static (int, int) Span(float[] at, float from, float to)
        {
            int a = Array.BinarySearch(at, from), b = Array.BinarySearch(at, to);
            return (a < 0 ? ~a : a, (b < 0 ? ~b : b + 1) - 1);
        }

        void Lay(int i, float depth)
        {
            float was = _depth[i];
            if (was > Nothing && Flesh != 0 && _flesh[i] == Flesh && Melt > 0)
            {
                float apart = depth - was;
                if (apart <= -Melt) return;
                if (apart < Melt)
                {
                    float h = 1 - MathF.Abs(apart) / Melt;
                    _depth[i] = MathF.Max(depth, was) + h * h * Melt * 0.25f;
                    if (apart > 0) Put(i);
                    return;
                }
            }
            if (depth <= was) return;
            _depth[i] = depth;
            Put(i);
        }

        void Put(int i)
        {
            _coat[i] = Coat;
            _flesh[i] = Flesh;
            _tone[i] = Tone;
        }

        // A lump: an ellipse turned by so many degrees, its rim at z and its middle as much nearer as it is thick.
        public void Ball(float cx, float cy, float rx, float ry, float z, float thick, float turned = 0)
        {
            float c = MathF.Cos(turned * MathF.PI / 180), s = MathF.Sin(turned * MathF.PI / 180), far = MathF.Max(rx, ry);
            var (x0, x1) = Span(_x, cx - far, cx + far);
            var (y0, y1) = Span(_y, cy - far, cy + far);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = _x[x] - cx, dy = _y[y] - cy;
                    float u = (dx * c + dy * s) / rx, v = (dy * c - dx * s) / ry, r = u * u + v * v;
                    if (r < 1) Lay(y * _w + x, z + thick * MathF.Sqrt(1 - r));
                }
            }
        }

        // A limb from one point to another, swelling by so much along its middle.
        public void Limb(float ax, float ay, float bx, float by, float ra, float rb, float za, float zb, float swell = 0)
        {
            float ex = bx - ax, ey = by - ay, per = 1 / MathF.Max(0.001f, ex * ex + ey * ey), far = MathF.Max(ra, rb) + MathF.Max(0, swell);
            var (x0, x1) = Span(_x, MathF.Min(ax, bx) - far, MathF.Max(ax, bx) + far);
            var (y0, y1) = Span(_y, MathF.Min(ay, by) - far, MathF.Max(ay, by) + far);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float px = _x[x] - ax, py = _y[y] - ay, t = Math.Clamp((px * ex + py * ey) * per, 0, 1);
                    float r = ra + (rb - ra) * t + swell * 4 * t * (1 - t), dx = px - ex * t, dy = py - ey * t, d = dx * dx + dy * dy;
                    if (d < r * r) Lay(y * _w + x, za + (zb - za) * t + MathF.Sqrt(r * r - d));
                }
            }
        }

        // Limbs one after another through points of (x, y, how thick, how near).
        public void Chain(params (float X, float Y, float R, float Z)[] points)
        {
            for (int i = 1; i < points.Length; i++) Limb(points[i - 1].X, points[i - 1].Y, points[i].X, points[i].Y, points[i - 1].R, points[i].R, points[i - 1].Z, points[i].Z);
        }

        // A trunk of a body between the line of its back and the line of its belly, both through points from left to
        // right: as thick as asked, round from back to belly (a high power: flat of flank). Cut, it ends along that line
        // (a dome standing on its rim).
        public void Hull((float X, float Y)[] back, (float X, float Y)[] belly, float z, float thick, float power = 2, (float X, float Y)[] cut = null)
        {
            float left = MathF.Max(back[0].X, belly[0].X), right = MathF.Min(back[back.Length - 1].X, belly[belly.Length - 1].X);
            var (x0, x1) = Span(_x, left, right);
            for (int x = x0; x <= x1; x++)
            {
                float at = _x[x], top = Along(back, at), foot = Along(belly, at), half = (foot - top) / 2, mid = (foot + top) / 2;
                if (half <= 0.1f) continue;
                // Its two ends round off too.
                float end = MathF.Min(1, MathF.Min(at - left, right - at) / (thick * 0.7f)), round = MathF.Sqrt(1 - (1 - end) * (1 - end));
                var (y0, y1) = Span(_y, top, cut == null ? foot : Along(cut, at));
                for (int y = y0; y <= y1; y++)
                {
                    float v = MathF.Abs(_y[y] - mid) / half;
                    if (v < 1) Lay(y * _w + x, z + thick * round * MathF.Sqrt(1 - MathF.Pow(v, power)));
                }
            }
        }

        // A smooth line through points, by x.
        public static float Along((float X, float Y)[] points, float x)
        {
            int i = 1;
            while (i < points.Length - 1 && points[i].X < x) i++;
            var b = points[i - 1];
            var c = points[i];
            var a = i > 1 ? points[i - 2] : b;
            var d = i < points.Length - 1 ? points[i + 1] : c;
            float wide = c.X - b.X, t = Math.Clamp((x - b.X) / wide, 0, 1);
            float mb = (c.Y - a.Y) / (c.X - a.X) * wide, mc = (d.Y - b.Y) / (d.X - b.X) * wide, t2 = t * t, t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * b.Y + (t3 - 2 * t2 + t) * mb + (3 * t2 - 2 * t3) * c.Y + (t3 - t2) * mc;
        }

        // What the next locks, plates and moss lie on: the body as it stands now.
        public void Skin() => Array.Copy(_depth, _under, _depth.Length);

        // How near the body lies at a point of the resting picture as it stood at the last Skin; z where there is none.
        public float On(float x, float y, float z = 0)
        {
            var (_, i) = Span(_x, -9, x);
            var (_, j) = Span(_y, -9, y);
            if (i < 0 || j < 0) return z;
            float at = _under[j * _w + i];
            return at > Nothing ? at : z;
        }

        // A lock of hair (or a tuft of moss) lying on the body: from its root so far (dx, dy), its middle bent to a side,
        // as wide as asked near its root and running to a point, its end standing off the body by lift. Off the body's
        // edge it hangs as near as its root.
        public void Lock(float x, float y, float dx, float dy, float half, float bend, float lift)
        {
            float length = MathF.Sqrt(dx * dx + dy * dy), ux = dx / length, uy = dy / length, far = half + MathF.Abs(bend) + 1, root = On(x, y);
            var (x0, x1) = Span(_x, MathF.Min(x, x + dx) - far, MathF.Max(x, x + dx) + far);
            var (y0, y1) = Span(_y, MathF.Min(y, y + dy) - far, MathF.Max(y, y + dy) + far);
            for (int j = y0; j <= y1; j++)
            {
                for (int i = x0; i <= x1; i++)
                {
                    float px = _x[i] - x, py = _y[j] - y, t = (px * ux + py * uy) / length;
                    if (t < 0 || t > 1) continue;
                    float wide = half * (t < 0.35f ? 0.55f + 0.45f * MathF.Sin(t / 0.35f * MathF.PI / 2) : MathF.Pow((1 - t) / 0.65f, 0.75f));
                    float u = (py * ux - px * uy - bend * 4 * t * (1 - t)) / wide;
                    if (u < -1 || u > 1) continue;
                    int at = j * _w + i;
                    float on = _under[at];
                    on = on > Nothing ? MathF.Max(on, root - 3) : root;
                    float depth = on + lift * ((1 - u * u) * 0.75f + 0.55f * t * MathF.Min(1, t * 2));
                    if (depth <= _depth[at]) continue;
                    _depth[at] = depth;
                    Put(at);
                }
            }
        }

        // A flat face between three points of (x, y, how near).
        public void Face((float X, float Y, float Z) a, (float X, float Y, float Z) b, (float X, float Y, float Z) c)
        {
            float area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
            if (MathF.Abs(area) < 0.05f) return;
            var (x0, x1) = Span(_x, MathF.Min(a.X, MathF.Min(b.X, c.X)), MathF.Max(a.X, MathF.Max(b.X, c.X)));
            var (y0, y1) = Span(_y, MathF.Min(a.Y, MathF.Min(b.Y, c.Y)), MathF.Max(a.Y, MathF.Max(b.Y, c.Y)));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float px = _x[x] - a.X, py = _y[y] - a.Y;
                    float v = (px * (c.Y - a.Y) - (c.X - a.X) * py) / area, w = ((b.X - a.X) * py - px * (b.Y - a.Y)) / area;
                    if (v < 0 || w < 0 || v + w > 1) continue;
                    Lay(y * _w + x, a.Z + (b.Z - a.Z) * v + (c.Z - a.Z) * w);
                }
            }
        }

        // A shard (ice, a claw, a shell's knob) from its foot to its point, a ridge down it: one side lit, one dark.
        public void Shard(float x, float y, float tx, float ty, float half, float z, float high)
        {
            float dx = tx - x, dy = ty - y, length = MathF.Sqrt(dx * dx + dy * dy), nx = -dy / length * half, ny = dx / length * half;
            var foot = (x + nx * 0.2f, y + ny * 0.2f, z + high);
            var tip = (tx, ty, z + high * 0.4f);
            // Broadest a little up from its foot.
            var one = (x + nx + dx * 0.18f, y + ny + dy * 0.18f, z);
            var two = (x - nx + dx * 0.1f, y - ny + dy * 0.1f, z);
            Face(foot, tip, one);
            Face(foot, tip, two);
        }

        // Every fine spot of the body as it stands: its place, what it is made of and how near it lies may be changed
        // (plates cut into a shell, moss laid over it). Spots of another coat than asked are passed over.
        public delegate void Work(float x, float y, ref float depth, ref byte coat, ref float tone);

        public void Each(byte coat, Work work)
        {
            for (int y = 0; y < _h; y++)
            {
                for (int x = 0; x < _w; x++)
                {
                    int i = y * _w + x;
                    if (_depth[i] > Nothing && _coat[i] == coat) work(_x[x], _y[y], ref _depth[i], ref _coat[i], ref _tone[i]);
                }
            }
        }

        // ---- Lit as one body ----

        // How bright the back is over the belly, and between which rows of the resting picture that runs.
        public float Fall = 0.2f, FallFrom, FallTo;
        // How dark a shadow thrown on the body is, and a hollow in it.
        public float Shadow = 0.2f, Hollow = 0.22f;

        // The picture: each pixel what most of its spots are, as bright as they are together, with the line round it.
        public PixelImage Render()
        {
            int count = _width * _height;
            var spot = new int[count];
            var light = new float[count];
            var votes = new int[_coats.Length];
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    int p = y * _width + x, filled = 0, best = -1;
                    spot[p] = -1;
                    Array.Clear(votes, 0, votes.Length);
                    for (int k = 0; k < Fine * Fine; k++)
                    {
                        int i = (y * Fine + k / Fine) * _w + x * Fine + k % Fine;
                        if (_depth[i] <= Nothing) continue;
                        filled++;
                        votes[_coat[i]]++;
                    }
                    if (filled * 2 < Fine * Fine) continue;
                    for (int c = 0; c < votes.Length; c++)
                        if (votes[c] > 0 && (best < 0 || votes[c] > votes[best])) best = c;
                    // The nearest of the spots of that coat stands for the pixel.
                    float sum = 0;
                    for (int k = 0; k < Fine * Fine; k++)
                    {
                        int fx = x * Fine + k % Fine, fy = y * Fine + k / Fine, i = fy * _w + fx;
                        if (_depth[i] <= Nothing || _coat[i] != best) continue;
                        sum += Facing(fx, fy, i) + _tone[i];
                        if (spot[p] < 0 || _depth[i] > _depth[spot[p]]) spot[p] = i;
                    }
                    light[p] = sum / votes[best];
                }
            }
            var image = new PixelImage(_width + 2, _height + 2);
            for (int y = -1; y <= _height; y++)
            {
                for (int x = -1; x <= _width; x++)
                {
                    int at = At(spot, x, y), l = At(spot, x - 1, y), r = At(spot, x + 1, y), u = At(spot, x, y - 1), d = At(spot, x, y + 1);
                    if (at < 0)
                    {
                        int by = u >= 0 ? u : l >= 0 ? l : r >= 0 ? r : d;
                        if (by >= 0) image[x + 1, y + 1] = _coats[_coat[by]].Edge;
                        continue;
                    }
                    var coat = _coats[_coat[at]];
                    float depth = _depth[at], gap = 0;
                    int over = -1;
                    for (int n = 0; n < 4; n++)
                    {
                        int next = n == 0 ? u : n == 1 ? l : n == 2 ? r : d;
                        if (next < 0) continue;
                        float apart = _depth[next] - depth;
                        if (_flesh[next] != 0 && _flesh[next] == _flesh[at]) apart *= 0.45f;
                        if (apart > gap) { gap = apart; over = next; }
                    }
                    // A line only where something truly stands before something else.
                    if (gap > 4.2f) { image[x + 1, y + 1] = _coats[_coat[over]].Edge.Mix(coat.Edge, 0.5f); continue; }
                    float down = FallTo > FallFrom ? Math.Clamp((_y[at / _w] - FallFrom) / (FallTo - FallFrom), 0, 1) : 0.5f;
                    float tone = 0.5f + (light[y * _width + x] - 0.62f) * coat.Contrast + coat.Bias + Fall * (0.5f - down);
                    float shade = Shade(at, depth);
                    tone -= Shadow * shade + Hollow * Sunk(at, depth);
                    if (gap > 2.4f) tone -= 0.12f;
                    image[x + 1, y + 1] = coat.At(tone);
                }
            }
            return image;
        }

        int At(int[] spot, int x, int y) => x < 0 || y < 0 || x >= _width || y >= _height ? -1 : spot[y * _width + x];

        // How squarely a spot faces the light, 0 to 1, by how the body rises and falls about it.
        float Facing(int x, int y, int i)
        {
            float gx = Slope(i, x > 0 ? i - 1 : -1, x < _w - 1 ? i + 1 : -1), gy = Slope(i, y > 0 ? i - _w : -1, y < _h - 1 ? i + _w : -1);
            float at = (-gx * LightX - gy * LightY + LightZ) / MathF.Sqrt(gx * gx + gy * gy + 1);
            return at > 0 ? at : 0;
        }

        float Slope(int i, int before, int after)
        {
            const float Cliff = 2.2f;
            float at = _depth[i], b = before < 0 ? Nothing : _depth[before], a = after < 0 ? Nothing : _depth[after];
            bool hasB = b > Nothing && MathF.Abs(at - b) < Cliff, hasA = a > Nothing && MathF.Abs(a - at) < Cliff;
            float rise = hasA && hasB ? (a - b) * 0.5f : hasA ? a - at : hasB ? at - b : 0;
            return rise * Fine;
        }

        // How much stands between a spot and the light, 0 to 1.
        float Shade(int i, float depth)
        {
            const float Way = 0.6705f, StepX = LightX / Way, StepY = LightY / Way, Rise = LightZ / Way;
            int x = i % _w, y = i / _w;
            float hit = 0;
            for (int step = 1; step <= 13; step++)
            {
                int sx = x + (int)(StepX * step * Fine), sy = y + (int)(StepY * step * Fine);
                if (sx < 0 || sy < 0 || sx >= _w) break;
                float over = _depth[sy * _w + sx] - depth - Rise * step;
                if (over > 0.5f) hit = MathF.Max(hit, MathF.Min(1, over * 0.5f));
            }
            return hit;
        }

        // How deep a spot lies among what is about it, 0 to 1.
        float Sunk(int i, float depth)
        {
            int x = i % _w, y = i / _w;
            float sum = 0;
            for (int k = 0; k < 16; k++)
            {
                int far = (k < 8 ? 1 : 3) * Fine, dx = Round[k & 7].X * far, dy = Round[k & 7].Y * far;
                if (x + dx < 0 || y + dy < 0 || x + dx >= _w || y + dy >= _h) continue;
                float over = _depth[(y + dy) * _w + x + dx] - depth - 0.4f;
                if (over > 0) sum += MathF.Min(over, 4);
            }
            return MathF.Min(1, sum / 20);
        }

        static readonly (int X, int Y)[] Round = { (-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (1, -1), (-1, 1), (1, 1) };

        // Where a pixel of the resting picture is in the picture made (its line counted), for what is set by hand.
        public (int X, int Y) Of(int x, int y)
        {
            var (_, i) = Span(_x, -9, x + 0.5f);
            var (_, j) = Span(_y, -9, y + 0.5f);
            return (i / Fine + 1, j / Fine + 1);
        }
    }
}

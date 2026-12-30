using System;

namespace Game.Client
{
    // A place or a way in its own room: ahead, to its left, up; or, once turned, across the screen, into it, up.
    readonly struct Bone3
    {
        public readonly float X, Y, Z;
        public Bone3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static Bone3 operator +(Bone3 a, Bone3 b) => new Bone3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Bone3 operator -(Bone3 a, Bone3 b) => new Bone3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Bone3 operator *(Bone3 a, float k) => new Bone3(a.X * k, a.Y * k, a.Z * k);
        public static float Dot(Bone3 a, Bone3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Bone3 Cross(Bone3 a, Bone3 b) => new Bone3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static Bone3 Lerp(Bone3 a, Bone3 b, float t) => a + (b - a) * t;
        public float Length => MathF.Sqrt(X * X + Y * Y + Z * Z);
        public Bone3 Unit { get { float l = Length; return l < 1e-5f ? new Bone3(1, 0, 0) : this * (1 / l); } }
    }

    // A picture made of bones: tapered limbs and plates laid into a depth buffer and outlined, for whatever is drawn anew
    // each way it turns (the red dragon, the black hydra). Each has its own coats and says how a coat is painted.
    abstract class BoneCanvas<TCoat>
    {
        public const float Px = 16;
        // The ground and the heights as the rules see them (World.DragonFlat, World.DragonRise).
        protected const float Flat = Game.Core.World.DragonFlat, Rise = Game.Core.World.DragonRise;

        protected readonly int Width, Height;
        protected readonly float[] Depth;
        protected readonly Rgba[] Ink;
        readonly int _floor;
        readonly Rgba _edge;
        // Whatever is under the ground is not seen: it is in the water.
        public bool Sunk;
        // How far the picture has been drawn on.
        protected int _minX, _minY, _maxX, _maxY;
        float _cos, _sin;
        // How far it is seen from its side, and from the front: what it holds out may be held a little otherwise for each,
        // so that it is seen from every way.
        public float Side => MathF.Abs(_cos);
        // How far its own left is on the far side of it (1) or on the near one (-1).
        protected float LeftAway => _cos;
        public float Front => MathF.Max(0, -_sin);
        // The way to the eye, in its own room.
        public Bone3 Eye => new Bone3(-UpR * _sin, -UpR * _cos, UpF);

        protected static readonly float UpF = Flat / MathF.Sqrt(Flat * Flat + Rise * Rise), UpR = Rise / MathF.Sqrt(Flat * Flat + Rise * Rise);
        protected static readonly Bone3 Light = new Bone3(-0.42f, 0.66f, 0.62f).Unit;

        protected BoneCanvas(int width, int height, int floor, Rgba edge)
        {
            Width = width;
            Height = height;
            _floor = floor;
            _edge = edge;
            Depth = new float[width * height];
            Ink = new Rgba[width * height];
        }

        // How a dot of a limb is painted: its coat and part, how lit, how far to its back (v) and its side (u), how far along
        // the body, whether it is its belly, where on the picture, and how thick the limb is.
        protected abstract Rgba Paint(TCoat coat, int part, float light, float v, float u, float along, bool belly, int x, int y, float thick);

        protected void Begin(float yaw)
        {
            for (int i = 0; i < Depth.Length; i++) Depth[i] = -1e9f;
            Array.Clear(Ink, 0, Ink.Length);
            _minX = Width; _minY = Height; _maxX = _maxY = -1;
            _cos = MathF.Cos(yaw);
            _sin = MathF.Sin(yaw);
        }

        // Across, up and toward the eye, of a way in its own room.
        protected Bone3 Seen(Bone3 way)
        {
            float x = way.X * _cos - way.Y * _sin, y = way.X * _sin + way.Y * _cos;
            return new Bone3(x, y * UpF + way.Z * UpR, way.Z * UpF - y * UpR);
        }

        // A place on the picture, with how near it is.
        protected Bone3 On(Bone3 at)
        {
            float x = at.X * _cos - at.Y * _sin, y = at.X * _sin + at.Y * _cos;
            return new Bone3(Width / 2f + x * Px, Height - _floor - (y * Flat + at.Z * Rise) * Px, (at.Z * UpF - y * UpR) * Px);
        }

        public Bone3 Place(Bone3 at) { var p = On(at); return new Bone3(p.X - Width / 2f, Height - _floor - p.Y, p.Z); }

        protected void Grow(int x0, int y0, int x1, int y1)
        {
            if (x0 < _minX) _minX = x0;
            if (y0 < _minY) _minY = y0;
            if (x1 > _maxX) _maxX = x1;
            if (y1 > _maxY) _maxY = y1;
        }

        // A tapered bone, thick with flesh. Its back tells which side carries scales and which its belly's plates;
        // from and to are how far along the body it runs, so that rows of scales go on over the joints.
        public virtual void Limb(Bone3 a, Bone3 b, float ra, float rb, TCoat coat, int part, Bone3 back, float from, float to, float belly = -2, float near = 0)
        {
            var p = On(a);
            var q = On(b);
            float wa = ra * Px, wb = rb * Px, most = MathF.Max(wa, wb);
            int x0 = Math.Max(1, (int)(MathF.Min(p.X - wa, q.X - wb))), x1 = Math.Min(Width - 2, (int)(MathF.Max(p.X + wa, q.X + wb)) + 1);
            int y0 = Math.Max(1, (int)(MathF.Min(p.Y - wa, q.Y - wb))), y1 = Math.Min(Height - 2, (int)(MathF.Max(p.Y + wa, q.Y + wb)) + 1);
            if (x1 < x0 || y1 < y0) return;
            Grow(x0, y0, x1, y1);
            float ex = q.X - p.X, ey = q.Y - p.Y, long2 = ex * ex + ey * ey;
            var seenBack = Seen(back.Unit);
            var seenSide = Seen(Bone3.Cross((b - a).Unit, back).Unit);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f - p.X, py = y + 0.5f - p.Y;
                    float t = long2 < 0.01f ? 0 : (px * ex + py * ey) / long2;
                    t = t < 0 ? 0 : t > 1 ? 1 : t;
                    float dx = px - ex * t, dy = py - ey * t, r = wa + (wb - wa) * t, d2 = dx * dx + dy * dy;
                    if (d2 > r * r || r < 0.3f) continue;
                    float nx = dx / r, ny = -dy / r, nz = MathF.Sqrt(MathF.Max(0, 1 - nx * nx - ny * ny));
                    float depth = p.Z + (q.Z - p.Z) * t + nz * r + near;
                    int i = y * Width + x;
                    if (depth <= Depth[i] || Sunk && a.Z + (b.Z - a.Z) * t + (ny * UpR + nz * UpF) * r / Px < 0) continue;
                    Depth[i] = depth;
                    float light = nx * Light.X + ny * Light.Y + nz * Light.Z;
                    float v = nx * seenBack.X + ny * seenBack.Y + nz * seenBack.Z, u = nx * seenSide.X + ny * seenSide.Y + nz * seenSide.Z;
                    Ink[i] = Paint(coat, part, light, v, u, from + (to - from) * t, v < belly, x, y, most);
                }
            }
        }

        // A flat plate: a spine of its back.
        public virtual void Plate(Bone3 a, Bone3 b, Bone3 tip, TCoat coat, int part, float near)
        {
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
                    float tone = 0.05f + 0.75f * w2 + (w1 < 0.35f ? 0.12f : -0.08f);
                    Ink[i] = Paint(coat, part, tone, 1, 0, w2 * 3, false, x, y, 2);
                }
            }
        }

        // Where one limb passes before another a dark line falls on the one behind, and a dark line runs round it all.
        public virtual void End(PixelImage into, bool white)
        {
            for (int y = Math.Max(1, _minY - 1); y <= Math.Min(Height - 2, _maxY + 1); y++)
            {
                for (int x = Math.Max(1, _minX - 1); x <= Math.Min(Width - 2, _maxX + 1); x++)
                {
                    int i = y * Width + x;
                    float at = Depth[i], near = MathF.Max(MathF.Max(Depth[i - 1], Depth[i + 1]), MathF.Max(Depth[i - Width], Depth[i + Width]));
                    if (at < -1e8f)
                    {
                        if (near > -1e8f) into[x, y] = white ? Rgba.White : _edge;
                        continue;
                    }
                    if (white) into[x, y] = Rgba.White;
                    else into[x, y] = near > at + 7 ? _edge : near > at + 4 ? Ink[i].Mix(_edge, 0.5f) : Ink[i];
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The lie of a boss arena (Docs/BossArenas.md 4절, A1). The fight keeps to the arena's ground: the boss moves only
    // inside it, the patterns find its middle and rim through it, and the rules that keep raids, farms and mines off a
    // boss's ground ask it whether a spot is near. The round room every arena had is Round; every other form is the
    // set of tiles the generator opened for it (a mask), so a new form only has to be carved (WorldGenerator.Arenas)
    // and named here, with nothing else in the fight to learn.
    public enum ArenaForm : byte
    {
        Round,
        Pillars,
        Gorge,
        Islands,
        Funnel,
        Warren,
        Moat,
        Tiers,
        Ring,
        // The endgame's (Docs/EndgameBosses.md N9): a clock face and a hall split by a wall of ice.
        Dial,
        Split,
        // The void devourer's (N18): a middle isle and four round it, bridged, over the void.
        Isles,
        // The old demon king's (EB5): a pillared throne hall whose sides fall away, then come back a broken mirror.
        Dream,
    }

    public abstract class ArenaShape
    {
        protected ArenaShape(ArenaForm form, Vec2 middle, float span)
        {
            Form = form;
            Middle = middle;
            Span = span;
        }

        public ArenaForm Form { get; }
        // Where the boss sleeps and the patterns' middle.
        public Vec2 Middle { get; }
        // How far the ground reaches from the middle, as the round room's radius did: what the patterns measure by.
        public float Span { get; }

        // Whether a spot is on the arena's ground, grown by margin tiles (or shrunk, with margin below nought).
        public abstract bool Holds(Vec2 at, float margin);

        // The nearest spot to at that keeps inset tiles inside the ground (a body's radius, an edge that has come in).
        public abstract Vec2 Keep(Vec2 at, float inset);

        // How far the ground reaches from the middle along a way (a unit vector).
        public abstract float Reach(Vec2 way);

        // A spot so far out along a way, measured as if the arena were the round room of Span: the round room's spots
        // stretched onto the shape, so a pattern laid for a circle falls on the same part of any ground.
        public virtual Vec2 Out(Vec2 way, float distance) => Middle + way * (distance * Reach(way) / Math.Max(0.01f, Span));

        // A spot so far beyond the ground's rim along a way (a margin outside it).
        public virtual Vec2 Beyond(Vec2 way, float margin) => Middle + way * (Reach(way) + margin);

        // The tiles the arena and its margin may touch, for the spawns and building kept off it.
        public abstract (int X0, int Y0, int X1, int Y1) Box { get; }

        public static ArenaShape Round(Vec2 middle, float radius) => new RoundArena(middle, radius);

        // A shape from the tiles the generator opened for it; the middle is where the boss sleeps.
        public static ArenaShape Mask(ArenaForm form, Vec2 middle, IEnumerable<(int X, int Y)> tiles) => new MaskArena(form, middle, tiles);
    }

    sealed class RoundArena : ArenaShape
    {
        public RoundArena(Vec2 middle, float radius) : base(ArenaForm.Round, middle, radius) { }

        public override bool Holds(Vec2 at, float margin) => Vec2.Distance(at, Middle) <= Span + margin;

        public override Vec2 Keep(Vec2 at, float inset)
        {
            var from = at - Middle;
            float limit = Math.Max(0, Span - inset);
            return from.Length > limit ? Middle + from.Normalized * limit : at;
        }

        public override float Reach(Vec2 way) => Span;

        public override Vec2 Out(Vec2 way, float distance) => Middle + way * distance;

        public override Vec2 Beyond(Vec2 way, float margin) => Middle + way * (Span + margin);

        public override (int X0, int Y0, int X1, int Y1) Box
        {
            get
            {
                int r = (int)MathF.Ceiling(Span);
                int x = TileMap.Cell(Middle.X), y = TileMap.Cell(Middle.Y);
                return (x - r, y - r, x + r, y + r);
            }
        }
    }

    // A ground of open tiles. Distances are kept in tenths of a tile on a grid round the tiles (Pad tiles wide), from
    // a pass of steps of one and of the diagonal, near enough for keeping things on the ground.
    sealed class MaskArena : ArenaShape
    {
        // How far round the ground distances are kept: the widest margin anything asks (an arena's margin and the
        // players who count toward its health beyond it) with room to spare.
        const int Pad = 24;
        const int Straight = 10, Slant = 14, Far = int.MaxValue / 2;

        readonly int _x0, _y0, _width, _height;
        readonly bool[] _open;
        // Tenths of a tile from each grid tile out to the nearest open tile (nought on one) and in to the nearest
        // closed tile (nought off the ground).
        readonly int[] _outside, _inside;
        readonly (int X0, int Y0, int X1, int Y1) _box;
        readonly float[] _reach = new float[72];

        public MaskArena(ArenaForm form, Vec2 middle, IEnumerable<(int X, int Y)> tiles) : base(form, middle, SpanOf(middle, tiles))
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            var list = new List<(int X, int Y)>(tiles);
            foreach (var (x, y) in list)
            {
                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }
            if (list.Count == 0) minX = minY = maxX = maxY = TileMap.Cell(middle.X);
            _box = (minX, minY, maxX, maxY);
            _x0 = minX - Pad;
            _y0 = minY - Pad;
            _width = maxX - minX + 1 + 2 * Pad;
            _height = maxY - minY + 1 + 2 * Pad;
            _open = new bool[_width * _height];
            foreach (var (x, y) in list) _open[(y - _y0) * _width + (x - _x0)] = true;
            _outside = Spread(true);
            _inside = Spread(false);
            for (int i = 0; i < 72; i++)
            {
                var way = Vec2.FromAngle(i * MathF.PI / 36);
                float reach = 0;
                for (float d = 0.25f; d < _width + _height; d += 0.25f)
                {
                    if (!Open(Middle + way * d)) break;
                    reach = d;
                }
                _reach[i] = reach;
            }
        }

        static float SpanOf(Vec2 middle, IEnumerable<(int X, int Y)> tiles)
        {
            float far = 0;
            foreach (var (x, y) in tiles) far = Math.Max(far, Vec2.Distance(TileMap.Center(x, y), middle));
            return Math.Max(1, far);
        }

        // Distances to the nearest tile that is (or is not) open, two passes over the grid.
        int[] Spread(bool toOpen)
        {
            var d = new int[_open.Length];
            for (int i = 0; i < d.Length; i++) d[i] = _open[i] == toOpen ? 0 : Far;
            for (int y = 0; y < _height; y++)
                for (int x = 0; x < _width; x++) Relax(d, x, y, -1, toOpen);
            for (int y = _height - 1; y >= 0; y--)
                for (int x = _width - 1; x >= 0; x--) Relax(d, x, y, 1, toOpen);
            return d;
        }

        void Relax(int[] d, int x, int y, int s, bool toOpen)
        {
            int i = y * _width + x;
            int best = d[i];
            best = Math.Min(best, Get(d, x + s, y, Straight, toOpen));
            best = Math.Min(best, Get(d, x, y + s, Straight, toOpen));
            best = Math.Min(best, Get(d, x + s, y + s, Slant, toOpen));
            best = Math.Min(best, Get(d, x - s, y + s, Slant, toOpen));
            d[i] = best;
        }

        int Get(int[] d, int x, int y, int step, bool toOpen)
        {
            // Off the grid is closed: far from the ground, and next to it for depth.
            if (x < 0 || y < 0 || x >= _width || y >= _height) return toOpen ? Far : step;
            int v = d[y * _width + x];
            return v >= Far ? Far : v + step;
        }

        int Index(Vec2 at)
        {
            int x = TileMap.Cell(at.X) - _x0, y = TileMap.Cell(at.Y) - _y0;
            return x < 0 || y < 0 || x >= _width || y >= _height ? -1 : y * _width + x;
        }

        bool Open(Vec2 at)
        {
            int i = Index(at);
            return i >= 0 && _open[i];
        }

        // How deep in the ground a spot is, in tiles: from its tile's middle to the nearest closed tile's edge.
        float Depth(int i) => _inside[i] / 10f - 0.5f;

        public override bool Holds(Vec2 at, float margin)
        {
            int i = Index(at);
            if (i < 0) return false;
            if (margin >= 0) return _outside[i] <= margin * 10 + 5;
            return _open[i] && Depth(i) >= -margin;
        }

        public override Vec2 Keep(Vec2 at, float inset)
        {
            int i = Index(at);
            if (i >= 0 && _open[i] && Depth(i) >= inset) return at;
            // The nearest tile deep enough, and the nearest point of it.
            int best = -1;
            float bestFar = float.MaxValue;
            for (int k = 0; k < _open.Length; k++)
            {
                if (!_open[k] || Depth(k) < inset) continue;
                var c = TileMap.Center(_x0 + k % _width, _y0 + k / _width);
                float far = (c - at).LengthSquared;
                if (far < bestFar)
                {
                    bestFar = far;
                    best = k;
                }
            }
            if (best < 0) return Middle;
            var centre = TileMap.Center(_x0 + best % _width, _y0 + best / _width);
            return new Vec2(Math.Clamp(at.X, centre.X - 0.5f, centre.X + 0.49f), Math.Clamp(at.Y, centre.Y - 0.5f, centre.Y + 0.49f));
        }

        public override float Reach(Vec2 way)
        {
            float angle = way.Angle;
            int i = (int)MathF.Round(angle / (MathF.PI / 36));
            return _reach[((i % 72) + 72) % 72];
        }

        public override (int X0, int Y0, int X1, int Y1) Box => _box;
    }
}

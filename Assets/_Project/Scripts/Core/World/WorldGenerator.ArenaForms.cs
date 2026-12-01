using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // ---- The arenas' forms in the field (Docs/BossArenas.md A2): from ArenaShapeVersion on, a boss whose arenas.csv
    // row names a form has its round room carved into that form before it is dressed. The round room's own ground
    // (out to the dressing's reach) is the arena's alone, so it is filled back to rock wherever the form does not
    // want it; past it the form only opens rock, so nothing else in the world is cut or moved. Every way that came
    // into the round room is carried on to the form by a tunnel three wide. The tiles the form ends up with, walked
    // or swum, are the arena's ground (ArenaShape.Mask). Worlds made before keep their round rooms. ----
    public static partial class WorldGenerator
    {
        public const int ArenaShapeVersion = 12;
        // The bosses of arenas.csv lair are met in a lair through a door in their field arena (A4).
        public const int LairVersion = 13;
        // The sleeping bosses' gimmicks (BE3): their arenas dressed for what wakes them (Docs/BossEncounters.md).
        public const int EncounterVersion = 14;

        // The forms carved in the field; the rest (moat, tiers, ring and the endgame's) wait for a boss's lair (A4).
        public static bool CarvedInField(ArenaForm form) => form == ArenaForm.Pillars || form == ArenaForm.Gorge || form == ArenaForm.Islands
            || form == ArenaForm.Funnel || form == ArenaForm.Warren;

        // How far a field form may reach from the arena's middle in any way (a box 34 across, Docs/BossArenas.md 4절).
        public const int FormReach = 17;

        sealed partial class ArenaDresser
        {
            // The form's ground on the map, once carved; null for the round room, which the dressing keeps as before.
            HashSet<(int X, int Y)> _ground;
            (int X, int Y) _middle;

            public ArenaShape Shape(ArenaForm form)
            {
                if (_ground == null) return ArenaShape.Round(TileMap.Center(_cx, _cy), ArenaRadius);
                // What the dressing left open or swimmable.
                var tiles = _ground.Where(t => !_map.IsSolid(t.X, t.Y) || _map[t.X, t.Y] == TileType.Water).ToList();
                return ArenaShape.Mask(form, TileMap.Center(_middle.X, _middle.Y), tiles);
            }

            // The form's tiles in the room's frame (head up, the way in below): what is ground and what it is made of.
            Dictionary<(int X, int Y), TileType> Plan(ArenaForm form, ArenaKind kind, out (int X, int Y) middle)
            {
                var plan = new Dictionary<(int X, int Y), TileType>();
                middle = (0, 0);
                void Disc(int x, int y, float radius, TileType type)
                {
                    int r = (int)MathF.Ceiling(radius);
                    for (int dy = -r; dy <= r; dy++)
                        for (int dx = -r; dx <= r; dx++)
                            if (dx * dx + dy * dy <= radius * radius) plan[(x + dx, y + dy)] = type;
                }
                void Path(int x0, int y0, int x1, int y1, int half, TileType type)
                {
                    foreach (var (x, y) in WorldGenerator.Line(x0, y0, x1, y1))
                        for (int oy = -half; oy <= half; oy++)
                            for (int ox = -half; ox <= half; ox++)
                                if (!plan.TryGetValue((x + ox, y + oy), out var was) || was == TileType.Water || was == TileType.ShallowWater) plan[(x + ox, y + oy)] = type;
                }
                switch (form)
                {
                    case ArenaForm.Pillars:
                    {
                        // A square hall with its corners cut, and a grid of pillars two by two (none on the middle).
                        int h = kind == ArenaKind.Nest ? 10 : 11 + _random.Next(2);
                        for (int dy = -h; dy <= h; dy++)
                            for (int dx = -h; dx <= h; dx++)
                                if (Math.Abs(dx) + Math.Abs(dy) <= 2 * h - 4) plan[(dx, dy)] = TileType.Floor;
                        int n = h >= 13 ? 4 : 3;
                        int step = n == 4 ? (h * 9 + 10) / 20 : (h * 13 + 10) / 20;
                        for (int i = 0; i < n; i++)
                            for (int j = 0; j < n; j++)
                            {
                                int px = n == 4 ? (2 * i - 3) * step / 2 : (i - 1) * step;
                                int py = n == 4 ? (2 * j - 3) * step / 2 : (j - 1) * step;
                                if (px == 0 && py == 0) continue;
                                // The queen's nest keeps only its four corner spires: room to run from her crown's light.
                                if (kind == ArenaKind.Nest && (px == 0 || py == 0)) continue;
                                var type = kind == ArenaKind.Nest ? TileType.Spire : _random.Chance(0.2f) ? TileType.BrokenPillar : TileType.Pillar;
                                for (int oy = 0; oy <= 1; oy++)
                                    for (int ox = 0; ox <= 1; ox++) plan[(px + ox - (px > 0 ? 0 : px < 0 ? 1 : 0), py + oy - (py > 0 ? 0 : py < 0 ? 1 : 0))] = type;
                            }
                        break;
                    }
                    case ArenaForm.Gorge when kind == ArenaKind.Dojo:
                    {
                        // A short way of approach up to a square shrine court (the owner, 2026-11-29: "아레나는 꼭 원형일
                        // 필요는 없어"), its far corners cut.
                        for (int dy = -5; dy <= 12; dy++)
                            for (int dx = -9; dx <= 9; dx++)
                                if (dy < 10 || Math.Abs(dx) < 7) plan[(dx, dy)] = TileType.Floor;
                        for (int dy = -FormReach + 2; dy <= -5; dy++)
                            for (int dx = -2; dx <= 2; dx++) plan[(dx, dy)] = Math.Abs(dx) <= 1 ? TileType.ArenaInlay : TileType.Floor;
                        middle = (0, 3);
                        break;
                    }
                    case ArenaForm.Gorge:
                    {
                        // A long trench from the way in to the head, with bays cut into its walls.
                        int w = 5 + _random.Next(2), l = 15 + _random.Next(2);
                        for (int dy = -l; dy <= l; dy++)
                            for (int dx = -w; dx <= w; dx++) plan[(dx, dy)] = TileType.Floor;
                        int first = -l + 3 + _random.Next(3);
                        for (int dy = first; dy <= l - 3; dy += 6)
                            for (int k = 0; k < 2; k++)
                                foreach (int side in new[] { -1, 1 })
                                    for (int d = 1; d <= 2; d++) plan[(side * (w + d), dy + k)] = TileType.Floor;
                        break;
                    }
                    case ArenaForm.Islands:
                    {
                        // Shallow water round three isles (one by the way in), joined by planks two wide; deep pools
                        // in the far rim.
                        Disc(0, 0, 13.4f, TileType.ShallowWater);
                        var isles = new[] { (0, -8), (7, 4), (-7, 4) };
                        foreach (var (x, y) in isles) Disc(x, y, 3.7f + _random.Next(2) * 0.6f, TileType.Floor);
                        for (int i = 0; i < 3; i++)
                        {
                            var (ax, ay) = isles[i];
                            var (bx, by) = isles[(i + 1) % 3];
                            foreach (var (x, y) in WorldGenerator.Line(ax, ay, bx, by))
                                for (int o = 0; o <= 1; o++)
                                {
                                    var at = Math.Abs(bx - ax) >= Math.Abs(by - ay) ? (x, y + o) : (x + o, y);
                                    if (plan.TryGetValue(at, out var was) && was == TileType.ShallowWater) plan[at] = TileType.Dock;
                                }
                        }
                        for (int k = 0; k < 3; k++)
                        {
                            var (px, py) = Polar(18 + k * 9 + _random.Next(-2, 3), 115);
                            Disc(px, py, 2.2f, TileType.Water);
                        }
                        foreach (var (x, y) in isles) Disc(x, y, 3.2f, TileType.Floor);
                        break;
                    }
                    case ArenaForm.Funnel:
                    {
                        // A lopsided bowl, wider than it is deep, its rim worn in and out by the sand; the outer sand
                        // drags at the feet (quicksand), firm ground in the middle.
                        var bumps = Enumerable.Range(0, 8).Select(_ => 0.85f + 0.3f * _random.NextFloat()).ToArray();
                        for (int dy = -FormReach; dy <= FormReach; dy++)
                            for (int dx = -FormReach; dx <= FormReach; dx++)
                            {
                                float angle = MathF.Atan2(dy, dx);
                                float t = (angle + MathF.PI) / (2 * MathF.PI) * 8;
                                int k = (int)t % 8;
                                float bump = bumps[k] + (bumps[(k + 1) % 8] - bumps[k]) * (t - (int)t);
                                float ex = dx / 14f, ey = dy / 10f;
                                float far = MathF.Sqrt(ex * ex + ey * ey) / bump;
                                if (far <= 1) plan[(dx, dy)] = far <= 0.55f ? TileType.Floor : TileType.Quicksand;
                            }
                        break;
                    }
                    case ArenaForm.Warren:
                    {
                        // A middle room and three dens off it (the head and either side), joined by short tunnels.
                        Disc(0, 0, 5.6f, TileType.Floor);
                        var dens = new[] { (0, 11), (10, 2 + _random.Next(3)), (-10, 2 + _random.Next(3)) };
                        foreach (var (x, y) in dens)
                        {
                            Disc(x, y, 4.4f + _random.Next(2) * 0.5f, TileType.Floor);
                            Path(0, 0, x, y, 1, TileType.Floor);
                        }
                        break;
                    }
                }
                // Nothing past the form's reach.
                foreach (var key in plan.Keys.Where(k => Math.Abs(k.X) > FormReach || Math.Abs(k.Y) > FormReach).ToList()) plan.Remove(key);
                return plan;
            }

            // Carves the round room into the form (the ways in already surveyed).
            public void Carve(ArenaForm form, ArenaKind kind)
            {
                var plan = Plan(form, kind, out var middle);
                if (plan.Count == 0) return;
                _middle = At(middle.X, middle.Y);
                // The round room's own ground: back to rock where the form has nothing.
                foreach (var (dx, dy) in Tiles())
                {
                    if (plan.ContainsKey((dx, dy))) continue;
                    var (x, y) = At(dx, dy);
                    if (IsInside(_map, x, y) && !_map.IsSolid(x, y)) _map[x, y] = TileType.Wall;
                }
                // The form: in the round room whatever it was; past it, only in place of rock.
                _ground = new HashSet<(int X, int Y)>();
                foreach (var pair in plan)
                {
                    var (dx, dy) = pair.Key;
                    var (x, y) = At(dx, dy);
                    if (!IsInside(_map, x, y) || x < 1 || y < 1 || x >= _map.Width - 1 || y >= _map.Height - 1) continue;
                    bool own = Far(dx, dy) <= Reach;
                    if (!own && _map[x, y] != TileType.Wall)
                    {
                        // Open ground already there joins the form as it is.
                        if (!_map.IsSolid(x, y)) _ground.Add((x, y));
                        continue;
                    }
                    _map[x, y] = pair.Value;
                    if (pair.Value != TileType.Pillar && pair.Value != TileType.BrokenPillar && pair.Value != TileType.Spire) _ground.Add((x, y));
                }
                // Past the round room the form stands in what the world made there, often open cave: it is walled
                // round, two tiles thick, on the bare cave floor only and only where a wall shuts nothing off
                // (KeepsWay, so every way past it stays joined and a gap is left where one would close a way).
                var planned = new HashSet<(int X, int Y)>(plan.Keys.Select(k => At(k.X, k.Y)));
                for (int ring = 1; ring <= 2; ring++)
                {
                    var rim = new List<(int X, int Y)>();
                    foreach (var key in plan.Keys)
                    {
                        var (px, py) = At(key.X, key.Y);
                        foreach (var w in RingWays)
                            for (int d = ring; d <= ring; d++)
                            {
                                var at = (px + w.X * d, py + w.Y * d);
                                if (!planned.Contains(at) && !rim.Contains(at)) rim.Add(at);
                            }
                    }
                    foreach (var (x, y) in rim)
                    {
                        int fx = x - _cx, fy = y - _cy;
                        if (fx * fx + fy * fy <= Reach || !IsInside(_map, x, y) || _map[x, y] != TileType.Floor) continue;
                        if (KeepsWay(x, y)) _map[x, y] = TileType.Wall;
                    }
                }
                // The ways in, carried on to the form: from each, a tunnel three wide toward the middle until it meets
                // the form's ground.
                foreach (var entry in EntryMouths())
                {
                    foreach (var (x, y) in WorldGenerator.Line(entry.X, entry.Y, _middle.X, _middle.Y))
                    {
                        if (_ground.Contains((x, y))) break;
                        for (int oy = -1; oy <= 1; oy++)
                            for (int ox = -1; ox <= 1; ox++)
                            {
                                int tx = x + ox, ty = y + oy;
                                if (!IsInside(_map, tx, ty) || _ground.Contains((tx, ty))) continue;
                                if (_map[tx, ty] == TileType.Wall) _map[tx, ty] = TileType.Floor;
                            }
                    }
                }
            }

            // The tile nearest the middle of each run of ways in (open tiles just outside the round room that touch).
            List<(int X, int Y)> EntryMouths()
            {
                var left = new HashSet<(int X, int Y)>(_entries);
                var mouths = new List<(int X, int Y)>();
                foreach (var start in _entries)
                {
                    if (!left.Remove(start)) continue;
                    var run = new List<(int X, int Y)> { start };
                    for (int i = 0; i < run.Count; i++)
                        foreach (var w in RingWays)
                        {
                            var next = (run[i].X + w.X, run[i].Y + w.Y);
                            if (left.Remove(next)) run.Add(next);
                        }
                    mouths.Add(run.OrderBy(t => (t.X - _cx) * (t.X - _cx) + (t.Y - _cy) * (t.Y - _cy)).ThenBy(t => t.X).ThenBy(t => t.Y).First());
                }
                return mouths;
            }
        }
    }
}

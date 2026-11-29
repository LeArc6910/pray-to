using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The walls of a town laid out by version 11 (묶음 T3 of Docs/TownLayout.md). What the town built (its buildings and
    // their dressing, the market, the royal court) is grown four tiles and shrunk back two, which closes the gaps
    // between its houses, and every hole left inside is filled: the edge of that is where the wall goes. Only where the
    // ground past it lies open: where the cave's rock or water is there instead, they are the wall. Where a street
    // crosses the edge is a gate. The royal city's wall is two thick with towers where it turns, nine tiles apart at
    // least; the village has a palisade. Past the gates, by the roads, farm plots (dug out of the rock where the clearing
    // has no room) with a farmhouse or two. Whole numbers only.
    public static partial class WorldGenerator
    {
        sealed partial class TownDresser
        {
            // Inside the wall (and the wall), by tile index of the square round the middle; null before Walls.
            bool[] _walled;
            int _side;
            // The wall's outer row (towers stand on its turns).
            HashSet<(int X, int Y)> _outerWall = new HashSet<(int X, int Y)>();

            int Index(int dx, int dy) => (dy + _r) * _side + dx + _r;

            bool InSquare(int dx, int dy) => dx >= -_r && dx <= _r && dy >= -_r && dy <= _r;

            bool Built(int dx, int dy, TownPlanner plan)
            {
                int x = _cx + dx, y = _cy + dy;
                if (!IsInside(_map, x, y)) return false;
                if (plan.InCourt(dx, dy)) return true;
                if (Square(dx - plan.Plaza.X, dy - plan.Plaza.Y) <= 25) return true;
                var t = _map[x, y];
                return t != _floor && !Structures.IsWay(t) && t != TileType.Water && t != TileType.Waypoint && !TownPlanner.Rocky(t);
            }

            // Each tile of the square that some tile within reach (a square round it) of is set.
            bool[] Grow(bool[] set, int reach)
            {
                var rows = new bool[set.Length];
                for (int y = 0; y < _side; y++)
                    for (int x = 0; x < _side; x++)
                    {
                        bool any = false;
                        for (int i = Math.Max(0, x - reach); i <= Math.Min(_side - 1, x + reach) && !any; i++) any = set[y * _side + i];
                        rows[y * _side + x] = any;
                    }
                var grown = new bool[set.Length];
                for (int y = 0; y < _side; y++)
                    for (int x = 0; x < _side; x++)
                    {
                        bool any = false;
                        for (int j = Math.Max(0, y - reach); j <= Math.Min(_side - 1, y + reach) && !any; j++) any = rows[j * _side + x];
                        grown[y * _side + x] = any;
                    }
                return grown;
            }

            static bool[] Not(bool[] set) => set.Select(b => !b).ToArray();

            // Lays the wall (or palisade) and returns the gates (the street tiles where it is crossed).
            List<(int X, int Y)> Walls(TownPlanner plan, TileType wall, int thick)
            {
                _side = 2 * _r + 1;
                var built = new bool[_side * _side];
                for (int dy = -_r; dy <= _r; dy++)
                    for (int dx = -_r; dx <= _r; dx++)
                        built[Index(dx, dy)] = dx * dx + dy * dy <= _r * _r && Built(dx, dy, plan);
                // Grown four, shrunk two (shrinking is growing what is not), within the circle.
                var closed = Not(Grow(Not(Grow(built, 4)), 2));
                for (int dy = -_r; dy <= _r; dy++)
                    for (int dx = -_r; dx <= _r; dx++)
                        if (dx * dx + dy * dy > (_r - 1) * (_r - 1)) closed[Index(dx, dy)] = false;
                // Outside: everything not closed that is come to from the circle's rim (four ways round).
                var outside = new bool[_side * _side];
                var queue = new Queue<(int X, int Y)>();
                for (int dy = -_r; dy <= _r; dy++)
                    for (int dx = -_r; dx <= _r; dx++)
                    {
                        int d = dx * dx + dy * dy;
                        if (d > _r * _r || d <= (_r - 1) * (_r - 1) || closed[Index(dx, dy)]) continue;
                        outside[Index(dx, dy)] = true;
                        queue.Enqueue((dx, dy));
                    }
                while (queue.Count > 0)
                {
                    var (x, y) = queue.Dequeue();
                    foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    {
                        if (!InSquare(nx, ny) || nx * nx + ny * ny > _r * _r) continue;
                        int i = Index(nx, ny);
                        if (outside[i] || closed[i]) continue;
                        outside[i] = true;
                        queue.Enqueue((nx, ny));
                    }
                }
                _walled = Not(outside);
                bool OpenOutside(int dx, int dy) => InSquare(dx, dy) && outside[Index(dx, dy)] && Open(dx, dy);
                // The edge: inside tiles with open ground outside beside them (eight ways round).
                var walls = new List<(int X, int Y)>();
                var gates = new List<(int X, int Y)>();
                for (int dy = -_r; dy <= _r; dy++)
                    for (int dx = -_r; dx <= _r; dx++)
                    {
                        if (outside[Index(dx, dy)] || dx * dx + dy * dy > (_r - 1) * (_r - 1)) continue;
                        bool edge = false;
                        for (int j = -1; j <= 1 && !edge; j++)
                            for (int i = -1; i <= 1 && !edge; i++)
                                edge = (i != 0 || j != 0) && OpenOutside(dx + i, dy + j);
                        // Not round the court's own moat (its walls are the court's), nor within two of it.
                        if (!edge || ByCourt(plan, dx, dy, 2)) continue;
                        var t = _map[_cx + dx, _cy + dy];
                        if (Structures.IsWay(t)) gates.Add((dx, dy));
                        else if (t == _floor) walls.Add((dx, dy));
                    }
                foreach (var (x, y) in walls) Set(x, y, wall);
                _outerWall = new HashSet<(int X, int Y)>(walls);
                // Thicker inward: the floor inside each wall tile, as far as thick.
                for (int k = 1; k < thick; k++)
                {
                    var inner = new List<(int X, int Y)>();
                    foreach (var (x, y) in walls)
                        foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                            if (InSquare(nx, ny) && !outside[Index(nx, ny)] && !plan.InCourt(nx, ny) && _free(nx, ny) && !Near(gates, nx, ny, 1)) inner.Add((nx, ny));
                    foreach (var (x, y) in inner.Distinct()) Set(x, y, wall);
                    walls = inner;
                }
                return gates;
            }

            static bool ByCourt(TownPlanner plan, int dx, int dy, int reach)
            {
                for (int j = -reach; j <= reach; j++)
                    for (int i = -reach; i <= reach; i++)
                        if (plan.InCourt(dx + i, dy + j)) return true;
                return false;
            }

            static bool Near(List<(int X, int Y)> tiles, int x, int y, int reach) => tiles.Any(t => Math.Abs(t.X - x) <= reach && Math.Abs(t.Y - y) <= reach);

            // Towers beside each gate (seven tiles apart at least), then on the wall's outer row where it turns (a tile
            // with wall across and up from it), fifteen tiles from any other: each where its four tiles are wall or floor.
            int Towers(List<(int X, int Y)> gates, TileType wall)
            {
                var towers = new List<(int X, int Y)>();
                bool IsWall(int dx, int dy) => IsInside(_map, _cx + dx, _cy + dy) && _map[_cx + dx, _cy + dy] == wall;
                bool Stand(int x, int y, int apart)
                {
                    if (towers.Any(t => Square(t.X - x, t.Y - y) < apart * apart)) return false;
                    for (int j = 0; j < 2; j++)
                        for (int i = 0; i < 2; i++)
                            if (!IsWall(x + i, y + j) && !_free(x + i, y + j)) return false;
                    for (int j = 0; j < 2; j++)
                        for (int i = 0; i < 2; i++)
                            _map[_cx + x + i, _cy + y + j] = i == 0 && j == 0 ? TileType.Tower : TileType.StructurePart;
                    towers.Add((x, y));
                    return true;
                }
                // Beside the gates first: on the wall just off each gate's ends.
                foreach (var (gx, gy) in gates)
                    foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        if (IsWall(gx + i, gy + j) && !gates.Contains((gx + i, gy + j))) Stand(i < 0 ? gx + i - 1 : gx + i, j < 0 ? gy + j - 1 : gy + j, 7);
                for (int dy = -_r; dy <= _r; dy++)
                    for (int dx = -_r; dx <= _r; dx++)
                    {
                        bool Outer(int x, int y) => _outerWall.Contains((x, y)) && IsWall(x, y);
                        if (Outer(dx, dy) && (Outer(dx + 1, dy) || Outer(dx - 1, dy)) && (Outer(dx, dy + 1) || Outer(dx, dy - 1))
                            && !(Outer(dx + 1, dy) && Outer(dx - 1, dy)) && !(Outer(dx, dy + 1) && Outer(dx, dy - 1)))
                            Stand(dx, dy, 15);
                    }
                return towers.Count;
            }

            bool Outside(int dx, int dy) => _walled != null && InSquare(dx, dy) && !_walled[Index(dx, dy)];

            // Farm plots past the gates, beside the streets outside the wall: on the clearing's floor, or dug out of the rock
            // within the circle; a farmhouse by every other one. How many were laid.
            int Fields(TownPlanner plan, int count)
            {
                int laid = 0;
                foreach (var street in plan.Mains.Concat(plan.Lanes))
                    for (int k = 0; k < street.Count && laid < count; k += 2)
                    {
                        var (sx, sy) = street[k];
                        if (!Outside(sx, sy)) continue;
                        int w = 4 + laid % 2 * 2, h = 3;
                        foreach (var (x, y) in new[] { 3, 5, 7 }.SelectMany(o => new[] { (sx + o, sy - h / 2), (sx - o - w, sy - h / 2), (sx - w / 2, sy + o), (sx - w / 2, sy - o - h) }))
                        {
                            // The plot and its fence, all past the wall on floor or rock.
                            bool room = true;
                            for (int j = -1; j <= h && room; j++)
                                for (int i = -1; i <= w && room; i++)
                                {
                                    int tx = x + i, ty = y + j;
                                    if (tx * tx + ty * ty > (_r - 2) * (_r - 2) || plan.InCourt(tx, ty) || !Outside(tx, ty)) room = false;
                                    else
                                    {
                                        var t = _map[_cx + tx, _cy + ty];
                                        if (t != _floor && !TownPlanner.Rocky(t)) room = false;
                                    }
                                }
                            if (!room) continue;
                            for (int j = -1; j <= h; j++)
                                for (int i = -1; i <= w; i++)
                                    if (TownPlanner.Rocky(_map[_cx + x + i, _cy + y + j])) _map[_cx + x + i, _cy + y + j] = _floor;
                            if (!Farm(x, y, w, h)) continue;
                            laid++;
                            // A farmhouse beside every other one, out past the wall too.
                            if (laid % 2 == 1 && Outside(x - 6, y) && Outside(x - 2, y + 2)) PlaceNear(TileType.Cabin, x - 6, y, 1, out _);
                            break;
                        }
                    }
                return laid;
            }
        }
    }
}

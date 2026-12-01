using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The towns laid out anew (generator version 11, 묶음 T1 of Docs/TownLayout.md; the owner: "마을이나 도시, 성도 너무
    // 원형으로 만들어져있어서 어색한 것 같아"). The circle of the town's radius stays, but only as the edge it may not pass
    // (the places keep their distances, the roads stop there): inside it the clearing is three to six lumps run together
    // with a wobble on their edges, the rest left rock (and any water there water). The streets come first: from each
    // way in, at the circle, the cheapest way to a market square set off the middle, the cost of each tile bent by the
    // same lumps so the streets curve; then lanes walked off them (five to seven, the city's seven to ten: 묶음 T2 builds along them) that stop where they meet another street. The royal
    // court stands at the north end, whole and mirrored left to right, its gate on the axis the market looks up.
    // Whole numbers only (squared distances, the Ways72 table, GameRandom), so every device lays the same town.
    // The houses and the rest are only set down near the streets for now (T2 lays the plots, T3 the walls).
    public static partial class WorldGenerator
    {
        const ulong TownStream = 60;

        // Whether the place is laid out by TownPlanner in a world of the version.
        static bool Planned(PlaceDefinition place, int version) => version >= TownVersion
            && (place.Style == "village" || place.Style == "kingdom" || place.Style == "mine" || place.Style == "harbor");

        // A planned town opened again to every road that comes up to it and every person (and the tile below them):
        // from each one the middle does not reach, the way that digs the fewest tiles of rock (nothing built is cut)
        // to where it does, dug to the town's floor. What that cannot reach is left to Open.
        static void Dig(TileMap map, int cx, int cy, PlaceDefinition place, int r, IEnumerable<(int X, int Y)> people)
        {
            int reach = r + 2;
            bool Near(int x, int y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= reach * reach;
            var targets = new List<(int X, int Y)>();
            foreach (var (x, y) in people)
            {
                targets.Add((x, y));
                targets.Add((x, y - 1));
            }
            for (int y = cy - reach; y <= cy + reach; y++)
                for (int x = cx - reach; x <= cx + reach; x++)
                {
                    int d = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (IsInside(map, x, y) && map[x, y] == TileType.Road && d > r * r && Near(x, y)) targets.Add((x, y));
                }
            var reached = Reached(map, cx, cy, Near);
            foreach (var target in targets)
            {
                if (reached.Contains(target) || !IsInside(map, target.X, target.Y)) continue;
                // Fewest rock tiles first (0-1 breadth first), four ways round.
                var came = new Dictionary<(int X, int Y), (int X, int Y)> { [target] = target };
                var dug = new Dictionary<(int X, int Y), int> { [target] = 0 };
                var queue = new LinkedList<(int X, int Y)>();
                queue.AddFirst(target);
                (int X, int Y)? end = null;
                while (queue.Count > 0 && end == null)
                {
                    var at = queue.First.Value;
                    queue.RemoveFirst();
                    foreach (var next in new[] { (at.X + 1, at.Y), (at.X - 1, at.Y), (at.X, at.Y + 1), (at.X, at.Y - 1) })
                    {
                        if (!IsInside(map, next.Item1, next.Item2) || !Near(next.Item1, next.Item2)) continue;
                        var t = map[next.Item1, next.Item2];
                        bool rock = TownPlanner.Rocky(t);
                        if (map.IsSolid(next.Item1, next.Item2) && !rock) continue;
                        int cost = dug[at] + (rock ? 1 : 0);
                        if (dug.TryGetValue(next, out int was) && was <= cost) continue;
                        dug[next] = cost;
                        came[next] = at;
                        if (!rock && reached.Contains(next))
                        {
                            end = next;
                            break;
                        }
                        if (rock) queue.AddLast(next);
                        else queue.AddFirst(next);
                    }
                }
                if (end == null) continue;
                for (var at = end.Value; at != target; at = came[at])
                    if (TownPlanner.Rocky(map[at.X, at.Y])) map[at.X, at.Y] = place.Floor;
                if (TownPlanner.Rocky(map[target.X, target.Y])) map[target.X, target.Y] = place.Floor;
                reached = Reached(map, cx, cy, Near);
            }
        }

        sealed class TownPlanner
        {
            // The court is square (the owner, 2026-11-29: "성이 있는 공간은 원이 아닌 사각형으로"): from its middle its moat
            // reaches this far across and up and down; no street goes inside it.
            public const int CourtHalfWidth = 21, CourtHalfHeight = 18;
            const int LumpCell = 7, LumpHeight = 6;

            readonly TileMap _map;
            readonly int _cx, _cy, _r;
            readonly PlaceDefinition _place;
            readonly GameRandom _random;
            readonly int[] _lumps;
            readonly int _lumpSide;
            readonly List<(int X, int Y, int R)> _lobes = new List<(int X, int Y, int R)>();

            // The biome the town stands in (for its look, 묶음 T5).
            public Biome Biome { get; }
            public bool City { get; }
            // The mining town (묶음 T4): long down a valley from its mine's mouth at the north; the harbour town: long along
            // the shore of the lake that fills the south of its circle.
            public bool Mine { get; }
            public bool Harbor { get; }
            // The mine's mouth (where its entrance stands, its front row just below) and the rail from it to the market.
            public (int X, int Y) Shaft { get; private set; }
            public readonly List<(int X, int Y)> Rail = new List<(int X, int Y)>();
            // The harbour's piers, each its tiles from the shore out over the water.
            public readonly List<List<(int X, int Y)>> Piers = new List<List<(int X, int Y)>>();
            // From the middle: the market square, and the royal court's middle (the city's only).
            public (int X, int Y) Plaza { get; private set; }
            public (int X, int Y)? Court { get; private set; }
            // The streets from the ways in (and the waypoint's, the court's), and the lanes off them, tile by tile.
            public readonly List<List<(int X, int Y)>> Mains = new List<List<(int X, int Y)>>();
            public readonly List<List<(int X, int Y)>> Lanes = new List<List<(int X, int Y)>>();
            // Where the roads come up to the circle (just outside it), in the order found.
            public readonly List<(int X, int Y)> Entrances = new List<(int X, int Y)>();
            // The street tiles at the wall's gates and just inside them, where the guards stand (묶음 T3).
            public readonly List<(int X, int Y)> Gates = new List<(int X, int Y)>();
            // How many tiles the clearing has.
            public int Ground { get; private set; }

            public TownPlanner(TileMap map, int cx, int cy, int r, PlaceDefinition place, Biome biome, GameRandom random)
            {
                _map = map;
                _cx = cx;
                _cy = cy;
                _r = r;
                _place = place;
                _random = random;
                Biome = biome;
                City = place.Style == "kingdom";
                Mine = place.Style == "mine";
                Harbor = place.Style == "harbor";
                _lumpSide = 2 * r / LumpCell + 5;
                _lumps = new int[_lumpSide * _lumpSide];
                for (int i = 0; i < _lumps.Length; i++) _lumps[i] = random.Next(2 * LumpHeight + 1) - LumpHeight;
                if (City) LayCity();
                else if (Mine) LayMine();
                else if (Harbor) LayHarbor();
                else LayVillage();
            }

            static int Root(int square)
            {
                if (square <= 0) return 0;
                int x = (int)Math.Sqrt(square);
                while (x * x > square) x--;
                while ((x + 1) * (x + 1) <= square) x++;
                return x;
            }

            static (int X, int Y) Toward(int way, int distance) => (Ways72[way].X * distance / 1000, Ways72[way].Y * distance / 1000);

            // -LumpHeight .. LumpHeight, smooth over LumpCell tiles (bilinear between random heights, in whole numbers).
            int Lump(int dx, int dy)
            {
                int ux = Math.Max(0, dx + _r + LumpCell), uy = Math.Max(0, dy + _r + LumpCell);
                int gx = Math.Min(_lumpSide - 2, ux / LumpCell), gy = Math.Min(_lumpSide - 2, uy / LumpCell);
                int fx = ux - gx * LumpCell, fy = uy - gy * LumpCell, c = LumpCell;
                int V(int i, int j) => _lumps[(gy + j) * _lumpSide + gx + i];
                return (V(0, 0) * (c - fx) * (c - fy) + V(1, 0) * fx * (c - fy) + V(0, 1) * (c - fx) * fy + V(1, 1) * fx * fy) / (c * c);
            }

            // A lump of the clearing, cut down to stay two tiles inside the circle; too small a one is dropped.
            void Lobe(int x, int y, int radius)
            {
                radius = Math.Min(radius, _r - 2 - Root(x * x + y * y));
                if (radius >= 6) _lobes.Add((x, y, radius));
            }

            void More(int count, int near, int far, int small, int big)
            {
                for (int k = 0; k < count; k++)
                {
                    var (bx, by, _) = _lobes[_random.Next(_lobes.Count)];
                    var (ox, oy) = Toward(_random.Next(Ways72.Length), near + _random.Next(far - near + 1));
                    Lobe(bx + ox, by + oy, small + _random.Next(big - small + 1));
                }
            }

            // The village: a lump round the middle, one round the market (five to nine off the middle), five or six more.
            void LayVillage()
            {
                Plaza = Toward(_random.Next(Ways72.Length), 5 + _random.Next(5));
                Lobe(0, 0, 17 + _random.Next(3));
                Lobe(Plaza.X, Plaza.Y, 13 + _random.Next(3));
                More(5 + _random.Next(2), 12, 18, 11, 15);
            }

            // The royal city: the court at the north end (its moat just inside the circle, the waypoint just outside its
            // gate), square, the market down the axis south of the middle, a lump round the middle and six or seven more.
            void LayCity()
            {
                // Its corners just inside the circle of 55, its gate a few tiles north of the waypoint.
                Court = (_random.Next(7) - 3, 30);
                _lobes.Add((Court.Value.X, Court.Value.Y, CourtHalfWidth + 6));
                Plaza = (Court.Value.X + _random.Next(11) - 5, -17 - _random.Next(7));
                Lobe(0, 0, 25);
                Lobe(Plaza.X, Plaza.Y, 19 + _random.Next(4));
                More(6 + _random.Next(2), 20, 32, 15, 22);
            }

            // The mining town: the mine's mouth at the north end, a chain of lumps down the valley from it (each a little to
            // one side of the last), the market in the south half.
            void LayMine()
            {
                Shaft = (_random.Next(13) - 6, _r - 8);
                Lobe(Shaft.X, Shaft.Y - 3, 10);
                int x = Shaft.X;
                for (int y = _r - 14; y >= -_r + 9; y -= 7)
                {
                    x = Math.Max(-9, Math.Min(9, x + _random.Next(7) - 3));
                    Lobe(x, y, 12 + _random.Next(4));
                    if (y <= -4 && Plaza == default) Plaza = (x, y);
                }
                Lobe(0, 0, 13);
                More(4, 12, 18, 9, 13);
            }

            // Where the harbour's shore is at each column (the lake south of it), wobbling a little.
            public int Shore(int dx) => -6 + Lump(dx, 0) / 3;

            // The lake keeps LakeRim tiles off the circle's edge: a band of rock round it where the roads that come up from
            // the south dig their way round to the shore (with all the circle water, they bridged it, a long way).
            const int LakeRim = 4;

            public bool Lake(int dx, int dy) => Harbor && dy < Shore(dx) && InCircle(dx, dy, LakeRim);

            // The harbour town: a chain of lumps along the shore, east to west, three more inland, the market on the shore.
            void LayHarbor()
            {
                for (int x = -_r + 10; x <= _r - 10; x += 7) Lobe(x, 4 + _random.Next(5) - 2, 11 + _random.Next(4));
                Lobe(0, 6, 14);
                for (int k = 0; k < 3; k++) Lobe(_random.Next(41) - 20, 16 + _random.Next(8), 10 + _random.Next(4));
                int px = _random.Next(13) - 6;
                Plaza = (px, Shore(px) + 5);
            }

            bool InCircle(int dx, int dy, int inset = 1) => dx * dx + dy * dy <= (_r - inset) * (_r - inset);
            public bool InCourt(int dx, int dy) => Court is (int X, int Y) c && Math.Abs(dx - c.X) <= CourtHalfWidth && Math.Abs(dy - c.Y) <= CourtHalfHeight;

            bool InLobes(int dx, int dy)
            {
                if (!InCircle(dx, dy)) return false;
                int wobble = Lump(dx, dy) / 2;
                foreach (var (x, y, radius) in _lobes)
                {
                    int reach = radius + wobble;
                    if (reach > 0 && (dx - x) * (dx - x) + (dy - y) * (dy - y) <= reach * reach) return true;
                }
                return false;
            }

            // What must be open whatever the cave had there: round the waypoint, the court.
            bool Kept(int dx, int dy) => Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1 || InCourt(dx, dy) && InCircle(dx, dy)
                || Mine && Math.Abs(dx - Shaft.X) <= 3 && dy >= Shaft.Y - 4 && dy <= Shaft.Y + 2;

            // The harbour's lake: every tile of the circle south of the shore, first of all (the town keeps to the shore).
            void FillLake()
            {
                for (int dy = -_r; dy <= _r; dy++)
                    for (int dx = -_r; dx <= _r; dx++)
                        if (InCircle(dx, dy, 0) && Lake(dx, dy) && !Kept(dx, dy) && IsInside(_map, _cx + dx, _cy + dy)) _map[_cx + dx, _cy + dy] = TileType.Water;
            }

            // Carves the clearing: the lumps' tiles that join the middle over dry ground are the town's floor (water the
            // cave had there stays); every other tile of the circle is rock, but for water.
            public void Carve()
            {
                if (Harbor) FillLake();
                var open = new HashSet<(int X, int Y)>();
                bool Wet(int dx, int dy) => IsInside(_map, _cx + dx, _cy + dy) && _map[_cx + dx, _cy + dy] == TileType.Water && !Kept(dx, dy);
                bool Ok(int dx, int dy) => IsInside(_map, _cx + dx, _cy + dy) && (Kept(dx, dy) || InLobes(dx, dy) && !Wet(dx, dy));
                var queue = new Queue<(int X, int Y)>();
                open.Add((0, 0));
                queue.Enqueue((0, 0));
                while (queue.Count > 0)
                {
                    var (x, y) = queue.Dequeue();
                    foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                        if (Ok(nx, ny) && open.Add((nx, ny))) queue.Enqueue((nx, ny));
                }
                for (int dy = -_r; dy <= _r; dy++)
                    for (int dx = -_r; dx <= _r; dx++)
                    {
                        int x = _cx + dx, y = _cy + dy;
                        if (!IsInside(_map, x, y) || !InCircle(dx, dy, 0)) continue;
                        if (open.Contains((dx, dy))) _map[x, y] = _place.Floor;
                        else if (_map[x, y] != TileType.Water && !Rocky(_map[x, y])) _map[x, y] = TileType.Wall;
                    }
                Ground = open.Count;
            }

            // ---- The streets ----

            TileType At(int dx, int dy) => _map[_cx + dx, _cy + dy];

            // The cave's own rock (and ore), which a street may be dug through.
            public static bool Rocky(TileType t) => t == TileType.Wall || Natural(t) && t != TileType.Floor && t != TileType.Water && t != TileType.Lava
                && t != TileType.IceFloor && t != TileType.Quicksand;

            // A tile's cost to lay a street over: dearer through rock, dearest over water (a bridge), cheap along a street
            // already laid; and the lumps on top, so the cheapest way bends. -1: never.
            int Cost(int dx, int dy)
            {
                if (!InCircle(dx, dy, 0) || InCourt(dx, dy) || !IsInside(_map, _cx + dx, _cy + dy)) return -1;
                var t = At(dx, dy);
                int bend = Lump(dx, dy) + LumpHeight;
                if (Structures.IsWay(t) || t == TileType.Waypoint) return 1;
                if (t == _place.Floor) return 10 + bend;
                // Over the harbour's lake dearer still, so a road goes round it by the rim.
                if (t == TileType.Water) return (Harbor ? 240 : 80) + bend;
                if (Rocky(t)) return 40 + bend;
                return -1;
            }

            // The cheapest way from a tile to another over the circle (four ways round each tile), both ends in; empty when none.
            List<(int X, int Y)> Route((int X, int Y) from, (int X, int Y) to)
            {
                // Out to the roads' ends just past the circle.
                int R = _r + 2, side = 2 * R + 1;
                int Index(int dx, int dy) => (dy + R) * side + dx + R;
                var cost = new int[side * side];
                var came = new int[side * side];
                for (int i = 0; i < cost.Length; i++) (cost[i], came[i]) = (int.MaxValue, -1);
                var open = new SortedSet<(int Cost, int At)>();
                cost[Index(from.X, from.Y)] = 0;
                open.Add((0, Index(from.X, from.Y)));
                int goal = Index(to.X, to.Y);
                while (open.Count > 0)
                {
                    var (here, at) = open.Min;
                    open.Remove(open.Min);
                    if (at == goal) break;
                    int x = at % side - R, y = at / side - R;
                    foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    {
                        if (nx < -R || nx > R || ny < -R || ny > R) continue;
                        int step = (nx, ny) == to ? 1 : Cost(nx, ny);
                        if (step < 0) continue;
                        int next = Index(nx, ny), total = here + step;
                        if (total >= cost[next]) continue;
                        if (cost[next] != int.MaxValue) open.Remove((cost[next], next));
                        cost[next] = total;
                        came[next] = at;
                        open.Add((total, next));
                    }
                }
                var path = new List<(int X, int Y)>();
                if (cost[goal] == int.MaxValue) return path;
                for (int at = goal; at != -1; at = came[at]) path.Add((at % side - R, at / side - R));
                path.Reverse();
                return path;
            }

            // Lays a street along the tiles, width across (centred, as the roads' brush is): rock under it dug (when dig),
            // water bridged; never the waypoint, the court or past the circle.
            void Lay(List<(int X, int Y)> tiles, int width, bool dig)
            {
                int low = -(width / 2), high = width - width / 2;
                foreach (var (x, y) in tiles)
                    for (int j = low; j < high; j++)
                        for (int i = low; i < high; i++)
                        {
                            int dx = x + i, dy = y + j;
                            if (!InCircle(dx, dy, 0) || InCourt(dx, dy) || !IsInside(_map, _cx + dx, _cy + dy)) continue;
                            var t = At(dx, dy);
                            if (t == TileType.Waypoint || Structures.IsWay(t)) continue;
                            if (t == TileType.Water) _map[_cx + dx, _cy + dy] = TileType.Dock;
                            else if (t == _place.Floor || dig && (Rocky(t))) _map[_cx + dx, _cy + dy] = TileType.Road;
                        }
            }

            // Where the roads come up to the circle: of each road's tiles just outside it, the one nearest the middle.
            List<(int X, int Y)> WaysIn()
            {
                int reach = _r + 2;
                bool Approach(int dx, int dy)
                {
                    int d = dx * dx + dy * dy;
                    return IsInside(_map, _cx + dx, _cy + dy) && At(dx, dy) == TileType.Road && d > _r * _r && d <= reach * reach;
                }
                var seen = new HashSet<(int X, int Y)>();
                var ways = new List<(int X, int Y)>();
                for (int dy = -reach; dy <= reach; dy++)
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        if (!Approach(dx, dy) || !seen.Add((dx, dy))) continue;
                        var best = (dx, dy);
                        var road = new Queue<(int X, int Y)>();
                        road.Enqueue((dx, dy));
                        while (road.Count > 0)
                        {
                            var (rx, ry) = road.Dequeue();
                            if (rx * rx + ry * ry < best.dx * best.dx + best.dy * best.dy) best = (rx, ry);
                            foreach (var (nx, ny) in new[] { (rx + 1, ry), (rx - 1, ry), (rx, ry + 1), (rx, ry - 1) })
                                if (Approach(nx, ny) && seen.Add((nx, ny))) road.Enqueue((nx, ny));
                        }
                        ways.Add(best);
                    }
                return ways;
            }

            // The streets: each way in to the market, the waypoint to it, the court's gate to it; the square paved round
            // the market's middle; then the lanes.
            public void Streets()
            {
                foreach (var (ex, ey) in WaysIn())
                {
                    Entrances.Add((ex, ey));
                    // From the road's end the cheapest way in (round the court if it is in the way); failing that, straight
                    // in to the first tile inside the circle, then the cheapest way on.
                    if (Main((ex, ey), Plaza)) continue;
                    var line = Line(ex, ey, 0, 0).ToList();
                    int first = line.FindIndex(p => InCircle(p.X, p.Y) && !InCourt(p.X, p.Y));
                    if (first < 0) continue;
                    var lead = line.Take(first + 1).ToList();
                    Lay(lead, 3, true);
                    Main(lead[lead.Count - 1], Plaza);
                }
                Main((0, 0), Plaza);
                if (Court is (int X, int Y) c)
                {
                    // Up to the moat, which the court bridges on its axis.
                    Main(Plaza, (c.X, c.Y - CourtHalfHeight - 1));
                }
                if (Mine) LayRail();
                if (Harbor) LayPiers();
                // The market square.
                int square = City ? 4 : 3;
                var paved = new List<(int X, int Y)>();
                for (int dy = -square; dy <= square; dy++)
                    for (int dx = -square; dx <= square; dx++)
                        if (dx * dx + dy * dy <= square * square + 1) paved.Add((Plaza.X + dx, Plaza.Y + dy));
                Lay(paved, 1, false);
                LayLanes(City ? 7 + _random.Next(4) : Mine || Harbor ? 6 + _random.Next(3) : 5 + _random.Next(3));
            }

            // The mine's rail: down from the mine's mouth to the market, a street laid with it, the rail on its middle.
            void LayRail()
            {
                var path = Route((Shaft.X, Shaft.Y - 2), Plaza);
                if (path.Count == 0) return;
                Lay(path, 3, true);
                Mains.Add(path);
                foreach (var (x, y) in path)
                    if (InCircle(x, y) && At(x, y) == TileType.Road && (x, y) != Plaza)
                    {
                        _map[_cx + x, _cy + y] = TileType.Rail;
                        Rail.Add((x, y));
                    }
            }

            // Two piers from the shore out over the lake, three wide and nine long, either side of the market; a street
            // from the market along the shore to each.
            void LayPiers()
            {
                foreach (int off in new[] { 5, -7 })
                {
                    int px = Plaza.X + off, top = Shore(px);
                    var pier = new List<(int X, int Y)>();
                    for (int y = top + 1; y >= top - 9; y--)
                        for (int i = -1; i <= 1; i++)
                        {
                            int x = px + i;
                            if (!InCircle(x, y, 2) || !IsInside(_map, _cx + x, _cy + y)) continue;
                            if (At(x, y) == TileType.Water) _map[_cx + x, _cy + y] = TileType.Dock;
                            else if (At(x, y) == _place.Floor || Rocky(At(x, y))) _map[_cx + x, _cy + y] = TileType.Road;
                            if (i == 0) pier.Add((x, y));
                        }
                    if (pier.Count == 0) continue;
                    Piers.Add(pier);
                    Main(Plaza, pier[0]);
                }
            }

            bool Main((int X, int Y) from, (int X, int Y) to)
            {
                var path = Route(from, to);
                if (path.Count == 0) return false;
                Lay(path, 3, true);
                Mains.Add(path);
                return true;
            }

            static int Floor1000(int v) => v >= 0 ? v / 1000 : -((-v + 999) / 1000);

            // Lanes walked off the streets, two wide, bending a little every few steps, over the clearing's floor only:
            // one ends where it meets another street (once it is long enough), at rock or water, or at its length.
            void LayLanes(int count)
            {
                var along = Mains.SelectMany(m => m).Where(p => p.X * p.X + p.Y * p.Y > 9).ToList();
                if (along.Count == 0) return;
                for (int attempt = 0; attempt < count * 5 && Lanes.Count < count; attempt++)
                {
                    var start = along[_random.Next(along.Count)];
                    int way = _random.Next(Ways72.Length), length = 12 + _random.Next(City ? 16 : 10);
                    int px = start.X * 1000 + 500, py = start.Y * 1000 + 500;
                    var tiles = new List<(int X, int Y)>();
                    bool off = false;
                    for (int step = 1; step <= length + 8; step++)
                    {
                        if (step % 5 == 0) way = (way + _random.Next(9) - 4 + Ways72.Length) % Ways72.Length;
                        px += Ways72[way].X;
                        py += Ways72[way].Y;
                        var at = (X: Floor1000(px), Y: Floor1000(py));
                        if (tiles.Count > 0 && tiles[tiles.Count - 1] == at) continue;
                        if (!InCircle(at.X, at.Y, 2) || InCourt(at.X, at.Y) || !IsInside(_map, _cx + at.X, _cy + at.Y)) break;
                        var t = At(at.X, at.Y);
                        bool street = Structures.IsWay(t) || t == TileType.Waypoint;
                        if (!off)
                        {
                            if (street) continue;
                            off = true;
                        }
                        if (street) break;
                        if (t != _place.Floor || tiles.Count >= length) break;
                        tiles.Add(at);
                    }
                    if (tiles.Count < 6) continue;
                    Lay(tiles, 2, false);
                    Lanes.Add(tiles);
                }
            }
        }
    }
}

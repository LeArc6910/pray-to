using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The plots of a town laid out by version 11 (묶음 T2 of Docs/TownLayout.md): walking the streets, a building's plot
    // is cut beside each, its door on the street. North of a street that runs across, the door opens straight onto it;
    // beside one that runs up, a short path leads from the door round to it (the buildings' pictures all face south).
    // Round the market go the inn, the smithy, the shops and the temple; the stable (and the city's barracks) by a way
    // in; the houses along the rest, further apart the further from the market, with now and then a plot left a garden.
    // Whole numbers only, tried in an order fixed by the streets, so every device sets the same town.
    public static partial class WorldGenerator
    {
        sealed partial class TownDresser
        {
            // A tile of a street, whether the street runs across there, and how far it is along the streets' order.
            readonly struct Front
            {
                public Front(int x, int y, bool across, bool main)
                {
                    X = x;
                    Y = y;
                    Across = across;
                    Main = main;
                }

                public int X { get; }
                public int Y { get; }
                public bool Across { get; }
                public bool Main { get; }
            }

            // Every street tile once, main streets first, with the way the street runs there (from two tiles either side).
            static List<Front> Frontage(TownPlanner plan)
            {
                var fronts = new List<Front>();
                var seen = new HashSet<(int X, int Y)>();
                foreach (var (street, main) in plan.Mains.Select(m => (m, true)).Concat(plan.Lanes.Select(l => (l, false))))
                    for (int k = 0; k < street.Count; k++)
                    {
                        var (x, y) = street[k];
                        if (!seen.Add((x, y))) continue;
                        var (ax, ay) = street[Math.Max(0, k - 2)];
                        var (bx, by) = street[Math.Min(street.Count - 1, k + 2)];
                        fronts.Add(new Front(x, y, Math.Abs(bx - ax) >= Math.Abs(by - ay), main));
                    }
                return fronts;
            }

            static int Square(int dx, int dy) => dx * dx + dy * dy;

            // The houses built, by turns (the mining town's are miners' huts and cabins).
            TileType[] _houses = { TileType.Cottage, TileType.Cottage, TileType.Cabin };

            bool Way(int dx, int dy)
            {
                int x = _cx + dx, y = _cy + dy;
                return IsInside(_map, x, y) && (Structures.IsWay(_map[x, y]) || _map[x, y] == TileType.Waypoint);
            }

            bool Open(int dx, int dy)
            {
                int x = _cx + dx, y = _cy + dy;
                return IsInside(_map, x, y) && !_map.IsSolid(x, y) && _map[x, y] != TileType.Water;
            }

            // Whether the building fits at (x, y) with margin tiles of open ground round it (two above, where its picture
            // stands) and a way from below its door to a street: none when the door is on the street, else a row of
            // floor toward the street (toward: 1 or -1 sideways, or 2 straight down), at most six long.
            bool Lot(int x, int y, TileType type, int margin, int toward, TownPlanner plan, out List<(int X, int Y)> path)
            {
                path = null;
                var (w, h) = Structures.Footprint(type);
                for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                        if (plan.InCourt(x + i, y + j)) return false;
                if (!Fits(x, y, type)) return false;
                for (int j = -1; j < h + (margin == 0 ? 1 : Math.Max(2, margin)); j++)
                    for (int i = -margin; i < w + margin; i++)
                    {
                        if (i >= 0 && i < w && j >= 0 && j < h) continue;
                        if (!Open(x + i, y + j)) return false;
                    }
                int doorX = x + w / 2, doorY = y - 1;
                path = new List<(int X, int Y)>();
                if (Way(doorX, doorY)) return true;
                if (toward == 0) return false;
                int sx = toward == 2 ? 0 : toward, sy = toward == 2 ? -1 : 0;
                for (int step = 0, px = doorX, py = doorY; step <= 6; step++, px += sx, py += sy)
                {
                    if (Way(px, py)) return true;
                    if (!_free(px, py)) return false;
                    path.Add((px, py));
                }
                return false;
            }

            // The plots by a street tile, best first: north of a street that runs across (door on it, or a step or two up
            // with a path down to it; a little to either side), else either side of one that runs up (a path across).
            static readonly int[] Sideways = { 0, -2, 2, -4, 4 };

            static IEnumerable<(int X, int Y, int Toward)> Spots(Front f, TileType type)
            {
                var (w, _) = Structures.Footprint(type);
                if (f.Across)
                {
                    foreach (int up in new[] { 0, 1, 2 })
                        foreach (int side in Sideways)
                            yield return (f.X - w / 2 + side, f.Y + 2 + up, 2);
                    yield break;
                }
                foreach (int side in Sideways)
                {
                    yield return (f.X + 2, f.Y + 1 + side, -1);
                    yield return (f.X - 1 - w, f.Y + 1 + side, 1);
                }
            }

            // Sets the building on the first plot it takes of the street tiles given, in their order, and lays the path
            // from its door; where it went, or null.
            (int X, int Y)? Build(TileType type, IEnumerable<Front> fronts, TownPlanner plan, Func<Front, int> margin)
            {
                foreach (var f in fronts)
                    foreach (var (x, y, toward) in Spots(f, type))
                    {
                        if (!Lot(x, y, type, margin(f), toward, plan, out var path)) continue;
                        Place(x, y, type);
                        foreach (var (px, py) in path) _lay(px, py, TileType.Road);
                        return (x, y);
                    }
                return null;
            }

            // A plot left green: a mushroom tree at its back, flowerbeds, a woodpile or a barrel by the street.
            void Garden(int x, int y, int w, int h, int n)
            {
                Place(x + (n % 2 == 0 ? 0 : w - 1), y + h - 1, TileType.MushroomTree);
                for (int i = 1; i < w - 1; i++) Place(x + i, y + 1, TileType.Flowerbed);
                Place(x + (n % 2 == 0 ? w - 1 : 0), y, n % 3 == 0 ? TileType.Barrel : TileType.Woodpile);
            }

            // The houses along the streets, nearest the market first: a tile of space round each near it, two further out,
            // three at the edge; every fifth plot a garden; up to most. How many were built.
            int Houses(TownPlanner plan, IEnumerable<Front> fronts, int most, int near, int far)
            {
                int laid = 0, plots = 0;
                var p = plan.Plaza;
                foreach (var f in fronts)
                {
                    if (laid >= most) break;
                    int d = Square(f.X - p.X, f.Y - p.Y);
                    if (d < 36) continue;
                    int margin = d < near * near ? 1 : d < far * far ? 2 : 3;
                    var type = _houses[laid % _houses.Length];
                    foreach (var (x, y, toward) in Spots(f, type))
                    {
                        if (!Lot(x, y, type, margin, toward, plan, out var path)) continue;
                        plots++;
                        var (w, h) = Structures.Footprint(type);
                        if (plots % 5 == 0)
                        {
                            Garden(x, y, w, h, plots);
                            break;
                        }
                        Place(x, y, type);
                        foreach (var (px, py) in path) _lay(px, py, TileType.Road);
                        laid++;
                        // A flowerbed or a barrel beside the door, a lamp at the corner.
                        Place(x, y - 1, laid % 2 == 0 ? TileType.Flowerbed : TileType.Barrel);
                        Place(x + w, y, TileType.LampPost);
                        break;
                    }
                }
                return laid;
            }

            // Houses on open ground away from the streets, each reached by an alley from its door to the nearest street
            // (a path one wide over the floor, at most sixteen long, the shortest that is): tried at every free tile of
            // the clearing, nearest the market first, with margin tiles of ground round each. How many were built.
            int Alleys(TownPlanner plan, int most, int margin)
            {
                var p = plan.Plaza;
                var spots = new List<(int X, int Y)>();
                for (int dy = -_r; dy <= _r; dy++)
                    for (int dx = -_r; dx <= _r; dx++)
                        if (_free(dx, dy) && !plan.InCourt(dx, dy)) spots.Add((dx, dy));
                int laid = 0;
                foreach (var (sx, sy) in spots.OrderBy(t => Square(t.X - p.X, t.Y - p.Y)).ThenBy(t => t.Y).ThenBy(t => t.X))
                {
                    if (laid >= most) break;
                    var type = _houses[(laid + 1) % _houses.Length];
                    var (w, h) = Structures.Footprint(type);
                    int x = sx - w / 2, y = sy - h / 2;
                    if (!Lot(x, y, type, margin, 0, plan, out _) && !Fits(x, y, type)) continue;
                    if (!Lot(x, y, type, margin, 0, plan, out _))
                    {
                        // Ground round it (as Lot), the door's way found below.
                        bool room = true;
                        for (int j = -1; j < h + (margin == 0 ? 1 : Math.Max(2, margin)) && room; j++)
                            for (int i = -margin; i < w + margin && room; i++)
                                if (!(i >= 0 && i < w && j >= 0 && j < h) && !Open(x + i, y + j)) room = false;
                        if (!room) continue;
                    }
                    var alley = Alley(x + w / 2, y - 1, 16, x, y, w, h);
                    if (alley == null) continue;
                    Place(x, y, type);
                    foreach (var (ax, ay) in alley) _lay(ax, ay, TileType.Road);
                    laid++;
                    Place(x + w, y, laid % 2 == 0 ? TileType.LampPost : TileType.Barrel);
                }
                return laid;
            }

            // The shortest way over free floor from a door's step to a street (four ways round), not through the
            // building's own footprint: the floor tiles to pave, empty when the step is on a street; null when none is
            // within reach.
            List<(int X, int Y)> Alley(int fromX, int fromY, int reach, int bx, int by, int bw, int bh)
            {
                if (Way(fromX, fromY)) return new List<(int X, int Y)>();
                if (!_free(fromX, fromY)) return null;
                var came = new Dictionary<(int X, int Y), (int X, int Y)> { [(fromX, fromY)] = (fromX, fromY) };
                var depth = new Dictionary<(int X, int Y), int> { [(fromX, fromY)] = 0 };
                var queue = new Queue<(int X, int Y)>();
                queue.Enqueue((fromX, fromY));
                while (queue.Count > 0)
                {
                    var at = queue.Dequeue();
                    if (depth[at] >= reach) continue;
                    foreach (var next in new[] { (at.X, at.Y - 1), (at.X - 1, at.Y), (at.X + 1, at.Y), (at.X, at.Y + 1) })
                    {
                        if (came.ContainsKey(next)) continue;
                        if (next.Item1 >= bx && next.Item1 < bx + bw && next.Item2 >= by && next.Item2 < by + bh) continue;
                        if (Way(next.Item1, next.Item2))
                        {
                            var path = new List<(int X, int Y)>();
                            for (var t = at; ; t = came[t])
                            {
                                path.Add(t);
                                if (t == (fromX, fromY)) break;
                            }
                            return path;
                        }
                        if (!_free(next.Item1, next.Item2)) continue;
                        came[next] = at;
                        depth[next] = depth[at] + 1;
                        queue.Enqueue(next);
                    }
                }
                return null;
            }

            // Street tiles nearest a spot first (the order of the streets breaking ties).
            static IEnumerable<Front> Nearest(List<Front> fronts, (int X, int Y) to, Func<Front, bool> where = null) =>
                fronts.Select((f, i) => (f, i)).Where(t => where == null || where(t.f))
                    .OrderBy(t => Square(t.f.X - to.X, t.f.Y - to.Y)).ThenBy(t => t.i).Select(t => t.f);

            // A building that must stand: by the streets near the spot, else (rare) anywhere it fits round the spot.
            (int X, int Y)? Must(TileType type, List<Front> fronts, (int X, int Y) to, TownPlanner plan, Func<Front, bool> where = null)
            {
                var at = Build(type, Nearest(fronts, to, where), plan, _ => 1) ?? Build(type, Nearest(fronts, to), plan, _ => 0);
                return at ?? Somewhere(type, to, 0, 0, 4);
            }

            // The guards' spots: the gates' street tiles and those inside within two of them.
            void Gates(TownPlanner plan, List<(int X, int Y)> gates)
            {
                foreach (var (gx, gy) in gates)
                    for (int j = -2; j <= 2; j++)
                        for (int i = -2; i <= 2; i++)
                            if (Way(gx + i, gy + j) && _map[_cx + gx + i, _cy + gy + j] != TileType.Waypoint && !Outside(gx + i, gy + j)
                                && !plan.Gates.Contains((gx + i, gy + j))) plan.Gates.Add((gx + i, gy + j));
            }

            void Market(TownPlanner plan, int seedWay, bool city)
            {
                var p = plan.Plaza;
                if (city)
                {
                    // Two rows of stalls, the fountains either side, lamps at the corners.
                    foreach (int x in new[] { -8, -4, 3, 7 })
                        foreach (int y in new[] { 2, -2 })
                            Stall(p.X + x, p.Y + y, 3);
                    PlaceNear(TileType.BigFountain, p.X - 12, p.Y, 3, out _);
                    PlaceNear(TileType.BigFountain, p.X + 11, p.Y, 3, out _);
                    foreach (var (x, y) in new[] { (-6, 5), (5, 5), (-6, -5), (5, -5) }) PlaceNear(TileType.LampPost, p.X + x, p.Y + y, 1, out _);
                    return;
                }
                // The well and the fountain either side, six stalls round, benches, lamps, the signpost.
                PlaceNear(TileType.Well, p.X - 5, p.Y + 1, 3, out _);
                PlaceNear(TileType.Fountain, p.X + 4, p.Y + 1, 3, out _);
                for (int k = 0; k < 6; k++)
                {
                    var (x, y) = Toward(p, seedWay + k * 12 + 6, 7);
                    Stall(x - 1, y, 3);
                }
                for (int k = 0; k < 4; k++)
                {
                    var (x, y) = Toward(p, seedWay + k * 18 + 9, 5);
                    Place(x, y, k % 2 == 0 ? TileType.Bench : TileType.LampPost);
                }
                PlaceNear(TileType.Signpost, p.X + 2, p.Y - 4, 2, out _);
            }

            // The way in nearest a spot, just inside the circle (the middle when none comes).
            static (int X, int Y) WayIn(TownPlanner plan, int nth)
            {
                if (plan.Entrances.Count == 0) return (0, 0);
                var (x, y) = plan.Entrances[nth % plan.Entrances.Count];
                return (x * 9 / 10, y * 9 / 10);
            }

            public void PlannedVillage(TownPlanner plan, List<(int X, int Y)> wanted, int seedWay)
            {
                var p = plan.Plaza;
                var fronts = Frontage(plan);
                Market(plan, seedWay, false);
                // Round the market: the inn, the smithy, two shops and the temple; the stable by a way in.
                var inn = Must(TileType.Inn, fronts, p, plan);
                if (Must(TileType.Smithy, fronts, p, plan) is (int, int) s)
                {
                    PlaceNear(TileType.WeaponRack, s.Item1 + 6, s.Item2 + 1, 2, out _);
                    PlaceNear(TileType.Woodpile, s.Item1 - 2, s.Item2, 2, out _);
                    PlaceNear(TileType.TrainingDummy, s.Item1 + 6, s.Item2 - 1, 2, out _);
                }
                Must(TileType.Shop, fronts, p, plan);
                Must(TileType.Shop, fronts, p, plan);
                if (Must(TileType.Temple, fronts, p, plan) is (int, int) t) PlaceNear(TileType.Statue, t.Item1 - 2, t.Item2, 2, out _);
                Must(TileType.Stable, fronts, WayIn(plan, 0), plan);
                // The houses along the streets, a couple of farm plots out on the clearing, trees and woodpiles at its edge.
                int laid = Houses(plan, Nearest(fronts, p), 18, 12, 20);
                // Short of that, houses on the open ground with alleys to them, closer together (side by side at last).
                if (laid < 18) laid += Alleys(plan, 18 - laid, 2);
                if (laid < 15) laid += Alleys(plan, 15 - laid, 1);
                if (laid < 12) Alleys(plan, 12 - laid, 0);
                // The palisade round what was built, its gates where the streets cross it, farm plots past them.
                Gates(plan, Walls(plan, TileType.TimberWall, 1));
                if (Fields(plan, 3) < 2) Farms(plan, 2, seedWay + 30);
                EdgeTrees(13, TileType.MushroomTree);
                EdgeTrees(37, TileType.Woodpile);
                // The people of the story: by the well and by the inn.
                wanted.Add((_cx + p.X - 4, _cy + p.Y));
                var i = inn ?? p;
                wanted.Add((_cx + i.X + 3, _cy + i.Y - 1));
            }

            // A structure out on the water (a boat), all of it on water and in the circle.
            bool Afloat(int x, int y, TileType type)
            {
                var (w, h) = Structures.Footprint(type);
                for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                    {
                        int tx = _cx + x + i, ty = _cy + y + j;
                        if (!IsInside(_map, tx, ty) || Square(x + i, y + j) > (_r - 2) * (_r - 2) || _map[tx, ty] != TileType.Water) return false;
                    }
                for (int j = 0; j < h; j++)
                    for (int i = 0; i < w; i++)
                        _map[_cx + x + i, _cy + y + j] = i == 0 && j == 0 ? type : TileType.StructurePart;
                return true;
            }

            // What both towns of the middle size have (Docs/TownLayout.md 4절): the market, an inn, two or three shops, a
            // smithy (the mine's smelter), a guard post by the first way in, houses along the streets and alleys (20 to 30),
            // a stone wall with its gates. Where the inn went.
            (int X, int Y)? TownCore(TownPlanner plan, List<Front> fronts, int seedWay)
            {
                var p = plan.Plaza;
                Market(plan, seedWay, false);
                var inn = Must(TileType.Inn, fronts, p, plan);
                Must(TileType.Shop, fronts, p, plan);
                Must(TileType.Shop, fronts, p, plan);
                Build(TileType.Shop, Nearest(fronts, p), plan, _ => 1);
                if (Must(TileType.Smithy, fronts, p, plan) is (int, int) s) PlaceNear(TileType.WeaponRack, s.Item1 + 6, s.Item2, 2, out _);
                var gate = WayIn(plan, 0);
                PlaceNear(TileType.Tower, gate.X * 9 / 10, gate.Y * 9 / 10, 5, out _);
                int laid = Houses(plan, Nearest(fronts, p), 28, 12, 24);
                if (laid < 28) laid += Alleys(plan, 28 - laid, 2);
                if (laid < 24) laid += Alleys(plan, 24 - laid, 1);
                if (laid < 20) Alleys(plan, 20 - laid, 0);
                return inn;
            }

            // The mining town (묶음 T4): its mine's entrance at the north end of the valley, the rail down to the market,
            // ore heaps and carts beside it, lanterns along it; miners' huts and cabins.
            public void PlannedMine(TownPlanner plan, List<(int X, int Y)> wanted, int seedWay)
            {
                _houses = new[] { TileType.MinerHut, TileType.MinerHut, TileType.Cabin };
                var sh = plan.Shaft;
                // At the mine's mouth, or (where a road coming in took it) the nearest it fits.
                if (!PlaceNear(TileType.MineEntrance, sh.X - 1, sh.Y, 2, out var mouth)) PlaceNear(TileType.MineEntrance, sh.X - 1, sh.Y - 2, 8, out mouth);
                sh = (mouth.X + 1, mouth.Y);
                foreach (var (x, y) in new[] { (-3, 0), (3, 0), (-3, -2), (3, -3) }) PlaceNear(TileType.OrePile, sh.X + x, sh.Y + y, 2, out _);
                Place(sh.X - 2, sh.Y + 1, TileType.Lantern);
                Place(sh.X + 2, sh.Y + 1, TileType.Lantern);
                for (int k = 3; k < plan.Rail.Count; k += 6)
                {
                    var (x, y) = plan.Rail[k];
                    if (!Place(x + 2, y, k % 12 == 3 ? TileType.MineCart : TileType.Lantern)) Place(x - 2, y, TileType.Lantern);
                }
                var fronts = Frontage(plan);
                var inn = TownCore(plan, fronts, seedWay);
                foreach (var (x, y) in new[] { (-6, 3), (6, -3) }) PlaceNear(TileType.OrePile, plan.Plaza.X + x, plan.Plaza.Y + y, 3, out _);
                Gates(plan, Walls(plan, TileType.CastleWall, 1));
                EdgeTrees(15, TileType.MushroomTree);
                EdgeTrees(29, TileType.Woodpile);
                // The people of the story: by the mine's mouth and in the market.
                wanted.Add((_cx + sh.X + 1, _cy + sh.Y - 3));
                wanted.Add((_cx + plan.Plaza.X - 3, _cy + plan.Plaza.Y));
            }

            // The harbour town (묶음 T4): the lake south, its piers with boats moored beside, bollards at their heads, the
            // lighthouse at the end of the shore, nets drying and the fish market (stalls, crates, barrels) on the quay.
            public void PlannedHarbor(TownPlanner plan, List<(int X, int Y)> wanted, int seedWay)
            {
                foreach (var pier in plan.Piers)
                {
                    var (hx, hy) = pier[pier.Count - 1];
                    Afloat(hx + 2, hy + 1, TileType.Boat);
                    Afloat(hx - 4, hy + 3, TileType.Boat);
                    Place(hx - 2, pier[0].Y, TileType.Bollard);
                    Place(hx + 2, pier[0].Y, TileType.Bollard);
                }
                int side = plan.Plaza.X <= 0 ? 1 : -1;
                for (int x = side * (_r - 12); Math.Abs(x) > 4; x -= side * 2)
                    if (PlaceNear(TileType.Lighthouse, x, plan.Shore(x) + 2, 2, out _)) break;
                // Nets drying on the quay, before the houses take its edge (put after them, they hardly ever found room).
                for (int k = 0, x = plan.Plaza.X - 14; k < 4 && x <= plan.Plaza.X + 14; x += 4)
                    if (PlaceNear(TileType.NetRack, x, plan.Shore(x) + 1, 2, out _)) k++;
                var fronts = Frontage(plan);
                var inn = TownCore(plan, fronts, seedWay);
                PlaceNear(TileType.Anchor, plan.Plaza.X + 3, plan.Shore(plan.Plaza.X + 3) + 2, 2, out _);
                foreach (var (x, y) in new[] { (-3, -2), (3, -2), (-4, 2) }) PlaceNear(TileType.Crates, plan.Plaza.X + x, plan.Plaza.Y + y, 2, out _);
                foreach (var (x, y) in new[] { (4, 2), (-2, -3) }) PlaceNear(TileType.Barrel, plan.Plaza.X + x, plan.Plaza.Y + y, 2, out _);
                Gates(plan, Walls(plan, TileType.CastleWall, 1));
                EdgeTrees(15, TileType.MushroomTree);
                // The people of the story: on the first pier and in the market.
                var at = plan.Piers.Count > 0 ? plan.Piers[0][Math.Min(3, plan.Piers[0].Count - 1)] : plan.Plaza;
                wanted.Add((_cx + at.X, _cy + at.Y));
                wanted.Add((_cx + plan.Plaza.X - 3, _cy + plan.Plaza.Y));
            }

            public void PlannedKingdom(TownPlanner plan, List<(int X, int Y)> wanted, int seedWay)
            {
                var c = plan.Court ?? (0, 30);
                // The square court at the north end, mirrored left to right.
                Shifted(c.X, c.Y, TownPlanner.CourtHalfWidth + TownPlanner.CourtHalfHeight).SquareCourt();
                var p = plan.Plaza;
                var fronts = Frontage(plan);
                Market(plan, seedWay, true);
                // On the main streets by the market: the inn, the shops, the smithy.
                Must(TileType.Inn, fronts, p, plan, f => f.Main);
                Must(TileType.Shop, fronts, p, plan, f => f.Main);
                Must(TileType.Shop, fronts, p, plan, f => f.Main);
                if (Must(TileType.Smithy, fronts, p, plan, f => f.Main) is (int, int) s) PlaceNear(TileType.WeaponRack, s.Item1 + 6, s.Item2, 2, out _);
                // By the ways in: the barracks and their yard, the stable.
                if (Must(TileType.Barracks, fronts, WayIn(plan, 0), plan) is (int, int) b)
                    foreach (int i in new[] { 0, 3, 6 }) PlaceNear(TileType.TrainingDummy, b.Item1 + i, b.Item2 + 5, 2, out _);
                Must(TileType.Stable, fronts, WayIn(plan, 1), plan);
                // The chapels either side of the court, on the streets halfway out.
                Must(TileType.Temple, fronts, (c.X - 32, c.Y - 12), plan);
                Must(TileType.Temple, fronts, (c.X + 32, c.Y - 12), plan);
                // Houses along the lanes first, then the main streets; lamps and banners beside the main streets.
                int laid = Houses(plan, Nearest(fronts, p, f => !f.Main).Concat(Nearest(fronts, p, f => f.Main)), 40, 18, 32);
                if (laid < 40) laid += Alleys(plan, 40 - laid, 2);
                if (laid < 34) laid += Alleys(plan, 34 - laid, 1);
                if (laid < 30) Alleys(plan, 30 - laid, 0);
                int n = 0;
                foreach (var street in plan.Mains)
                    for (int k = 4; k < street.Count; k += 9)
                    {
                        var (x, y) = street[k];
                        if (!Place(x + 2, y - 2, n % 2 == 0 ? TileType.LampPost : TileType.RoyalBanner)) Place(x - 2, y - 2, TileType.LampPost);
                        n++;
                    }
                // The city wall, two thick, towers where it turns and by its gates, farm plots past them.
                var gates = Walls(plan, TileType.CastleWall, 2);
                Gates(plan, gates);
                Towers(gates, TileType.CastleWall);
                Fields(plan, 2);
                EdgeTrees(11, TileType.MushroomTree);
                // The queen by her throne, her people on the palace steps.
                wanted.Add((_cx + c.X, _cy + c.Y + 6));
                wanted.Add((_cx + c.X - 2, _cy + c.Y + 5));
            }
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Version 10's grown village and royal city (Docs/Towns.md), laid out anew by version 11 (Docs/TownLayout.md 묶음 T1).
    public class TownTests
    {
        static GeneratedWorld Make(ulong seed, int version) =>
            WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Shipped.Arenas, version, Tiles.Shipped.Terrain);

        static HashSet<(int, int)> Reached(TileMap map, int x0, int y0, int reach)
        {
            var seen = new HashSet<(int, int)> { (x0, y0) };
            var queue = new Queue<(int X, int Y)>();
            queue.Enqueue((x0, y0));
            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    if (!map.InBounds(nx, ny) || System.Math.Abs(nx - x0) > reach || System.Math.Abs(ny - y0) > reach || map.IsSolid(nx, ny) || !seen.Add((nx, ny))) continue;
                    queue.Enqueue((nx, ny));
                }
            }
            return seen;
        }

        [TestCase(1UL, 10)]
        [TestCase(2UL, 10)]
        [TestCase(3UL, 10)]
        [TestCase(1UL, 11)]
        [TestCase(2UL, 11)]
        [TestCase(3UL, 11)]
        [TestCase(4UL, 11)]
        [TestCase(5UL, 11)]
        [TestCase(6UL, 11)]
        [TestCase(7UL, 11)]
        [TestCase(8UL, 11)]
        [TestCase(9UL, 11)]
        [TestCase(10UL, 11)]
        public void TheTownsAreGrownAndHaveTheirBuildingsAndEveryWayIn(ulong seed, int version)
        {
            Assert.AreEqual(10, WorldGenerator.GrownTownVersion);
            Assert.AreEqual(11, WorldGenerator.TownVersion);
            Assert.GreaterOrEqual(WorldGenerator.NewWorldVersion, WorldGenerator.TownVersion);
            bool planned = version >= WorldGenerator.TownVersion;
            var world = Make(seed, version);
            var village = world.Places.Single(p => p.Definition.Id == "dawn_village");
            var city = world.Places.Single(p => p.Definition.Id == "royal_city");
            Assert.AreEqual(WorldGenerator.VillageRadius, village.Radius);
            Assert.AreEqual(planned ? WorldGenerator.PlannedCityRadius : WorldGenerator.CityRadius, city.Radius);
            Assert.AreEqual(9, village.Definition.Radius, "the sheet is untouched");

            int Count(PlaceSite site, TileType type)
            {
                int n = 0;
                for (int y = site.Y - site.Radius; y <= site.Y + site.Radius; y++)
                    for (int x = site.X - site.Radius; x <= site.X + site.Radius; x++)
                        if (world.Map.InBounds(x, y) && world.Map[x, y] == type) n++;
                return n;
            }
            foreach (var type in new[] { TileType.Inn, TileType.Smithy, TileType.Temple, TileType.Stable }) Assert.GreaterOrEqual(Count(village, type), 1, $"village {type}");
            Assert.GreaterOrEqual(Count(village, TileType.Shop), 2);
            Assert.GreaterOrEqual(Count(village, TileType.Cottage) + Count(village, TileType.Cabin), planned ? 12 : 15);
            Assert.LessOrEqual(Count(village, TileType.Cottage) + Count(village, TileType.Cabin), planned ? 20 : 40);
            // Version 11's farm plots lie past the palisade's gates (dug from the rock where need be): one at least.
            Assert.GreaterOrEqual(Count(village, TileType.Scarecrow), planned ? 1 : 2, "farm plots");
            foreach (var type in new[] { TileType.Palace, TileType.Throne, TileType.Barracks, TileType.Stable, TileType.Inn, TileType.Smithy }) Assert.AreEqual(1, Count(city, type), $"city {type}");
            Assert.AreEqual(2, Count(city, TileType.Temple));
            Assert.GreaterOrEqual(Count(city, TileType.Cottage) + Count(city, TileType.Cabin), planned ? 30 : 25);
            Assert.LessOrEqual(Count(city, TileType.Cottage) + Count(city, TileType.Cabin), planned ? 45 : 60);
            // Version 11 (묶음 T3): the square court's corner towers and the city wall's, a palisade round the village, gates.
            Assert.GreaterOrEqual(Count(city, TileType.Tower), planned ? 8 : 10);
            if (planned)
            {
                Assert.Greater(Count(village, TileType.TimberWall), 30, "the palisade");
                Assert.Greater(Count(city, TileType.CastleWall), 300, "the city wall and the court's");
                Assert.IsNotEmpty(village.Gates, "the village's gates");
                Assert.IsNotEmpty(city.Gates, "the city's gates");
                foreach (var (gx, gy) in village.Gates.Concat(city.Gates)) Assert.IsTrue(Structures.IsWay(world.Map[gx, gy]), $"a gate is a street: {world.Map[gx, gy]} at ({gx},{gy})");
            }
            Assert.Greater(Count(city, TileType.Water), 100, "the moat");

            // Version 11 (묶음 T4): the mining town and the harbour are towns of radius 38, each with what marks it.
            var mine = world.Places.Single(p => p.Definition.Id == "iron_valley");
            var harbor = world.Places.Single(p => p.Definition.Id == "mist_harbor");
            if (planned)
            {
                foreach (var site in new[] { mine, harbor })
                {
                    Assert.AreEqual(WorldGenerator.TownRadius, site.Radius, site.Definition.Id);
                    foreach (var type in new[] { TileType.Inn, TileType.Smithy }) Assert.GreaterOrEqual(Count(site, type), 1, $"{site.Definition.Id} {type}");
                    Assert.GreaterOrEqual(Count(site, TileType.Shop), 2, $"{site.Definition.Id} shops");
                    Assert.GreaterOrEqual(Count(site, TileType.MarketStall), 4, $"{site.Definition.Id} stalls");
                    int houses = Count(site, TileType.Cottage) + Count(site, TileType.Cabin) + Count(site, TileType.MinerHut);
                    Assert.That(houses, Is.InRange(20, 30), $"{site.Definition.Id} houses");
                    Assert.Greater(Count(site, TileType.CastleWall), 20, $"{site.Definition.Id}: the stone wall");
                }
                Assert.AreEqual(1, Count(mine, TileType.MineEntrance), "the mine's entrance");
                Assert.Greater(Count(mine, TileType.Rail), 10, "the rail down to the market");
                Assert.Greater(Count(mine, TileType.MinerHut), 8, "miners' huts");
                Assert.Greater(Count(harbor, TileType.Water), 300, "the lake");
                Assert.Greater(Count(harbor, TileType.Dock), 12, "the piers");
                Assert.GreaterOrEqual(Count(harbor, TileType.Boat), 2, "boats");
                Assert.AreEqual(1, Count(harbor, TileType.Lighthouse), "the lighthouse");

                // 묶음 T3·T4's 남은 흠 (2026-12-01): no stone wall at the mine's mouth, nets on the quay, no long bridge over
                // the lake, and farmhouses by the city's fields.
                int Near(PlaceSite site, TileType type, int cx, int cy, int r)
                {
                    int n = 0;
                    for (int y = cy - r; y <= cy + r; y++)
                        for (int x = cx - r; x <= cx + r; x++)
                            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r && world.Map[x, y] == type) n++;
                    return n;
                }
                int ex = 0, ey = 0;
                for (int y = mine.Y - mine.Radius; y <= mine.Y + mine.Radius; y++)
                    for (int x = mine.X - mine.Radius; x <= mine.X + mine.Radius; x++)
                        if (world.Map[x, y] == TileType.MineEntrance) (ex, ey) = (x, y);
                Assert.LessOrEqual(Near(mine, TileType.CastleWall, ex, ey, 6), 4, "the wall keeps off the mine's mouth");
                Assert.GreaterOrEqual(Count(harbor, TileType.NetRack), 2, "net racks");
                Assert.Less(Near(harbor, TileType.Dock, harbor.X, harbor.Y, harbor.Radius + 2), 130, "no long bridge over the lake");
                int farmhouses = 0;
                for (int y = city.Y - city.Radius; y <= city.Y + city.Radius; y++)
                    for (int x = city.X - city.Radius; x <= city.X + city.Radius; x++)
                        if (world.Map[x, y] == TileType.Scarecrow) farmhouses += Near(city, TileType.Cabin, x, y, 10);
                Assert.GreaterOrEqual(farmhouses, 1, "a farmhouse by the fields");
            }
            else Assert.AreEqual(mine.Definition.Radius, mine.Radius, "version 10 keeps the small mining village");

            // From the waypoint every person, and every road that comes up to the plaza, is walked to.
            foreach (var site in planned ? new[] { village, city, mine, harbor } : new[] { village, city })
            {
                var reached = Reached(world.Map, site.X, site.Y, site.Radius + 3);
                foreach (var (character, at) in site.People)
                    Assert.IsTrue(reached.Contains((TileMap.Cell(at.X), TileMap.Cell(at.Y))), $"{site.Definition.Id}: {character.Name}");
                // Version 11 (묶음 T2): every building's door (the middle of the row below it) is walked to.
                if (planned)
                    for (int y = site.Y - site.Radius; y <= site.Y + site.Radius; y++)
                        for (int x = site.X - site.Radius; x <= site.X + site.Radius; x++)
                        {
                            var t = world.Map[x, y];
                            if (!Structures.IsTownBuilding(t) || t == TileType.Palace || t == TileType.MarketStall) continue;
                            var (w, _) = Structures.Footprint(t);
                            Assert.IsTrue(reached.Contains((x + w / 2, y - 1)), $"{site.Definition.Id}: the door of the {t} at ({x},{y})");
                        }
                int edge = site.Radius + 2;
                for (int y = site.Y - edge; y <= site.Y + edge; y++)
                    for (int x = site.X - edge; x <= site.X + edge; x++)
                    {
                        int d = (x - site.X) * (x - site.X) + (y - site.Y) * (y - site.Y);
                        if (d > site.Radius * site.Radius && d <= edge * edge && world.Map[x, y] == TileType.Road)
                            Assert.IsTrue(reached.Contains((x, y)), $"{site.Definition.Id}: the road at ({x},{y})");
                    }
            }
        }

        // Version 11 (묶음 T1): inside the same circle the clearing is lumps, not round, and differs seed to seed; the
        // market is off the middle; the royal court stands at the north end, whole, its gate looking down the axis.
        [TestCase(1UL)]
        [TestCase(2UL)]
        [TestCase(6UL)]
        public void TheNewTownsAreLumpsInTheCircleWithTheMarketOffTheMiddle(ulong seed)
        {
            var world = Make(seed, WorldGenerator.TownVersion);
            Assert.AreEqual(WorldGenerator.TownVersion, world.Version);
            var other = Make(seed + 10, WorldGenerator.TownVersion);
            foreach (var id in new[] { "dawn_village", "royal_city" })
            {
                var site = world.Places.Single(p => p.Definition.Id == id);
                Assert.AreEqual(id == "dawn_village" ? WorldGenerator.VillageRadius : WorldGenerator.PlannedCityRadius, site.Radius, "the circle is the edge it keeps to");
                string Shape(GeneratedWorld w)
                {
                    var s = w.Places.Single(p => p.Definition.Id == id);
                    var text = new System.Text.StringBuilder();
                    for (int dy = -s.Radius; dy <= s.Radius; dy++)
                        for (int dx = -s.Radius; dx <= s.Radius; dx++)
                            text.Append(dx * dx + dy * dy <= s.Radius * s.Radius && w.Map[s.X + dx, s.Y + dy] == TileType.Wall ? '#' : '.');
                    return text.ToString();
                }
                int inside = 0, rock = 0;
                for (int dy = -site.Radius; dy <= site.Radius; dy++)
                    for (int dx = -site.Radius; dx <= site.Radius; dx++)
                    {
                        if (dx * dx + dy * dy > site.Radius * site.Radius) continue;
                        inside++;
                        if (world.Map[site.X + dx, site.Y + dy] == TileType.Wall) rock++;
                    }
                Assert.Greater(rock * 100 / inside, 15, $"{id}: rock is left round the clearing");
                Assert.Less(rock * 100 / inside, 60, $"{id}: the clearing is most of the circle");
                Assert.AreNotEqual(Shape(world), Shape(other), $"{id}: another seed, another shape");
                // The market: its stalls' middle is off the waypoint.
                var stalls = new List<(int X, int Y)>();
                for (int y = site.Y - site.Radius; y <= site.Y + site.Radius; y++)
                    for (int x = site.X - site.Radius; x <= site.X + site.Radius; x++)
                        if (world.Map[x, y] == TileType.MarketStall) stalls.Add((x - site.X, y - site.Y));
                Assert.GreaterOrEqual(stalls.Count, 6, id);
                int mx = stalls.Sum(s => s.X) / stalls.Count, my = stalls.Sum(s => s.Y) / stalls.Count;
                Assert.Greater(mx * mx + my * my, 9, $"{id}: the market is off the middle");
            }
            var city = world.Places.Single(p => p.Definition.Id == "royal_city");
            Assert.Greater(city.Court.Y - city.Y, 15, "the court at the north end");
            int palaceY = int.MinValue;
            for (int y = city.Y - city.Radius; y <= city.Y + city.Radius; y++)
                for (int x = city.X - city.Radius; x <= city.X + city.Radius; x++)
                    if (world.Map[x, y] == TileType.Palace) palaceY = y;
            Assert.Greater(palaceY, city.Court.Y, "the palace at the court's north");
            Assert.AreEqual(TileType.RedCarpet, world.Map[city.Court.X, city.Court.Y - 10], "the carpet up the axis");
            // The court is square (2026-11-29): water along its whole south side, castle wall at its corners' towers.
            for (int dx = -15; dx <= 15; dx++)
                if (System.Math.Abs(dx) > 1) Assert.AreEqual(TileType.Water, world.Map[city.Court.X + dx, city.Court.Y - 18], $"the moat's straight south side at {dx}");
            Assert.AreEqual(TileType.Water, world.Map[city.Court.X + 21, city.Court.Y + 18], "the moat's square corner");
        }

        [Test]
        public void WorldsOfVersionNineKeepTheirSmallPlaces()
        {
            var nine = Make(1, WorldGenerator.HarvestVersion);
            Assert.AreEqual(9, nine.Places.Single(p => p.Definition.Id == "dawn_village").Radius);
            Assert.AreEqual(10, nine.Places.Single(p => p.Definition.Id == "royal_city").Radius);
            for (int y = 0; y < nine.Map.Height; y++)
                for (int x = 0; x < nine.Map.Width; x++)
                    Assert.IsFalse(Structures.IsTownBuilding(nine.Map[x, y]));
        }

        [Test]
        public void TheTownsPeopleWalkTheStreetsStandAtTheGatesAndTheStalls()
        {
            var kinds = TownsfolkSheet.Parse(System.IO.File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Story/" + TownsfolkSheet.File)));
            Assert.GreaterOrEqual(kinds.Count, 8);
            var world = Make(2, WorldGenerator.TownVersion);
            foreach (var site in world.Places.Where(p => p.Definition.Style is "village" or "kingdom" or "mine" or "harbor"))
            {
                var people = Townsfolk.Of(site, world.Map, kinds, 2);
                Assert.AreEqual(kinds.Where(k => k.Place == site.Definition.Id).Sum(k => k.Count), people.Count, site.Definition.Id);
                CollectionAssert.AreEqual(people.Select(p => p.Route.Count), Townsfolk.Of(site, world.Map, kinds, 2).Select(p => p.Route.Count), "the same on every client");
                foreach (var person in people)
                {
                    foreach (long clock in new long[] { 100, 4000, 9000, 15000 })
                    {
                        var at = person.At(clock);
                        Assert.LessOrEqual(Vec2.Distance(at, site.Center), site.Radius + 1, person.Kind.Id);
                        Assert.IsFalse(world.Map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y)), $"{person.Kind.Id} walks on open ground");
                    }
                    if (person.Kind.Walk == "wander") Assert.Greater(person.Route.Count, 2, "walks somewhere");
                    if (person.Kind.Walk == "stall") Assert.AreEqual(1, person.Route.Count);
                }
            }
            var nine = Make(2, WorldGenerator.HarvestVersion);
            Assert.IsEmpty(Townsfolk.Of(nine.Places.First(p => p.Definition.Style == "village"), nine.Map, kinds, 2), "only the grown towns");
        }
    }
}

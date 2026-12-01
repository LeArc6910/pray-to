using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Where the stars fell (Docs/LevelCap60.md LC2, World.Starfall.cs): one deep room each of the abyss, the ice caves
    // and the mushroom forest, picked by the seed; once the progress level reaches the void lord's, stardust veins round
    // them and the star monsters' packs in them, saved with the world.
    public class StarfallTests
    {
        const int Size = 512;

        static WorldHost Rooms(ulong seed = 5) => new WorldHost(seed, Monsters.Shipped, Gear.Data,
            new HostConfig { MapSize = Size, MapVersion = WorldGenerator.RoomVersion }, tiles: Tiles.Shipped, story: Tales.Shipped);

        static int Veins(World world) =>
            Enumerable.Range(0, world.Map.Height).Sum(y => Enumerable.Range(0, world.Map.Width).Count(x => world.Map[x, y] == TileType.StardustOre));

        [Test]
        public void ADeepRoomOfEachBiomeIsPickedTheSameForTheSameSeed()
        {
            var world = Rooms().World;
            var sites = world.StarfallRooms;
            Assert.That(sites.Count, Is.GreaterThan(0), "a world of rooms has sites");
            Assert.That(sites.Count, Is.LessThanOrEqualTo(World.StarfallBiomes.Length));
            Assert.IsTrue(sites.All(r => World.StarfallBiomes.Contains(r.Biome)));
            Assert.AreEqual(sites.Select(r => r.Biome).Distinct().Count(), sites.Count, "one a biome");
            Assert.AreEqual(sites.Select(r => r.Index), Rooms().World.StarfallRooms.Select(r => r.Index));
            Assert.IsFalse(world.StarsFallen);
            Assert.AreEqual(0, Veins(world), "no stardust before the stars fall");
        }

        [Test]
        public void TheStarsFallOnceTheVoidLordIsDown()
        {
            var host = Rooms();
            var world = host.World;
            world.Restore(Enumerable.Empty<TileChange>(), Enumerable.Empty<(CropDefinition, int, int, long, long)>(), World.StarfallLevel - 1);
            world.Step();
            Assert.IsFalse(world.StarsFallen, "not before the progress level reaches the void lord's");

            world.Restore(Enumerable.Empty<TileChange>(), Enumerable.Empty<(CropDefinition, int, int, long, long)>(), World.StarfallLevel);
            world.Step();
            Assert.IsTrue(world.StarsFallen);
            Assert.That(Veins(world), Is.GreaterThan(world.StarfallRooms.Count * 4), "stardust round each site");
            Assert.IsTrue(world.ChangedTiles().Any(t => t.Type == TileType.StardustOre), "the veins are saved and sent as changed tiles");
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Starfall));
            foreach (var room in world.StarfallRooms)
            {
                Assert.IsTrue(world.InStarfall(room.Center));
                bool near = Enumerable.Range(room.Y - room.Radius - World.StarfallReach, 2 * (room.Radius + World.StarfallReach) + 1).Any(y =>
                    Enumerable.Range(room.X - room.Radius - World.StarfallReach, 2 * (room.Radius + World.StarfallReach) + 1)
                        .Any(x => world.Map.InBounds(x, y) && world.Map[x, y] == TileType.StardustOre));
                Assert.IsTrue(near, $"stardust round room {room.Index}");
                int own = Enumerable.Range(room.Y - room.Radius - World.StarfallSearch, 2 * (room.Radius + World.StarfallSearch) + 1).Sum(y =>
                    Enumerable.Range(room.X - room.Radius - World.StarfallSearch, 2 * (room.Radius + World.StarfallSearch) + 1)
                        .Count(x => world.Map.InBounds(x, y) && world.Map[x, y] == TileType.StardustOre));
                Assert.That(own, Is.GreaterThanOrEqualTo(World.StarfallMinVeins), $"enough stardust at room {room.Index} ({room.Biome}, radius {room.Radius})");
            }
        }

        // Big round rooms have little rock near their middle, small ones open into wide caves: every site still gets
        // its share of stardust, whatever the seed.
        [TestCase(2UL)]
        [TestCase(3UL)]
        [TestCase(5UL)]
        [TestCase(11UL)]
        public void EverySiteGetsEnoughStardust(ulong seed)
        {
            var world = Rooms(seed).World;
            world.FallStars();
            foreach (var room in world.StarfallRooms)
            {
                int reach = room.Radius + World.StarfallSearch, own = 0;
                for (int y = room.Y - reach; y <= room.Y + reach; y++)
                    for (int x = room.X - reach; x <= room.X + reach; x++)
                        if (world.Map.InBounds(x, y) && world.Map[x, y] == TileType.StardustOre) own++;
                Assert.That(own, Is.GreaterThanOrEqualTo(World.StarfallMinVeins), $"seed {seed} {room.Biome} radius {room.Radius}");
            }
        }

        // A deep abyss room often has a waypoint in its middle, kept clear of packs: the site's camp still has ground
        // (once its leader found none near the middle and the camp was left unmade).
        [TestCase(1UL)]
        [TestCase(3UL)]
        [TestCase(8UL)]
        [TestCase(15UL)]
        public void EverySitesCampIsMade(ulong seed)
        {
            var world = Rooms(seed).World;
            world.FallStars();
            foreach (var room in world.StarfallRooms)
            {
                var pack = world.RoomPack(room, 0);
                Assert.That(pack.Roster.Count, Is.GreaterThan(0), $"seed {seed} {room.Biome} radius {room.Radius}");
                Assert.AreNotEqual(EliteRank.None, pack.Elite);
                Assert.AreEqual(World.StarfallPlace, pack.Definition.Place);
            }
        }

        [Test]
        public void TheSitesPacksAreTheStarMonsters()
        {
            var host = Rooms();
            var world = host.World;
            world.FallStars();
            var site = world.StarfallRooms.First();
            var player = world.AddPlayer("a", Gear.Wearing("stardust_sword", "stardust_armor"));
            player.Position = site.Center;
            for (int i = 0; i < World.Ticks(2); i++) world.Step();
            var packs = world.Packs.Where(p => p.Room == site && p.Roster.Count > 0).ToList();
            Assert.That(packs.Count, Is.GreaterThan(0), "the site's packs muster");
            Assert.IsTrue(packs.All(p => p.Definition.Place == World.StarfallPlace), string.Join(", ", packs.Select(p => p.Definition.Id)));
            Assert.IsTrue(packs.SelectMany(p => p.Roster).All(m => m.Band == 6), "star monsters are of the sixth band");
            Assert.IsTrue(packs.Any(p => p.Slot == 0 && p.Elite != EliteRank.None), "an elite leads the site's first pack");
        }

        [Test]
        public void TheStarPacksComeNowhereElse()
        {
            var world = Rooms().World;
            world.FallStars();
            for (int i = 0; i < 4; i++)
            {
                var player = world.AddPlayer("p" + i, null);
                player.Position = world.Spawn;
            }
            for (int i = 0; i < World.Ticks(2); i++) world.Step();
            var sites = world.StarfallRooms.ToList();
            Assert.IsTrue(world.Packs.Where(p => !sites.Contains(p.Room)).All(p => p.Definition.Place != World.StarfallPlace));
        }

        [Test]
        public void TheFallIsSavedAndTheVeinsComeBack()
        {
            var host = Rooms();
            host.World.FallStars();
            int veins = Veins(host.World);
            var save = WorldSave.Read(host.SaveWorld(now: 5_000), Tiles.Shipped);
            Assert.IsTrue(save.StarsFallen);

            var again = Rooms(save.Seed);
            again.Restore(save);
            Assert.IsTrue(again.World.StarsFallen);
            Assert.AreEqual(veins, Veins(again.World));
            // Mined ones stay mined: the stars do not fall a second time.
            again.World.Step();
            Assert.IsFalse(again.World.TakeEvents().Any(e => e.Type == SimEventType.Starfall));
        }

        [Test]
        public void RiftsKeepToTheVoid()
        {
            var kinds = World.RiftKinds(Monsters.Shipped.Monsters);
            Assert.IsTrue(kinds.All(m => m.Band <= DamageBands.RiftBand), string.Join(", ", kinds.Where(m => m.Band > DamageBands.RiftBand).Select(m => m.Id)));
            Assert.IsTrue(kinds.Any(m => m.Id == "void_wisp"));
        }
    }
}

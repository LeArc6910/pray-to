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

        static int Veins(World world, TileType ore = TileType.StardustOre) =>
            Enumerable.Range(0, world.Map.Height).Sum(y => Enumerable.Range(0, world.Map.Width).Count(x => world.Map[x, y] == ore));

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

        // The great star (Docs/LevelCap60.md LC7): once Kyle's trial is passed, into the sand, the lake and the lava, with
        // orichalcum and the monsters of the seventh band.
        [Test]
        public void TheGreatStarFallsOnceKyleIsDown()
        {
            var world = Rooms().World;
            Assert.That(world.GreatStarRooms.Count, Is.GreaterThan(0));
            Assert.IsTrue(world.GreatStarRooms.All(r => World.GreatStarBiomes.Contains(r.Biome)));
            Assert.AreEqual(World.GreatStarLevel, Bosses.Shipped.Find("hero_kyle").DropLevel);
            world.Restore(Enumerable.Empty<TileChange>(), Enumerable.Empty<(CropDefinition, int, int, long, long)>(), World.GreatStarLevel - 1);
            world.Step();
            Assert.IsTrue(world.StarsFallen);
            Assert.IsFalse(world.GreatStarFallen, "not before Kyle");
            Assert.AreEqual("stardust_ore", world.StarOre);
            Assert.AreEqual(0, Veins(world, TileType.OrichalcumOre), "no orichalcum before the great star falls");
            world.TakeEvents();

            world.Restore(Enumerable.Empty<TileChange>(), Enumerable.Empty<(CropDefinition, int, int, long, long)>(), World.GreatStarLevel);
            world.Step();
            Assert.IsTrue(world.GreatStarFallen);
            Assert.AreEqual("orichalcum_ore", world.StarOre);
            var events = world.TakeEvents().Where(e => e.Type == SimEventType.Starfall).ToList();
            Assert.That(events.Count, Is.GreaterThan(0));
            Assert.IsTrue(events.All(e => e.Target == World.GreatStar), "the great star's own banner");
        }

        [TestCase(1UL)]
        [TestCase(3UL)]
        [TestCase(5UL)]
        [TestCase(11UL)]
        public void EveryGreatSiteHasItsOreAndItsCamp(ulong seed)
        {
            var world = Rooms(seed).World;
            world.FallGreatStar();
            foreach (var room in world.GreatStarRooms)
            {
                int reach = room.Radius + World.StarfallSearch, own = 0;
                for (int y = room.Y - reach; y <= room.Y + reach; y++)
                    for (int x = room.X - reach; x <= room.X + reach; x++)
                        if (world.Map.InBounds(x, y) && world.Map[x, y] == TileType.OrichalcumOre) own++;
                Assert.That(own, Is.GreaterThanOrEqualTo(World.StarfallMinVeins), $"seed {seed} {room.Biome} radius {room.Radius}");
                var pack = world.RoomPack(room, 0);
                Assert.That(pack.Roster.Count, Is.GreaterThan(0), $"seed {seed} {room.Biome}");
                Assert.AreNotEqual(EliteRank.None, pack.Elite);
                Assert.AreEqual(World.GreatStarPlace, pack.Definition.Place);
                Assert.IsTrue(pack.Roster.All(m => m.Band == 7), "the great star's monsters are of the seventh band");
            }
        }

        [Test]
        public void TheGreatFallIsSavedAndAnOlderSaveHasNone()
        {
            var host = Rooms();
            host.World.FallStars();
            host.World.FallGreatStar();
            int veins = Veins(host.World, TileType.OrichalcumOre);
            byte[] bytes = host.SaveWorld(now: 5_000);
            var again = Rooms();
            again.Restore(WorldSave.Read(bytes, Tiles.Shipped));
            Assert.IsTrue(again.World.GreatStarFallen);
            Assert.AreEqual(veins, Veins(again.World, TileType.OrichalcumOre));
            again.World.Step();
            Assert.IsFalse(again.World.TakeEvents().Any(e => e.Type == SimEventType.Starfall), "not a second time");

            // A save of format 19 ended with the first stars.
            byte[] older = bytes.Take(bytes.Length - 1).ToArray();
            Assert.AreEqual(WorldSave.FormatVersion, System.BitConverter.ToInt32(older, 4));
            older[4] = 19;
            var old = WorldSave.Read(older, Tiles.Shipped);
            Assert.IsTrue(old.StarsFallen);
            Assert.IsFalse(old.GreatStarFallen);
        }

        // Each vein wants the pickaxe of the metal before it (the owner's choice, 2026-12-29), and that pickaxe is made
        // without the vein's own ore, so no step is ever shut.
        // The abyss's vault pays in the newest star's ore besides, and nothing of it before a star falls (LC7).
        [Test]
        public void TheDeepVaultPaysInTheNewestStarsOre()
        {
            foreach (var (stars, ore) in new[] { (0, (string)null), (1, "stardust_ore"), (2, "orichalcum_ore") })
            {
                World world = null;
                Poi vault = null;
                foreach (ulong seed in new ulong[] { 1, 3, 5, 11, 2, 4 })
                {
                    world = Rooms(seed).World;
                    if ((vault = world.Pois.FirstOrDefault(p => p.Definition.Id == "vault_void")) != null) break;
                }
                Assert.IsNotNull(vault, "a world with a deep vault");
                if (stars > 0) world.FallStars();
                if (stars > 1) world.FallGreatStar();
                var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
                player.Position = vault.Center;
                Assert.IsTrue(world.UsePoi(player.Id, vault.Index));
                int Of(string id) => player.Inventory.CountOf(Gear.Data.Materials.First(m => m.Id == id));
                Assert.That(Of("void_ore"), Is.GreaterThanOrEqualTo(6), "its own reward stays");
                foreach (string star in new[] { "stardust_ore", "orichalcum_ore" })
                    if (star == ore) Assert.That(Of(star), Is.GreaterThanOrEqualTo(World.StarVaultOreMin), star);
                    else Assert.AreEqual(0, Of(star), $"{stars} stars: no {star}");
            }
        }

        [Test]
        public void EveryVeinWantsThePickaxeOfTheMetalBefore()
        {
            var veins = new[] { TileType.CopperOre, TileType.IronOre, TileType.MithrilOre, TileType.ObsidianOre, TileType.VoidOre, TileType.StardustOre, TileType.OrichalcumOre };
            var metals = new[] { "copper", "iron", "mithril", "obsidian", "void", "stardust", "orichalcum" };
            for (int i = 1; i < veins.Length; i++)
            {
                var before = Gear.Data.FindBase(metals[i - 1] + "_pickaxe");
                Assert.AreEqual(before.Level, Tiles.Shipped.Find(veins[i]).Pickaxe, $"{metals[i]} with a {before.Id}");
                var made = Gear.Data.Recipes.First(r => r.Item == before).Ingredients.Select(n => n.Material.Id).ToList();
                Assert.IsFalse(made.Any(m => metals.Skip(i).Any(m.StartsWith)), $"{before.Id} asks for nothing of its own vein's or later: {string.Join(", ", made)}");
                Assert.AreEqual(metals[i - 1] + (i == 1 ? "_ore" : "_bar"), made[0]);
            }
            // The best of all digs everything.
            Assert.IsTrue(Tiles.Shipped.Tiles.All(t => t.Pickaxe <= Gear.Data.FindBase("orichalcum_pickaxe").Level));
        }

        [TestCase(TileType.MithrilOre, "copper_pickaxe", "iron_pickaxe", "mithril_ore")]
        [TestCase(TileType.VoidOre, "mithril_pickaxe", "obsidian_pickaxe", "void_ore")]
        [TestCase(TileType.StardustOre, "obsidian_pickaxe", "void_pickaxe", "stardust_ore")]
        [TestCase(TileType.OrichalcumOre, "void_pickaxe", "stardust_pickaxe", "orichalcum_ore")]
        public void AVeinTurnsAwayAPickaxeOneShort(TileType vein, string weak, string strong, string ore)
        {
            (World, Player) Facing(string pickaxe)
            {
                var map = Maps.FromRows(
                    "#######",
                    "#.....#",
                    "#..#..#",
                    "#.....#",
                    "#######");
                map[3, 2] = vein;
                var world = new World(map, TileMap.Center(2, 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
                var player = world.AddPlayer("a", Gear.Wearing(pickaxe));
                world.MovePlayer(player.Id, player.Position, new Vec2(1, 0), 1);
                world.SetAttacking(player.Id, true);
                return (world, player);
            }

            var (shut, _) = Facing(weak);
            shut.Step();
            Assert.AreEqual(World.NeedsBetterPickaxe, shut.TakeEvents().Single(e => e.Type == SimEventType.Dug).Amount, weak);

            var (open, miner) = Facing(strong);
            for (int i = 0; i < World.TicksPerSecond * 20 && open.Map[3, 2] == vein; i++) open.Step();
            Assert.AreEqual(TileType.Floor, open.Map[3, 2], strong);
            Assert.AreEqual(1, miner.Inventory.CountOf(Gear.Data.FindMaterial(ore)));
        }
    }
}

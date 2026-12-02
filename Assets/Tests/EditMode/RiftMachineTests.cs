using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Game.Core.Tests.Builds;

namespace Game.Core.Tests
{
    // Rift defense D4 (Docs/RiftDefense.md 6·7절): the turret's tiers, the mortar and its shells, the repair pillar, and
    // the four map shapes with their level's look.
    public class RiftMachineTests
    {
        static readonly MaterialDefinition Shard = Gear.Data.FindMaterial(World.RiftShard);
        static readonly MaterialDefinition ShellItem = Gear.Data.FindMaterial(World.Shell);
        static readonly MaterialDefinition AmmoItem = Gear.Data.FindMaterial(World.Ammo);

        static World Portal(out Player player)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map[40, 21] = TileType.RiftAltar;
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            player = world.AddPlayer("a", Gear.Wearing("iron_sword"));
            player.Position = TileMap.Center(40, 20);
            player.Inventory.AddMaterial(Shard, 10);
            return world;
        }

        static RiftRun Opened(World world, Player player, int level)
        {
            foreach (var boss in World.RiftLevels.Single(r => r.Level == level).Bosses) player.Records[(RecordKind.Boss, boss)] = 1;
            Assert.IsTrue(world.OpenRiftDefense(player.Id, level, 1));
            Run(world, World.EnterSeconds + 0.2f);
            return world.RiftRuns.Single();
        }

        [Test]
        public void TheNewMachinesAreMadeAndPutDown()
        {
            foreach (var (id, tile) in new[] { ("mortar", TileType.Mortar), ("repair_pillar", TileType.RepairPillar), ("mithril_turret", TileType.MithrilTurret),
                ("void_turret", TileType.VoidTurret), ("stardust_turret", TileType.StardustTurret) })
            {
                var material = Gear.Data.FindMaterial(id);
                Assert.IsNotNull(material, id);
                Assert.AreEqual(tile, material.Places, id);
                Assert.IsNotNull(Tiles.Shipped.Machine(tile), id + " is a machine");
                Assert.IsTrue(Gear.Data.Recipes.Any(r => r.Material == material && World.Assembles(r)), id + " is made at a workbench or an assembler");
                Assert.IsTrue(World.RiftPlaceableKind(tile), id);
            }
            Assert.IsTrue(Tiles.Shipped.Machine(TileType.RepairPillar).PowerOnly);
            Assert.AreEqual(5, Gear.Data.Recipes.Single(r => r.Material == ShellItem).Count, "five shells a make");
            // Each tier is made from the one below.
            Assert.IsTrue(Gear.Data.Recipes.Single(r => r.Id == "void_turret").Ingredients.Any(i => i.Material.Id == "mithril_turret"));
            Assert.IsTrue(Gear.Data.Recipes.Single(r => r.Id == "stardust_turret").Ingredients.Any(i => i.Material.Id == "void_turret"));
            Assert.IsTrue(World.ShooterTakes(TileType.Mortar, ShellItem) && !World.ShooterTakes(TileType.Mortar, AmmoItem));
            Assert.IsTrue(World.ShooterTakes(TileType.VoidTurret, AmmoItem) && !World.ShooterTakes(TileType.VoidTurret, ShellItem));
        }

        [Test]
        public void ATurretBelowTheLevelsTierFallsShort()
        {
            Assert.AreEqual(0, World.RiftTier(25));
            Assert.AreEqual(1, World.RiftTier(35));
            Assert.AreEqual(2, World.RiftTier(45));
            Assert.AreEqual(3, World.RiftTier(60));

            var world = Portal(out var player);
            // Outside a rift each tier is a half more.
            float flat = world.TurretDamageAt(new Vec2(10, 10), 0);
            Assert.AreEqual(flat * 2.5f, world.TurretDamageAt(new Vec2(10, 10), 3), 0.01f);

            var run = Opened(world, player, 50);
            float iron = world.TurretDamageAt(run.Tower, 0), stardust = world.TurretDamageAt(run.Tower, 3);
            Assert.AreEqual(0.216f, iron / stardust, 0.01f, "iron at 50 is 0.6³ of the stardust turret");
            Assert.AreEqual(stardust, world.TurretDamageAt(run.Tower, 4), 0.01f, "no more for a tier above");
        }

        [Test]
        public void TheMortarLobsAShellIntoTheCrowdButNotNear()
        {
            var world = new World(Maps.Room(40), TileMap.Center(20, 18), Monsters.Shipped, 3, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            var player = world.AddPlayer("a", Gear.Wearing("obsidian_armor", "obsidian_helmet"));
            Place(world, player, Gear.Data.FindMaterial("mortar"), 20, 20, new Vec2(0, 1));
            var slime = Monsters.Shipped.Monsters.First(m => m.Id == "slime");
            // One close by, which it cannot shoot; behind a wall of stone, a crowd of three and one alone.
            var close = world.SpawnEnemy(slime, new Vec2(22.5f, 20.5f));
            for (int y = 15; y < 26; y++) world.Map[26, y] = TileType.Wall;
            var crowd = new[] { new Vec2(29.5f, 20.5f), new Vec2(30.5f, 20.5f), new Vec2(29.5f, 21.5f) }.Select(at => world.SpawnEnemy(slime, at)).ToList();
            var alone = world.SpawnEnemy(slime, new Vec2(20.5f, 29.5f));
            foreach (var monster in crowd.Append(close).Append(alone))
            {
                monster.MaxHealth = monster.Health = 10000;
                monster.SpeedScale = 0;
            }
            player.Inventory.AddMaterial(ShellItem, 2);
            Assert.AreEqual(2, world.LoadMachine(player.Id, ShellItem, 2));
            world.TakeEvents();
            var shots = new List<SimEvent>();
            for (int i = 0; i < World.TicksPerSecond * 4 && shots.Count == 0; i++)
            {
                world.Step();
                shots.AddRange(world.TakeEvents().Where(e => e.Type == SimEventType.TurretShot));
            }
            Assert.AreEqual(1, shots.Count);
            Assert.AreEqual(4, shots[0].Amount / World.TurretShotKind, "a shell");
            Assert.IsTrue(crowd.All(m => m.Health < m.MaxHealth), "the blast takes the crowd, over the wall");
            Assert.AreEqual(close.MaxHealth, close.Health, "too near to shoot");
            Assert.AreEqual(alone.MaxHealth, alone.Health, "the crowd first");
        }

        [Test]
        public void ARepairPillarMendsOnPowerWhatIsPlacedAndTheTower()
        {
            var world = Portal(out var player);
            var run = Opened(world, player, 10);
            var tower = run.Dungeon.Layout.RiftTower.Value;
            // A pillar and a wall beside the tower's keep, a generator a little off.
            int px = tower.X + World.RiftTowerKeep + 2, py = tower.Y;
            player.Position = TileMap.Center(px, py - 1);
            player.Facing = new Vec2(0, 1);
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("repair_pillar"));
            Assert.IsTrue(world.PlaceTile(player.Id, Gear.Data.FindMaterial("repair_pillar")));
            var wall = (X: px + 1, Y: py + 1);
            player.Position = TileMap.Center(wall.X, wall.Y - 1);
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("stone"));
            Assert.IsTrue(world.PlaceTile(player.Id, Gear.Data.FindMaterial("stone")));
            Assert.AreEqual(TileType.Wall, world.Map[wall.X, wall.Y]);
            world.Wound(wall.X, wall.Y, 2);
            run.TowerHealth = run.TowerMax / 2;
            Run(world, 3);
            Assert.AreEqual(2, world.DamageOn(wall.X, wall.Y), 0.001f, "no power, no mending");
            Assert.AreEqual(run.TowerMax / 2, run.TowerHealth, 0.01f);

            var gel = Gear.Data.FindMaterial("slime_gel");
            player.Position = TileMap.Center(px + 2, py - 2);
            player.Facing = new Vec2(0, 1);
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("generator"));
            Assert.IsTrue(world.PlaceTile(player.Id, Gear.Data.FindMaterial("generator")));
            player.Inventory.AddMaterial(gel, 5);
            Assert.IsTrue(world.Refuel(player.Id, gel));
            Run(world, 3.2f);
            Assert.Less(world.DamageOn(wall.X, wall.Y), 2, "mended");
            Assert.Greater(run.TowerHealth, run.TowerMax / 2, "the tower too");
        }

        [Test]
        public void EveryShapeHasItsMouthsAndAWayFromEachToTheTower()
        {
            for (int s = 0; s < 4; s++)
            {
                var shape = (RiftShape)s;
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    var map = new TileMap(320, 40, TileType.Floor);
                    map.AddPocket(DungeonPocket.Rows);
                    var layout = RiftDefenseGenerator.Lay(map, 0, seed, 30, shape);
                    Assert.AreEqual(shape, layout.RiftShape);
                    Assert.AreEqual(shape == RiftShape.Islands ? 3 : 4, layout.RiftMouths.Count, $"{shape} {seed}");
                    var tower = layout.RiftTower.Value;
                    Assert.AreEqual(TileType.RiftAltar, map[tower.X, tower.Y]);
                    // Walk from beside the tower over what monsters walk on.
                    var start = (tower.X - 1, tower.Y);
                    var seen = new HashSet<(int, int)> { start };
                    var queue = new Queue<(int X, int Y)>(new[] { start });
                    while (queue.Count > 0)
                    {
                        var (x, y) = queue.Dequeue();
                        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            var next = (x + dx, y + dy);
                            if (map.InBounds(next.Item1, next.Item2) && !map.BlocksMonsters(next.Item1, next.Item2) && seen.Add(next)) queue.Enqueue(next);
                        }
                    }
                    foreach (var mouth in layout.RiftMouths)
                    {
                        Assert.IsTrue(seen.Contains(mouth), $"{shape} {seed}: mouth {mouth} reaches the tower");
                        float far = Vec2.Distance(TileMap.Center(mouth.X, mouth.Y), layout.RiftTowerCenter);
                        Assert.That(far, Is.InRange(35f, 60f), $"{shape} {seed}");
                    }
                    Assert.IsTrue(seen.Contains(layout.Exits[0]), "the door out");
                    if (shape == RiftShape.Islands) Assert.IsTrue(Enumerable.Range(0, map.Width).Any(x => map[x, tower.Y] == TileType.Water));
                    if (shape == RiftShape.Ring) Assert.AreEqual(TileType.CastleWall, map[tower.X, tower.Y + 1 + RiftDefenseGenerator.PlazaHalf + 6]);
                }
            }
        }

        [Test]
        public void TheSeedPicksTheShapeAndTheLevelTheLook()
        {
            var shapes = Enumerable.Range(1, 200).Select(i => RiftDefenseGenerator.ShapeFor((ulong)i)).Distinct().ToList();
            Assert.AreEqual(4, shapes.Count, "all four come up");
            Assert.AreEqual(Biome.Cave, RiftDefenseGenerator.BiomeFor(10));
            Assert.AreEqual(Biome.Ice, RiftDefenseGenerator.BiomeFor(35));
            Assert.AreEqual(Biome.Lava, RiftDefenseGenerator.BiomeFor(40));
            Assert.AreEqual(Biome.Abyss, RiftDefenseGenerator.BiomeFor(45));
            Assert.AreEqual(Biome.Crystal, RiftDefenseGenerator.BiomeFor(55));

            var world = Portal(out var player);
            var run = Opened(world, player, 35);
            Assert.AreEqual(Biome.Ice, run.Dungeon.Layout.Biome);
        }
    }
}

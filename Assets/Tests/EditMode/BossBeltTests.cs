using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The clock's moving floor and its hall (N8, Docs/EndgameBosses.md 4절, World.BossBelt.cs), and a boss's gate in a
    // place of the story (place gate:<id>): the ring carries whoever stands on it round the middle while its boss is
    // awake, slower than a walk and harming no one; it is turned over and stopped; the gate stands inside the city.
    public class BossBeltTests
    {
        static BossData Sheet(string place)
        {
            var data = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",place\n" + $"dummy,허수아비,100000,50,0,2,1,66|33,1,3,100,{place}\n",
                Bosses.AttacksHeader + "dummy,idle,idle,,circle,nearest,9,1,0.5,,,,1,,,9,1,\n");
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            var arenas = ArenaSheet.Parse("boss,arena,appear,entrance,seconds,again,title,shape,wake,lair\ndummy,Clock,Wait,Awaken,1,1,,Dial,Threshold,yes\n", data);
            Assert.IsEmpty(arenas.Errors);
            return data;
        }

        static (World World, Boss Boss, Player Player, ArenaShape Shape) Hall()
        {
            var map = new TileMap(640, 32, TileType.Floor);
            map.AddPocket(DungeonPocket.Rows);
            var (_, shape) = LairGenerator.Lay(map, 1, 1, Sheet("").Find("dummy"));
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(Sheet("").Find("dummy"), shape);
            return (world, boss, world.AddPlayer("a", null), shape);
        }

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        static void Wake(World world, Boss boss, Player player)
        {
            player.Position = boss.Home + new Vec2(0, -4);
            for (int i = 0; i < World.Ticks(8) && (boss.State == BossState.Dormant || boss.State == BossState.Enter); i++) world.Step();
            Assert.That(boss.State, Is.Not.EqualTo(BossState.Dormant).And.Not.EqualTo(BossState.Enter));
            world.Step();
            world.Step();
        }

        static float Turned(Vec2 middle, Vec2 from, Vec2 to) =>
            MathF.IEEERemainder((to - middle).Angle - (from - middle).Angle, 2 * MathF.PI) * (from - middle).Length;

        [Test]
        public void TheRingStandsWhileItsBossSleepsAndCarriesWhoeverIsOnItOnceAwake()
        {
            var (world, boss, player, shape) = Hall();
            var on = shape.Middle + new Vec2(0, -12);
            player.Position = on;
            Run(world, 0.5f);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(on, player.Position);

            Wake(world, boss, player);
            player.Position = on;
            float health = player.Health;
            Run(world, 0.5f);
            Assert.AreEqual(World.BeltSpeed * 0.5f, Turned(shape.Middle, on, player.Position), 0.2f, "carried round");
            Assert.AreEqual(12, (player.Position - shape.Middle).Length, 0.15f, "never out or in");
            Assert.AreEqual(health, player.Health);
            Assert.Less(World.BeltSpeed, player.Stats.MoveSpeed * 0.6f, "walked against");
            Assert.IsTrue(world.Hazards.Where(h => h.Shape == HazardShape.Belt).All(h => h.Damage == 0 && h.Cause == World.BeltCause));

            // The face within it does not move.
            var still = shape.Middle + new Vec2(0, -9);
            player.Position = still;
            Run(world, 0.5f);
            Assert.AreEqual(still, player.Position);
        }

        [Test]
        public void ItIsTurnedOverAfterStandingAMomentAndStopped()
        {
            var (world, boss, player, shape) = Hall();
            Wake(world, boss, player);
            var on = shape.Middle + new Vec2(0, -12);
            world.TurnBelt(boss, 0.8f);
            player.Position = on;
            Run(world, 0.7f);
            Assert.AreEqual(on, player.Position, "it stands first");
            Run(world, 0.6f);
            Assert.Less(Turned(shape.Middle, on, player.Position), -0.5f, "then the other way");
            world.StopBelt(boss, 2);
            on = player.Position;
            Run(world, 1.9f);
            Assert.AreEqual(on, player.Position);
            Run(world, 0.6f);
            Assert.Less(Turned(shape.Middle, on, player.Position), -0.3f, "and runs on as it did");
        }

        [Test]
        public void ItsHallIsAClocksFaceWithTwelvePlatesReachedFromTheDoor()
        {
            var map = new TileMap(640, 32, TileType.Floor);
            map.AddPocket(DungeonPocket.Rows);
            var (layout, shape) = LairGenerator.Lay(map, 1, 3, Sheet("").Find("dummy"));
            Assert.AreEqual(ArenaForm.Dial, shape.Form);
            var flow = new FlowField(map);
            flow.Build(new[] { layout.Entrance }, int.MaxValue - 1);
            for (int hour = 0; hour < World.DialPlates; hour++)
            {
                var at = World.DialSpot(shape.Middle, hour);
                int x = TileMap.Cell(at.X), y = TileMap.Cell(at.Y);
                Assert.AreEqual(TileType.ArenaInlay, map[x, y], $"{hour}");
                Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(x, y), $"{hour}");
            }
            Assert.AreEqual(shape.Middle.Y + World.DialPlateReach, World.DialSpot(shape.Middle, 0).Y, 0.001f, "twelve o'clock is north");
            Assert.AreEqual(shape.Middle.X + World.DialPlateReach, World.DialSpot(shape.Middle, 3).X, 0.001f, "three is east");
            // The ring is whole: walked all the way round.
            for (int degrees = 0; degrees < 360; degrees += 5)
            {
                var at = shape.Middle + Vec2.FromAngle(degrees * MathF.PI / 180) * 12;
                Assert.IsFalse(map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y)), $"{degrees}");
            }
        }

        [Test]
        public void AGateInAPlaceStandsInsideItAndIsWalkedTo([Values(1ul, 2ul, 5ul)] ulong seed)
        {
            var bosses = Sheet("gate:royal_city");
            Assert.AreEqual("royal_city", bosses.Find("dummy").GatePlace);
            Assert.IsNull(bosses.Find("dummy").GateBiome);
            Assert.IsTrue(bosses.Find("dummy").HasGate);
            var world = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Shipped.Arenas, WorldGenerator.LandmarkVersion, Tiles.Shipped.Terrain);
            var gate = DungeonPocket.LairGates(world, bosses, 0).Single(g => g.Lair.Id == "dummy");
            var city = world.Places.Single(p => p.Definition.Id == "royal_city");
            Assert.Less(Math.Max(Math.Abs(gate.X - city.Court.X), Math.Abs(gate.Y - city.Court.Y)), 15, "by the court");
            var flow = new FlowField(world.Map);
            flow.Build(new[] { TileMap.Center(city.X, city.Y - 1) }, int.MaxValue - 1);
            Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(gate.X, gate.Y));
            var again = DungeonPocket.LairGates(world, bosses, 0).Single(g => g.Lair.Id == "dummy");
            Assert.AreEqual((gate.X, gate.Y), (again.X, again.Y), "a client finds the same");
        }
    }
}

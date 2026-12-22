using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The arenas' forms in the field (A2, Docs/BossArenas.md 4절·6절): from WorldGenerator.ArenaShapeVersion the six
    // field bosses' round rooms are carved into their forms, the ways in carried on, nothing else cut off; the worlds
    // made before keep their round rooms; the funnel drags.
    public class ArenaFormTests
    {
        const int Version = WorldGenerator.ArenaShapeVersion;

        static readonly Dictionary<string, ArenaForm> Field = new Dictionary<string, ArenaForm>
        {
            ["cave_warden"] = ArenaForm.Pillars,
            ["crystal_queen"] = ArenaForm.Pillars,
            ["mad_general"] = ArenaForm.Gorge,
            ["tide_serpent"] = ArenaForm.Islands,
            ["shrine_samurai"] = ArenaForm.Gorge,
            ["antlion"] = ArenaForm.Funnel,
        };

        static ArenaShape ShapeOfBoss(GeneratedWorld world, BossDefinition boss)
        {
            if (boss.Place != null) return world.ShapeOf(world.PlaceArenas[boss.Place]);
            int cave = Bosses.Staged.Fights.Where(b => b.Place == null).ToList().IndexOf(boss);
            return world.ArenaShapes[cave];
        }

        [Test]
        public void TheSheetGivesTheSixFieldBossesTheirForms()
        {
            foreach (var boss in Bosses.Staged.Fights)
            {
                // The others have their lairs' forms (A4), never carved in the field.
                if (boss.Arena.Lair) Assert.IsFalse(Field.ContainsKey(boss.Id), boss.Id);
                else Assert.AreEqual(Field[boss.Id], boss.Arena.Shape, boss.Id);
            }
        }

        [Test]
        public void TheSameSeedCarvesTheSameForms()
        {
            var world = WorldGenerator.Generate(9, story: Tales.Shipped, arenas: Bosses.Staged.Arenas, version: Version);
            var again = WorldGenerator.Generate(9, story: Tales.Shipped, arenas: Bosses.Staged.Arenas, version: Version);
            for (int y = 0; y < world.Map.Height; y++)
                for (int x = 0; x < world.Map.Width; x++)
                    Assert.AreEqual(world.Map[x, y], again.Map[x, y], $"{x},{y}");
            Assert.IsTrue(world.ArenaShapes.Any(s => s.Form != ArenaForm.Round));
        }

        [Test]
        public void AWorldMadeBeforeKeepsItsRoundRooms()
        {
            var world = WorldGenerator.Generate(5, story: Tales.Shipped, arenas: Bosses.Staged.Arenas, version: WorldGenerator.TownVersion);
            Assert.IsTrue(world.ArenaShapes.All(s => s.Form == ArenaForm.Round));
            Assert.IsTrue(world.ArenaShapes.All(s => s.Span == WorldGenerator.ArenaRadius));
        }

        [Test]
        public void EachFieldBossHasItsFormAndTheWaysStayOpen([Range(1, 3)] int seed)
        {
            // The game's size: the story's places and the arenas beside them are all there.
            int size = WorldGenerator.GameSize;
            var plain = WorldGenerator.Generate((ulong)seed, size, size, Tales.Shipped, version: Version);
            var world = WorldGenerator.Generate((ulong)seed, size, size, Tales.Shipped, Bosses.Staged.Arenas, Version);
            var map = world.Map;

            var reach = new FlowField(map);
            reach.Build(new[] { world.Spawn }, int.MaxValue - 1);
            foreach (var boss in Bosses.Staged.Fights.Where(b => b.GateBiome == null)) // its lair alone, behind its own gate
            {
                var shape = ShapeOfBoss(world, boss);
                var form = Field.TryGetValue(boss.Id, out var f) ? f : ArenaForm.Round;
                Assert.AreEqual(form, shape.Form, $"seed {seed}: {boss.Id}");
                if (form == ArenaForm.Round) continue;
                // Within the box a field arena may take, round the arena's own middle.
                var at = boss.Place != null ? world.PlaceArenas[boss.Place] : world.Arenas[Bosses.Staged.Fights.Where(b => b.Place == null).ToList().IndexOf(boss)];
                int cx = TileMap.Cell(at.X), cy = TileMap.Cell(at.Y);
                var box = shape.Box;
                Assert.GreaterOrEqual(box.X0, cx - WorldGenerator.FormReach, $"seed {seed}: {boss.Id}");
                Assert.LessOrEqual(box.X1, cx + WorldGenerator.FormReach, $"seed {seed}: {boss.Id}");
                Assert.GreaterOrEqual(box.Y0, cy - WorldGenerator.FormReach, $"seed {seed}: {boss.Id}");
                Assert.LessOrEqual(box.Y1, cy + WorldGenerator.FormReach, $"seed {seed}: {boss.Id}");
                // Where the boss sleeps is open, and the arena is walked to from the spawn.
                int mx = TileMap.Cell(shape.Middle.X), my = TileMap.Cell(shape.Middle.Y);
                Assert.IsFalse(map.IsSolid(mx, my), $"seed {seed}: {boss.Id} sleeps in {map[mx, my]}");
                Assert.IsTrue(shape.Holds(shape.Middle, -1), $"seed {seed}: {boss.Id}");
                int open = 0, reached = 0;
                for (int y = box.Y0; y <= box.Y1; y++)
                    for (int x = box.X0; x <= box.X1; x++)
                    {
                        if (!shape.Holds(TileMap.Center(x, y), 0) || map.IsSolid(x, y)) continue;
                        open++;
                        if (reach.DistanceAt(x, y) != FlowField.Unreached) reached++;
                    }
                Assert.Greater(open, 150, $"seed {seed}: {boss.Id} has room to fight");
                Assert.Greater(reached, open * 9 / 10, $"seed {seed}: {boss.Id}'s ground is walked to ({reached} of {open})");
            }

            // Nothing outside the arenas that was walked to is cut off by the forms' walls.
            var before = new FlowField(plain.Map);
            before.Build(new[] { plain.Spawn }, int.MaxValue - 1);
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                    if (!map.IsSolid(x, y) && before.DistanceAt(x, y) != FlowField.Unreached)
                        Assert.AreNotEqual(FlowField.Unreached, reach.DistanceAt(x, y), $"seed {seed}: {x},{y} ({map[x, y]}) was cut off");
        }

        [Test]
        public void EveryFormCarvesASampleWithItsWayIn([Values(ArenaForm.Pillars, ArenaForm.Gorge, ArenaForm.Islands, ArenaForm.Funnel, ArenaForm.Warren)] ArenaForm form)
        {
            foreach (var kind in new[] { ArenaKind.Ruin, ArenaKind.Dojo, ArenaKind.Warcamp })
            {
                var map = WorldGenerator.ArenaSample(kind, form, 3, out var shape);
                Assert.AreEqual(form, shape.Form);
                int mx = TileMap.Cell(shape.Middle.X), my = TileMap.Cell(shape.Middle.Y);
                var flow = new FlowField(map);
                // The way in comes from below the sample.
                flow.Build(new[] { TileMap.Center(map.Width / 2, 1) }, int.MaxValue - 1);
                Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(mx, my), $"{form} {kind}: the middle is walked to");
            }
        }

        [Test]
        public void TheFunnelDragsTowardItsMiddleWhileItsBossIsAwake()
        {
            var map = WorldGenerator.ArenaSample(ArenaKind.Pit, ArenaForm.Funnel, 1, out var shape);
            var world = new World(map, TileMap.Center(map.Width / 2, 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }) { BossesHold = true };
            var boss = world.PlaceBoss(Bosses.Shipped.Find("antlion"), shape);
            var player = world.AddPlayer("a", null);
            var spot = shape.Middle + new Vec2(8, 0);
            player.Position = spot;
            for (int i = 0; i < World.Ticks(1); i++) world.Step();
            Assert.AreEqual(spot, player.Position, "asleep, the sand is still");
            Assert.IsTrue(world.Hazards.All(h => h.Cause != World.FunnelCause));
        }

        [Test]
        public void AwakeTheFunnelPullsAStillPlayerIn()
        {
            var map = WorldGenerator.ArenaSample(ArenaKind.Pit, ArenaForm.Funnel, 1, out var shape);
            var world = new World(map, TileMap.Center(map.Width / 2, 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(Bosses.Shipped.Find("antlion"), shape);
            var player = world.AddPlayer("a", null);
            player.Position = shape.Middle + new Vec2(0, 3);
            world.Step();
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            var spot = shape.Middle + new Vec2(8, 0);
            player.Position = spot;
            world.Step();
            world.Step();
            float before = Vec2.Distance(player.Position, shape.Middle);
            for (int i = 0; i < World.Ticks(0.5f); i++) world.Step();
            Assert.Less(Vec2.Distance(player.Position, shape.Middle), before - 0.3f, "dragged in");
            Assert.IsTrue(world.Hazards.Any(h => h.Cause == World.FunnelCause && h.Damage == 0));
        }
    }
}

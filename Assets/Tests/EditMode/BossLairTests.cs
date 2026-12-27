using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The bosses' lairs (A4, Docs/BossArenas.md, LairGenerator, World.BossLair): from WorldGenerator.LairVersion six
    // bosses are met through a door in their field arena, in a lair of their own form laid in the pocket.
    public class BossLairTests
    {
        static readonly string[] Lairs = { "lava_titan", "void_lord", "crown_wraith", "vein_eater", "black_knight", "silk_mother", "gate_twins", "void_devourer", "royal_colossus", "hero_kyle", "plague_marshal", "fallen_apostle", "old_demon_king", "red_dragon", "black_hydra" };

        static World Pocketed(out TileMap map)
        {
            map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            return new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
        }

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        [Test]
        public void TheSheetSendsEightBossesToTheirLairs()
        {
            CollectionAssert.AreEquivalent(Lairs, Bosses.Staged.Fights.Where(b => b.Arena.Lair).Select(b => b.Id));
            Assert.AreEqual(ArenaForm.Moat, Bosses.Staged.Find("lava_titan").Arena.Shape);
            Assert.AreEqual(ArenaForm.Ring, Bosses.Staged.Find("void_lord").Arena.Shape);
            Assert.AreEqual(ArenaForm.Tiers, Bosses.Staged.Find("silk_mother").Arena.Shape);
        }

        [Test]
        public void EachLairIsLaidInItsFormAndWalkedThroughFromItsDoor([ValueSource(nameof(Lairs))] string id)
        {
            var map = new TileMap(640, 32, TileType.Floor);
            map.AddPocket(DungeonPocket.Rows);
            var boss = Bosses.Staged.Find(id);
            for (ulong seed = 1; seed <= 3; seed++)
            {
                var (layout, shape) = LairGenerator.Lay(map, 1, seed, boss);
                Assert.AreEqual(boss.Arena.Shape, shape.Form, id);
                var flow = new FlowField(map);
                flow.Build(new[] { layout.Entrance }, int.MaxValue - 1);
                // A pair sleeps to either side of the ice wall that runs down the middle.
                var bed = shape.Middle + (boss.Twin != null ? new Vec2(-World.GateStand, shape.Reach(new Vec2(0, 1)) * World.GateDepth) : Vec2.Zero);
                int mx = TileMap.Cell(bed.X), my = TileMap.Cell(bed.Y);
                Assert.IsFalse(map.IsSolid(mx, my), $"{id} {seed}: it sleeps on {map[mx, my]}");
                Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(mx, my), $"{id} {seed}: the middle is walked to from the way in");
                var (ex, ey) = layout.Exits[0];
                Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(ex, ey), $"{id} {seed}: the door out");
                var box = shape.Box;
                int open = 0, reached = 0;
                for (int y = box.Y0; y <= box.Y1; y++)
                    for (int x = box.X0; x <= box.X1; x++)
                        if (shape.Holds(TileMap.Center(x, y), 0) && !map.IsSolid(x, y))
                        {
                            open++;
                            if (flow.DistanceAt(x, y) != FlowField.Unreached) reached++;
                            Assert.AreEqual(1, DungeonPocket.SlotAt(map, x, y), $"{id}: in its slot");
                        }
                Assert.Greater(open, 250, $"{id}: room to fight");
                if (boss.Arena.Shape == ArenaForm.Pillars || boss.Arena.Shape == ArenaForm.Gorge)
                {
                    int pillars = 0;
                    for (int y = box.Y0 - 1; y <= box.Y1 + 1; y++)
                        for (int x = box.X0 - 1; x <= box.X1 + 1; x++)
                            if (map[x, y] == TileType.Pillar) pillars++;
                    Assert.GreaterOrEqual(pillars, 8, $"{id}: its pillars stand");
                }
                Assert.Greater(reached, open * 9 / 10, $"{id} {seed}: its ground is walked ({reached} of {open})");
            }
        }

        // One who has heard every lair's story (BE4: a lair door opens only for one who knows its clue).
        // The fog of a fight (WorldView.FogWall) stands on the open tiles touching a lair's ground, less those of its inner
        // walls that break: that has to be the way in and nothing in the middle, in every phase.
        [Test]
        public void TheOnlyOpenTilesRoundALairsGroundAreItsWayIn([ValueSource(nameof(Lairs))] string id)
        {
            var map = new TileMap(640, 32, TileType.Floor);
            map.AddPocket(DungeonPocket.Rows);
            for (ulong seed = 1; seed <= 3; seed++)
            {
                var (layout, shape) = LairGenerator.Lay(map, 1, seed, Bosses.Staged.Find(id));
                bool In(int x, int y) => shape.Holds(new Vec2(x + 0.5f, y + 0.5f), 0);
                foreach (var shift in layout.Shifts) map[shift.X, shift.Y] = shift.Type;
                var broken = new HashSet<(int, int)>(layout.Shifts.Select(t => (t.X, t.Y)));
                var rim = new List<(int X, int Y)>();
                var box = shape.Box;
                for (int y = box.Y0 - 1; y <= box.Y1 + 1; y++)
                    for (int x = box.X0 - 1; x <= box.X1 + 1; x++)
                        if (!map.IsSolid(x, y) && !In(x, y) && !broken.Contains((x, y)) && (In(x - 1, y) || In(x + 1, y) || In(x, y - 1) || In(x, y + 1)))
                            rim.Add((x, y));
                string where = $"{id} {seed}: {string.Join(" ", rim.Select(t => $"({t.X - shape.Middle.X:0},{t.Y - shape.Middle.Y:0})"))}";
                Assert.That(rim.Count, Is.InRange(1, 14), where);
                Assert.IsTrue(rim.All(t => t.Y < shape.Middle.Y && System.Math.Abs(t.X + 0.5f - shape.Middle.X) < 3), where);
            }
        }

        static Player Heard(Player player)
        {
            player.JourneyStep = 1000;
            return player;
        }

        [Test]
        public void ALairDoorStaysShutToOneWhoHasNotHeardItsStory()
        {
            var world = Pocketed(out _);
            var titan = Bosses.Staged.Find("lava_titan");
            Assert.Greater(titan.Arena.Clue, 0);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Lava, lair: titan) });
            var gate = world.Gates.Last();
            var player = world.AddPlayer("a", null);
            player.Position = gate.Center;
            Assert.IsTrue(world.LairUnheard(player, gate));
            world.TakeEvents();
            Assert.IsFalse(world.EnterDungeon(player.Id, gate.Index));
            Assert.IsNull(world.DungeonOf(gate));
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Dungeon && e.Amount == World.DungeonUnheard));
            // Told its story (the step taken), it opens.
            player.JourneyStep = titan.Arena.Clue - 1; // the sheet's step number counts from 1
            player.JourneyTaken = true;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
        }

        [Test]
        public void GoingInLaysTheLairWithItsBossAsleepAndLeavingItEmptyTakesBothAway()
        {
            var world = Pocketed(out var map);
            var titan = Bosses.Staged.Find("lava_titan");
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Lava, lair: titan) });
            var gate = world.Gates.Last();
            var player = Heard(world.AddPlayer("a", null));
            player.Position = gate.Center;
            Assert.IsEmpty(world.Bosses);
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            var lair = world.DungeonOf(gate);
            Assert.IsNotNull(lair);
            Assert.AreEqual("용암 거인의 던전", lair.Name);
            var boss = world.Bosses.Single();
            Assert.AreSame(titan, boss.Definition);
            Assert.AreEqual(ArenaForm.Moat, boss.Arena.Form);
            Assert.IsTrue(map.InPocket(boss.Home));
            Assert.AreSame(lair, world.LairOf(boss));
            Run(world, World.EnterSeconds + 0.2f);
            Assert.AreSame(lair, world.DungeonAt(player.Position), "in at its way in");
            Assert.AreEqual(BossState.Dormant, boss.State, "at the way in it still lies in its lava");

            // Out by the door, and the lair empties: it goes back to rock with its boss.
            player.Position = gate.Center;
            Run(world, World.EmptySeconds + 1);
            world.CloseEmptyDungeons();
            Assert.IsNull(world.DungeonOf(gate));
            Assert.IsEmpty(world.Bosses, "gone with its lair");
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            Assert.AreEqual(1, world.Bosses.Count, "the next one in finds it again");
        }

        [Test]
        public void OneFelledInItsLairDoesNotComeBackToTheField()
        {
            var world = Pocketed(out _);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Lava, lair: Bosses.Staged.Find("silk_mother")) });
            var gate = world.Gates.Last();
            var player = Heard(world.AddPlayer("a", null));
            player.Position = gate.Center;
            world.EnterDungeon(player.Id, gate.Index);
            var boss = world.Bosses.Single();
            boss.Health = 0;
            Run(world, 1);
            Assert.IsEmpty(world.Bosses);
            Run(world, 400);
            Assert.IsEmpty(world.Bosses, "no respawn in the pocket's rock");
        }

        [Test]
        public void ANewWorldHasTheDoorsAndTheHostAndClientListThemAlike()
        {
            var host = new WorldHost(4, Monsters.Shipped, Gear.Data, new HostConfig { MapVersion = WorldGenerator.LairVersion, MapSize = WorldGenerator.GameSize },
                new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped);
            var generated = host.Generated;
            Assert.GreaterOrEqual(generated.LairDoors.Count, 4, "the lairs whose arenas the world has");
            foreach (var (bossId, x, y) in generated.LairDoors)
            {
                Assert.IsTrue(Lairs.Contains(bossId));
                Assert.IsFalse(host.World.Bosses.Any(b => b.Definition.Id == bossId), $"{bossId} is not in the field");
                Assert.AreEqual(TileType.RuneFloor, generated.Map[x, y]);
                Assert.IsTrue(host.World.Gates.Any(g => g.Lair?.Id == bossId && g.X == x && g.Y == y));
            }
            Assert.IsTrue(host.World.Bosses.Any(b => b.Definition.Id == "cave_warden"), "the field's bosses stay");

            var client = new WorldClient("key", "앨리스", Monsters.Shipped, Bosses.Staged, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = Tales.Shipped };
            host.Receive(1, client.JoinMessage());
            for (int i = 0; i < 6; i++)
            {
                host.Tick();
                foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
            }
            Assert.AreEqual(host.World.Gates.Count, client.Gates.Count);
            for (int i = 0; i < client.Gates.Count; i++) Assert.AreEqual(host.World.Gates[i].Lair?.Id, client.Gates[i].Lair?.Id);

            // A lair laid: its ground is not among the world's arenas, so the client keeps the shape with it, as the
            // clock's hall and the like are drawn by (EB3).
            var boss = host.World.OpenLairOf("royal_colossus");
            Assert.IsNotNull(boss);
            host.World.FindPlayer(client.PlayerId).Position = boss.Home + new Vec2(0, -5);
            for (int i = 0; i < 30; i++)
            {
                host.Tick();
                foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
            }
            var arena = client.Dungeons.Single(d => d?.Gate.Lair?.Id == "royal_colossus").Arena;
            Assert.AreEqual(ArenaForm.Dial, arena.Form);
            Assert.AreEqual(boss.Home, arena.Middle);
            Assert.IsFalse(client.ArenaShapes.Any(a => a.Form == ArenaForm.Dial));
            Assert.AreSame(arena, client.GroundAt(boss.Position), "what the screen cuts a wall and centers a finisher by");

            // The edge that closes in, in a lair: on the screen where the host bites.
            foreach (string id in new[] { "lava_titan", "silk_mother" })
            {
                boss = host.World.OpenLairOf(id);
                Assert.IsNotNull(boss, id);
                host.World.FindPlayer(client.PlayerId).Position = boss.Home + new Vec2(0, -5);
                host.World.WakeNow(boss);
                host.World.JoinFight(boss, host.World.FindPlayer(client.PlayerId));
                boss.Phase = boss.Definition.Edge.Phase;
                for (int i = 0; i < 30; i++)
                {
                    host.Tick();
                    foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
                }
                client.AdvanceRenderClock(1);
                var edge = client.EdgeOf(client.Others().Single(e => e.Boss?.Id == id));
                Assert.IsNotNull(edge, id);
                Assert.AreEqual(boss.Home, edge.Value.Home, id);
                Assert.AreEqual(boss.ArenaRadius, edge.Value.Arena, 1e-4f, id);
            }
        }

        [Test]
        public void AWorldOfTheVersionBeforeKeepsThemInTheField()
        {
            var world = WorldGenerator.Generate(4, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Staged.Arenas, WorldGenerator.ArenaShapeVersion);
            Assert.IsEmpty(world.LairDoors);
            foreach (string id in Lairs)
            {
                var boss = Bosses.Staged.Find(id);
                var at = boss.Place != null ? world.PlaceArenas.TryGetValue(boss.Place, out var p) ? p : (Vec2?)null : null;
                if (at == null) continue;
                Assert.AreEqual(ArenaForm.Round, world.ShapeOf(at.Value).Form, $"{id}: its round room, as version 12 made it");
            }
        }

        // A5: the lair's ground changes with its boss's phase, and the change is laid from the run's flags alone (as a
        // client lays it).
        [Test]
        public void TheTitansFloorGoesUnderTheLavaPhaseByPhase()
        {
            var world = Pocketed(out var map);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Lava, lair: Bosses.Staged.Find("lava_titan")) });
            var gate = world.Gates.Last();
            var player = Heard(world.AddPlayer("a", null));
            player.Position = gate.Center;
            world.EnterDungeon(player.Id, gate.Index);
            var lair = world.DungeonOf(gate);
            var boss = world.Bosses.Single();
            var shifts = lair.Layout.Shifts;
            Assert.Greater(shifts.Count(s => s.Phase == 2), 40);
            Assert.Greater(shifts.Count(s => s.Phase == 3), 40);
            int Lava(int phase) => shifts.Count(s => s.Phase == phase && map[s.X, s.Y] == TileType.Lava);
            Assert.AreEqual(0, Lava(2));
            Run(world, World.EnterSeconds + 0.2f);
            player.Position = boss.Home + new Vec2(0, -3);
            // Its wedges (BE4) are another test's: woken as if they were struck.
            world.WakeNow(boss);
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            boss.Phase = 2;
            Run(world, 0.1f);
            Assert.AreEqual(shifts.Count(s => s.Phase == 2), Lava(2), "the outer ring under the lava");
            Assert.AreEqual(0, Lava(3), "the island whole yet");
            Assert.IsTrue(lair.Has(DungeonFlags.LairPhase2));
            boss.Phase = 3;
            Run(world, 0.1f);
            Assert.AreEqual(shifts.Count(s => s.Phase == 3), Lava(3), "its edge too");
            // Laid again from the seed and the flags, the same.
            var copy = new TileMap(320, 40, TileType.Floor);
            copy.AddPocket(DungeonPocket.Rows);
            var (again, _) = LairGenerator.Lay(copy, lair.Slot, lair.Seed, Bosses.Staged.Find("lava_titan"));
            var shadow = new DungeonInstance(lair.Slot, gate, lair.Serial, lair.Seed, lair.Level, again, lair.Key) { Flags = lair.Flags };
            shadow.ApplyTiles(copy);
            foreach (var (_, x, y, _, _) in shifts) Assert.AreEqual(map[x, y], copy[x, y]);

            // Its one fighter gone: the fight is set back at once and the ground laid as it was (Docs/BossEncounters.md 2절).
            player.Position = gate.Center;
            Run(world, 0.1f);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(0, Lava(2));
            Assert.AreEqual(0, Lava(3));
            Assert.IsFalse(lair.Has(DungeonFlags.LairPhase2));
        }

        [Test]
        public void TheVoidLordsRingOpensInItsThirdPhase()
        {
            var map = new TileMap(320, 40, TileType.Floor);
            map.AddPocket(DungeonPocket.Rows);
            var (layout, _) = LairGenerator.Lay(map, 0, 5, Bosses.Staged.Find("void_lord"));
            Assert.IsTrue(layout.Shifts.All(s => s.Phase == 3 && map[s.X, s.Y] == TileType.VoidWall));
            Assert.Greater(layout.Shifts.Count, 20);
        }
    }
}

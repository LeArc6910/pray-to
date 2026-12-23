using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The lava titan's stones (Docs/Bosses.md, World.LavaTitan.cs): what it throws stays standing, its heat burns all of
    // the hall but a strip behind each, the stones split and fly down that strip, and it bowls them too.
    public class LavaTitanTests
    {
        static World Hall(out Boss boss, out Player player)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("lava_titan")) });
            var gate = world.Gates.Last();
            player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            player.JourneyStep = 1000;
            player.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(player.Id, gate.Index));
            boss = world.Bosses.Single();
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 0.2f); i++) world.Step();
            player.Position = boss.Home + new Vec2(0, -4);
            world.WakeNow(boss);
            Run(world, 6);
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(4, 0);
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            // What it raised on waking has stood its time.
            Run(world, World.BoulderSeconds + 6);
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(4, 0);
            Run(world, 0.1f);
            return world;
        }

        // Unhurt; each: after every step.
        static void Run(World world, float seconds, Action each = null)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                world.Step();
                world.TakeEvents();
                each?.Invoke();
            }
        }

        static string IdOf(Boss boss, Hazard hazard) => boss.Attack?.BeatAt(hazard.Beat)?.Id;

        static World.TitanRocks Rocks(Boss boss) => (World.TitanRocks)boss.Device;

        // An attack as it is, and then nothing else of his for a good while.
        static void Strike(World world, Boss boss, string attack, float seconds, Action each = null)
        {
            Assert.IsTrue(world.ForceAttack(boss, attack));
            Run(world, seconds, () =>
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                each?.Invoke();
            });
        }

        static System.Collections.Generic.List<Hazard> Named(World world, Boss boss, string name) => world.Hazards.Where(h => IdOf(boss, h)?.StartsWith(name) == true).ToList();

        // Whether a heat now shown would burn who stands there.
        static bool Burns(World world, Boss boss, Hazard heat, Vec2 at) => heat.Contains(at, 0) && !world.TintSpares(heat, at);

        [Test]
        public void WhatItThrowsStaysStandingAndTheHeatBurnsAllButTheStripBehindEach()
        {
            var world = Hall(out var boss, out var player);
            Strike(world, boss, "slam", 1.2f);
            Assert.AreEqual(3, Rocks(boss).Stones.Count(), "three stones stand where the blow drove them up");
            var heat = Named(world, boss, "heat").Single();
            foreach (var stone in Rocks(boss).Stones)
            {
                var way = (stone.Position - heat.Position).Normalized;
                var side = new Vec2(-way.Y, way.X);
                Assert.IsFalse(Burns(world, boss, heat, stone.Position + way * 2), "behind it");
                Assert.IsFalse(Burns(world, boss, heat, stone.Position + way * (World.RockShade - 0.3f)), "far behind it too: a strip, not a ring round it");
                Assert.IsTrue(Burns(world, boss, heat, stone.Position + way * 2 + side * (World.BoulderWhole + 0.3f)), "beside the strip");
                Assert.IsTrue(Burns(world, boss, heat, stone.Position - way * 2), "before it");
            }
            Assert.AreEqual(3, world.Hazards.Count(h => h.Safe && h.ResolveTick == heat.ResolveTick), "each strip is shown");
        }

        [Test]
        public void AStoneHoldsOffTwoHeatsAndEachThrowsSplintersDownTheStripThatWasSafe()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 2;
            Strike(world, boss, "slam", 2.45f);
            Assert.AreEqual(3, Rocks(boss).Stones.Count(), "still there after one");
            Assert.IsTrue(Rocks(boss).Stones.All(s => s.Radius == World.BoulderSplit), "but split");
            var shards = Named(world, boss, "shard");
            Assert.AreEqual(3, shards.Count);
            foreach (var stone in Rocks(boss).Stones)
            {
                var way = (stone.Position - boss.Position).Normalized;
                Assert.IsTrue(shards.Any(s => s.Contains(stone.Position + way * 2, 0)), "whoever hid there has to be out again");
            }
            Run(world, 0.5f);
            var back = Named(world, boss, "heat_back").Single();
            Assert.Greater(Vec2.Distance(back.Position, boss.Position), 2, "the second breaks out elsewhere");
            foreach (var stone in Rocks(boss).Stones)
            {
                var way = (stone.Position - back.Position).Normalized;
                var side = new Vec2(-way.Y, way.X);
                Assert.IsFalse(Burns(world, boss, back, stone.Position + way * 2), "so another side of the same stone is safe");
                Assert.IsTrue(Burns(world, boss, back, stone.Position + way * 2 + side * (World.BoulderSplit + 0.3f)), "and less of it");
            }
            Run(world, 1.6f);
            Assert.IsEmpty(Rocks(boss).Stones, "the second takes it down");
        }

        [Test]
        public void ItBowlsItsStonesAtWhoeverItIsAfter()
        {
            var world = Hall(out var boss, out var player);
            Strike(world, boss, "charge", 3.05f);
            var before = Rocks(boss).Stones.ToDictionary(s => s.Id, s => s.Position);
            var rolls = Named(world, boss, "roll");
            Assert.IsNotEmpty(before);
            Assert.AreEqual(before.Count, rolls.Count, "every one that stands");
            foreach (var roll in rolls)
                Assert.IsTrue(roll.Contains(player.Position, 0), "at them");
            Run(world, 0.8f);
            Assert.IsTrue(Rocks(boss).Stones.All(s => before.TryGetValue(s.Id, out var at) && Vec2.Distance(at, s.Position) > 1), "and they stand where they came to rest");
            Assert.IsTrue(Rocks(boss).Stones.All(s => Vec2.Distance(s.Position, boss.Home) < boss.ArenaRadius), "inside the hall");
        }

        [Test]
        public void NoMoreMarksAreUpThanTheWireCarriesTheStripsAndSplintersCountedToo([Values("slam", "meteor", "fire_rain", "rift", "charge", "eruption")] string attack)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = attack == "charge" ? 2 : 3;
            int most = 0, stones = 0;
            Strike(world, boss, attack, 10, () =>
            {
                most = Math.Max(most, world.Hazards.Count);
                stones = Math.Max(stones, Rocks(boss).Stones.Count());
            });
            TestContext.Out.WriteLine($"{attack} {most} marks, {stones} stones");
            Assert.That(most, Is.LessThanOrEqualTo(new HostConfig().MaxHazardsPerSnapshot));
            Assert.That(stones, Is.LessThanOrEqualTo(World.MostBoulders));
        }

        [Test]
        public void TheHolesOfItsRingsFillWithFireRightAcross()
        {
            var world = Hall(out var boss, out var player);
            var hoops = new System.Collections.Generic.HashSet<Vec2>();
            var filled = new System.Collections.Generic.List<Hazard>();
            Strike(world, boss, "magma_ring", 5, () =>
            {
                foreach (var hoop in Named(world, boss, "hoop").Concat(Named(world, boss, "turned"))) hoops.Add(hoop.Position);
                filled.AddRange(Named(world, boss, "fill").Concat(Named(world, boss, "refill")));
            });
            Assert.AreEqual(8, hoops.Count, "four rings, and four more turned");
            foreach (var hole in hoops) Assert.IsTrue(filled.Any(h => h.Contains(hole, 0)), "nowhere to stand still in one");
        }

        [Test]
        public void TheRiftsStonesComeRightAfterTheLastOfItsCrosses([Values(2, 3)] int phase)
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = phase;
            var stones = new System.Collections.Generic.HashSet<int>();
            long last = 0, first = 0;
            Assert.IsTrue(world.ForceAttack(boss, "rift"));
            Run(world, 6, () =>
            {
                if (boss.Attack?.Id != "rift") return;
                foreach (var hazard in world.Hazards)
                    if (hazard.Beat == 0 && hazard.Shape == HazardShape.Ring) last = Math.Max(last, hazard.ResolveTick);
                foreach (var stone in Named(world, boss, "boulder"))
                    if (stones.Add(stone.Id) && first == 0) first = world.Tick;
            });
            Assert.AreEqual(3, stones.Count, "not three for every repeat");
            Assert.That((first - last) / (float)World.TicksPerSecond, Is.InRange(0f, 0.6f), "and no rest between");
        }

        [Test]
        public void AHeatOverAnAttackThatCracksTheGroundLeavesNoCrackOverTheWholeHall()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 2;
            float widest = 0;
            Strike(world, boss, "rift", 7, () => widest = Math.Max(widest, world.Hazards.Where(h => h.Shape == HazardShape.Crack && h.Width <= 0).Select(h => h.Size).DefaultIfEmpty(0).Max()));
            Assert.AreEqual(0, widest);
        }
    }
}

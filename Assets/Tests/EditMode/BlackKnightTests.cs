using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The black knight's broken floor (Docs/BossRemake.md 4.1, World.BlackKnight.cs): his hammer leaves the floor split,
    // a later beat tears every split still there open, and the flagstones between two splits of one blow drop by turns.
    public class BlackKnightTests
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
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("black_knight")) });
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
            // What he had begun on waking falls first, and the splits it left are not this test's.
            Run(world, 6);
            if (boss.Device != null) Floor(boss).Cracks.Clear();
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

        static World.KnightFloor Floor(Boss boss) => (World.KnightFloor)boss.Device;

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

        [Test]
        public void TheHammerLeavesTheFloorSplitAndTheNextBlowTearsEverySplitOpen()
        {
            var world = Hall(out var boss, out var player);
            int most = 0, torn = 0;
            Strike(world, boss, "quake", 2.95f);
            Assert.AreEqual(6, Floor(boss).Cracks.Count, "a star of six");
            Assert.AreEqual(BossFloor.Cracked, boss.Floor.At(boss.Position + Floor(boss).Cracks[0].Way * 3), "it shows on the floor");
            Assert.AreEqual(Math.Cos(Math.PI / 6), Floor(boss).Cracks.Max(c => Vec2.Dot(c.Way, (player.Position - boss.Position).Normalized)), 0.02, "turned so that who he is after stands midway between two");
            var ways = Floor(boss).Cracks.Select(c => c.Way).ToList();
            Run(world, 2.8f, () =>
            {
                var faults = world.Hazards.Where(h => IdOf(boss, h) == "fault").ToList();
                most = Math.Max(most, (int)faults.Count);
                torn = Math.Max(torn, faults.Count(h => ways.Any(w => Vec2.Dot(w, h.Direction) > 0.999f)));
            });
            Assert.AreEqual(6, most);
            Assert.AreEqual(6, torn, "each along its own split");
            Assert.IsEmpty(Floor(boss).Cracks, "and then it is gone");
            Assert.AreEqual(0, boss.Floor.Spoilt);
        }

        [Test]
        public void TheFlagstonesBetweenTwoSplitsDropByTurnsAndTogetherCoverTheRing()
        {
            var world = Hall(out var boss, out _);
            var seen = new System.Collections.Generic.Dictionary<int, (int Tick, float Way, float Wide)>();
            int tick = 0;
            Strike(world, boss, "quake", 5.6f, () =>
            {
                tick++;
                foreach (var hazard in world.Hazards)
                    if (IdOf(boss, hazard) == "slab" && !seen.ContainsKey(hazard.Id)) seen[hazard.Id] = (tick, hazard.Direction.Angle, hazard.Width);
            });
            var turns = seen.Values.GroupBy(s => s.Tick).OrderBy(g => g.Key).ToList();
            Assert.AreEqual(2, turns.Count);
            Assert.AreEqual(3, turns[0].Count());
            Assert.AreEqual(3, turns[1].Count());
            Assert.AreEqual(360, seen.Values.Sum(s => s.Wide), 1);
            foreach (var one in turns[0])
                foreach (var other in turns[1])
                    Assert.Greater(MathF.Abs(MathF.IEEERemainder(one.Way - other.Way, 2 * MathF.PI)), 0.9f, "never one that has dropped already");
        }

        [Test]
        public void ASplitLeftAloneClosesAndAFightThatEndsLeavesNone()
        {
            var world = Hall(out var boss, out _);
            Strike(world, boss, "smash", 1.7f);
            Assert.IsNotEmpty(Floor(boss).Cracks);
            Assert.IsNotEmpty(Floor(boss).Spots(boss.Attack.Beats.First(b => b.Id == "fault"), 0, null));
            Floor(boss).Cracks.RemoveAt(0);
            foreach (var crack in Floor(boss).Cracks) crack.Since = world.Tick - World.Ticks(World.CrackSeconds) - 1;
            Run(world, 0.1f);
            Assert.IsEmpty(Floor(boss).Cracks);
            Assert.AreEqual(0, boss.Floor.Spoilt);
        }

        [Test]
        public void HeNeverHoldsMoreSplitsThanTheRoomCanShow()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            Strike(world, boss, "fissure", 5.5f, () => Assert.LessOrEqual(Floor(boss).Cracks.Count, World.MostCracks));
        }

        [Test]
        public void HisRunSplitsTheFloorEvenWhileHeIsStillRunning()
        {
            var world = Hall(out var boss, out _);
            int split = 0;
            Strike(world, boss, "bash", 5.5f, () => split = Math.Max(split, Floor(boss).Cracks.Count));
            Assert.Greater(split, 0);
        }
    }
}

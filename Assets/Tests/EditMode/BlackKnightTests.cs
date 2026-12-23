using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The black knight's broken floor (Docs/BossRemake.md 4.1, World.BlackKnight.cs): his hammer leaves the floor split,
    // the split turns aside and runs on to the wall, and later beats heave up the stones beside it, drop the flagstones
    // between two of them by turns, or tear every one still there open.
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
                if (boss.State == BossState.Recover && !boss.RepeatNext) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                each?.Invoke();
            });
        }

        [Test]
        public void TheHammerLeavesTheFloorSplitAndTheNextBlowTearsEverySplitOpen()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            var ways = new List<(Vec2 At, Vec2 Way, Vec2 Elbow, Vec2 Bent)>();
            int most = 0, along = 0;
            Strike(world, boss, "fissure", 9, () =>
            {
                foreach (var c in Floor(boss).Cracks)
                    if (!ways.Any(w => Vec2.Dot(w.Way, c.Way) > 0.999f)) ways.Add((c.At, c.Way, c.Elbow, c.Bent));
                var faults = world.Hazards.Where(h => IdOf(boss, h) == "fault").ToList();
                most = Math.Max(most, faults.Count);
                along = Math.Max(along, faults.Count(h => ways.Any(w => Vec2.Dot(w.Way, h.Direction) > 0.999f || Vec2.Dot(w.Bent, h.Direction) > 0.999f)));
            });
            Assert.AreEqual(6, ways.Count, "a star of six");
            Assert.AreEqual(12, most, "each to its turn, and on from there");
            Assert.AreEqual(12, along, "along its own split");
            Assert.IsEmpty(Floor(boss).Cracks, "and then it is gone");
            Assert.AreEqual(0, boss.Floor.Spoilt);
        }

        [Test]
        public void ASplitTurnsAsideWhereTheBlowEndedAndRunsOnByItself()
        {
            var world = Hall(out var boss, out var player);
            // Along the hall, which is far longer than it is wide.
            player.Position = boss.Home + new Vec2(0, -4);
            Run(world, 0.1f);
            Strike(world, boss, "smash", 1.6f);
            Assert.AreEqual(2, Floor(boss).Cracks.Count, "before him and behind");
            var crack = Floor(boss).Cracks[0];
            Assert.AreEqual(Math.Cos(26 * Math.PI / 180), Vec2.Dot(crack.Way, crack.Bent), 0.001);
            // The middle of a tile it crosses.
            Vec2 there = default;
            for (float d = 4; d < 8; d += 0.1f)
            {
                var at = crack.Elbow + crack.Bent * d;
                there = TileMap.Center((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y));
                if (Vec2.Distance(at, there) < 0.2f) break;
            }
            Assert.AreEqual(BossFloor.Cracked, boss.Floor.At(crack.At + crack.Way * 3), "where the hammer struck");
            Assert.AreNotEqual(BossFloor.Cracked, boss.Floor.At(there), "not there yet");
            Run(world, 0.4f);
            Assert.AreEqual(BossFloor.Cracked, boss.Floor.At(there), "it has run on");
            Assert.AreNotEqual(BossFloor.Cracked, boss.Floor.At(crack.Elbow + crack.Way * 6), "and not straight");
        }

        [Test]
        public void TheStonesBesideASplitAreHeavedUpAndOnTheSplitOneStandsSafe()
        {
            var world = Hall(out var boss, out _);
            Strike(world, boss, "smash", 1.6f);
            var crack = Floor(boss).Cracks[0];
            var lip = boss.Attack.Beats.First(b => b.Id == "lip");
            var spots = Floor(boss).Spots(lip, 0, null);
            bool Struck(Vec2 at) => spots.Any(s =>
            {
                var to = at - s.At;
                float far = Vec2.Dot(to, s.Way);
                return far >= 0 && far <= s.Size && MathF.Abs(to.X * s.Way.Y - to.Y * s.Way.X) <= lip.Width / 2;
            });
            Vec2 Side(Vec2 way) => new Vec2(-way.Y, way.X);
            for (float d = 1; d < 5; d += 0.5f)
            {
                Assert.IsFalse(Struck(crack.At + crack.Way * d), "on it");
                Assert.IsTrue(Struck(crack.At + crack.Way * d + Side(crack.Way) * 2), "to one side");
                Assert.IsTrue(Struck(crack.At + crack.Way * d - Side(crack.Way) * 2), "to the other");
                Assert.IsFalse(Struck(crack.Elbow + crack.Bent * (d + 1)), "nor past its turn");
                Assert.IsTrue(Struck(crack.Elbow + crack.Bent * d + Side(crack.Bent) * 2));
                Assert.IsTrue(Struck(crack.Elbow + crack.Bent * d - Side(crack.Bent) * 2));
            }
        }

        [Test]
        public void TheFlagstonesBetweenTwoSplitsDropByTurnsAndTogetherCoverTheRing()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            var seen = new Dictionary<int, (int Tick, float Way, float Wide)>();
            int tick = 0;
            Strike(world, boss, "fissure", 9, () =>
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

        // Only the cross of splits and the last judgement run all the way from split to slab to tearing: the rest stop short.
        [Test]
        public void HisRunBreaksTheFloorWhereHeStopsAndLeavesNoSplit()
        {
            var world = Hall(out var boss, out _);
            int split = 0;
            var plates = new HashSet<int>();
            Strike(world, boss, "bash", 5.5f, () =>
            {
                split = Math.Max(split, Floor(boss)?.Cracks.Count ?? 0);
                foreach (var h in world.Hazards)
                    if (IdOf(boss, h) == "plate") plates.Add(h.Id);
            });
            Assert.AreEqual(0, split);
            Assert.AreEqual(4, plates.Count);
        }

        [Test]
        public void TheSplitsOfAStampAreLeftForALaterBlow()
        {
            var world = Hall(out var boss, out _);
            Strike(world, boss, "quake", 5);
            Assert.AreEqual(5, Floor(boss).Cracks.Count);
            int most = 0;
            Strike(world, boss, "smash", 5.5f, () => most = Math.Max(most, world.Hazards.Count(h => IdOf(boss, h) == "fault")));
            Assert.AreEqual(2 * World.MostCracks, most, "as many as the floor holds, and not only its own two");
            Assert.IsEmpty(Floor(boss).Cracks);
        }

        // His second leap begins as soon as he has landed from the first: only the last landing breaks the floor.
        [Test]
        public void HisLastLandingSplitsTheFloorAndTearsIt()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            var splits = new HashSet<int>();
            int torn = 0;
            Strike(world, boss, "leap", 12, () =>
            {
                foreach (var h in world.Hazards)
                    if (IdOf(boss, h) == "crack") splits.Add(h.Id);
                torn = Math.Max(torn, world.Hazards.Count(h => IdOf(boss, h) == "fault"));
            });
            Assert.AreEqual(3, splits.Count);
            Assert.AreEqual(6, torn);
            Assert.IsEmpty(Floor(boss).Cracks);
        }
    }
}

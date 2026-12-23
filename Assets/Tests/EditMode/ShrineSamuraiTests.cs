using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The shrine samurai's sheathing (Docs/BossRemake.md 4.4, World.ShrineSamurai.cs): every cut and every dash leaves its
    // line hanging, and the sheathing bursts them all in the order they were drawn.
    public class ShrineSamuraiTests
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
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("shrine_samurai")) });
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
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            // What it had begun on waking falls first, and the lines it left are not this test's.
            Run(world, 6);
            Sheath(boss).Cuts.Clear();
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

        static World.SamuraiSheath Sheath(Boss boss) => (World.SamuraiSheath)boss.Device;

        // An attack as it is, and then nothing else of its for a good while.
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
        public void ACutHangsWhereItWentAndTheSheathingBurstsEveryLineInTheOrderDrawn()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            // Every line as it was drawn, and every burst as it was shown.
            var drawn = new List<World.SamuraiCut>();
            var burst = new List<(int Id, Vec2 At, Vec2 Way, float Wide)>();
            int seen = 0;
            Strike(world, boss, "sakura", 6, () =>
            {
                foreach (var cut in Sheath(boss).Cuts)
                    if (!drawn.Contains(cut)) drawn.Add(cut);
                foreach (var hazard in world.Hazards.Where(h => IdOf(boss, h) == "noto"))
                    if (burst.All(b => b.Id != hazard.Id)) burst.Add((hazard.Id, hazard.Position, hazard.Direction, hazard.Width));
                // A step later: what lands is painted when the device next works.
                if (drawn.Count > 0 && ++seen == 2)
                {
                    var cut = drawn[0];
                    Assert.IsTrue(Enumerable.Range(0, 26).Any(i => boss.Floor.At(cut.At + cut.Way * i) == BossFloor.Severed), "it shows on the floor");
                }
            });
            Assert.AreEqual(5, drawn.Count);
            Assert.AreEqual(5, burst.Count);
            for (int i = 0; i < drawn.Count; i++)
            {
                Assert.Less(Vec2.Distance(drawn[i].At, burst[i].At), 0.05f, "the first drawn is the first to burst");
                Assert.Greater(Vec2.Dot(drawn[i].Way, burst[i].Way), 0.999f);
                Assert.Greater(burst[i].Wide, 3, "far wider than the line itself");
            }
            Assert.IsEmpty(Sheath(boss).Cuts, "and then they are gone");
            Assert.AreEqual(0, boss.Floor.Spoilt);
        }

        [Test]
        public void ADashCutsItsLineToo()
        {
            var world = Hall(out var boss, out _);
            Vec2 way = default, from = default;
            bool ran = false, cut = false;
            Strike(world, boss, "issen", 3, () =>
            {
                if (boss.State == BossState.Charge)
                {
                    ran = true;
                    way = boss.ChargeDirection;
                    from = boss.ChargeFrom;
                }
                else if (ran)
                    cut |= Sheath(boss).Cuts.Any(c => Vec2.Dot(c.Way, way) > 0.999f && MathF.Abs(Vec2.Dot(from - c.At, new Vec2(-way.Y, way.X))) < 0.1f);
            });
            Assert.IsTrue(ran);
            Assert.IsTrue(cut, "along the way it ran");
        }

        // Its runs are shown and then run unmarked, so the device begins the beats itself.
        [Test]
        public void ItsFinisherOfRunsIsSheathedAfterTheLastOfThem()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            bool ran = false;
            var burst = new HashSet<int>();
            Strike(world, boss, "renka", 9, () =>
            {
                ran |= boss.State == BossState.Charge;
                foreach (var hazard in world.Hazards.Where(h => IdOf(boss, h) == "noto")) burst.Add(hazard.Id);
            });
            Assert.IsTrue(ran);
            Assert.AreEqual(5, burst.Count, "a line a run and the two crossed ones");
            Assert.LessOrEqual(Sheath(boss).Cuts.Count, 2, "but for the two it draws while it sheathes, left for the next");
        }

        [Test]
        public void ALineLeftUnsheathedFadesAndAFightThatEndsLeavesNone()
        {
            var world = Hall(out var boss, out _);
            Strike(world, boss, "iai", 1.35f);
            Assert.AreEqual(3, Sheath(boss).Cuts.Count);
            Sheath(boss).Cuts.RemoveAt(0);
            foreach (var cut in Sheath(boss).Cuts) cut.Since = world.Tick - World.Ticks(World.CutSeconds) - 1;
            Run(world, 0.05f);
            Assert.IsEmpty(Sheath(boss).Cuts);
            Assert.AreEqual(0, boss.Floor.Spoilt);
            Strike(world, boss, "iai", 1.35f);
            Assert.IsNotEmpty(Sheath(boss).Cuts);
            Sheath(boss).Forget();
            Assert.IsEmpty(Sheath(boss).Cuts);
        }

        [Test]
        public void ItNeverHoldsMoreLinesThanTheRoomCanShow()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            foreach (var attack in new[] { "ougi", "getsuei", "sanren" })
                Strike(world, boss, attack, 3, () => Assert.LessOrEqual(Sheath(boss).Cuts.Count, World.MostCuts));
        }
    }
}

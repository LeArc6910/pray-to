using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The cave warden's pillars (Docs/Bosses.md 동굴 수호자, World.CaveWarden.cs): driven up where its fists land, toppled
    // the way the blow says, their feet kicking up behind them; one onto the next; rolled out and back as they lie; and
    // broken by its own charge.
    public class CaveWardenTests
    {
        static readonly Vec2 Spawn = TileMap.Center(20, 5);
        static readonly Vec2 Home = TileMap.Center(20, 26);

        static World Hall(int phase, out Boss boss, out Player player, ulong seed = 3)
        {
            var world = new World(Maps.Room(40), Spawn, Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 });
            boss = world.PlaceBoss(Bosses.Shipped.Find("cave_warden"), Home, 10);
            player = world.AddPlayer("a", null);
            player.Position = Home + new Vec2(0, -4);
            Run(world, 0.2f, Quiet(boss));
            if (phase > 1)
            {
                world.DamageBoss(boss, player.Id, (int)(boss.MaxHealth * (phase == 2 ? 0.3f : 0.6f)), false);
                Assert.AreEqual(phase, boss.Phase);
                Run(world, boss.Definition.Roar + 0.1f, Quiet(boss));
            }
            boss.Position = boss.Home;
            player.Position = Home + new Vec2(4, 0);
            return world;
        }

        // Nothing of its own accord, so that what stands is only what a test asked for.
        static Action Quiet(Boss boss) => () =>
        {
            if (boss.State != BossState.Dormant && boss.State != BossState.Roar) (boss.State, boss.StateTicks) = (BossState.Recover, World.Ticks(60));
        };

        // Unhurt; each: after every step.
        static void Run(World world, float seconds, Action each = null)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) player.Health = 100000;
                world.Step();
                world.TakeEvents();
                each?.Invoke();
            }
        }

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

        // Every mark of an attack in the order they showed, with its beat's name.
        static List<(Hazard Mark, string Beat, long Shown)> Marks(World world, Boss boss, string attack, float seconds, Action each = null)
        {
            var marks = new List<(Hazard Mark, string Beat, long Shown)>();
            var seen = new HashSet<int>();
            Strike(world, boss, attack, seconds, () =>
            {
                foreach (var hazard in world.Hazards)
                    if (hazard.Beat > 0 && seen.Add(hazard.Id)) marks.Add((hazard, boss.Attack.BeatAt(hazard.Beat).Id, world.Tick));
                each?.Invoke();
            });
            return marks;
        }

        static List<BossProp> Pillars(World world) => world.Props.Where(p => p.Kind == PropKind.Pillar).ToList();

        static float Apart(Vec2 a, Vec2 b) => Vec2.Dot(a.Normalized, b.Normalized);

        [Test]
        public void APillarStandsWhereItRoseAndLeavesTheFloorAsItFalls()
        {
            var world = Hall(1, out var boss, out _);
            var stood = new List<int>();
            var marks = Marks(world, boss, "slam", 7, () => stood.Add(Pillars(world).Count));
            var rises = marks.Where(m => m.Beat == "rise_a").ToList();
            var falls = marks.Where(m => m.Beat == "fall_a").ToList();
            Assert.AreEqual(2, rises.Count);
            Assert.AreEqual(2, falls.Count);
            foreach (var fall in falls)
            {
                Assert.IsTrue(rises.Any(r => Vec2.Distance(r.Mark.Position, fall.Mark.Position) < 0.01f), "each falls from where it stands");
                Assert.IsFalse(fall.Mark.Contains(fall.Mark.Position - fall.Mark.Direction * 2, 0), "the way it falls, not behind it");
                Assert.IsTrue(fall.Mark.Contains(fall.Mark.Position + fall.Mark.Direction * 12, 0), "its whole length");
            }
            Assert.AreEqual(2, stood.Max());
            Assert.AreEqual(0, stood.Last(), "all of them down at the end");
            Assert.AreEqual(3, marks.Count(m => m.Beat == "butt"), "a foot for every one that fell");
        }

        // Round behind it is only where to go first.
        [Test]
        public void TheFootKicksUpTheOtherWayAfterItHasFallen()
        {
            var world = Hall(1, out var boss, out _);
            var marks = Marks(world, boss, "slam", 7);
            foreach (var butt in marks.Where(m => m.Beat == "butt"))
            {
                var fall = marks.Single(m => m.Beat.StartsWith("fall") && Vec2.Distance(m.Mark.Position, butt.Mark.Position) < 0.01f);
                Assert.Less(Apart(fall.Mark.Direction, butt.Mark.Direction), -0.99f);
                Assert.Greater(butt.Mark.ResolveTick, fall.Mark.ResolveTick);
                Assert.IsTrue(butt.Mark.Contains(fall.Mark.Position - fall.Mark.Direction * 3, 0), "where it was safe from the fall");
            }
        }

        [Test]
        public void TheRoundOfDominoesFallsEachOntoTheNext()
        {
            var world = Hall(2, out var boss, out _);
            var next = Marks(world, boss, "shockwave", 9).Where(m => m.Beat == "next").ToList();
            Assert.AreEqual(5, next.Count);
            for (int i = 1; i < next.Count; i++)
            {
                var (before, after) = (next[i - 1].Mark, next[i].Mark);
                Assert.Greater(after.ResolveTick, before.ResolveTick);
                Assert.Greater(Apart(before.Direction, after.Position - before.Position), 0.99f, $"the {i}th falls onto the next");
                Assert.IsTrue(before.Contains(after.Position, 0));
            }
            Assert.AreEqual(0, Pillars(world).Count(p => Vec2.Distance(p.Position, Home) > 7), "the whole round is down");
        }

        [Test]
        public void TheOneLyingRollsAwayAndComesBackOverTheSameFloor()
        {
            foreach (int phase in new[] { 1, 3 })
            {
                var world = Hall(phase, out var boss, out _);
                var marks = Marks(world, boss, "rock_burst", 9);
                var rise = marks.Single(m => m.Beat == "rise").Mark;
                var fall = marks.Single(m => m.Beat == "fall" && Vec2.Distance(m.Mark.Position, rise.Position) < 0.01f).Mark;
                Vec2 Middle(Hazard h) => h.Position + h.Direction * (h.Size / 2);
                var way = marks.Where(m => m.Beat.StartsWith("roll")).Select(m => m.Mark).ToList();
                Assert.AreEqual(4, way.Count);
                Assert.IsTrue(way.All(m => Math.Abs(Apart(m.Direction, fall.Direction)) > 0.99f), $"phase {phase}: on its side, its own pillar and not one that stood there");
                float Along(int i) => Vec2.Distance(Middle(way[i]), Middle(fall));
                Assert.AreEqual(World.PillarRoll, Along(0), 0.02f);
                Assert.AreEqual(2 * World.PillarRoll, Along(1), 0.02f);
                Assert.AreEqual(World.PillarRoll, Along(2), 0.02f);
                Assert.AreEqual(0, Along(3), 0.02f, "back where it fell");
            }
        }

        [Test]
        public void APairFallsOntoEachOther()
        {
            var world = Hall(2, out var boss, out var player);
            player.Position = Home + new Vec2(9, 0);
            var pair = Marks(world, boss, "charge", 5).Where(m => m.Beat == "pair").Select(m => m.Mark).ToList();
            Assert.Greater(pair.Count, 1);
            foreach (var one in pair)
                Assert.IsTrue(pair.Any(o => o != one && Apart(one.Direction, o.Position - one.Position) > 0.99f && Apart(o.Direction, one.Direction) < -0.99f)
                    || pair.Count % 2 == 1, "the two of a pair meet");
        }

        [Test]
        public void ItsOwnChargeBreaksOneThatStandsAndStunsIt()
        {
            var world = Hall(2, out var boss, out var player);
            Run(world, World.WardenPillarSeconds + 1, Quiet(boss));
            boss.Position = boss.Home;
            player.Position = Home + new Vec2(8, 0);
            bool stunned = false;
            // One left up in its way.
            for (int phase = 0; phase < 6 && !stunned; phase++)
            {
                Strike(world, boss, "slam", 1.2f);
                if (Pillars(world).Count == 0) continue;
                player.Position = Home + (Pillars(world)[0].Position - Home).Normalized * 9;
                Strike(world, boss, "charge", 3, () => stunned |= boss.State == BossState.Stun);
            }
            Assert.IsTrue(stunned);
        }

        [Test]
        public void ThereAreNeverMoreThanMayStandAndNoneOutlastsItsTime()
        {
            foreach (string attack in new[] { "slam", "sweep", "rock_burst", "rock_trail", "quake", "shockwave", "meteor", "rockfall", "core_burst" })
            {
                var world = Hall(3, out var boss, out _);
                Strike(world, boss, attack, 12, () => Assert.LessOrEqual(Pillars(world).Count, BossTerrainSheet.MaxProps, attack));
                Assert.AreEqual(0, Pillars(world).Count(p => Vec2.Distance(p.Position, Home) > 10), attack + ": on the floor");
            }
        }

        [Test]
        public void TheSameSeedTopplesTheSameWay()
        {
            List<Vec2> Of(ulong seed)
            {
                var world = Hall(3, out var boss, out _, seed);
                return Marks(world, boss, "meteor", 7).Select(m => m.Mark.Position + m.Mark.Direction).ToList();
            }
            CollectionAssert.AreEqual(Of(5), Of(5));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The cave warden's pillars (Docs/Bosses.md 동굴 수호자, World.CaveWarden.cs, World.CaveWarden.Lying.cs): driven up
    // where its fists land and toppled the way the blow says; and what becomes of them once they are down: stood on while
    // the floor shakes, rolled, hauled in, thrown over and swung round, and at last broken.
    public partial class CaveWardenTests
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
                Assert.IsTrue(fall.Mark.Contains(fall.Mark.Position + fall.Mark.Direction * 9, 0), "its whole length");
                Assert.IsFalse(fall.Mark.Contains(fall.Mark.Position + fall.Mark.Direction * 11, 0), "and no farther than it is tall");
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

        static List<BossProp> Fallen(World world) => world.Props.Where(p => p.Kind == PropKind.Fallen).ToList();

        // One down on the floor, and quiet.
        static World Down(out Boss boss, out Player player, out List<BossProp> fallen, int phase = 1)
        {
            var world = Hall(phase, out boss, out player);
            var one = player;
            Strike(world, boss, "slam", 7, () => one.DodgeTicks = 2);
            fallen = Fallen(world);
            Assert.Greater(fallen.Count, 1);
            return world;
        }

        [Test]
        public void WhatHasFallenLiesThereForAWhile()
        {
            var world = Down(out var boss, out _, out var fallen);
            Assert.AreEqual(3, fallen.Count);
            foreach (var one in fallen)
            {
                Assert.IsTrue(world.OnFallen(boss.Id, one.Position));
                var way = World.FallenWay(one.Order);
                Assert.IsTrue(world.OnFallen(boss.Id, one.Position + way * (one.Radius - 0.2f)), "to its end");
                var beside = one.Position + new Vec2(-way.Y, way.X) * (World.FallenHalf + 0.3f);
                Assert.IsTrue(!world.OnFallen(boss.Id, beside) || fallen.Count(o => Vec2.Distance(o.Position, beside) < o.Radius) > 1, "and no wider than it is");
            }
            Run(world, World.FallenSeconds + 0.5f, Quiet(boss));
            Assert.AreEqual(0, Fallen(world).Count);
        }

        // The rule the whole fight turns on: up on what it threw down, the floor's shaking is not felt.
        [Test]
        public void TheFloorShakingIsNotFeltUpOnAFallenPillar()
        {
            foreach (bool up in new[] { true, false })
            {
                var world = Hall(2, out var boss, out var player);
                bool hurt = false, shaken = false;
                long lands = 0;
                float calm = 0;
                Strike(world, boss, "quake", 7.5f, () =>
                {
                    if (shaken && world.Tick >= lands - 1 && player.Health < calm) hurt = true;
                    calm = player.Health;
                    foreach (var h in world.Hazards.Where(h => h.Beat > 0 && boss.Attack.BeatAt(h.Beat).Id == "stomp" && world.Tick > h.ResolveTick - World.Ticks(1)))
                    {
                        var logs = Fallen(world);
                        Assert.Greater(logs.Count, 0);
                        var on = logs.OrderBy(l => Vec2.Distance(l.Position, h.Position)).First();
                        player.Position = up ? on.Position
                            : Enumerable.Range(0, 72).Select(i => h.Position + Vec2.FromAngle(i * MathF.PI / 36) * 4).First(at => !world.OnFallen(boss.Id, at));
                        Assert.IsTrue(h.Contains(player.Position, 0));
                        (shaken, lands) = (true, h.ResolveTick);
                    }
                });
                Assert.IsTrue(shaken);
                Assert.AreEqual(!up, hurt, up ? "up on it" : "on the floor");
            }
        }

        [Test]
        public void ThoseLyingRollOneWayAndComeBack()
        {
            var world = Hall(1, out var boss, out _);
            var at = new List<List<Vec2>>();
            string last = "";
            var marks = Marks(world, boss, "rock_burst", 9, () =>
            {
                // Where they lie as each roll of the blow shows and after the last.
                string beat = world.Hazards.Where(h => h.Beat > 0).Select(h => boss.Attack.BeatAt(h.Beat).Id).LastOrDefault() ?? "";
                if (beat != last && (last.StartsWith("roll") || last == "stomp")) at.Add(Fallen(world).OrderBy(p => p.Id).Select(p => p.Position).ToList());
                last = beat;
            });
            Assert.AreEqual(2, marks.Count(m => m.Beat == "roll"));
            Assert.AreEqual(2, marks.Count(m => m.Beat == "rollback"));
            var end = Fallen(world).OrderBy(p => p.Id).Select(p => p.Position).ToList();
            foreach (var (roll, back) in marks.Where(m => m.Beat == "roll").Zip(marks.Where(m => m.Beat == "rollback"), (a, b) => (a.Mark, b.Mark)))
                Assert.Greater(Math.Abs(Apart(roll.Direction, back.Direction)), 0.99f, "on its side all along");
            var out1 = at.Last();
            for (int i = 0; i < end.Count; i++) Assert.LessOrEqual(Vec2.Distance(out1[i], end[i]), World.PillarRoll + 0.05f);
        }

        // Every way of moving one leaves it lying where its mark was, and none leaves its boss's hall.
        [TestCase("sweep", "flip")]
        [TestCase("quake", "drag")]
        [TestCase("rock_trail", "swing_a")]
        [TestCase("shockwave", "rollin")]
        [TestCase("charge", "roll")]
        public void ItMovesWhatItThrewDownAndThatStaysWhereItPutIt(string attack, string beat)
        {
            var world = Hall(2, out var boss, out _);
            Dictionary<int, Vec2> before = null;
            var shown = new List<Hazard>();
            Strike(world, boss, attack, 11, () =>
            {
                var mine = world.Hazards.Where(h => h.Beat > 0 && boss.Attack.BeatAt(h.Beat).Id == beat && !shown.Contains(h)).ToList();
                shown.AddRange(mine);
                // Where they lay just before the first of those marks came down.
                if (shown.Count > 0 && world.Tick <= shown[0].ResolveTick - World.Ticks(0.75f)) before = Fallen(world).ToDictionary(p => p.Id, p => p.Position);
            });
            Assert.Greater(shown.Count, 0);
            Assert.AreEqual(attack == "rock_trail" ? 3 : before.Count, shown.Count, "a mark for every one of them");
            var after = Fallen(world).Where(p => before.ContainsKey(p.Id)).ToList();
            Assert.Greater(after.Count, 0);
            Assert.IsTrue(after.Any(p => Vec2.Distance(p.Position, before[p.Id]) > 1), "moved");
            foreach (var one in after)
            {
                Assert.IsFalse(one.Lit, "and down again");
                Assert.LessOrEqual(Vec2.Distance(one.Position, Home), boss.ArenaRadius);
                if (attack != "rock_trail") Assert.IsTrue(shown.Any(h => h.Contains(one.Position, 0.3f)), "on its mark");
            }
            if (beat == "rollin")
                foreach (var one in after) Assert.Less(Vec2.Distance(one.Position, Home), Vec2.Distance(before[one.Id], Home) + 0.01f, "in on the middle");
        }

        [Test]
        public void ItsShatteringBreaksEveryOneThatLies()
        {
            var world = Down(out var boss, out _, out var fallen, 3);
            int most = 0, own = 0;
            var old = fallen.Select(p => p.Id).ToHashSet();
            Assert.IsTrue(world.ForceAttack(boss, "core_burst"));
            Run(world, 0.2f);
            Assert.IsFalse(Fallen(world).Any(p => old.Contains(p.Id)), "one raised about the middle has the hall to itself");
            Run(world, 14, () =>
            {
                if (boss.State == BossState.Recover) boss.StateTicks = World.Ticks(5);
                most = Math.Max(most, Fallen(world).Count);
                own = Fallen(world).Count;
            });
            Assert.GreaterOrEqual(most, 3);
            Assert.AreEqual(0, own);
        }

        [Test]
        public void ASmallThingOfItsOwnIsFlattenedUnderOne()
        {
            var world = Hall(1, out var boss, out _);
            Enemy slime = null;
            bool under = false;
            Strike(world, boss, "slam", 7, () =>
            {
                var fall = world.Hazards.FirstOrDefault(h => h.Beat > 0 && boss.Attack.BeatAt(h.Beat).Id.StartsWith("fall"));
                if (fall == null || slime != null && slime.IsDead) return;
                if (slime == null)
                {
                    slime = world.SpawnEnemy(Monsters.Shipped.Find("slime"), fall.Position + fall.Direction * 4);
                    slime.FromBoss = true;
                }
                slime.Position = fall.Position + fall.Direction * 4;
                under = true;
            });
            Assert.IsTrue(under);
            Assert.IsTrue(slime.IsDead);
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
                Strike(world, boss, attack, 12, () => 
                {
                    Assert.LessOrEqual(Pillars(world).Count, BossTerrainSheet.MaxProps, attack);
                    Assert.LessOrEqual(Fallen(world).Count, World.MostFallen, attack);
                });
                Assert.AreEqual(0, Pillars(world).Count(p => Vec2.Distance(p.Position, Home) > 10), attack + ": on the floor");
            }
        }

        [Test]
        public void TheSameSeedTopplesTheSameWay()
        {
            List<Vec2> Of(ulong seed)
            {
                var world = Hall(3, out var boss, out _, seed);
                var marks = Marks(world, boss, "meteor", 7).Concat(Marks(world, boss, "rock_burst", 9));
                return marks.Select(m => m.Mark.Position + m.Mark.Direction).Concat(Fallen(world).Select(p => p.Position)).ToList();
            }
            CollectionAssert.AreEqual(Of(5), Of(5));
        }
    }
}

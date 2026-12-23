using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The mad general's ghost company (Docs/BossRemake.md 4, World.MadGeneral.cs): ranks that come on a step at each beat,
    // the way he last called them, and an order that turns them.
    public class MadGeneralTests
    {
        static World Camp(out Boss boss, out Player player, int phase = 1, ulong seed = 7, int players = 1)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("mad_general")) });
            var gate = world.Gates.Last();
            for (int i = 0; i < players; i++)
            {
                var one = world.AddPlayer("p" + i, Gear.Wearing("copper_sword"));
                one.JourneyStep = 1000;
                one.Position = gate.Center;
                Assert.IsTrue(world.EnterDungeon(one.Id, gate.Index));
            }
            player = world.Players.First();
            boss = world.Bosses.Single();
            for (int i = 0; i < World.Ticks(World.EnterSeconds + 0.2f); i++) world.Step();
            Stand(world, boss);
            world.WakeNow(boss);
            Run(world, 6);
            boss.Phase = phase;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            // What he had begun on waking falls first.
            Run(world, 9);
            boss.Position = boss.Home;
            Stand(world, boss);
            return world;
        }

        static void Stand(World world, Boss boss)
        {
            int i = 0;
            foreach (var player in world.Players) player.Position = boss.Home + new Vec2(4 * i++, -5);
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

        struct Mark
        {
            public string Beat;
            public float Shown;
            public Hazard Hazard;
        }

        // An attack as it is and then nothing else of his: every mark of its beats as it first showed.
        static List<Mark> Strike(World world, Boss boss, string attack, float seconds = 9, Action each = null)
        {
            var marks = new List<Mark>();
            var seen = new HashSet<int>();
            var of = boss.Definition.Attacks.Single(a => a.Id == attack);
            Assert.IsTrue(world.ForceAttack(boss, attack), attack);
            int tick = 0;
            Run(world, seconds, () =>
            {
                tick++;
                each?.Invoke();
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                foreach (var hazard in world.Hazards)
                    if (hazard.Source == boss.Id && seen.Add(hazard.Id))
                        marks.Add(new Mark { Beat = hazard.Beat == 0 ? null : of.Beats[hazard.Beat - 1].Id, Shown = tick / (float)World.TicksPerSecond, Hazard = hazard });
            });
            return marks;
        }

        // The company has many men: what the fighters are sent takes no more than so many marks at once.
        [Test]
        public void ItsRanksFitTheSnapshot([Values(1, 2, 3)] int phase, [Values(1, 4)] int players, [Values(3ul, 8ul)] ulong seed)
        {
            var over = new List<string>();
            foreach (var attack in Bosses.Staged.Find("mad_general").Attacks.Where(a => a.InPhase(phase) && a.Beats.Count > 0))
            {
                var world = Camp(out var boss, out _, phase, seed, players);
                int most = 0;
                Strike(world, boss, attack.Id, 9, () => most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id)));
                if (most > new HostConfig().MaxHazardsPerSnapshot) over.Add($"{attack.Id} {most}");
            }
            Assert.IsEmpty(over);
        }

        // The marks of beats of one kind (march and march4 are both the march), a list for each time the drum is struck.
        static List<List<Hazard>> Steps(IEnumerable<Mark> marks, params string[] kinds)
        {
            var steps = new List<List<Hazard>>();
            float last = -1;
            foreach (var mark in marks.Where(m => m.Beat != null && kinds.Contains(m.Beat.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9'))).OrderBy(m => m.Shown))
            {
                if (steps.Count == 0 || mark.Shown > last + 0.1f) steps.Add(new List<Hazard>());
                last = mark.Shown;
                steps[steps.Count - 1].Add(mark.Hazard);
            }
            return steps;
        }

        // A squad's mark starts at its men's backs.
        static Vec2 Middle(Hazard squad) => squad.Position + squad.Direction * (squad.Size / 2);

        static bool In(Hazard squad, Vec2 spot)
        {
            var d = spot - Middle(squad);
            return Math.Abs(Vec2.Dot(d, squad.Direction)) < squad.Size / 2 - 0.02f && Math.Abs(d.X * squad.Direction.Y - d.Y * squad.Direction.X) < squad.Width / 2 - 0.02f;
        }

        static float Turn(Vec2 from, Vec2 to) => (float)(Math.Atan2(from.X * to.Y - from.Y * to.X, Vec2.Dot(from, to)) * 180 / Math.PI);

        [Test]
        public void EachBeatTheRanksComeOnAStep([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out _, 1, seed);
            var steps = Steps(Strike(world, boss, "cleave"), "march");
            Assert.AreEqual(4, steps.Count);
            var way = steps[0][0].Direction;
            for (int i = 1; i < steps.Count; i++)
            {
                foreach (var squad in steps[i])
                {
                    Assert.Greater(Vec2.Dot(way, squad.Direction), 0.999f, "one way for all of them");
                    Assert.IsFalse(steps[i - 1].Any(was => In(was, Middle(squad))), "none stays where it stood");
                }
                // The men of the step before, each a squad's depth on (those at the arena's edge have walked out of it).
                int walked = steps[i].Count(squad => steps[i - 1].Any(was => (Middle(was) + way * was.Size - Middle(squad)).Length < 0.1f));
                Assert.GreaterOrEqual(walked * 2, steps[i].Count, $"step {i}: {walked} of {steps[i].Count}");
            }
        }

        // Where a gap in the ranks was, the step after next puts a squad: no lane is safe for the whole march.
        [Test]
        public void NoLaneIsOpenForTheWholeMarch([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out var player, 1, seed);
            var from = player.Position;
            var steps = Steps(Strike(world, boss, "cleave"), "march");
            var way = steps[0][0].Direction;
            var across = new Vec2(-way.Y, way.X);
            for (float off = -4; off <= 4; off += 0.5f)
                Assert.IsTrue(steps.Any(step => step.Any(squad => In(squad, from + across * off + way * 0.1f))) || steps.Any(step => step.Any(squad => In(squad, from + across * off + way * 4.9f))), $"lane {off}");
        }

        [Test]
        public void AnAboutFaceSendsThemBackAndTheWayHoldsBetweenHisAttacks([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out _, 2, seed);
            var cleave = Strike(world, boss, "cleave");
            var march = Steps(cleave, "march")[0][0].Direction;
            var about = Steps(cleave, "about");
            Assert.AreEqual(4, about.Count);
            foreach (var squad in about.SelectMany(s => s)) Assert.Less(Vec2.Dot(march, squad.Direction), -0.999f);
            Stand(world, boss);
            // The next drill turns them from the way they were left.
            var next = Steps(Strike(world, boss, "dark_cross"), "about");
            Assert.AreEqual(3, next.Count);
            foreach (var squad in next.SelectMany(s => s)) Assert.Greater(Vec2.Dot(march, squad.Direction), 0.999f);
        }

        [Test]
        public void TheShootersRowsLooseOutOfOrderAndThenTurnAQuarter([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out _, 2, seed);
            var rows = Steps(Strike(world, boss, "hellfire"), "volley");
            Assert.AreEqual(6, rows.Count);
            var way = rows[0][0].Direction;
            float At(int row) => rows[row].Average(h => Vec2.Dot(h.Position - rows[0][0].Position, way));
            Assert.Greater(At(1) - At(0), 3, "the row ahead");
            Assert.Less(At(2) - At(0), -3, "then the one behind");
            for (int row = 3; row < 6; row++) Assert.AreEqual(90, Math.Abs(Turn(way, rows[row][0].Direction)), 0.5f);
        }

        [Test]
        public void TheWheelTurnsOneWayAndAtTheOrderTheOther([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out _, 3, seed);
            var marks = Strike(world, boss, "ember_spiral");
            // How far the two innermost men have come round from one beat to the next.
            List<float> Turns(string kind)
            {
                var bearings = Steps(marks, kind).Select(step => step.OrderBy(h => (Middle(h) - boss.Position).Length).First().Direction).ToList();
                var turns = new List<float>();
                for (int i = 1; i < bearings.Count; i++)
                {
                    float turn = Turn(bearings[i - 1], bearings[i]);
                    turns.Add(turn > 90 ? turn - 180 : turn < -90 ? turn + 180 : turn);
                }
                return turns;
            }
            var wheel = Turns("wheel");
            var counter = Turns("counter");
            Assert.AreEqual(4, wheel.Count);
            Assert.AreEqual(3, counter.Count);
            foreach (float turn in wheel) Assert.AreEqual(wheel[0], turn, 0.5f);
            foreach (float turn in counter) Assert.AreEqual(-wheel[0], turn, 0.5f);
            Assert.AreEqual(40, Math.Abs(wheel[0]), 0.5f);
            Assert.AreEqual(1, Steps(marks, "core").Single().Count);
        }

        [Test]
        public void TheSquaresOpenSideMovesBeforeTheMiddleGoes([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out var player, 2, seed);
            var prey = player.Position;
            var marks = Strike(world, boss, "marked_volley");
            var squares = Steps(marks, "square");
            Assert.AreEqual(4, squares.Count);
            // Three sides stand; the open one is the way the three together do not balance.
            Vec2 Open(List<Hazard> square)
            {
                Assert.AreEqual(3, square.Count);
                var sum = new Vec2(0, 0);
                foreach (var side in square) sum += side.Direction;
                return sum.Normalized;
            }
            Assert.Greater(Vec2.Dot(Open(squares[0]), Open(squares[1])), 0.99f, "it closes in with the same side open");
            Assert.AreEqual(90, Math.Abs(Turn(Open(squares[1]), Open(squares[2]))), 0.5f, "the order moves it");
            Assert.Greater(Vec2.Dot(Open(squares[2]), Open(squares[3])), 0.99f);
            Assert.Less((Middle(squares[1][0]) - prey).Length, (Middle(squares[0][0]) - prey).Length - 3);
            Assert.Less((Steps(marks, "core").Single().Single().Position - prey).Length, 0.1f);
        }

        [Test]
        public void FourSquadsCloseOnTheStandardAndGoOutTurnedAnEighth([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out _, 2, seed);
            var marks = Strike(world, boss, "flame_ring");
            var rally = Steps(marks, "rally");
            var apart = Steps(marks, "apart");
            Assert.AreEqual(3, rally.Count);
            Assert.AreEqual(3, apart.Count);
            // Where the four that go out set off from.
            Assert.AreEqual(4, apart[0].Count);
            var standard = new Vec2(apart[0].Average(h => Middle(h).X), apart[0].Average(h => Middle(h).Y));
            float Far(List<Hazard> step) => step.Average(h => (Middle(h) - standard).Length);
            Assert.AreEqual(10, Far(rally[0]), 0.1f);
            Assert.AreEqual(6, Far(rally[1]), 0.1f);
            Assert.AreEqual(2, Far(rally[2]), 0.1f);
            Assert.AreEqual(10, Far(apart[2]), 0.1f);
            foreach (var squad in rally[0]) Assert.Less(Vec2.Dot(squad.Direction, (Middle(squad) - standard).Normalized), -0.99f, "in");
            foreach (var squad in apart[2]) Assert.Greater(Vec2.Dot(squad.Direction, (Middle(squad) - standard).Normalized), 0.99f, "out");
            Assert.AreEqual(45, Math.Abs(Turn(rally[0][0].Direction, apart[0][0].Direction)) % 90, 0.5f);
        }

        [Test]
        public void MarkingTimeTheyStampOneColourOfSquaresAndThenTheOther([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out var player, 3, seed);
            var prey = player.Position;
            var steps = Steps(Strike(world, boss, "ember_wake"), "odd", "even");
            Assert.AreEqual(5, steps.Count);
            var way = steps[0][0].Direction;
            var across = new Vec2(-way.Y, way.X);
            for (float x = -10; x <= 10; x += 2.3f)
                for (float y = -10; y <= 10; y += 2.3f)
                {
                    var spot = prey + way * x + across * y;
                    if (!boss.Arena.Holds(spot, 6)) continue;
                    bool one = steps[0].Any(h => In(h, spot)), other = steps[1].Any(h => In(h, spot));
                    Assert.IsTrue(one ^ other, $"{x} {y}: one of the two and not both");
                }
            // On the last beats the colours do not simply take turns.
            bool Same(int a, int b) => steps[a].Any(h => In(h, Middle(steps[b][0])));
            Assert.IsTrue(Same(0, 2) && Same(2, 3) && Same(1, 4));
        }

        // Behind the ghost horses the foot come on, from their second-phase order; the volley of bands Kyle's echo copies
        // stays bands.
        [Test]
        public void TheFootFollowTheHorsesAndTheBandsStayBands()
        {
            var general = Bosses.Staged.Find("mad_general");
            Assert.AreEqual(AttackShape.Bands, general.Attacks.Single(a => a.Id == "meteors").Shape);
            var world = Camp(out var boss, out _, 2);
            var marks = Strike(world, boss, "ghost_cavalry", 12);
            Assert.AreEqual(4, Steps(marks, "about").Count);
        }
    }
}

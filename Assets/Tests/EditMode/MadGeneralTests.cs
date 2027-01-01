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
        public void AnAboutFaceSendsThemBackTheWayTheyCame([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out _, 2, seed);
            var cleave = Strike(world, boss, "cleave");
            var march = Steps(cleave, "march")[0][0].Direction;
            var about = Steps(cleave, "about");
            Assert.AreEqual(4, about.Count);
            foreach (var squad in about.SelectMany(s => s)) Assert.Less(Vec2.Dot(march, squad.Direction), -0.999f);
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

        // Files side by side march against each other: where one's men have gone by it is open while its neighbours' are run
        // over, and nobody stays in one place through a whole order.
        [Test]
        public void TheFilesMarchAgainstEachOtherAndTheOrderTurnsThemAQuarter([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out var player, 3, seed);
            var prey = player.Position;
            var steps = Steps(Strike(world, boss, "ember_spiral"), "counter");
            Assert.AreEqual(8, steps.Count);
            var way = steps[0].First(h => In(h, prey)).Direction;
            var across = new Vec2(-way.Y, way.X);
            for (int i = 0; i < 4; i++)
                foreach (var body in steps[i])
                {
                    int file = (int)Math.Round(Vec2.Dot(Middle(body) - prey, across) / 5.6f);
                    Assert.Greater(Vec2.Dot(body.Direction, way) * (file % 2 == 0 ? 1 : -1), 0.999f, $"file {file}");
                }
            bool Hit(int step, Vec2 spot) => steps[step].Any(h => In(h, spot));
            foreach (var (spot, first) in new[] { (prey, true), (prey + across * 5.6f, false), (prey - across * 5.6f, false) })
            {
                if (!boss.Arena.Holds(spot, 7)) continue;
                for (int i = 0; i < 4; i++) Assert.AreEqual(first == i < 2, Hit(i, spot), $"step {i} {spot}");
            }
            for (int i = 4; i < 8; i++)
                foreach (var body in steps[i]) Assert.AreEqual(0, Vec2.Dot(body.Direction, way), 0.01f, "turned a quarter");
        }

        // The charge is the lancers', not his: he stands, they ride down the lane from him, and come again across it.
        [Test]
        public void TheLancersRideAndHeOnlyFallsBack([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out var player, 1, seed);
            var from = boss.Position;
            var prey = player.Position;
            var marks = Strike(world, boss, "war_charge", 5);
            Assert.Greater(Vec2.Distance(boss.Position, prey), Vec2.Distance(from, prey) + 2, "behind his men, not with them");
            var lances = Steps(marks, "lance");
            Assert.AreEqual(2, lances.Count);
            Assert.IsTrue(In(lances[0].Single(), prey));
            Assert.Greater(Vec2.Dot(lances[0][0].Direction, (prey - from).Normalized), 0.99f);
            Assert.AreEqual(90, Math.Abs(Turn(lances[0][0].Direction, lances[1].Single().Direction)), 0.5f);
        }

        static BossProp Drummer(World world, Boss boss) => world.Props.SingleOrDefault(p => p.Owner == boss.Id && p.Kind == PropKind.Drummer);

        // The drummer struck down in the middle of a drill: what is called stays, the rest of it comes a beat late, and
        // another takes up the drum by and by.
        [Test]
        public void WithTheDrummerDownTheNextStepComesABeatLate([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            List<float> Shown(bool strike, out World world, out Boss boss)
            {
                world = Camp(out boss, out _, 1, seed);
                var (at, general) = (world, boss);
                Assert.IsNotNull(Drummer(world, boss));
                int ticks = 0;
                var marks = Strike(world, boss, "cleave", 6, () =>
                {
                    if (++ticks == World.Ticks(0.3f) && strike) at.ForceBreak(Drummer(at, general));
                });
                return marks.Where(m => m.Beat != null && m.Beat.StartsWith("march")).Select(m => m.Shown).Distinct().ToList();
            }
            var even = Shown(false, out _, out _);
            var late = Shown(true, out var struck, out var morg);
            Assert.AreEqual(4, even.Count);
            Assert.AreEqual(4, late.Count);
            Assert.AreEqual(even[0], late[0], 0.01f);
            for (int i = 1; i < 4; i++) Assert.AreEqual(even[i] + World.DrumLate, late[i], 0.05f);
            Assert.IsNull(Drummer(struck, morg), "nobody at the drum");
            Run(struck, World.DrummerBack);
            Assert.IsNotNull(Drummer(struck, morg), "another takes it up");
        }

        // Struck down between two drills: the next one is late.
        [Test]
        public void ADrillCalledWithoutADrummerStartsLate()
        {
            var world = Camp(out var boss, out _);
            world.ForceBreak(Drummer(world, boss));
            var steps = Strike(world, boss, "cleave", 6).Where(m => m.Beat != null).Select(m => m.Shown).Distinct().ToList();
            // The first is called with his hand; from the second on they wait for a drum that is not there.
            Assert.AreEqual(0.7f + World.DrumLate, steps[1] - steps[0], 0.08f);
        }

        // Where the standard is planted is their camp: they come from there and not from him.
        [Test]
        public void FromAPlantedStandardTheCompanySetsOut([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out var player, 2, seed);
            var standard = world.RaiseProp(boss, PropKind.Banner, player.Position + new Vec2(6, 0), 60);
            Assert.IsNotNull(standard);
            var way = (player.Position - standard.Position).Normalized;
            var march = Steps(Strike(world, boss, "cleave"), "march")[0][0].Direction;
            Assert.Greater(Vec2.Dot(way, march), 0.99f);
        }

        // The pikes never leave the ground they are planted on: what grows is their reach. The corner they leave between
        // their points is where the last two ranks were waiting.
        [Test]
        public void ThePikesStandAndOnlyReachFurtherAndTheCornerIsATrap([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out var player, 2, seed);
            var prey = player.Position;
            var marks = Strike(world, boss, "dark_cross");
            var pikes = Steps(marks, "pike");
            Assert.AreEqual(4, pikes.Count);
            foreach (var step in pikes) Assert.AreEqual(2, step.Count);
            Assert.AreEqual(90, Math.Abs(Turn(pikes[0][0].Direction, pikes[1][0].Direction)), 0.5f, "from two sides");
            for (int i = 0; i < 2; i++)
                for (int file = 0; file < 2; file++)
                {
                    Assert.Less((pikes[i][file].Position - pikes[i + 2][file].Position).Length, 0.05f, "where they stood");
                    Assert.Greater(Vec2.Dot(pikes[i][file].Direction, pikes[i + 2][file].Direction), 0.999f);
                    Assert.Greater(pikes[i + 2][file].Size, pikes[i][file].Size + 5);
                }
            var corner = prey + pikes[0][0].Direction * 4.2f + pikes[1][0].Direction * 4.2f;
            Assert.IsFalse(pikes.Any(step => step.Any(h => In(h, corner))), "the way out of the pikes");
            Assert.IsTrue(Steps(marks, "trap").Single().Any(h => In(h, corner)));
            Assert.IsFalse(Steps(marks, "trap").Single().Any(h => In(h, prey)), "and then back");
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

        // The horse is one column that never halts: each beat begins where the last ended and the bends go both ways. The
        // volley of bands Kyle's echo copies stays bands.
        [Test]
        public void TheHorseRunOneBendingColumnAndTheBandsStayBands([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var general = Bosses.Staged.Find("mad_general");
            Assert.AreEqual(AttackShape.Bands, general.Attacks.Single(a => a.Id == "meteors").Shape);
            var world = Camp(out var boss, out _, 2, seed);
            var marks = Strike(world, boss, "ghost_cavalry", 12);
            foreach (string kind in new[] { "ride", "back" })
            {
                var column = Steps(marks, kind).Select(step => step.Single()).ToList();
                Assert.GreaterOrEqual(column.Count, 4, kind);
                var turns = new List<float>();
                for (int i = 1; i < column.Count; i++)
                {
                    var end = column[i - 1].Position + column[i - 1].Direction * column[i - 1].Size;
                    Assert.Less((end - column[i].Position).Length, 1.7f, $"{kind} {i}: no break in it");
                    turns.Add(Turn(column[i - 1].Direction, column[i].Direction));
                }
                Assert.IsTrue(turns.Any(t => t > 5) && turns.Any(t => t < -5), $"{kind}: bends both ways {string.Join(" ", turns)}");
                Assert.Less(turns.Max(Math.Abs), 60, "round, not a zigzag");
            }
        }

        // Every spot of his gorge one can stand on.
        static IEnumerable<Vec2> Floor(Boss boss)
        {
            for (float x = -18; x <= 18; x += 0.5f)
                for (float y = -18; y <= 18; y += 0.5f)
                    if (boss.Arena.Holds(boss.Home + new Vec2(x, y), 0.5f)) yield return boss.Home + new Vec2(x, y);
        }

        // The cavalry's last ranks (Docs/BossUltimate.md): the whole field is ridden down but the file where a horse runs with
        // nobody on it, and at the next rank that is the file beside it.
        [Test]
        public void WhereTheRiderlessHorseRunsNobodyIsStruck([Values(2, 3)] int phase, [Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out _, phase, seed);
            var marks = Strike(world, boss, "ghost_cavalry", 14);
            var ranks = Steps(marks, "rank", "wheel");
            Assert.AreEqual(phase == 2 ? 4 : 6, ranks.Count);
            var free = new List<List<float>>();
            Vec2 way = ranks[0][0].Direction;
            for (int i = 0; i < ranks.Count; i++)
            {
                string which = $"rank {i}";
                var on = ranks[i][0].Direction;
                Assert.IsTrue(ranks[i].All(h => Vec2.Dot(h.Direction, on) > 0.99f), $"{which}: all one way");
                bool turned = Math.Abs(Vec2.Dot(on, way)) < 0.5f;
                if (turned) (way, free) = (on, new List<List<float>>());
                var over = new Vec2(-way.Y, way.X);
                int spots = 0, safe = 0;
                var files = new List<float>();
                for (float a = -11; a <= 11; a += 0.25f)
                {
                    var spot = boss.Home + over * a;
                    spots++;
                    if (ranks[i].Any(h => In(h, spot))) continue;
                    safe++;
                    files.Add(a);
                }
                Assert.IsNotEmpty(files, $"{which}: somewhere to go");
                Assert.Less(safe, spots * 0.4f, $"{which}: and not much");
                // The gorge is longer than his reach: at its far ends a file is what it is beside him.
                foreach (var spot in Floor(boss))
                {
                    var beside = boss.Home + over * Vec2.Dot(spot - boss.Home, over);
                    Assert.AreEqual(ranks[i].Any(h => In(h, beside)), ranks[i].Any(h => In(h, spot)), $"{which}: from end to end, {spot.X - boss.Home.X} {spot.Y - boss.Home.Y}");
                }
                // One file over: what was free a rank ago is ridden down now, and what is free now is beside it.
                if (free.Count > 0)
                {
                    var before = free[free.Count - 1];
                    Assert.Less(files.Count(a => before.Any(b => Math.Abs(a - b) < 0.1f)), 4, $"{which}: not the same file again");
                    Assert.IsTrue(files.Any(a => before.Any(b => Math.Abs(a - b) < 0.6f)), $"{which}: the next one");
                    Assert.Less(Vec2.Dot(on, ranks[i - 1][0].Direction), -0.9f, $"{which}: back the way the last came");
                }
                free.Add(files);
            }
        }

        // The volley: he points at a squad and its arrows fall far off, so the ground at its feet is left. Of two at once the
        // corner between them, and then a corner beside that.
        [Test]
        public void OnlyAtTheFeetOfThoseHePointsAtDoNoArrowsFall([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Camp(out var boss, out _, 3, seed);
            var volleys = Strike(world, boss, "meteors", 12).Where(m => m.Beat != null && m.Beat.StartsWith("aim")).GroupBy(m => m.Beat).Select(g => g.Select(m => m.Hazard).ToList()).ToList();
            Assert.AreEqual(3, volleys.Count);
            Assert.AreEqual(new[] { 2, 4, 4 }, volleys.Select(v => v.Count).ToArray(), "two marks a squad: before it and at its back");
            var left = new List<List<Vec2>>();
            foreach (var volley in volleys)
            {
                var spots = new List<Vec2>();
                int all = 0;
                foreach (var spot in Floor(boss))
                {
                    all++;
                    if (!volley.Any(h => In(h, spot))) spots.Add(spot);
                }
                Assert.IsNotEmpty(spots);
                // Nothing is left but the ground at their feet, not even at the far ends of the gorge.
                foreach (var squad in volley)
                    Assert.LessOrEqual(spots.Max(s => Vec2.Dot(s, squad.Direction)) - spots.Min(s => Vec2.Dot(s, squad.Direction)), 4.7f, "a squad's own ground");
                Assert.Less(spots.Count, all * (left.Count == 0 ? 0.3f : 0.12f));
                left.Add(spots);
            }
            Assert.IsFalse(left[2].Any(spot => left[1].Contains(spot)), "the last corner is another");
        }

        // Every warning of a finisher is as long as the frame asks, and what it adds is of no smaller share than its first half.
        [Test]
        public void ItsFinishersAreToldOfAndItFallsWhenNobodyDoes()
        {
            var general = Bosses.Staged.Find("mad_general");
            foreach (var (id, down) in new[] { ("ghost_cavalry", 3f), ("meteors", 5f) })
            {
                var attack = general.Attacks.Single(a => a.Id == id);
                Assert.IsTrue(attack.Beats.All(b => b.Tell >= 0.8f), id);
                var rule = World.UltimateOf("mad_general", id);
                Assert.IsNotNull(rule, id);
                Assert.AreEqual(down, rule.DownSeconds, id);
                Assert.IsTrue(attack.Beats.Any(b => b.Id == rule.Last), id);
                Assert.IsTrue(rule.Anew.All(beat => attack.Beats.Any(b => b.Id == beat)), id);
            }
        }

        // Out of all of it, he is down for so long; under one of its marks, he is not.
        [TestCase("ghost_cavalry", 2, null, 3f)]
        [TestCase("ghost_cavalry", 3, null, 3f)]
        [TestCase("ghost_cavalry", 2, "rank4", 0f)]
        [TestCase("meteors", 3, null, 5f)]
        [TestCase("meteors", 3, "aimc", 0f)]
        public void WithNobodyCaughtItIsHeThatFalls(string id, int phase, string by, float seconds)
        {
            var world = Camp(out var boss, out var player, phase, 5);
            var attack = boss.Definition.Attacks.Single(a => a.Id == id);
            var floor = Enumerable.Range(0, 1600).Select(n => boss.Home + new Vec2(n % 40 / 2f - 9.75f, n / 40 / 2f - 9.75f)).Where(spot => boss.Arena.Holds(spot, 1)).ToList();
            int down = 0;
            Assert.IsTrue(world.ForceAttack(boss, id));
            for (int i = 0; i < World.Ticks(20); i++)
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(2));
                if (boss.State == BossState.Stun) down++;
                var mark = by == null ? null : world.Hazards.FirstOrDefault(h => h.Source == boss.Id && h.Beat > 0 && attack.BeatAt(h.Beat)?.Id == by && floor.Any(spot => h.Contains(spot, 0)));
                var soon = world.Hazards.Where(h => h.Source == boss.Id && h.ResolveTick - world.Tick <= World.Ticks(0.25f)).ToList();
                bool Clear(Vec2 spot) => soon.All(h => !h.Contains(spot, World.PlayerRadius + 0.1f));
                if (mark != null) player.Position = floor.First(spot => mark.Contains(spot, 0));
                else if (!Clear(player.Position)) player.Position = floor.First(Clear);
                player.HolyShield = 0;
                player.Health = 1000000;
                world.Step();
                world.TakeEvents();
            }
            Assert.AreEqual(World.Ticks(seconds), down, 2);
        }
    }
}

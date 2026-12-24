using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The black knight's broken floor (Docs/BossRemake.md 4.1, World.BlackKnight.cs): his hammer leaves the floor split,
    // the split turns aside, runs on to the wall and stays for the whole fight. His next attack runs along those still
    // glowing, the stones beside the new ones come up as on a chessboard, and some stay standing until they fall over.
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

        static bool Struck(IEnumerable<World.DeviceSpot> spots, float wide, Vec2 at) => spots.Any(s =>
        {
            var to = at - s.At;
            float far = Vec2.Dot(to, s.Way);
            return far > 0.01f && far < s.Size - 0.01f && MathF.Abs(to.X * s.Way.Y - to.Y * s.Way.X) < (s.Width > 0 ? s.Width : wide) / 2 - 0.01f;
        });

        static BossBeat Beat(Boss boss, string id) => boss.Attack.Beats.First(b => b.Id == id && b.InPhase(boss.Phase));

        [Test]
        public void TheNextHammerRunsAlongEverySplitTheLastOneLeft()
        {
            var world = Hall(out var boss, out _);
            Strike(world, boss, "smash", 6);
            var left = Floor(boss).Cracks.Where(c => !c.Dark).ToList();
            Assert.AreEqual(2, left.Count, "torn open and still there, glowing");
            var ways = new HashSet<int>();
            int rides = 0;
            Strike(world, boss, "smash", 6, () =>
            {
                foreach (var h in world.Hazards.Where(h => IdOf(boss, h) == "ride" && ways.Add(h.Id)))
                {
                    rides++;
                    Assert.IsTrue(left.Any(c => Vec2.Dot(c.Way, h.Direction) > 0.999f || Vec2.Dot(c.Bent, h.Direction) > 0.999f), "along one of them");
                }
            });
            Assert.AreEqual(4, rides, "to the turn of each and on from it");
            Assert.IsTrue(left.All(c => c.Dark), "and they have gone dark");
            Assert.AreEqual(2, Floor(boss).Cracks.Count(c => !c.Dark), "his new ones glow");
            Assert.IsTrue(boss.Floor.Within(_ => true).Any(t => boss.Floor.At(TileMap.Center(t.X, t.Y)) == BossFloor.Riven), "they stay on the floor");
        }

        [Test]
        public void WithNoSplitLeftTheFloorBreaksUnderHisHammer()
        {
            var world = Hall(out var boss, out _);
            Assert.IsTrue(world.ForceAttack(boss, "bash"));
            Assert.AreEqual(2, Floor(boss).Cracks.Count);
            Assert.AreEqual(0, Vec2.Dot(Floor(boss).Cracks[0].Way, boss.Facing), 0.01, "to either side of him");
            Assert.AreEqual(-1, Vec2.Dot(Floor(boss).Cracks[0].Way, Floor(boss).Cracks[1].Way), 0.01);
        }

        [Test]
        public void ASplitTurnsAsideWhereTheBlowEndedAndRunsOnByItself()
        {
            var world = Hall(out var boss, out var player);
            // Along the hall, which is far longer than it is wide.
            player.Position = boss.Home + new Vec2(0, -4);
            Run(world, 0.1f);
            Strike(world, boss, "smash", 1.6f);
            var fresh = Floor(boss).Cracks.Skip(2).ToList();
            Assert.AreEqual(2, fresh.Count, "before him and behind");
            var crack = fresh[0];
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
        public void TheStonesBesideASplitComeUpByTurnsAndOnTheSplitOneStandsSafe()
        {
            var world = Hall(out var boss, out _);
            Strike(world, boss, "smash", 1.6f);
            var crack = Floor(boss).Cracks[2];
            var lip = Beat(boss, "lip");
            IReadOnlyList<World.DeviceSpot> first = Floor(boss).Spots(lip, 0, null), then = Floor(boss).Spots(lip, 1, null);
            var side = new Vec2(-crack.Way.Y, crack.Way.X);
            // Short of the turn, where the squares of the two legs lean into each other.
            for (float d = 1; d < 3.5f; d += 0.5f)
            {
                var on = crack.At + crack.Way * d;
                Assert.IsFalse(Struck(first, 0, on) || Struck(then, 0, on), "on it");
                foreach (var at in new[] { on + side * 2, on - side * 2 })
                    Assert.IsFalse(Struck(first, 0, at) && Struck(then, 0, at), "never the same stone twice");
            }
            var stone = crack.At + crack.Way * 1.8f;
            Assert.AreNotEqual(Struck(first, 0, stone + side * 2), Struck(first, 0, stone - side * 2), "one side and then the other");
            Assert.AreNotEqual(Struck(first, 0, stone + side * 2), Struck(then, 0, stone + side * 2));
        }

        [Test]
        public void TheFlagstonesBetweenTheSplitsComeUpAsOnAChessboard()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            var runs = new Dictionary<long, List<Vec2>>();
            var seen = new HashSet<int>();
            Strike(world, boss, "fissure", 9, () =>
            {
                foreach (var h in world.Hazards.Where(h => IdOf(boss, h) == "slab" && seen.Add(h.Id)))
                {
                    if (!runs.ContainsKey(world.Tick)) runs[world.Tick] = new List<Vec2>();
                    runs[world.Tick].Add(h.Position + h.Direction * h.Size / 2);
                }
            });
            Assert.AreEqual(2, runs.Count, "one colour and then the other");
            var turns = runs.OrderBy(r => r.Key).Select(r => r.Value).ToList();
            Assert.AreEqual(turns[0].Count, turns[1].Count);
            foreach (var one in turns[0])
                foreach (var other in turns[1])
                    Assert.Greater(Vec2.Distance(one, other), 2, "never one that has come up already");
        }

        [Test]
        public void HisSplitsStayForTheWholeFightAndLeaveWithIt()
        {
            var world = Hall(out var boss, out _);
            Strike(world, boss, "smash", 6);
            Run(world, 0.1f);
            int left = Floor(boss).Cracks.Count;
            boss.StateTicks = World.Ticks(90);
            Run(world, 60);
            Assert.AreEqual(left, Floor(boss).Cracks.Count, "nothing closes them");
            Assert.Greater(boss.Floor.Spoilt, 0);
            Floor(boss).Forget();
            Assert.IsEmpty(Floor(boss).Cracks);
        }

        [Test]
        public void HeNeverHoldsMoreSplitsThanTheRoomCanShow()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 3;
            foreach (var attack in new[] { "fissure", "quake", "fissure", "judgement", "crimson", "smash", "azure" })
                Strike(world, boss, attack, 9, () =>
                {
                    // Those he found and those he makes; what is dark is only drawn.
                    Assert.LessOrEqual(Floor(boss).Cracks.Count(c => !c.Dark), 2 * World.MostCracks);
                    Assert.LessOrEqual(Floor(boss).Cracks.Count(c => c.Dark), World.MostRiven);
                });
        }

        // The marks his splits make are as many as the splits, which the sheet does not tell (BossBeatsTests has it for the
        // rest): never more at once than a snapshot takes, with as many splits left over as there may be and four fighters.
        [Test]
        public void HisMarksFitTheSnapshotWithTheFloorFullOfSplits([Values(1, 2, 3)] int phase)
        {
            var wrong = new List<string>();
            var world = Hall(out var boss, out _);
            for (int i = 0; i < 3; i++)
            {
                var other = world.AddPlayer("b" + i, Gear.Wearing("copper_sword"));
                other.JourneyStep = 1000;
                other.Position = boss.Home + new Vec2(-3, 3 * (i - 1));
            }
            boss.Phase = phase;
            foreach (var attack in boss.Definition.Attacks.Where(a => a.InPhase(phase)))
            {
                Floor(boss)?.Forget();
                Strike(world, boss, phase == 1 ? "smash" : "quake", 7);
                int most = 0;
                string with = "";
                Strike(world, boss, attack.Id, 9, () =>
                {
                    var now = world.Hazards.Where(h => h.Source == boss.Id).ToList();
                    if (now.Count <= most) return;
                    most = now.Count;
                    with = string.Join(" ", now.GroupBy(h => IdOf(boss, h)).Select(g => $"{g.Key}{g.Count()}"));
                });
                if (most > new HostConfig().MaxHazardsPerSnapshot) wrong.Add($"{attack.Id} {most}: {with}");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [Test]
        public void HisStampLeavesStonesStandingAndTheyFallOver()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 2;
            int most = 0, falls = 0;
            var seen = new HashSet<int>();
            Strike(world, boss, "quake", 7, () =>
            {
                most = Math.Max(most, world.Props.Count(p => p.Kind == PropKind.Slab));
                foreach (var h in world.Hazards.Where(h => IdOf(boss, h) == "topple" && seen.Add(h.Id))) falls++;
            });
            Assert.Greater(most, 3, "beside the two splits nearest to whoever he is after");
            Assert.AreEqual(most, falls, "every one of them");
            Assert.AreEqual(0, world.Props.Count(p => p.Kind == PropKind.Slab), "none is left when they have fallen");
        }

        [Test]
        public void AStoneBrokenInTimeLeavesAGapWhereItWouldHaveFallen()
        {
            var world = Hall(out var boss, out _);
            boss.Phase = 2;
            BossProp broken = null;
            int before = 0, after = -1;
            Strike(world, boss, "quake", 7, () =>
            {
                var falls = world.Hazards.Where(h => IdOf(boss, h) == "topple").ToList();
                if (broken != null && after < 0) after = falls.Count;
                if (broken != null || falls.Count == 0) return;
                before = falls.Count;
                broken = world.Props.First(p => p.Kind == PropKind.Slab && Vec2.Distance(p.Position, falls[0].Position) < 0.1f);
                world.ForceBreak(broken);
            });
            Assert.IsNotNull(broken);
            Assert.AreEqual(before - 1, after);
        }

        [Test]
        public void HisRunSplitsTheFloorBehindHim()
        {
            var world = Hall(out var boss, out _);
            var plates = new HashSet<int>();
            Strike(world, boss, "bash", 6, () =>
            {
                foreach (var h in world.Hazards)
                    if (IdOf(boss, h) == "plate") plates.Add(h.Id);
            });
            Assert.AreEqual(16, plates.Count, "the floor round him, half and half");
            Assert.AreEqual(1, Floor(boss).Cracks.Count(c => !c.Dark), "one split for the next blow to run along");
        }

        // ---- His two finishers (World.BlackKnight.Ultimates.cs, Docs/BossUltimate.md) ----

        // Stands as near to a place as he may, and clear of whatever is about to land: never struck.
        static void Stand(World world, Boss boss, Player player, Vec2 near)
        {
            var soon = world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.ResolveTick - world.Tick <= 3).ToList();
            float best = float.MaxValue;
            var at = near;
            for (float x = -7; x <= 7; x += 0.5f)
                for (float y = -15; y <= 15; y += 0.5f)
                {
                    var spot = boss.Home + new Vec2(x, y);
                    if (!boss.Arena.Holds(spot, -0.6f) || soon.Any(h => world.StrikesAt(h, spot))) continue;
                    if (Vec2.Distance(spot, near) >= best) continue;
                    (best, at) = (Vec2.Distance(spot, near), spot);
                }
            player.Position = at;
        }

        // The leap from start to end, led to three knots by where he stands: true once the knight has gone down under it.
        static bool Led(World world, Boss boss, Player player, params int[] knots)
        {
            boss.Phase = 2;
            bool down = false;
            var floor = Floor(boss);
            player.Position = floor.Knot(knots[0]) + new Vec2(0.4f, 0);
            Strike(world, boss, "leap", 7.5f, () =>
            {
                if (boss.State == BossState.Stun) down = true;
                if (boss.Score != null) Stand(world, boss, player, floor.Knot(knots[Math.Min(floor.Led.Count, 2)]));
            });
            CollectionAssert.AreEqual(knots, floor.Led, "led where he was wanted");
            return down;
        }

        [Test]
        public void ThreeLeapsLedApartBringHimDownAndLedBackTheyDoNot()
        {
            Assert.IsTrue(Led(Hall(out var boss, out var player), boss, player, 1, 3, 0), "apart");
            Assert.IsFalse(Led(Hall(out boss, out player), boss, player, 2, 3, 2), "the first again");
        }

        [Test]
        public void HeComesDownOnTheKnotNearestToWhomHeIsAfterAndNeverTwiceRunning()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 2;
            var landed = new List<Vec2>();
            int down = 0;
            var floor = Floor(boss);
            player.Position = floor.Knot(4);
            Strike(world, boss, "leap", 7, () =>
            {
                var knots = world.Hazards.Where(h => h.Source == boss.Id && (IdOf(boss, h) ?? "").StartsWith("knot")).ToList();
                if (knots.Count == 0 && down > 0) landed.Add(boss.Position);
                down = knots.Count;
            });
            Assert.AreEqual(3, floor.Led.Count);
            Assert.AreEqual(4, floor.Led[0], "nearest");
            for (int i = 0; i < landed.Count; i++)
                Assert.Less(Vec2.Distance(landed[i], floor.Knot(floor.Led[i])), 1.2f, $"leap {i + 1}");
            Assert.AreEqual(3, landed.Count);
            Assert.AreNotEqual(floor.Led[0], floor.Led[1]);
            Assert.AreNotEqual(floor.Led[1], floor.Led[2]);
        }

        [Test]
        public void TheGroundFallsAwayUnderEveryKnotHeWasLedToAndStaysSplitThere()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 2;
            var fallen = new HashSet<Vec2>();
            int most = 0;
            Strike(world, boss, "leap", 7.5f, () =>
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && IdOf(boss, h) == "fall")) fallen.Add(h.Position);
            });
            var floor = Floor(boss);
            // And once more outside the way in, where the fight still goes on.
            CollectionAssert.AreEquivalent(floor.Led.Distinct().Select(floor.Knot), fallen.Where(at => boss.Arena.Holds(at, 0)));
            Assert.AreEqual(1, fallen.Count(at => !boss.Arena.Holds(at, 0)), "the way in");
            Assert.LessOrEqual(most, 16, "marks at once");
            Assert.AreEqual(2 * floor.Led.Distinct().Count(), floor.Cracks.Count(c => !c.Dark), "his next blow has them to run along");
        }

        [Test]
        public void ThePlatesTurnOverByPairsAndTheHammerSparesOnlyWhatWasJustTurned()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 3;
            player.Position = boss.Home + new Vec2(0, -4);
            var (along, far, wide) = World.KnightHall(boss);
            var aside = new Vec2(-along.Y, along.X);
            // The middles of the six plates.
            var plates = (from row in new[] { -1, 0, 1 } from side in new[] { -1, 1 } select boss.Home + along * (row * 2 * far / 3) + aside * (side * wide / 2)).ToArray();
            var spared = new Dictionary<string, HashSet<int>>();
            var hammer = new List<Hazard>();
            int most = 0;
            Strike(world, boss, "judgement", 9, () =>
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                foreach (var beat in world.Hazards.Where(h => h.Source == boss.Id).GroupBy(h => IdOf(boss, h)).Where(g => g.Key != null && (g.Key.StartsWith("turn") || g.Key == "hammer")))
                {
                    if (!spared.ContainsKey(beat.Key)) spared[beat.Key] = new HashSet<int>(Enumerable.Range(0, 6).Where(i => !beat.Any(h => world.StrikesAt(h, plates[i]))));
                    if (beat.Key == "hammer" && hammer.Count == 0) hammer.AddRange(beat);
                }
            });
            Assert.LessOrEqual(most, 16, "marks at once");
            Assert.AreEqual(2, spared["turn1"].Count, "a pair");
            Assert.AreEqual(2, spared["turn2"].Count, "and the other");
            Assert.AreEqual(1, spared["turn3"].Count, "and one");
            CollectionAssert.IsEmpty(spared["turn1"].Intersect(spared["turn2"]), "what was spared turns next");
            // Whatever is spared lies across from what is not, or over the middle from the other.
            int last = spared["turn3"].Single();
            Assert.IsTrue(last == 2 || last == 3, "one of the middle two");
            var across = plates[5 - last] + aside * ((last == 2 ? 1 : -1) * wide * 0.3f);
            Assert.IsFalse(hammer.Any(h => world.StrikesAt(h, across)), "by the wall across from it he lives");
            Assert.IsTrue(hammer.Any(h => world.StrikesAt(h, plates[last])), "where he was safe the hammer comes");
            foreach (int other in new[] { 0, 1, 4, 5 }) Assert.IsTrue(hammer.Any(h => world.StrikesAt(h, plates[other])), $"plate {other}");
        }

        [Test]
        public void TheJudgementWalkedThroughBringsHimDownForLonger()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 3;
            int down = 0;
            Strike(world, boss, "judgement", 9, () =>
            {
                if (boss.State == BossState.Stun) down = Math.Max(down, boss.StateTicks);
                if (boss.Score != null) Stand(world, boss, player, player.Position);
            });
            Assert.Greater(down, World.Ticks(World.KnightLeapDown));
            Assert.LessOrEqual(down, World.Ticks(World.KnightDoomDown));
        }

        // Every half tile a body may stand on and still be in the fight: the hall, and what of the way in counts with it.
        static List<Vec2> Ground(World world, Boss boss)
        {
            var spots = new List<Vec2>();
            var seen = new HashSet<(int, int)> { (0, 4) };
            var next = new Queue<(int X, int Y)>(seen);
            while (next.Count > 0)
            {
                var (x, y) = next.Dequeue();
                var at = boss.Home + new Vec2(x * 0.5f, y * 0.5f);
                if (!boss.Arena.Holds(at, 6) || Collision.Overlaps(world.Map, at, World.PlayerRadius)) continue;
                spots.Add(at);
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (seen.Add((x + dx, y + dy))) next.Enqueue((x + dx, y + dy));
            }
            return spots;
        }

        [Test]
        public void NowhereInTheHallNorOutsideItsDoorIsSparedTheHammerButTheHalfPlate()
        {
            var sides = new HashSet<int>();
            for (int run = 0; run < 6; run++)
            {
                var world = Hall(out var boss, out var player);
                boss.Phase = 3;
                Run(world, 0.1f * run);
                var (along, far, wide) = World.KnightHall(boss);
                var aside = new Vec2(-along.Y, along.X);
                var ground = Ground(world, boss);
                Assert.Greater(ground.Count(s => !boss.Arena.Holds(s, 0)), 100, "the way in is there to stand in");
                var hammer = new List<Hazard>();
                Strike(world, boss, "judgement", 9, () => { if (hammer.Count == 0) hammer.AddRange(world.Hazards.Where(h => h.Source == boss.Id && IdOf(boss, h) == "hammer")); });
                var spared = ground.Where(s => !hammer.Any(h => world.StrikesAt(h, s))).Select(s => s - boss.Home).ToList();
                CollectionAssert.IsNotEmpty(spared);
                int side = Vec2.Dot(spared[0], aside) > 0 ? 1 : -1;
                sides.Add(side);
                foreach (var at in spared)
                {
                    Assert.LessOrEqual(MathF.Abs(Vec2.Dot(at, along)), far / 3 + 0.01f, $"{at}: past the plate");
                    Assert.GreaterOrEqual(Vec2.Dot(at, aside) * side, wide / 2 - 0.01f, $"{at}: not by the wall");
                }
            }
            Assert.AreEqual(2, sides.Count, "either side");
        }

        [Test]
        public void StandingStillAnywhereTheLeapFindsWhoeverItIsAfterAndTheDoorIsNoWayOut()
        {
            var first = Hall(out var there, out _);
            var ground = Ground(first, there);
            var way = ground.Where(s => !there.Arena.Holds(s, 0)).ToList();
            foreach (var stand in ground.Where((_, i) => i % 23 == 0))
            {
                var world = Hall(out var boss, out var player);
                boss.Phase = 2;
                player.Position = stand;
                bool struck = false;
                var spared = new HashSet<Vec2>(way);
                Strike(world, boss, "leap", 7.5f, () =>
                {
                    player.Position = stand;
                    foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.ResolveTick - world.Tick <= 1))
                    {
                        struck |= world.StrikesAt(h, stand);
                        if (IdOf(boss, h) == "fall") spared.RemoveWhere(s => world.StrikesAt(h, s));
                    }
                });
                Assert.IsTrue(struck, $"{stand - boss.Home}");
                CollectionAssert.IsEmpty(spared, "outside the door the ground goes too");
            }
        }

        [Test]
        public void CutShortHisFinisherLeavesNothingInTheAir()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 3;
            Strike(world, boss, "judgement", 0.6f);
            boss.Attack = null;
            boss.Score = null;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(5);
            var at = boss.Position;
            Run(world, 1);
            Assert.Less(Vec2.Distance(at, boss.Position), 1.5f);
        }
    }
}

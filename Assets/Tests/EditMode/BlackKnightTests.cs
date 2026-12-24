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

        [Test]
        public void HisLeapComesDownWhereTheSplitsMeet()
        {
            var world = Hall(out var boss, out var player);
            boss.Phase = 2;
            Floor(boss).Cracks.Clear();
            var meet = player.Position + new Vec2(2, 1.5f);
            foreach (var way in new[] { new Vec2(1, 0), new Vec2(0, 1) })
                Floor(boss).Cracks.Add(new World.KnightCrack { At = meet - way * 3, Way = way, Length = 6, Elbow = meet + way * 3, Bent = way, Rest = 5, Since = world.Tick });
            Vec2? mark = null, landed = null;
            Strike(world, boss, "leap", 2.5f, () =>
            {
                var circle = world.Hazards.FirstOrDefault(h => h.Source == boss.Id && h.Beat == 0 && h.Shape == HazardShape.Circle);
                if (circle != null) mark = circle.Position;
                if (mark != null && circle == null) landed ??= boss.Position;
            });
            Assert.IsNotNull(mark, "mark");
            Assert.Less(Vec2.Distance(mark.Value, meet), 1, "marked there from the first");
            Assert.IsNotNull(landed);
            Assert.Less(Vec2.Distance(landed.Value, meet), 1.2f);
        }
    }
}

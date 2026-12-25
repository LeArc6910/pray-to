using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Its two finishers (Docs/BossUltimate.md, World.CaveWarden.Ultimates.cs).
    public partial class CaveWardenTests
    {
        // The hall it has in the game, with its columns, its stubs of wall and the way in.
        static World Ruin(int phase, out Boss boss, out Player player, ulong seed)
        {
            var definition = Bosses.Staged.Find("cave_warden");
            var map = WorldGenerator.ArenaSample(definition.Arena.Kind, definition.Arena.Shape, seed, out var shape);
            var world = new World(map, TileMap.Center(map.Width / 2, 2), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            boss = world.PlaceBoss(definition, shape);
            player = world.AddPlayer("a", null);
            player.Position = boss.Home + new Vec2(0, -4);
            world.WakeNow(boss);
            Run(world, 0.2f, Quiet(boss));
            while (boss.State == BossState.Roar) Run(world, 0.1f);
            boss.Phase = phase;
            Quiet(boss)();
            return world;
        }

        // Every half tile a body may stand on and still be in the fight: its hall, and what of the way in counts with it.
        static List<Vec2> Ground(World world, Boss boss)
        {
            var spots = new List<Vec2>();
            var seen = new HashSet<(int, int)> { (0, -8) };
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

        static string BeatOf(Boss boss, Hazard hazard) => 
            hazard.Cause > 0 && hazard.Beat > 0 ? boss.Definition.Attacks[hazard.Cause - 1].BeatAt(hazard.Beat)?.Id ?? "" : "";

        static IEnumerable<Hazard> Landing(World world, Boss boss, string beat) =>
            world.Hazards.Where(h => h.Source == boss.Id && h.Beat > 0 && h.ResolveTick - world.Tick == 1 && BeatOf(boss, h).StartsWith(beat));

        // One who sees it all coming: up on the nearest that lies whenever the floor is about to shake, and off whatever else
        // is about to land.
        static void Dodge(World world, Boss boss, Player player, List<Vec2> ground)
        {
            var falling = world.Hazards.Where(h => h.Damage > 0 && h.ResolveTick - world.Tick <= 1).ToList();
            if (falling.Count == 0 || !falling.Any(h => world.StrikesAt(h, player.Position))) return;
            foreach (var spot in ground.OrderBy(s => Vec2.Distance(s, player.Position)))
                if (falling.All(h => !world.StrikesAt(h, spot)))
                {
                    player.Position = spot;
                    return;
                }
        }

        // The blows of its finisher that hurt someone, told by their beat.
        static List<string> Hurts(World world, Boss boss, Player player, string attack, float seconds, Action each)
        {
            var hurts = new List<string>();
            var landing = new List<string>();
            Strike(world, boss, attack, seconds, () =>
            {
                if (player.Health < 100000) hurts.AddRange(landing);
                each();
                landing = Landing(world, boss, "").Where(h => world.StrikesAt(h, player.Position)).Select(h => BeatOf(boss, h)).ToList();
            });
            return hurts;
        }

        // Standing still is no way out of either: in a corner, behind a stub of wall, in the doorway or in the room before it.
        // The pillars lie elsewhere each time, and the one that is stood on breaks.
        [Test]
        public void NowhereInTheFightIsOutOfReachOfItsFinishers([Values("rockfall", "core_burst")] string attack, [Values(2ul, 7ul, 11ul)] ulong seed)
        {
            var bare = Ruin(3, out var stage, out _, seed);
            var ground = Ground(bare, stage);
            Assert.Greater(ground.Count(s => !stage.Arena.Holds(s, 0)), 20, "the way in is there to stand in");
            Assert.Greater(ground.Count, 600, "and the hall is");
            var felt = ground.ToDictionary(s => s, _ => new HashSet<string>());
            Strike(bare, stage, attack, 13, () =>
            {
                foreach (var mark in Landing(bare, stage, ""))
                    foreach (var stand in ground)
                        if (bare.StrikesAt(mark, stand)) felt[stand].Add(BeatOf(stage, mark));
            });
            // What no shaking reached while someone stood elsewhere is stood on in earnest.
            foreach (var stand in ground.Where(s => felt[s].Count(id => id.StartsWith("shatter")) < 3))
            {
                Assert.IsTrue(stage.Arena.Holds(stand, 0), $"{attack} at {stand - stage.Home}: every time in the way in");
                var world = Ruin(3, out var boss, out var player, seed);
                Assert.IsTrue(world.ForceAttack(boss, attack));
                bool hurt = false;
                for (int i = 0; i < World.Ticks(13) && !hurt; i++)
                {
                    player.Position = stand;
                    Run(world, World.TickSeconds);
                    hurt = player.Health < 100000;
                }
                Assert.IsTrue(hurt, $"{attack} at {stand - boss.Home}");
            }
        }

        [Test]
        public void TheTempleLeavesThreeThenTwoThenOneToStandOn([Values(2, 3)] int phase, [Values(1ul, 4ul, 9ul)] ulong seed)
        {
            var world = Ruin(phase, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            var lay = new List<int[]>();
            var under = new List<int>();
            var hurts = Hurts(world, boss, player, "rockfall", 10.8f, () =>
            {
                Dodge(world, boss, player, ground);
                if (!Landing(world, boss, "shatter").Any()) return;
                lay.Add(Fallen(world).Select(p => p.Id).ToArray());
                Assert.IsTrue(world.OnFallen(boss.Id, player.Position), "up on one of them");
                under.Add(Fallen(world).First(p => On(p, player.Position)).Id);
            });
            CollectionAssert.AreEqual(new[] { 3, 2, 1 }, lay.Select(l => l.Length).ToArray());
            CollectionAssert.AreEquivalent(new[] { under[0] }, lay[0].Except(lay[1]), "the one that was stood on breaks");
            CollectionAssert.AreEquivalent(new[] { under[1] }, lay[1].Except(lay[2]));
            Assert.IsEmpty(hurts, "it is not felt up on them");
            Assert.IsEmpty(Fallen(world), "and in the end the last one goes too");
        }

        static bool On(BossProp log, Vec2 at)
        {
            var way = World.FallenWay(log.Order);
            var off = at - log.Position;
            return MathF.Abs(Vec2.Dot(off, way)) <= log.Radius && MathF.Abs(off.X * way.Y - off.Y * way.X) <= World.FallenHalf;
        }

        // Struck by nothing else before it, one who stays on the floor feels it each of the three times.
        [Test]
        public void TheFloorOfTheTempleIsFeltEveryTime()
        {
            var world = Ruin(2, out var boss, out var player, 5);
            var ground = Ground(world, boss).Where(s => !boss.Arena.Holds(s, 0)).ToList();
            var hurts = Hurts(world, boss, player, "rockfall", 10.8f, () =>
                player.Position = ground.OrderByDescending(s => world.Hazards.Where(h => h.Size < 20).Select(h => Vec2.Distance(h.Position, s)).DefaultIfEmpty(0).Min()).First());
            Assert.AreEqual(3, hurts.Count(id => id.StartsWith("shatter")), string.Join(",", hurts));
        }

        // A triangle, a square, one line; each breaks as the core bursts.
        [Test]
        public void TheFenceOfTheCoreIsATriangleThenASquareThenOneLine([Values(1ul, 4ul, 9ul)] ulong seed)
        {
            var world = Ruin(3, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            var lay = new List<int>();
            var sizes = new List<float>();
            var hurts = Hurts(world, boss, player, "core_burst", 12.7f, () =>
            {
                Dodge(world, boss, player, ground);
                foreach (var burst in Landing(world, boss, "shatter"))
                {
                    lay.Add(Fallen(world).Count);
                    sizes.Add(burst.Size);
                }
                Assert.IsFalse(world.Hazards.Any(h => BeatOf(boss, h) == "fall_key"), "left alone, the cracked ones never go over");
            });
            CollectionAssert.AreEqual(new[] { 3, 4, 2 }, lay.ToArray());
            Assert.IsEmpty(hurts);
            Assert.IsTrue(sizes.All(size => size > 20), "and the core bursts from wall to wall");
        }

        // Struck until it breaks, it goes over onto the core and cools it: that burst stays about the warden's feet, and one
        // broken cools that one burst, not the rest.
        [Test]
        public void ACrackedPillarBrokenFallsOnTheCoreAndCoolsIt([Values(1, 3)] int broken, [Values(1ul, 4ul, 9ul)] ulong seed)
        {
            var world = Ruin(3, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            var keys = new List<int>();
            var falls = new HashSet<int>();
            var sizes = new List<float>();
            var hurts = Hurts(world, boss, player, "core_burst", 12.7f, () =>
            {
                Dodge(world, boss, player, ground);
                var key = Pillars(world).FirstOrDefault(p => p.Lit && p.Health > 0);
                if (key != null && !keys.Contains(key.Id) && keys.Count < broken)
                {
                    keys.Add(key.Id);
                    Assert.Less(key.MaxHealth, boss.MaxHealth * 0.05f, "a few blows");
                    world.ForceBreak(key);
                }
                foreach (var fall in world.Hazards.Where(h => BeatOf(boss, h) == "fall_key" && falls.Add(h.Id)))
                    Assert.Greater(Apart(fall.Direction, boss.Home - fall.Position), 0.99f, "onto the core");
                foreach (var burst in Landing(world, boss, "shatter")) sizes.Add(burst.Size);
            });
            Assert.AreEqual(broken, falls.Count);
            Assert.IsEmpty(hurts);
            CollectionAssert.AreEqual(new[] { true, broken > 1, broken > 1 }, sizes.Select(size => size <= World.CooledReach).ToArray());
        }

        [Test]
        public void ItLiesBrokenLongerForTheCoreThanForTheTemple([Values("rockfall", "core_burst")] string attack)
        {
            var world = Ruin(3, out var boss, out var player, 6);
            var ground = Ground(world, boss);
            int down = 0;
            Hurts(world, boss, player, attack, 19, () =>
            {
                Dodge(world, boss, player, ground);
                if (boss.State == BossState.Stun) down++;
            });
            Assert.AreEqual(attack == "rockfall" ? World.TempleBrokenSeconds : World.CoreBrokenSeconds, down * World.TickSeconds, 0.2f);
        }

        // In a fight of its own choosing, with what its other blows left lying: each still has what it needs.
        [Test]
        public void InTheFightItselfTheyHaveTheirPillars([Values(1ul, 2ul, 3ul)] ulong seed)
        {
            var world = Ruin(1, out var boss, out var player, seed);
            var ground = Ground(world, boss);
            var needs = new Dictionary<string, int> { ["shatter_1"] = 3, ["shatter_2"] = 2, ["shatter_3"] = 1, ["shatter_a"] = 3, ["shatter_b"] = 4, ["shatter_c"] = 2 };
            var felt = new HashSet<string>();
            boss.StateTicks = World.Ticks(1);
            int tick = 0;
            Run(world, 150, () =>
            {
                Dodge(world, boss, player, ground);
                if (++tick % World.Ticks(1) == 0 && boss.Health > 20) world.DamageBoss(boss, player.Id, Math.Max(1, (int)(boss.MaxHealth / 130)), false);
                foreach (var burst in Landing(world, boss, "shatter").Where(h => needs.ContainsKey(BeatOf(boss, h))).ToList())
                {
                    string id = BeatOf(boss, burst);
                    felt.Add(id);
                    Assert.AreEqual(needs[id], Fallen(world).Count, id);
                }
            });
            CollectionAssert.AreEquivalent(needs.Keys, felt, "both of them, whole");
        }
    }
}

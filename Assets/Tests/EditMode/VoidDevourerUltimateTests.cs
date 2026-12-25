using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Its two finishers (Docs/BossUltimate.md, World.VoidDevourer.Ultimates.cs).
    public partial class VoidDevourerTests
    {
        // Awake in this phase, with the isle the third takes already fallen or not, and holes from before or none.
        static World Hungry(out Boss boss, out Player player, int phase, ulong seed = 7, int holes = 0)
        {
            var world = Lair(out boss, out player, out _, seed: seed);
            boss.Phase = phase;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            Run(world, World.IsleShake + 1);
            var middle = boss.Home;
            for (int i = 0; i < holes; i++)
            {
                player.Position = middle + Vec2.FromAngle(i * 2.2f + seed) * 3.4f;
                Assert.IsTrue(world.ForceAttack(boss, "swallow"));
                Run(world, 4);
                boss.State = BossState.Recover;
                boss.StateTicks = World.Ticks(60);
            }
            player.Position = middle + new Vec2(0, -1);
            world.TakeEvents();
            return world;
        }

        // Every half tile a body may stand on and still be in the fight, on every isle, bridge and star over a hole.
        static List<Vec2> Ground(World world, Boss boss, float past = 6)
        {
            var spots = new List<Vec2>();
            int far = 60;
            for (int x = -far; x <= far; x++)
                for (int y = -far; y <= far; y++)
                {
                    var at = boss.Home + new Vec2(x * 0.5f, y * 0.5f);
                    if (boss.Arena.Holds(at, past) && !Collision.Overlaps(world.Map, at, World.PlayerRadius) && !world.BadGround(at)) spots.Add(at);
                }
            return spots;
        }

        static string Named(Boss boss, Hazard h) => h.Beat == 0 ? null : boss.Attack?.BeatAt(h.Beat)?.Id;

        static IEnumerable<Hazard> Falling(World world, Boss boss) =>
            world.Hazards.Where(h => h.Source == boss.Id && h.Beat != 0 && h.Damage > 0 && h.ResolveTick - world.Tick <= 1);

        // From the name to the end of the last blow.
        static void Through(World world, Boss boss, string attack, Action each, bool safe = true)
        {
            Assert.IsTrue(world.ForceAttack(boss, attack));
            Run(world, 13, each, safe);
        }

        // Standing still is no way out of either, wherever it is: on the outer isles and the ways to them, at the rim, in
        // the way in; with holes from before or without.
        [Test]
        public void NowhereInTheFightIsOutOfReachOfItsFinishers([Values("star_breath 2", "star_breath 3", "world_swallow 3")] string which, [Values(2ul, 7ul, 11ul)] ulong seed, [Values(0, 2)] int holes)
        {
            string attack = which.Split(' ')[0];
            int phase = which[which.Length - 1] - '0';
            var world = Hungry(out var boss, out _, phase, seed, holes);
            var ground = Ground(world, boss);
            Assert.Greater(ground.Count(s => Vec2.Distance(s, boss.Home) > World.MiddleIsle + 1), 60, "the outer isles are there to stand on");
            var struck = ground.ToDictionary(s => s, _ => new HashSet<int>());
            Through(world, boss, attack, () =>
            {
                foreach (var mark in Falling(world, boss))
                {
                    string id = Named(boss, mark);
                    if (id == null) continue;
                    int act = id.StartsWith("breath") || id.StartsWith("heart") ? id[id.Length - 1] - '0' : id == "flare" || id == "sink" ? 9 :
                        id == "jaw" || id == "gulp" ? 1 : id == "jaw2" || id == "gulp2" ? 2 : id == "jaw3" || id == "gulp3" || id == "eat" ? 3 : 0;
                    if (act == 0) continue;
                    foreach (var stand in ground)
                        if (world.StrikesAt(mark, stand)) struck[stand].Add(act);
                }
            });
            int acts = attack == "star_breath" ? phase + 1 : 3;
            foreach (var stand in ground)
                Assert.AreEqual(acts, struck[stand].Count, $"{attack} at {stand - boss.Home}: every time of it, not {string.Join(",", struck[stand])}");
        }

        // There is always ground to go to, near enough, and no more on the wire than it carries.
        [Test]
        public void ThereIsAlwaysSomewhereToGoAndNoMoreThanSixteenAtOnce([Values("star_breath 2", "star_breath 3", "world_swallow 3")] string which, [Values(1ul, 5ul, 9ul)] ulong seed, [Values(0, 2)] int holes)
        {
            string attack = which.Split(' ')[0];
            var world = Hungry(out var boss, out var player, which[which.Length - 1] - '0', seed, holes);
            int most = 0;
            Through(world, boss, attack, () =>
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                var falling = Falling(world, boss).ToList();
                if (falling.Count == 0) return;
                // Holes may have opened since.
                var free = Ground(world, boss, 0).Where(s => Vec2.Distance(s, boss.Home) < World.MiddleIsle && !falling.Any(h => world.StrikesAt(h, s))).ToList();
                Assert.Greater(free.Count, 0, string.Join(",", falling.Select(h => Named(boss, h))));
                player.Position = free.OrderBy(s => Vec2.Distance(s, player.Position)).First();
            });
            Assert.LessOrEqual(most, 16);
        }

        // It swims round with what it breathes: whoever keeps with its body is never in it.
        [Test]
        public void TheOneEmptySideOfItsBreathIsBesideItsBody([Values(2, 3)] int phase, [Values(1ul, 4ul, 8ul)] ulong seed)
        {
            var world = Hungry(out var boss, out _, phase, seed);
            var turns = new List<(string Act, float Way, float Wide)>();
            Through(world, boss, "star_breath", () =>
            {
                foreach (var mark in Falling(world, boss).Where(h => h.Shape == HazardShape.Cone))
                {
                    var beside = boss.Position - boss.Home;
                    Assert.AreEqual(World.GalaxyOrbit, beside.Length, 1.5f, "over the rim");
                    Assert.IsFalse(world.StrikesAt(mark, boss.Home + beside.Normalized * 4), Named(boss, mark));
                    turns.Add((Named(boss, mark), (mark.Direction * -1).Angle, mark.Width));
                }
            });
            var acts = turns.GroupBy(t => t.Act).ToList();
            Assert.AreEqual(phase, acts.Count);
            float Step(IGrouping<string, (string Act, float Way, float Wide)> act)
            {
                var two = act.Take(2).ToList();
                float off = two[1].Way - two[0].Way;
                return off - MathF.Round(off / (2 * MathF.PI)) * 2 * MathF.PI;
            }
            for (int i = 1; i < acts.Count; i++)
            {
                Assert.Less(Step(acts[i]) * Step(acts[i - 1]), 0, "the other way each time");
                Assert.Greater(acts[i].First().Wide, acts[i - 1].First().Wide, "and wider");
            }
        }

        // The ground its stars went out over is gone, whatever came before the breath.
        [Test]
        public void ItsBreathTakesABiteOutOfTheWayRound([Values(2, 3)] int phase, [Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Hungry(out var boss, out _, phase, seed);
            long from = world.Tick;
            Through(world, boss, "star_breath", null);
            Assert.AreEqual(1, boss.Holes.Count(h => h.Opened > from));
        }

        // What shows the way back in is not up before the way out is over.
        [Test]
        public void TheMiddleIsOnlyShownOnceItHasBurst([Values(2, 3)] int phase)
        {
            var world = Hungry(out var boss, out _, phase);
            Through(world, boss, "star_breath", () =>
            {
                if (world.Hazards.Any(h => h.Source == boss.Id && Named(boss, h) == "sink"))
                    Assert.IsFalse(world.Hazards.Any(h => h.Source == boss.Id && Named(boss, h) == "flare" && h.ResolveTick > world.Tick));
            });
        }

        // Out of the way of it to the end, one brings it down with it; struck, one does not.
        [TestCase("star_breath", 2, World.GalaxyBrokenSeconds)]
        [TestCase("star_breath", 3, World.GalaxyBrokenSeconds)]
        [TestCase("world_swallow", 3, World.JawsBrokenSeconds)]
        public void NobodyStruckBreaksIt(string attack, int phase, float seconds)
        {
            foreach (bool struck in new[] { false, true })
            {
                var world = Hungry(out var boss, out var player, phase);
                int down = 0;
                Assert.IsTrue(world.ForceAttack(boss, attack));
                Run(world, 19, () =>
                {
                    if (boss.State == BossState.Stun) down++;
                    var falling = Falling(world, boss).ToList();
                    if (falling.Count == 0) return;
                    player.Position = struck ? boss.Home + new Vec2(0, -2.5f) : Ground(world, boss, 0).First(s => Vec2.Distance(s, boss.Home) < World.MiddleIsle && !falling.Any(h => world.StrikesAt(h, s)));
                }, false);
                if (struck) Assert.AreEqual(0, down, "struck");
                else Assert.AreEqual(World.Ticks(seconds), down, 2);
            }
        }

        // The place they are fought in is taken for lost thirteen seconds after the name (Client/WorldView.Ultimate.cs).
        [TestCase("star_breath")]
        [TestCase("world_swallow")]
        public void NeitherIsLongerThanItsPlaceStands(string attack)
        {
            var beats = Bosses.Shipped.Find("void_devourer").Attacks.Single(a => a.Id == attack).Beats;
            Assert.LessOrEqual(World.AnnounceSeconds + beats.Max(b => b.At + b.Tell + Math.Max(0, b.Again - 1) * b.Every), 12.9f);
            Assert.GreaterOrEqual(beats.Min(b => b.Tell), 0.8f);
        }
    }
}

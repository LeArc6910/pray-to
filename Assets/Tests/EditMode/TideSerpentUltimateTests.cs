using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Its two finishers (Docs/BossUltimate.md, World.TideSerpent.Ultimates.cs).
    public partial class TideSerpentTests
    {
        // Every half tile a body may stand on and still be in the fight: its hall, and what of the way in counts with it.
        static List<Vec2> Stands(World world, Boss boss)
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

        static IEnumerable<Hazard> Falling(World world, Boss boss) =>
            world.Hazards.Where(h => h.Source == boss.Id && h.Beat != 0 && h.Damage > 0 && h.ResolveTick - world.Tick <= 1);

        // Standing still is no way out of either: at the rim, on an isle, in the doorway or in the room before it. What
        // is thrown at the players themselves does not count.
        [TestCase("tsunami", "sea,sea2,sea3", "well,drain")]
        [TestCase("abyss_roar", "wet,dry", "sea,dry2", "maw,gape", "body,roar,body2,roar2")]
        public void NowhereInTheFightIsOutOfReachOfItsFinishers(string attack, params string[] acts)
        {
            foreach (ulong seed in new[] { 2ul, 7ul, 11ul })
            {
                var world = Hall(out var boss, out _, 3, seed);
                var stands = Stands(world, boss);
                Assert.Greater(stands.Count(s => !boss.Arena.Holds(s, 0)), 30, "the way in is there to stand in");
                Assert.Greater(stands.Count(s => Vec2.Distance(s, boss.Home) > 11 && boss.Arena.Holds(s, 0)), 20, "and the rim is");
                var named = acts.Select(a => a.Split(',')).ToList();
                var struck = stands.ToDictionary(s => s, _ => new HashSet<int>());
                Strike(world, boss, attack, 13, () =>
                {
                    foreach (var mark in Falling(world, boss))
                    {
                        int act = named.FindIndex(a => a.Contains(boss.Attack?.BeatAt(mark.Beat)?.Id));
                        if (act < 0) continue;
                        foreach (var stand in stands)
                            if (world.StrikesAt(mark, stand)) struck[stand].Add(act);
                    }
                });
                // The first waves of a tsunami leave dry what the end of it does not.
                foreach (var stand in stands)
                    for (int act = attack == "tsunami" ? 1 : 0; act < named.Count; act++)
                        Assert.IsTrue(struck[stand].Contains(act), $"{attack}, seed {seed}, at {stand - boss.Home}: not by {acts[act]}");
            }
        }

        // Each wave from a wall of its own, on top of those before it, and all of it gone in the end.
        [Test]
        public void TheTsunamiPilesUpAndThenRunsOut([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Hall(out var boss, out _, 3, seed);
            var tide = Tide(boss);
            var tiles = Ground(boss);
            var dry = new List<int>();
            int waves = 0, most = 0;
            var marks = Strike(world, boss, "tsunami", 13, () =>
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                if (tide.Waves == waves) return;
                waves = tide.Waves;
                dry.Add(tiles.Count(t => !tide.Wet(t)));
                if (waves > 0) Assert.IsFalse(tide.Wet(tide.LastSpot), "its last spot stands dry until the end");
            });
            Assert.LessOrEqual(most, 16, "no more than the wire carries");
            Assert.AreEqual(6, dry.Count, "five waves, and gone");
            for (int i = 1; i < 5; i++) Assert.Less(dry[i], dry[i - 1], "wave " + i);
            Assert.Less(dry[0], tiles.Count * 0.75f);
            Assert.Less(dry[4], tiles.Count * 0.15f, "a spot of it left");
            Assert.AreEqual(0, tide.Waves);
            Assert.Greater(dry[5], tiles.Count * 0.6f, "back where the sea always was");
            var ways = marks.Where(m => m.Beat.StartsWith("sea")).GroupBy(m => m.Mark.StartTick).Select(g => g.First().Mark.Direction).ToList();
            Assert.AreEqual(5, ways.Count);
            for (int i = 1; i < ways.Count; i++) Assert.Less(Vec2.Dot(ways[i], ways[i - 1]), 0.6f, "from another wall than the last");
        }

        // The insides of its bends are the way out of its roar, there is one near, and the second time they are elsewhere.
        [Test]
        public void ItsRoarSparesTheInsidesOfItsBendsAndNothingElse([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Hall(out var boss, out _, 2, seed);
            var tide = Tide(boss);
            var tiles = Ground(boss);
            var spared = new List<HashSet<Vec2>>();
            int most = 0;
            Strike(world, boss, "abyss_roar", 13, () =>
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                var roar = Falling(world, boss).Where(h => boss.Attack?.BeatAt(h.Beat)?.Id is string id && (id == "roar" || id == "roar2")).ToList();
                if (roar.Count == 0) return;
                var left = new HashSet<Vec2>(tiles.Where(t => !roar.Any(h => h.Contains(t, 0))));
                foreach (var tile in left) Assert.IsTrue(tide.InBend(tile), $"{tile - boss.Home} is in no bend");
                Assert.IsNotEmpty(left);
                spared.Add(left);
            });
            Assert.LessOrEqual(most, 16);
            Assert.AreEqual(2, spared.Count);
            Assert.IsFalse(spared[0].Overlaps(spared[1]), "what was inside is outside");
        }

        // However the attack before left the water, and with whatever still stands of it: both bring their own.
        [Test]
        public void NeitherLeansOnWhatStoodThereBefore([Values("tsunami", "abyss_roar")] string attack, [Values("squeeze", "call_crabs", "whirlpool")] string before)
        {
            var world = Hall(out var boss, out _, 3);
            int plain = Strike(world, boss, attack, 13).Count;
            world = Hall(out boss, out _, 3);
            Strike(world, boss, before, 7);
            int crabs = 0;
            int after = Strike(world, boss, attack, 13, () =>
            {
                if (boss.State == BossState.Telegraph) crabs += world.Hazards.Count(h => world.Enemies.Any(e => e.Id == h.Source) && !h.Lingers);
            }).Count;
            Assert.AreEqual(plain, after);
            Assert.AreEqual(0, crabs, "its crabs keep still meanwhile");
        }

        // Out of the way of it to the end, one brings it down with it; struck, one does not.
        [TestCase("abyss_roar", 2, World.RoarBrokenSeconds)]
        [TestCase("tsunami", 3, World.TsunamiBrokenSeconds)]
        public void NobodyStruckBreaksIt(string attack, int phase, float seconds)
        {
            foreach (bool struck in new[] { false, true })
            {
                var world = Hall(out var boss, out var player, phase);
                var ground = Stands(world, boss).Where(s => boss.Arena.Holds(s, 0)).ToList();
                int down = 0;
                Strike(world, boss, attack, 20, () =>
                {
                    if (boss.State == BossState.Stun) down++;
                    var falling = Falling(world, boss).ToList();
                    if (falling.Count > 0) player.Position = ground.First(s => falling.Any(h => world.StrikesAt(h, s)) == struck);
                }, true);
                if (struck) Assert.AreEqual(0, down, "struck");
                else Assert.AreEqual(World.Ticks(seconds), down, 2);
            }
        }

        // The place they are fought in is taken for lost thirteen seconds after the name (Client/WorldView.Ultimate.cs).
        [TestCase("tsunami")]
        [TestCase("abyss_roar")]
        public void NeitherIsLongerThanItsPlaceStands(string attack)
        {
            var beats = Bosses.Shipped.Find("tide_serpent").Attacks.Single(a => a.Id == attack).Beats;
            Assert.LessOrEqual(World.AnnounceSeconds + beats.Max(b => b.At + b.Tell + Math.Max(0, b.Again - 1) * b.Every), 12.9f);
            Assert.GreaterOrEqual(beats.Min(b => b.Tell), 0.8f);
        }

        // In the waves of its tsunami it lies close off the land they leave, where a sword reaches from the dry.
        [Test]
        public void ItLiesOffTheLandThatIsLeftByATsunami([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Hall(out var boss, out _, 3, seed);
            int near = 0, ticks = 0;
            Strike(world, boss, "tsunami", 12, () =>
            {
                if (boss.Attack?.Id != "tsunami" || boss.Score == null || Tide(boss).Waves < 1) return;
                ticks++;
                if (Ground(boss).Where(at => boss.Floor.At(at) != BossFloor.Tide).Any(at => Vec2.Distance(at, boss.Position) < boss.Definition.Radius + 2)) near++;
            });
            Assert.Greater(ticks, 20);
            Assert.Greater(near, ticks * 3 / 4, $"{near} of {ticks}");
        }
    }
}

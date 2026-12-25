using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Her two finishers (Docs/BossUltimate.md, World.CrystalQueen.Ultimates.cs).
    public partial class CrystalQueenTests
    {
        // Every half tile a body may stand on and still be in the fight: her hall, and what of the way in counts with it.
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

        static IEnumerable<Hazard> Falling(World world, Boss boss) =>
            world.Hazards.Where(h => h.Source == boss.Id && h.Beat != 0 && h.Damage > 0 && h.ResolveTick - world.Tick <= 1);

        // Standing still is no way out of either: in a corner, behind a stub of wall, in the doorway or in the room before it.
        [Test]
        public void NowhereInTheFightIsOutOfReachOfHerFinishers([Values("prison", "shard_hail")] string attack, [Values(2ul, 7ul, 11ul)] ulong seed)
        {
            var world = Nest(out var boss, out _, 3, seed);
            var ground = Ground(world, boss);
            Assert.Greater(ground.Count(s => !boss.Arena.Holds(s, 0)), 100, "the way in is there to stand in");
            Assert.Greater(ground.Count(s => Vec2.Distance(s, boss.Home) > 12 && boss.Arena.Holds(s, 0)), 20, "and the corners are");
            var struck = ground.ToDictionary(s => s, _ => new HashSet<int>());
            var beats = attack == "prison" ? new[] { "within", "beyond" } : new[] { "ripe", "full", "lone" };
            Strike(world, boss, attack, 13, () =>
            {
                foreach (var mark in Falling(world, boss))
                {
                    string id = boss.Attack?.BeatAt(mark.Beat)?.Id;
                    if (id == null || !beats.Any(b => id.StartsWith(b))) continue;
                    foreach (var stand in ground)
                        if (world.StrikesAt(mark, stand)) struck[stand].Add(id[id.Length - 1] - '0');
                }
            });
            foreach (var stand in ground)
                Assert.AreEqual(3, struck[stand].Count, $"{attack} at {stand - boss.Home}: each time of the three, not {string.Join(",", struck[stand])}");
        }

        // In the fight the crystals of the prison have gone by the time her crown comes: it has six of its own.
        [Test]
        public void HerCrownRaisesTheSixItIsDrawnOver([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Nest(out var boss, out _, 3, seed);
            Assert.IsEmpty(Crystals(world, boss));
            int most = 0;
            var marks = Strike(world, boss, "shard_hail", 13, () => most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id)));
            Assert.LessOrEqual(most, 16, "no more than the wire carries");
            foreach (string sign in new[] { "sign1", "sign2", "sign3" })
            {
                var strokes = marks.Where(m => m.Beat == sign).ToList();
                Assert.AreEqual(World.CageCrystals, strokes.Count, sign);
                for (int i = 0; i < strokes.Count; i++) Assert.Less((strokes[i].End - strokes[(i + 1) % strokes.Count].At).Length, 0.2f, "in one stroke, and shut");
                Assert.AreEqual(World.CageCrystals, strokes.Select(m => (MathF.Round(m.At.X), MathF.Round(m.At.Y))).Distinct().Count(), "over all six");
            }
        }

        // The order of the drawing is the order they burst in, and what was lit last is what is left empty.
        [Test]
        public void TheyRipenInTheOrderTheStrokeLitThem([Values(1ul, 4ul, 8ul)] ulong seed)
        {
            var world = Nest(out var boss, out _, 3, seed);
            var marks = Strike(world, boss, "shard_hail", 13);
            Vec2 Side(Vec2 at) => (at - boss.Home).Normalized;
            for (int act = 1; act <= 3; act++)
            {
                var lit = marks.Where(m => m.Beat == "sign" + act).Select(m => Side(m.End)).ToList();
                int Which(Mark burst) => lit.FindIndex(way => Vec2.Dot(way, burst.Way) > 0.95f);
                var ripe = marks.Where(m => m.Beat == "ripe" + act).GroupBy(m => m.Shown).Select(g => g.Select(Which).OrderBy(i => i).ToArray()).ToList();
                Assert.AreEqual(3, ripe.Count);
                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, ripe.SelectMany(r => r).ToArray(), "act " + act);
                var full = marks.Where(m => m.Beat == "full" + act).Select(Which).OrderBy(i => i).ToArray();
                CollectionAssert.AreEqual(Enumerable.Range(0, 6 - ripe[2].Length).ToArray(), full, "all but the last to have burst");
            }
            Assert.AreEqual(5, Which3(marks, boss), "and in the end that one too");
        }

        static int Which3(List<Mark> marks, Boss boss)
        {
            var lone = marks.Single(m => m.Beat == "lone3");
            return marks.Where(m => m.Beat == "sign3").Select(m => (m.End - boss.Home).Normalized).ToList().FindIndex(way => Vec2.Dot(way, lone.Way) > 0.95f);
        }

        // A crystal broken before it bursts leaves its side of the room empty for the rest of it.
        [Test]
        public void ACrystalOfHerCrownBrokenNeverBurstsAgain()
        {
            var world = Nest(out var boss, out _, 3);
            Vec2 way = default;
            var hail = Strike(world, boss, "shard_hail", 13, () =>
            {
                if (way.Length > 0 || !world.Hazards.Any(h => h.Beat != 0 && boss.Attack?.BeatAt(h.Beat)?.Id == "sign1")) return;
                var gone = Crystals(world, boss)[2];
                way = (gone.Position - boss.Home).Normalized;
                Break(world, gone);
            });
            Assert.Greater(hail.Count(m => m.Beat.StartsWith("ripe")), 12);
            Assert.IsFalse(hail.Any(m => m.Hazard.Shape == HazardShape.Cone && Vec2.Dot(m.Way, way) > 0.95f));
        }

        // The prison shuts round six, and burns whole only in the end.
        [Test]
        public void HerPrisonShutsRoundTheSixAndLeavesFewerGapsEachTime([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Nest(out var boss, out _, 2, seed);
            // With the crystals of another attack still standing.
            Strike(world, boss, "resonance", 5);
            int most = 0, stood = 0;
            var marks = Strike(world, boss, "prison", 13, () =>
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                stood = Math.Max(stood, Crystals(world, boss).Count);
            });
            Assert.AreEqual(World.CageCrystals, stood, "all six rise");
            Assert.LessOrEqual(most, 16, "no more than the wire carries");
            var rim = marks.Where(m => m.Beat == "rim").ToList();
            Assert.AreEqual(World.CageCrystals, rim.Count);
            for (int i = 0; i < rim.Count; i++) Assert.Less((rim[i].End - rim[(i + 1) % rim.Count].At).Length, 0.2f, "round the six of them, and shut");
            CollectionAssert.AreEqual(new[] { 4, 5, 6 }, new[] { "blaze1", "blaze2", "blaze3" }.Select(b => marks.Count(m => m.Beat == b)).ToArray());
            var inner = new[] { "beyond1", "beyond2", "beyond3" }.Select(b => marks.Single(m => m.Beat == b).Hazard.Width).ToArray();
            Assert.IsTrue(inner[0] > inner[1] && inner[1] > inner[2], "and less room within each time");
        }

        [Test]
        public void ACrystalOfThePrisonBrokenTakesBothItsWalls()
        {
            var world = Nest(out var boss, out _, 2);
            Vec2 at = default;
            float when = 0, now = 0;
            var marks = Strike(world, boss, "prison", 13, () =>
            {
                now += World.TickSeconds;
                if (when > 0 && now > when + World.TickSeconds)
                    Assert.IsFalse(world.Hazards.Any(h => h.Source == boss.Id && boss.Attack?.BeatAt(h.Beat)?.Id is string id && (id.StartsWith("blaze") || id == "rim") &&
                        (Vec2.Distance(h.Position, at) < 0.1f || Vec2.Distance(h.Position + h.Direction * h.Size, at) < 0.1f)), "what ran into it or out of it is gone at once");
                if (when > 0 || !world.Hazards.Any(h => h.Beat != 0 && boss.Attack?.BeatAt(h.Beat)?.Id == "blaze2")) return;
                var gone = Crystals(world, boss)[1];
                at = gone.Position;
                when = now;
                Break(world, gone);
            });
            Assert.AreEqual(4, marks.Count(m => m.Beat == "blaze3"), "two walls less, and that is the way over");
            Assert.IsFalse(marks.Any(m => m.Beat == "blaze3" && m.Hazard.Contains(at, 0)));
        }

        // Out of the way of it to the end, one brings her down with it; struck, one does not.
        [TestCase("prison", 2, World.PrisonBrokenSeconds)]
        [TestCase("shard_hail", 3, World.CrownBrokenSeconds)]
        public void NobodyStruckBreaksHer(string attack, int phase, float seconds)
        {
            foreach (bool struck in new[] { false, true })
            {
                var world = Nest(out var boss, out var player, phase);
                var ground = Ground(world, boss).Where(s => boss.Arena.Holds(s, 0)).ToList();
                int down = 0;
                Strike(world, boss, attack, 20, () =>
                {
                    if (boss.State == BossState.Stun) down++;
                    var falling = Falling(world, boss).ToList();
                    player.Position = struck ? boss.Home + new Vec2(0, -5) : ground.First(s => !falling.Any(h => world.StrikesAt(h, s)));
                }, true);
                if (struck) Assert.AreEqual(0, down, "struck");
                else Assert.AreEqual(World.Ticks(seconds), down, 2);
            }
        }

        // The place they are fought in goes back to being her hall thirteen seconds after the name (Client/WorldView.Ultimate.cs).
        [TestCase("prison")]
        [TestCase("shard_hail")]
        public void NeitherIsLongerThanItsPlaceStands(string attack)
        {
            var beats = Bosses.Shipped.Find("crystal_queen").Attacks.Single(a => a.Id == attack).Beats;
            Assert.LessOrEqual(World.AnnounceSeconds + beats.Max(b => b.At + b.Tell + Math.Max(0, b.Again - 1) * b.Every), 12.75f);
            Assert.GreaterOrEqual(beats.Min(b => b.Tell), 0.8f);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The antlion's two finishers (Docs/BossUltimate.md, World.Antlion.Ultimates.cs).
    public partial class AntlionTests
    {
        static readonly string[] Finishers = { "swallow", "maw" };

        static float Drag(World world, Boss boss) => world.Hazards.Where(h => h.Source == boss.Id && h.Beat == 0 && (h.Shape == HazardShape.Pull || h.Shape == HazardShape.Push)).OrderByDescending(h => h.StartTick).Select(h => h.Shape == HazardShape.Pull ? h.Width : -h.Width).FirstOrDefault();

        static string IdOf(Boss boss, Hazard mark) => boss.Attack?.BeatAt(mark.Beat)?.Id;

        [Test]
        public void EveryBeatOfAFinisherIsToldLongEnough([ValueSource(nameof(Finishers))] string attack)
        {
            foreach (var beat in Bosses.Staged.Find("antlion").Attacks.Single(a => a.Id == attack).Beats) Assert.That(beat.Tell, Is.GreaterThanOrEqualTo(0.8f), beat.Id);
        }

        // Where it is going to strike has to be seen: it lies still there first.
        [Test]
        public void InAFinisherWhatRunsHasComeToRestBeforeItStrikes([ValueSource(nameof(Finishers))] string attack)
        {
            var world = Pit(out var boss, out _);
            foreach (var mark in Strike(world, boss, attack).Where(m => m.Ran > 0.5f))
            {
                var rest = mark.Path[mark.Path.Count - 1 - World.Ticks(attack == "maw" ? 0.25f : 0.15f)];
                Assert.That(Vec2.Distance(rest.At, mark.Last.At) + MathF.Abs(rest.Size - mark.Last.Size) + MathF.Abs(rest.Width - mark.Last.Width) + MathF.Abs(Round(rest.Way, mark.Last.Way)), Is.LessThan(0.02f), mark.Beat);
            }
        }

        // ---- swallow ----

        // The floor drags harder act by act, and at the last the other way; over, as it ever does.
        [Test]
        public void TheSwallowDragsHarderActByActAndThenSpitsItAllOut()
        {
            var world = Pit(out var boss, out _, 2);
            float plain = Drag(world, boss);
            Assert.That(plain, Is.GreaterThan(1));
            var drags = new List<float>();
            var by = new Dictionary<float, string>();
            Strike(world, boss, "swallow", 14, () =>
            {
                float now = Drag(world, boss);
                if (drags.Count > 0 && drags[drags.Count - 1] == now) return;
                drags.Add(now);
                by[now] = world.Hazards.Where(h => h.Beat != 0).OrderByDescending(h => h.StartTick).Select(h => IdOf(boss, h)).FirstOrDefault();
            });
            Assert.AreEqual(5, drags.Count, string.Join(" ", drags));
            Assert.AreEqual(plain, drags[0]);
            Assert.AreEqual(plain, drags[4], "over, as before");
            Assert.That(drags[1], Is.GreaterThan(drags[0]));
            Assert.That(drags[2], Is.GreaterThan(drags[1]));
            Assert.That(drags[3], Is.LessThan(-1), "out of the pit");
            Assert.AreEqual("gush", by[drags[3]]);
        }

        // One left to drift goes down into the pit, and with the last of it up out of it again.
        [Test]
        public void WhoeverDriftsIsCarriedDownAndThenUpTheSlope()
        {
            var world = Pit(out var boss, out var player, 2);
            player.Position = boss.Home + new Vec2(0, -10);
            float before = 0, least = 99, after = 0;
            Strike(world, boss, "swallow", 13, () =>
            {
                float out_ = Vec2.Distance(player.Position, boss.Home);
                if (Drag(world, boss) > 0 && after == 0) (before, least) = (out_, Math.Min(least, out_));
                else after = Math.Max(after, out_);
            });
            Assert.That(least, Is.LessThan(5));
            Assert.That(after, Is.GreaterThan(before + 2));
        }

        // What is taken only goes faster: the same lump a longer way in the same time.
        [Test]
        public void TheSwallowsSandRunsFasterActByActAndBackRoundAtTheLast()
        {
            var world = Pit(out var boss, out _, 2);
            var marks = Strike(world, boss, "swallow").GroupBy(m => Bosses.Staged.Find("antlion").Attacks.Single(a => a.Id == "swallow").BeatAt(m.Mark.Beat).Id).ToDictionary(g => g.Key, g => g.ToList());
            float Pace(string beat) => marks[beat].Max(m => Enumerable.Range(1, m.Path.Count - 1).Max(i => Vec2.Distance(m.Path[i].At, m.Path[i - 1].At)));
            Assert.That(Pace("tongue2"), Is.GreaterThan(Pace("tongue") * 1.05f));
            Assert.That(Pace("tongue3"), Is.GreaterThan(Pace("tongue2") * 1.05f));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, new[] { marks["tongue"].Count, marks["tongue2"].Count, marks["tongue3"].Count });
            // Over the tongue that fell just before, all but the first of them.
            foreach (string beat in new[] { "slough", "slough2", "slough3" }) Assert.That(marks[beat].Count, Is.InRange(5, 9), beat);
        }

        // ---- maw ----

        [Test]
        public void InTheMawTheSandOneCameOverGivesWayAndMoreOfItActByAct()
        {
            var world = Pit(out var boss, out var player);
            var walked = new List<Vec2>();
            var laid = new List<(string Id, Vec2 At, Vec2 Stood)>();
            var seen = new HashSet<int>();
            float angle = -MathF.PI / 2;
            Strike(world, boss, "maw", 13, () =>
            {
                foreach (var mark in world.Hazards.Where(h => IdOf(boss, h)?.StartsWith("trod") == true && seen.Add(h.Id))) laid.Add((IdOf(boss, mark), mark.Position, player.Position));
                // Round the pit without a stop.
                angle += 4 * World.TickSeconds / 9;
                player.Position = boss.Home + Vec2.FromAngle(angle) * 9;
                walked.Add(player.Position);
            });
            var waves = laid.GroupBy(l => l.Stood).ToList();
            CollectionAssert.AreEqual(new[] { ("trod", 2), ("trod", 2), ("trod2", 3), ("trod2", 3), ("trod3", 4), ("trod3", 4) }, waves.Select(w => (w.First().Id, w.Count())).ToList());
            foreach (var wave in waves)
            {
                Assert.That(wave.Min(l => Vec2.Distance(l.At, l.Stood)), Is.LessThan(0.4f), "under them");
                foreach (var one in wave) Assert.That(walked.Min(at => Vec2.Distance(at, one.At)), Is.LessThan(0.4f), "only where they have been");
            }
        }

        [Test]
        public void ANewMawKnowsNothingOfTheGroundWalkedInTheLast()
        {
            var world = Pit(out var boss, out var player);
            Strike(world, boss, "maw", 13);
            player.Position = boss.Home + new Vec2(9, 0);
            Run(world, 0.1f);
            var first = Strike(world, boss, "maw", 3).Where(m => m.Beat == "trod").ToList();
            Assert.That(first.Count, Is.GreaterThan(0));
            foreach (var mark in first) Assert.That(Vec2.Distance(mark.First.At, boss.Home + new Vec2(9, 0)), Is.LessThan(7));
        }

        // The teeth come in from the rim and the mouth opens between them: what is left is a band as wide as a roll.
        [Test]
        public void AtTheLastOnlyTheGumsAreLeftBetweenTheTeethAndTheMouth()
        {
            var world = Pit(out var boss, out _);
            var marks = Strike(world, boss, "maw");
            var jaw = marks.Single(m => m.Beat == "jaw");
            var gulp = marks.Single(m => m.Beat == "gulp");
            Assert.AreEqual(jaw.Mark.ResolveTick, gulp.Mark.ResolveTick);
            Assert.That(jaw.Last.Width - gulp.Last.Size, Is.InRange(3, 5));
            foreach (float off in new[] { 2f, 9f, 12f, 17f }) Assert.IsTrue(Strikes(off), $"{off}");
            foreach (float off in new[] { 4.5f, 5.5f }) Assert.IsFalse(Strikes(off), $"{off}");
            bool Strikes(float off) => jaw.Mark.Contains(boss.Home + new Vec2(off, 0), World.PlayerRadius) || gulp.Mark.Contains(boss.Home + new Vec2(off, 0), World.PlayerRadius);
        }

        // ---- both ----

        // Four of them, spread round the pit and walking.
        [Test]
        public void EvenAPartyIsNotBuriedInMarks([ValueSource(nameof(Finishers))] string attack)
        {
            var world = Pit(out var boss, out var player);
            for (int i = 0; i < 3; i++) world.AddPlayer("p" + i, new Equipment());
            int most = 0, step = 0;
            Strike(world, boss, attack, 13, () =>
            {
                step++;
                for (int i = 0; i < 4; i++) world.Players[i].Position = boss.Home + Vec2.FromAngle(i * MathF.PI / 2 + step * World.TickSeconds * 0.4f) * (6 + i);
                most = Math.Max(most, world.Hazards.Count(h => h.Beat != 0 && world.Tick <= h.ResolveTick));
            });
            Assert.That(most, Is.InRange(4, 16));
        }

        [Test]
        public void WithNobodyCaughtItIsBrokenAndDown([ValueSource(nameof(Finishers))] string attack, [Values(false, true)] bool caught)
        {
            var world = Pit(out var boss, out var player, attack == "maw" ? 3 : 2);
            var floor = new List<Vec2>();
            for (int y = -22; y <= 22; y++)
                for (int x = -22; x <= 22; x++)
                    if (new Vec2(x, y).Length < boss.ArenaRadius * 2 - 1) floor.Add(boss.Home + new Vec2(x, y) * 0.5f);
            int down = 0, struck = 0;
            Assert.IsTrue(world.ForceAttack(boss, attack));
            for (int i = 0; i < World.Ticks(20); i++)
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(2));
                if (boss.State == BossState.Stun) down++;
                var soon = world.Hazards.Where(h => h.Source == boss.Id && h.Beat != 0 && h.ResolveTick - world.Tick <= World.Ticks(0.25f)).ToList();
                // The floor drags whoever stands beside one, and a cone is no wider for a body.
                bool Clear(Vec2 spot) => soon.All(h => new[] { new Vec2(0, 0), new Vec2(0.3f, 0), new Vec2(-0.3f, 0), new Vec2(0, 0.3f), new Vec2(0, -0.3f) }.All(off => !h.Contains(spot + off, World.PlayerRadius)));
                var last = caught ? soon.FirstOrDefault(h => IdOf(boss, h) == (attack == "maw" ? "gulp" : "gush2")) : null;
                if (last != null) player.Position = floor.First(spot => last.Contains(spot, 0));
                else if (!Clear(player.Position)) player.Position = floor.First(Clear);
                player.HolyShield = 0;
                player.Health = 1000000;
                world.Step();
                if (boss.Ultimate != null) struck = boss.Ultimate.Marks.Count(h => h.ResolveTick <= world.Tick && h.Struck.Contains(player.Id));
                world.TakeEvents();
            }
            Assert.AreEqual(caught, struck > 0);
            Assert.AreEqual(caught ? 0 : World.Ticks(attack == "maw" ? World.MawBrokenSeconds : World.SwallowBrokenSeconds), down, 2);
        }

        // The hall is no circle and the fight goes on past it (ArenaMargin): neither its corners, nor its doorway, nor the
        // room before it, nor the lee of a stub of wall is a place to stand the whole of one out.
        [Test]
        public void NobodyStandsStillThroughAFinisherAnywhereInTheHallOrItsDoorway([ValueSource(nameof(Finishers))] string attack, [Values(1UL, 2UL)] ulong seed)
        {
            var world = Pit(out var boss, out var player, attack == "maw" ? 3 : 2, seed);
            // All that can be walked to, by half tiles.
            bool Open(Vec2 at) => boss.Arena.Holds(at, 6) && !Collision.Overlaps(world.Map, at, World.PlayerRadius * 0.8f);
            var from = boss.Home + new Vec2(0, -5);
            var spots = new List<Vec2> { from };
            var been = new HashSet<(int, int)> { (0, 0) };
            var next = new Queue<(int, int)>(been);
            while (next.Count > 0)
            {
                var (x, y) = next.Dequeue();
                foreach (var (i, j) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    var at = from + new Vec2(i, j) * 0.5f;
                    if (been.Contains((i, j)) || !Open(at)) continue;
                    been.Add((i, j));
                    next.Enqueue((i, j));
                    spots.Add(at);
                }
            }
            Assert.That(spots.Count(spot => !boss.Arena.Holds(spot, 0)), Is.GreaterThan(20), "past the hall");
            Assert.That(spots.Count, Is.GreaterThan(1200));
            var bad = new List<string>();
            // Some of it is thrown at whoever stands there (the first tongue and the way it turns, the ground given way), so each
            // is stood at in a fight of its own: all past the hall, and one in twenty within it.
            var stands = spots.Where((spot, i) => !boss.Arena.Holds(spot, 0) || i % 20 == 0).ToList();
            foreach (var stand in stands)
            {
                boss.State = BossState.Recover;
                boss.StateTicks = World.Ticks(60);
                Run(world, 0.2f, () => player.Position = stand);
                int struck = 0;
                Strike(world, boss, attack, 12.5f, () =>
                {
                    player.Position = stand;
                    foreach (var hazard in world.Hazards)
                        if (hazard.Beat != 0 && hazard.Damage > 0 && hazard.ResolveTick == world.Tick + 1 && world.StrikesAt(hazard, stand)) struck++;
                });
                if (struck < 4) bad.Add($"{stand - boss.Home}: {struck}");
            }
            Assert.IsEmpty(bad, attack);
        }
    }
}

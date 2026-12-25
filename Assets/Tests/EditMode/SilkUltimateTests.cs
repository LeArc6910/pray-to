using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Her two finishers (Docs/BossUltimate.md, World.SilkMother.Ultimates.cs).
    public partial class SilkThreadTests
    {
        static IEnumerable<Hazard> Webs(World world) => world.Hazards.Where(h => h.Shape == HazardShape.Web);

        static bool Holds(Hazard mark, Vec2 at) => World.WebWay(mark.Direction, (at - mark.Position).Normalized) == 0;

        // ---- thread_drop ----

        [Test]
        public void BehindAPegOnesThreadIsWoundOnIt()
        {
            Vec2 up = new Vec2(0, 0), peg = new Vec2(6, 0);
            Assert.IsTrue(World.Winds(up, new Vec2(7.5f, 0), peg), "behind it");
            Assert.IsTrue(World.Winds(up, new Vec2(9, 0.6f), peg), "and a little aside");
            Assert.IsFalse(World.Winds(up, new Vec2(4, 0), peg), "before it");
            Assert.IsFalse(World.Winds(up, new Vec2(7.5f, 3), peg), "past it at one side");
            Assert.IsFalse(World.Winds(up, new Vec2(-7.5f, 0), peg), "over on the other");
        }

        // Unwound she comes down where one stood; each time a peg and some of the ground near her are less.
        [Test]
        public void ADropComesDownAtTheEndOfTheThreadAndTakesAPegEachTime()
        {
            var world = Crypt(out var boss, out var player, 2);
            int down = 0;
            var pegs = new List<int>();
            var laid = Strike(world, boss, player, "thread_drop", 14, () =>
            {
                player.Position = boss.Home + new Vec2(0.5f, -3);
                if (boss.State == BossState.Stun) down++;
                int now = Threads(boss).Pegs.Count;
                if (boss.Attack?.Id == "thread_drop" && (pegs.Count == 0 ? now == World.DropPegs : pegs[pegs.Count - 1] != now)) pegs.Add(now);
            });
            Assert.AreEqual(World.DropPegs, laid.Count(l => l.Id == "stake"));
            CollectionAssert.AreEqual(new[] { 4, 3, 2, 1 }, pegs);
            foreach (string fall in new[] { "fall1", "fall2", "fall3" })
            {
                var (_, mark, stood) = laid.Single(l => l.Id == fall);
                Assert.Less(Vec2.Distance(mark.Position, stood), 0.6f, fall);
            }
            float Safe(string quake) => laid.Single(l => l.Id == quake).Mark.Width;
            Assert.Greater(Safe("quake1"), Safe("quake2"));
            Assert.Greater(Safe("quake2"), Safe("quake3"));
            Assert.AreEqual(0, Threads(boss).OnPegs);
            Assert.AreEqual(0, down, "never on a peg: she keeps her feet");
            CollectionAssert.DoesNotContain(laid.Select(l => l.Id).ToList(), "thud1", "that is the third phase's");
        }

        [Test]
        public void ComingDownOnPegsTwiceOfThreeBreaksHerDrop([Values(1, 2, 3)] int times)
        {
            var world = Crypt(out var boss, out var player, 2);
            int down = 0, falls = 0, struck = 0;
            Hazard last = null;
            var pegs = new List<Vec2>();
            var laid = Strike(world, boss, player, "thread_drop", 15, () =>
            {
                if (boss.State == BossState.Stun) down++;
                foreach (var hazard in world.Hazards)
                {
                    if (boss.Attack?.BeatAt(hazard.Beat)?.Id == "strum3") last = hazard;
                    if (hazard == last && world.Tick >= last.ResolveTick - 1) struck = 1;
                }
                if (boss.Attack?.Id != "thread_drop") return;
                var peg = Threads(boss).Pegs.FirstOrDefault();
                if (peg != null) falls = World.DropPegs - Threads(boss).Pegs.Count;
                foreach (var one in Threads(boss).Pegs) if (!pegs.Contains(one.At)) pegs.Add(one.At);
                var way = peg == null ? new Vec2(0, -1) : (peg.At - boss.Home).Normalized;
                player.Position = boss.Home + (falls < times ? way * 7.6f : new Vec2(-way.Y, way.X) * 3 - way);
            });
            var ends = laid.Where(l => l.Id.StartsWith("fall")).Select(l => l.Mark.Position).ToList();
            Assert.AreEqual(3, ends.Count);
            Assert.AreEqual(times, ends.Count(e => pegs.Any(p => Vec2.Distance(p, e) < 0.6f)), "where a wound thread ends (as near as the wall lets her)");
            Assert.AreEqual(times >= World.DropsOnPegs ? World.Ticks(World.DropBrokenSeconds) : 0, down, 2);
            Assert.AreEqual(times >= World.DropsOnPegs ? 0 : 1, struck, "hauled down, what was still marked of it does not come");
        }

        [Test]
        public void WhereSheCameDownAWebStaysUntilTheNetIsBurst()
        {
            var world = Crypt(out var boss, out var player, 3);
            Strike(world, boss, player, "thread_drop", 13);
            Assert.AreEqual(3, Webs(world).Count(), "one each time");
            // Nothing else of hers meanwhile: she never has more than MaxPools about, and the oldest make way.
            Run(world, 12, () => boss.StateTicks = World.Ticks(5));
            Assert.AreEqual(3, Webs(world).Count(), "and they stay");
            var webs = Webs(world).Select(w => w.Position).ToList();
            var laid = Strike(world, boss, player, "web_burst", 4);
            var bursts = laid.Where(l => l.Id == "webs").Select(l => l.Mark.Position).ToList();
            foreach (var web in webs) Assert.IsTrue(bursts.Any(b => Vec2.Distance(b, web) < 0.05f));
            Assert.AreEqual(0, Webs(world).Count(), "all gone with it");
        }

        // ---- web_burst ----

        [Test]
        public void TheNetShakesRoundToTheTearFromBothSidesAndSparesOnlyIt()
        {
            var world = Crypt(out var boss, out var player, 3);
            var sacs = new Dictionary<string, int>();
            int down = 0;
            Hazard tear = null;
            var laid = Strike(world, boss, player, "web_burst", 17, () =>
            {
                if (boss.State == BossState.Stun) down++;
                foreach (var h in world.Hazards)
                    if (boss.Attack?.BeatAt(h.Beat)?.Id is string id && id.StartsWith("tear")) { tear = h; sacs[id] = Threads(boss).Sacs.Count(); }
                // In it as soon as it has torn, close in so that it is no walk from one to the next, but off the middle.
                if (tear != null && world.Tick > tear.ResolveTick) player.Position = boss.Home + tear.Direction * 4;
            });
            CollectionAssert.AreEqual(new[] { 3, 2, 1 }, new[] { sacs["tear1"], sacs["tear2"], sacs["tear3"] }, "one cocoon less each time");
            foreach (char act in "123")
            {
                var torn = laid.Single(l => l.Id == "tear" + act).Mark;
                var ways = laid.Where(l => l.Id == "wave" + act).Select(l => World.WebWay(torn.Direction, l.Mark.Direction)).ToList();
                Assert.AreEqual(4, Math.Abs(ways[0]), "from over against it");
                CollectionAssert.AreEquivalent(new[] { 3, -3, 2, -2 }, ways.Skip(1).ToList());
                var flood = laid.Single(l => l.Id == "flood" + act).Mark;
                Assert.Less(Vec2.Dot(flood.Direction, torn.Direction), -0.99f, "all of it but the tear");
            }
            Assert.IsEmpty(Threads(boss).Sacs);
            Assert.AreEqual(World.Ticks(World.WebBrokenSeconds), down, 2, "nobody caught: her net gives and she with it");
        }

        [Test]
        public void ACocoonCutOpenStopsTheShakingAndSparesWhatLiesBehindIt()
        {
            var world = Crypt(out var boss, out var player, 3);
            bool cut = false;
            Hazard torn = null;
            var laid = Strike(world, boss, player, "web_burst", 4.4f, () =>
            {
                torn ??= world.Hazards.FirstOrDefault(h => boss.Attack?.BeatAt(h.Beat)?.Id == "tear1");
                if (cut || torn == null || world.Tick <= torn.ResolveTick - World.Ticks(0.5f)) return;
                cut = true;
                world.ForceBreak(Threads(boss).Sacs.First(s => World.WebWay(torn.Direction, s.Position - boss.Home) == 2));
            });
            var ways = laid.Where(l => l.Id == "wave1").Select(l => World.WebWay(torn.Direction, l.Mark.Direction)).ToList();
            CollectionAssert.Contains(ways, 3);
            CollectionAssert.DoesNotContain(ways, 2, "it goes no farther on that side");
            CollectionAssert.Contains(ways, -2, "on the other it does");
            var flood = laid.Single(l => l.Id == "flood1").Mark;
            Vec2 On(int way) => boss.Home + Vec2.FromAngle(torn.Direction.Angle + way * MathF.PI / 4) * 6;
            bool Struck(int way) => MathF.Abs(MathF.Acos(Math.Max(-1, Math.Min(1, Vec2.Dot(flood.Direction, (On(way) - boss.Home).Normalized))))) < flood.Width / 2 * MathF.PI / 180;
            foreach (int way in new[] { 0, 1, 2 }) Assert.IsFalse(Struck(way), "spared " + way);
            foreach (int way in new[] { -1, -2, 3, 4 }) Assert.IsTrue(Struck(way), "struck " + way);
        }

        // Plucked, they run out to the pegs and back through whoever is about, standing close to the wall or not.
        [Test]
        public void PluckedThreadsComeBackThroughWhoeverIsAboutUpToTheWall([Values(2, 3)] int phase)
        {
            var world = Crypt(out var boss, out var player, phase);
            var way = new Vec2(0, -1);
            float far = 0;
            while (boss.Arena.Holds(boss.Home + way * (far + 0.5f), 0)) far += 0.5f;
            var wall = boss.Home + way * far;
            Assert.IsFalse(boss.Arena.Holds(wall, -boss.Definition.Radius), "closer to it than she could stand");
            var plucked = new List<(Hazard Mark, Vec2 From)>();
            var seen = new HashSet<int>();
            Strike(world, boss, player, "thread_drop", 6, () =>
            {
                bool falls = world.Hazards.Any(h => boss.Attack?.BeatAt(h.Beat)?.Id == "fall1");
                if (falls) player.Position = wall;
                foreach (var h in world.Hazards)
                    if (boss.Attack?.BeatAt(h.Beat)?.Id == "strum1" && seen.Add(h.Id)) plucked.Add((h, player.Position));
            });
            long first = plucked.Min(p => p.Mark.ResolveTick);
            var back = plucked.Where(p => p.Mark.ResolveTick > first).ToList();
            Assert.AreEqual(1, back.Count, "and back through the one there is");
            Assert.Less(Aside(back[0].Mark, back[0].From), back[0].Mark.Width / 2);
            Assert.GreaterOrEqual(back[0].Mark.Size + 0.5f, Vec2.Distance(back[0].Mark.Position, back[0].From), "all the way to them");
        }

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

        // Standing still is no way out of either: in a corner, behind one of the short walls, or outside the door.
        [Test]
        public void NowhereInTheFightIsOutOfReachOfHerFinishers([Values("thread_drop", "web_burst")] string attack)
        {
            var first = Crypt(out var there, out _, 3);
            var ground = Ground(first, there);
            var outside = ground.Where(s => !there.Arena.Holds(s, 0)).ToList();
            var corners = ground.Except(outside).Where(s => Vec2.Distance(s, there.Home) > 14).ToList();
            var rest = ground.Except(outside).Except(corners).ToList();
            Assert.Greater(outside.Count, 100, "the way in is there to stand in");
            Assert.Greater(corners.Count, 50);
            foreach (var stand in outside.Where((_, i) => i % 9 == 0).Concat(corners.Where((_, i) => i % 9 == 0)).Concat(rest.Where((_, i) => i % 43 == 0)))
            {
                var world = Crypt(out var boss, out var player, 3);
                player.Position = stand;
                var struck = new HashSet<string>();
                Strike(world, boss, player, attack, 13, () =>
                {
                    player.Position = stand;
                    foreach (var h in world.Hazards.Where(h => h.Source == boss.Id && h.Damage > 0 && h.ResolveTick - world.Tick <= 1))
                        if (boss.Attack?.BeatAt(h.Beat)?.Id is string id && world.StrikesAt(h, stand)) struck.Add(id);
                });
                var due = attack == "web_burst" ? new[] { "flood1", "flood2", "flood3" } : new[] { "taut1", "strum1", "taut2", "strum2", "taut3", "strum3" };
                CollectionAssert.IsSubsetOf(due, struck, $"{stand - boss.Home}");
            }
        }

        // Broken off, nothing of either stays that is not on the ground anyway.
        [Test]
        public void FelledInItSheLeavesNoCocoons()
        {
            var world = Crypt(out var boss, out var player, 3);
            Strike(world, boss, player, "web_burst", 1);
            var sacs = Threads(boss).Sacs.ToList();
            Assert.AreEqual(3, sacs.Count);
            Threads(boss).Forget();
            Assert.IsFalse(world.Props.Any(sacs.Contains));
        }
    }
}

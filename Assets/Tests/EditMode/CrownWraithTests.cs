using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The crown wraith's wandering crown (Docs/BossRemake.md 4, World.CrownWraith.cs): it leaves his head at the first
    // blow for good, and it is where his blows come from.
    public class CrownWraithTests
    {
        static World Chapel(out Boss boss, out Player player, int phase = 1, ulong seed = 7, int players = 1)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("crown_wraith")) });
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
            // What it had begun on waking falls first.
            Run(world, 9);
            boss.Position = boss.Home;
            Stand(world, boss);
            // The crown comes after it.
            Run(world, 1);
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

        static BossProp Crown(World world) => world.Props.Single(p => p.Kind == PropKind.Crown);

        struct Mark
        {
            public string Beat;
            public float Shown;
            public Hazard Hazard;
            public Vec2 At, Way, Crown;
            public float Size;
        }

        // A figure at the end of a beat's name says which time round it is, not what it is.
        static readonly char[] Figures = "123456789".ToCharArray();

        // The times between one mark and the next of these: a waltz has a long one and two short.
        static List<float> Gaps(IEnumerable<Mark> marks)
        {
            var shown = marks.Select(m => m.Shown).Distinct().OrderBy(t => t).ToList();
            return shown.Skip(1).Zip(shown, (b, a) => b - a).ToList();
        }

        // An attack as it is and then nothing else of its: every mark of its beats as it first showed.
        static List<Mark> Strike(World world, Boss boss, string attack, float seconds, Action each = null)
        {
            var marks = new List<Mark>();
            var seen = new HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, attack));
            int tick = 0;
            Run(world, seconds, () =>
            {
                tick++;
                each?.Invoke();
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                foreach (var hazard in world.Hazards)
                    if (hazard.Beat != 0 && seen.Add(hazard.Id))
                        marks.Add(new Mark { Beat = boss.Attack.BeatAt(hazard.Beat).Id.TrimEnd(Figures), Shown = tick * World.TickSeconds, Hazard = hazard, At = hazard.Position, Way = hazard.Direction, Size = hazard.Size, Crown = Crown(world).Position });
            });
            return marks;
        }

        [Test]
        public void ItsCrownLeavesItsHeadAtTheFirstBlowAndStaysAWanderer()
        {
            var world = Chapel(out var boss, out _);
            // It has struck once already on waking.
            var crown = Crown(world);
            Assert.IsFalse(crown.Lit, "about nothing between blows");
            Run(world, 2, () => Assert.Less((Crown(world).Position - boss.Position).Length, 3.5f, "keeps to it between blows"));
            bool lit = false;
            Strike(world, boss, "grasp", 6, () => lit |= Crown(world).Lit);
            Assert.IsTrue(lit, "burns while it works");
            Assert.AreEqual(crown.Id, Crown(world).Id, "the one crown");
            Assert.IsFalse(Crown(world).Lit);
        }

        [Test]
        public void ItsClawsComeFromTheBodyAndFromTheCrownOnAnotherSide([Values(1, 2, 3)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var claws = Strike(world, boss, "grasp", 6).Where(m => m.Beat == "claw").ToList();
            Assert.AreEqual(phase == 3 ? 8 : 6, claws.Count);
            foreach (var pair in claws.GroupBy(m => m.Shown))
            {
                Assert.AreEqual(2, pair.Count());
                var body = pair.OrderBy(m => (m.At - boss.Position).Length).First();
                var crown = pair.OrderBy(m => (m.At - boss.Position).Length).Last();
                Assert.Less((body.At - boss.Position).Length, 1);
                Assert.Less(Vec2.Dot(body.Way, crown.Way), 0.5f, "never from the same side");
                Assert.Greater(Vec2.Dot(crown.Way, (player.Position - crown.At).Normalized), 0.99f, "each at its prey");
            }
        }

        [Test]
        public void ItsLanceIsBentAtTheCrownAndTheNextIsThrownFromWhereItEnded([Values(1, 3)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var throws = Strike(world, boss, "soul_lance", 7).Where(m => m.Beat == "bend").GroupBy(m => m.Shown).Select(g => g.ToList()).ToList();
            Assert.AreEqual(phase == 1 ? 3 : 4, throws.Count);
            foreach (var pair in throws)
            {
                Assert.AreEqual(2, pair.Count);
                var bend = pair[0].At + pair[0].Way * pair[0].Size;
                Assert.Less((bend - pair[1].At).Length, 0.2f, "thrown at the crown, turned aside there");
                Assert.IsTrue(pair[1].Hazard.Contains(player.Position, 0), "and on through them");
            }
            Assert.Less((throws[0][0].At - boss.Position).Length, 0.2f, "the first from its own hand");
            for (int i = 1; i < throws.Count; i++) Assert.Greater((throws[i][0].At - boss.Position).Length, 1, "the rest from where the last ended");
        }

        [Test]
        public void ItsLightningForksOnFromTheCrown([Values(1, 2)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var marks = Strike(world, boss, "lightning_fall", 7);
            var rods = marks.Where(m => m.Beat == "rod").ToList();
            Assert.AreEqual(phase == 1 ? 2 : 3, rods.Count);
            foreach (var rod in rods)
            {
                var forks = marks.Where(m => m.Beat == "fork" && m.Shown > rod.Shown && m.Shown < rod.Shown + 1).ToList();
                var twigs = marks.Where(m => m.Beat == "twig" && m.Shown > rod.Shown && m.Shown < rod.Shown + 1.2f).ToList();
                Assert.IsNotEmpty(forks);
                Assert.IsNotEmpty(twigs);
                Assert.Greater(twigs[0].Shown, forks[0].Shown, "outward in turn");
                foreach (var one in forks.Concat(twigs)) Assert.Greater(Vec2.Dot((one.At - rod.At).Normalized, (player.Position - rod.At).Normalized), 0.3f, "toward them: behind the crown is quiet");
            }
        }

        [Test]
        public void ItRunsAfterItsCrownALineAtATimeAndSnatchesAtNothing([Values(1, 2)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var been = new List<Vec2>();
            var crowns = new List<Vec2>();
            var marks = Strike(world, boss, "phantom_rush", 7, () =>
            {
                if (been.Count == 0 || (been.Last() - boss.Position).Length > 3) been.Add(boss.Position);
                crowns.Add(Crown(world).Position);
            });
            var edges = marks.Where(m => m.Beat == "edge").ToList();
            Assert.AreEqual(phase == 1 ? 5 : 6, edges.Count);
            Assert.AreEqual(edges.Count, edges.Select(m => m.Shown).Distinct().Count(), "a line at a time");
            Vec2 End(Mark m) => m.At + m.Way * m.Size;
            for (int i = 1; i < edges.Count; i++)
            {
                Assert.Less((edges[i].At - End(edges[i - 1])).Length, 0.2f, "from where the last ended");
                // Seen before the line to it is: the crown sits there first.
                float before = (edges[i].Shown - 0.05f) / World.TickSeconds;
                Assert.Less(crowns.Take((int)before).Min(c => (c - End(edges[i])).Length), 0.6f, "the crown shows where the next one ends");
            }
            for (int i = 0; i < edges.Count; i += 3) Assert.IsTrue(edges[i].Hazard.Contains(player.Position, 0), "the long one goes through them");
            for (int i = 2; i < edges.Count; i++) Assert.Greater((End(edges[i]) - edges[i - 2].At).Length, 2, "no shape that shuts");
            foreach (var edge in edges) Assert.IsTrue(been.Any(b => (b - End(edge)).Length < 1.5f), "the body itself has run there");
            var misses = marks.Where(m => m.Beat == "miss").ToList();
            Assert.AreEqual(2, misses.Count);
            for (int i = 0; i < 2; i++) Assert.Less((misses[i].At - End(edges[i * 3])).Length, 0.2f, "where a long one ended");
        }

        [Test]
        public void OnlyInsideItsCrownIsSafeAndItWaltzesOnAStepAtATime([Values(2, 3)] int phase)
        {
            var world = Chapel(out var boss, out _, phase);
            var marks = Strike(world, boss, "crown_ring", 8);
            var seats = marks.Where(m => m.Beat == "seat").ToList();
            Assert.AreEqual(phase == 2 ? 4 : 7, seats.Count);
            foreach (var seat in seats) Assert.IsFalse(seat.Hazard.Contains(seat.At, 0), "inside the crown");
            for (int i = 1; i < seats.Count; i++)
            {
                float step = (seats[i].At - seats[i - 1].At).Length;
                Assert.Greater(step, 1.8f, "it never sits where it sat");
                Assert.Less(step, 4.2f, "nor further than a walk between two steps");
            }
            var gaps = Gaps(seats);
            for (int i = 0; i + 2 < gaps.Count; i += 3) Assert.Greater(gaps[i], gaps[i + 1] + 0.3f, "one long and two short");
            var close = marks.Single(m => m.Beat == "close");
            Assert.Less((close.At - seats.Last().At).Length, 0.1f, "and the last seat shuts");
            Assert.IsTrue(close.Hazard.Contains(seats.Last().At, 0));
        }

        [Test]
        public void ItsHandsStayClenchAtOnceAndAreDraggedToTheCrown([Values(2, 3)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var marks = Strike(world, boss, "sunken_hands", 8f);
            var hands = marks.Where(m => m.Beat == "hunt").ToList();
            Assert.AreEqual(6, hands.Count);
            for (int i = 1; i < hands.Count; i++) Assert.Less((hands[i].At - hands[i - 1].At).Length, 4.2f, "a trail, each lapping the last (a pillar pushes it aside a little)");
            var gaps = Gaps(hands);
            for (int i = 1; i < gaps.Count; i++) Assert.Greater(Math.Abs(gaps[i] - gaps[i - 1]), 0.2f, "two by two");
            var holds = marks.Where(m => m.Beat == "hold").ToList();
            Assert.AreEqual(1, holds.Select(m => m.Shown).Distinct().Count(), "all at once");
            CollectionAssert.AreEquivalent(hands.Select(m => m.At), holds.Select(m => m.At), "each where it came up");
            Assert.Greater(holds[0].Size, hands[0].Size);
            var drags = marks.Where(m => m.Beat == "drag").ToList();
            Assert.AreEqual(2, drags.Count);
            foreach (var drag in drags) Assert.IsTrue(drag.Hazard.Contains(player.Position, 0), "over what lies between");
            Assert.Less((drags[1].At - (drags[0].At + drags[0].Way * drags[0].Size)).Length, 1.5f, "and back from there");
        }

        [Test]
        public void ItsBrandGoesFromHeadToHeadAndTheStormRunsBackAlongThem()
        {
            var world = Chapel(out var boss, out _, 3, players: 2);
            var marks = Strike(world, boss, "storm_brand", 11);
            var brands = marks.Where(m => m.Beat == "brand").ToList();
            Assert.AreEqual(5, brands.Count);
            var stood = world.Players.Select(p => p.Position).ToList();
            for (int i = 0; i < brands.Count; i++)
            {
                Assert.Less(stood.Min(p => (p - brands[i].At).Length), 1.2f, "on a head");
                if (i > 0) Assert.Greater((brands[i].At - brands[i - 1].At).Length, 2, "not the same head twice running");
            }
            Assert.AreEqual(4, marks.Count(m => m.Beat == "link"));
            Assert.AreEqual(5, marks.Count(m => m.Beat == "all"));
            Assert.Less(brands.Max(m => m.Shown), marks.Where(m => m.Beat == "link").Min(m => m.Shown));
        }

        [Test]
        public void OnlyWhoeverWearsTheCrownStrikesUntilTheWholeCourtDoes([Values(2, 3)] int phase)
        {
            var world = Chapel(out var boss, out _, phase);
            Assert.IsTrue(world.ForceHeralds(boss, 3));
            var marks = Strike(world, boss, "procession", 9);
            var bows = marks.Where(m => m.Beat == "bow").ToList();
            Assert.AreEqual(5, bows.Count);
            Assert.AreEqual(5, bows.Select(m => m.Shown).Distinct().Count(), "one at a time");
            Assert.Less((bows[0].At - boss.Position).Length, 0.5f, "itself first");
            Assert.AreEqual(4, bows.Take(4).Select(m => m.At).Distinct().Count(), "then each herald");
            for (int i = 0; i < 4; i++)
            {
                var next = (bows[(i + 1) % 4].At - bows[i].At).Normalized;
                Assert.Greater(Vec2.Dot(bows[i].Way, next), 0.85f, "bowing to the one it goes to next, who is inside the bow");
            }
            var court = marks.Where(m => m.Beat == "court").ToList();
            Assert.AreEqual(4, court.Count);
            foreach (var one in court.Where(m => (m.At - boss.Position).Length > 0.5f)) Assert.Greater(Vec2.Dot(one.Way, (boss.Position - one.At).Normalized), 0.99f, "and all to it, come home");
        }

        [Test]
        public void TheWaySeenIsTheSameForTheSameSeed()
        {
            string Seen()
            {
                var world = Chapel(out var boss, out _, 3, 11);
                return string.Join("|", Strike(world, boss, "soul_lance", 6).Select(m => $"{m.At.X:0.00},{m.At.Y:0.00}"));
            }
            Assert.AreEqual(Seen(), Seen());
        }
    }
}

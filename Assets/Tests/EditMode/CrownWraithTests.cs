using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The crown wraith's ball (Docs/BossPersonality.md, World.CrownWraith.cs): the crown leaves his head at the first blow
    // for good and waltzes over the hall, pairs of dancers round it, and every blow is the crown's or a dancer's.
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

        static List<BossProp> Dancers(World world) => world.Props.Where(p => p.Kind == PropKind.Dancer).OrderBy(p => p.Id).ToList();

        static List<BossProp> Steps(World world) => world.Props.Where(p => p.Kind == PropKind.Step).OrderBy(p => p.Id).ToList();

        static BossProp Crown(World world) => world.Props.Single(p => p.Kind == PropKind.Crown);

        struct Mark
        {
            public string Beat;
            public float Shown;
            public Hazard Hazard;
            public Vec2 At, Way, Crown;
            public List<Vec2> Dancers;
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
                        marks.Add(new Mark { Beat = boss.Attack.BeatAt(hazard.Beat).Id.TrimEnd(Figures), Shown = tick * World.TickSeconds, Hazard = hazard, At = hazard.Position, Way = hazard.Direction, Size = hazard.Size, Crown = Crown(world).Position, Dancers = Dancers(world).Select(d => d.Position).ToList() });
            });
            return marks;
        }

        [Test]
        public void ItsCrownWaltzesOverTheHallWhereItsStepsShineFirst()
        {
            var world = Chapel(out var boss, out _);
            // It has struck once already on waking.
            var crown = Crown(world);
            Assert.IsFalse(crown.Lit, "about nothing between blows");
            float far = 0, trodden = 0, landed = 0;
            var been = new List<Vec2>();
            var shown = new Dictionary<int, Vec2>();
            Run(world, 10, () =>
            {
                boss.StateTicks = World.Ticks(60);
                been.Add(Crown(world).Position);
                far = Math.Max(far, (Crown(world).Position - boss.Position).Length);
                var ahead = Steps(world).Where(p => p.Lit).ToList();
                Assert.AreEqual(3, ahead.Count, "the next few steps shown");
                foreach (var step in ahead) shown[step.Id] = step.Position;
                foreach (var step in Steps(world).Where(p => !p.Lit && shown.ContainsKey(p.Id)).ToList())
                {
                    trodden++;
                    if ((shown[step.Id] - step.Position).Length < 0.01f) landed++;
                    shown.Remove(step.Id);
                }
                Assert.LessOrEqual(Steps(world).Count, 9);
            });
            Assert.Greater(far, 5, "no longer by his head");
            Assert.Greater(trodden, 12, "three steps in two seconds");
            Assert.AreEqual(trodden, landed);
            Assert.Greater(been.Max(a => been.Max(b => (a - b).Length)), 12, "over the hall");
            bool lit = false;
            Strike(world, boss, "grasp", 6, () => lit |= Crown(world).Lit);
            Assert.IsTrue(lit, "burns while it works");
            Assert.AreEqual(crown.Id, Crown(world).Id, "the one crown");
            Assert.IsFalse(Crown(world).Lit);
        }

        [Test]
        public void ACourtDancesInPairsAndIsLitByTheCrown([Values(1, 2, 3)] int phase)
        {
            var world = Chapel(out var boss, out _, phase);
            Assert.AreEqual(phase == 1 ? 4 : 6, Dancers(world).Count);
            bool lit = false, dark = false;
            Run(world, 12, () =>
            {
                boss.StateTicks = World.Ticks(60);
                foreach (var pair in Dancers(world).GroupBy(d => d.Order))
                {
                    Assert.AreEqual(2, pair.Count());
                    Assert.Less((pair.First().Position - pair.Last().Position).Length, 3.5f, "a pair keeps together");
                    Assert.AreEqual(pair.First().Lit, pair.Last().Lit, "and is lit together");
                    float away = ((pair.First().Position + pair.Last().Position) * 0.5f - Crown(world).Position).Length;
                    if (away < 3) Assert.IsTrue(pair.First().Lit, "the crown is by them");
                    if (away > 4.5f) Assert.IsFalse(pair.First().Lit);
                    lit |= pair.First().Lit;
                    dark |= !pair.First().Lit;
                }
            });
            Assert.IsTrue(lit && dark);
        }

        [Test]
        public void HeHimselfOnlyGlidesRoundInTime()
        {
            var world = Chapel(out var boss, out _);
            var been = new List<Vec2>();
            Run(world, 12, () => { boss.StateTicks = World.Ticks(60); been.Add(boss.Position); });
            for (int i = 1; i < been.Count; i++) Assert.Less((been[i] - been[i - 1]).Length, 0.35f, "a glide, never a leap");
            Assert.Greater(been.Max(a => been.Max(b => (a - b).Length)), 2, "he is dancing");
            Assert.Less(been.Max(b => (b - boss.Home).Length), 9, "round, not away");
        }

        [Test]
        public void EveryLineAndConeIsStruckByTheCrownOrADancer([Values(1, 2, 3)] int phase)
        {
            foreach (var attack in Bosses.Staged.Find("crown_wraith").Attacks.Where(a => a.InPhase(phase) && a.Shape == AttackShape.Beats))
            {
                var world = Chapel(out var boss, out _, phase);
                // How near whoever strikes it comes to where it starts while it is shown.
                var near = new Dictionary<int, float>();
                var marks = Strike(world, boss, attack.Id, 14, () =>
                {
                    foreach (var hazard in world.Hazards.Where(h => h.Beat != 0 && h.Shape != HazardShape.Circle))
                    {
                        float away = Dancers(world).Append(Crown(world)).Min(p => (p.Position - hazard.Position).Length);
                        near[hazard.Id] = Math.Min(away, near.TryGetValue(hazard.Id, out var was) ? was : 100);
                    }
                });
                foreach (var mark in marks.Where(m => near.ContainsKey(m.Hazard.Id) && m.Beat != "image")) Assert.Less(near[mark.Hazard.Id], 1, attack.Id + " " + mark.Beat);
            }
        }

        [Test]
        public void ItsCrownsTeethTurnWhereItStands([Values(1, 2, 3)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var bites = Strike(world, boss, "grasp", 7).Where(m => m.Beat == "claw").GroupBy(m => m.Shown).Select(g => g.ToList()).ToList();
            Assert.AreEqual(phase == 3 ? 6 : 4, bites.Count);
            foreach (var teeth in bites)
            {
                Assert.AreEqual(5, teeth.Count, "a crown's teeth, all round");
                Assert.AreEqual(1, teeth.Select(m => m.At).Distinct().Count());
                Assert.Less((teeth[0].At - player.Position).Length, 5, "by its prey, not at the body");
            }
            Assert.IsTrue(bites[0].Any(m => m.Hazard.Contains(player.Position, 0)), "one of them at its prey");
            for (int i = 1; i < 3; i++)
            {
                Assert.Less((bites[i][0].At - bites[0][0].At).Length, 0.01f, "it stays for the short steps");
                Assert.Less(Vec2.Dot(bites[i][0].Way, bites[i - 1][0].Way), 0.95f, "and turns");
            }
            Assert.Greater((bites[3][0].At - bites[0][0].At).Length, 1, "the next long step is elsewhere");
            var gaps = Gaps(bites.SelectMany(b => b));
            Assert.Greater(gaps[0], gaps[1] + 0.3f, "one long and two short");
        }

        [Test]
        public void ItsLanceGoesBetweenPartnersByWayOfTheCrown([Values(1, 3)] int phase)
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
                Assert.Less(pair[0].Dancers.Min(d => (d - pair[0].At).Length), 1.5f, "out of a dancer's hand");
            }
            // The last length is one past where its partner stands.
            for (int i = 1; i < throws.Count; i++) Assert.Less((throws[i][0].At - (throws[i - 1][1].At + throws[i - 1][1].Way * (throws[i - 1][1].Size - 1))).Length, 0.2f, "whoever caught it throws it back");
        }

        [Test]
        public void ItsLightningLeapsFromTheCrownToOnePairAndTheNext([Values(1, 2)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var marks = Strike(world, boss, "lightning_fall", 9);
            var rods = marks.Where(m => m.Beat == "rod").ToList();
            Assert.AreEqual(phase == 1 ? 2 : 3, rods.Count);
            foreach (var rod in rods)
            {
                var forks = marks.Where(m => m.Beat == "fork" && m.Shown > rod.Shown && m.Shown < rod.Shown + 1).ToList();
                var twigs = marks.Where(m => m.Beat == "twig" && m.Shown > rod.Shown && m.Shown < rod.Shown + 1.7f).ToList();
                Assert.AreEqual(2, forks.Count, "both of a pair");
                Assert.AreEqual(2, twigs.Count);
                Assert.Greater(twigs[0].Shown, forks[0].Shown, "in turn");
                foreach (var one in forks.Concat(twigs)) Assert.Less(one.Dancers.Min(d => (d - one.At).Length), 1.5f, "where a dancer has come to stand");
                Assert.Greater(forks.Min(f => twigs.Min(t => (f.At - t.At).Length)), 2, "another pair");
            }
        }

        [Test]
        public void PartnersChangePlacesPastEachOther([Values(1, 2)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var been = new List<Vec2>();
            var marks = Strike(world, boss, "phantom_rush", 9, () => been.AddRange(Dancers(world).Select(d => d.Position)));
            var turns = marks.Where(m => m.Beat == "swap").GroupBy(m => m.Shown).Select(g => g.ToList()).ToList();
            Assert.AreEqual(phase == 1 ? 4 : 6, turns.Count);
            foreach (var pair in turns)
            {
                Assert.AreEqual(2, pair.Count);
                Assert.Less(Vec2.Dot(pair[0].Way, pair[1].Way), -0.99f, "each the other way");
                float apart = Math.Abs(Vec2.Dot(pair[1].At - pair[0].At, new Vec2(-pair[0].Way.Y, pair[0].Way.X)));
                Assert.Greater(apart, pair[0].Hazard.Width + 1, "room between them for one who stands there");
                Assert.AreEqual(1, pair.Count(m => m.Hazard.Contains(player.Position, 0)), "one of them over its prey");
                foreach (var one in pair)
                {
                    Assert.IsTrue(been.Any(b => (b - one.At).Length < 0.5f), "a dancer stands where the line begins");
                    Assert.IsTrue(been.Any(b => (b - (one.At + one.Way * one.Size)).Length < 1.5f), "and has run to its end");
                }
            }
            for (int i = 1; i < turns.Count; i++) Assert.Less(Math.Abs(Vec2.Dot(turns[i][0].Way, turns[i - 1][0].Way)), 0.6f, "the next across it");
            var meets = marks.Where(m => m.Beat == "meet").ToList();
            Assert.AreEqual(2, meets.Count);
            for (int i = 0; i < 2; i++)
            {
                var middle = turns[i * 3];
                foreach (var one in middle)
                {
                    float off = Math.Abs(Vec2.Dot(meets[i].At - one.At, new Vec2(-one.Way.Y, one.Way.X)));
                    Assert.Greater(off, 2, "between the two lines");
                }
            }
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
        public void ItsPrintsRunAheadThenClenchAndAreDraggedToTheCrown([Values(2, 3)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var marks = Strike(world, boss, "sunken_hands", 11);
            var hands = marks.Where(m => m.Beat == "hunt").ToList();
            Assert.AreEqual(3, hands.Count);
            foreach (var hand in hands)
            {
                Assert.Less((hand.At - player.Position).Length, 2, "who stands still is where they are going");
                var toes = marks.Where(m => m.Beat == "toe" && m.Shown > hand.Shown && m.Shown < hand.Shown + 1).ToList();
                Assert.AreEqual(2, toes.Count, "one to either side");
                Assert.Greater((toes[0].At - toes[1].At).Length, 5);
            }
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
        public void ItsPrintIsAheadOfWhoeverWalks()
        {
            var world = Chapel(out var boss, out var player, 2);
            player.Position = boss.Home + new Vec2(-6, -5);
            var ahead = new List<float>();
            var seen = new HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, "sunken_hands"));
            Run(world, 2.5f, () =>
            {
                player.Position += new Vec2(5f / World.TicksPerSecond, 0);
                foreach (var hazard in world.Hazards.Where(h => h.Beat != 0 && boss.Attack.BeatAt(h.Beat).Id == "hunt" && seen.Add(h.Id))) ahead.Add(hazard.Position.X - player.Position.X);
            });
            Assert.IsNotEmpty(ahead);
            Assert.Greater(ahead.Max(), 1.5f);
        }

        [Test]
        public void ItsBrandGoesFromHeadToHeadAndTheStormRunsBackAlongThem()
        {
            var world = Chapel(out var boss, out _, 3, players: 2);
            var marks = Strike(world, boss, "storm_brand", 14);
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
        public void TheCourtGoesThroughItselfInTwoRowsAndBowsToTheCrown([Values(2, 3)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var marks = Strike(world, boss, "procession", 11);
            var passes = marks.Where(m => m.Beat == "pass").GroupBy(m => m.Shown).Select(g => g.ToList()).ToList();
            Assert.AreEqual(6, passes.Count);
            foreach (var row in passes)
            {
                foreach (var one in row) Assert.Greater(Vec2.Dot(one.Way, row[0].Way), 0.99f, "side by side");
            }
            float Off(Mark line, Mark of) => Math.Abs(Vec2.Dot(line.At - of.At, new Vec2(-of.Way.Y, of.Way.X)));
            for (int bar = 0; bar < 6; bar += 3)
            {
                Assert.GreaterOrEqual(passes[bar].Count + passes[bar + 1].Count, 3, "from wall to wall between them");
                Assert.Less(Vec2.Dot(passes[bar][0].Way, passes[bar + 1][0].Way), -0.99f, "the other row comes the other way");
                foreach (var one in passes[bar + 1]) Assert.Greater(passes[bar].Min(m => Off(m, one)), 5, "down the lanes between");
                Assert.Less(Vec2.Dot(passes[bar][0].Way, passes[bar + 2][0].Way), -0.99f, "and the first goes back");
            }
            Assert.Less(Math.Abs(Vec2.Dot(passes[0][0].Way, passes[3][0].Way)), 0.1f, "then the same across");
            Assert.IsTrue(passes[0].Any(m => m.Hazard.Contains(player.Position, 0)), "the first of them over its prey");
            var court = marks.Where(m => m.Beat == "court").GroupBy(m => m.Shown).Select(g => g.ToList()).ToList();
            Assert.AreEqual(2, court.Count);
            foreach (var teeth in court)
            {
                Assert.AreEqual(5, teeth.Count);
                Assert.Less((teeth[0].At - boss.Home).Length, 2, "the crown in the middle of the hall");
            }
            Assert.Less(Vec2.Dot(court[0][0].Way, court[1][0].Way), 0.95f, "its teeth turn between");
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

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
            // In its finishers the whole hall is struck at once (their own tests below).
            foreach (var attack in Bosses.Staged.Find("crown_wraith").Attacks.Where(a => a.InPhase(phase) && a.Shape == AttackShape.Beats && !Finishers.Contains(a.Id)))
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

        const float FightsOn = 6;

        // Every half tile one can walk to in the fight and still be in it: the hall, and the way in as far as the fight goes.
        static List<Vec2> Standable(World world, Boss boss)
        {
            var all = new List<Vec2>();
            var seen = new HashSet<(int, int)> { (0, -8) };
            var next = new Queue<(int X, int Y)>(seen);
            while (next.Count > 0)
            {
                var (x, y) = next.Dequeue();
                all.Add(boss.Home + new Vec2(x, y) * 0.5f);
                foreach (var to in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    var at = boss.Home + new Vec2(to.Item1, to.Item2) * 0.5f;
                    if (boss.Arena.Holds(at, FightsOn) && !Collision.Overlaps(world.Map, at, World.PlayerRadius) && seen.Add(to)) next.Enqueue(to);
                }
            }
            return all;
        }

        static bool Outside(Boss boss, Vec2 at)
        {
            var (x0, y0, x1, y1) = boss.Arena.Box;
            return at.X < x0 || at.Y < y0 || at.X >= x1 + 1 || at.Y >= y1 + 1;
        }

        // How far from the middle of what is spared by the pair its corners are: the gap in the cone, out to the rim.
        const float SparedReach = 5;

        static readonly string[] Finishers = { "procession", "storm_brand" };

        // The three marks of each step of the waltz, in order.
        static List<List<Mark>> WaltzOf(List<Mark> marks) => marks.Where(m => m.Beat == "waltz" || m.Beat == "core" || m.Beat == "rim").GroupBy(m => m.Shown).OrderBy(g => g.Key).Select(g => g.ToList()).ToList();

        static Vec2 Spared(Boss boss, List<Mark> step) => boss.Home - step.Single(m => m.Beat == "waltz").Way * World.WaltzOut;

        [Test]
        public void OnlyByThePairTheCrownSitsOnIsOneSpared([Values(2, 3)] int phase, [Values(3ul, 7ul)] ulong seed)
        {
            var world = Chapel(out var boss, out _, phase, seed);
            var down = new Dictionary<int, (Vec2 Crown, List<Vec2> Dancers)>();
            var marks = Strike(world, boss, "procession", 12, () =>
            {
                foreach (var hazard in world.Hazards.Where(h => h.Beat != 0 && h.ResolveTick == world.Tick + 1)) down[hazard.Id] = (Crown(world).Position, Dancers(world).Select(d => d.Position).ToList());
            });
            var steps = WaltzOf(marks);
            Assert.AreEqual(9, steps.Count, "three bars of three");
            var bars = new List<int>();
            var room = new List<float>();
            foreach (var step in steps)
            {
                Assert.AreEqual(3, step.Count);
                var spared = Spared(boss, step);
                var (crown, dancers) = down[step[0].Hazard.Id];
                Assert.Less((crown - spared).Length, 1, "the crown on them");
                var pair = Enumerable.Range(0, 3).Single(p => dancers.Skip(p * 2).Take(2).All(at => (at - spared).Length < 2.6f));
                bars.Add(pair);
                foreach (int other in Enumerable.Range(0, 3).Where(p => p != pair))
                    foreach (var at in dancers.Skip(other * 2).Take(2)) Assert.IsTrue(step.Any(m => m.Hazard.Contains(at, 0)), "the others strike");
                Assert.IsFalse(step.Any(m => m.Hazard.Contains(spared, World.PlayerRadius)));
                room.Add(Grid(boss).Count(at => !step.Any(m => m.Hazard.Contains(at, World.PlayerRadius))));
            }
            for (int bar = 0; bar < 3; bar++)
            {
                Assert.AreEqual(1, bars.Skip(bar * 3).Take(3).Distinct().Count(), "the same pair for a bar");
                if (bar == 0) continue;
                Assert.AreNotEqual(bars[bar * 3], bars[bar * 3 - 1], "then another");
                Assert.Less(room.Skip(bar * 3).Take(3).Average(), room.Skip(bar * 3 - 3).Take(3).Average(), "with less room by them");
            }
            // A long step and two short.
            var gaps = Gaps(steps.SelectMany(s => s));
            for (int i = 0; i + 2 < gaps.Count; i += 3) Assert.Greater(gaps[i], gaps[i + 1] + 0.3f);
            // Round one way for a bar, then the other.
            float Round(int i) => Math.Sign(Cross(Spared(boss, steps[i]) - boss.Home, Spared(boss, steps[i + 1]) - boss.Home));
            Assert.AreEqual(Round(0), Round(1));
            Assert.AreEqual(-Round(0), Round(3));
            Assert.AreEqual(Round(0), Round(6));
        }

        static float Cross(Vec2 a, Vec2 b) => a.X * b.Y - a.Y * b.X;

        static IEnumerable<Vec2> Grid(Boss boss)
        {
            for (float x = -13; x <= 13; x += 0.25f)
                for (float y = -13; y <= 13; y += 0.25f) yield return boss.Home + new Vec2(x, y);
        }

        [Test]
        public void ThoseLeftWithoutItRunAtWhoeverComesAfterTheCrown([Values(2, 3)] int phase)
        {
            var world = Chapel(out var boss, out var player, phase);
            var cuts = Strike(world, boss, "procession", 12).Where(m => m.Beat == "cut").ToList();
            Assert.AreEqual(4, cuts.Count, "two between each bar and the next");
            foreach (var cut in cuts)
            {
                Assert.Less(cut.Dancers.Min(at => (at - cut.At).Length), 0.7f, "from a dancer");
                Assert.IsTrue(cut.Hazard.Contains(player.Position, 0), "through their prey");
            }
        }

        [Test]
        public void ItsBrandGoesFromHeadToHeadAndTheStormRunsBackAlongThem()
        {
            var world = Chapel(out var boss, out _, 3, players: 2);
            var marks = Strike(world, boss, "storm_brand", 15);
            var brands = marks.Where(m => m.Beat == "brand").ToList();
            Assert.AreEqual(6, brands.Count);
            var stood = world.Players.Select(p => p.Position).ToList();
            for (int i = 0; i < brands.Count; i++)
            {
                Assert.Less(stood.Min(p => (p - brands[i].At).Length), 1.2f, "on a head");
                if (i > 0) Assert.Greater((brands[i].At - brands[i - 1].At).Length, 2, "not the same head twice running");
            }
            // From a brand to the next, both within it and that way round.
            void Runs(Mark link, int from, int to)
            {
                Assert.IsTrue(link.Hazard.Contains(brands[from].At, 0) && link.Hazard.Contains(brands[to].At, 0), $"through {from} and {to}");
                Assert.Greater(Vec2.Dot(link.Way, brands[to].At - brands[from].At), 0, $"from {from} to {to}");
            }
            var back = marks.Where(m => m.Beat == "back").ToList();
            Assert.AreEqual(7, back.Count, "two, then all five");
            for (int i = 0; i < 2; i++) Runs(back[i], 2 - i, 1 - i);
            for (int i = 0; i < 5; i++) Runs(back[2 + i], 5 - i, 4 - i);
            var fore = marks.Where(m => m.Beat == "fore").ToList();
            Assert.AreEqual(5, fore.Count, "and at once on again");
            for (int i = 0; i < 5; i++) Runs(fore[i], i, i + 1);
            Assert.Less(back.Last().Shown, fore[0].Shown);
        }

        // Nobody can go to where it is safe before what tells them where that is has fallen.
        [Test]
        public void ItsEyeOpensAcrossTheHallFromTheLastBrandOnceThatIsDown([Values(3ul, 7ul, 11ul)] ulong seed)
        {
            var world = Chapel(out var boss, out _, 3, seed);
            var marks = Strike(world, boss, "storm_brand", 15);
            var eyes = marks.Where(m => m.Beat == "eye").ToList();
            Assert.AreEqual(2, eyes.Count);
            foreach (var eye in eyes)
            {
                var last = marks.Last(m => m.Beat == "brand" && m.Shown < eye.Shown);
                Assert.GreaterOrEqual(eye.Shown, last.Shown + (last.Hazard.ResolveTick - last.Hazard.StartTick) * World.TickSeconds - 0.01f);
                Assert.Less(Vec2.Dot((eye.At - boss.Home).Normalized, (last.At - boss.Home).Normalized), -0.95f, "on the other side of the middle");
                Assert.IsFalse(eye.Hazard.Contains(eye.At, World.PlayerRadius));
            }
            Assert.Less(eyes[1].Hazard.Width, eyes[0].Hazard.Width, "smaller the second time");
            Assert.Greater(eyes[1].Hazard.ResolveTick, marks.Where(m => m.Beat != "eye").Max(m => m.Hazard.ResolveTick), "the last to come down");
        }

        // Corners, the doorway and the way in as far as the fight goes: at every step but by the one pair, and at each
        // breaking of the storm but in its eye, there is nowhere at all to stand.
        [Test]
        public void NowhereOneCanStandIsOutOfReachOfItsFinishers([Values(2, 3)] int phase, [Values(1ul, 2ul, 3ul, 4ul, 5ul, 6ul)] ulong seed)
        {
            var world = Chapel(out var boss, out _, phase, seed);
            var ground = Standable(world, boss);
            Assert.Greater(ground.Count(at => Outside(boss, at)), 40, "the way in is looked at too");
            foreach (var step in WaltzOf(Strike(world, boss, "procession", 12)))
            {
                var spared = Spared(boss, step);
                foreach (var at in ground)
                    if ((at - spared).Length > SparedReach) Assert.IsTrue(step.Any(m => m.Hazard.Contains(at, World.PlayerRadius)), $"never reaches {at - boss.Home}, spared is {spared - boss.Home}");
            }
            if (phase < 3) return;
            foreach (var eye in Strike(world, boss, "storm_brand", 15).Where(m => m.Beat == "eye"))
                foreach (var at in ground)
                    if ((at - eye.At).Length > eye.Hazard.Width) Assert.IsTrue(eye.Hazard.Contains(at, World.PlayerRadius), $"never reaches {at - boss.Home}");
        }

        // Where one stands at first is spared for a while at most: whoever stays there is struck, wherever that is, and out
        // in the doorway by every step.
        [Test]
        public void NobodySitsAFinisherOutWhereTheyStand([Values(2, 3)] int phase, [Values(1ul, 5ul, 12ul)] ulong seed)
        {
            var world = Chapel(out var boss, out var player, phase, seed);
            var ground = Standable(world, boss);
            foreach (string attack in Finishers.Take(phase - 1))
                foreach (var stand in ground.Where(at => Outside(boss, at)).Where((_, i) => i % 41 == 0).Concat(ground.Where((_, i) => i % 97 == 0)))
                {
                    var struck = new List<string>();
                    var seen = new HashSet<int>();
                    player.Position = stand;
                    Strike(world, boss, attack, attack == "procession" ? 9.5f : 13.5f, () =>
                    {
                        player.Position = stand;
                        foreach (var hazard in world.Hazards)
                            if (hazard.Beat != 0 && hazard.Damage > 0 && hazard.ResolveTick == world.Tick + 1 && world.StrikesAt(hazard, stand) && seen.Add(hazard.Id)) struck.Add(boss.Attack.BeatAt(hazard.Beat).Id.TrimEnd(Figures));
                    });
                    if (attack == "procession") Assert.GreaterOrEqual(struck.Count(id => id == "waltz" || id == "core" || id == "rim"), Outside(boss, stand) ? 9 : 5, $"{stand - boss.Home}: {string.Join(", ", struck)}");
                    else Assert.GreaterOrEqual(struck.Count, 8, $"{stand - boss.Home}: {string.Join(", ", struck)}");
                    boss.State = BossState.Recover;
                    boss.StateTicks = World.Ticks(60);
                    Run(world, 1.5f);
                }
        }

        // Every warning of a finisher is as long as the frame asks.
        [Test]
        public void ItsFinishersAreToldOfAndItFallsWhenNobodyDoes()
        {
            var wraith = Bosses.Staged.Find("crown_wraith");
            foreach (var (id, down) in new[] { ("procession", World.ProcessionBrokenSeconds), ("storm_brand", World.StormBrokenSeconds) })
            {
                var attack = wraith.Attacks.Single(a => a.Id == id);
                Assert.IsTrue(attack.Beats.All(b => b.Tell >= 0.8f), id);
                var rule = World.UltimateOf("crown_wraith", id);
                Assert.IsNotNull(rule, id);
                Assert.AreEqual(down, rule.DownSeconds, id);
                Assert.IsTrue(attack.Beats.Any(b => b.Id == rule.Last), id);
                Assert.IsTrue(rule.Anew.All(beat => attack.Beats.Any(b => b.Id == beat)), id);
                // Its place is only shown so long, from its name on (WorldView.UltimateScene).
                Assert.Less(World.AnnounceSeconds + attack.Beats.Max(b => b.LastLands), 12.9f, id);
            }
            Assert.AreEqual(3, World.ProcessionBrokenSeconds);
            Assert.AreEqual(5, World.StormBrokenSeconds);
        }

        // Out of all of it, it is down for so long; under one of its marks, it is not.
        [TestCase("procession", 2, null, 3f)]
        [TestCase("procession", 3, null, 3f)]
        [TestCase("procession", 2, "core4", 0f)]
        [TestCase("storm_brand", 3, null, 5f)]
        [TestCase("storm_brand", 3, "eye", 0f)]
        public void WithNobodyCaughtItIsItThatFalls(string id, int phase, string by, float seconds)
        {
            var world = Chapel(out var boss, out var player, phase, 5);
            var attack = boss.Definition.Attacks.Single(a => a.Id == id);
            var floor = Standable(world, boss).Where(at => !Outside(boss, at)).ToList();
            int down = 0;
            Assert.IsTrue(world.ForceAttack(boss, id));
            for (int i = 0; i < World.Ticks(20); i++)
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(2));
                if (boss.State == BossState.Stun) down++;
                var mark = by == null ? null : world.Hazards.FirstOrDefault(h => h.Source == boss.Id && h.Beat > 0 && attack.BeatAt(h.Beat)?.Id == by && floor.Any(spot => h.Contains(spot, 0)));
                var soon = world.Hazards.Where(h => h.Source == boss.Id && h.ResolveTick - world.Tick <= World.Ticks(0.1f)).ToList();
                bool Clear(Vec2 spot) => soon.All(h => !h.Contains(spot, World.PlayerRadius + 0.1f));
                if (mark != null) player.Position = floor.First(spot => mark.Contains(spot, 0));
                else if (!Clear(player.Position)) player.Position = floor.First(Clear);
                player.HolyShield = 0;
                player.Health = 1000000;
                world.Step();
                world.TakeEvents();
            }
            Assert.AreEqual(World.Ticks(seconds), down, 2);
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

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The crystal queen's bent light (Docs/Bosses.md, World.CrystalQueen.cs): it runs crystal to crystal and turns at
    // each, a crystal broken bends nothing, and her finishers run over the crystals of her prison.
    public class CrystalQueenTests
    {
        static World Nest(out Boss boss, out Player player, int phase = 1, ulong seed = 7)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("crystal_queen")) });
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
            boss.Phase = phase;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            // What she began on waking, and the crystals of it, are gone.
            Run(world, World.QueenCrystalSeconds + 9);
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(0, -5);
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

        struct Mark
        {
            public string Beat;
            public float Shown;
            public Hazard Hazard;
            public Vec2 At, Way, End;
            public float Size;
        }

        // An attack as it is and then nothing else of hers: every mark of its beats as it first showed.
        static List<Mark> Strike(World world, Boss boss, string attack, float seconds, Action each = null)
        {
            var marks = new List<Mark>();
            var seen = new HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, attack));
            int tick = 0;
            Run(world, seconds, () =>
            {
                tick++;
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                foreach (var hazard in world.Hazards)
                    if (hazard.Beat != 0 && seen.Add(hazard.Id))
                        marks.Add(new Mark
                        {
                            Beat = boss.Attack.BeatAt(hazard.Beat).Id, Shown = tick * World.TickSeconds, Hazard = hazard, At = hazard.Position,
                            Way = hazard.Direction, Size = hazard.Size, End = hazard.Position + hazard.Direction * hazard.Size,
                        });
                each?.Invoke();
            });
            return marks;
        }

        static List<BossProp> Crystals(World world, Boss boss) => world.Props.Where(p => p.Owner == boss.Id && p.Kind == PropKind.Crystal).ToList();

        static void Break(World world, BossProp crystal)
        {
            world.StrikeProp(crystal, crystal.MaxHealth + 1);
            Assert.IsFalse(world.Props.Contains(crystal));
        }

        [Test]
        public void HerLightTurnsAtEachOfHerCrystalsAndThenRunsBackOverAllOfIt([Values(1, 3)] int phase)
        {
            var world = Nest(out var boss, out var player, phase);
            var marks = Strike(world, boss, "web_quake", 6);
            var planted = marks.Where(m => m.Beat == "plant").ToList();
            var rays = marks.Where(m => m.Beat == "ray").ToList();
            Assert.AreEqual(3, planted.Count);
            Assert.AreEqual(4, rays.Count, "from her to the first, on to the next two, and out");
            Assert.Less((rays[0].At - boss.Position).Length, 0.2f, "out of her crown");
            for (int i = 0; i < 3; i++)
            {
                Assert.Less((rays[i].End - planted[i].At).Length, 0.2f, "it ends in a crystal");
                Assert.Less((rays[i + 1].At - planted[i].At).Length, 0.2f, "and leaves by the same one");
                Assert.Greater(rays[i + 1].Shown, rays[i].Shown + 0.3f, "a stroke at a time");
                Assert.Less(Vec2.Dot(rays[i].Way, rays[i + 1].Way), 0.75f, "bent by more than a little");
            }
            var back = marks.Where(m => m.Beat == "back").ToList();
            Assert.AreEqual(4, back.Count);
            Assert.AreEqual(1, back.Select(m => m.Shown).Distinct().Count(), "all of it at once");
            for (int i = 0; i < 4; i++) Assert.Less((back[i].At - rays[i].At).Length, 0.2f, "over the way it came");
        }

        [Test]
        public void ACrystalBrokenBendsNothingAndWhatComesToItRunsOn()
        {
            var world = Nest(out var boss, out _);
            bool broken = false;
            Vec2 at = default;
            var marks = Strike(world, boss, "web_quake", 6, () =>
            {
                // The second, as soon as it stands.
                var second = Crystals(world, boss).Skip(1).FirstOrDefault();
                if (broken || second == null) return;
                at = second.Position;
                Break(world, second);
                broken = true;
            });
            Assert.IsTrue(broken);
            var rays = marks.Where(m => m.Beat == "ray").ToList();
            Assert.IsFalse(rays.Skip(1).Any(m => (m.At - at).Length < 0.3f), "nothing leaves it");
            var to = rays.Single(m => m.Shown > rays[0].Shown && Vec2.Dot(m.Way, (at - m.At).Normalized) > 0.999f);
            Assert.Greater(to.Size, (at - to.At).Length + 1, "what was to turn there runs on to the wall");
            var back = marks.Where(m => m.Beat == "back").ToList();
            Assert.AreEqual(3, back.Count, "and one stroke fewer comes back");
            Assert.IsFalse(back.Any(m => (m.At - at).Length < 0.3f));
        }

        [Test]
        public void TheLightAfterHerPounceTurnsAsideAtEachWallAndAlwaysToTheSameHand([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Nest(out var boss, out var player, 1, seed);
            player.Position = boss.Home + new Vec2(3, -5);
            Run(world, 0.1f);
            var from = boss.Position;
            var marks = Strike(world, boss, "pounce", 6);
            CollectionAssert.AreEqual(new[] { "glance", "glance", "glance", "glance" }, marks.Select(m => m.Beat).ToArray(), "one stroke of light, and nothing beside it");
            Assert.Less((marks[0].At - from).Length, 0.2f, "over the way she ran");
            Assert.Greater(Vec2.Dot(marks[0].Way, (player.Position - from).Normalized), 0.99f);
            float hand = Cross(marks[0].Way, marks[1].Way);
            for (int i = 0; i < marks.Count; i++)
            {
                Assert.IsTrue(boss.Arena.Holds(marks[i].End, 0), "on the floor");
                Assert.IsFalse(boss.Arena.Holds(marks[i].End + marks[i].Way, 0), "to the wall");
                if (i == 0) continue;
                Assert.Less((marks[i].At - marks[i - 1].End).Length, 0.2f, "it leaves the wall where it ran into it");
                Assert.Greater(marks[i].Shown, marks[i - 1].Shown + 0.4f, "a stroke at a time");
                Assert.That(Vec2.Dot(marks[i - 1].Way, marks[i].Way), Is.InRange(-0.985f, -0.5f), "aside, not back the way it came");
                Assert.Greater(Cross(marks[i - 1].Way, marks[i].Way) * hand, 0, "to the same hand every time");
            }
        }

        static float Cross(Vec2 a, Vec2 b) => a.X * b.Y - a.Y * b.X;

        [Test]
        public void TheCrownsTwoLightsMeetInTheMiddleAndPartAndNeverComeBack([Values(2, 3)] int phase)
        {
            var world = Nest(out var boss, out _, phase);
            var marks = Strike(world, boss, "venom_share", 8);
            CollectionAssert.AreEquivalent(new[] { "plant", "prism", "part" }, marks.Select(m => m.Beat).Distinct().ToArray());
            var prism = marks.Where(m => m.Beat == "prism").GroupBy(m => m.Shown).Select(g => g.ToList()).ToList();
            Assert.AreEqual(3, prism.Count);
            Assert.IsTrue(prism.All(run => run.Count == 2));
            var last = prism.Last();
            var middle = (last[0].At + last[1].At) * 0.5f;
            foreach (var mark in last) Assert.Greater(Vec2.Dot(mark.Way, (middle - mark.At).Normalized), 0.99f, "in the end each looks at the other");
            var part = marks.Where(m => m.Beat == "part").GroupBy(m => m.Shown).Select(g => g.ToList()).ToList();
            CollectionAssert.AreEqual(new[] { 2, 4, 4, 2 }, part.Select(run => run.Count).ToArray());
            var out_ = part[0][0].Way;
            Assert.Less(MathF.Abs(Vec2.Dot(out_, last[0].Way)), 0.05f, "square to the way they came");
            var opened = new[] { 0, 36, 72, 90 };
            for (int i = 0; i < part.Count; i++)
                foreach (var mark in part[i])
                {
                    Assert.Less((mark.At - middle).Length, 0.5f, "out of where they met");
                    // The last two run over the crystals the lights came from, those of the one half and of the other in one.
                    float angle = MathF.Acos(Math.Min(1, MathF.Abs(Vec2.Dot(mark.Way, out_)))) * 180 / MathF.PI;
                    Assert.AreEqual(opened[i], angle, 1f, "further apart every time, and never back");
                }
        }

        [Test]
        public void ACrystalBrokenTakesItsHalfOfTheCrownsLightAlong()
        {
            var world = Nest(out var boss, out _, 2);
            bool broken = false;
            var marks = Strike(world, boss, "venom_share", 8, () =>
            {
                var crystal = Crystals(world, boss).FirstOrDefault();
                if (broken || crystal == null) return;
                broken = true;
                Break(world, crystal);
            });
            Assert.IsTrue(broken);
            var part = marks.Where(m => m.Beat == "part").ToList();
            Assert.AreEqual(1 + 2 + 2 + 1, part.Count);
            Assert.IsTrue(part.All(m => Vec2.Dot(m.Way, part[0].Way) > -0.4f), "the other half of the room stays dark");
        }

        [Test]
        public void HerCrossSplitsThreeTimes([Values(2, 3)] int phase)
        {
            var world = Nest(out var boss, out _, phase);
            var split = Strike(world, boss, "crystal_cross", 7).Where(m => m.Beat == "split").ToList();
            Assert.AreEqual(3, split.Select(m => m.Shown).Distinct().Count());
            Assert.AreEqual(3 * 4, split.Count);
        }

        [Test]
        public void TheMarksThatLeaveACrystalGoWithIt([Values("resonance", "venom_share", "crystal_cross")] string attack)
        {
            var world = Nest(out var boss, out _, 2);
            bool tried = false;
            Strike(world, boss, attack, 7, () =>
            {
                if (tried) return;
                var crystal = Crystals(world, boss).FirstOrDefault(c => world.Hazards.Any(h => h.OfProp == c.Id && h.ResolveTick > world.Tick + 3));
                if (crystal == null) return;
                tried = true;
                Break(world, crystal);
                Assert.IsFalse(world.Hazards.Any(h => h.OfProp == crystal.Id));
            });
            Assert.IsTrue(tried, "a mark of it hung on a crystal");
        }

        [Test]
        public void HerFourCrystalsSingInTurnAndThenTogetherAndLeaveTheMiddle()
        {
            var world = Nest(out var boss, out var player);
            // Far enough off that she stands in the way of none of the four.
            player.Position = boss.Home + new Vec2(0, -7);
            var marks = Strike(world, boss, "resonance", 8);
            var tones = marks.Where(m => m.Beat == "tone").ToList();
            Assert.AreEqual(4, tones.Count);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, tones.Select(m => m.Hazard.Order).ToArray());
            var middle = new Vec2(tones.Average(m => m.At.X), tones.Average(m => m.At.Y));
            Assert.IsTrue(tones.All(m => m.Hazard.Contains(middle, 0)), "each reaches the spot between them");
            var chord = marks.Where(m => m.Beat == "chord").ToList();
            Assert.AreEqual(4, chord.Count);
            Assert.AreEqual(1, chord.Select(m => m.Shown).Distinct().Count());
            Assert.IsFalse(chord.Any(m => m.Hazard.Contains(middle, World.PlayerRadius)), "together they leave it");
        }

        [Test]
        public void HerFinishersRunOverTheSixCrystalsOfThePrison([Values(1ul, 5ul, 9ul)] ulong seed)
        {
            var world = Nest(out var boss, out _, 3, seed);
            // With the crystals of another attack still standing.
            Strike(world, boss, "resonance", 5);
            int most = 0, stood = 0;
            void Watch()
            {
                most = Math.Max(most, world.Hazards.Count(h => h.Source == boss.Id));
                stood = Math.Max(stood, Crystals(world, boss).Count);
            }
            var prison = Strike(world, boss, "prison", 7, Watch);
            Assert.AreEqual(World.CageCrystals, stood, "all six rise");
            var wall = prison.Where(m => m.Beat == "wall").ToList();
            Assert.AreEqual(World.CageCrystals, wall.Count);
            for (int i = 0; i < wall.Count; i++) Assert.Less((wall[i].End - wall[(i + 1) % wall.Count].At).Length, 0.2f, "round the six of them, and shut");
            var standing = Crystals(world, boss).Select(c => c.Position).ToList();
            Assert.AreEqual(World.CageCrystals, standing.Count);
            var hail = Strike(world, boss, "shard_hail", 7, Watch);
            foreach (var mark in hail.Where(m => m.Beat == "star" || m.Beat == "odd" || m.Beat == "even"))
                Assert.IsTrue(standing.Any(c => (c - mark.At).Length < 0.2f), mark.Beat);
            Assert.AreEqual(6, hail.Count(m => m.Beat == "star"));
            Assert.AreEqual(6, hail.Where(m => m.Beat == "star").Select(m => (MathF.Round(m.At.X), MathF.Round(m.At.Y))).Distinct().Count(), "a star over all six");
            Assert.LessOrEqual(most, 16, "no more than the wire carries");
        }

        [Test]
        public void ACrystalOfTheStarBrokenTakesItsStrokeAndItsBurst()
        {
            var world = Nest(out var boss, out _, 3);
            Strike(world, boss, "prison", 7);
            var gone = Crystals(world, boss)[2];
            var at = gone.Position;
            bool broken = false;
            var hail = Strike(world, boss, "shard_hail", 7, () =>
            {
                if (broken) return;
                broken = true;
                Break(world, gone);
            });
            Assert.LessOrEqual(hail.Count(m => (m.At - at).Length < 0.2f && m.Shown > World.TickSeconds * 2), 0);
            Assert.AreEqual(5, hail.Count(m => m.Beat == "odd" || m.Beat == "even"));
        }
    }
}

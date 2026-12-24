using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The void lord between his paired doors (Docs/BossPersonality.md 1, World.VoidLord.cs): he never walks, what goes into
    // one door comes out of its pair, nothing comes out behind a door, and the doors have moved by the next attack.
    public class VoidLordTests
    {
        static World Altar(out Boss boss, out Player player, int phase = 1, ulong seed = 7)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("void_lord")) });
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
            // What he had begun on waking falls first.
            Run(world, 7);
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(0, -6);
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

        static List<BossProp> Doors(World world) => world.Props.Where(p => p.Kind == PropKind.Gate).OrderBy(p => p.Id).ToList();

        // An attack as it is and then nothing else of his: every mark of its beats as it first showed, by the beat's name.
        static List<(string Beat, float Shown, Hazard Mark, Vec2 At, Vec2 Way, float Size)> Strike(World world, Boss boss, string attack, float seconds, Action each = null)
        {
            var marks = new List<(string, float, Hazard, Vec2, Vec2, float)>();
            var seen = new HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, attack));
            int tick = 0;
            Run(world, seconds, () =>
            {
                tick++;
                each?.Invoke();
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                foreach (var hazard in world.Hazards)
                    if (hazard.Beat != 0 && seen.Add(hazard.Id)) marks.Add((boss.Attack.BeatAt(hazard.Beat).Id, tick * World.TickSeconds, hazard, hazard.Position, hazard.Direction, hazard.Size));
            });
            return marks;
        }

        static BossProp By(World world, Vec2 at) => Doors(world).OrderBy(d => (d.Position - at).Length).First();

        static BossProp PairOf(World world, BossProp door)
        {
            var doors = Doors(world);
            return doors[doors.IndexOf(door) ^ 1];
        }

        [Test]
        public void HisDoorsStandInPairsInTheOpenAndNeverAcrossTheMiddle([Values(1, 2, 3)] int phase)
        {
            for (ulong seed = 1; seed <= 4; seed++)
            {
                var world = Altar(out var boss, out _, phase, seed);
                Strike(world, boss, phase == 1 ? "blink" : "beam", 1);
                var doors = Doors(world);
                Assert.AreEqual(phase == 1 ? 2 : 4, doors.Count);
                foreach (var door in doors) Assert.That((door.Position - boss.Home).Length, Is.InRange(6.5f, 9.2f), "between the ring of rock and the walls");
                for (int i = 0; i < doors.Count; i += 2)
                {
                    Vec2 one = (doors[i].Position - boss.Home).Normalized, other = (doors[i + 1].Position - boss.Home).Normalized;
                    Assert.Greater(Vec2.Dot(one, other), -0.94f, "a pair across the middle would be read without looking");
                    Assert.Greater((doors[i].Position - doors[i + 1].Position).Length, 5);
                }
            }
        }

        [Test]
        public void WhatGoesInAtOneDoorComesOutOfItsPairAndNothingComesOutBehindIt([Values("grasp", "beam")] string attack, [Values(1, 2)] int phase)
        {
            var world = Altar(out var boss, out var player, phase);
            var marks = Strike(world, boss, attack, 5);
            foreach (var (into, outof) in new[] { ("in", "out"), ("in2", "out2") })
            {
                var goes = marks.Where(m => m.Beat == into).ToList();
                if (goes.Count == 0) continue;
                var enter = By(world, goes[0].At);
                Assert.Less((enter.Position - goes[0].At).Length, 0.6f, "before a door");
                var leave = PairOf(world, enter);
                var comes = marks.Where(m => m.Beat == outof).ToList();
                Assert.IsNotEmpty(comes);
                Assert.Greater(comes[0].Shown, goes[0].Shown, "shown after what went in");
                var middle = comes.Aggregate(Vec2.Zero, (sum, m) => sum + m.At) * (1f / comes.Count);
                Assert.Less((middle - leave.Position).Length, 0.6f, "out of the pair");
                // Behind the door is the place to be: a stride past it is in none of them.
                var behind = leave.Position - (player.Position - leave.Position).Normalized * 1.5f;
                Assert.IsFalse(comes.Any(m => m.Mark.Contains(behind, 0)), outof);
            }
        }

        [Test]
        public void TheDoorHeSendsIntoIsLitAndGoesDarkAgain()
        {
            var world = Altar(out var boss, out _, 2);
            var lit = new HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, "grasp"));
            Run(world, 7, () =>
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                var on = Doors(world).Where(d => d.Lit).ToList();
                Assert.LessOrEqual(on.Count, 1);
                foreach (var door in on) lit.Add(door.Id);
            });
            Assert.AreEqual(2, lit.Count, "the second hand goes in at the other pair");
            Assert.IsFalse(Doors(world).Any(d => d.Lit));
        }

        [Test]
        public void TheDoorsHaveMovedByTheNextAttackAndAFinisherOpensEveryOneOfThem()
        {
            var world = Altar(out var boss, out _, 3);
            Strike(world, boss, "beam", 5);
            var before = Doors(world).Select(d => d.Position).ToList();
            var marks = Strike(world, boss, "black_holes", 7.5f);
            var after = Doors(world);
            Assert.IsTrue(after.Where((d, i) => (d.Position - before[i]).Length > 1).Count() >= 2);
            CollectionAssert.AreEquivalent(after.Select(d => d.Id), marks.Where(m => m.Beat == "all").Select(m => By(world, m.At).Id));
            var roads = marks.Where(m => m.Beat == "road").OrderBy(m => m.Shown).Select(m => By(world, m.At)).ToList();
            Assert.AreEqual(3, roads.Count);
            Assert.AreEqual(3, roads.Select(d => d.Id).Distinct().Count(), "never twice from one door");
        }

        [Test]
        public void ADoorThatDrinksDragsEveryoneAndOnlyBesideItIsThereFloorAndItSpitsWhereItDrank()
        {
            var world = Altar(out var boss, out var player, 3);
            var drags = new HashSet<Vec2>();
            var litAt = new List<Vec2>();
            var marks = Strike(world, boss, "event_horizon", 5.5f, () =>
            {
                foreach (var pull in world.Hazards.Where(h => h.Shape == HazardShape.Pull)) drags.Add(pull.Position);
                litAt.AddRange(Doors(world).Where(d => d.Lit).Select(d => d.Position));
            });
            var drinks = marks.Where(m => m.Beat.StartsWith("drink")).ToList();
            var spits = marks.Where(m => m.Beat.StartsWith("spit")).ToList();
            Assert.AreEqual(8, drinks.Count, "four sides round each");
            Assert.AreEqual(2, spits.Count);
            var by = new List<Vec2>();
            foreach (var (name, thrown) in new[] { ("drink3", "spit3"), ("drink", "spit") })
            {
                var sides = drinks.Where(m => m.Beat == name).Select(m => m.Mark).ToList();
                Assert.AreEqual(4, sides.Count);
                var spit = spits.Single(m => m.Beat == thrown);
                var door = By(world, spit.At + spit.Way * (spit.Size / 2)).Position;
                by.Add(door);
                Assert.Less((spit.At + spit.Way * (spit.Size / 2) - door).Length, 0.1f, "out of the door that drank");
                for (int turn = 0; turn < 360; turn += 15)
                {
                    var way = Vec2.FromAngle(turn * MathF.PI / 180);
                    Assert.IsFalse(sides.Any(m => m.Contains(door + way * 2.5f, 0)), "room beside the door");
                    Assert.IsTrue(sides.Any(m => m.Contains(door + way * 6, 0)), "and nowhere else");
                    Assert.IsTrue(spit.Mark.Contains(door + way * 3.4f, 0), "which it is thrown back over");
                }
                Assert.IsTrue(drags.Any(d => (d - door).Length < 0.1f), "it drags to itself");
                Assert.IsTrue(litAt.Any(d => (d - door).Length < 0.1f), "and is lit");
            }
            Assert.Greater((by[0] - by[1]).Length, 3, "the second at another door");
            Assert.AreEqual(2, drags.Count);
        }

        [Test]
        public void WhatADoorDrinksIsDraggedToIt()
        {
            var world = Altar(out var boss, out var player, 3);
            Assert.IsTrue(world.ForceAttack(boss, "event_horizon"));
            Vec2? door = null;
            Vec2 from = default;
            float moved = 0;
            Run(world, 4, () =>
            {
                var pull = world.Hazards.FirstOrDefault(h => h.Shape == HazardShape.Pull);
                if (pull == null || door is Vec2 first && (pull.Position - first).Length > 0.1f) return;
                if (door == null) (door, from) = (pull.Position, player.Position);
                moved = (from - pull.Position).Length - (player.Position - pull.Position).Length;
            });
            Assert.Greater(moved, 1.5f);
        }

        [Test]
        public void AHoopRollsOutOfOneDoorPastWhoeverHeIsAfterAndIntoItsPair()
        {
            var world = Altar(out var boss, out var player);
            var marks = Strike(world, boss, "void_ring", 6.5f);
            foreach (var name in new[] { "hoop", "hoop2" })
            {
                var hoop = marks.Where(m => m.Beat == name).OrderBy(m => m.Shown).Select(m => (At: m.At + m.Way * (m.Size / 2), m.Shown)).ToList();
                Assert.GreaterOrEqual(hoop.Count, 3, name);
                Assert.Less((hoop[0].At - By(world, hoop[0].At).Position).Length, 0.1f, name);
                Assert.Less((hoop.Last().At - By(world, hoop.Last().At).Position).Length, 0.1f, name);
                Assert.AreNotEqual(By(world, hoop[0].At).Id, By(world, hoop.Last().At).Id, name);
                Assert.Less(hoop.Min(m => (m.At - player.Position).Length), 0.5f, name + ": past them");
            }
            var (there, back) = (marks.First(m => m.Beat == "hoop"), marks.First(m => m.Beat == "hoop2"));
            Assert.AreNotEqual(By(world, there.At + there.Way * (there.Size / 2)).Id, By(world, back.At + back.Way * (back.Size / 2)).Id, "back the other way");
        }

        [Test]
        public void HeNeverWalksAndIsOnlyEverHalfOutOfADoor([Values(1, 2, 3)] int phase)
        {
            var world = Altar(out var boss, out var player, phase);
            foreach (var attack in Bosses.Shipped.Find("void_lord").Attacks.Where(a => a.InPhase(phase)))
            {
                var was = Vec2.Zero;
                int stood = 0, went = 0;
                Strike(world, boss, attack.Id, 6, () =>
                {
                    Assert.IsTrue(Doors(world).Any(d => (d.Position - boss.Position).Length < 0.6f), attack.Id + ": at a door");
                    float step = (boss.Position - was).Length;
                    if (step < 1e-4f) stood++;
                    else went++;
                    Assert.IsTrue(step < 1e-4f || step > 1 || (boss.Position - was).Length < 1.1f && Doors(world).Any(d => (d.Position - boss.Position).Length < 0.6f), attack.Id);
                    was = boss.Position;
                });
                Assert.Greater(stood, went * 20, attack.Id + ": from door to door, not across the floor");
            }
        }

        [Test]
        public void HeGoesInAtOneDoorComesOutOfItsPairAndRestsByWhoeverHeIsAfter([Values("grasp", "void_ring", "star_fall", "gravity_share", "event_collapse")] string attack)
        {
            var world = Altar(out var boss, out var player, 2);
            var stands = new List<int>();
            Strike(world, boss, attack, 8, () =>
            {
                int at = By(world, boss.Position).Id;
                if (stands.Count == 0 || stands[stands.Count - 1] != at) stands.Add(at);
            });
            // Going in, then the pair of that, then the nearest door unless he is out of it already.
            Assert.That(stands.Count, Is.InRange(2, 3), attack);
            Assert.AreEqual(PairOf(world, Doors(world).Single(d => d.Id == stands[0])).Id, stands[1], "out of the pair");
            Assert.AreEqual(By(world, player.Position).Id, stands[stands.Count - 1], "at rest where they can reach him");
        }

        [Test]
        public void ADoorComesRoundToTheirBack()
        {
            var world = Altar(out var boss, out var player);
            var at = Vec2.Zero;
            var from = Vec2.Zero;
            BossProp came = null;
            Strike(world, boss, "blink", 6, () =>
            {
                if (came != null || world.Hazards.All(h => h.Beat == 0 || boss.Attack.BeatAt(h.Beat).Id != "behind")) { if (came == null) from = boss.Position; return; }
                at = player.Position;
                came = By(world, world.Hazards.Last(h => h.Beat != 0 && boss.Attack.BeatAt(h.Beat).Id == "behind").Position);
                Assert.That((came.Position - at).Length, Is.InRange(2f, 4.5f), "close");
                Assert.Less(Vec2.Dot((came.Position - at).Normalized, (from - at).Normalized), -0.5f, "on the side away from him");
            });
            Assert.IsNotNull(came);
            Assert.Less((boss.Position - came.Position).Length, 0.6f, "and he is out of it");
        }

        [Test]
        public void TheFloorShutsOnTheWayBetweenAPairAndThatWayIsFree()
        {
            var world = Altar(out var boss, out _, 2);
            var marks = Strike(world, boss, "gravity_share", 6);
            var sides = marks.Where(m => m.Beat == "fold").Select(m => m.Mark).ToList();
            var road = marks.Single(m => m.Beat == "road");
            Assert.AreEqual(2, sides.Count);
            var aside = new Vec2(-road.Way.Y, road.Way.X);
            for (float along = 1; along < road.Size - 1; along += 1)
            {
                var at = road.At + road.Way * along;
                Assert.IsFalse(sides.Any(m => m.Contains(at, 0.4f)), "between");
                Assert.IsTrue(sides.Any(m => m.Contains(at + aside * 3, 0)) && sides.Any(m => m.Contains(at - aside * 3, 0)), "both sides");
                Assert.IsTrue(road.Mark.Contains(at, 0), "and then the way itself");
            }
        }

        [Test]
        public void TheWayTheyWalkedIsTakenBackIntoADoorAndGivenOutAgain()
        {
            var world = Altar(out var boss, out var player, 2);
            player.Position = boss.Home + new Vec2(-5, -4);
            var walked = new List<Vec2>();
            Run(world, 2.2f, () =>
            {
                player.Position += new Vec2(4f, 0) * World.TickSeconds;
                walked.Add(player.Position);
            });
            var marks = Strike(world, boss, "rewind", 6);
            var back = marks.Where(m => m.Beat == "trail").OrderBy(m => m.Shown).ToList();
            Assert.GreaterOrEqual(back.Count, 3);
            Assert.IsTrue(back[0].Mark.Contains(walked.Last(), 0), "from where they stand");
            // But for the last of it, too short for a stretch of its own.
            foreach (var at in walked.Skip(World.Ticks(0.8f))) Assert.IsTrue(back.Any(m => m.Mark.Contains(at, 0)), "over all they walked");
            var end = back.Last();
            Assert.Less((end.At + end.Way * end.Size - By(world, end.At + end.Way * end.Size).Position).Length, 0.6f, "into a door");
            var again = marks.Where(m => m.Beat == "retrace").OrderBy(m => m.Shown).ToList();
            Assert.AreEqual(back.Count, again.Count);
            Assert.Less((again[0].At - By(world, again[0].At).Position).Length, 0.6f, "out of it again");
            Assert.IsTrue(again.Last().Mark.Contains(walked.Last(), 0));
            Assert.IsFalse(world.Hazards.Any(h => h.Echo), "their steps, not his blows");
        }

        // Everything of his comes through a door and is cut by its frame: nothing round.
        [Test]
        public void EverythingOfHisComesThroughADoorAndNothingIsRound()
        {
            var lord = Bosses.Shipped.Find("void_lord");
            Assert.AreEqual(0, lord.Speed);
            foreach (var attack in lord.Attacks)
            {
                Assert.IsNotEmpty(attack.Beats, attack.Id);
                Assert.That(attack.Shape, Is.EqualTo(attack.Id == "rewind" ? AttackShape.Rewind : AttackShape.Beats), attack.Id);
                foreach (var beat in attack.Beats)
                {
                    Assert.AreEqual(BeatFrom.Device, beat.From, attack.Id + " " + beat.Id);
                    Assert.That(beat.Shape, Is.EqualTo(HazardShape.Line).Or.EqualTo(HazardShape.Cone), attack.Id + " " + beat.Id);
                }
            }
        }
    }
}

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

        // Every half tile one can walk to in the fight and still be in it: the altar, and what opens off it as far as the fight goes.
        static List<Vec2> Standable(World world, Boss boss, float margin)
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
                    if (boss.Arena.Holds(at, margin) && !Collision.Overlaps(world.Map, at, World.PlayerRadius) && seen.Add(to)) next.Enqueue(to);
                }
            }
            return all;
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
                // A finisher is longer than the rest: what it laid is down before the next begins.
                Strike(world, boss, attack.Id, attack.Id == "event_collapse" || attack.Id == "black_holes" ? 12 : 6, () =>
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
        public void HeGoesInAtOneDoorComesOutOfItsPairAndRestsByWhoeverHeIsAfter([Values("grasp", "void_ring", "star_fall", "gravity_share")] string attack)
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

        // ---- His two finishers (Docs/BossUltimate.md 5) ----

        static readonly string[] Finishers = { "event_collapse", "black_holes" };

        [Test]
        public void AsTheEventCollapsesOnlyTheStripBehindTheLitDoorsPairIsLeft([Values(2, 3)] int phase)
        {
            for (ulong seed = 1; seed <= 3; seed++)
            {
                var world = Altar(out var boss, out _, phase, seed);
                var lit = new Dictionary<string, HashSet<int>>();
                var marks = Strike(world, boss, "event_collapse", phase == 2 ? 7.5f : 10, () =>
                {
                    foreach (var hazard in world.Hazards.Where(h => h.Beat != 0))
                    {
                        string id = boss.Attack?.BeatAt(hazard.Beat)?.Id;
                        if (id == null || !id.StartsWith("half")) continue;
                        if (!lit.TryGetValue(id, out var on)) lit[id] = on = new HashSet<int>();
                        on.UnionWith(Doors(world).Where(d => d.Lit).Select(d => d.Id));
                    }
                });
                var halves = marks.Where(m => m.Beat.StartsWith("half") && m.Size > 20).OrderBy(m => m.Shown).ToList();
                Assert.AreEqual(phase == 2 ? 3 : 4, halves.Count);
                var hid = new List<int>();
                var crossed = new List<bool>();
                foreach (var half in halves)
                {
                    // It begins a stride behind the door.
                    var by = By(world, half.At + half.Way * 1.3f);
                    hid.Add(by.Id);
                    Assert.IsFalse(half.Mark.Contains(by.Position - half.Way * 1.8f, 0), half.Beat + ": room behind the door");
                    Assert.IsTrue(half.Mark.Contains(by.Position + half.Way * 1.5f, 0), half.Beat + ": none before it");
                    foreach (var door in Doors(world).Where(d => d.Id != by.Id)) Assert.IsTrue(half.Mark.Contains(door.Position, 0), half.Beat + ": nor at another door");
                    Assert.AreEqual(1, lit[half.Beat].Count, half.Beat + ": the light goes in at one door");
                    int into = lit[half.Beat].Single();
                    Assert.AreNotEqual(by.Id, into, half.Beat + ": and that is not the one to hide behind");
                    crossed.Add(PairOf(world, by).Id != into);
                }
                for (int i = 1; i < hid.Count; i++) Assert.AreNotEqual(hid[i - 1], hid[i], "never twice behind the same door");
                // The last of them are paired otherwise than the doors stand, which only the light tells.
                CollectionAssert.AreEqual(phase == 2 ? new[] { false, false, true } : new[] { false, false, true, true }, crossed);
                // Where they hid the last time goes with the next half.
                for (int i = 1; i < halves.Count; i++)
                {
                    var was = Doors(world).Single(d => d.Id == hid[i - 1]).Position;
                    Assert.IsTrue(marks.Any(m => m.Beat == halves[i].Beat && m.Mark.Contains(was + (was - boss.Home).Normalized * 1.8f, 0)), halves[i].Beat);
                }
            }
        }

        // How far outside its ground a fight goes on (World.ArenaMargin).
        const float FightsOn = 6;

        // Past the altar's outermost tiles: its way in and the room before it.
        static bool Outside(Boss boss, Vec2 at)
        {
            var (x0, y0, x1, y1) = boss.Arena.Box;
            return at.X < x0 || at.Y < y0 || at.X >= x1 + 1 || at.Y >= y1 + 1;
        }

        // The altar need not be round, and the fight goes on for some tiles outside it: nowhere one can stand may lie past
        // the end of a mark that is to cover all of it.
        [Test]
        public void NowhereOneCanStandIsOutOfReachOfHisFinishers([Values("event_collapse", "black_holes")] string attack, [Values(1ul, 2ul, 3ul, 4ul, 5ul, 6ul)] ulong seed)
        {
            var world = Altar(out var boss, out _, 3, seed);
            var ground = Standable(world, boss, FightsOn);
            Assert.Greater(ground.Count(at => Outside(boss, at)), 80, "the way in is looked at too");
            var marks = Strike(world, boss, attack, 12).Where(m => m.Beat.StartsWith("half") || m.Beat.StartsWith("well")).ToList();
            Assert.AreEqual(4, marks.Select(m => m.Beat).Distinct().Count() + (attack == "black_holes" ? 2 : 0));
            for (float x = boss.Home.X - 40; x <= boss.Home.X + 40; x += 0.5f)
                for (float y = boss.Home.Y - 40; y <= boss.Home.Y + 40; y += 0.5f)
                    if (boss.Arena.Holds(new Vec2(x, y), 0)) ground.Add(new Vec2(x, y));
            foreach (var blow in marks.GroupBy(m => m.Beat))
            {
                BossProp lit = null;
                var half = blow.First();
                foreach (var at in ground)
                {
                    if (blow.Any(m => m.Mark.Contains(at, 0))) continue;
                    // Behind the one door, or in the square at the lit one (3 out to its sides, so 4.3 to its corners).
                    bool meant = !Outside(boss, at) && (blow.Key.StartsWith("half")
                        ? Vec2.Dot(at - half.At, half.Way) <= 0.01f
                        : (lit ??= Doors(world).OrderBy(d => (d.Position - at).LengthSquared).First()).Position is Vec2 door && (door - at).Length < 4.3f);
                    Assert.IsTrue(meant, $"{blow.Key} never reaches {at - boss.Home} from {boss.Home}, {boss.Arena.Form}");
                }
            }
        }

        // Two doors may share a corner behind them, and the way in lies behind two more: whoever stays where they are is
        // struck by one at the least, wherever that is, and outside the altar by every one.
        [Test]
        public void NobodySitsAFinisherOutWhereTheyStand([Values(2, 3)] int phase, [Values(1ul, 5ul, 15ul, 22ul)] ulong seed)
        {
            var world = Altar(out var boss, out _, phase, seed);
            var ground = Standable(world, boss, FightsOn);
            Strike(world, boss, "event_collapse", 1);
            var doors = Doors(world).Select(d => d.Position).ToList();
            bool Behind(Vec2 at, Vec2 door) => Vec2.Dot(at - door, boss.Home - door) < 0;
            var corners = ground.Where(at => !Outside(boss, at) && doors.Count(d => Behind(at, d)) > 1).ToList();
            var outside = ground.Where(at => Outside(boss, at)).ToList();
            Assert.IsNotEmpty(corners);
            var stands = corners.Where((_, i) => i % 23 == 0).Concat(outside.Where((_, i) => i % 23 == 0)).Concat(ground.Where((_, i) => i % 211 == 0)).ToList();
            foreach (string attack in phase == 2 ? new[] { "event_collapse" } : Finishers)
                foreach (var stand in stands)
                {
                    var again = Altar(out var lord, out var player, phase, seed);
                    player.Position = stand;
                    var struck = new HashSet<string>();
                    Strike(again, lord, attack, attack == "black_holes" ? 12 : phase == 2 ? 7.5f : 10, () =>
                    {
                        // Gone in at a door that drank and out of its pair, they have not sat it out.
                        if (Vec2.Distance(player.Position, stand) > 3) struck.Add("well, carried");
                        player.Position = stand;
                        foreach (var hazard in again.Hazards)
                            if (hazard.Beat != 0 && hazard.Damage > 0 && hazard.ResolveTick == again.Tick + 1 && again.StrikesAt(hazard, stand)) struck.Add(lord.Attack.BeatAt(hazard.Beat).Id);
                    });
                    int whole = struck.Count(id => id.StartsWith("half") || id.StartsWith("well"));
                    int least = !Outside(lord, stand) ? 1 : attack == "black_holes" ? 2 : phase == 2 ? 3 : 4;
                    Assert.GreaterOrEqual(whole, least, $"{attack} at {stand - lord.Home}: {string.Join(", ", struck)}");
                }
        }

        [Test]
        public void WhatIsSentAfterThemInAFinisherComesFromADoorTheyAreNotAt([Values("event_collapse", "black_holes")] string attack)
        {
            var world = Altar(out var boss, out var player, 3);
            var marks = Strike(world, boss, attack, 12);
            var sent = marks.Where(m => m.Beat.StartsWith("chase")).ToList();
            Assert.GreaterOrEqual(sent.Count, 3);
            foreach (var one in sent)
            {
                Assert.Less((one.At - By(world, one.At).Position).Length, 0.6f, "from a door");
                Assert.Greater((one.At - player.Position).Length, 2, "not the one they stand by");
            }
        }

        [Test]
        public void WhoeverIsAtTheBrightDoorAsItDrinksComesOutOfItsPairUnhurt()
        {
            var world = Altar(out var boss, out var player, 3);
            BossProp into = null;
            var came = Vec2.Zero;
            int put = 0, before = player.Corrections;
            var struck = new List<string>();
            Strike(world, boss, "black_holes", 8.8f, () =>
            {
                foreach (var hazard in world.Hazards.Where(h => h.Beat != 0 && h.Struck.Contains(player.Id))) struck.Add(boss.Attack?.BeatAt(hazard.Beat)?.Id);
                if (put > 0) return;
                if (player.Corrections != before)
                {
                    put++;
                    came = player.Position;
                    return;
                }
                if (!world.Hazards.Any(h => h.Beat != 0 && boss.Attack.BeatAt(h.Beat).Id == "well1")) return;
                into = Doors(world).Single(d => d.Lit);
                player.Position = into.Position + (boss.Home - into.Position).Normalized * 1.2f;
            });
            Assert.IsNotNull(into);
            Assert.AreEqual(1, put, "put down elsewhere, once");
            var pair = PairOf(world, into);
            Assert.That((came - pair.Position).Length, Is.InRange(1f, 2.5f), "before the pair of the door they went into");
            Assert.IsFalse(struck.Contains("well1"), "and none of it struck them");
        }

        [Test]
        public void WhoeverStaysAwayFromTheBrightDoorIsSwallowed()
        {
            var world = Altar(out var boss, out var player, 3);
            int before = player.Corrections;
            var marks = Strike(world, boss, "black_holes", 8.8f, () => player.Position = boss.Home);
            var sides = marks.Where(m => m.Beat == "well1").ToList();
            Assert.AreEqual(4, sides.Count);
            Assert.IsTrue(sides.Any(m => m.Mark.Contains(boss.Home, 0)));
            Assert.AreEqual(before, player.Corrections, "not let through");
        }

        [Test]
        public void EveryFinisherIsAsHardAsItWasAndHarderThanTheRest()
        {
            var lord = Bosses.Shipped.Find("void_lord");
            foreach (var id in Finishers)
            {
                var attack = lord.Attacks.Single(a => a.Id == id).ForPhase(3);
                Assert.IsTrue(attack.Beats.All(b => b.Tell >= 0.8f), id + ": every beat of it warned of");
                Assert.LessOrEqual(attack.Beats.Max(b => b.FirstLands + b.Every * (Math.Max(1, b.Again) - 1)), 13, id);
                Assert.IsTrue(attack.Beats.Where(b => !b.Id.StartsWith("chase")).All(b => b.Share >= 1), id + ": only what is sent after them in between is lighter");
            }
        }

        // Broken off: most of them got through it, and he hangs out of his door for a while.
        [Test]
        public void AFinisherTheyGotThroughLeavesHimDownForAWhile([Values("event_collapse", "black_holes")] string attack, [Values(false, true)] bool struck)
        {
            var world = Altar(out var boss, out var player, 3);
            Assert.IsTrue(world.ForceAttack(boss, attack));
            int down = 0;
            for (int i = 0; i < World.Ticks(17); i++)
            {
                // Away from all of it, or in the middle of it with nothing to ward it off.
                player.Position = boss.Home + (struck ? Vec2.Zero : new Vec2(0, 17));
                (player.HolyShield, player.HolyShieldTicks, player.Health) = struck ? (0, 0, 100000) : (1000000, 9, player.Health);
                world.Step();
                world.TakeEvents();
                if (boss.State == BossState.Stun) down++;
                else if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
            }
            if (struck) Assert.AreEqual(0, down);
            else Assert.That(down * World.TickSeconds, Is.EqualTo(attack == "event_collapse" ? 3f : 5f).Within(0.2f));
        }
    }
}

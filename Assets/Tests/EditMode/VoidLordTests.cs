using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The void lord's paired doors (Docs/BossRemake.md 4, World.VoidLord.cs): what he sends into one door comes out of its
    // pair, nothing comes out behind a door, and the doors have moved by the next attack.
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
                var enter = By(world, goes[0].At + goes[0].Way * goes[0].Size);
                Assert.Less((enter.Position - goes[0].At - goes[0].Way * goes[0].Size).Length, 1, "the line ends in a door");
                var leave = PairOf(world, enter);
                var comes = marks.Where(m => m.Beat == outof).ToList();
                Assert.IsNotEmpty(comes);
                Assert.Greater(comes[0].Shown, goes[0].Shown, "shown after what went in");
                foreach (var one in comes) Assert.Less((one.At - leave.Position).Length, 0.6f, "out of the pair");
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
            var roads = marks.Where(m => m.Beat == "road").Select(m => By(world, m.At)).ToList();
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
            Assert.AreEqual(2, drinks.Count);
            Assert.AreEqual(2, spits.Count);
            Assert.AreNotEqual(By(world, drinks[0].At).Id, By(world, drinks[1].At).Id, "the second at another door");
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(HazardShape.Ring, drinks[i].Mark.Shape);
                Assert.Less((drinks[i].At - By(world, drinks[i].At).Position).Length, 0.1f, "round the door itself");
                Assert.Less((spits[i].At - drinks[i].At).Length, 0.1f, "out of the door that drank");
                Assert.IsTrue(drags.Any(d => (d - drinks[i].At).Length < 0.1f), "it drags to itself");
                Assert.IsTrue(litAt.Any(d => (d - drinks[i].At).Length < 0.1f), "and is lit");
            }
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
                var hoop = marks.Where(m => m.Beat == name).OrderBy(m => m.Shown).ToList();
                Assert.GreaterOrEqual(hoop.Count, 3, name);
                Assert.Less((hoop[0].At - By(world, hoop[0].At).Position).Length, 0.1f, name);
                Assert.Less((hoop.Last().At - By(world, hoop.Last().At).Position).Length, 0.1f, name);
                Assert.AreNotEqual(By(world, hoop[0].At).Id, By(world, hoop.Last().At).Id, name);
                Assert.Less(hoop.Min(m => (m.At - player.Position).Length), 0.5f, name + ": past them");
            }
            var (there, back) = (marks.First(m => m.Beat == "hoop").At, marks.First(m => m.Beat == "hoop2").At);
            Assert.AreNotEqual(By(world, there).Id, By(world, back).Id, "back the other way");
        }

        [TestCase("event_horizon")]
        [TestCase("void_ring")]
        public void WithoutDoorsTheyAreNothing(string attack)
        {
            foreach (var beat in Bosses.Shipped.Find("void_lord").Attacks.Single(a => a.Id == attack).Beats) Assert.AreEqual(BeatFrom.Device, beat.From, beat.Id);
        }
    }
}

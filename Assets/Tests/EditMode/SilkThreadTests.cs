using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The silk mother's threads (Docs/BossRemake.md 3, World.SilkMother.cs): each runs from a peg in the ground to whoever
    // is nearest it, and falls along the line the two make when it is drawn tight.
    public class SilkThreadTests
    {
        static World Crypt(out Boss boss, out Player player, int phase = 1)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            world.AddLairGates(new[] { new DungeonGate(world.Gates.Count, 40, 20, Biome.Abyss, lair: Bosses.Staged.Find("silk_mother")) });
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
            // What she had begun on waking falls first, and the pegs it left are not this test's.
            Run(world, 6);
            if (boss.Device != null) Threads(boss).Pegs.Clear();
            boss.Position = boss.Home;
            player.Position = boss.Home + new Vec2(0, -4);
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

        static World.SilkThreads Threads(Boss boss) => (World.SilkThreads)boss.Device;

        // An attack as it is, and then nothing else of hers for a good while. What is laid of it, by its beat, as it is laid.
        static List<(string Id, Hazard Mark, Vec2 Stood)> Strike(World world, Boss boss, Player player, string attack, float seconds, Action each = null)
        {
            var laid = new List<(string, Hazard, Vec2)>();
            var seen = new HashSet<int>();
            Assert.IsTrue(world.ForceAttack(boss, attack));
            Run(world, seconds, () =>
            {
                foreach (var hazard in world.Hazards)
                    if (seen.Add(hazard.Id) && boss.Attack?.BeatAt(hazard.Beat) is BossBeat beat) laid.Add((beat.Id, hazard, player.Position));
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                each?.Invoke();
            });
            return laid;
        }

        static float Aside(Hazard line, Vec2 at)
        {
            var to = at - line.Position;
            return Math.Abs(to.X * line.Direction.Y - to.Y * line.Direction.X);
        }

        [Test]
        public void APegStaysWhereItIsDrivenAndTheThreadFallsThroughWhereOneStands()
        {
            var world = Crypt(out var boss, out var player);
            var laid = Strike(world, boss, player, "fang", 1.2f);
            Assert.AreEqual(3, Threads(boss).Pegs.Count, "three about the one bitten");
            Assert.IsTrue(Threads(boss).Pegs.All(p => boss.Floor.At(p.At) == BossFloor.Silk), "they show on the floor");
            var pegs = Threads(boss).Pegs.Select(p => p.At).ToList();
            foreach (var pin in laid.Where(l => l.Id == "pin")) Assert.IsTrue(pegs.Any(p => Vec2.Distance(p, pin.Mark.Position) < 1.5f));

            // Drawn from the same pegs, but to where one has gone since.
            player.Position = boss.Home + new Vec2(5, 3);
            laid = Strike(world, boss, player, "leg_stab", 3);
            var pulls = laid.Where(l => l.Id == "pull").ToList();
            Assert.AreEqual(4, pulls.Count, "the three the bite left too, and one for the stabs at someone who stood still");
            foreach (var pull in pulls) Assert.Less(Aside(pull.Mark, pull.Stood), 0.05f);
            Assert.AreEqual(1, pulls.Select(p => p.Stood).Distinct().Count());
        }

        [Test]
        public void ASwayIsABandAsFarFromThePegAsOneStandsAndASnapEndsTheThread()
        {
            var world = Crypt(out var boss, out var player, 2);
            var laid = Strike(world, boss, player, "thread", 5);
            var sways = laid.Where(l => l.Id == "sway").ToList();
            Assert.AreEqual(5, sways.Count);
            foreach (var sway in sways)
            {
                float far = Vec2.Distance(sway.Mark.Position, sway.Stood);
                Assert.AreEqual(HazardShape.Ring, sway.Mark.Shape);
                Assert.That(far, Is.InRange(sway.Mark.Width, sway.Mark.Size));
                Assert.AreEqual(far, (sway.Mark.Width + sway.Mark.Size) / 2, 0.1f, "as much ground nearer as farther");
            }
            Assert.AreEqual(5, laid.Count(l => l.Id == "snap"));
            Assert.IsEmpty(Threads(boss).Pegs);
            Assert.AreEqual(0, boss.Floor.Spoilt);
        }

        [Test]
        public void AThreadRunsToWhoeverIsNearestIt()
        {
            var world = Crypt(out var boss, out var player);
            var other = world.AddPlayer("b", Gear.Wearing("copper_sword"));
            other.Position = boss.Home + new Vec2(7, 0);
            boss.CountedFor.Add(other.Id);
            player.Position = boss.Home + new Vec2(-7, 0);
            Threads(boss).Pegs.Add(new World.SilkPeg { X = (int)MathF.Floor(boss.Home.X + 9), Y = (int)MathF.Floor(boss.Home.Y + 2), Since = world.Tick });
            Threads(boss).Pegs.Add(new World.SilkPeg { X = (int)MathF.Floor(boss.Home.X - 9), Y = (int)MathF.Floor(boss.Home.Y + 2), Since = world.Tick });
            var pull = boss.Definition.Attacks.First(a => a.Id == "fang").Beats.First(b => b.Id == "pull");
            var spots = Threads(boss).Spots(pull, 0, player);
            Assert.AreEqual(2, spots.Count);
            foreach (var spot in spots)
            {
                var end = spot.At.X > boss.Home.X ? other : player;
                Assert.Greater(Vec2.Dot(spot.Way, (end.Position - spot.At).Normalized), 0.999f);
            }
            Assert.AreEqual(-1, World.ThreadEnd(Vec2.Zero, new List<Vec2>()));
        }

        [Test]
        public void TheKnotsBurstWhereThePegsAreAndGoWithThem()
        {
            var world = Crypt(out var boss, out var player, 2);
            var laid = Strike(world, boss, player, "venom_pool", 5);
            Assert.AreEqual(5, laid.Count(l => l.Id == "weave"), "one from each peg to the next");
            Assert.AreEqual(5, laid.Count(l => l.Id == "knot"));
            Assert.IsEmpty(Threads(boss).Pegs);
        }

        // The net falls with the drop (follow), and has beats of its own: they are not what she is at then.
        [Test]
        public void TheNetLaidWithADropDoesNotCutTheDropsBeatsShort()
        {
            var world = Crypt(out var boss, out var player, 2);
            var laid = Strike(world, boss, player, "thread_drop", 8);
            CollectionAssert.IsSubsetOf(new[] { "pin", "weave", "pull", "sway", "snap" }, laid.Select(l => l.Id).ToList());
        }

        [Test]
        public void ThreadsAreNeverManyAndNeverLong()
        {
            var world = Crypt(out var boss, out var player, 3);
            int most = 0, tick = 0;
            foreach (string attack in new[] { "leg_stab", "silk_ripple", "leg_stab", "silk_ripple" })
                Strike(world, boss, player, attack, 6, () =>
                {
                    // Round the room, so that each stab drives its peg elsewhere.
                    player.Position = boss.Home + Vec2.FromAngle(tick++ * 0.03f) * 7;
                    most = Math.Max(most, Threads(boss).Pegs.Count);
                });
            Assert.AreEqual(World.MostPegs, most);
            Strike(world, boss, player, "silk_ripple", 1.2f);
            Assert.IsNotEmpty(Threads(boss).Pegs);
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            Run(world, World.PegSeconds + 1);
            Assert.IsEmpty(Threads(boss).Pegs);
            Assert.AreEqual(0, boss.Floor.Spoilt);
        }
    }
}

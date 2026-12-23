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

        static BossBeat Beat(Boss boss, string attack, string beat) => boss.Definition.Attacks.First(a => a.Id == attack).Beats.First(b => b.Id == beat);

        // Pegs straight away, count of them round her home.
        static void Drive(World world, Boss boss, int count, float far)
        {
            Threads(boss).Pegs.Clear();
            for (int i = 0; i < count; i++)
            {
                var at = boss.Home + Vec2.FromAngle(i * 2 * MathF.PI / count) * far;
                Threads(boss).Pegs.Add(new World.SilkPeg { X = (int)MathF.Floor(at.X), Y = (int)MathF.Floor(at.Y), Since = world.Tick });
            }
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
            var spots = Threads(boss).Spots(Beat(boss, "fang", "pull"), 0, player);
            Assert.AreEqual(3, spots.Count);
            foreach (var spot in spots)
            {
                Assert.IsTrue(pegs.Any(p => Vec2.Distance(p, spot.At) < 0.01f));
                Assert.Greater(Vec2.Dot(spot.Way, (player.Position - spot.At).Normalized), 0.999f);
            }
        }

        [Test]
        public void ASwayIsABandAsFarFromThePegAsOneStandsAndASnapEndsTheThread()
        {
            var world = Crypt(out var boss, out var player, 2);
            var laid = Strike(world, boss, player, "silk_net", 5.5f);
            var sways = laid.Where(l => l.Id == "sway").ToList();
            Assert.AreEqual(12, sways.Count, "four pegs, three times");
            foreach (var sway in sways)
            {
                float far = Vec2.Distance(sway.Mark.Position, sway.Stood);
                Assert.AreEqual(HazardShape.Ring, sway.Mark.Shape);
                Assert.That(far, Is.InRange(sway.Mark.Width, sway.Mark.Size));
                Assert.AreEqual(far, (sway.Mark.Width + sway.Mark.Size) / 2, 0.1f, "as much ground nearer as farther");
            }
            Assert.AreEqual(4, laid.Count(l => l.Id == "snap"));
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
            var laid = Strike(world, boss, player, "venom_pool", 5.5f);
            Assert.AreEqual(5, laid.Count(l => l.Id == "weave"), "one from each peg to the next");
            Assert.AreEqual(5, laid.Count(l => l.Id == "swell"), "leaking first, and staying");
            Assert.AreEqual(5, laid.Count(l => l.Id == "knot"));
            Assert.IsEmpty(Threads(boss).Pegs);
        }

        [Test]
        public void ALaceCrossesTheWebToThePegOpposite()
        {
            var world = Crypt(out var boss, out var player, 2);
            var lace = Beat(boss, "web_shot", "lace");
            Drive(world, boss, 3, 7);
            Assert.IsEmpty(Threads(boss).Spots(lace, 0, player), "three pegs have none opposite");
            Drive(world, boss, 5, 7);
            var spots = Threads(boss).Spots(lace, 0, player);
            Assert.AreEqual(5, spots.Count, "a star");
            var pegs = Threads(boss).Pegs.Select(p => p.At).ToList();
            foreach (var spot in spots)
            {
                var others = pegs.Where(p => Vec2.Distance(p, spot.At) > 0.1f).OrderBy(p => Vec2.Distance(p, spot.At)).ToList();
                Assert.IsTrue(others.Skip(2).Any(p => Vec2.Dot(spot.Way, (p - spot.At).Normalized) > 0.999f), "past its neighbours");
            }
        }

        // The venom goes down each thread a step at a time, and is at the one it is tied to at the last.
        [Test]
        public void AReelRunsDownTheThreadToWhomeverItIsTiedTo()
        {
            var world = Crypt(out var boss, out var player, 3);
            var reel = Beat(boss, "venom_spit", "reel");
            Drive(world, boss, 5, 8);
            var pegs = Threads(boss).Pegs.Select(p => p.At).ToList();
            var before = pegs.Select(p => 0f).ToList();
            for (int run = 0; run < reel.Again; run++)
            {
                var spots = Threads(boss).Spots(reel, run, player);
                Assert.AreEqual(5, spots.Count);
                for (int i = 0; i < 5; i++)
                {
                    float gone = Vec2.Distance(pegs[i], spots[i].At);
                    Assert.Greater(gone, before[i]);
                    before[i] = gone;
                    if (run == reel.Again - 1) Assert.Less(Vec2.Distance(spots[i].At, player.Position), 0.05f);
                }
            }
        }

        // A lump of the silk goes down the thread a stretch at a time, past whoever is at the end and on to the wall, and
        // each time along the thread as it lies by then.
        [Test]
        public void ARushRunsDownTheThreadPastWhomeverItIsTiedTo()
        {
            var world = Crypt(out var boss, out var player, 2);
            var rush = Beat(boss, "silk_ripple", "rush");
            Drive(world, boss, 4, 8);
            var pegs = Threads(boss).Pegs.Select(p => p.At).ToList();
            var reached = pegs.Select(_ => 0f).ToList();
            // A stretch stopped short by the wall leaves the next one to start further on.
            var whole = pegs.Select(_ => true).ToList();
            for (int run = 0; run < rush.Again; run++)
            {
                player.Position = boss.Home + new Vec2(run - 1, -2);
                foreach (var spot in Threads(boss).Spots(rush, run, player))
                {
                    int i = pegs.FindIndex(p => Vec2.Distance(p + spot.Way * Vec2.Distance(p, spot.At), spot.At) < 0.05f && Vec2.Dot(spot.Way, (player.Position - p).Normalized) > 0.999f);
                    Assert.GreaterOrEqual(i, 0, "on a thread as it lies now");
                    float from = Vec2.Distance(pegs[i], spot.At);
                    if (whole[i]) Assert.LessOrEqual(from, reached[i] + 0.01f, "nothing left out between two stretches");
                    Assert.Greater(from + spot.Size, reached[i]);
                    reached[i] = from + spot.Size;
                    whole[i] = spot.Size > rush.Size - 0.01f;
                }
            }
            for (int i = 0; i < pegs.Count; i++) Assert.Greater(reached[i], Vec2.Distance(pegs[i], player.Position) + 2, "past the one it is tied to");
        }

        // With threads about already she uses those, and drives only what is wanting of four.
        [Test]
        public void SheMendsOnlyWhatIsWantingOfHerWeb()
        {
            var world = Crypt(out var boss, out var player, 2);
            var mend = Beat(boss, "silk_ripple", "mend");
            Assert.AreEqual(4, Threads(boss).Spots(mend, 0, player).Count, "none about");
            Drive(world, boss, 2, 8);
            Assert.AreEqual(2, Threads(boss).Spots(mend, 0, player).Count);
            Drive(world, boss, 5, 8);
            Assert.IsEmpty(Threads(boss).Spots(mend, 0, player));

            Drive(world, boss, 2, 8);
            var kept = Threads(boss).Pegs.Select(p => p.At).ToList();
            var laid = Strike(world, boss, player, "silk_ripple", 4.5f);
            Assert.AreEqual(2, laid.Count(l => l.Id == "mend"));
            CollectionAssert.IsSubsetOf(kept, Threads(boss).Pegs.Select(p => p.At).ToList());
            Assert.IsFalse(laid.Any(l => l.Mark.Shape == HazardShape.Ring), "rings are the net's alone");
        }

        // Four legs at a time laid side by side, never eight ways at once, and her threads run from their feet.
        [Test]
        public void TheEightLegsComeDownFourAndFourAndAreThePegs()
        {
            var world = Crypt(out var boss, out var player, 3);
            var laid = Strike(world, boss, player, "eight_legs", 6);
            foreach (string side in new[] { "leg", "leg2" })
            {
                var legs = laid.Where(l => l.Id == side).ToList();
                Assert.AreEqual(4, legs.Count);
                foreach (var leg in legs) Assert.Greater(Vec2.Dot(leg.Mark.Direction, legs[0].Mark.Direction), 0.999f, "side by side");
            }
            Assert.Less(Vec2.Dot(laid.First(l => l.Id == "leg").Mark.Direction, laid.First(l => l.Id == "leg2").Mark.Direction), -0.9f, "one side of her and then the other");
            Assert.AreEqual(4, laid.Count(l => l.Id == "pin" || l.Id == "pin2"));
            Assert.AreEqual(2, laid.Count(l => l.Id == "pull"), "the first side is drawn while the other is still on its way");
            Assert.AreEqual(8, laid.Count(l => l.Id == "pull2"), "and then two from every foot");
            Assert.AreEqual(4, laid.Count(l => l.Id == "knot"));
            Assert.IsEmpty(Threads(boss).Pegs);
        }

        // The net falls with the drop (follow), and has beats of its own: they are not what she is at then.
        [Test]
        public void TheNetLaidWithADropDoesNotCutTheDropsBeatsShort()
        {
            var world = Crypt(out var boss, out var player, 2);
            var laid = Strike(world, boss, player, "thread_drop", 8);
            CollectionAssert.IsSubsetOf(new[] { "pin", "weave", "pull", "crash", "snap" }, laid.Select(l => l.Id).ToList());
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

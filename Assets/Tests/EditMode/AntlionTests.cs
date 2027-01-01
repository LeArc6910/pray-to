using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The antlion's running sand (Docs/BossPersonality.md 1, World.Antlion.cs): what it loosens turns down the funnel while
    // it is marked, all of it one way round, and strikes where it has come to; the antlion itself never leaves its pit.
    public partial class AntlionTests
    {
        static readonly string[] Attacks = { "bite", "sand_jet", "pit", "sand_trail", "mound", "drag_bite", "quicksand", "sand_fountain", "maw", "swallow" };

        static World Pit(out Boss boss, out Player player, int phase = 3, ulong seed = 7)
        {
            var definition = Bosses.Staged.Find("antlion");
            var map = WorldGenerator.ArenaSample(definition.Arena.Kind, definition.Arena.Shape, seed, out var shape);
            var world = new World(map, TileMap.Center(map.Width / 2, 2), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            boss = world.PlaceBoss(definition, shape);
            player = world.AddPlayer("a", new Equipment());
            player.Position = boss.Home + new Vec2(0, -5);
            world.WakeNow(boss);
            Run(world, 6);
            boss.Phase = phase;
            boss.State = BossState.Recover;
            boss.StateTicks = World.Ticks(60);
            // What it had begun on waking falls first.
            Run(world, 7);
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

        // How a mark lay at one step.
        readonly struct Lay
        {
            public readonly Vec2 At, Way;
            public readonly float Size, Width;
            public readonly bool Over;

            public Lay(Hazard mark, bool over) => (At, Way, Size, Width, Over) = (mark.Position, mark.Direction, mark.Size, mark.Width, over);
        }

        sealed class Seen
        {
            public string Beat;
            public Hazard Mark;
            public readonly List<Lay> Path = new List<Lay>();
            public Lay First => Path[0];
            public Lay Last => Path[Path.Count - 1];
            // How far its sand went: of a wave, how far it closed, or what is left within it; of a chute, how far its top was swept.
            public float Ran => Beat == "ripple" ? First.Size - Last.Size : Shutting.Contains(Beat) ? MathF.Abs(First.Width - Last.Width) : Sweeping.Contains(Beat) ? MathF.Abs(Round(First.Way, Last.Way)) * Last.Size : Vec2.Distance(First.At, Last.At);
        }

        // From one way to another, against the clock.
        static float Round(Vec2 from, Vec2 to) => MathF.Atan2(from.X * to.Y - from.Y * to.X, Vec2.Dot(from, to));

        // One attack and nothing after it: every mark of its beats, with how it lay at each step and whether over the player.
        static List<Seen> Strike(World world, Boss boss, string attack, float seconds = 13, Action each = null)
        {
            var marks = new Dictionary<int, Seen>();
            Assert.IsTrue(world.ForceAttack(boss, attack), attack);
            Run(world, seconds, () =>
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                foreach (var hazard in world.Hazards)
                {
                    if (hazard.Beat == 0 || world.Tick > hazard.ResolveTick) continue;
                    if (!marks.TryGetValue(hazard.Id, out var seen)) marks[hazard.Id] = seen = new Seen { Beat = boss.Attack.BeatAt(hazard.Beat).Id.TrimEnd('1', '2', '3', '4', '5', '6', '7', '8', '9'), Mark = hazard };
                    seen.Path.Add(new Lay(hazard, world.StrikesAt(hazard, world.Players[0].Position)));
                }
                each?.Invoke();
            });
            return marks.Values.ToList();
        }

        static readonly string[] Running = { "heap", "spill", "arm", "coil", "ripple", "chute", "sluice", "tongue", "slough", "gush", "spout", "jaw" };
        // Waves of which only the inner rim goes; what is swept about the pit's middle; and what goes up the slope again.
        static readonly string[] Shutting = { "gush", "jaw" }, Sweeping = { "chute", "spout" }, SpatOut = { "gush", "spout" };

        [Test]
        public void LooseSandRunsDownIntoThePitSlowerThanAWalk([ValueSource(nameof(Attacks))] string attack)
        {
            var world = Pit(out var boss, out _);
            var marks = Strike(world, boss, attack);
            Assert.That(marks.Count(m => Running.Contains(m.Beat)), Is.GreaterThan(0), "some of it runs");
            foreach (var mark in marks)
            {
                if (!Running.Contains(mark.Beat))
                {
                    Assert.That(mark.Ran, Is.LessThan(0.01f), $"{mark.Beat} stays where it is marked");
                    continue;
                }
                for (int i = 1; i < mark.Path.Count; i++)
                {
                    var (was, now) = (mark.Path[i - 1], mark.Path[i]);
                    // The middle of a wave's band goes at that pace, its outer rim a little faster.
                    float went = mark.Beat == "ripple" ? (was.Size + was.Width - now.Size - now.Width) / 2 : Shutting.Contains(mark.Beat) ? MathF.Abs(was.Width - now.Width) : Sweeping.Contains(mark.Beat) ? MathF.Abs(Round(was.Way, now.Way)) * Math.Min(now.Size, 13) : Vec2.Distance(was.At, now.At);
                    Assert.That(went, Is.LessThanOrEqualTo(World.RunningSand.Speed * World.TickSeconds * 1.25f), $"{mark.Beat} does not jump");
                }
                // The pit's own run into that pit, wherever it was thrown; a chute is swept over the slope from rim to pit.
                if (mark.Beat == "sluice" || Sweeping.Contains(mark.Beat) || mark.Ran < 0.5f) continue;
                if (mark.Beat == "ripple") Assert.That(mark.Last.Size, Is.LessThan(mark.First.Size), "closes");
                else if (mark.Beat == "jaw") Assert.That(mark.Last.Width, Is.LessThan(mark.First.Width), "shuts");
                else if (mark.Beat == "gush") Assert.That(mark.Last.Width, Is.GreaterThan(mark.First.Width), "spat out");
                else Assert.That(Vec2.Distance(mark.Last.At, boss.Home), Is.LessThan(Vec2.Distance(mark.First.At, boss.Home)), $"{mark.Beat} runs downhill");
            }
            Assert.That(marks.Where(m => Running.Contains(m.Beat)).Max(m => m.Ran), Is.GreaterThan(1.5f), "far enough to be seen running");
        }

        // What there is to read: one look at which way the first of it turns tells the way out from all the rest.
        [Test]
        public void AllOfAnAttackTurnsTheSameWayRoundThePit([ValueSource(nameof(Attacks))] string attack)
        {
            var ways = new HashSet<int>();
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var world = Pit(out var boss, out _, 3, seed);
                int side = 0;
                foreach (var mark in Strike(world, boss, attack))
                {
                    if (!Running.Contains(mark.Beat) || mark.Beat == "ripple" || Shutting.Contains(mark.Beat) || mark.Ran < 0.5f) continue;
                    // The pit's own turn about that pit: by which way they point.
                    float round = mark.Beat == "sluice" || Sweeping.Contains(mark.Beat) ? Round(mark.First.Way, mark.Last.Way) : Round(mark.First.At - boss.Home, mark.Last.At - boss.Home);
                    Assert.That(MathF.Abs(round), Is.GreaterThan(0.02f), $"{mark.Beat} turns");
                    // Spat out it goes back round.
                    if (SpatOut.Contains(mark.Beat)) round = -round;
                    if (side == 0) side = MathF.Sign(round);
                    Assert.AreEqual(side, MathF.Sign(round), $"{mark.Beat}, seed {seed}");
                }
                if (side != 0) ways.Add(side);
            }
            if (attack == "mound" || attack == "quicksand") Assert.AreEqual(0, ways.Count, "only waves run");
            else Assert.AreEqual(2, ways.Count, "now one way, now the other");
        }

        [Test]
        public void NoneBreaksLooseOutsideTheRoom([ValueSource(nameof(Attacks))] string attack)
        {
            for (ulong seed = 1; seed <= 4; seed++)
            {
                var world = Pit(out var boss, out var player, 3, seed);
                // Near the rim, where there is least slope left above.
                player.Position = boss.Home + new Vec2(0, -(boss.ArenaRadius - 2));
                foreach (var mark in Strike(world, boss, attack))
                    if (mark.Ran > 0.01f && mark.Beat != "ripple" && !Shutting.Contains(mark.Beat)) Assert.That(Vec2.Distance(mark.First.At, boss.Home), Is.LessThanOrEqualTo(boss.ArenaRadius + 0.3f), mark.Beat);
            }
        }

        [Test]
        public void ItCatchesWhoeverStandsStillThoughItIsFirstSeenClearOfThem([Values("sand_jet", "sand_trail")] string attack)
        {
            var world = Pit(out var boss, out var player);
            var at = player.Position;
            var caught = Strike(world, boss, attack, 10, () => player.Position = at).Where(m => Running.Contains(m.Beat) && m.Last.Over).ToList();
            Assert.That(caught.Count, Is.GreaterThan(0), "one of the lumps comes to a stop on them");
            Assert.That(caught.Any(m => !m.First.Over), "that was not over them when it broke loose");
        }

        // What tells it from any other boss's rings: it is no wider one after another, it shuts on the player.
        [Test]
        public void AWaveClosesFromTheRimOnWhereThePlayerStands([Values(5, 7, 9)] int off)
        {
            var world = Pit(out var boss, out var player);
            var at = player.Position = boss.Home + new Vec2(0, -off);
            var waves = Strike(world, boss, "sand_trail", 10, () => player.Position = at).Where(m => m.Beat == "ripple").ToList();
            Assert.AreEqual(1, waves.Count);
            Assert.That(waves[0].Last.Over, "shut on them");
            Assert.That(waves[0].First.Size, Is.GreaterThan(waves[0].Last.Size + 1.5f), "from well outside");
            Assert.That((waves[0].Last.Size + waves[0].Last.Width) / 2, Is.EqualTo(off).Within(0.15f), "its middle over them");
        }

        // The arms are trains of lumps, small at the lip and big at the rim: no straight wall of a line.
        [Test]
        public void AnArmIsATrainOfLumpsBiggerTheFurtherOutAndTheSecondFallsBetweenTheFirst()
        {
            var world = Pit(out var boss, out var player);
            var at = player.Position;
            var arms = Strike(world, boss, "sand_trail", 10, () => player.Position = at).Where(m => m.Beat == "arm").GroupBy(m => m.Mark.Beat).ToList();
            Assert.AreEqual(3, arms.Count);
            foreach (var arm in arms)
            {
                var lumps = arm.OrderBy(m => Vec2.Distance(m.Last.At, boss.Home)).ToList();
                Assert.That(lumps[lumps.Count - 1].Last.Size, Is.GreaterThan(lumps[0].Last.Size * 1.5f));
            }
            foreach (var second in arms[1])
                Assert.That(arms[0].Min(m => Vec2.Distance(m.Last.At, second.Last.At)), Is.GreaterThan(2), "not where the first fell");
        }

        // Its own body: under the sand from one side of its pit to another, never up the slope after anybody.
        [Test]
        public void ItNeverClimbsOutOfItsPit([ValueSource(nameof(Attacks))] string attack, [Values(1, 2, 3)] int phase)
        {
            var world = Pit(out var boss, out var player, phase);
            if (!boss.Definition.Attacks.Single(a => a.Id == attack).Phases.Contains(phase) && boss.Definition.Attacks.Single(a => a.Id == attack).Phases.Count > 0) return;
            float out_ = 0;
            Strike(world, boss, attack, 13, () => out_ = Math.Max(out_, Vec2.Distance(boss.Position, boss.Home)));
            Assert.That(out_, Is.LessThanOrEqualTo(World.RunningSand.Mouth(phase)));
        }

        [Test]
        public void ItsPitIsWiderEachPhase()
        {
            Assert.Greater(World.RunningSand.Mouth(2), World.RunningSand.Mouth(1));
            Assert.Greater(World.RunningSand.Mouth(3), World.RunningSand.Mouth(2));
        }

        // At most of what it does it is gone under the sand to the side of its pit away from them, and has to be gone round
        // to. (Its bite and its jet of sand come from where it lies.)
        [Test]
        public void AsItStrikesItIsGoneToTheFarSideOfItsPit([Values("drag_bite", "sand_trail")] string attack, [Values(2, 3)] int phase)
        {
            var world = Pit(out var boss, out var player, phase);
            var side = new Vec2(0, -1);
            boss.Position = boss.Home + side * 3;
            player.Position = boss.Home + side * 5;
            float least = 1;
            Strike(world, boss, attack, 1.5f, () => least = Math.Min(least, Vec2.Dot(boss.Position - boss.Home, side)));
            Assert.Less(least, -2, attack);
            Assert.Greater(least, -4.5f, attack);
        }

        [Test]
        public void ItComesUpAtThePlayersSideOfThePitBeforeItStrikesAgain()
        {
            var world = Pit(out var boss, out var player);
            foreach (var side in new[] { new Vec2(0, 1), new Vec2(1, 0), new Vec2(-1, 0) })
            {
                player.Position = boss.Home + side * 10;
                boss.State = BossState.Recover;
                boss.StateTicks = World.Ticks(0.6f);
                // To the last of its rest, before it has begun on the next.
                while (boss.State == BossState.Recover && boss.StateTicks > 1) Run(world, World.TickSeconds);
                Assert.AreEqual(BossState.Recover, boss.State);
                Assert.That(Vec2.Dot((boss.Position - boss.Home).Normalized, side), Is.GreaterThan(0.95f), $"{side.X} {side.Y}");
                Assert.That(Vec2.Distance(boss.Position, boss.Home), Is.GreaterThan(2));
                Strike(world, boss, "bite", 6);
            }
        }

        [Test]
        public void WhatItCallsSlidesDownWithTheSand()
        {
            var world = Pit(out var boss, out _);
            Assert.IsTrue(world.ForceAttack(boss, "call_scorpions"));
            // Their own legs apart: they lie where they are put.
            Run(world, 1.5f, () =>
            {
                if (boss.State == BossState.Recover) boss.StateTicks = Math.Max(boss.StateTicks, World.Ticks(5));
                foreach (var one in world.Enemies) one.Afflictions.StunTicks = World.Ticks(60);
            });
            var brood = world.Enemies.Where(e => e.FromBoss && e.Definition.Id == "sand_scorpion").ToList();
            Assert.AreEqual(3, brood.Count);
            foreach (var one in brood) Assert.That(Vec2.Distance(one.Position, boss.Home), Is.GreaterThan(World.RunningSand.Mouth(3)), "from up at the rim");
            var from = brood.ToDictionary(e => e.Id, e => e.Position);
            Run(world, 1);
            foreach (var one in brood) Assert.That(Vec2.Distance(one.Position, from[one.Id]), Is.LessThan(0.3f), "lie still while the sand does");
            Strike(world, boss, "sand_trail", 6);
            foreach (var one in brood)
            {
                Assert.That(Vec2.Distance(one.Position, boss.Home), Is.LessThan(Vec2.Distance(from[one.Id], boss.Home) - 1), "carried down");
                Assert.That(Vec2.Distance(one.Position, from[one.Id]), Is.GreaterThan(1.5f));
            }
        }

        // What a page of marks can hold (BossBeatsTests asks the sheet; this what the device lays).
        [Test]
        public void NoMoreMarksAtOnceThanCanBeRead([ValueSource(nameof(Attacks))] string attack)
        {
            var world = Pit(out var boss, out _);
            int most = 0;
            Strike(world, boss, attack, 13, () => most = Math.Max(most, world.Hazards.Count(h => h.Beat != 0 && world.Tick <= h.ResolveTick)));
            Assert.That(most, Is.InRange(1, 16));
        }

        [Test]
        public void NothingGoesOnRunningOnceTheAttackIsOver([ValueSource(nameof(Attacks))] string attack)
        {
            var world = Pit(out var boss, out _);
            var sand = (World.RunningSand)boss.Device;
            int most = 0;
            Strike(world, boss, attack, 13, () => most = Math.Max(most, sand.Running));
            Assert.That(most, Is.GreaterThan(0));
            Assert.AreEqual(0, sand.Running);
        }

        [Test]
        public void TheSandComesToRestTheSameForEveryone([Values("sand_trail", "maw")] string attack)
        {
            List<Vec2> Ends()
            {
                var world = Pit(out var boss, out _);
                return Strike(world, boss, attack).Select(m => m.Last.At).ToList();
            }
            CollectionAssert.AreEqual(Ends(), Ends());
        }
    }
}

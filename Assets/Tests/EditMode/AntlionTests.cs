using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The antlion's running sand (Docs/BossRemake.md 4, World.Antlion.cs): what it loosens runs down the funnel while it is
    // marked and strikes where it has come to, so standing still is what it catches.
    public class AntlionTests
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

        sealed class Seen
        {
            public string Beat;
            public Hazard Mark;
            public readonly List<Vec2> Path = new List<Vec2>();
            public Vec2 Middle(Vec2 at) => Mark.Shape == HazardShape.Line ? at + Mark.Direction * (Mark.Size / 2) : at;
            public float Ran => Vec2.Distance(Path[0], Path[Path.Count - 1]);
        }

        // One attack and nothing after it: every mark of its beats, with where it was at each step.
        static List<Seen> Strike(World world, Boss boss, string attack, float seconds = 10, Action each = null)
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
                    seen.Path.Add(hazard.Position);
                }
                each?.Invoke();
            });
            return marks.Values.ToList();
        }

        static readonly string[] Running = { "slip", "heap", "tongue", "bank", "round", "sluice", "wave", "crest", "pile" };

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
                    Assert.That(Vec2.Distance(mark.Path[i - 1], mark.Path[i]), Is.LessThanOrEqualTo(World.RunningSand.Speed * World.TickSeconds * 1.2f), $"{mark.Beat} does not jump");
                // The pit's own three run into that pit, wherever it was thrown.
                if (mark.Beat == "sluice" || mark.Ran < 0.5f) continue;
                Assert.That(Vec2.Distance(mark.Middle(mark.Path[mark.Path.Count - 1]), boss.Home), Is.LessThan(Vec2.Distance(mark.Middle(mark.Path[0]), boss.Home)), $"{mark.Beat} runs downhill");
            }
            Assert.That(marks.Where(m => Running.Contains(m.Beat)).Max(m => m.Ran), Is.GreaterThan(1.5f), "far enough to be seen running");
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
                    if (mark.Ran > 0.01f) Assert.That(Vec2.Distance(mark.Middle(mark.Path[0]), boss.Home), Is.LessThanOrEqualTo(boss.ArenaRadius + 0.3f), mark.Beat);
            }
        }

        [Test]
        public void ItCatchesWhoeverStandsStillThoughItIsFirstSeenClearOfThem()
        {
            var world = Pit(out var boss, out var player);
            var at = player.Position;
            var marks = Strike(world, boss, "sand_trail", 10, () => player.Position = at);
            bool Over(Seen mark, Vec2 from)
            {
                var off = at - mark.Middle(from);
                return MathF.Abs(off.X * mark.Mark.Direction.X + off.Y * mark.Mark.Direction.Y) <= mark.Mark.Size / 2 && MathF.Abs(off.X * mark.Mark.Direction.Y - off.Y * mark.Mark.Direction.X) <= mark.Mark.Width / 2;
            }
            var caught = marks.Where(m => Over(m, m.Path[m.Path.Count - 1])).ToList();
            Assert.That(caught.Count, Is.GreaterThan(0), "one of the slabs comes to a stop on them");
            Assert.That(caught.Any(m => !Over(m, m.Path[0])), "that was not over them when it broke loose");
        }

        // What tells it from bars laid side by side: they come from three sides of the slope, with ways through between
        // them where they break loose and none left where they come to rest.
        [Test]
        public void AWaveClosesOnThePitAsItRunsDown([Values(5, 7)] int off)
        {
            var world = Pit(out var boss, out var player);
            player.Position = boss.Home + new Vec2(0, -off);
            var at = player.Position;
            var slabs = Strike(world, boss, "sand_trail", 10, () => player.Position = at).Where(m => m.Beat == "wave").Take(3).ToList();
            Assert.AreEqual(3, slabs.Count);
            // Between the ends that face each other, of one and the next.
            float Gap(int i, Func<Seen, Vec2> where)
            {
                (Hazard one, Hazard next) = (slabs[i].Mark, slabs[i + 1].Mark);
                Vec2[] Ends(Hazard slab, Vec2 from) => new[] { from, from + slab.Direction * slab.Size };
                return Ends(one, where(slabs[i])).Min(a => Ends(next, where(slabs[i + 1])).Min(b => Vec2.Distance(a, b)));
            }
            for (int i = 0; i < 2; i++)
            {
                Assert.That(Gap(i, m => m.Path[0]), Is.GreaterThan(1), "a way through where they break loose");
                Assert.That(Gap(i, m => m.Path[m.Path.Count - 1]), Is.LessThan(0.2f), "shut where they come to rest");
                Assert.That(MathF.Abs(Vec2.Dot(slabs[i].Mark.Direction, slabs[i + 1].Mark.Direction)), Is.LessThan(0.9f), "not side by side");
            }
        }

        [Test]
        public void WhatTheWavesBringDownPilesUpOnTheLipOfThePit()
        {
            var world = Pit(out var boss, out _);
            var ridges = Strike(world, boss, "sand_trail").Where(m => m.Beat == "pile").ToList();
            Assert.AreEqual(3, ridges.Count);
            foreach (var ridge in ridges)
            {
                Assert.That(Vec2.Distance(ridge.Middle(ridge.Path[ridge.Path.Count - 1]), boss.Home), Is.EqualTo(3.2f).Within(0.15f));
                Assert.That(ridge.Ran, Is.GreaterThan(1.5f), "run down to it");
            }
        }

        [Test]
        public void NothingGoesOnRunningOnceTheAttackIsOver([ValueSource(nameof(Attacks))] string attack)
        {
            var world = Pit(out var boss, out _);
            var sand = (World.RunningSand)boss.Device;
            int most = 0;
            Strike(world, boss, attack, 12, () => most = Math.Max(most, sand.Running));
            Assert.That(most, Is.GreaterThan(0));
            Assert.AreEqual(0, sand.Running);
        }

        [Test]
        public void TheSandComesToRestTheSameForEveryone([Values("sand_trail", "maw")] string attack)
        {
            List<Vec2> Ends()
            {
                var world = Pit(out var boss, out _);
                return Strike(world, boss, attack).Select(m => m.Path[m.Path.Count - 1]).ToList();
            }
            CollectionAssert.AreEqual(Ends(), Ends());
        }
    }
}

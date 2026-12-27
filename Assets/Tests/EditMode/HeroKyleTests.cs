using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Hero Kyle (EB2, Docs/EndgameBosses.md 2.4) as the sheets have him: how he reads the way one rolls, the
    // answer from his stance, his two finishers (World.HeroKyle.cs), the clearing behind his hut and what he leaves. How
    // hard each of his attacks is to stand under is BossBeatsTests'; echoes and the dawn are BossEchoTests.
    public class HeroKyleTests
    {
        static readonly Vec2 Home = TileMap.Center(20, 22);

        static World Fight(out Boss kyle, out Player player, ulong seed = 7, WorldDifficulty difficulty = WorldDifficulty.Normal, Equipment wearing = null)
        {
            var world = new World(Maps.Room(44), TileMap.Center(20, 5), Monsters.Shipped, seed, new WorldConfig { EnemyTarget = 0, Difficulty = difficulty }, Gear.Data);
            kyle = world.PlaceBoss(Bosses.Staged.Find("hero_kyle"), Home, 10.5f);
            player = world.AddPlayer("a", wearing);
            player.Position = Home + new Vec2(0, -5);
            world.WakeNow(kyle);
            Run(world, 6);
            Assert.AreNotEqual(BossState.Dormant, kyle.State);
            return world;
        }

        static List<SimEvent> Run(World world, float seconds, Action each = null, bool shielded = true)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                if (shielded) foreach (var player in world.Players) { player.HolyShield = 1000000; player.HolyShieldTicks = 9; }
                world.Step();
                each?.Invoke();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static BossAttack Attack(string id) => Bosses.Staged.Find("hero_kyle").Attacks.Single(a => a.Id == id);

        static List<BossProp> Dummies(World world, Boss kyle) => world.Props.Where(p => p.Owner == kyle.Id && p.Kind == PropKind.Pillar).ToList();

        [Test]
        public void EveryAttackIsMarkedAndTheFinishersAreTwo()
        {
            var kyle = Bosses.Staged.Find("hero_kyle");
            Assert.IsFalse(kyle.Attacks.Any(a => a.Warning == AttackWarning.Hidden));
            CollectionAssert.AreEquivalent(new[] { "flash", "last_day" }, kyle.Attacks.Where(a => a.Warning == AttackWarning.Strong).Select(a => a.Id));
            CollectionAssert.AreEquivalent(new[] { "mad_general", "shrine_samurai", "black_knight", "lava_titan", "void_lord" }, kyle.Attacks.Where(a => a.EchoOf != null).Select(a => a.EchoOf.Id));
        }

        // And not only in the sheet: the marks lie on the floor by the middle of the wind-up, his stance's too.
        [Test]
        public void EveryAttackLaysItsMarkWhileItWindsUp()
        {
            foreach (var attack in Bosses.Staged.Find("hero_kyle").Attacks)
            {
                var world = Fight(out var kyle, out var player);
                Assert.IsTrue(world.ForceAttack(kyle, attack.Id), attack.Id);
                Run(world, attack.Telegraph * 0.5f);
                Assert.AreEqual(BossState.Telegraph, kyle.State, attack.Id);
                Assert.IsTrue(world.Hazards.Any(h => h.Source == kyle.Id && h.StartTick <= world.Tick), $"{attack.Id}: marked");
            }
        }

        [Test]
        public void TheFlashIsShelteredBehindADummyAndCutsItDown()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var world = Fight(out var kyle, out var player, seed);
                Assert.IsTrue(world.ForceAttack(kyle, "flash"));
                world.Step();
                var stroke = world.Hazards.Single(h => h.Source == kyle.Id && h.Fells);
                var inWay = Dummies(world, kyle).Where(d => stroke.Contains(d.Position, 0)).ToList();
                Assert.IsNotEmpty(inWay, $"seed {seed}: something to hide behind");
                Assert.AreEqual(inWay.Count, world.Hazards.Count(h => h.Safe), "its shade is marked green");
                // Behind it, not a scratch from the stroke; what follows it knows no shelter, so only as far as that.
                var behind = inWay[0].Position + stroke.Direction * (inWay[0].Radius + World.PlayerRadius + 0.3f);
                var events = Run(world, Attack("flash").Telegraph + 0.1f, () => player.Position = behind, false);
                Assert.IsFalse(events.Any(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == kyle.Id), $"seed {seed}: sheltered");
                Assert.IsFalse(Dummies(world, kyle).Any(d => inWay.Any(w => w.Id == d.Id)), $"seed {seed}: cut in two");
            }
        }

        [Test]
        public void TheFlashStrikesWhoStandsInTheOpen()
        {
            var world = Fight(out var kyle, out var player);
            Assert.IsTrue(world.ForceAttack(kyle, "flash"));
            world.Step();
            var stroke = world.Hazards.Single(h => h.Source == kyle.Id && h.Fells);
            // At its near end, before anything that stands in it.
            var open = stroke.Position + stroke.Direction * 4;
            player.Health = player.Stats.MaxHealth;
            var events = Run(world, Attack("flash").Telegraph + 0.1f, () => player.Position = open, false);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == kyle.Id));
        }

        // ---- The way one rolls ----

        static readonly Vec2 Toward = new Vec2(0, 1), Away = new Vec2(0, -1), Left = new Vec2(-1, 0), Right = new Vec2(1, 0);

        // Rolls once each way from the same place south of him.
        static void Rolls(World world, Boss kyle, Player player, params Vec2[] ways)
        {
            foreach (var way in ways)
            {
                // He follows her about, and only reads who is in his arena.
                kyle.Position = Home;
                player.Position = kyle.Position + new Vec2(0, -5);
                Assert.IsTrue(world.Roll(player.Id, way));
                // The host is told of the roll; the feet are the client's (World.MovePlayer).
                Run(world, 1, () => { if (player.Rolling) player.Position += player.RollDirection * World.RollSpeed * World.TickSeconds; });
            }
            kyle.Position = Home;
        }

        [Test]
        public void HeReadsTheWayMostOfTheLastThreeRollsWent()
        {
            foreach (var (ways, read) in new[]
            {
                (new Vec2[0], RollHabit.Away),
                (new[] { Toward }, RollHabit.Toward),
                (new[] { Left, Right, Left }, RollHabit.Left),
                (new[] { Right, Right, Toward }, RollHabit.Right),
                // All unlike: the newest. A fourth pushes out the first.
                (new[] { Left, Right, Toward }, RollHabit.Toward),
                (new[] { Left, Left, Right, Right }, RollHabit.Right),
            })
            {
                var world = Fight(out var kyle, out var player);
                Rolls(world, kyle, player, ways);
                Assert.AreEqual(read, World.HabitOf(player), string.Join(" ", ways));
                Run(world, 0.2f);
                Assert.AreEqual(read, kyle.Habit, "and his blade's tip shows it");
                Assert.AreEqual((int)read, World.BossAim(kyle), "to every screen");
            }
        }

        [Test]
        public void HisReadingCutCoversWhereThatRollWouldEnd()
        {
            foreach (var way in new[] { Toward, Away, Left, Right })
            {
                var world = Fight(out var kyle, out var player);
                Rolls(world, kyle, player, way);
                kyle.Phase = 2;
                player.Position = kyle.Position + new Vec2(0, -5);
                Assert.IsTrue(world.ForceAttack(kyle, "read"));
                var first = world.Hazards.First(h => h.Source == kyle.Id && h.Beat == 1 && h.StartTick == world.Tick);
                Assert.IsTrue(first.Contains(player.Position + way * World.RollDistance, 0), way.ToString());
            }
        }

        // ---- His feet ----

        // The second cut is made from where he has stepped to: beside one who rolls aside, right before one who rolls
        // back, further off from one who rolls in. The roll read ends in it.
        [Test]
        public void HeStepsWhereTheRollHeReadIsShut()
        {
            foreach (var way in new[] { Toward, Away, Left, Right })
            {
                var world = Fight(out var kyle, out var player);
                Rolls(world, kyle, player, way, way);
                player.Position = kyle.Position + new Vec2(0, -5);
                Vec2 stand = player.Position, from = kyle.Position;
                Assert.IsTrue(world.ForceAttack(kyle, "thrust"));
                Run(world, 0.9f, () => player.Position = stand);
                var cut = world.Hazards.Single(h => h.Source == kyle.Id && h.Beat == 2);
                Assert.IsTrue(cut.Contains(stand + way * World.RollDistance, 0), $"{way}: the roll ends in it");
                Run(world, World.StepSeconds + 0.1f, () => player.Position = stand);
                Assert.Greater(Vec2.Distance(kyle.Position, from), 0.6f, $"{way}: he has moved his feet");
                Assert.Less(Vec2.Distance(kyle.Position, cut.Position), 0.6f, $"{way}: and cuts from there");
            }
        }

        // Rolled as he read, or not at all, there is nothing to gain; rolled another way, he has cut the air.
        [Test]
        public void RolledAnotherWayThanHeReadHeStandsOpenLonger()
        {
            float Open(Vec2? way, out int cues)
            {
                var world = Fight(out var kyle, out var player);
                Rolls(world, kyle, player, Left, Left);
                player.Position = kyle.Position + new Vec2(0, -5);
                var stand = player.Position;
                Assert.IsTrue(world.ForceAttack(kyle, "thrust"));
                var events = Run(world, 1, () => player.Position = stand);
                if (way is Vec2 to)
                {
                    Assert.IsTrue(world.Roll(player.Id, to));
                    // Where that roll ends, and then out of everything.
                    stand += to * World.RollDistance;
                }
                int open = 0;
                bool over = false;
                // Once the cuts that read the roll have landed, all three stand in one place: the walk back to him is part
                // of how long he stands (World.NoteRest).
                events.AddRange(Run(world, 1.5f, () => { player.Position = stand; if (kyle.State == BossState.Recover) open++; }));
                Assert.AreEqual(BossState.Recover, kyle.State);
                stand = kyle.Position + new Vec2(0, -5);
                events.AddRange(Run(world, 4.5f, () => { player.Position = stand; if (kyle.State == BossState.Recover && !over) open++; over |= open > 0 && kyle.State != BossState.Recover; }));
                cues = events.Count(e => e.Type == SimEventType.Cue && e.Source == kyle.Id && e.Amount == World.CueMisread);
                return open * World.TickSeconds;
            }
            float asRead = Open(Left, out int read), still = Open(null, out int none), another = Open(Toward, out int misread);
            Assert.AreEqual(0, read);
            Assert.AreEqual(0, none);
            Assert.AreEqual(1, misread);
            Assert.AreEqual(still, asRead, 0.1f);
            Assert.AreEqual(still + World.MisreadSeconds, another, 0.1f);
        }

        // ---- The dummies ----

        [Test]
        public void ADummyHeCutsShowsWhichEchoComesNext()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var world = Fight(out var kyle, out var player, seed);
                Assert.AreEqual(4, Dummies(world, kyle).Count, "from the first");
                Assert.IsTrue(Dummies(world, kyle).All(d => d.Order == 0));
                // Only a boss beaten in this world has an echo.
                world.ForceEchoes(kyle.Definition);
                kyle.Phase = 2;
                // One of them stands right behind his mark.
                var dummy = Dummies(world, kyle)[0];
                var toward = (dummy.Position - kyle.Position).Normalized;
                Vec2 stand = dummy.Position - toward * 1.5f;
                player.Position = stand;
                Assert.IsTrue(world.ForceAttack(kyle, "thrust"));
                Run(world, 0.8f, () => player.Position = stand);
                int Shown() => Dummies(world, kyle).Select(d => d.Order).DefaultIfEmpty(0).Max();
                int shown = Shown(), was = 0;
                Assert.Greater(shown, 0, $"seed {seed}: it takes a colour");
                Assert.AreEqual(1, Dummies(world, kyle).Count(d => d.Order > 0));
                var echoes = kyle.Definition.Attacks.Where(a => a.EchoOf != null).ToList();
                bool cast = false;
                // The one shown when he casts, whichever that is by then: his flash may have felled the dummy in between.
                for (int i = 0; i < 90 && !cast; i++)
                    Run(world, 1, () =>
                    {
                        kyle.Health = kyle.MaxHealth;
                        if (!cast && was > 0 && kyle.State == BossState.Telegraph && kyle.Attack.Base.EchoOf != null)
                        {
                            cast = true;
                            Assert.AreEqual(echoes[was - 1].Id, kyle.Attack.Id, $"seed {seed}");
                            Assert.AreEqual(0, Shown(), $"seed {seed}: and is straw again");
                        }
                        was = Shown();
                    });
                Assert.IsTrue(cast, $"seed {seed}");
            }
        }

        // ---- The stance ----

        [Test]
        public void StruckInHisStanceHeAnswersWhoStruckAndLeftAloneHeStandsOpen()
        {
            int answer = Bosses.Staged.Find("hero_kyle").CauseOf(Attack("noto_answer")), stance = Bosses.Staged.Find("hero_kyle").CauseOf(Attack("noto"));
            foreach (bool strike in new[] { true, false })
            {
                var world = Fight(out var kyle, out var player);
                Assert.IsTrue(world.ForceAttack(kyle, "noto"));
                Run(world, 0.3f);
                int cues = 0;
                if (strike)
                {
                    player.Position = kyle.Position + new Vec2(0, -1.6f);
                    world.Hurt(kyle, player, 50);
                }
                bool answered = false;
                foreach (var e in Run(world, 1, () => answered |= world.Hazards.Any(h => h.Source == kyle.Id && h.Cause == answer)))
                    if (e.Type == SimEventType.Cue && e.Source == kyle.Id && e.Amount == World.CueCounter) cues++;
                Assert.AreEqual(strike, answered);
                Assert.AreEqual(strike ? 1 : 0, cues);
                if (strike)
                {
                    Assert.IsTrue(kyle.Countered);
                    Assert.IsFalse(world.Hazards.Any(h => h.Source == kyle.Id && h.Cause == stance), "the stance's own marks are gone");
                    continue;
                }
                Run(world, Attack("noto").Telegraph - 1.3f + 0.1f);
                Assert.AreEqual(BossState.Recover, kyle.State);
                Assert.IsFalse(kyle.Countered);
            }
        }

        // ---- The rewind ----

        [Test]
        public void TheWaysRolledAreCutOpenAgain()
        {
            var world = Fight(out var kyle, out var player);
            kyle.Phase = 2;
            Rolls(world, kyle, player, Left, Away);
            Assert.IsTrue(world.ForceAttack(kyle, "echo_void"));
            var ways = world.Hazards.Where(h => h.Source == kyle.Id && h.Echo).OrderBy(h => h.ResolveTick).ToList();
            Assert.AreEqual(2, ways.Count);
            Assert.Greater(Math.Abs(ways[0].Direction.Y), 0.9f, "the newest first: back");
            Assert.Greater(Math.Abs(ways[1].Direction.X), 0.9f, "then the one to the side");
            Assert.Less(ways[0].ResolveTick, ways[1].ResolveTick);
        }

        // ---- The last day ----

        [Test]
        public void TheLastDayFallsSevenTimesFasterAndFaster()
        {
            var beats = Attack("last_day").Beats;
            Assert.AreEqual(7, beats.Count);
            var gaps = beats.Skip(1).Zip(beats, (next, was) => next.FirstLands - was.FirstLands).ToList();
            for (int i = 1; i < gaps.Count; i++) Assert.LessOrEqual(gaps[i], gaps[i - 1] + 0.01f, $"gap {i}");
            Assert.Less(gaps.Last(), gaps[0]);
        }

        [Test]
        public void EachBlowOfAFinisherStrikesOnceAndDoesNotKill([Values("flash", "last_day")] string id)
        {
            var world = Fight(out var kyle, out var player, 7, WorldDifficulty.Hard, HitTable.Wearing(Gear.Data, 6));
            world.GainExperience(player, Leveling.TotalFor(55) - player.Experience);
            kyle.Phase = 3;
            var stand = player.Position;
            Assert.IsTrue(world.ForceAttack(kyle, id));
            player.Health = player.Stats.MaxHealth;
            // In the open the whole while: out of what a dummy shelters. Two blows in either (World.HeroKyle.Ultimates.cs).
            var events = Run(world, 6, () => { Assert.IsFalse(player.IsDead); player.Health = player.Stats.MaxHealth; player.Position = id == "flash" ? world.Hazards.Where(h => h.Fells).Select(h => h.Position + h.Direction * 4).DefaultIfEmpty(player.Position).First() : stand; }, false);
            var hits = events.Where(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == kyle.Id && e.Amount > player.Stats.MaxHealth * 0.6f).ToList();
            Assert.AreEqual(1 + World.UltimateOf("hero_kyle", id).Anew.Length, hits.Count);
            Assert.IsFalse(player.IsDead);
        }

        [Test]
        public void NoBlowOfHisTakesAFullBarHoweverHardTheWorld()
        {
            foreach (var difficulty in DifficultySheet.Current.Levels)
            {
                var rows = HitTable.Build(Gear.Data, Monsters.Shipped, Bosses.Staged, difficulty.Damage).Where(r => r.Who == "용사 카일").ToList();
                Assert.IsNotEmpty(rows);
                foreach (var row in rows) Assert.LessOrEqual(row.Geared, DamageBands.SparedShare + 0.001f, $"{difficulty.Name} {row.What}");
            }
        }

        // The door to his clearing stands by the hut and is walked to, on every map.
        [Test]
        public void TheWayBehindTheHutIsFound([Values(1ul, 2ul, 3ul, 5ul, 8ul, 13ul)] ulong seed)
        {
            var world = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Shipped.Arenas, WorldGenerator.LandmarkVersion, Tiles.Shipped.Terrain);
            var gates = DungeonPocket.LairGates(world, Bosses.Staged, 0).Where(g => g.Lair.Id == "hero_kyle").ToList();
            Assert.AreEqual(1, gates.Count, $"seed {seed}: one door");
            var hut = world.Places.Single(p => p.Definition.Id == "hero_hut");
            Assert.Less(Vec2.Distance(gates[0].Center, TileMap.Center(hut.X, hut.Y)), 14, "by the hut");
            var flow = new FlowField(world.Map);
            flow.Build(new[] { TileMap.Center(hut.X, hut.Y - 1) }, int.MaxValue - 1);
            Assert.AreNotEqual(FlowField.Unreached, flow.DistanceAt(gates[0].X, gates[0].Y));
        }

        [Test]
        public void HeLeavesTheDawnHerosThings()
        {
            var his = Gear.Data.Bases.Where(b => b.Legendary == "hero_kyle").ToList();
            Assert.AreEqual(3, his.Count(b => b.SetId == "dawn_hero"));
            Assert.AreEqual(1, his.Count(b => b.Slot == ItemSlot.Weapon && b.Id == "unswung_sword"));
            Assert.AreEqual("rift_shard", Bosses.Staged.Find("hero_kyle").MaterialId);
        }
    }
}

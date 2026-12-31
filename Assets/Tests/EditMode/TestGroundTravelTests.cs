using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The panel's [이동] and [되살리기] (Docs/TestGround.md), in the very world the test ground is: every boss, those
    // behind a lair's door too (the owner, 2027-01-01: "시험판에서 보스 이동이 잠겨있는 애들이 많은데 왜 그래?").
    public class TestGroundTravelTests
    {
        // Client/TestGround.Seed.
        const ulong Seed = 20261126;

        static World Made(bool testGround = true)
        {
            var host = new WorldHost(Seed, Monsters.Shipped, Gear.Data, new HostConfig { MapVersion = WorldGenerator.NewWorldVersion, MapSize = WorldGenerator.GameSize },
                new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped);
            host.World.TestGround = testGround;
            return host.World;
        }

        static readonly string[] Fights = Bosses.Staged.Fights.OrderBy(b => b.Level).Select(b => b.Id).ToArray();

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        static Player Tester(World world)
        {
            var player = world.AddPlayer("a", null);
            world.SetUndying(player.Id, true);
            return player;
        }

        // It sleeps, whole and in its first phase, with the player before it on open floor, near enough to be seen.
        static void AssertBefore(World world, Player player, Boss boss, string id)
        {
            Assert.IsNotNull(boss, id);
            Assert.AreEqual(1, world.Bosses.Count(b => b.Definition.Id == id), $"{id}: one of it");
            Assert.AreEqual(BossState.Dormant, boss.State, $"{id} sleeps");
            Assert.AreEqual(boss.MaxHealth, boss.Health, $"{id} is whole");
            Assert.AreEqual(1, boss.Phase, $"{id} is in its first phase");
            Assert.AreEqual(0, boss.Awakening, $"{id} is not awakened");
            Assert.IsFalse(player.IsDead);
            Assert.IsFalse(Collision.Overlaps(world.Map, player.Position, World.PlayerRadius), $"{id}: on open floor");
            Assert.AreNotEqual(TileType.Lava, world.Map[TileMap.Cell(player.Position.X), TileMap.Cell(player.Position.Y)], id);
            Assert.AreSame(world.LairOf(boss), world.DungeonAt(player.Position), $"{id}: in the same place");
            float away = Vec2.Distance(player.Position, boss.Position);
            Assert.Greater(away, boss.Definition.Radius + 1, id);
            Assert.Less(away, boss.Definition.Radius + 6.5f, $"{id}: on a phone's screen");
        }

        static List<TileType> Ground(World world, Boss boss)
        {
            var (x0, y0, x1, y1) = boss.Arena.Box;
            var tiles = new List<TileType>();
            for (int y = y0 - 2; y <= y1 + 2; y++)
                for (int x = x0 - 2; x <= x1 + 2; x++) tiles.Add(world.Map[x, y]);
            return tiles;
        }

        // Fights it to its last phase, each change of its ground come.
        static void FightLow(World world, Player player, Boss boss)
        {
            world.WakeNow(boss);
            world.JoinFight(boss, player);
            for (int phase = 2; phase <= 3; phase++)
                for (int i = 0; i < World.Ticks(5); i++)
                {
                    boss.Phase = Math.Max(boss.Phase, phase);
                    world.Step();
                }
        }

        [Test]
        public void EveryFightIsOpenAndStandsAsleepBeforeThePlayerOneAfterAnother()
        {
            var world = Made();
            var player = Tester(world);
            Assert.AreEqual(22, Bosses.Staged.Bosses.Count);
            foreach (string id in Bosses.Staged.Bosses.Select(b => b.Id)) Assert.IsTrue(world.CanBringBoss(id), $"{id} can be brought");
            Assert.IsFalse(world.CanBringBoss("no_such_boss"));
            // Twice round: every slot of the pocket is taken and given up on the way.
            for (int round = 0; round < 2; round++)
                // The second of the pair too, by its own row.
                foreach (string id in Bosses.Staged.Bosses.Select(b => b.Id))
                {
                    var boss = world.GoToBossForTest(player, id);
                    AssertBefore(world, player, boss, id);
                    TestContext.WriteLine($"{id}: {Vec2.Distance(player.Position, boss.Position):0.0} from it, radius {boss.Definition.Radius}, ground {boss.ArenaRadius:0.0}");
                    Run(world, 3);
                    AssertBefore(world, player, boss, id);
                }
        }

        // One whose ground wakes it as it is stepped on sleeps on before the player, and wakes as they come nearer.
        [TestCase("gate_twins")]
        [TestCase("red_dragon")]
        [TestCase("black_hydra")]
        [TestCase("plague_marshal")]
        public void AStatueWakesAsThePlayerComesNearer(string id)
        {
            var world = Made();
            var player = Tester(world);
            var boss = world.GoToBossForTest(player, id);
            Run(world, 5);
            Assert.AreEqual(BossState.Dormant, boss.State);
            player.Position += (boss.Position - player.Position).Normalized;
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            // Off its ground and in again on foot: its own rule as ever.
            boss = world.GoToBossForTest(player, id);
            var spot = player.Position;
            player.Position = world.LairOf(boss).Layout.Entrance;
            Run(world, 0.2f);
            Assert.AreEqual(BossState.Dormant, boss.State);
            player.Position = spot;
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
        }

        // [되살리기] with the player on its ground, in the middle of the fight or after it: it sleeps before them too, though
        // the one placed anew is another boss to the world, and wakes as they come nearer.
        [Test]
        public void OneSetBackWhereThePlayerStandsSleepsOnBeforeThem()
        {
            var world = Made();
            var player = Tester(world);
            foreach (string id in Bosses.Staged.Bosses.Select(b => b.Id))
            {
                var boss = world.GoToBossForTest(player, id);
                world.WakeNow(boss);
                world.JoinFight(boss, player);
                Run(world, 0.5f);
                Assert.AreNotEqual(BossState.Dormant, boss.State, id);
                Assert.IsTrue(world.ReviveBoss(id), id);
                Run(world, 2);
                boss = world.Bosses.Single(b => b.Definition.Id == id);
                Assert.AreEqual(BossState.Dormant, boss.State, $"{id}: set back in the middle of the fight");
                world.ForceFell(boss.Lead);
                Assert.IsTrue(world.ReviveBoss(id), id);
                Run(world, 2);
                boss = world.Bosses.Single(b => b.Definition.Id == id);
                Assert.AreEqual(BossState.Dormant, boss.State, $"{id}: set back after it was felled");
                Assert.AreEqual(boss.MaxHealth, boss.Health, id);
            }
            // The dragon wakes as its ground is stepped on: it still does, a step nearer.
            world.GoToBossForTest(player, "red_dragon");
            Assert.IsTrue(world.ReviveBoss("red_dragon"));
            var dragon = world.Bosses.Single(b => b.Definition.Id == "red_dragon");
            player.Position += (dragon.Position - player.Position).Normalized;
            Run(world, 0.2f);
            Assert.AreNotEqual(BossState.Dormant, dragon.State);
        }

        [Test]
        public void ABurnOfTheLastBossDoesNotComeAlong()
        {
            var world = Made();
            var player = world.AddPlayer("a", null);
            world.GoToBossForTest(player, "red_dragon");
            player.Afflictions.BurnTicks = World.Ticks(8);
            player.Afflictions.BurnStacks = 3;
            player.Afflictions.PoisonTicks = World.Ticks(8);
            world.GoToBossForTest(player, "void_devourer");
            Assert.AreEqual(0, player.Afflictions.Bits);
            float health = player.Health;
            Run(world, 5);
            Assert.GreaterOrEqual(player.Health, health);
        }

        [Test]
        public void OneFelledIsThereAgainAtOnceAndSoIsTheOneOfTheDawn()
        {
            var world = Made();
            var player = Tester(world);
            foreach (string id in Fights)
            {
                var boss = world.GoToBossForTest(player, id);
                world.WakeNow(boss);
                world.JoinFight(boss, player);
                boss.Health = 0;
                if (boss.Twin != null) boss.Twin.Health = 0;
                Run(world, 1);
                Assert.IsFalse(world.Bosses.Any(b => b.Definition.Id == id), $"{id} is felled");
                Assert.IsTrue(world.Felled(id), id);
                Assert.IsTrue(world.CanBringBoss(id), id);
                AssertBefore(world, player, world.GoToBossForTest(player, id), id);
                Run(world, 12);
                Assert.AreEqual(1, world.Bosses.Count(b => b.Definition.Id == id), $"{id}: no other comes by itself");
                // Felled, its lair gone back to rock, and gone to again.
                world.StandForTest(player, world.Spawn);
                world.CloseEmptyDungeons();
                AssertBefore(world, player, world.GoToBossForTest(player, id), id);
            }
        }

        [Test]
        public void TheOneOfTheDawnWakesAgainTheDawnItWasFelled()
        {
            var world = Made();
            var player = Tester(world);
            long clock = world.Clock;
            for (int i = 0; i < Calendar.TicksPerDay && !World.IsDawn(clock); i += World.Ticks(1)) clock += World.Ticks(1);
            world.RestoreClock(clock);
            Assert.IsTrue(World.IsDawn(world.Clock));
            for (int i = 0; i < 2; i++)
            {
                var kyle = world.GoToBossForTest(player, "hero_kyle");
                Run(world, 0.5f);
                Assert.AreEqual(1, kyle.GimmickStep, "it is its dawn");
                world.WakeNow(kyle);
                world.JoinFight(kyle, player);
                kyle.Health = 0;
                Run(world, 0.2f);
            }
        }

        [Test]
        public void ALairFoughtLowComesBackAsItWasFirstLaid()
        {
            var world = Made();
            var player = Tester(world);
            int changed = 0;
            foreach (string id in Fights)
            {
                var boss = world.GoToBossForTest(player, id);
                var fresh = Ground(world, boss);
                FightLow(world, player, boss);
                Assert.AreNotEqual(BossState.Dormant, boss.State, id);
                if (!fresh.SequenceEqual(Ground(world, boss))) changed++;
                // In the middle of the fight, and then felled at its last phase.
                boss = world.GoToBossForTest(player, id);
                AssertBefore(world, player, boss, id);
                CollectionAssert.AreEqual(fresh, Ground(world, boss), $"{id}: its ground as it was");
                FightLow(world, player, boss);
                world.ForceFell(boss);
                boss = world.GoToBossForTest(player, id);
                AssertBefore(world, player, boss, id);
                CollectionAssert.AreEqual(fresh, Ground(world, boss), $"{id}: its ground as it was, felled");
            }
            Assert.GreaterOrEqual(changed, 4, "the old king's, the devourer's and the like did change");
        }

        [Test]
        public void OneComeBackAwakenedIsAsItFirstWas()
        {
            var world = Made();
            var player = Tester(world);
            foreach (string id in new[] { "cave_warden", "old_demon_king", "void_devourer", "gate_twins", "gate_twins_ember" })
            {
                var boss = world.GoToBossForTest(player, id);
                var spot = boss.Arena;
                var plain = boss.MaxHealth;
                world.ForceFell(boss.Lead);
                Assert.IsTrue(world.ReviveBoss(id));
                world.ForceFell(world.Bosses.Single(b => b.Definition.Id == id).Lead);
                // Called back awakened, as by its calling item.
                ((List<BossCallSpot>)world.CallSpots).RemoveAll(s => s.Definition.Id == boss.Lead.Definition.Id);
                boss = world.PlaceBoss(boss.Lead.Definition, spot, 3);
                Assert.AreEqual(3, boss.Awakening);
                world.WakeNow(boss);
                world.JoinFight(boss, player);
                Run(world, 2);
                boss = world.GoToBossForTest(player, id);
                AssertBefore(world, player, boss, id);
                Assert.AreEqual(plain, boss.MaxHealth, id);
            }
        }

        [Test]
        public void ToTheVillageAndToAnotherOutOfTheMiddleOfAnything()
        {
            var world = Made();
            var player = Tester(world);
            // Leaving by the menu as the panel is pressed: the leaving must not throw them out of the next lair.
            var king = world.GoToBossForTest(player, "old_demon_king");
            Assert.IsTrue(world.LeaveDungeon(player.Id, byMenu: true));
            var dragon = world.GoToBossForTest(player, "red_dragon");
            Assert.IsFalse(player.DungeonCharging);
            Run(world, World.MenuLeaveSeconds + 1);
            AssertBefore(world, player, dragon, "red_dragon");

            // Out of the devourer's belly.
            var whale = world.GoToBossForTest(player, "void_devourer");
            world.WakeNow(whale);
            world.JoinFight(whale, player);
            player.SwallowedBy = whale.Id;
            player.SwallowTick = world.Tick + World.Ticks(6);
            world.StandForTest(player, world.Spawn);
            Run(world, 2);
            Assert.IsFalse(player.Held);
            Assert.Less(Vec2.Distance(player.Position, world.Spawn), 1);
            Assert.AreEqual(BossState.Dormant, whale.State, "with nobody left it sleeps again");

            // Left empty, the lairs go back to rock; the bosses are still there to go to.
            Run(world, World.EmptySeconds + 2);
            Assert.IsNull(world.LairOf(king));
            AssertBefore(world, player, world.GoToBossForTest(player, "void_devourer"), "void_devourer");
        }

        [Test]
        public void OneWhoFallsInALairGetsUpAtHomeOrWherePickedAndGoesAgain()
        {
            var world = Made();
            var player = world.AddPlayer("a", null);
            foreach (string id in new[] { "red_dragon", "cave_warden" })
            {
                var boss = world.GoToBossForTest(player, id);
                world.WakeNow(boss);
                world.JoinFight(boss, player);
                world.Hurt(player, 100000);
                Assert.IsTrue(player.IsDead);
                for (int i = 0; i < World.Ticks(40) && player.IsDead; i++) world.Step();
                Assert.IsFalse(player.IsDead);
                Assert.IsFalse(world.InPocket(player.Position), "up at their own place");
                AssertBefore(world, player, world.GoToBossForTest(player, id), id);
            }
            // Pressed while still down: up at once, before it.
            var hydra = world.GoToBossForTest(player, "black_hydra");
            world.WakeNow(hydra);
            world.JoinFight(hydra, player);
            world.Hurt(player, 100000);
            Assert.IsTrue(player.IsDead);
            hydra = world.GoToBossForTest(player, "black_hydra");
            AssertBefore(world, player, hydra, "black_hydra");
            Assert.AreEqual(player.Stats.MaxHealth, player.Health);
            Run(world, 3);
            AssertBefore(world, player, hydra, "black_hydra");

            // "여기서 일어나기" in a lair holds while it stands, and goes with it: nobody gets up in the rock.
            world.SetRising(player.Id, player.Position);
            world.Hurt(player, 100000);
            for (int i = 0; i < World.Ticks(40) && player.IsDead; i++) world.Step();
            Assert.AreSame(world.LairOf(hydra), world.DungeonAt(player.Position));
            world.StandForTest(player, world.Spawn);
            world.CloseEmptyDungeons();
            Assert.IsNull(world.RisingOf(player.Id));
        }

        [Test]
        public void AnOrdinaryWorldKeepsItsDoorsShut()
        {
            var world = Made(testGround: false);
            var player = world.AddPlayer("a", null);
            var at = player.Position;
            foreach (string id in Fights)
            {
                bool field = world.BossHome(id) != null;
                Assert.AreEqual(field, world.CanBringBoss(id), id);
                Assert.AreEqual(field, world.ReviveBoss(id), id);
                Assert.IsNull(world.GoToBossForTest(player, id), id);
            }
            Assert.IsTrue(world.Dungeons.All(d => d == null), "no lair was laid");
            world.StandForTest(player, at + new Vec2(1, 0));
            Assert.AreEqual(at, player.Position);
            var gate = world.Gates.First(g => g.Lair?.Id == "red_dragon");
            player.Position = gate.Center;
            Assert.IsFalse(world.EnterDungeon(player.Id, gate.Index), "its clue is still asked for");
        }
    }
}

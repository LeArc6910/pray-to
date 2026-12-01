using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Rift defense (World.RiftDefense.cs, Docs/RiftDefense.md D1): a portal, the shards a stage costs, a run laid in the
    // pocket, ready and the challenge, ten waves on the tower, the chest, a tower lost, a late one's share.
    public class RiftTests
    {
        static readonly MaterialDefinition Shard = Gear.Data.FindMaterial(World.RiftShard);
        static readonly MaterialDefinition Key = Gear.Data.FindMaterial(World.RiftKey);

        // A floor of 320 by 40 with the pocket above it and a rift gate (the altar) in it; a player beside the gate.
        static World Portal(out Player player, int shards = 10)
        {
            var map = new TileMap(320, 40, TileType.Floor);
            for (int x = 0; x < map.Width; x++)
            {
                map[x, 0] = TileType.Wall;
                map[x, map.Height - 1] = TileType.Wall;
            }
            map[40, 21] = TileType.RiftAltar;
            map.AddPocket(DungeonPocket.Rows);
            var world = new World(map, new Vec2(10.5f, 10.5f), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            player = world.AddPlayer("a", Gear.Wearing("iron_sword"));
            player.Position = TileMap.Center(40, 20);
            if (shards > 0) player.Inventory.AddMaterial(Shard, shards);
            return world;
        }

        static void Run(World world, float seconds)
        {
            for (int i = World.Ticks(seconds); i > 0; i--) world.Step();
        }

        static void KillWave(World world, RiftRun run)
        {
            foreach (var monster in run.Monsters) monster.Health = 0;
            world.Step();
            world.Step();
        }

        // Opened, gone in and challenged: the waves about to start.
        static RiftRun Challenged(World world, Player player, int level = 50, int stage = 1)
        {
            Assert.IsTrue(world.OpenRiftDefense(player.Id, level, stage));
            Run(world, World.EnterSeconds + 0.2f);
            var run = world.RiftRuns.Single();
            Assert.IsTrue(world.RiftChallenge(player.Id));
            return run;
        }

        [Test]
        public void TheStagesCostsAndTheSheet()
        {
            Assert.AreEqual(new[] { 1, 1, 1, 2, 2, 2, 3, 3, 3, 4 }, Enumerable.Range(1, 10).Select(World.RiftCost).ToArray());
            Assert.AreEqual(2, World.RiftMouthsFor(1));
            Assert.AreEqual(3, World.RiftMouthsFor(4));
            Assert.AreEqual(4, World.RiftMouthsFor(8));
            Assert.AreEqual(2, World.ShardsForFighter(12));
            Assert.AreEqual(3, World.ShardsForFighter(25));
            Assert.AreEqual(4, World.ShardsForFighter(40));
            Assert.AreEqual(10, RiftStageSheet.Default.Stages.Count);
            Assert.AreEqual(5f, RiftStageSheet.Default.Of(10).Health, 0.001f);
            Assert.IsTrue(RiftStageSheet.Default.Of(7).OldAffix);
            Assert.IsFalse(RiftStageSheet.Default.Of(6).OldAffix);
        }

        [Test]
        public void ALevelOpensWithItsBossAndTheLastOnesAreOpenFromTheStart()
        {
            var none = new System.Collections.Generic.Dictionary<(RecordKind, string), int>();
            Assert.IsFalse(World.RiftLevelOpen(none, 10));
            Assert.IsFalse(World.RiftLevelOpen(none, 12), "not a rift level");
            Assert.IsTrue(World.RiftLevelOpen(none, 50));
            Assert.IsTrue(World.RiftLevelOpen(none, 60));
            none[(RecordKind.Boss, "crystal_queen")] = 1;
            Assert.IsTrue(World.RiftLevelOpen(none, 10), "either boss of the level");
            Assert.IsFalse(World.RiftLevelOpen(none, 15));
        }

        [Test]
        public void TheKindsAreTheLevelsBandAndNoBigBodies()
        {
            foreach (var (level, _) in World.RiftLevels)
            {
                var kinds = World.RiftDefenseKinds(Monsters.Shipped.Monsters, level);
                Assert.GreaterOrEqual(kinds.Count, 3, $"level {level}");
                Assert.IsTrue(kinds.All(k => k.Band <= DamageBands.BandOfLevel(level)), $"level {level}");
            }
            Assert.Less(World.RiftDefensePower(10, 1), World.RiftDefensePower(15, 1));
            Assert.Less(World.RiftDefensePower(50, 1), World.RiftDefensePower(50, 10));
        }

        [Test]
        public void ShardsAtAPortalOpenARunInThePocket()
        {
            var world = Portal(out var player, shards: 0);
            Assert.IsFalse(world.OpenRiftDefense(player.Id, 50, 1), "no shards");
            Assert.IsFalse(world.OpenRiftDefense(player.Id, 10, 1), "a level not open");
            player.Inventory.AddMaterial(Key);
            Assert.IsTrue(world.OpenRiftDefense(player.Id, 50, 4), "an old key is five shards");
            Assert.AreEqual(0, player.Inventory.CountOf(Key));
            Assert.AreEqual(5 - World.RiftCost(4), player.Inventory.CountOf(Shard));
            Assert.IsFalse(world.OpenRiftDefense(player.Id, 50, 1), "one run at a portal");

            Run(world, World.EnterSeconds + 0.2f);
            var run = world.RiftRuns.Single();
            Assert.IsTrue(world.InPocket(player.Position));
            Assert.AreSame(run, world.RiftAt(player.Position));
            Assert.AreEqual(RiftPhase.Prep, run.Phase);
            Assert.AreEqual(0, run.Joined[player.Id]);
            Assert.GreaterOrEqual(run.Dungeon.Layout.RiftMouths.Count, World.RiftMouthsFor(World.MaxRiftStage), "mouths enough for any stage");
            Assert.IsTrue(run.Dungeon.Gate.Rift);
            Assert.IsTrue(world.Enemies.Count == 0, "nothing comes before the challenge");
            Run(world, 10);
            Assert.AreEqual(RiftPhase.Prep, run.Phase, "it waits for the challenge");
        }

        [Test]
        public void TheChallengeWaitsForEveryoneReady()
        {
            var world = Portal(out var player);
            var other = world.AddPlayer("b", Gear.Wearing("iron_sword"));
            other.Position = player.Position;
            Assert.IsTrue(world.OpenRiftDefense(player.Id, 50, 1));
            Assert.IsTrue(world.EnterRiftDefense(other.Id), "the second goes in by the same portal");
            Run(world, World.EnterSeconds + 0.2f);
            var run = world.RiftRuns.Single();
            Assert.AreEqual(2, run.Joined.Count);
            Assert.IsFalse(world.RiftChallenge(player.Id), "the other is not ready");
            Assert.IsTrue(world.RiftReady(other.Id, true));
            Assert.IsTrue(world.RiftChallenge(player.Id));
            Assert.AreEqual(2, run.Party);
            Assert.AreEqual(World.TowerHealthFor(50, 2), run.TowerMax, 0.01f);
            Run(world, World.RiftStartSeconds + 0.2f);
            Assert.AreEqual(1, run.Wave);
            Assert.AreEqual(World.RiftWaveCount(1, RiftStageSheet.Current.Of(1), 2, run.Affix), run.Monsters.Count);
            Assert.IsTrue(run.Monsters.All(m => m.Rift == World.RiftMonster && world.RiftAt(m.Position) == run));
        }

        [Test]
        public void TenWavesBeatenGiveTheChestAndTheStage()
        {
            var world = Portal(out var player);
            var run = Challenged(world, player, stage: 2);
            int bagBefore = player.Inventory.Items.Count(i => i != null);
            int experience = player.Experience;
            Run(world, World.RiftStartSeconds + 0.2f);
            for (int wave = 1; wave <= World.RiftWaves; wave++)
            {
                Assert.AreEqual(wave, run.Wave);
                Assert.AreEqual(RiftPhase.Wave, run.Phase);
                if (wave == World.RiftWaves) Assert.IsTrue(run.Monsters.Any(m => m.Rift == World.RiftGuardian), "the guardian");
                KillWave(world, run);
                if (wave < World.RiftWaves) Run(world, World.RiftBetweenSeconds + 0.2f);
            }
            Assert.AreEqual(RiftPhase.Won, run.Phase);
            Assert.AreEqual(2, player.Records[(RecordKind.Rift, World.RiftStageRecord)]);
            Assert.AreEqual(1, player.Records[(RecordKind.Rift, World.RiftClearsRecord)]);
            Assert.Greater(player.Inventory.Items.Count(i => i != null), bagBefore, "the chest's gear in the bag");
            Assert.Greater(player.Experience, experience);
            // One calling item of the level's band (BE5, World.BossCall), two only from stage 6.
            Assert.AreEqual(1, player.Inventory.CountOf(world.Loot.FindMaterial(World.CallBandFor(run.Level))), "a calling item");
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Rift && e.Amount == World.RiftCleared));

            // Back at the portal when the end's time is up, the slot back to rock.
            Run(world, World.RiftEndSeconds + 0.5f);
            Assert.IsFalse(world.InPocket(player.Position));
            Assert.IsEmpty(world.RiftRuns);
        }

        [Test]
        public void ATowerBrokenLosesTheRunWithAFailShare()
        {
            var world = Portal(out var player);
            var run = Challenged(world, player);
            Run(world, World.RiftStartSeconds + 0.2f);
            KillWave(world, run);
            Run(world, World.RiftBetweenSeconds + 0.2f);
            run.TowerHealth = 0;
            world.Step();
            Assert.AreEqual(RiftPhase.Lost, run.Phase);
            Assert.IsEmpty(run.Monsters);
            Assert.IsFalse(player.Records.ContainsKey((RecordKind.Rift, World.RiftStageRecord)));
            Assert.IsTrue(World.CallBands.All(c => player.Inventory.CountOf(world.Loot.FindMaterial(c)) == 0), "no calling item for a lost run");
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Rift && e.Amount == World.RiftFailed));
        }

        [Test]
        public void TheWavesGoForTheTower()
        {
            var world = Portal(out var player);
            var run = Challenged(world, player);
            Run(world, World.RiftStartSeconds + 0.2f);
            float before = run.Monsters.Average(m => Vec2.Distance(m.Position, run.Tower));
            Run(world, 4);
            Assert.Less(run.Monsters.Where(m => !m.IsDead).Average(m => Vec2.Distance(m.Position, run.Tower)), before);
        }

        [Test]
        public void ALateOneGetsTheWavesTheyWereThereFor()
        {
            var world = Portal(out var player);
            var run = Challenged(world, player);
            Run(world, World.RiftStartSeconds + 0.2f);
            for (int wave = 1; wave <= 3; wave++)
            {
                KillWave(world, run);
                Run(world, World.RiftBetweenSeconds + 0.2f);
            }
            var late = world.AddPlayer("late", Gear.Wearing("iron_sword"));
            late.Position = TileMap.Center(40, 20);
            Assert.IsTrue(world.EnterRiftDefense(late.Id));
            Run(world, World.EnterSeconds + 0.2f);
            Assert.AreEqual(3, run.Joined[late.Id]);
            Assert.AreEqual(1, run.Party, "the tower stays as it was challenged");
        }
    }
}

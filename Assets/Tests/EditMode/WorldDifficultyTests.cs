using System.Linq;
using NUnit.Framework;
using static Game.Core.Tests.Builds;

namespace Game.Core.Tests
{
    // The world's difficulty (Docs/Difficulty.md 난이도 고르기, 2026-12-03): chosen when it is made, every monster's and
    // boss's health and every blow of theirs multiplied, kept in the save (an old one is easy) and told to joiners.
    public class WorldDifficultyTests
    {
        static World Room(WorldDifficulty difficulty) =>
            new World(Maps.Room(40), TileMap.Center(20, 20), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0, Difficulty = difficulty }) { BossesHold = true };

        [Test]
        public void TheShippedSheetIsThePersonsTable()
        {
            var shipped = DifficultySheet.Parse(System.IO.File.ReadAllText(RepoFile.Find("Assets/_Project/Data/World/" + DifficultySheet.File)));
            Assert.IsTrue(shipped.Success, string.Join("\n", shipped.Errors));
            Assert.AreEqual(3, shipped.Levels.Count);
            foreach (var level in DifficultySheet.Default.Levels)
            {
                var row = shipped.Of(level.Difficulty);
                Assert.AreEqual(level.Name, row.Name);
                Assert.AreEqual(level.Health, row.Health, 1e-4f);
                Assert.AreEqual(level.Damage, row.Damage, 1e-4f);
            }
            Assert.AreEqual(1f, DifficultySheet.Default.Of(WorldDifficulty.Easy).Health);
            Assert.AreEqual(1f, DifficultySheet.Default.Of(WorldDifficulty.Easy).Damage);
            Assert.AreEqual(1.5f, DifficultySheet.Default.Of(WorldDifficulty.Normal).Health, 1e-4f);
            Assert.AreEqual(1.1f, DifficultySheet.Default.Of(WorldDifficulty.Normal).Damage, 1e-4f);
            Assert.AreEqual(2.5f, DifficultySheet.Default.Of(WorldDifficulty.Hard).Health, 1e-4f);
            Assert.AreEqual(1.3f, DifficultySheet.Default.Of(WorldDifficulty.Hard).Damage, 1e-4f);
        }

        [Test]
        public void ABadSheetSaysWhyAndTheGameKeepsTheDefault()
        {
            Assert.IsFalse(DifficultySheet.Parse("difficulty,name,health\neasy,쉬움,1").Success);
            Assert.IsFalse(DifficultySheet.Parse("difficulty,name,health,damage\neasy,쉬움,1,1\neasy,쉬움,1,1").Success);
            Assert.IsFalse(DifficultySheet.Parse("difficulty,name,health,damage\nhard,어려움,0,1").Success);
            Assert.IsFalse(DifficultySheet.Parse("difficulty,name,health,damage\nnightmare,악몽,3,2").Success);
            DifficultySheet.Use(DifficultySheet.Parse("difficulty,name,health\neasy,쉬움,1"));
            Assert.AreSame(DifficultySheet.Default, DifficultySheet.Current);
            // A sheet that leaves a difficulty out still knows it (the design's row).
            var part = DifficultySheet.Parse("difficulty,name,health,damage\nhard,어려움,3,1.5");
            Assert.AreEqual(1.5f, part.Of(WorldDifficulty.Normal).Health, 1e-4f);
            Assert.AreEqual(3f, part.Of(WorldDifficulty.Hard).Health, 1e-4f);
            Assert.AreEqual(WorldDifficulty.Easy, DifficultySheet.FromByte(7));
            Assert.AreEqual(WorldDifficulty.Hard, DifficultySheet.FromByte(2));
        }

        [TestCase(WorldDifficulty.Easy, 1f, 1f)]
        [TestCase(WorldDifficulty.Normal, 1.5f, 1.1f)]
        [TestCase(WorldDifficulty.Hard, 2.5f, 1.3f)]
        public void EveryMonsterHasItsHealthAndBlowsMultiplied(WorldDifficulty difficulty, float health, float damage)
        {
            var world = Room(difficulty);
            Assert.AreEqual(difficulty, world.Difficulty);
            foreach (var kind in Monsters.Shipped.Monsters.Take(12))
            {
                var enemy = world.SpawnEnemy(kind, TileMap.Center(22, 20));
                Assert.AreEqual(kind.Health * health, enemy.MaxHealth, 1e-3f, kind.Id);
                Assert.AreEqual(enemy.MaxHealth, enemy.Health, 1e-3f, kind.Id);
                Assert.AreEqual(kind.Damage * damage, enemy.Damage, 1e-3f, kind.Id);
            }
        }

        [Test]
        public void AMonsterBlowOnAPlayerIsHarderOnHard()
        {
            int Blow(WorldDifficulty difficulty)
            {
                var world = Room(difficulty);
                var player = world.AddPlayer("앨리스", new Equipment());
                player.Health = player.Stats.MaxHealth;
                var enemy = world.SpawnEnemy(Monsters.Shipped.Find("slime"), TileMap.Center(22, 20));
                return world.Hurt(player, enemy, enemy.Damage);
            }
            int easy = Blow(WorldDifficulty.Easy), hard = Blow(WorldDifficulty.Hard);
            Assert.Greater(hard, easy);
        }

        [Test]
        public void ABigSlimesHalvesAreScaledToo()
        {
            var world = Room(WorldDifficulty.Hard);
            var player = world.AddPlayer("앨리스", new Equipment());
            var big = world.SpawnEnemy(Monsters.Shipped.Find("big_slime"), TileMap.Center(24, 20));
            world.Hurt(big, player, 100000);
            for (int i = 0; i < 4; i++) world.Step();
            var slime = Monsters.Shipped.Find("slime");
            var halves = world.Enemies.Where(e => e.Definition == slime).ToList();
            Assert.AreEqual(2, halves.Count);
            foreach (var half in halves)
            {
                Assert.AreEqual(slime.Health * 2.5f, half.MaxHealth, 1e-3f);
                Assert.AreEqual(slime.Damage * 1.3f, half.Damage, 1e-3f);
            }
        }

        [Test]
        public void ABossHasMoreHealthAndItsBlowsCountEvenOnceItIsGone()
        {
            var easy = Room(WorldDifficulty.Easy);
            var hard = Room(WorldDifficulty.Hard);
            var definition = Bosses.Shipped.Find("cave_warden");
            var calm = easy.PlaceBoss(definition, TileMap.Center(20, 20), 12);
            var fierce = hard.PlaceBoss(definition, TileMap.Center(20, 20), 12);
            Assert.AreEqual(definition.Health, calm.MaxHealth, 1e-3f);
            Assert.AreEqual(definition.Health * 2.5f, fierce.MaxHealth, 1e-3f);
            Assert.AreEqual(fierce.MaxHealth, fierce.Health, 1e-3f);
            Assert.AreEqual(10f, easy.BossBlow(calm.Id, 10f), 1e-4f);
            Assert.AreEqual(13f, hard.BossBlow(fierce.Id, 10f), 1e-4f);
            // Not the ground's (source 0) and not a player's.
            Assert.AreEqual(10f, hard.BossBlow(0, 10f), 1e-4f);
        }

        static System.Collections.Generic.List<HitRow> BossRows(WorldDifficulty difficulty) =>
            HitTable.Build(Gear.Data, Monsters.Shipped, Bosses.Shipped, DifficultySheet.Current.Of(difficulty).Damage, difficulty).Where(r => r.Group == "보스").ToList();

        // The owner's, 2026-12-22: no boss's blow kills a full bar only because the world is hard.
        [Test]
        public void AHardWorldsBossesLeaveAFullBarOfTheirBandsGearStanding()
        {
            var easy = BossRows(WorldDifficulty.Easy);
            var hard = BossRows(WorldDifficulty.Hard);
            Assert.AreEqual(easy.Count, hard.Count);
            Assert.Greater(hard.Count(r => r.Kind == HitKind.Ultimate), 20);
            for (int i = 0; i < hard.Count; i++)
            {
                // The black knight's judgement kills a full bar on easy on purpose (HitKind.Doom): no harder than that.
                float most = hard[i].Kind == HitKind.Doom ? easy[i].Geared : DamageBands.SparedShare;
                Assert.LessOrEqual(hard[i].Geared, most + 0.001f, $"{hard[i].Who} {hard[i].What}");
                Assert.GreaterOrEqual(hard[i].Geared, easy[i].Geared - 0.001f, $"{hard[i].Who} {hard[i].What}");
            }
        }

        // The cap came to the bosses under DamageBands.SparedLevel in a hard world alone: a normal one's blows are their
        // sheet's times 1.1, the finishing ones just short of a full bar.
        [Test]
        public void ANormalWorldsLesserBossesStrikeAsBefore()
        {
            Assert.IsFalse(DamageBands.Spares(DamageBands.SparedLevel - 1, WorldDifficulty.Easy));
            Assert.IsFalse(DamageBands.Spares(DamageBands.SparedLevel - 1, WorldDifficulty.Normal));
            Assert.IsTrue(DamageBands.Spares(1, WorldDifficulty.Hard));
            Assert.IsTrue(DamageBands.Spares(DamageBands.SparedLevel, WorldDifficulty.Normal));
            var finishers = BossRows(WorldDifficulty.Normal).Where(r => r.Kind == HitKind.Ultimate && r.Level <= DamageBands.SparedLevel).ToList();
            Assert.IsNotEmpty(finishers);
            foreach (var row in finishers) Assert.That(row.Geared, Is.InRange(0.97f, 0.995f), $"{row.Who} {row.What}");
        }

        [TestCase(WorldDifficulty.Easy, 0.86f, 0.92f)]
        [TestCase(WorldDifficulty.Normal, 0.97f, 0.995f)]
        [TestCase(WorldDifficulty.Hard, 0.93f, 0.95f)]
        public void TheFirstBossesFinisherAsItLands(WorldDifficulty difficulty, float least, float most)
        {
            var world = new World(Maps.Room(40), TileMap.Center(20, 5), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0, Difficulty = difficulty }, Gear.Data);
            var definition = Bosses.Shipped.Find("cave_warden");
            var boss = world.PlaceBoss(definition, TileMap.Center(20, 20), 12);
            var player = world.AddPlayer("a", HitTable.Wearing(Gear.Data, 1));
            world.GainExperience(player, Leveling.TotalFor(definition.Level + 1) - player.Experience);
            player.Position = boss.Position + new Vec2(0, -2);
            world.Step();
            var finisher = definition.Attacks.First(a => a.Id == "rockfall");
            Assert.AreEqual(HitKind.Ultimate, DamageBands.KindOf(finisher));
            Assert.IsTrue(world.ForceAttack(boss, finisher.Id));
            player.Health = player.Stats.MaxHealth;
            float dealt = 0;
            for (int i = 0; i < World.Ticks(6) && dealt == 0; i++)
            {
                world.Step();
                dealt = world.TakeEvents().Where(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == boss.Id).Select(e => (float)e.Amount).FirstOrDefault();
            }
            Assert.That(dealt / player.Stats.MaxHealth, Is.InRange(least, most));
            Assert.IsFalse(player.IsDead);
        }

        [Test]
        public void ChangingTheDifficultyRescalesTheMonstersAlreadyOut()
        {
            var world = Room(WorldDifficulty.Easy);
            var kind = Monsters.Shipped.Find("slime");
            var enemy = world.SpawnEnemy(kind, TileMap.Center(22, 20));
            enemy.Health = enemy.MaxHealth / 2;
            world.RestoreDifficulty(WorldDifficulty.Normal);
            Assert.AreEqual(WorldDifficulty.Normal, world.Difficulty);
            Assert.AreEqual(kind.Health * 1.5f, enemy.MaxHealth, 1e-3f);
            Assert.AreEqual(kind.Health * 0.75f, enemy.Health, 1e-3f);
            Assert.AreEqual(kind.Damage * 1.1f, enemy.Damage, 1e-3f);
        }

        [Test]
        public void TheDifficultyIsSavedAndAnOldSaveIsEasy()
        {
            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0, Difficulty = WorldDifficulty.Hard }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
            byte[] data = host.SaveWorld(now: 0);
            var save = WorldSave.Read(data, Tiles.Shipped, Gear.Data);
            Assert.AreEqual(WorldDifficulty.Hard, save.Difficulty);
            Assert.AreEqual(WorldDifficulty.Hard, WorldSave.ReadSummary(data, "w").Difficulty);
            var again = new WorldHost(save.Seed, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0 }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
            again.Restore(save);
            Assert.AreEqual(WorldDifficulty.Hard, again.World.Difficulty);

            // The same save as format 18 wrote it: no difficulty byte after the progress.
            int at = WorldSave.Magic.Length + 4 + 8 + 4 + 4 + 1 + 8 + 8 + 8 + 2 + 8 + 4 + 4 + 4 + 4;
            Assert.AreEqual((byte)WorldDifficulty.Hard, data[at]);
            var old = data.Take(at).Concat(data.Skip(at + 1)).ToArray();
            System.BitConverter.GetBytes(18).CopyTo(old, WorldSave.Magic.Length);
            var oldSave = WorldSave.Read(old, Tiles.Shipped, Gear.Data);
            Assert.AreEqual(WorldDifficulty.Easy, oldSave.Difficulty);
            Assert.AreEqual(WorldDifficulty.Easy, WorldSave.ReadSummary(old, "w").Difficulty);
            Assert.AreEqual(save.Seed, oldSave.Seed);
        }

        [Test]
        public void AJoinerIsToldTheHostsDifficulty()
        {
            var welcome = WelcomeMessage.Decode(new WelcomeMessage(3, 9, 64, 32, new Vec2(5, 6), new[] { 1, 0 }, difficulty: WorldDifficulty.Normal).Encode());
            Assert.AreEqual(WorldDifficulty.Normal, welcome.Difficulty);
            Assert.AreEqual(WorldDifficulty.Easy, WelcomeMessage.Decode(new WelcomeMessage(3, 9, 64, 32, new Vec2(5, 6), new[] { 1, 0 }).Encode()).Difficulty);

            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0, Difficulty = WorldDifficulty.Hard }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
            var client = new WorldClient("key", "앨리스", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, null, Tiles.Shipped);
            host.Receive(1, client.JoinMessage());
            for (int i = 0; i < 3; i++)
            {
                host.Tick();
                foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
            }
            Assert.AreEqual(WorldDifficulty.Hard, client.Difficulty);
            Assert.AreEqual(1.3f, client.DifficultyLevel.Damage, 1e-4f);
        }
    }
}

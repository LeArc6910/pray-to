using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Calling a felled boss back awakened (EB6 N19, World.BossAwaken): one step past the furthest felled, its health and
    // blows by rift_stages.csv or its own rows in boss_awaken.csv (the apostle), its attacks by boss_attacks.csv awaken, the
    // furthest kept with the world's records.
    public class BossAwakenTests
    {
        static readonly Vec2 Home = TileMap.Center(30, 30);
        const float Radius = 10;

        const string BossHeader = "id,name,health,health_per_player,armor,speed,radius,phases,roar,roar_radius,roar_damage,rune_count,awaken\n";
        const string AttackHeader = "boss,id,name,phases,shape,target,telegraph,damage,radius,length,angle,width,count,spread,speed,cooldown,weight,summon,awaken\n";

        static string Slam(string id, string awaken) => $"dummy,{id},{id},,circle,nearest,1,100,2,,,,1,,,1,10,,{awaken}\n";

        // The shipped antlion, its sheet let it awaken (none of the shipped ones may be edited for the others' tests).
        static BossDefinition Antlion()
        {
            string Read(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + file));
            var data = BossSheet.Parse(Read(BossSheet.BossesFile), Read(BossSheet.AttacksFile), Monsters.Shipped, Read(BossBeatSheet.BeatsFile));
            ArenaSheet.Parse(Read(ArenaSheet.File), data);
            var antlion = data.Find("antlion");
            antlion.Awakenings = 10;
            return antlion;
        }

        static (World World, BossDefinition Boss, Player Player) Felled()
        {
            var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var definition = Antlion();
            var player = world.AddPlayer("a", null);
            player.Inventory.AddMaterial(world.Loot.FindMaterial("call_iron"), 20);
            Assert.AreEqual(0, world.AwakeningsOpen(definition), "never felled");
            world.ForceFell(world.PlaceBoss(definition, Home, Radius));
            player.Position = Home + new Vec2(0, -2);
            return (world, definition, player);
        }

        static Boss Call(World world, Player player, int awakening)
        {
            player.Health = player.Stats.MaxHealth;
            player.Position = Home + new Vec2(0, -2);
            Assert.IsTrue(world.Offer(player.Id, world.CallSpots.Single().Id, awakening));
            for (int i = 0; i < World.Ticks(World.CallSeconds) + 1 && world.Bosses.Count == 0; i++) world.Step();
            return world.Bosses.Single();
        }

        [Test]
        public void EachStepOpensOnceTheOneBeforeItIsFelled()
        {
            var (world, definition, player) = Felled();
            Assert.AreEqual(1, world.AwakeningsOpen(definition));
            Assert.AreEqual(0, world.AwakeningOf("antlion"));

            var boss = Call(world, player, 7);
            Assert.AreEqual(1, boss.Awakening, "held to what is open");
            world.ForceFell(boss);
            Assert.AreEqual(1, world.AwakeningOf("antlion"));
            Assert.AreEqual(2, world.AwakeningsOpen(definition));

            // As it first was, or a lower one, takes nothing back.
            world.ForceFell(Call(world, player, 0));
            Assert.AreEqual(1, world.AwakeningOf("antlion"));

            for (int i = 2; i <= 10; i++) world.ForceFell(Call(world, player, i));
            Assert.AreEqual(10, world.AwakeningOf("antlion"));
            Assert.AreEqual(10, world.AwakeningsOpen(definition), "no further than the sheet's");
        }

        [Test]
        public void ItsHealthIsTheRowsAndAWipeSetsItBackToItsEmptyPlace()
        {
            var (world, definition, player) = Felled();
            for (int i = 1; i < 5; i++) world.ForceFell(Call(world, player, i));
            var boss = Call(world, player, 5);
            Assert.AreEqual(definition.Health * RiftStageSheet.Current.Of(5).Health, boss.MaxHealth, 0.5f);
            Assert.AreEqual(boss.MaxHealth, boss.Health, 0.5f);

            player.Position = TileMap.Center(30, 3);
            for (int i = 0; i < World.Ticks(10); i++) world.Step();
            Assert.IsEmpty(world.Bosses);
            Assert.AreEqual(4, world.AwakeningOf("antlion"), "a wipe is no win");
            Assert.AreEqual(0, world.CallSpots.Single().Awakening, "picked anew");
        }

        [Test]
        public void ItsBlowsAreTheRowsEvenAfterItHasGone()
        {
            var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var boss = world.PlaceBoss(Antlion(), Home, Radius);
            Assert.AreEqual(100, world.BossBlow(boss.Id, 100), 0.01f);
            world.ForceAwakening(boss, 10);
            float strong = 100 * RiftStageSheet.Current.Of(10).Damage;
            Assert.AreEqual(strong, world.BossBlow(boss.Id, 100), 0.01f);
            world.ForceFell(boss);
            Assert.AreEqual(strong, world.BossBlow(boss.Id, 100), 0.01f);
        }

        [Test]
        public void AnEndgameBossesBlowLeavesAFullBarStandingAtAnyAwakening()
        {
            var world = new World(Maps.Room(44), TileMap.Center(20, 5), Monsters.Shipped, 7, new WorldConfig { EnemyTarget = 0, Difficulty = WorldDifficulty.Hard }, Gear.Data);
            var home = TileMap.Center(22, 22);
            var boss = world.PlaceBoss(Bosses.Shipped.Find("gate_twins"), home, 12);
            world.ForceAwakening(boss, 10);
            Assert.AreEqual(10, boss.Twin.Awakening, "a pair together");
            var player = world.AddPlayer("a", HitTable.Wearing(Gear.Data, 6));
            world.GainExperience(player, Leveling.TotalFor(52) - player.Experience);
            player.Position = home + new Vec2(0, -5);
            world.Step();
            Assert.IsTrue(world.ForceAttack(boss, "frost_mirror"));
            player.Health = player.Stats.MaxHealth;
            for (int i = 0; i < World.Ticks(3); i++)
            {
                world.Step();
                foreach (var hit in world.TakeEvents().Where(e => e.Type == SimEventType.Hit && e.Target == player.Id && e.Source == boss.Id))
                    Assert.LessOrEqual(hit.Amount, player.Stats.MaxHealth * DamageBands.SparedShare);
                player.Health = player.Stats.MaxHealth;
            }
        }

        [Test]
        public void TheSheetSaysWhichAttacksAnAwakeningBringsAndTakes()
        {
            var data = Bosses.Parse(BossHeader + "dummy,허수아비,1000,50,0,2,1,50,1,3,10,1,10\n",
                AttackHeader + Slam("always", "") + Slam("early", "0-2") + Slam("late", "3"));
            Assert.IsEmpty(data.Errors);
            var definition = data.Find("dummy");
            Assert.AreEqual(10, definition.Awakenings);
            string Used(int awakening) => string.Join(" ", definition.Attacks.Where(a => a.InAwakening(awakening)).Select(a => a.Id));
            Assert.AreEqual("always early", Used(0));
            Assert.AreEqual("always early", Used(2));
            Assert.AreEqual("always late", Used(3));

            var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var player = world.AddPlayer("a", null);
            var boss = world.PlaceBoss(definition, Home, Radius);
            world.ForceAwakening(boss, 3);
            player.Position = Home + new Vec2(0, -3);
            world.WakeNow(boss);
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < World.Ticks(60); i++)
            {
                world.Step();
                player.Health = player.Stats.MaxHealth;
                if (boss.Attack != null) seen.Add(boss.Attack.Id);
            }
            CollectionAssert.AreEquivalent(new[] { "always", "late" }, seen);
        }

        [Test]
        public void WhatTheSheetCannotMeanIsSaid()
        {
            BossData With(string most, string awaken) => Bosses.Parse(BossHeader + $"dummy,허수아비,1000,50,0,2,1,,1,3,10,1,{most}\n", AttackHeader + Slam("a", "") + Slam("b", awaken));
            Assert.IsEmpty(With("10", "3").Errors);
            Assert.IsNotEmpty(With("11", "3").Errors);
            Assert.IsNotEmpty(With("10", "5-2").Errors);
            Assert.IsNotEmpty(With("10", "x").Errors);
            // A phase left with nothing as it first comes.
            Assert.IsNotEmpty(Bosses.Parse(BossHeader + "dummy,허수아비,1000,50,0,2,1,,1,3,10,1,10\n", AttackHeader + Slam("a", "1")).Errors);
        }

        [Test]
        public void TheFurthestIsKeptWithTheWorldsRecords()
        {
            var (world, definition, player) = Felled();
            world.ForceFell(Call(world, player, 1));
            world.ForceFell(Call(world, player, 2));
            var again = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            again.RestoreDungeons(world.DungeonRecords.ToList());
            Assert.AreEqual(2, again.AwakeningOf("antlion"));
            Assert.AreEqual(3, again.AwakeningsOpen(definition));
        }

        [Test]
        public void AnAwakenedOneDropsMoreRunes()
        {
            int Runes(int awakening)
            {
                var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
                var definition = Bosses.Parse(BossHeader + "dummy,허수아비,1000,50,0,2,1,,1,3,10,2,10\n", AttackHeader + Slam("a", "")).Find("dummy");
                var boss = world.PlaceBoss(definition, Home, Radius);
                world.ForceAwakening(boss, awakening);
                var player = world.AddPlayer("a", null);
                player.Position = Home + new Vec2(0, -8);
                world.WakeNow(boss);
                world.Hurt(boss, 100000);
                return world.GroundLoot.Count(l => l.Rune != null);
            }
            Assert.AreEqual(2, Runes(0));
            Assert.AreEqual(2 + RiftStageSheet.Current.Of(10).Runes, Runes(10));
        }

        // boss_awaken.csv: the four of level 60 have steps of their own, each with four tenths more health than the last, so that
        // whoever is far stronger than they first were finds a fight (Docs/BossHealthPlan.md). Their blows are what they were.
        [Test]
        public void TheLastFourHaveStepsOfTheirOwnAndTheOthersTheRifts()
        {
            Assert.IsEmpty(Bosses.Shipped.Errors);
            var last = new[] { "fallen_apostle", "void_devourer", "red_dragon", "black_hydra" };
            foreach (var own in last.Select(Bosses.Shipped.Find))
            {
                Assert.AreEqual(10, own.AwakenSteps.Count, own.Id);
                Assert.AreEqual(1, own.AwakenStep(0).Health, own.Id);
                Assert.AreEqual(1, own.AwakenStep(0).Damage, own.Id);
                for (int i = 1; i <= 10; i++)
                {
                    var step = own.AwakenStep(i);
                    Assert.AreEqual(1.4f, step.Health / own.AwakenStep(i - 1).Health, 0.02f, $"{own.Id} health at {i}");
                    Assert.LessOrEqual(step.Device, step.Health, $"{own.Id} devices at {i}");
                    Assert.GreaterOrEqual(step.Device, own.AwakenStep(i - 1).Device, $"{own.Id} devices at {i}");
                    if (own.Id == "void_devourer") Assert.AreEqual(RiftStageSheet.Current.Of(i).Damage, step.Damage, $"{own.Id} damage at {i}");
                    else Assert.Greater(step.Damage, own.AwakenStep(i - 1).Damage, $"{own.Id} damage at {i}");
                }
            }
            foreach (var other in Bosses.Shipped.Bosses.Where(b => b.Awakenings > 0 && !last.Contains(b.Id)))
                for (int i = 1; i <= other.Awakenings; i++)
                {
                    Assert.AreEqual(RiftStageSheet.Current.Of(i).Health, other.AwakenStep(i).Health, other.Id);
                    Assert.AreEqual(RiftStageSheet.Current.Of(i).Health, other.AwakenStep(i).Device, other.Id);
                    Assert.AreEqual(RiftStageSheet.Current.Of(i).Damage, other.AwakenStep(i).Damage, other.Id);
                }
        }

        [Test]
        public void ABossWithStepsOfItsOwnFightsByThemAndDropsTheRiftsRunes()
        {
            var data = OwnSteps("dummy,1,1.5,1.25\ndummy,2,3,2\n");
            Assert.IsEmpty(data.Errors);
            var world = new World(Maps.Room(60), TileMap.Center(30, 3), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var boss = world.PlaceBoss(data.Find("dummy"), Home, Radius);
            float health = boss.MaxHealth;
            world.ForceAwakening(boss, 1);
            Assert.AreEqual(health * 1.5f, boss.MaxHealth, 0.5f);
            Assert.AreEqual(125, world.BossBlow(boss.Id, 100), 0.01f);
            world.ForceAwakening(boss, 2);
            Assert.AreEqual(health * 3, boss.MaxHealth, 0.5f);
            Assert.AreEqual(200, world.BossBlow(boss.Id, 100), 0.01f);

            var player = world.AddPlayer("a", null);
            player.Position = Home + new Vec2(0, -8);
            world.WakeNow(boss);
            world.Hurt(boss, 100000);
            Assert.AreEqual(1 + RiftStageSheet.Current.Of(2).Runes, world.GroundLoot.Count(l => l.Rune != null));
        }

        [TestCase("dummy,1,1.5,1.2\n", TestName = "A step left out")]
        [TestCase("dummy,2,1.5,1.2\ndummy,1,1.5,1.2\n", TestName = "Steps out of order")]
        [TestCase("dummy,1,1.5,1.2\ndummy,2,0,1.2\n", TestName = "No health")]
        [TestCase("dummy,1,1.5,1.2\ndummy,2,2,x\n", TestName = "Not a number")]
        [TestCase("nobody,1,1.5,1.2\n", TestName = "No such boss")]
        public void StepsThatCannotStandAreSaid(string rows) => Assert.IsNotEmpty(OwnSteps(rows).Errors);

        // What its devices grow by may be a column of its own; left out or blank, it is its health's.
        [Test]
        public void ItsDevicesMayGrowBySlowerStepsThanItsHealth()
        {
            var with = BossSheet.Parse(BossHeader + "dummy,허수아비,1000,50,0,2,1,,1,3,10,1,2\n", AttackHeader + Slam("a", ""), Monsters.Shipped,
                awakenCsv: "boss,stage,health,damage,device\ndummy,1,2,1.1,1.5\ndummy,2,4,1.2,\n");
            Assert.IsEmpty(with.Errors);
            Assert.AreEqual(1.5f, with.Find("dummy").AwakenStep(1).Device);
            Assert.AreEqual(4, with.Find("dummy").AwakenStep(2).Device);
            Assert.AreEqual(3, OwnSteps("dummy,1,1.5,1.25\ndummy,2,3,2\n").Find("dummy").AwakenStep(2).Device);
            Assert.IsNotEmpty(BossSheet.Parse(BossHeader + "dummy,허수아비,1000,50,0,2,1,,1,3,10,1,1\n", AttackHeader + Slam("a", ""), Monsters.Shipped,
                awakenCsv: "boss,stage,health,damage,device\ndummy,1,2,1.1,0\n").Errors);
        }

        // The dummy, awakening twice, with these rows of boss_awaken.csv.
        static BossData OwnSteps(string rows) => BossSheet.Parse(BossHeader + "dummy,허수아비,1000,50,0,2,1,,1,3,10,1,2\n", AttackHeader + Slam("a", ""),
            Monsters.Shipped, awakenCsv: "boss,stage,health,damage\n" + rows);
    }
}

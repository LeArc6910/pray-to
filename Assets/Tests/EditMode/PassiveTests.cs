using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The passive tree (World.Passives.cs, Docs/Classes.md 패시브 트리).
    public class PassiveTests
    {
        static readonly ClassData Data = Classes.Shipped;
        static PassiveNode Point(string id) => Data.FindPassive(id);

        static World Room(out Player player, int level)
        {
            var world = new World(Maps.Room(10), TileMap.Center(5, 5), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            world.GainExperience(player, Leveling.TotalFor(level));
            return world;
        }

        [Test]
        public void TheShippedTreeHangsTogetherFromOneStart()
        {
            Assert.IsTrue(Data.Success, string.Join("\n", Data.Errors));
            Assert.That(Data.Passives.Count, Is.GreaterThanOrEqualTo(30));
            Assert.AreSame(Point("start"), Data.PassiveStart);
            Assert.IsTrue(Data.Passives.Where(p => !p.IsStart).All(p => p.Modifiers.Count > 0), "every point gives something");
            Assert.That(Data.Passives.Count(p => p.Notable), Is.GreaterThanOrEqualTo(8));
            CollectionAssert.AreEquivalent(new[] { "str1", "dex1", "int1", "sum1", "grd1", "exp1" }, Point("start").Links.Select(p => p.Id), "six branches (Docs/ClassW0.md P1)");
        }

        [Test]
        public void TheTreeIsTooBigToFillAndHasKeystonesWithACostAndAWayForEachClass()
        {
            // P1 (Docs/ClassW0.md, Docs/ProgressionReview.md 8절): 120~140 points for the 49 a character gets, many
            // keystones that turn a rule over at a price, and a suggested way for every class.
            Assert.That(Data.Passives.Count, Is.InRange(120, 140));
            var keystones = Data.Passives.Where(p => p.Keystone).ToList();
            Assert.That(keystones.Count, Is.GreaterThanOrEqualTo(12));
            foreach (var keystone in keystones)
            {
                Assert.IsTrue(keystone.Notable, keystone.Id + " is drawn big");
                Assert.IsTrue(keystone.Modifiers.Any(m => m.Value < 0), keystone.Id + " has a cost");
            }
            Assert.IsTrue(Data.Passives.Any(p => p.Effects.Count > 0 && p.Keystone), "some keystones bring a gear effect");
            foreach (var owner in Classes.Shipped.Classes)
            {
                var way = Data.Passives.Where(p => p.OnPathOf(new[] { owner })).ToList();
                Assert.That(way.Count, Is.GreaterThanOrEqualTo(10), owner.Id);
                Assert.IsTrue(way.Any(p => p.Keystone), owner.Id + "'s way ends at a keystone");
                // The way hangs together from the start.
                var reached = new HashSet<PassiveNode> { Data.PassiveStart };
                bool grew = true;
                while (grew)
                {
                    grew = false;
                    foreach (var p in way.Where(p => !reached.Contains(p) && p.Links.Any(reached.Contains)).ToList()) grew |= reached.Add(p);
                }
                CollectionAssert.IsSubsetOf(way, reached, owner.Id + "'s way is one piece");
            }
        }

        [Test]
        public void AKeystonesEffectCountsLikeGear()
        {
            var world = new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var player = world.AddPlayer("a", null);
            player.Experience = Leveling.TotalFor(50);
            World.RestorePassives(player, Data, new[] { "str1", "str2", "str3", "str4", "str12", "str13", "str14", "str_k1", "str5", "str6", "str7", "str11", "str15", "str_k2" });
            player.RefreshStats();
            Assert.Greater(player.Stats.Effects.LowHealthMore, 0, "광전사의 피: more damage at low health");
        }

        [Test]
        public void SheetErrorsNameTheRow()
        {
            var data = ClassSheet.Parse(Classes.ClassesHeader, Classes.SkillsHeader,
                "id,name,x,y,links,stats,kind\n" +
                "s,시작,0,0,,,start\n" +
                "a,가,1,0,s|nowhere,Damage+5%,\n" +
                "b,나,1,0,s,Damage+5%,\n" +
                "c,다,2,0,,Damage+5%,huge\n" +
                "d,라,3,0,,Damage+1~5,\n" +
                "e,마,4,0,,Damage+5%,\n");
            string errors = string.Join("\n", data.Errors);
            StringAssert.Contains("passives.csv 3행: 이어진 점 'nowhere'", errors);
            StringAssert.Contains("passives.csv 4행: (1, 0)에 이미", errors);
            StringAssert.Contains("passives.csv 5행: kind 'huge'", errors);
            StringAssert.Contains("passives.csv 6행", errors);
            StringAssert.Contains("'e'는 시작점에서 이어지지 않습니다", errors);
        }

        [Test]
        public void APointALevelSpentNextToWhatIsTaken()
        {
            var world = Room(out var player, level: 3);
            Assert.AreEqual(2, player.PassivePoints);
            Assert.IsFalse(world.AllocatePassive(player.Id, Point("str2")), "not next to the start or a taken point");
            Assert.IsFalse(world.AllocatePassive(player.Id, Point("start")), "the start is not taken");

            float health = player.Stats.MaxHealth;
            Assert.IsTrue(world.AllocatePassive(player.Id, Point("str1")));
            Assert.AreEqual(health * 1.05f, player.Stats.MaxHealth, 0.01f, "MaxHealth+5%");
            Assert.IsFalse(world.AllocatePassive(player.Id, Point("str1")), "once");
            Assert.IsTrue(world.AllocatePassive(player.Id, Point("str2")));
            Assert.AreEqual(0, player.PassivePoints);
            Assert.IsFalse(world.AllocatePassive(player.Id, Point("dex1")), "no points left");

            // Taking them back costs coins a point (2026-11-09).
            var coin = Gear.Data.FindMaterial(World.Coin);
            Assert.IsFalse(world.ResetPassives(player.Id), "no coins");
            player.Inventory.AddMaterial(coin, 2 * ClassRules.PassiveResetCoinsPerPoint);
            int version = player.InventoryVersion;
            Assert.IsTrue(world.ResetPassives(player.Id));
            Assert.AreEqual(0, player.Inventory.CountOf(coin));
            Assert.AreEqual(2, player.PassivePoints);
            Assert.AreEqual(health, player.Stats.MaxHealth, 0.01f);
            Assert.Greater(player.InventoryVersion, version, "so the client hears of it and the character is saved");
        }

        [Test]
        public void TheBagMessageCarriesThePointsTaken()
        {
            var message = InventoryMessage.Decode(new InventoryMessage(new Equipment(), new Inventory(), new[] { 1, 12 }).Encode(Gear.Data), Gear.Data);
            CollectionAssert.AreEqual(new[] { 1, 12 }, message.Passives);
        }

        [Test]
        public void ASavedCharacterGetsBackWhatStillJoinsUpAndFits()
        {
            var world = Room(out var player, level: 3);
            // Out of order, one that does not join up, and more than two points.
            World.RestorePassives(player, Data, new[] { "str2", "str1", "dex5", "int1" });
            CollectionAssert.AreEquivalent(new[] { "str1", "str2" }, player.Passives.Select(p => p.Id), "str2 after str1; dex5 hangs on nothing; no third point");

            var saved = CharacterSave.Read(CharacterSave.Write(player.Equipment, player.Inventory, player.Experience, passives: player.Passives.Select(p => p.Id)),
                Gear.Data);
            CollectionAssert.AreEqual(new[] { "str1", "str2" }, saved.Passives);
        }
    }
}

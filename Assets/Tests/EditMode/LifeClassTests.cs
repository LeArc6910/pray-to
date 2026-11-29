using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The life classes' frame (Docs/ClassW0.md W0d): six classes and thirty-six skills in their sheets, two chosen apart
    // from the combat classes (an empty slot free, a change for coins), experience from each class's own actions up to
    // level 10, kept in the character save (format 23) and told to the client.
    public class LifeClassTests
    {
        static LifeClassData Sheet => Classes.Shipped.Life;
        static LifeClassDefinition Chef => Sheet.Find("chef");
        static LifeClassDefinition Smith => Sheet.Find("blacksmith");
        static LifeClassDefinition Explorer => Sheet.Find("explorer");
        static MaterialDefinition Coin => Gear.Data.FindMaterial("coin");

        static World Room() =>
            new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, loot: Gear.Data);

        [Test]
        public void TheSheetsHaveSixClassesOfSixSkills()
        {
            Assert.IsTrue(Classes.Shipped.Success, string.Join("\n", Classes.Shipped.Errors));
            Assert.AreEqual(6, Sheet.Classes.Count);
            Assert.AreEqual(36, Sheet.Skills.Count);
            foreach (var life in Sheet.Classes)
            {
                CollectionAssert.AreEqual(LifeClassRules.SkillLevels, life.Skills.Select(s => s.Level), life.Id);
                Assert.IsNotEmpty(life.Actions, life.Id);
            }
            CollectionAssert.AreEqual(new[] { "brew", "herb" }, Sheet.Find("alchemist").Actions);
        }

        [Test]
        public void TheSheetsRefuseWhatDoesNotFit()
        {
            var data = LifeClassSheet.Parse("id,name,description,actions\na,가,,sing\nb,나,,cook\n",
                "id,name,class,level,description\ns1,s1,b,2,\ns2,s2,nobody,1,\n");
            Assert.IsFalse(data.Success);
            Assert.IsTrue(data.Errors.Any(e => e.Contains("life_classes.csv 2행") && e.Contains("sing")), string.Join("\n", data.Errors));
            Assert.IsTrue(data.Errors.Any(e => e.Contains("life_skills.csv 2행") && e.Contains("level 1")), string.Join("\n", data.Errors));
            Assert.IsTrue(data.Errors.Any(e => e.Contains("life_skills.csv 3행") && e.Contains("nobody")), string.Join("\n", data.Errors));
        }

        [Test]
        public void TwoAreChosenFreeIntoEmptySlotsAndAChangeCostsCoins()
        {
            var world = Room();
            var player = world.AddPlayer("a", null);
            Assert.IsTrue(world.ChooseLifeClasses(player.Id, new[] { Chef }));
            Assert.IsTrue(world.ChooseLifeClasses(player.Id, new[] { Chef, Smith }), "the second slot is free too");
            Assert.IsFalse(world.ChooseLifeClasses(player.Id, new[] { Chef, Smith, Explorer }), "two at most");
            Assert.IsFalse(world.ChooseLifeClasses(player.Id, new[] { Chef, Chef }), "not one twice");
            Assert.IsFalse(world.ChooseLifeClasses(player.Id, new[] { Chef, Explorer }), "giving one up costs coins");
            player.Inventory.AddMaterial(Coin, LifeClassRules.ChangeCoins + 5);
            Assert.IsTrue(world.ChooseLifeClasses(player.Id, new[] { Chef, Explorer }));
            Assert.AreEqual(5, player.Inventory.CountOf(Coin));
            CollectionAssert.AreEqual(new[] { Chef, Explorer }, player.LifeClasses);
        }

        [Test]
        public void EachClassGrowsFromItsOwnActionsToLevelTen()
        {
            var world = Room();
            var player = world.AddPlayer("a", null);
            world.ChooseLifeClasses(player.Id, new[] { Chef, Smith });
            world.TakeEvents();
            world.LifeAction(player, LifeClassRules.Cook);
            Assert.AreEqual(LifeClassRules.WorthOf(LifeClassRules.Cook), player.LifeClassExperienceOf(Chef));
            Assert.AreEqual(0, player.LifeClassExperienceOf(Smith), "not the smith's work");
            world.LifeAction(player, LifeClassRules.Dungeon);
            Assert.AreEqual(0, player.LifeClassExperienceOf(Explorer), "not chosen: nothing");

            int needed = (LifeClassRules.TotalFor(2) + LifeClassRules.WorthOf(LifeClassRules.Cook) - 1) / LifeClassRules.WorthOf(LifeClassRules.Cook);
            world.LifeAction(player, LifeClassRules.Cook, needed);
            Assert.AreEqual(2, player.LifeClassLevel(Chef));
            var up = world.TakeEvents().Single(e => e.Type == SimEventType.LifeClassLevel);
            Assert.AreEqual(Chef.Index * 16 + 2, up.Amount);

            world.LifeAction(player, LifeClassRules.Anvil, 100000);
            Assert.AreEqual(LifeClassRules.MaxLevel, player.LifeClassLevel(Smith));
            Assert.AreEqual(LifeClassRules.TotalFor(LifeClassRules.MaxLevel), player.LifeClassExperienceOf(Smith), "no further than the top");
        }

        [Test]
        public void AnvilWorkTeachesTheSmith()
        {
            var map = Maps.Room(12);
            map[6, 7] = TileType.Anvil;
            var world = new World(map, TileMap.Center(6, 6), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            var player = world.AddPlayer("a", null);
            world.ChooseLifeClasses(player.Id, new[] { Smith });
            world.Give(player, Gear.Plain("iron_sword"));
            var sword = player.Inventory.Items.Last();
            player.Inventory.AddMaterial(Gear.Data.FindMaterial(World.Essence), 50);
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("iron_bar"), 50);
            Assert.IsTrue(world.UpgradeItem(player.Id, sword.Id));
            Assert.AreEqual(LifeClassRules.WorthOf(LifeClassRules.Anvil), player.LifeClassExperienceOf(Smith));
        }

        [Test]
        public void TheSaveAndTheMessageKeepThem()
        {
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), lifeClasses: new[] { "chef", "explorer" },
                lifeClassExperience: new[] { ("chef", 300), ("blacksmith", 40) });
            var save = CharacterSave.Read(bytes, Gear.Data);
            Assert.AreEqual(CharacterSave.FormatVersion, save.Version);
            CollectionAssert.AreEqual(new[] { "chef", "explorer" }, save.LifeClasses);
            CollectionAssert.AreEqual(new[] { ("chef", 300), ("blacksmith", 40) }, save.LifeClassExperience);

            var player = Room().AddPlayer("a", null);
            World.RestoreLifeClasses(player, Sheet, save.LifeClasses.Concat(new[] { "nobody", "blacksmith" }), save.LifeClassExperience);
            CollectionAssert.AreEqual(new[] { Chef, Explorer }, player.LifeClasses, "unknown ids dropped, two at most");
            Assert.AreEqual(300, player.LifeClassExperienceOf(Chef));

            var message = LifeMessage.Decode(new LifeMessage(new[] { 1, 2, 3, 4 }, null, new[] { Chef.Index }, new[] { (Chef.Index, 300) }).Encode());
            CollectionAssert.AreEqual(new[] { Chef.Index }, message.Classes);
            CollectionAssert.AreEqual(new[] { (Chef.Index, 300) }, message.ClassExperience);
        }
    }
}

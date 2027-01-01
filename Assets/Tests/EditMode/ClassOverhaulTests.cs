using System;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The class overhaul's frame (Docs/ClassW0.md W0a): two classes, twelve skill slots a class with an ultimate pair,
    // rank-5 forks as data, roles and old ids in classes.csv, saves from before reshaped, unused weapon kinds hidden.
    public class ClassOverhaulTests
    {
        const string ClassesHeader = "id,name,description,passive,weapon,role,mechanic,old\n";
        const string SkillsHeader = "id,name,class,kind,tags,damage,cooldown,radius,speed,range,duration,modifiers,grants,description,level,slot,ultimate,fork_a,fork_b\n";

        static string Nova(string id, string owner, int level = 1, string slot = "", string ultimate = "", string forkA = "", string forkB = "") =>
            $"{id},{id},{owner},nova,fire,50,2,1,,,,,,,{level},{slot},{ultimate},{forkA},{forkB}\n";

        static ClassData Knight()
        {
            string skills = SkillsHeader;
            for (int i = 1; i <= 11; i++)
                skills += Nova("k" + i, "knight", i == 1 ? 1 : 2 * i, forkA: i == 5 ? "Damage+10%" : "", forkB: i == 5 ? "CooldownRecovery+10%" : "");
            skills += Nova("wall", "knight", 35, ultimate: "yes") + Nova("judgement", "knight", 35, ultimate: "yes");
            return ClassSheet.Parse(ClassesHeader + "knight,기사,,,melee,tank,test_charge,warrior|old_guard\nmage,마법사,,,magic,support,,\n",
                skills + Nova("m1", "mage"));
        }

        [Test]
        public void AClassHasElevenSkillsAndTwoUltimatesInTheTwelfthSlot()
        {
            var data = Knight();
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            var knight = data.Find("knight");
            Assert.AreEqual(13, knight.Skills.Count);
            Assert.AreEqual(ClassRole.Tank, knight.Role);
            Assert.AreEqual(ClassRole.Support, data.Find("mage").Role);
            Assert.AreEqual("test_charge", knight.Mechanic);
            CollectionAssert.AreEqual(new[] { "warrior", "old_guard" }, knight.Old);
            CollectionAssert.AreEqual(Enumerable.Range(1, 11), knight.Skills.Where(s => !s.IsUltimate).Select(s => s.Slot), "slots in sheet order");
            CollectionAssert.AreEqual(new[] { "wall", "judgement" }, knight.Ultimates.Select(s => s.Id));
            Assert.IsTrue(knight.Ultimates.All(u => u.Slot == ClassRules.MaxSkillsPerClass && u.MaxRank == SkillRules.UltimateRanks));
            Assert.AreEqual(11, ClassRules.AllSkillsFor(new[] { knight }).Count, "the ultimates have a slot of their own");
            var forked = knight.Skills.Single(s => s.Id == "k5");
            Assert.IsTrue(forked.HasFork);
            Assert.AreEqual(StatType.Damage, forked.ForkA.Modifiers.Single().Stat);
            Assert.IsFalse(knight.Skills[0].HasFork);
            // A save's old class turns into the new one; a known id stays itself.
            Assert.AreSame(knight, ClassRules.Migrate(data, "warrior"));
            Assert.AreSame(knight, ClassRules.Migrate(data, "knight"));
            Assert.IsNull(ClassRules.Migrate(data, "nobody"));
            CollectionAssert.AreEqual(new[] { knight }, ClassRules.Choose(data, new[] { "warrior", "knight", "old_guard" }, 2), "one class however many old names");
        }

        [Test]
        public void TheTwelveSlotSheetRefusesWhatDoesNotFit()
        {
            string skills = SkillsHeader;
            for (int i = 1; i <= 12; i++) skills += Nova("b" + i, "busy");
            skills += Nova("u1", "busy", 35, ultimate: "yes") + Nova("u2", "busy", 35, ultimate: "yes") + Nova("u3", "busy", 35, ultimate: "yes");
            var data = ClassSheet.Parse(ClassesHeader + "busy,바쁜 이,,,,,,\nlone,외톨이,,,,healer,,\n", skills);
            AssertError(data, "classes.csv 3행", "role");
            AssertError(data, "skills.csv 13행", "일반 스킬이 11개를 넘습니다");
            AssertError(data, "skills.csv 16행", "필살기가 2개를 넘습니다");
            Assert.AreEqual(3, data.Errors.Count, string.Join("\n", data.Errors));
        }

        [Test]
        public void SlotsUltimatesAndForksAreChecked()
        {
            var data = ClassSheet.Parse(ClassesHeader + "lone,외톨이,,,,,,\n",
                SkillsHeader + Nova("first", "lone") + Nova("odd", "lone", slot: "12") + Nova("half", "lone", forkA: "Damage+5%")
                + Nova("ul", "lone", 35, ultimate: "yes", slot: "3") + Nova("twice", "lone", slot: "1"));
            AssertError(data, "skills.csv 3행", "slot은 1에서 11");
            AssertError(data, "skills.csv 4행", "둘 다 적거나");
            AssertError(data, "skills.csv 5행", "필살기의 slot은 12");
            AssertError(data, "skills.csv 6행", "slot 1이 이미");
            Assert.AreEqual(4, data.Errors.Count, string.Join("\n", data.Errors));
        }

        [Test]
        public void OnlyOneUltimateOfTheTwoIsLearnedAndItKeepsOutOfTheSkillSlots()
        {
            var data = Knight();
            var knight = data.Find("knight");
            var world = new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var player = world.AddPlayer("a", null, knight);
            player.Experience = Leveling.TotalFor(50);
            var wall = knight.Ultimates.First();
            var judgement = knight.Ultimates.Last();
            Assert.IsTrue(world.LearnSkill(player.Id, wall));
            Assert.IsFalse(world.LearnSkill(player.Id, judgement), "the other ultimate is shut while one is learned");
            Assert.IsFalse(SkillRules.CanRaise(player, judgement));
            Assert.IsTrue(world.LearnSkill(player.Id, wall));
            Assert.IsTrue(world.LearnSkill(player.Id, wall));
            Assert.AreEqual(3, player.RankOf(wall));
            Assert.IsFalse(world.LearnSkill(player.Id, wall), "an ultimate goes up to rank 3");
            CollectionAssert.DoesNotContain(player.Skills, wall, "not in the four slots");
            Assert.IsTrue(world.LearnSkill(player.Id, knight.Skills[1]));
            CollectionAssert.Contains(player.Skills, knight.Skills[1]);
        }

        [Test]
        public void ASaveFromBeforeTheOverhaulKeepsTwoClassesAndHasEveryPointBack()
        {
            var gear = Gear.Wearing("iron_sword");
            byte[] bytes = CharacterSave.Write(gear, new Inventory(), Leveling.TotalFor(30), passives: new[] { "str1", "str2" },
                skillRanks: new[] { ("whirlwind", 3), ("war_cry", 2), ("fireball", 4) }, supports: new[] { ("war_cry", "support_area") },
                classes: new[] { "warrior", "fire_mage", "archer" }, skillOrder: new[] { 0, 1, 6, 7 });

            var now = CharacterSave.Read(bytes, Gear.Data);
            Assert.IsFalse(now.Reshaped, "a save of this format stays as written");
            Assert.AreEqual(3, now.SkillRanks.Count);

            bytes = Gear.BeforeEnchants(bytes, gear[ItemSlot.Weapon]);
            BitConverter.GetBytes(CharacterSave.OverhaulVersion - 1).CopyTo(bytes, 4);
            var old = CharacterSave.Read(bytes, Gear.Data);
            Assert.IsTrue(old.Reshaped);
            CollectionAssert.AreEqual(new[] { "warrior", "fire_mage" }, old.Classes, "the third class is left");
            CollectionAssert.IsEmpty(old.SkillRanks);
            CollectionAssert.IsEmpty(old.Passives, "the passive tree taken back once for free");
            CollectionAssert.IsEmpty(old.SkillOrder);
            Assert.IsTrue(old.Warnings.Any(w => w.Contains("[스킬] 창에서 다시 배웁니다")), string.Join("\n", old.Warnings));
            Assert.IsTrue(old.Warnings.Any(w => w.Contains("3번째 클래스를 뺐습니다")));

            // As the host puts it back: the first skills known again, every point to spend, the crystal in the bag.
            var world = new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var classes = ClassRules.Choose(Classes.Shipped, old.Classes, ClassRules.DefaultMaxClasses);
            var player = world.AddPlayer("a", old.Equipment, old.Bag, classes.ToArray());
            player.Experience = old.Experience;
            World.RestoreSkills(player, Classes.Shipped, old.SkillRanks);
            World.RestoreSupports(player, Classes.Shipped, Gear.Data, old.Supports);
            Assert.AreEqual(1, player.RankOf(Classes.Skill("shield_bash")));
            Assert.AreEqual(1, player.RankOf(Classes.Skill("fireball")));
            Assert.AreEqual(0, player.RankOf(Classes.Skill("war_cry")));
            Assert.AreEqual(29, player.SkillPoints, "all of level 30's");
            Assert.AreEqual(1, player.Inventory.CountOf(Gear.Data.FindMaterial("support_area")));
        }

        [Test]
        public void HiddenWeaponKindsDoNotDrop()
        {
            foreach (string id in new[] { "spear", "hammer", "throwing" })
                Assert.IsTrue(Gear.Data.WeaponKinds.Single(k => k.Id == id).Hidden, id);
            Assert.IsFalse(Gear.Data.WeaponKinds.Single(k => k.Id == "sword").Hidden);
            Assert.IsTrue(Gear.Data.FindBase("copper_spear").IsHidden, "kept in the sheets");
            var loot = new LootGenerator(Gear.Data);
            foreach (int level in new[] { 1, 10, 20, 30, 40 })
            {
                var bases = loot.BasesAt(level);
                Assert.IsFalse(bases.Any(b => b.IsHidden), $"level {level}: {string.Join(", ", bases.Where(b => b.IsHidden).Select(b => b.Id))}");
                Assert.IsTrue(bases.Any(b => b.Kind?.Id == "sword"), $"level {level} still drops swords");
            }
        }

        [Test]
        public void HiddenWeaponKindsDoNotDropFromBossesElitesOrRifts()
        {
            var loot = new LootGenerator(Gear.Data);
            var hidden = Gear.Data.Bases.Where(b => b.IsLegendary && b.IsHidden).ToList();
            Assert.IsNotEmpty(hidden, "the boss hammers and the like stay in the sheets");
            foreach (string source in Gear.Data.Bases.Where(b => b.IsLegendary).Select(b => b.Legendary).Distinct())
            {
                var drops = loot.DropsOf(source).ToList();
                Assert.IsFalse(drops.Any(b => b.IsHidden), $"{source}: {string.Join(", ", drops.Where(b => b.IsHidden).Select(b => b.Id))}");
                Assert.AreEqual(loot.LegendariesOf(source).Count(b => !b.IsHidden), drops.Count, source);
            }
        }

        static void AssertError(ClassData data, string where, string what) =>
            Assert.IsTrue(data.Errors.Any(e => e.Contains(where) && e.Contains(what)), $"no '{where}' error with '{what}' in:\n{string.Join("\n", data.Errors)}");
    }
}

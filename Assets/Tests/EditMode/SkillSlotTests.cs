using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The eight skill slots in two rows, the skills that use themselves, and the kept slot layouts (Docs/Classes.md,
    // 스킬 칸, 2026-12-03).
    public class SkillSlotTests
    {
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
        static readonly ClassDefinition FireMage = Classes.Shipped.Find("fire_mage");
        static readonly ClassDefinition Summoner = Classes.Shipped.Find("summoner");
        static SkillDefinition Skill(string id) => Classes.Skill(id);

        static World Room(int size = 40) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });

        static void Run(World world, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                world.Step();
                world.TakeEvents();
            }
        }

        static Player Learned(World world, params ClassDefinition[] classes)
        {
            var player = world.AddPlayer("a", null, classes);
            player.Experience = Leveling.TotalFor(40);
            World.TeachAll(player, 1);
            return player;
        }

        static int Slot(Player player, string id) => player.Skills.ToList().FindIndex(s => s.Id == id);

        [Test]
        public void EightSlotsInTwoRowsOfFour()
        {
            Assert.AreEqual(8, ClassRules.SkillSlots);
            Assert.AreEqual(4, ClassRules.RowSlots);
            Assert.AreEqual(2, ClassRules.DefaultMaxClasses, "two classes, four slots each by default");
            var player = Learned(Room(), Warrior, FireMage);
            Assert.AreEqual(8, player.Skills.Count);
        }

        [Test]
        public void AnOldOrderOfFourComesBackAsRowA()
        {
            var world = Room();
            var player = Learned(world, Warrior, FireMage);
            // A save from the four slots (fireball, shield_bash, flame_brand, block_stance).
            Assert.IsTrue(world.ChangeClasses(player.Id, player.Classes, new[] { 11, 0, 12, 1 }));
            CollectionAssert.AreEqual(new[] { "fireball", "shield_bash", "flame_brand", "block_stance" }, player.Skills.Take(4).Select(s => s.Id));
            Assert.AreEqual(8, player.Skills.Count, "the defaults fill row B");
            Assert.IsEmpty(player.AutoSkills, "nothing uses itself until the player says so");
        }

        [Test]
        public void OnlySummonsAndHarmlessBuffsMayUseThemselves()
        {
            Assert.IsTrue(ClassRules.CanAuto(Skill("spirits")), "a summon");
            Assert.IsTrue(ClassRules.CanAuto(Skill("block_stance")), "a buff");
            Assert.IsTrue(ClassRules.CanAuto(Skill("flame_brand")));
            Assert.IsFalse(ClassRules.CanAuto(Skill("shield_bash")), "an attack");
            Assert.IsFalse(ClassRules.CanAuto(Skill("fireball")));
            Assert.IsFalse(ClassRules.CanAuto(Skill("charge")), "a dash");
            Assert.IsFalse(ClassRules.CanAuto(Skill("berserk_whirl")), "a buff that strikes");
            Assert.IsFalse(ClassRules.CanAuto(Skill("flame_shield")));
            Assert.IsFalse(ClassRules.CanAuto(Skill("meteor_shower")), "an ultimate");
            Assert.IsFalse(ClassRules.CanAuto(null));

            var world = Room();
            var player = Learned(world, Warrior, FireMage);
            Assert.IsFalse(world.SetAutoSkill(player.Id, Skill("shield_bash"), true));
            Assert.IsFalse(world.SetAutoSkill(player.Id, Skill("spirits"), true), "not one of the player's classes");
            Assert.IsTrue(world.SetAutoSkill(player.Id, Skill("block_stance"), true));
            Assert.IsTrue(player.IsAuto(Skill("block_stance")));
            Assert.IsTrue(world.SetAutoSkill(player.Id, Skill("block_stance"), false));
            Assert.IsFalse(player.IsAuto(Skill("block_stance")));
        }

        [Test]
        public void AutoSkillsUseThemselvesOnlyInAFight()
        {
            var world = Room();
            var player = Learned(world, Summoner);
            int slot = Slot(player, "spirits");
            Assert.GreaterOrEqual(slot, 0);
            int kit = player.KitVersion;
            Assert.IsTrue(world.SetAutoSkill(player.Id, Skill("spirits"), true));
            Assert.Greater(player.KitVersion, kit, "the client hears of it");

            Run(world, 20);
            Assert.AreEqual(0, player.CooldownTicks(slot), "no monster near: it waits");
            Assert.IsFalse(world.InCombat(player));

            world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(3, 0));
            Assert.IsTrue(world.InCombat(player));
            Run(world, 2);
            Assert.Greater(player.CooldownTicks(slot), 0, "a monster near: the summon goes out by itself");

            var far = Room();
            var alone = Learned(far, Summoner);
            far.SetAutoSkill(alone.Id, Skill("spirits"), true);
            far.SpawnEnemy(Monsters.Dummy, alone.Position + new Vec2(ClassRules.CombatRange + 3, 0));
            Run(far, 5);
            Assert.AreEqual(0, alone.CooldownTicks(Slot(alone, "spirits")), "too far to be a fight");
        }

        [Test]
        public void AnAutoBuffIsNotCastAgainWhileItRuns()
        {
            var world = Room();
            var player = Learned(world, Warrior, FireMage);
            int slot = Slot(player, "flame_brand");
            Assert.GreaterOrEqual(slot, 0);
            world.SetAutoSkill(player.Id, Skill("flame_brand"), true);
            world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(3, 0));
            Run(world, 2);
            Assert.Greater(player.CooldownTicks(slot), 0);
            float mana = player.Mana;
            player.ClearCooldown(Skill("flame_brand"));
            Run(world, 1);
            Assert.AreEqual(0, player.CooldownTicks(slot), "the brand still burns: no second cast");
            Assert.GreaterOrEqual(player.Mana, mana - 0.001f);
        }

        [Test]
        public void AutoGoesWithTheSkillWhenSlotsAreSwapped()
        {
            var world = Room();
            var player = Learned(world, Warrior, FireMage);
            world.SetAutoSkill(player.Id, Skill("block_stance"), true);
            var order = player.SkillOrder.ToArray();
            (order[0], order[1]) = (order[1], order[0]);
            Assert.IsTrue(world.ChangeClasses(player.Id, player.Classes, order));
            Assert.IsTrue(player.IsAuto(Skill("block_stance")));
            Assert.AreEqual(0, Slot(player, "block_stance"));
        }

        [Test]
        public void SkillSetsSaveAndLoadOutOfAFight()
        {
            var world = Room();
            var player = Learned(world, Warrior, FireMage);
            Assert.IsTrue(world.ChangeClasses(player.Id, player.Classes, new[] { 11, 0, 12, 1, 4, 5, 6, 7 }));
            world.SetAutoSkill(player.Id, Skill("flame_brand"), true);
            var kept = player.Skills.Select(s => s.Id).ToList();
            Assert.IsTrue(world.SaveSkillSet(player.Id, 0));
            Assert.IsNotNull(player.SkillSets[0]);
            Assert.IsNull(player.SkillSets[1]);
            Assert.IsFalse(world.SaveSkillSet(player.Id, ClassRules.SkillSets), "only three");

            Assert.IsTrue(world.ChangeClasses(player.Id, player.Classes, new[] { 0, 1, 2, 3, 11, 12, 13, 14 }));
            world.SetAutoSkill(player.Id, Skill("flame_brand"), false);
            world.SetAutoSkill(player.Id, Skill("block_stance"), true);
            Assert.IsFalse(world.LoadSkillSet(player.Id, 1), "nothing kept there");

            Assert.IsTrue(world.LoadSkillSet(player.Id, 0));
            CollectionAssert.AreEqual(kept, player.Skills.Select(s => s.Id));
            Assert.IsTrue(player.IsAuto(Skill("flame_brand")));
            Assert.IsFalse(player.IsAuto(Skill("block_stance")), "the set's own toggles");

            Assert.IsTrue(world.ChangeClasses(player.Id, player.Classes, new[] { 0, 1, 2, 3, 11, 12, 13, 14 }));
            world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(3, 0));
            Assert.IsFalse(world.LoadSkillSet(player.Id, 0), "not in a fight: only the rows flip there");
            Assert.AreEqual("shield_bash", player.Skills[0].Id);
        }

        [Test]
        public void TheLayoutKeepsInTheCharacterSave()
        {
            var world = Room();
            var player = Learned(world, Warrior, FireMage);
            world.SetAutoSkill(player.Id, Skill("block_stance"), true);
            world.SaveSkillSet(player.Id, 2);
            var set = player.SkillSets[2];

            var sets = player.SkillSets.Select(s => s == null
                ? ((IReadOnlyList<string>)new string[0], (IReadOnlyList<string>)new string[0])
                : ((IReadOnlyList<string>)s.Slots.Select(k => k.Id).ToList(), (IReadOnlyList<string>)s.Auto.Select(k => k.Id).ToList())).ToList();
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), player.Experience,
                autoSkills: player.AutoSkills.Select(s => s.Id), skillSets: sets);
            var save = CharacterSave.Read(bytes, Gear.Data);
            CollectionAssert.AreEqual(new[] { "block_stance" }, save.AutoSkills);
            Assert.AreEqual(ClassRules.SkillSets, save.SkillSets.Count);
            CollectionAssert.AreEqual(set.Slots.Select(s => s.Id), save.SkillSets[2].Slots);
            CollectionAssert.AreEqual(new[] { "block_stance" }, save.SkillSets[2].Auto);

            var other = Room();
            var back = Learned(other, Warrior, FireMage);
            World.RestoreSkillLayout(back, Classes.Shipped, save.AutoSkills, save.SkillSets);
            Assert.IsTrue(back.IsAuto(Skill("block_stance")));
            Assert.IsNull(back.SkillSets[0], "an empty set is none");
            CollectionAssert.AreEqual(set.Slots, back.SkillSets[2].Slots);
        }

        [Test]
        public void ASaveFromBeforeTheEightSlotsHasNothingAuto()
        {
            // Format 24 ended at the sealed experience: no toggles, no sets.
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), 0, skillOrder: new[] { 1, 0, 2, 3 }).ToList();
            bytes.RemoveRange(bytes.Count - 2, 2);
            var version = System.BitConverter.GetBytes(24);
            for (int i = 0; i < 4; i++) bytes[4 + i] = version[i];
            var save = CharacterSave.Read(bytes.ToArray(), Gear.Data);
            Assert.IsEmpty(save.AutoSkills);
            Assert.IsEmpty(save.SkillSets);
            CollectionAssert.AreEqual(new[] { 1, 0, 2, 3 }, save.SkillOrder);
        }

        [Test]
        public void TheKitMessageCarriesTogglesAndSets()
        {
            var kit = new KitMessage(MessageType.Kit, new[] { 0 }, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, auto: new[] { 1 },
                sets: new (IReadOnlyList<int>, IReadOnlyList<int>)[] { (new[] { 2, 0 }, new[] { 2 }), (new int[0], new int[0]), (new[] { 7 }, new int[0]) });
            var back = KitMessage.Decode(kit.Encode(), MessageType.Kit);
            CollectionAssert.AreEqual(new[] { 1 }, back.Auto);
            Assert.AreEqual(3, back.Sets.Count);
            CollectionAssert.AreEqual(new[] { 2, 0 }, back.Sets[0].Slots);
            CollectionAssert.AreEqual(new[] { 2 }, back.Sets[0].Auto);
            CollectionAssert.IsEmpty(back.Sets[1].Slots);
        }
    }
}

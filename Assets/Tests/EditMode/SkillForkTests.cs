using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Rank-5 forks (W1, Docs/ClassW1/README.md 갈림길): one of two picked per skill at its top rank, kept until a skill
    // reset, carried in the rank byte; and what the pyromancer's do.
    public class SkillForkTests
    {
        static readonly ClassDefinition Pyromancer = Classes.Shipped.Find("fire_mage");
        static readonly MonsterDefinition Dummy = Monsters.Dummy;

        static World Room(int size = 30) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                world.Step();
                world.TakeEvents();
            }
        }

        // A pyromancer who knows every skill at rank 5, with these first in the slots, ready.
        static Player PyromancerWith(World world, params string[] ids) => PyromancerWith(world, Gear.Wearing("mithril_sword"), ids);

        static Player PyromancerWith(World world, Equipment gear, params string[] ids)
        {
            var player = world.AddPlayer("a", gear, Pyromancer);
            player.Experience = Leveling.TotalFor(40);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i)).Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            foreach (var skill in player.Skills) player.ClearCooldown(skill);
            player.Mana = 1000;
            return player;
        }

        static void Use(World world, Player player, string id, Vec2 aim = default)
        {
            int slot = player.Skills.ToList().FindIndex(s => s.Id == id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            Assert.IsTrue(world.UseSkill(player.Id, slot, aim), id);
        }

        [Test]
        public void EveryPyromancerSkillButTheUltimatesForksTwoNamedWays()
        {
            foreach (var skill in ClassRules.AllSkillsFor(new[] { Pyromancer }))
            {
                Assert.IsTrue(skill.HasFork, skill.Id);
                Assert.IsNotEmpty(skill.ForkA.Name, skill.Id);
                Assert.IsNotEmpty(skill.ForkB.Name, skill.Id);
                Assert.IsNotEmpty(skill.ForkA.Summary, skill.Id);
                Assert.IsNotEmpty(skill.ForkB.Summary, skill.Id);
            }
            Assert.IsFalse(Classes.Skill("meteor_shower").HasFork);
            Assert.AreEqual(SkillForkRules.Shards, Classes.Skill("fireball").ForkA.Rule);
            Assert.AreEqual(120, Classes.Skill("fireball").ForkB.Damage);
            Assert.AreEqual(-10, Classes.Skill("fire_ring").ForkA.Damage);
        }

        [Test]
        public void AForkIsPickedOnceAtTheTopRankAndGoesWithAReset()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Pyromancer);
            player.Experience = Leveling.TotalFor(40);
            var fireball = Classes.Skill("fireball");
            Assert.IsFalse(world.ChooseFork(player.Id, fireball, 1), "rank 1");
            World.TeachAll(player, SkillRules.MaxRank);
            Assert.IsFalse(world.ChooseFork(player.Id, fireball, 3), "no third way");
            Assert.IsTrue(world.ChooseFork(player.Id, fireball, 2));
            Assert.AreEqual(2, player.ForkChoiceOf(fireball));
            Assert.AreSame(fireball.ForkB, player.ForkOf(fireball));
            Assert.IsFalse(world.ChooseFork(player.Id, fireball, 1), "kept until a reset");
            Assert.IsFalse(world.ChooseFork(player.Id, Classes.Skill("meteor_shower"), 1), "ultimates have none");

            player.Inventory.AddMaterial(Gear.Data.FindMaterial("coin"), 100000);
            Assert.IsTrue(world.ResetSkills(player.Id));
            Assert.AreEqual(0, player.ForkChoiceOf(fireball));
        }

        [Test]
        public void TheForkRidesAboveTheRankInTheSave()
        {
            Assert.AreEqual(5, SkillForkPacking.RankOf(SkillForkPacking.Pack(5, 2)));
            Assert.AreEqual(2, SkillForkPacking.ForkOf(SkillForkPacking.Pack(5, 2)));
            Assert.AreEqual(0, SkillForkPacking.ForkOf(3), "a rank saved before forks");

            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Pyromancer);
            player.Experience = Leveling.TotalFor(40);
            var saved = CharacterSave.Read(CharacterSave.Write(new Equipment(), new Inventory(), player.Experience,
                skillRanks: new[] { ("fireball", SkillForkPacking.Pack(5, 1)), ("fire_ring", SkillForkPacking.Pack(3, 2)) }), Gear.Data);
            World.RestoreSkills(player, Classes.Shipped, saved.SkillRanks);
            Assert.AreEqual(5, player.RankOf(Classes.Skill("fireball")));
            Assert.AreEqual(1, player.ForkChoiceOf(Classes.Skill("fireball")));
            Assert.AreEqual(3, player.RankOf(Classes.Skill("fire_ring")));
            Assert.AreEqual(0, player.ForkChoiceOf(Classes.Skill("fire_ring")), "below the top rank a fork is dropped");
        }

        [Test]
        public void AForkChangesTheNumbers()
        {
            var world = Room();
            var player = PyromancerWith(world, "fireball", "fire_ring", "flame_shield");
            var fireball = Classes.Skill("fireball");
            int before = player.CooldownFor(fireball);
            Assert.IsTrue(world.ChooseFork(player.Id, fireball, 2));
            Assert.AreEqual(before + World.Ticks(2.5f), player.CooldownFor(fireball));
            Assert.AreEqual(2f, player.RadiusOf(fireball), 0.01f);
            Assert.AreEqual(2.2f, player.ForkDamage(fireball), 0.001f);

            var ring = Classes.Skill("fire_ring");
            Assert.IsTrue(world.ChooseFork(player.Id, ring, 2));
            var dummy = world.SpawnEnemy(Dummy, player.Position + new Vec2(0, -1));
            Use(world, player, "fire_ring");
            Assert.AreEqual(2, dummy.Afflictions.BurnStacks, "열 방출: two stacks a hit");

            var plainWorld = Room();
            var plain = PyromancerWith(plainWorld, "flame_shield");
            var plainStriker = plainWorld.SpawnEnemy(Dummy, plain.Position + new Vec2(1, 0));
            Use(plainWorld, plain, "flame_shield");
            var armoredWorld = Room();
            var armored = PyromancerWith(armoredWorld, "flame_shield");
            var armoredStriker = armoredWorld.SpawnEnemy(Dummy, armored.Position + new Vec2(1, 0));
            Assert.IsTrue(armoredWorld.ChooseFork(armored.Id, Classes.Skill("flame_shield"), 1));
            Use(armoredWorld, armored, "flame_shield");
            Assert.Less(armoredWorld.Hurt(armored, armoredStriker, 100), plainWorld.Hurt(plain, plainStriker, 100), "불꽃 갑옷 lessens blows more");
            Assert.AreEqual(1, plainWorld.ZoneCount, "the plain shield burns about");
            Assert.AreEqual(0, armoredWorld.ZoneCount, "불꽃 갑옷 has no fire about");
        }

        [Test]
        public void ShardsFlyOutWhereTheFireballBursts()
        {
            var world = Room();
            var player = PyromancerWith(world, "fireball");
            Assert.IsTrue(world.ChooseFork(player.Id, Classes.Skill("fireball"), 1));
            world.SpawnEnemy(Dummy, player.Position + player.Facing * 3);
            var fired = new HashSet<int>(world.Projectiles.Select(p => p.Id));
            Use(world, player, "fireball");
            int most = 0;
            for (int i = 0; i < World.Ticks(1); i++)
            {
                world.Step();
                world.TakeEvents();
                most = System.Math.Max(most, world.Projectiles.Count(p => p.Source == player.Id && p.Skill == null && p.Cause >= 0));
            }
            Assert.AreEqual(3, most, "the fireball becomes three shards");
        }

        [Test]
        public void ThePillarsStandThreeInALine()
        {
            var world = Room();
            var player = PyromancerWith(world, "fire_pillar");
            Assert.IsTrue(world.ChooseFork(player.Id, Classes.Skill("fire_pillar"), 1));
            Use(world, player, "fire_pillar", new Vec2(4, 0));
            Assert.AreEqual(3, world.ZoneCount);
        }

        [Test]
        public void IgniteKeepsHalfAndConsumePassesNothing()
        {
            var world = Room();
            var player = PyromancerWith(world, "ignite", "combustion");
            Assert.IsTrue(world.ChooseFork(player.Id, Classes.Skill("ignite"), 2));
            Assert.IsTrue(world.ChooseFork(player.Id, Classes.Skill("combustion"), 2));
            var lit = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(0, -1)));
            lit.Afflictions.Stack(3, 1f, World.Ticks(10), player.Id);
            Use(world, player, "ignite");
            Assert.AreEqual(1, lit.Afflictions.BurnStacks, "남는 불: half of three");

            var far = Sturdy(world.SpawnEnemy(Dummy, lit.Position + new Vec2(3, 0)));
            Use(world, player, "combustion");
            Assert.AreEqual(0, far.Afflictions.BurnStacks, "태워 없애기 passes nothing on");
        }

        static Enemy Sturdy(Enemy enemy)
        {
            enemy.Health = 1e9f;
            return enemy;
        }
    }
}

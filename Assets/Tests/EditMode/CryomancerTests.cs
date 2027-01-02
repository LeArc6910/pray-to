using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The cryomancer (W1, Docs/ClassW1/cryomancer.md): frost stacks that freeze at three, the first blow on a frozen
    // monster shattering it for half again, and the skills that freeze, shatter, chill around or wall the way.
    public class CryomancerTests
    {
        static readonly ClassDefinition Cryomancer = Classes.Shipped.Find("cryomancer");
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

        static Player CryomancerWith(World world, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Cryomancer);
            player.Experience = Leveling.TotalFor(40);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i)).Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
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

        static Enemy Sturdy(Enemy enemy)
        {
            // Not more: a float keeps whole numbers only up to 16 million, and the tests take one health from another.
            enemy.Health = 1e6f;
            return enemy;
        }

        [Test]
        public void TheSheetHasElevenSkillsAndAnUltimateWithTheArmorDefensive()
        {
            Assert.IsNotNull(Cryomancer);
            Assert.AreEqual(ClassMechanics.FrostStack, Cryomancer.Mechanic);
            var skills = ClassRules.AllSkillsFor(new[] { Cryomancer });
            Assert.AreEqual(11, skills.Count(s => !s.IsUltimate));
            foreach (var skill in skills.Where(s => !s.IsUltimate)) Assert.IsTrue(skill.HasFork, skill.Id);
            var armor = Classes.Skill("ice_armor");
            Assert.IsTrue(armor.Defensive);
            Assert.AreEqual(32f, armor.Cooldown);
            Assert.AreEqual(2, Classes.Skill("frost_spear").Pierce);
        }

        [Test]
        public void ThreeStacksFreezeThenItThawsAndWaits()
        {
            var a = new Afflictions();
            Assert.IsFalse(a.Frost(1, 30));
            Assert.IsFalse(a.Frost(1, 30));
            Assert.IsTrue(a.Frost(1, 30), "the third freezes");
            a.Freeze(10, 20);
            Assert.IsTrue(a.Frozen);
            Assert.AreEqual(0.5f, a.Shatter(0.5f), 1e-6f);
            Assert.IsFalse(a.Frozen, "a shattering blow breaks the ice");
            Assert.AreEqual(0f, a.Shatter(0.5f), "only the first");
            Assert.IsFalse(a.Frost(3, 30), "thawing: two stacks at most");
            Assert.AreEqual(2, a.FrostStacks);
        }

        [Test]
        public void ColdStacksFrostAndTheFirstBlowOnTheFrozenShattersIt()
        {
            var world = Room();
            var player = CryomancerWith(world, "rime_ring");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(0, -1)));
            Use(world, player, "rime_ring");
            Assert.AreEqual(1, dummy.Afflictions.FrostStacks);
            Assert.AreEqual(1, player.MechanicValue, "the bar shows the stacks");
            Use(world, player, "rime_ring");
            Use(world, player, "rime_ring");
            Assert.IsTrue(dummy.Afflictions.Frozen, "three stacks freeze");
            float before = dummy.Health;
            Use(world, player, "rime_ring");
            Assert.AreEqual(1, world.Shatters);
            Assert.IsFalse(dummy.Afflictions.Frozen);
            float shattered = before - dummy.Health;
            before = dummy.Health;
            Use(world, player, "rime_ring");
            float plain = before - dummy.Health;
            Assert.That(shattered, Is.GreaterThan(plain * 1.3f), "shattering adds half");
        }

        [Test]
        public void FrozenMonstersStandStill()
        {
            var world = Room();
            var player = CryomancerWith(world, "rime_ring");
            var monster = Sturdy(world.SpawnEnemy(Monsters.Shipped.Find("slime"), player.Position + new Vec2(4, 0)));
            monster.Afflictions.Freeze(World.Ticks(2), World.Ticks(4));
            var at = monster.Position;
            Run(world, 1);
            Assert.AreEqual(at.X, monster.Position.X, 1e-4f);
            Assert.AreEqual(at.Y, monster.Position.Y, 1e-4f);
        }

        [Test]
        public void DeepFreezeFreezesByStacksAndShatterBreaksAround()
        {
            var world = Room();
            var player = CryomancerWith(world, "deep_freeze", "shatter");
            var one = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(2, 0)));
            var bare = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(-2, 0)));
            one.Afflictions.Frost(2, World.Ticks(3));
            Use(world, player, "deep_freeze");
            Assert.IsTrue(one.Afflictions.Frozen);
            Assert.AreEqual(World.Ticks(1.5f), one.Afflictions.FrozenTicks, "two stacks: a second and a half");
            Assert.IsFalse(bare.Afflictions.Frozen, "none without stacks");

            var near = Sturdy(world.SpawnEnemy(Dummy, one.Position + new Vec2(0, 1.5f)));
            float health = near.Health;
            Use(world, player, "shatter");
            Assert.AreEqual(1, world.Shatters);
            Assert.Less(near.Health, health, "the burst reaches those near the shattered");
        }

        [Test]
        public void TheWallStandsOnFloorAndMelts()
        {
            var world = Room();
            var player = CryomancerWith(world, "ice_wall");
            Use(world, player, "ice_wall", new Vec2(1, 0));
            Assert.AreEqual(5, world.IceCount);
            int x = TileMap.Cell(player.Position.X + 2), y = TileMap.Cell(player.Position.Y);
            Assert.AreEqual(TileType.Wall, world.Map[x, y]);
            Run(world, 20);
            Assert.AreEqual(0, world.IceCount);
            Assert.AreEqual(TileType.Floor, world.Map[x, y]);
        }

        [Test]
        public void TheChillAuraFrostsAroundEachSecond()
        {
            var world = Room();
            var player = CryomancerWith(world, "chill_aura");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(2, 0)));
            Use(world, player, "chill_aura");
            Run(world, 1.1f);
            Assert.That(dummy.Afflictions.FrostStacks + (dummy.Afflictions.Frozen ? 3 : 0), Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void AbsoluteZeroFreezesEverythingNearButBosses()
        {
            var world = Room(40);
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Cryomancer);
            var zero = Classes.Skill("absolute_zero");
            player.Experience = Leveling.TotalFor(zero.Level);
            Assert.IsTrue(world.LearnSkill(player.Id, zero));
            player.Mana = 1000;
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0)));
            Assert.IsTrue(world.UseUltimate(player.Id, new Vec2(4, 0)));
            Assert.IsTrue(dummy.Afflictions.Frozen);
        }

        [Test]
        public void TheGlacierTrapsWhatIsInFrontThenBreaksOnIt()
        {
            var world = Room(40);
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Cryomancer);
            var glacier = Classes.Skill("glacier");
            Assert.IsTrue(glacier.IsUltimate);
            player.Experience = Leveling.TotalFor(glacier.Level);
            Assert.IsTrue(world.LearnSkill(player.Id, glacier));
            Assert.IsFalse(world.LearnSkill(player.Id, Classes.Skill("absolute_zero")), "one of the two ultimates");
            player.Mana = 1000;
            var ahead = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(2, 0)));
            var behind = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(-2, 0)));
            Assert.IsTrue(world.UseUltimate(player.Id, new Vec2(1, 0)));
            Assert.IsTrue(ahead.Afflictions.Frozen);
            Assert.IsFalse(behind.Afflictions.Frozen, "only the half in front");
            Assert.Greater(world.IceCount, 4, "a half ring of ice");
            Assert.AreEqual(1, world.GlacierCount);
            float health = ahead.Health, back = behind.Health;
            Run(world, 4);
            Assert.AreEqual(0, world.GlacierCount);
            Assert.Less(ahead.Health, health, "it breaks on what it trapped");
            Assert.AreEqual(back, behind.Health);
            Run(world, 2);
            Assert.AreEqual(0, world.IceCount, "the ice goes");
        }

        [Test]
        public void OnlyTheCryomancerCarriesCold()
        {
            // The storm caller's frost ring went when it became the electromancer, so cold without frost stacks
            // (the old rule for other classes) has no skill left to show it; this keeps that true until one returns.
            foreach (var cls in Classes.Shipped.Classes)
            {
                if (cls.Id == "cryomancer") continue;
                Assert.IsFalse(cls.Skills.Any(s => (s.Tags & SkillTag.Cold) != 0), cls.Id);
            }
        }

        // 영구 동토 (int_k5, Docs/ClassW1/cryomancer.md 키스톤): a sure crit for the test, then with a cryomancer about
        // every critical swing adds a frost stack; without one it only chills as before.
        static void PermafrostCertain(Player player)
        {
            player.Passives.Add(Classes.Shipped.FindPassive("int_k5"));
            player.Passives.Add(new PassiveNode("test_crit", "test", 0, 0,
                new[] { ModifierSyntax.Parse("CritChance+100").Roll(new GameRandom(1)) }, false, false));
            player.RefreshStats();
        }

        static Enemy SwingAt(World world, Player player)
        {
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.1f, 0)));
            world.MovePlayer(player.Id, player.Position, new Vec2(1, 0), 1);
            world.SetAttacking(player.Id, true);
            var spot = dummy.Position;
            for (int i = 0; i < World.Ticks(0.6f); i++)
            {
                world.Step();
                world.TakeEvents();
                dummy.Position = spot;
                dummy.Knockback = Vec2.Zero;
            }
            return dummy;
        }

        [Test]
        public void PermafrostCritsAddAFrostStackWithACryomancerAbout()
        {
            var world = Room();
            var player = CryomancerWith(world);
            PermafrostCertain(player);
            var dummy = SwingAt(world, player);
            Assert.That(dummy.Afflictions.FrostStacks > 0 || dummy.Afflictions.Frozen, "a crit adds a stack");
            Assert.AreEqual(0, dummy.Afflictions.ChillTicks, "stacks instead of the old chill");

            var plain = Room();
            var knight = plain.AddPlayer("k", Gear.Wearing("mithril_sword"), Classes.Shipped.Find("warrior"));
            PermafrostCertain(knight);
            var other = SwingAt(plain, knight);
            Assert.AreEqual(0, other.Afflictions.FrostStacks, "no cryomancer: no stacks");
            Assert.Greater(other.Afflictions.ChillTicks, 0, "the crit chills instead");
            Assert.IsTrue(other.Afflictions.Chilled);
        }
    }
}

using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The druid (W2, Docs/ClassW2/druid.md): a wolf's and a bear's own slots, the person's kept aside, cooldowns kept
    // while a skill is out of the slots, the forms' numbers, the treant and the dragon, the roots and the rain.
    public class DruidTests
    {
        static readonly ClassDefinition Druid = Classes.Shipped.Find("druid");
        static readonly MonsterDefinition Dummy = Monsters.Dummy;
        static readonly Vec2 East = new Vec2(1, 0);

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

        static Player With(World world, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"), Druid);
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive && !natural[i].IsFormSkill)
                .Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            foreach (var skill in player.Skills) player.ClearCooldown(skill);
            player.Mana = 1000;
            player.Facing = East;
            return player;
        }

        static void Fork(Player player, string id, int fork)
        {
            player.Forks[Classes.Skill(id)] = fork;
            player.RefreshStats();
        }

        static int SlotOf(Player player, string id) => player.Skills.ToList().FindIndex(s => s.Id == id);

        static string Slots(Player player) => string.Join(",", player.Skills.Select(s => s.Id));

        static bool Use(World world, Player player, string id, bool clear = true)
        {
            int slot = SlotOf(player, id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            if (clear) player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            return world.UseSkill(player.Id, slot, East);
        }

        static bool Ultimate(World world, Player player, string id)
        {
            var skill = Classes.Skill(id);
            foreach (var other in Druid.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
            player.SkillRanks[skill] = 1;
            player.RefreshStats();
            player.UltimateCooldown = 0;
            player.Mana = 1000;
            Assert.AreSame(skill, player.Ultimate);
            return world.UseUltimate(player.Id, East);
        }

        static Enemy Sturdy(Enemy enemy)
        {
            enemy.MaxHealth = enemy.Health = 1e6f;
            return enemy;
        }

        [Test]
        public void FormSkillsStayOutOfThePersonsSlots()
        {
            var world = Room();
            var player = With(world);
            Assert.IsFalse(player.Skills.Any(s => s.IsFormSkill), Slots(player));
            Assert.IsTrue(Classes.Skill("claw").IsFormSkill);
            Assert.AreEqual(DruidForms.Wolf, Classes.Skill("pack_hunt").Form);
            Assert.AreEqual(DruidForms.Bear, Classes.Skill("thick_hide").Form);
            Assert.IsFalse(Classes.Skill("wolf_form").IsFormSkill, "the shift itself is a person's skill");
            Assert.AreEqual(ClassMechanics.Forms, player.Mechanic.Id);
        }

        [Test]
        public void TheWolfShiftSwapsTheSlotsAndTheSameButtonTurnsBack()
        {
            var world = Room();
            var player = With(world, "wolf_form", "bear_form", "entangling_roots", "thorn_vine");
            var home = player.SkillOrder.ToList();
            int version = player.KitVersion;
            Assert.IsTrue(Use(world, player, "wolf_form"));
            Assert.AreEqual(DruidForms.Wolf, player.Form);
            Assert.AreEqual(DruidForms.Wolf, player.MechanicValue);
            Assert.AreEqual("wolf_form,claw,pack_howl,pack_hunt", Slots(player));
            CollectionAssert.AreEqual(home, player.HomeOrder, "the person's order is kept aside");
            Assert.Greater(player.KitVersion, version);
            Assert.AreEqual(DruidForms.Wolf, PlayerFlags.FormOf(PlayerFlags.Of(player)), "the form rides in the flags");

            Assert.IsFalse(world.UseSkill(player.Id, 0, East), "the shift waits a moment before turning back");
            Run(world, World.FormSeconds + 0.1f);
            float mana = player.Mana;
            Assert.IsTrue(world.UseSkill(player.Id, 0, East));
            Assert.AreEqual(DruidForms.Person, player.Form);
            Assert.AreEqual(mana, player.Mana, "turning back is free");
            CollectionAssert.AreEqual(home, player.SkillOrder);
            Assert.AreEqual(0, player.MechanicValue);
        }

        [Test]
        public void ASkillLeavingTheSlotsKeepsItsCooldownRunning()
        {
            var world = Room();
            var player = With(world, "wolf_form", "bear_form", "entangling_roots", "thorn_vine");
            Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 4));
            Assert.IsTrue(Use(world, player, "entangling_roots"));
            int left = player.CooldownTicks(SlotOf(player, "entangling_roots"));
            Assert.Greater(left, World.Ticks(2));
            Assert.IsTrue(Use(world, player, "wolf_form"));
            Run(world, 2);
            Assert.IsTrue(world.UseSkill(player.Id, 0, East), "back to a person");
            int now = player.CooldownTicks(SlotOf(player, "entangling_roots"));
            Assert.That(now, Is.InRange(1, left - World.Ticks(2) + 1), "it waited on while it was out of the slots");
        }

        [Test]
        public void TheWolfIsQuickAndTheBearIsTough()
        {
            var world = Room();
            var player = With(world, "wolf_form", "bear_form");
            float move = player.Stats.MoveSpeed, health = player.Stats.MaxHealth, armor = player.Stats.Armor;
            var weaponAttack = player.Stats.Attack;
            Assert.IsTrue(Use(world, player, "wolf_form"));
            Assert.Greater(player.Stats.MoveSpeed, move * 1.2f);
            Assert.AreNotSame(weaponAttack, player.Stats.Attack, "a wolf strikes with its claws");
            Assert.IsTrue(player.Stats.AttackTags.HasFlag(SkillTag.Melee));
            Run(world, World.FormSeconds + 0.1f);
            Assert.IsTrue(world.UseSkill(player.Id, 0, East));
            Assert.AreSame(weaponAttack, player.Stats.Attack);

            Assert.IsTrue(Use(world, player, "bear_form"));
            Assert.AreEqual(DruidForms.Bear, player.Form);
            Assert.AreEqual("bear_form,maul,thick_hide", Slots(player));
            Assert.Greater(player.Stats.MaxHealth, health * 1.3f);
            Assert.GreaterOrEqual(player.Stats.Armor, armor, "+50% of what armor the druid wears");
            Assert.Less(player.Stats.MoveSpeed, move);
        }

        [Test]
        public void TheBearShiftDrawsTheMonstersAround()
        {
            var world = Room();
            var player = With(world, "bear_form");
            var near = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 3));
            var far = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 10));
            Assert.IsTrue(Use(world, player, "bear_form"));
            Assert.AreEqual(player.Id, near.TauntBy);
            Assert.Greater(near.TauntTicks, 0);
            Assert.AreNotEqual(player.Id, far.TauntBy);
        }

        [Test]
        public void ThickHideTakesLessAndEndsWithTheBear()
        {
            var world = Room();
            var player = With(world, "bear_form");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 2));
            Assert.IsTrue(Use(world, player, "bear_form"));
            player.Health = player.Stats.MaxHealth;
            float before = player.Health;
            world.Hurt(player, dummy, 100);
            float plain = before - player.Health;
            player.Health = player.Stats.MaxHealth;
            Assert.IsTrue(Use(world, player, "thick_hide"));
            Fork(player, "thick_hide", 2);
            world.Hurt(player, dummy, 100);
            float hidden = player.Stats.MaxHealth - player.Health;
            Assert.Less(hidden, plain * 0.8f);
            Assert.Less(dummy.Health, dummy.MaxHealth, "가시 가죽 answers the blow");

            Run(world, World.FormSeconds + 0.1f);
            Assert.IsTrue(world.UseSkill(player.Id, 0, East));
            Assert.AreEqual(-1, SlotOf(player, "thick_hide"), "the hide's slot goes with the bear");
        }

        [Test]
        public void MaulAndRootsHoldTheMonsters()
        {
            var world = Room();
            var player = With(world, "bear_form", "entangling_roots");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 4));
            Assert.IsTrue(Use(world, player, "entangling_roots"));
            Assert.Greater(dummy.Afflictions.StunTicks, 0);
            Assert.Less(dummy.Health, dummy.MaxHealth);

            dummy.Afflictions.StunTicks = 0;
            var close = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 1.5f));
            Assert.IsTrue(Use(world, player, "bear_form"));
            Assert.IsTrue(Use(world, player, "maul"));
            Assert.Greater(close.Afflictions.StunTicks, 0);
        }

        [Test]
        public void ClawsStrikeAheadAndRendingClawPoisons()
        {
            var world = Room();
            var player = With(world, "wolf_form");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 1.5f));
            Assert.IsTrue(Use(world, player, "wolf_form"));
            Fork(player, "claw", 2);
            Assert.IsTrue(Use(world, player, "claw"));
            Assert.Less(dummy.Health, dummy.MaxHealth);
            float struck = dummy.Health;
            Run(world, 2);
            Assert.Less(dummy.Health, struck, "the poison eats on");
        }

        [Test]
        public void ARainMendsTheDruidOverItsSeconds()
        {
            var world = Room();
            var player = With(world, "regrowth_rain");
            player.Health = player.Stats.MaxHealth * 0.5f;
            Assert.IsTrue(Use(world, player, "regrowth_rain"));
            Run(world, 5.5f);
            float mended = (player.Health - player.Stats.MaxHealth * 0.5f) / player.Stats.MaxHealth;
            Assert.That(mended, Is.InRange(0.1f, 0.3f));
        }

        [Test]
        public void AClassChangeOrDeathTurnsTheDruidBack()
        {
            var world = Room();
            var player = With(world, "wolf_form", "bear_form", "entangling_roots", "thorn_vine");
            var home = player.SkillOrder.ToList();
            Assert.IsTrue(Use(world, player, "wolf_form"));
            Assert.IsTrue(world.ChangeClasses(player.Id, player.Classes, home));
            Assert.AreEqual(DruidForms.Person, player.Form);
            CollectionAssert.AreEqual(home, player.SkillOrder);

            Assert.IsTrue(Use(world, player, "bear_form"));
            world.Hurt(player, 1e6f);
            Assert.IsTrue(player.IsDead);
            Assert.AreEqual(DruidForms.Person, player.Form);
            CollectionAssert.AreEqual(home, player.SkillOrder);
        }

        [Test]
        public void TheTreantTakesLessMendsAroundAndEndsInTime()
        {
            var world = Room();
            var player = With(world, "wolf_form");
            Assert.IsTrue(Use(world, player, "wolf_form"));
            Assert.IsTrue(Ultimate(world, player, "ancient_treant"));
            Assert.AreEqual(DruidForms.Treant, player.Form);
            Assert.IsFalse(player.Skills.Any(s => s.IsFormSkill), "the wolf's slots went first");
            Assert.IsFalse(Use(world, player, "wolf_form"), "a treant shifts into no wolf");
            player.Health = player.Stats.MaxHealth * 0.5f;
            Run(world, 3);
            Assert.Greater(player.Health, player.Stats.MaxHealth * 0.5f);
            Run(world, 10);
            Assert.AreEqual(DruidForms.Person, player.Form);
        }

        [Test]
        public void TheDragonBurnsAndBringsNoRain()
        {
            var world = Room();
            var player = With(world, "regrowth_rain");
            Assert.IsTrue(Ultimate(world, player, "dragon_awakening"));
            Assert.AreEqual(DruidForms.Dragon, player.Form);
            Assert.IsTrue(player.Stats.AttackTags.HasFlag(SkillTag.Fire));
            Assert.IsFalse(Use(world, player, "regrowth_rain"));
            Run(world, 10.5f);
            Assert.AreEqual(DruidForms.Person, player.Form);
            Assert.IsTrue(Use(world, player, "regrowth_rain"));
        }
    }
}

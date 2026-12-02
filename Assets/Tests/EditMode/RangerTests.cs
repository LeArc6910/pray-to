using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The ranger (W1, Docs/ClassW1/ranger.md): marks that a ranged blow stacks on one monster to five, 사냥꾼의 표식
    // marking at once, traps, the stance that costs mana while on, and the dash that shoots back.
    public class RangerTests
    {
        static readonly ClassDefinition Ranger = Classes.Shipped.Find("archer");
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

        static Player RangerWith(World world, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("copper_bow"), Ranger);
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i)).Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            player.Mana = 1000;
            return player;
        }

        static void Fork(Player player, string id, int fork)
        {
            player.Forks[Classes.Skill(id)] = fork;
            player.RefreshStats();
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
            enemy.Health = 1e6f;
            return enemy;
        }

        [Test]
        public void TheSheetHasElevenSkillsTwoUltimatesAndMarks()
        {
            Assert.AreEqual("레인저", Ranger.Name);
            Assert.AreEqual(ClassMechanics.Mark, Ranger.Mechanic);
            var skills = ClassRules.AllSkillsFor(new[] { Ranger });
            Assert.AreEqual(11, skills.Count(s => !s.IsUltimate));
            foreach (var skill in skills.Where(s => !s.IsUltimate)) Assert.IsTrue(skill.HasFork, skill.Id);
            Assert.AreEqual(SkillKind.Summon, Classes.Skill("hunting_hawk").Kind);
            Assert.AreEqual(SkillKind.Buff, Classes.Skill("sniper_stance").Kind);
            Assert.AreEqual(SkillKind.Projectile, Classes.Skill("sky_piercer").Kind);
        }

        [Test]
        public void ArrowsStackTheMarkOnOneMonsterToFiveAndItFades()
        {
            var world = Room();
            var player = RangerWith(world);
            player.Facing = new Vec2(1, 0);
            var first = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(3, 0)));
            world.SetAttacking(player.Id, true);
            Run(world, 6);
            world.SetAttacking(player.Id, false);
            Assert.AreEqual(Afflictions.MaxMark, first.Afflictions.MarkStacks, "five at most");
            Assert.AreEqual(Afflictions.MaxMark, player.MechanicValue, "the dots show the mark");

            // A second monster in the way is struck but not marked: the mark stays on the first.
            var second = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(-3, 0)));
            player.Facing = new Vec2(-1, 0);
            world.SetAttacking(player.Id, true);
            Run(world, 2);
            world.SetAttacking(player.Id, false);
            Assert.AreEqual(0, second.Afflictions.MarkStacks);

            Run(world, World.MarkSeconds + 0.5f);
            Assert.IsFalse(first.Afflictions.Marked, "gone unfed");
            Assert.AreEqual(0, player.MechanicValue);
        }

        [Test]
        public void HuntersMarkMarksTheOneNearestTheAimFullAndMultiMarkThree()
        {
            var world = Room();
            var player = RangerWith(world, "hunters_mark");
            var near = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(5, 0)));
            var far = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(0, 5)));
            Use(world, player, "hunters_mark", new Vec2(5, 0.5f));
            Assert.AreEqual(Afflictions.MaxMark, near.Afflictions.MarkStacks);
            Assert.AreEqual(0, far.Afflictions.MarkStacks);
            Run(world, 0.1f);
            Assert.AreEqual(Afflictions.MaxMark, player.MechanicValue);

            Use(world, player, "hunters_mark", new Vec2(0.5f, 5));
            Assert.AreEqual(Afflictions.MaxMark, far.Afflictions.MarkStacks, "the mark moves");

            var world2 = Room();
            var multi = RangerWith(world2, "hunters_mark");
            Fork(multi, "hunters_mark", 2);
            var marked = Enumerable.Range(0, 4).Select(i => Sturdy(world2.SpawnEnemy(Dummy, multi.Position + new Vec2(2 + i * 2, 0)))).ToList();
            Use(world2, multi, "hunters_mark", new Vec2(2, 0));
            CollectionAssert.AreEqual(new[] { 3, 3, 3, 0 }, marked.Select(e => e.Afflictions.MarkStacks));
        }

        [Test]
        public void ExposeMakesTheMarkExposed()
        {
            var world = Room();
            var player = RangerWith(world, "hunters_mark");
            Fork(player, "hunters_mark", 1);
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(3, 0)));
            Use(world, player, "hunters_mark", new Vec2(3, 0));
            Assert.IsTrue(dummy.Afflictions.MarkExposed);
        }

        [Test]
        public void ATrapSpringsOnAMonsterBindsItAndOnlyThreeStay()
        {
            var world = Room();
            var player = RangerWith(world, "trap");
            for (int i = 0; i < 4; i++) Use(world, player, "trap");
            Assert.AreEqual(World.MaxTraps, world.SnareCount, "the oldest goes");

            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(0.5f, 0)));
            float before = dummy.Health;
            Run(world, 0.1f);
            Assert.AreEqual(0, world.SnareCount, "all three under it went off");
            Assert.Less(dummy.Health, before);
            Assert.Greater(dummy.Afflictions.StunTicks, 0, "bound");
        }

        [Test]
        public void AMarkTrapMarksFull()
        {
            var world = Room();
            var player = RangerWith(world, "trap");
            Fork(player, "trap", 2);
            Use(world, player, "trap");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(0.5f, 0)));
            Run(world, 0.1f);
            Assert.AreEqual(Afflictions.MaxMark, dummy.Afflictions.MarkStacks);
        }

        [Test]
        public void TheStanceCostsManaWhileOnAndGoesOffUsedAgain()
        {
            var world = Room();
            var player = RangerWith(world, "sniper_stance");
            int slot = player.Skills.ToList().FindIndex(s => s.Id == "sniper_stance");
            Use(world, player, "sniper_stance");
            Assert.IsTrue(player.HasBuff(slot));
            float mana = player.Mana;
            for (int i = 0; i < World.TicksPerSecond * 2; i++) world.Step();
            Assert.Less(player.Mana, mana, "it drains");
            Use(world, player, "sniper_stance");
            Assert.IsFalse(player.HasBuff(slot), "used again it goes off");

            // Off it fills faster than on by the drain.
            player.Mana = 0;
            Run(world, 1);
            float off = player.Mana;
            Use(world, player, "sniper_stance");
            player.Mana = 0.5f;
            Run(world, 1);
            Assert.Less(player.Mana - 0.5f, off, "it drains against the regeneration");
        }

        [Test]
        public void RetreatShotFiresBackAndRideWindWaits()
        {
            var world = Room();
            var player = RangerWith(world, "gale_step");
            Fork(player, "gale_step", 1);
            player.Facing = new Vec2(1, 0);
            Use(world, player, "gale_step");
            Assert.AreEqual(World.RetreatArrows, world.Projectiles.Count(p => p.Source == player.Id && p.Velocity.X < 0), "three arrows back");

            Fork(player, "gale_step", 2);
            Use(world, player, "gale_step");
            Assert.Greater(player.WindTicks, 0);
            Run(world, World.WindSeconds + 0.1f);
            Assert.AreEqual(0, player.WindTicks);
        }

        [Test]
        public void TheHawkFlies()
        {
            var world = Room();
            var player = RangerWith(world, "hunting_hawk");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(3, 0)));
            float before = dummy.Health;
            Use(world, player, "hunting_hawk");
            Assert.AreEqual(1, world.Minions.Count(m => m.OwnerId == player.Id));
            Run(world, 3);
            Assert.Less(dummy.Health, before, "it strikes");
        }

        [Test]
        public void TheMarkAddsToEveryonesBlows()
        {
            var a = new Afflictions();
            Assert.IsFalse(a.Marked);
            a.MarkStacks = 3;
            a.MarkTicks = 2;
            Assert.IsTrue(a.Marked);
            a.TickBurn();
            a.TickBurn();
            Assert.IsFalse(a.Marked, "gone with its time");
            Assert.AreEqual(0, a.MarkStacks);
            Assert.AreEqual(0.2f, Afflictions.MaxMark * World.MarkShare, 1e-6f, "five stacks: a fifth more");
        }

        // 사냥꾼의 눈 (dex_k3): 40% more on a monster with all five marks, nothing on a full-health one any more.
        [Test]
        public void TheHuntersEyeStrikesFullyMarkedTargetsHarder()
        {
            var eye = new GearEffects(Classes.Shipped.FindPassive("dex_k3").Effects);
            Assert.AreEqual(40, eye.VsMarked, 0.01f);
            Assert.AreEqual(0, eye.FirstStrike, 0.01f, "no longer the full-health bonus");
            Assert.AreEqual(1.4f, eye.DealtFactor(1, 1, false, true, false, false, targetMarked: true), 1e-4f);
            Assert.AreEqual(1f, eye.DealtFactor(1, 1, false, true, false, false, targetMarked: false), 1e-4f);
        }
    }
}

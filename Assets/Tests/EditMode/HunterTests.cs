using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The hunter (Docs/ClassW3/hunter.md): traps from a bag that fills by itself, which bind what steps on them and leave it
    // taking more from everyone; what each skill, fork and ultimate does.
    public class HunterTests
    {
        static readonly ClassDefinition Own = Classes.Shipped.Find("hunter");
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
        static readonly MonsterDefinition Dummy = Monsters.Dummy;
        static readonly Vec2 East = new Vec2(1, 0);

        static World Room(int size = 40) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                world.Step();
                world.TakeEvents();
            }
        }

        static Player With(World world, params string[] ids) => With(world, new[] { Own }, ids);

        static Player With(World world, ClassDefinition[] classes, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("copper_bow"), classes[0]);
            player.Experience = Leveling.TotalFor(45);
            player.ChangeKit(classes, null);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive).Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            player.Mana = 1000;
            player.Facing = East;
            Forget(player, "trapper");
            world.Step();
            return player;
        }

        static void Forget(Player player, string id)
        {
            player.SkillRanks.Remove(Classes.Skill(id));
            player.RefreshStats();
        }

        static void Teach(Player player, string id)
        {
            player.SkillRanks[Classes.Skill(id)] = SkillRules.MaxRank;
            player.RefreshStats();
        }

        static void Fork(Player player, string id, int fork)
        {
            player.Forks[Classes.Skill(id)] = fork;
            player.RefreshStats();
        }

        static bool Use(World world, Player player, string id, Vec2? aim = null)
        {
            int slot = player.Skills.ToList().FindIndex(s => s.Id == id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            return world.UseSkill(player.Id, slot, aim ?? East * 3);
        }

        static bool Ultimate(World world, Player player, string id, Vec2? aim = null)
        {
            var skill = Classes.Skill(id);
            foreach (var other in Own.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
            player.SkillRanks[skill] = 1;
            player.RefreshStats();
            player.UltimateCooldown = 0;
            player.Mana = 1000;
            Assert.AreSame(skill, player.Ultimate);
            return world.UseUltimate(player.Id, aim ?? East);
        }

        static Enemy Sturdy(World world, Vec2 at)
        {
            var dummy = world.SpawnEnemy(Dummy, at);
            dummy.Health = 1e6f;
            return dummy;
        }

        [Test]
        public void TheSheetHasElevenSkillsTwoUltimatesAndTheBag()
        {
            Assert.AreEqual("사냥꾼", Own.Name);
            Assert.AreEqual(ClassMechanics.TrapBag, Own.Mechanic);
            Assert.AreEqual(11, Own.Skills.Count(s => !s.IsUltimate));
            Assert.AreEqual(2, Own.Skills.Count(s => s.IsUltimate));
            foreach (var skill in Own.Skills.Where(s => !s.IsUltimate && !s.IsPassive)) Assert.IsTrue(skill.HasFork, skill.Id);
        }

        [Test]
        public void TheBagStartsFullIsSpentAndFillsByItself()
        {
            var world = Room();
            var hunter = With(world, "snare", "trap_volley");
            Assert.AreEqual(ClassMechanics.TrapBagMax, hunter.MechanicValue);
            Assert.IsTrue(Use(world, hunter, "snare"));
            Assert.AreEqual(4, hunter.MechanicValue);
            Assert.IsTrue(Use(world, hunter, "trap_volley"));
            Assert.AreEqual(2, hunter.MechanicValue);
            Run(world, World.BagSeconds + 0.1f);
            Assert.AreEqual(3, hunter.MechanicValue);
            hunter.MechanicValue = 1;
            Assert.IsFalse(Use(world, hunter, "trap_volley"), "not enough of them");
        }

        [Test]
        public void TheTrapperShowsOnceAsTheBagFills()
        {
            var world = Room();
            var hunter = With(world);
            Teach(hunter, "trapper");
            hunter.MechanicValue = ClassMechanics.TrapBagMax - 2;
            int cues = 0;
            for (int i = 0; i < World.Ticks(World.BagSeconds * 3); i++)
            {
                world.Step();
                cues += world.TakeEvents().Count(e => e.Type == SimEventType.PassiveCue && e.Source == hunter.Id && e.Target == Classes.Skill("trapper").Index + 1);
            }
            Assert.AreEqual(ClassMechanics.TrapBagMax, hunter.MechanicValue);
            Assert.AreEqual(1, cues);
        }

        [Test]
        public void ASnareBindsAndLeavesItTakingMoreAndOnlyFiveStay()
        {
            var world = Room();
            var hunter = With(world, "snare", "hunters_shot");
            for (int i = 0; i < 7; i++)
            {
                hunter.MechanicValue = 5;
                Use(world, hunter, "snare", new Vec2(-4, i - 3));
            }
            Assert.AreEqual(World.MaxTraps, world.SnareCount);
            hunter.MechanicValue = 5;
            Use(world, hunter, "snare", East * 3);
            var dummy = Sturdy(world, hunter.Position + East * 3);
            Run(world, World.TrapArmSeconds + 0.1f);
            Assert.Less(dummy.Health, 1e6f);
            Assert.Greater(dummy.Afflictions.StunTicks, World.Ticks(World.SnareBindSeconds) - 10);
            Assert.AreEqual(1, world.CaughtCount);
            Run(world, World.CaughtSeconds + 0.1f);
            Assert.AreEqual(0, world.CaughtCount);
        }

        [Test]
        public void ADraggingSnareDrawsThoseAround()
        {
            var world = Room();
            var hunter = With(world, "snare");
            Fork(hunter, "snare", 2);
            Use(world, hunter, "snare", East * 4);
            Sturdy(world, hunter.Position + East * 4);
            var aside = Sturdy(world, hunter.Position + new Vec2(4, 2.2f));
            Run(world, World.TrapArmSeconds + 0.1f);
            Assert.Less(aside.Health, 1e6f);
            Assert.Greater(aside.Afflictions.StunTicks, 0);
        }

        [Test]
        public void ABearTrapBleedsAndABlastTrapSetsOffTheOthers()
        {
            var world = Room();
            var hunter = With(world, "bear_trap", "blast_trap", "snare");
            Use(world, hunter, "bear_trap", East * 2);
            var dummy = Sturdy(world, hunter.Position + East * 2);
            Run(world, World.TrapArmSeconds + 0.1f);
            float before = dummy.Health;
            Run(world, 1.5f);
            Assert.Less(dummy.Health, before, "it bleeds");
            dummy.Health = 0;
            world.Step();

            Fork(hunter, "blast_trap", 1);
            hunter.MechanicValue = 5;
            Use(world, hunter, "blast_trap", new Vec2(0, 3));
            Use(world, hunter, "snare", new Vec2(1.6f, 3.4f));
            Run(world, World.TrapArmSeconds + 0.1f);
            Assert.AreEqual(2, world.SnareCount);
            Sturdy(world, hunter.Position + new Vec2(-0.6f, 3));
            Run(world, 0.1f);
            Assert.AreEqual(0, world.SnareCount);
        }

        [Test]
        public void TheHuntersShotIsHarderAtTheCaughtAndGivesATrapBack()
        {
            var world = Room();
            var hunter = With(world, "snare", "hunters_shot");
            Fork(hunter, "hunters_shot", 2);
            Use(world, hunter, "snare", East * 3);
            var dummy = Sturdy(world, hunter.Position + East * 3);
            Run(world, World.TrapArmSeconds + 0.1f);
            hunter.MechanicValue = 2;
            Use(world, hunter, "hunters_shot");
            Run(world, 0.5f);
            Assert.AreEqual(3, hunter.MechanicValue, "one back, however many arrows");
        }

        [Test]
        public void ANetBindsAndTheFencePricksAndHoldsOff()
        {
            var world = Room();
            var hunter = With(world, "net_throw", "thorn_fence");
            var dummy = Sturdy(world, hunter.Position + East * 4);
            Use(world, hunter, "net_throw");
            Run(world, 0.6f);
            Assert.Greater(dummy.Afflictions.StunTicks, 0);
            Assert.AreEqual(1, world.CaughtCount);

            Use(world, hunter, "thorn_fence");
            var fence = world.Barriers.Single();
            Assert.IsTrue(fence.Fence);
            var second = Sturdy(world, hunter.Position + East * World.FenceAhead);
            Run(world, 0.1f);
            Assert.Less(second.Health, 1e6f);
            Assert.GreaterOrEqual(fence.Gap(second.Position), World.WallThickness / 2 + second.Definition.Radius - 0.01f);
        }

        [Test]
        public void ADecoyDrawsMonstersAndFallsApart()
        {
            var world = Room();
            var hunter = With(world, "decoy");
            Fork(hunter, "decoy", 1);
            var dummy = Sturdy(world, hunter.Position + new Vec2(3, 2));
            Use(world, hunter, "decoy");
            Run(world, 0.2f);
            int decoy = world.Decoys.Single().Id;
            Assert.AreEqual(decoy, dummy.TauntBy);
            Run(world, hunter.DurationFor(Classes.Skill("decoy")) / (float)World.TicksPerSecond);
            Assert.AreEqual(0, world.Decoys.Count);
            Assert.AreNotEqual(decoy, dummy.TauntTicks > 0 ? dummy.TauntBy : 0);
        }

        [Test]
        public void TheRollLeavesASnareBehindIfTheBagHasOne()
        {
            var world = Room();
            var hunter = With(world, "hunter_roll");
            var start = hunter.Position;
            Use(world, hunter, "hunter_roll", East);
            Assert.Greater(Vec2.Distance(start, hunter.Position), 3);
            Assert.AreEqual(1, world.SnareCount);
            Assert.AreEqual(4, hunter.MechanicValue);
            hunter.MechanicValue = 0;
            Assert.IsTrue(Use(world, hunter, "hunter_roll", East), "it still rolls");
            Assert.AreEqual(1, world.SnareCount);
        }

        [Test]
        public void TheHuntingFieldBindsOnceAndHurtsThroughout()
        {
            var world = Room();
            var hunter = With(world);
            var dummy = Sturdy(world, hunter.Position + East * 4);
            Assert.IsTrue(Ultimate(world, hunter, "hunting_field", East * 4));
            Run(world, 1);
            float first = 1e6f - dummy.Health;
            Assert.Greater(first, 0);
            Assert.AreEqual(1, world.CaughtCount);
            Run(world, 7);
            Assert.Greater(1e6f - dummy.Health, first * 4);
            Assert.AreEqual(0, dummy.Afflictions.StunTicks, "bound the first time alone");
            Run(world, 1.1f);
            Assert.AreEqual(0, world.HuntGrounds.Count);
        }

        [Test]
        public void TheDriveDrawsThemInAndBites()
        {
            var world = Room();
            var hunter = With(world);
            var far = Sturdy(world, hunter.Position + new Vec2(4, 6));
            Assert.IsTrue(Ultimate(world, hunter, "drive_hunt", East * 4));
            Run(world, World.DriveSeconds - 0.1f);
            Assert.AreEqual(1e6f, far.Health);
            Assert.Less(Vec2.Distance(far.Position, hunter.Position + East * 4), World.DriveJaws);
            Run(world, 0.2f);
            Assert.Less(far.Health, 1e6f);
            Assert.Greater(far.Afflictions.StunTicks, World.Ticks(2));
        }

        // As a second class there is no bag: the traps cost only their mana and cooldown.
        [Test]
        public void ASecondClassLaysTrapsWithoutTheBag()
        {
            var world = Room();
            var player = With(world, new[] { Classes.Shipped.Find("archer"), Own }, "snare", "trap_volley");
            Assert.IsTrue(Use(world, player, "trap_volley"));
            Assert.AreEqual(3, world.SnareCount);
        }

        [Test]
        public void TheScreensAreShownTheTrapsAndTheCaught()
        {
            var world = Room();
            var hunter = With(world, "snare", "bear_trap", "blast_trap", "thorn_fence", "decoy");
            Use(world, hunter, "snare", East * 3);
            Use(world, hunter, "bear_trap", new Vec2(0, 2));
            Use(world, hunter, "blast_trap", new Vec2(0, -2));
            Use(world, hunter, "thorn_fence");
            Use(world, hunter, "decoy", new Vec2(-3, 0));
            Sturdy(world, hunter.Position + East * 3.2f);
            var kinds = world.Shown().Select(m => m.Kind).ToList();
            foreach (var kind in new[] { ShownKind.Snare, ShownKind.BearTrap, ShownKind.BlastTrap, ShownKind.Fence, ShownKind.Decoy }) CollectionAssert.Contains(kinds, kind);
            Run(world, World.TrapArmSeconds + 0.1f);
            kinds = world.Shown().Select(m => m.Kind).ToList();
            CollectionAssert.Contains(kinds, ShownKind.Caught);
            CollectionAssert.Contains(kinds, ShownKind.TrapSprung);
        }

        // The archers' sets speak to every ranged class now.
        [Test]
        public void AnArchersSetSpeaksToTheGunnerAndTheHunterToo()
        {
            var bonus = Gear.Data.Sets.SelectMany(s => s.AllBonuses).First(b => ItemText.IsFor(b.ClassId, "archer"));
            Assert.IsTrue(ItemText.IsFor(bonus.ClassId, "gunner"));
            Assert.IsTrue(ItemText.IsFor(bonus.ClassId, "hunter"));
            Assert.IsTrue(ItemText.IsFor(bonus.ClassId, "artillery"));
            Assert.IsTrue(ItemText.IsFor(bonus.ClassId, "alchemist"));
            Assert.IsFalse(ItemText.IsFor(bonus.ClassId, "warrior"));
            StringAssert.StartsWith("궁수·총사·사냥꾼·아틸러리·연금술사 보너스", ItemText.ClassLine(bonus.ClassId, bonus.ClassBonus, new[] { "hunter" }));
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // A class's own rule (Docs/ClassW0.md W0c): a name the sheet calls it by, one state byte the hooks feed (struck,
    // striking, felling, a skill), a slow fall while nothing feeds it, and the byte in the player's own state. The
    // test_charge is a stand-in to try the frame with; no shipped class has it since the knight took resolve (W1).
    public class MechanicTests
    {
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
        static readonly ClassDefinition Charger = new ClassDefinition("charger", "충전", "", new Modifier[0], SkillTag.Melee, mechanic: ClassMechanics.TestCharge);
        static readonly ClassDefinition FireMage = Classes.Shipped.Find("fire_mage");
        // A class with no rule of its own: every shipped class has one since the ranger took marks (W1).
        static readonly ClassDefinition Plain = new ClassDefinition("plain", "무직", "", new Modifier[0], SkillTag.Melee);

        static World Room(int size = 30) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });

        static void Run(World world, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                world.Step();
                world.TakeEvents();
            }
        }

        [Test]
        public void TheSheetNamesOnlyKnownRules()
        {
            Assert.AreEqual(ClassMechanics.Resolve, Warrior.Mechanic);
            Assert.IsNull(ClassMechanics.Find(Plain.Mechanic), "a blank mechanic is no rule");
            Assert.IsNull(ClassMechanics.Find(ClassMechanics.None));
            const string skills = "id,name,class,kind,tags,damage,cooldown,radius,speed,range,duration,modifiers,grants,description\nk1,k1,k,nova,fire,50,2,1,,,,,,\n";
            Assert.IsTrue(ClassSheet.Parse("id,name,description,passive,weapon,mechanic\nk,기사,,,melee,none\n", skills).Success);
            var data = ClassSheet.Parse("id,name,description,passive,weapon,mechanic\nk,기사,,,melee,resolve_typo\n", skills);
            Assert.IsFalse(data.Success);
            Assert.IsTrue(data.Errors.Any(e => e.Contains("mechanic") && e.Contains("test_charge")), string.Join("\n", data.Errors));
        }

        [Test]
        public void BeingStruckFillsTheChargeUpToItsMostAndItFallsWhenLeftAlone()
        {
            var world = Room();
            var player = world.AddPlayer("a", null, Charger, FireMage);
            Assert.AreSame(ClassMechanics.Find(ClassMechanics.TestCharge), player.Mechanic, "the first class's rule");
            Assert.AreEqual(0, player.MechanicValue);
            world.Hurt(player, 1);
            Assert.AreEqual(1, player.MechanicValue);
            for (int i = 0; i < 20; i++)
            {
                player.Health = player.Stats.MaxHealth;
                world.Hurt(player, 1);
            }
            Assert.AreEqual(player.Mechanic.Max, player.MechanicValue, "no more than its most");
            Run(world, World.Ticks(player.Mechanic.FallSeconds) - 2);
            Assert.AreEqual(player.Mechanic.Max, player.MechanicValue, "still full a moment after");
            Run(world, 3);
            Assert.AreEqual(player.Mechanic.Max - 1, player.MechanicValue, "one lost after its seconds unfed");
        }

        [Test]
        public void AClassWithoutARuleHasNothingAndGivingTheRuleUpEmptiesIt()
        {
            var world = Room();
            var mage = world.AddPlayer("m", null, Plain);
            Assert.IsNull(mage.Mechanic);
            world.Hurt(mage, 1);
            Assert.AreEqual(0, mage.MechanicValue);

            var player = world.AddPlayer("a", null, Charger);
            world.Hurt(player, 1);
            world.Hurt(player, 1);
            Assert.AreEqual(2, player.MechanicValue);
            player.ChangeKit(new[] { Plain }, null);
            Run(world, 1);
            Assert.AreEqual(0, player.MechanicValue);
        }

        [Test]
        public void AGuardedBlowFeedsNothing()
        {
            var world = Room();
            var player = world.AddPlayer("a", null, Charger);
            player.GuardTicks = 10;
            world.Hurt(player, 5);
            Assert.AreEqual(0, player.MechanicValue);
        }

        [Test]
        public void TheSnapshotCarriesTheByte()
        {
            var self = new SelfState(0, new Vec2(10, 10), 100, 100, 5, mechanic: 7);
            var back = SnapshotMessage.Decode(new SnapshotMessage(1, self, new List<EntityState>(), new List<ProjectileState>(), new List<HazardState>(), new List<SimEvent>()).Encode());
            Assert.AreEqual(7, back.Self.Mechanic);
        }
    }
}

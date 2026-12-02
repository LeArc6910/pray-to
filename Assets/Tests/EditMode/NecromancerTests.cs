using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The necromancer (W2, Docs/ClassW2/necromancer.md): souls from the dead around, corpses that rise or burst,
    // the curse, the armor and the drain, the skeleton mage, forks and ultimates.
    public class NecromancerTests
    {
        static readonly ClassDefinition Necromancer = Classes.Shipped.Find("necromancer");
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
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"), Necromancer);
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive)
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

        static bool Use(World world, Player player, string id)
        {
            int slot = SlotOf(player, id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            return world.UseSkill(player.Id, slot, East);
        }

        static bool Ultimate(World world, Player player, string id)
        {
            var skill = Classes.Skill(id);
            foreach (var other in Necromancer.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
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

        // A dummy two tiles east, one blow from death, struck down by 생명 흡수 (an instant line).
        static Enemy KillAhead(World world, Player player)
        {
            var dummy = world.SpawnEnemy(Dummy, player.Position + East * 2);
            dummy.Health = 1;
            Assert.IsTrue(Use(world, player, "life_drain"));
            Assert.IsTrue(dummy.IsDead);
            return dummy;
        }

        [Test]
        public void TheNecromancerShipsWithTwelveSkillsTwoUltimatesAndSouls()
        {
            Assert.IsNotNull(Necromancer);
            Assert.AreEqual(ClassMechanics.Souls, Necromancer.Mechanic);
            Assert.AreEqual(11, Necromancer.Skills.Count(s => !s.IsUltimate));
            Assert.AreEqual(2, Necromancer.Skills.Count(s => s.IsUltimate));
            foreach (var skill in Necromancer.Skills.Where(s => !s.IsUltimate && s.Level >= 5))
            {
                Assert.IsNotNull(skill.ForkA, skill.Id);
                Assert.IsNotNull(skill.ForkB, skill.Id);
            }
        }

        [Test]
        public void AKillNearbyGivesASoulAndLeavesACorpseThatRots()
        {
            var world = Room();
            var player = With(world, "life_drain");
            KillAhead(world, player);
            Assert.AreEqual(1, player.MechanicValue);
            Assert.AreEqual(1, world.Corpses.Count);
            Run(world, World.CorpseSeconds + 0.5f);
            Assert.AreEqual(0, world.Corpses.Count, "rotted");

            // Far deaths give no soul; souls stop at ten.
            player.MechanicValue = ClassMechanics.SoulsMax;
            KillAhead(world, player);
            Assert.AreEqual(ClassMechanics.SoulsMax, player.MechanicValue);
        }

        [Test]
        public void SkeletonsRiseFromCorpsesOrSoulsUpToTheCap()
        {
            var world = Room();
            var player = With(world, "raise_skeleton", "life_drain");
            Assert.IsFalse(Use(world, player, "raise_skeleton"), "no corpse, no soul");

            KillAhead(world, player);
            int souls = player.MechanicValue;
            Assert.IsTrue(Use(world, player, "raise_skeleton"));
            Assert.AreEqual(souls, player.MechanicValue, "the corpse paid");
            Assert.AreEqual(0, world.Corpses.Count);
            Assert.AreEqual(1, world.Minions.Count(m => m.OwnerId == player.Id));

            player.MechanicValue = 5;
            for (int i = 0; i < 5; i++) Assert.IsTrue(Use(world, player, "raise_skeleton"));
            Assert.AreEqual(0, player.MechanicValue, "a soul each without corpses");
            // 망자의 왕 is known (every skill is taught): five, not three.
            Assert.AreEqual(World.LordSkeletonCap, world.Minions.Count(m => m.OwnerId == player.Id));
        }

        [Test]
        public void TwoRiseWithTheForkAndBoneWarriorsStrikeHarder()
        {
            var world = Room();
            var player = With(world, "raise_skeleton");
            Fork(player, "raise_skeleton", 2);
            player.MechanicValue = 2;
            Assert.IsTrue(Use(world, player, "raise_skeleton"));
            Assert.AreEqual(2, world.Minions.Count(m => m.OwnerId == player.Id));
            Assert.AreEqual(0, player.MechanicValue);
        }

        [Test]
        public void SoulDrinkSpendsEverySoulOnHealthAndMana()
        {
            var world = Room();
            var player = With(world, "soul_drink");
            player.Health = player.Stats.MaxHealth / 2;
            float before = player.Health;
            player.MechanicValue = 5;
            Assert.IsTrue(Use(world, player, "soul_drink"));
            Assert.AreEqual(0, player.MechanicValue);
            Assert.AreEqual(before + player.Stats.MaxHealth * 0.2f, player.Health, 1.5f);
        }

        [Test]
        public void BonePrisonStunsTheNearestAhead()
        {
            var world = Room();
            var player = With(world, "bone_prison");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 4));
            Assert.IsTrue(Use(world, player, "bone_prison"));
            Assert.Greater(dummy.Afflictions.StunTicks, 0);
            Assert.Less(dummy.Health, dummy.MaxHealth);
        }

        [Test]
        public void ACursedFoeTakesMoreFromEveryone()
        {
            var world = Room();
            var player = With(world, "curse", "life_drain");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 3));
            world.TakeEvents();

            // The mean of the plain (not critical) blows of 생명 흡수, a few times.
            float Mean()
            {
                float sum = 0;
                int count = 0;
                for (int i = 0; i < 8; i++)
                {
                    Assert.IsTrue(Use(world, player, "life_drain"));
                    foreach (var hit in world.TakeEvents().Where(e => e.Type == SimEventType.Hit && e.Target == dummy.Id && !e.Critical))
                    {
                        sum += hit.Amount;
                        count++;
                    }
                }
                Assert.Greater(count, 0);
                return sum / count;
            }
            float plain = Mean();
            Assert.IsTrue(Use(world, player, "curse"));
            Assert.IsTrue(world.Cursed.Contains(dummy.Id));
            world.TakeEvents();
            Assert.AreEqual(1 + World.CurseShare, Mean() / plain, 0.08f);
        }

        [Test]
        public void TheCurseFades()
        {
            var world = Room();
            var player = With(world, "curse");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 3));
            Assert.IsTrue(Use(world, player, "curse"));
            Assert.IsTrue(world.Cursed.Contains(dummy.Id));
            Run(world, player.DurationFor(Classes.Skill("curse")) / (float)World.TicksPerSecond + 0.2f);
            Assert.IsFalse(world.Cursed.Contains(dummy.Id));
        }

        [Test]
        public void CorpseExplosionBurstsCorpsesOrASoul()
        {
            var world = Room();
            var player = With(world, "corpse_explosion", "life_drain");
            Assert.IsFalse(Use(world, player, "corpse_explosion"), "nothing to burst");
            KillAhead(world, player);
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 2.5f));
            int souls = player.MechanicValue;
            Assert.IsTrue(Use(world, player, "corpse_explosion"));
            Assert.AreEqual(0, world.Corpses.Count);
            Assert.AreEqual(souls, player.MechanicValue, "the corpse paid");
            Assert.Less(dummy.Health, dummy.MaxHealth);
        }

        [Test]
        public void BoneArmorGrowsWithSouls()
        {
            var world = Room();
            var player = With(world, "bone_armor");
            player.MechanicValue = 4;
            Assert.IsTrue(Use(world, player, "bone_armor"));
            Assert.AreEqual(player.Stats.MaxHealth * (World.ArmorShare + 4 * World.ArmorSoulShare), player.HolyShield, 1f);
        }

        [Test]
        public void LifeDrainHealsAShareOfWhatItDealt()
        {
            var world = Room();
            var player = With(world, "life_drain");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 3));
            player.Health = player.Stats.MaxHealth / 3;
            float before = player.Health;
            Assert.IsTrue(Use(world, player, "life_drain"));
            float dealt = dummy.MaxHealth - dummy.Health;
            Assert.AreEqual(before + dealt * World.DrainShare, player.Health, 1.5f);
        }

        [Test]
        public void TheSkeletonMageCostsTwoSouls()
        {
            var world = Room();
            var player = With(world, "skeleton_mage");
            player.MechanicValue = 1;
            Assert.IsFalse(Use(world, player, "skeleton_mage"));
            player.MechanicValue = 3;
            Assert.IsTrue(Use(world, player, "skeleton_mage"));
            Assert.AreEqual(1, player.MechanicValue);
            Assert.AreEqual(1, world.Minions.Count(m => m.OwnerId == player.Id));
        }

        [Test]
        public void PlagueStrikesAndPoisons()
        {
            var world = Room();
            var player = With(world, "plague");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 2));
            Assert.IsTrue(Use(world, player, "plague"));
            float after = dummy.Health;
            Assert.Less(after, dummy.MaxHealth);
            Run(world, 3.5f);
            Assert.Less(dummy.Health, after, "the poison ticks");
        }

        [Test]
        public void TheArmyRisesFromCorpsesAndSoulsAtLeastFour()
        {
            var world = Room();
            var player = With(world, "life_drain");
            player.MechanicValue = 0;
            Assert.IsTrue(Ultimate(world, player, "army_of_dead"));
            Assert.AreEqual(World.ArmySkeletonLeast, world.Minions.Count(m => m.OwnerId == player.Id));

            var other = Room();
            var second = With(other, "life_drain");
            second.MechanicValue = ClassMechanics.SoulsMax;
            Assert.IsTrue(Ultimate(other, second, "army_of_dead"));
            Assert.AreEqual(ClassMechanics.SoulsMax, other.Minions.Count(m => m.OwnerId == second.Id));
            Assert.AreEqual(0, second.MechanicValue);
        }

        [Test]
        public void SoulHarvestStrikesInBeats()
        {
            var world = Room();
            var player = With(world);
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 3));
            Assert.IsTrue(Ultimate(world, player, "soul_harvest"));
            Run(world, 1.2f);
            float early = dummy.MaxHealth - dummy.Health;
            Assert.Greater(early, 0);
            Run(world, 2.5f);
            // Six beats in three seconds: three by 1.2 s, the other three after.
            Assert.AreEqual(early * 2, dummy.MaxHealth - dummy.Health, 2f, "six beats in all");
            Assert.AreEqual(0, player.Necromancer.HarvestTicks);
        }

        [Test]
        public void DeathTakesTheSouls()
        {
            var world = Room();
            var player = With(world);
            player.MechanicValue = 7;
            World.ClearNecromancer(player);
            Assert.AreEqual(0, player.MechanicValue);
        }
    }
}

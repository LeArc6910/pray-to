using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The alchemist (Docs/ClassW3/alchemist.md): flasks that leave pools, what stays on whoever steps out, what two kinds of
    // them do together, and what each skill, fork and ultimate does.
    public class AlchemistTests
    {
        static readonly ClassDefinition Own = Classes.Shipped.Find("alchemist");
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
            Forget(player, "concentration");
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

        static float Hurt(Enemy enemy) => 1e6f - enemy.Health;

        static void Wound(Player player, float share) => player.Health = player.Stats.MaxHealth * share;

        static float Share(Player player) => player.Health / (float)player.Stats.MaxHealth;

        static Player Friend(World world, Vec2 at)
        {
            var player = world.AddPlayer("b", Gear.Wearing("copper_sword"), Warrior);
            player.Position = at;
            world.Step();
            return player;
        }

        [Test]
        public void TheSheetHasElevenSkillsTwoUltimatesAndTheMixing()
        {
            Assert.AreEqual("연금술사", Own.Name);
            Assert.AreEqual(ClassMechanics.Mixing, Own.Mechanic);
            Assert.AreEqual(11, Own.Skills.Count(s => !s.IsUltimate));
            Assert.AreEqual(2, Own.Skills.Count(s => s.IsUltimate));
            foreach (var skill in Own.Skills.Where(s => !s.IsUltimate && !s.IsPassive)) Assert.IsTrue(skill.HasFork, skill.Id);
        }

        [Test]
        public void AFlaskFliesThenLeavesItsPool()
        {
            var world = Room();
            var own = With(world, "acid_flask");
            var dummy = Sturdy(world, own.Position + East * 5);
            Use(world, own, "acid_flask", East * 5);
            Assert.AreEqual(0, world.PoolCount);
            Run(world, World.FlaskFlight + 0.05f);
            Assert.AreEqual(1, world.PoolCount);
            Run(world, 2);
            Assert.Greater(Hurt(dummy), 0);
            Run(world, own.DurationFor(Classes.Skill("acid_flask")) / (float)World.TicksPerSecond - 1.9f);
            Assert.AreEqual(0, world.PoolCount);
        }

        [Test]
        public void AcidEatsArmorForEveryone()
        {
            var world = Room();
            var own = With(world, "acid_flask");
            var golem = Sturdy(world, own.Position + East * 5);
            float armor = 40;
            Assert.AreEqual(armor, world.AcidArmor(golem.Id, armor));
            Use(world, own, "acid_flask", East * 5);
            for (int i = 0; i < World.Ticks(1) && world.AcidArmor(golem.Id, armor) == armor; i++) world.Step();
            Assert.AreEqual(armor * (1 - World.AcidCut), world.AcidArmor(golem.Id, armor), 0.01f);
        }

        [Test]
        public void HealingFillsAlliesAndStaysForAWhile()
        {
            var world = Room();
            var own = With(world, "healing_flask");
            var friend = Friend(world, own.Position + East * 4);
            Wound(friend, 0.3f);
            Use(world, own, "healing_flask", East * 4);
            Run(world, World.FlaskFlight + 2);
            Assert.Greater(Share(friend), 0.34f);
            friend.Position = own.Position + East * -8;
            float out0 = Share(friend);
            Run(world, World.LingerSeconds);
            Assert.Greater(Share(friend), out0 + 0.03f);
            float over = Share(friend);
            Run(world, 1);
            Assert.AreEqual(over, Share(friend), 0.02f);
        }

        [Test]
        public void PowerHasteAndGuardStayThreeSecondsAfterLeaving()
        {
            var world = Room();
            var own = With(world, "power_flask", "haste_flask", "guard_flask");
            var friend = Friend(world, own.Position + East * 4);
            float damage = friend.Stats.Damage, speed = friend.Stats.MoveSpeed;
            foreach (var id in new[] { "power_flask", "haste_flask", "guard_flask" }) Use(world, own, id, East * 4);
            Run(world, World.FlaskFlight + 0.6f);
            Assert.AreEqual(damage * 1.15f, friend.Stats.Damage, damage * 0.03f);
            Assert.Greater(friend.Stats.MoveSpeed, speed * 1.08f);
            Assert.Greater(friend.HolyShield, 0);
            Assert.AreEqual(3, own.MechanicValue, "three pairs");
            friend.Position = own.Position + East * -8;
            Run(world, World.LingerSeconds - 0.6f);
            Assert.Greater(friend.Stats.Damage, damage * 1.1f);
            Run(world, 1.2f);
            Assert.AreEqual(damage, friend.Stats.Damage, 0.01f);
        }

        [Test]
        public void TwoKindsLaidOverEachOtherMixAndBurstOnce()
        {
            var world = Room();
            var own = With(world, "healing_flask", "power_flask", "acid_flask");
            var friend = Friend(world, own.Position + East * 4);
            float damage = friend.Stats.Damage;
            Use(world, own, "power_flask", East * 4);
            Run(world, 1);
            Assert.AreEqual(0, own.MechanicValue);
            var dummy = Sturdy(world, own.Position + new Vec2(4, 1));
            Use(world, own, "healing_flask", East * 4);
            Run(world, World.FlaskFlight + 0.05f);
            Assert.AreEqual(1, own.MechanicValue);
            float burst = Hurt(dummy);
            Assert.Greater(burst, 0);
            Assert.IsTrue(world.Shown().Any(m => m.Kind == ShownKind.Mixed));
            Run(world, 1);
            Assert.AreEqual(burst, Hurt(dummy), "once only");
            Assert.Greater(friend.Stats.Damage, damage * 1.18f);
            Run(world, 8);
            Assert.AreEqual(0, own.MechanicValue);
        }

        [Test]
        public void ABlastVialGrowsWithThePoolsItTouches()
        {
            float Dealt(bool pooled)
            {
                var world = Room();
                var own = With(world, "blast_vial", "haste_flask");
                if (pooled) Use(world, own, "haste_flask", East * 4);
                Run(world, 1);
                var dummy = Sturdy(world, own.Position + East * 4);
                Use(world, own, "blast_vial", East * 4);
                int left = pooled ? world.Pools[0].Ticks : 0;
                Run(world, World.FlaskFlight + 0.05f);
                if (pooled) Assert.Greater(world.Pools[0].Ticks, left);
                return Hurt(dummy);
            }
            Assert.Greater(Dealt(true), 0);
            Assert.Greater(Dealt(false), 0);
        }

        [Test]
        public void ABlastVialsForksSetOffThePoolsOrLeaveAcid()
        {
            var world = Room();
            var own = With(world, "blast_vial", "haste_flask");
            Use(world, own, "haste_flask", East * 4);
            Run(world, 1);
            Fork(own, "blast_vial", 1);
            var aside = Sturdy(world, own.Position + new Vec2(2.2f, 0));
            Use(world, own, "blast_vial", East * 6);
            Run(world, World.FlaskFlight + 0.05f);
            Assert.Greater(Hurt(aside), 0, "the pool blew");
            Fork(own, "blast_vial", 2);
            Use(world, own, "blast_vial", new Vec2(0, 5));
            Run(world, World.FlaskFlight + 0.05f);
            Assert.IsTrue(world.Pools.Any(p => p.Kind == World.FlaskKind.Acid && p.Small));
        }

        [Test]
        public void ASpillLeavesTheLastFlasksPoolBehind()
        {
            var world = Room();
            var own = With(world, "spill_step", "power_flask", "healing_flask");
            Use(world, own, "power_flask", East * -7);
            Use(world, own, "healing_flask", East * -7);
            var start = own.Position;
            Fork(own, "spill_step", 1);
            Use(world, own, "spill_step", East);
            var left = world.Pools.Where(p => p.Small).ToList();
            Assert.AreEqual(2, left.Count);
            Assert.AreEqual(World.FlaskKind.Heal, left[0].Kind);
            Assert.AreEqual(start, left[0].At);
            Assert.AreEqual(World.FlaskKind.Power, left[1].Kind);
        }

        [Test]
        public void AFlaskCanBeThrownAtOnesOwnFeet()
        {
            var world = Room();
            var own = With(world, "healing_flask", "acid_flask");
            Vec2 Lands(string id, Vec2 aim)
            {
                Assert.IsTrue(Use(world, own, id, aim));
                Run(world, World.FlaskFlight + 0.1f);
                return world.Pools.Last().At - own.Position;
            }
            Assert.AreEqual(0.4f, Lands("healing_flask", East * 0.4f).X, 0.05f, "at the mouse by the player");
            Assert.AreEqual(3, Lands("healing_flask", East).X, 0.05f, "the phone's stick only says which way");
            Assert.AreEqual(0, Lands("healing_flask", Vec2.Zero).X, 0.05f, "a tap on a phone, or used by itself");
            Assert.AreEqual(3, Lands("acid_flask", Vec2.Zero).X, 0.05f, "acid is for others");
        }

        [Test]
        public void FirstAidHealsAndCleansesMoreInAPool()
        {
            var world = Room();
            var own = With(world, "first_aid", "haste_flask");
            var friend = Friend(world, own.Position + East * 4);
            Fork(own, "first_aid", 1);
            Wound(friend, 0.2f);
            friend.Afflictions.ChillTicks = 100;
            Use(world, own, "first_aid", East * 4);
            Run(world, 0.3f);
            float plain = Share(friend) - 0.2f;
            Assert.Greater(plain, 0.15f);
            Assert.AreEqual(0, friend.Afflictions.ChillTicks);
            Assert.Greater(friend.ImmuneTicks, 0);
            Use(world, own, "haste_flask", East * 4);
            Run(world, 1);
            Wound(friend, 0.2f);
            Use(world, own, "first_aid", East * 4);
            Run(world, 0.3f);
            Assert.Greater(Share(friend) - 0.2f, plain * 1.3f);
        }

        [Test]
        public void ACatalystNeedsAPoolAndBoilsItOver()
        {
            var world = Room();
            var own = With(world, "catalyst", "acid_flask");
            Assert.IsFalse(Use(world, own, "catalyst"));
            Use(world, own, "acid_flask", East * 5);
            Run(world, 1);
            var dummy = Sturdy(world, own.Position + East * 5);
            Fork(own, "catalyst", 1);
            float wide = world.Pools[0].Radius;
            int left = world.Pools[0].Ticks;
            Assert.IsTrue(Use(world, own, "catalyst"));
            Assert.Greater(Hurt(dummy), 0);
            Assert.AreEqual(wide * World.BoilWide, world.Pools[0].Radius, 0.01f);
            Assert.AreEqual(left + World.Ticks(World.CatalystSeconds), world.Pools[0].Ticks);
            Fork(own, "catalyst", 2);
            Use(world, own, "catalyst", new Vec2(0, 4));
            Assert.Less(Vec2.Distance(world.Pools[0].At, own.Position + new Vec2(0, 4)), 0.3f);
        }

        [Test]
        public void ABouncingVialGoesFromFoeToFriend()
        {
            var world = Room();
            var own = With(world, "bouncing_vial");
            var friend = Friend(world, own.Position + new Vec2(3, 2));
            Wound(friend, 0.3f);
            var a = Sturdy(world, own.Position + East * 4);
            var b = Sturdy(world, own.Position + new Vec2(6, 1));
            Fork(own, "bouncing_vial", 2);
            Use(world, own, "bouncing_vial", East * 4);
            Run(world, 1.5f);
            Assert.Greater(Hurt(a), 0);
            Assert.Greater(Hurt(b), 0);
            Assert.Greater(Share(friend), 0.35f);
        }

        [TestCase(0, 5)]
        [TestCase(1, 8)]
        public void ABouncingVialMakesEveryHop(int fork, int hops)
        {
            var world = Room();
            var own = With(world, "bouncing_vial");
            Friend(world, own.Position + new Vec2(3, 2));
            Sturdy(world, own.Position + East * 4);
            Sturdy(world, own.Position + new Vec2(6, 1));
            if (fork > 0) Fork(own, "bouncing_vial", fork);
            int slot = own.Skills.ToList().FindIndex(s => s.Id == "bouncing_vial");
            world.TakeEvents();
            Use(world, own, "bouncing_vial", East * 4);
            world.TakeEvents();
            int landed = 0;
            for (int i = 0; i < World.Ticks(3); i++)
            {
                world.Step();
                landed += world.TakeEvents().Count(e => e.Type == SimEventType.Burst && e.Source == own.Id && e.Amount == slot);
            }
            Assert.AreEqual(hops, landed);
        }

        [Test]
        public void TheElixirHealsAndGivesEveryBoon()
        {
            var world = Room();
            var own = With(world, "power_flask");
            var friend = Friend(world, own.Position + East * 5);
            float damage = friend.Stats.Damage;
            Wound(friend, 0.2f);
            Assert.IsTrue(Ultimate(world, own, "sages_elixir"));
            Assert.Greater(Share(friend), 0.55f);
            Assert.Greater(friend.GuardTicks, 0);
            Assert.Greater(friend.Stats.Damage, damage * 1.1f);
            Assert.Greater(friend.HolyShield, 0);
            Run(world, 9);
            Assert.Greater(friend.Stats.Damage, damage * 1.1f);
        }

        [Test]
        public void TheGrandPoolIsEveryPoolAtOnce()
        {
            var world = Room();
            var own = With(world, "power_flask");
            var friend = Friend(world, own.Position + East * 4);
            Wound(friend, 0.3f);
            var dummy = Sturdy(world, own.Position + new Vec2(5, 2));
            float damage = friend.Stats.Damage;
            Assert.IsTrue(Ultimate(world, own, "grand_transmutation", East * 4));
            Run(world, World.FlaskFlight + 2);
            Assert.AreEqual(ClassMechanics.MixingMax, own.MechanicValue);
            Assert.Greater(Hurt(dummy), 0);
            Assert.Greater(Share(friend), 0.33f);
            Assert.Greater(friend.Stats.Damage, damage * 1.18f);
        }

        [Test]
        public void ConcentrationWidensAndLingers()
        {
            var world = Room();
            var own = With(world, "power_flask");
            Teach(own, "concentration");
            Use(world, own, "power_flask", East * 4);
            Run(world, World.FlaskFlight + 0.05f);
            Assert.AreEqual(own.RadiusOf(Classes.Skill("power_flask")) * World.ConcentratedWide, world.Pools[0].Radius, 0.01f);
        }

        [Test]
        public void ConcentrationIsShownWhenPoolsMix()
        {
            var world = Room();
            var own = With(world, "power_flask", "acid_flask");
            Teach(own, "concentration");
            world.TakeEvents();
            int index = Classes.Skill("concentration").Index + 1;
            int Cues()
            {
                int cues = 0;
                for (int i = 0; i < World.Ticks(1); i++)
                {
                    world.Step();
                    cues += world.TakeEvents().Count(e => e.Type == SimEventType.PassiveCue && e.Target == index);
                }
                return cues;
            }
            Use(world, own, "power_flask", East * 4);
            Assert.AreEqual(0, Cues(), "one pool mixes with nothing");
            Use(world, own, "acid_flask", East * 4);
            Assert.AreEqual(1, Cues());
            Assert.AreEqual(0, Cues(), "not again for the same two");
        }

        [Test]
        public void AnotherClassThrowsTheFlasksToo()
        {
            var world = Room();
            var knight = With(world, new[] { Warrior, Own }, "healing_flask", "catalyst");
            Assert.IsTrue(Use(world, knight, "healing_flask", East * 2));
            Run(world, 1);
            Assert.AreEqual(1, world.PoolCount);
            Assert.IsTrue(Use(world, knight, "catalyst"));
        }

        [Test]
        public void AThirdPoolOfAKindDriesUpTheOldest()
        {
            var world = Room();
            var own = With(world, "acid_flask");
            foreach (float y in new[] { -4f, 0f, 4f })
            {
                Use(world, own, "acid_flask", new Vec2(4, y));
                Run(world, World.FlaskFlight + 0.1f);
            }
            Assert.AreEqual(World.PoolsOfAKind, world.PoolCount);
            Assert.IsFalse(world.Pools.Any(p => p.At.Y < own.Position.Y - 2), "the first one is gone");
        }

        [Test]
        public void APoolIsOnlyMadeToLastSoMuchLonger()
        {
            var world = Room();
            var own = With(world, "catalyst", "acid_flask");
            Use(world, own, "acid_flask", East * 4);
            Run(world, World.FlaskFlight + 0.1f);
            int left = world.Pools[0].Ticks;
            for (int i = 0; i < 4; i++) Use(world, own, "catalyst");
            Assert.AreEqual(left + World.Ticks(World.MostAddedSeconds), world.Pools[0].Ticks);
        }

        [Test]
        public void TwoAcidPoolsHurtNoMoreThanOne()
        {
            float Dealt(int pools)
            {
                var world = Room();
                var own = With(world, "acid_flask");
                for (int i = 0; i < pools; i++) Use(world, own, "acid_flask", East * 4);
                Run(world, World.FlaskFlight + 0.1f);
                var dummy = Sturdy(world, own.Position + East * 4);
                int blows = 0;
                for (int i = 0; i < World.Ticks(3); i++)
                {
                    world.Step();
                    blows += world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Target == dummy.Id);
                }
                return blows;
            }
            Assert.Greater(Dealt(1), 3);
            Assert.AreEqual(Dealt(1), Dealt(2));
        }

        [Test]
        public void AChainReactionAndAFlaskOverManyPoolsHurtABodyOnce()
        {
            // How many times the dummy is hurt while a last flask lands on so many pools already laid.
            int Blows(string last, int fork, params string[] laid)
            {
                var world = Room();
                var own = With(world, laid.Append(last).ToArray());
                if (fork > 0) Fork(own, last, fork);
                foreach (var id in laid) Use(world, own, id, East * 4);
                Run(world, 1);
                var dummy = Sturdy(world, own.Position + East * 4);
                Use(world, own, last, East * 4);
                int blows = 0;
                for (int i = 0; i < World.Ticks(World.FlaskFlight + 0.1f); i++)
                {
                    world.Step();
                    blows += world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Target == dummy.Id);
                }
                return blows;
            }
            Assert.AreEqual(2, Blows("blast_vial", 1, "healing_flask", "power_flask", "guard_flask"), "the vial and one reaction");
            Assert.AreEqual(1, Blows("guard_flask", 0, "healing_flask", "power_flask", "haste_flask"), "one burst of three pairs");
        }

        [Test]
        public void AFlaskOverManyPoolsMendsAnAllyOnce()
        {
            float Mended(params string[] laid)
            {
                var world = Room();
                var own = With(world, laid.Append("guard_flask").ToArray());
                var friend = Friend(world, own.Position + East * 12);
                foreach (var id in laid) Use(world, own, id, East * 4);
                Run(world, 1);
                Use(world, own, "guard_flask", East * 4);
                Run(world, World.FlaskFlight - 0.05f);
                friend.Position = own.Position + East * 4;
                Wound(friend, 0.3f);
                float before = Share(friend);
                Run(world, 0.1f);
                return Share(friend) - before;
            }
            float one = Mended("power_flask");
            Assert.Greater(one, 0.02f);
            Assert.AreEqual(one, Mended("power_flask", "haste_flask"), 0.006f);
        }
    }
}

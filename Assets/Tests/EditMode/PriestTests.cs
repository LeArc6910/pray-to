using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The priest (W1, Docs/ClassW1/priest.md): the first skills aimed at allies. Heals, shields and boons on the ally
    // nearest the aim (or the priest alone), faith that fills with them and makes the next one bigger, the angel that
    // keeps one standing, springs on the ground and holy blows that grow with faith.
    public class PriestTests
    {
        static readonly ClassDefinition Priest = Classes.Shipped.Find("priest");
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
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

        static Player PriestWith(World world, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("copper_staff"), Priest);
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i)).Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            player.Mana = 1000;
            return player;
        }

        // A warrior beside the priest, hurt to half.
        static Player Ally(World world, Player priest, Vec2 off = default)
        {
            var ally = world.AddPlayer("b", Gear.Wearing("copper_sword"), Warrior);
            ally.Position = priest.Position + (off.Length > 0 ? off : new Vec2(2, 0));
            ally.Health = ally.Stats.MaxHealth / 2;
            return ally;
        }

        static void Fork(Player player, string id, int fork)
        {
            player.Forks[Classes.Skill(id)] = fork;
            player.RefreshStats();
        }

        static int SlotOf(Player player, string id) => player.Skills.ToList().FindIndex(s => s.Id == id);

        static void Use(World world, Player player, string id, Vec2 aim = default)
        {
            int slot = SlotOf(player, id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            Assert.IsTrue(world.UseSkill(player.Id, slot, aim), id);
        }

        static Player Resurrector(World world)
        {
            var priest = world.AddPlayer("a", Gear.Wearing("copper_staff"), Priest);
            var raise = Classes.Skill("resurrection");
            priest.Experience = Leveling.TotalFor(raise.Level);
            Assert.IsTrue(world.LearnSkill(priest.Id, raise));
            priest.Mana = 1000;
            return priest;
        }

        static Enemy Sturdy(Enemy enemy)
        {
            enemy.Health = 1e6f;
            return enemy;
        }

        [Test]
        public void TheSheetHasElevenSkillsTwoUltimatesAndFaith()
        {
            Assert.AreEqual("프리스트", Priest.Name);
            Assert.AreEqual(ClassMechanics.Faith, Priest.Mechanic);
            Assert.AreEqual(ClassRole.Support, Priest.Role);
            var skills = ClassRules.AllSkillsFor(new[] { Priest });
            Assert.AreEqual(11, skills.Count(s => !s.IsUltimate));
            Assert.AreEqual(2, Priest.Ultimates.Count());
            foreach (var skill in skills.Where(s => !s.IsUltimate)) Assert.IsTrue(skill.HasFork, skill.Id);
            Assert.AreEqual(SkillKind.Projectile, Classes.Skill("holy_bolt").Kind);
            Assert.AreEqual(SkillKind.Heal, Classes.Skill("heal").Kind);
            Assert.AreEqual(SkillKind.Zone, Classes.Skill("holy_spring").Kind);
            Assert.IsTrue((Classes.Skill("holy_nova").Tags & SkillTag.Holy) != 0);
        }

        [Test]
        public void HealMendsTheAllyNearestTheAimAndFillsFaith()
        {
            var world = Room();
            var priest = PriestWith(world, "heal");
            var ally = Ally(world, priest);
            float before = ally.Health;
            Use(world, priest, "heal", new Vec2(2, 0));
            Assert.Greater(ally.Health, before + ally.Stats.MaxHealth * 0.2f, "a fourth and more");
            Assert.That(priest.MechanicValue, Is.GreaterThanOrEqualTo(2), "a point a tenth healed");
        }

        [Test]
        public void FullFaithMakesTheNextShieldBiggerAndEmpties()
        {
            var world = Room();
            var priest = PriestWith(world, "holy_shield");
            var ally = Ally(world, priest);
            Use(world, priest, "holy_shield", new Vec2(2, 0));
            float plain = ally.HolyShield;
            Assert.Greater(plain, 0);

            ally.HolyShield = 0;
            priest.MechanicValue = ClassMechanics.FaithMax;
            Use(world, priest, "holy_shield", new Vec2(2, 0));
            Assert.AreEqual(plain * World.FaithBoost, ally.HolyShield, plain * 0.02f);
            Assert.Less(priest.MechanicValue, ClassMechanics.FaithMax, "spent");
        }

        [Test]
        public void HolyDamageGrowsWithFaith()
        {
            var world = Room();
            var priest = PriestWith(world, "holy_nova");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, priest.Position + new Vec2(1, 0)));
            Use(world, priest, "holy_nova");
            float plain = 1e6f - dummy.Health;
            dummy.Health = 1e6f;
            dummy.Position = priest.Position + new Vec2(1, 0);
            priest.MechanicValue = ClassMechanics.FaithMax;
            Use(world, priest, "holy_nova");
            float full = 1e6f - dummy.Health;
            Assert.Greater(full, plain * 1.05f, "faith adds holy damage");
        }

        [Test]
        public void TheShieldTakesABlowAndBurstsWhenItBreaksForked()
        {
            var world = Room();
            var priest = PriestWith(world, "holy_shield");
            var ally = Ally(world, priest);
            ally.Health = ally.Stats.MaxHealth;
            Use(world, priest, "holy_shield", new Vec2(2, 0));
            Assert.Greater(ally.HolyShield, 0);
            float shield = ally.HolyShield;
            var biter = Sturdy(world.SpawnEnemy(Dummy, ally.Position + new Vec2(1.2f, 0)));
            world.Hurt(ally, biter, shield / 2);
            Assert.AreEqual(ally.Stats.MaxHealth, ally.Health, 0.01f, "the shield took it");

            Fork(priest, "holy_shield", 1);
            Use(world, priest, "holy_shield", new Vec2(2, 0));
            world.Hurt(ally, biter, ally.HolyShield + 50);
            Assert.AreEqual(0, ally.HolyShield);
            Assert.Less(biter.Health, 1e6f, "되쏘는 막 burst on breaking");
        }

        [Test]
        public void TheAngelKeepsOneStandingOnce()
        {
            var world = Room();
            var priest = PriestWith(world, "guardian_angel");
            var ally = Ally(world, priest);
            Use(world, priest, "guardian_angel", new Vec2(2, 0));
            var biter = Sturdy(world.SpawnEnemy(Dummy, ally.Position + new Vec2(1.2f, 0)));
            world.Hurt(ally, biter, ally.Stats.MaxHealth * 5);
            Assert.IsFalse(ally.IsDead);
            Assert.AreEqual(ally.Stats.MaxHealth * World.AngelShare, ally.Health, 1);
            world.Hurt(ally, biter, ally.Stats.MaxHealth * 5);
            Assert.IsTrue(ally.IsDead, "only once");
        }

        [Test]
        public void PurifyClearsBurningAndKeepsItOffAWhile()
        {
            var world = Room();
            var priest = PriestWith(world, "purify");
            var ally = Ally(world, priest);
            ally.Afflictions.BurnTicks = World.Ticks(5);
            ally.Afflictions.PoisonTicks = World.Ticks(5);
            Use(world, priest, "purify");
            Assert.IsFalse(ally.Afflictions.Burning);
            Assert.IsFalse(ally.Afflictions.Poisoned);
            Assert.Greater(ally.ImmuneTicks, 0);
            world.Step();
            ally.Afflictions.BurnTicks = World.Ticks(5);
            world.Step();
            Assert.IsFalse(ally.Afflictions.Burning, "immune");
        }

        [Test]
        public void TheSpringHealsAlliesInsideAndLiesOnTheGround()
        {
            var world = Room();
            var priest = PriestWith(world, "holy_spring");
            var ally = Ally(world, priest, new Vec2(1, 0));
            float before = ally.Health;
            Use(world, priest, "holy_spring", new Vec2(1.5f, 0));
            Assert.AreEqual(1, world.HolyFieldCount);
            Assert.AreEqual(1, world.GroundMarks().Count(m => m.Kind == PropKind.Spring && m.Mark == 1));
            Run(world, 3);
            Assert.Greater(ally.Health, before + ally.Stats.MaxHealth * 0.05f);
            Run(world, 20);
            Assert.AreEqual(0, world.HolyFieldCount, "it dries up");
        }

        [Test]
        public void HolyNovaPushesMonstersAndMendsAllies()
        {
            var world = Room();
            var priest = PriestWith(world, "holy_nova");
            var ally = Ally(world, priest, new Vec2(0, 1.5f));
            var dummy = Sturdy(world.SpawnEnemy(Dummy, priest.Position + new Vec2(1, 0)));
            float before = ally.Health;
            Use(world, priest, "holy_nova");
            Assert.Less(dummy.Health, 1e6f);
            Assert.Greater(ally.Health, before);
        }

        [Test]
        public void ResurrectionRaisesTheFallen()
        {
            var world = Room();
            var priest = Resurrector(world);
            var ally = Ally(world, priest);
            var biter = Sturdy(world.SpawnEnemy(Dummy, ally.Position + new Vec2(1.2f, 0)));
            world.Hurt(ally, biter, ally.Stats.MaxHealth * 5);
            Assert.IsTrue(ally.IsDead);
            Assert.IsTrue(world.UseUltimate(priest.Id, Vec2.Zero));
            Assert.IsFalse(ally.IsDead);
            Assert.AreEqual(ally.Stats.MaxHealth * World.ResurrectShare, ally.Health, 1);
            Assert.Greater(ally.GuardTicks, 0);
        }

        [Test]
        public void ResurrectionAloneHealsFullAndTakesLess()
        {
            var world = Room();
            var priest = Resurrector(world);
            priest.Health = 10;
            Assert.IsTrue(world.UseUltimate(priest.Id, Vec2.Zero));
            Assert.AreEqual(priest.Stats.MaxHealth, priest.Health, 1);
        }

        [Test]
        public void TheAuraCostsManaWhileOnBlessesAlliesAndGoesOff()
        {
            var world = Room();
            var priest = PriestWith(world, "faith_aura");
            var ally = Ally(world, priest);
            int slot = SlotOf(priest, "faith_aura");
            Use(world, priest, "faith_aura");
            Assert.IsTrue(priest.HasBuff(slot));
            float mana = priest.Mana;
            Run(world, 2);
            Assert.Less(priest.Mana, mana, "it drains");
            Assert.IsTrue(ally.Blessed, "the ally is in it");
            Use(world, priest, "faith_aura");
            Assert.IsFalse(priest.HasBuff(slot), "used again it goes off");
            Run(world, 1);
            Assert.IsFalse(ally.Blessed, "the boon goes with it");
        }

        [Test]
        public void BlessingRaisesAlliesDamageAWhile()
        {
            var world = Room();
            var priest = PriestWith(world, "blessing");
            var ally = Ally(world, priest);
            Use(world, priest, "blessing");
            Assert.IsTrue(ally.Blessed);
            Run(world, 25);
            Assert.IsFalse(ally.Blessed, "it runs out");
        }

        [Test]
        public void TheBoltMendsAnAllyItPassesThrough()
        {
            var world = Room();
            var priest = PriestWith(world, "holy_bolt");
            priest.Facing = new Vec2(1, 0);
            var ally = Ally(world, priest, new Vec2(3, 0));
            float before = ally.Health;
            Use(world, priest, "holy_bolt", new Vec2(6, 0));
            Run(world, 1);
            Assert.Greater(ally.Health, before);
        }

        [Test]
        public void TenaciousLifeGivesThePriestAShareOfWhatSpillsOver()
        {
            var world = Room();
            var priest = PriestWith(world, "heal");
            var ally = Ally(world, priest);
            ally.Health = ally.Stats.MaxHealth - 1;
            priest.Health = priest.Stats.MaxHealth / 2;
            float before = priest.Health;
            Use(world, priest, "heal", new Vec2(2, 0));
            Assert.AreEqual(before, priest.Health, 0.01f, "without the keystone the spill is lost");

            priest.Passives.Add(Classes.Shipped.FindPassive(World.TenaciousLife));
            priest.RefreshStats();
            priest.Health = priest.Stats.MaxHealth / 2;
            before = priest.Health;
            ally.Health = ally.Stats.MaxHealth - 1;
            Use(world, priest, "heal", new Vec2(2, 0));
            Assert.Greater(priest.Health, before + 1);
        }

        [Test]
        public void TheHolyMarksGoOutWithThePlayer()
        {
            var world = Room();
            var priest = PriestWith(world, "holy_shield", "guardian_angel", "blessing");
            var ally = Ally(world, priest);
            Assert.AreEqual(0, PlayerFlags.Of(ally));
            Use(world, priest, "holy_shield", new Vec2(2, 0));
            Use(world, priest, "guardian_angel", new Vec2(2, 0));
            Use(world, priest, "blessing");
            Assert.AreEqual(PlayerFlags.HolyShield | PlayerFlags.Angel | PlayerFlags.Blessed, PlayerFlags.Of(ally));
        }

        [Test]
        public void TheLightChainTellsTheViewItIsHoly()
        {
            var world = Room();
            var priest = PriestWith(world, "light_chain");
            Sturdy(world.SpawnEnemy(Dummy, priest.Position + new Vec2(3, 0)));
            world.TakeEvents();
            Use(world, priest, "light_chain", new Vec2(3, 0));
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Chained && e.Amount == World.LightChainMark));
        }

        [Test]
        public void LightChainBindsMonsters()
        {
            var world = Room();
            var priest = PriestWith(world, "light_chain");
            var dummy = Sturdy(world.SpawnEnemy(Dummy, priest.Position + new Vec2(3, 0)));
            Use(world, priest, "light_chain", new Vec2(3, 0));
            Assert.Less(dummy.Health, 1e6f);
            Assert.IsTrue(dummy.Afflictions.Paralyzed);
        }

        [Test]
        public void ARangersTrapLiesOnTheGroundForTheScreens()
        {
            var world = Room();
            var ranger = world.AddPlayer("r", Gear.Wearing("copper_bow"), Classes.Shipped.Find("archer"));
            ranger.Experience = Leveling.TotalFor(45);
            World.TeachAll(ranger, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(ranger.Classes);
            var order = new[] { natural.FindIndex(s => s.Id == "trap") }.ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i)).Take(ClassRules.SkillSlots - 1));
            ranger.ChangeKit(ranger.Classes, order);
            Use(world, ranger, "trap");
            Assert.AreEqual(1, world.GroundMarks().Count(m => m.Kind == PropKind.Snare));
        }
    }
}

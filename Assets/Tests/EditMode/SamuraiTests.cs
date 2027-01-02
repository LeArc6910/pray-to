using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The samurai (W2, Docs/ClassW2/samurai.md): the sheath that fills while the sword is put away, draws that spend it
    // (+30% a point, sure to crit at five), 잔심 after a draw, the stance, the parry, the other skills, forks and ultimates.
    public class SamuraiTests
    {
        static readonly ClassDefinition Samurai = Classes.Shipped.Find("samurai");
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
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"), Samurai);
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
            foreach (var other in Samurai.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
            player.SkillRanks[skill] = 1;
            player.RefreshStats();
            player.UltimateCooldown = 0;
            player.Mana = 1000;
            Assert.AreSame(skill, player.Ultimate);
            return world.UseUltimate(player.Id, East);
        }

        static Enemy Ahead(World world, Player player, float gap = 1.1f)
        {
            var dummy = world.SpawnEnemy(Dummy, player.Position + East * gap);
            dummy.Health = 1e6f;
            return dummy;
        }

        // What the skill's first use takes off a sturdy dummy, in a fresh world each time so the rolls are the same.
        static float FirstStrike(string id, int sheath = 0, int fork = 0, float gap = 1.1f)
        {
            var world = Room();
            var player = With(world, id);
            if (fork > 0) Fork(player, id, fork);
            var dummy = Ahead(world, player, gap);
            player.MechanicValue = sheath;
            float health = dummy.Health;
            Assert.IsTrue(Use(world, player, id));
            return health - dummy.Health;
        }

        [Test]
        public void TheSheetHasElevenSkillsAndTwoUltimatesAndTheSheath()
        {
            Assert.IsNotNull(Samurai);
            Assert.AreEqual("검객", Samurai.Name);
            Assert.AreEqual(ClassMechanics.Iai, Samurai.Mechanic);
            var skills = Samurai.Skills.ToList();
            Assert.AreEqual(13, skills.Count, string.Join(",", skills.Select(s => s.Id)));
            Assert.AreEqual(2, skills.Count(s => s.IsUltimate));
            Assert.AreEqual("iaido", skills[0].Id);
            Assert.AreEqual(ClassMechanics.IaiMax, ClassMechanics.Find(ClassMechanics.Iai).Max);
        }

        [Test]
        public void TheSheathFillsAfterASecondPutAwayAndABlowStartsTheWaitAgain()
        {
            var world = Room();
            var player = With(world, "waning_moon");
            Run(world, 1.7f);
            Assert.AreEqual(0, player.MechanicValue, "a second, then 0.8s");
            Run(world, 0.2f);
            Assert.AreEqual(1, player.MechanicValue);
            Run(world, 4f);
            Assert.AreEqual(ClassMechanics.IaiMax, player.MechanicValue, "at most five");

            // Another blow keeps it but starts the wait again.
            player.MechanicValue = 2;
            Ahead(world, player);
            Assert.IsTrue(Use(world, player, "waning_moon"));
            Assert.AreEqual(2, player.MechanicValue, "not spent");
            Run(world, 1.6f);
            Assert.AreEqual(2, player.MechanicValue, "the wait from the blow");
            Run(world, 0.4f);
            Assert.AreEqual(3, player.MechanicValue);
        }

        [Test]
        public void ADrawSpendsTheSheathThirtyPercentAPointAndCritsAtFive()
        {
            float none = FirstStrike("iaido");
            // Blows are whole numbers: half a point either way in both.
            Assert.AreEqual(1.9f, FirstStrike("iaido", 3) / none, 1.5f / none, "+30% a point");
            Assert.AreEqual(1.15f * (1 + 3 * 0.45f), FirstStrike("iaido", 3, fork: 2) / none, 1.7f / none, "거합 숙련, whose branch hits 15% harder");

            var world = Room();
            var player = With(world, "iaido");
            var dummy = Ahead(world, player, 3.5f);
            player.MechanicValue = 5;
            world.TakeEvents();
            Assert.IsTrue(Use(world, player, "iaido"));
            var hit = world.TakeEvents().First(e => e.Type == SimEventType.Hit && e.Target == dummy.Id);
            Assert.IsTrue(hit.Critical, "five: sure to crit, along the line");
            Assert.AreEqual(0, player.MechanicValue, "spent");

            // Beyond its four tiles, nothing; 긴 칼 reaches six.
            Assert.AreEqual(0, FirstStrike("iaido", gap: 5.5f));
            Assert.That(FirstStrike("iaido", fork: 1, gap: 5.5f), Is.GreaterThan(0));
        }

        [Test]
        public void AfterADrawBasicAttacksLandHarder()
        {
            var world = Room();
            var player = With(world, "iaido");
            var dummy = Ahead(world, player);
            float health = dummy.Health;
            world.Hurt(dummy, player, 100);
            float plain = health - dummy.Health;
            Assert.IsTrue(Use(world, player, "iaido"));
            health = dummy.Health;
            world.Hurt(dummy, player, 100);
            Assert.AreEqual(plain * (1 + World.ZanshinShare), health - dummy.Health, 1.5f, "잔심");
            Run(world, 2.1f);
            health = dummy.Health;
            world.Hurt(dummy, player, 100);
            Assert.AreEqual(plain, health - dummy.Health, 1.5f, "over");
        }

        [Test]
        public void TheStanceFillsFastSlowsAndEndsOnADraw()
        {
            var world = Room();
            var player = With(world, "sheathe", "iaido");
            float speed = player.Stats.MoveSpeed;
            Assert.IsTrue(Use(world, player, "sheathe"));
            Assert.AreEqual(2, player.MechanicValue, "+2 at once");
            Assert.Less(player.Stats.MoveSpeed, speed, "slower");
            Run(world, 0.65f);
            Assert.AreEqual(4, player.MechanicValue, "+1 each 0.3s");
            int slot = SlotOf(player, "sheathe");
            Assert.IsTrue(player.HasBuff(slot));
            Assert.IsTrue(Use(world, player, "iaido"));
            Assert.IsFalse(player.HasBuff(slot), "a draw ends it");
            Assert.AreEqual(speed, player.Stats.MoveSpeed, 1e-3f);
            Assert.AreEqual(player.CooldownFor(Classes.Skill("sheathe")), player.CooldownTicks(slot), 1, "the wait from now");

            // 고요한 칼집: not slower.
            var calmWorld = Room();
            var calm = With(calmWorld, "sheathe");
            Fork(calm, "sheathe", 1);
            speed = calm.Stats.MoveSpeed;
            Assert.IsTrue(Use(calmWorld, calm, "sheathe"));
            Assert.AreEqual(speed, calm.Stats.MoveSpeed, 1e-3f);
        }

        [Test]
        public void ForesightTurnsABlowAsideAnswersItAndTheNextDrawCrits()
        {
            var world = Room();
            var player = With(world, "foresight", "iaido");
            var dummy = Ahead(world, player);
            Assert.IsTrue(Use(world, player, "foresight"));
            float health = player.Health;
            float dummyHealth = dummy.Health;
            Assert.AreEqual(0, world.Hurt(player, dummy, 50));
            Assert.AreEqual(health, player.Health, "nothing taken");
            Assert.Less(dummy.Health, dummyHealth, "answered");
            Assert.That(world.Hurt(player, dummy, 50), Is.GreaterThan(0), "only one");

            world.TakeEvents();
            Assert.IsTrue(Use(world, player, "iaido"));
            Assert.IsTrue(world.TakeEvents().First(e => e.Type == SimEventType.Hit && e.Target == dummy.Id).Critical, "sure to crit");

            // Over without a blow: nothing.
            Assert.IsTrue(Use(world, player, "foresight"));
            Run(world, 1.5f);
            Assert.That(world.Hurt(player, dummy, 50), Is.GreaterThan(0), $"parry {player.Samurai.ParryTicks} hp {player.Health} dur {player.DurationFor(Classes.Skill("foresight"))} dead {player.IsDead}");
        }

        [Test]
        public void RetreatSlashStepsBackAndFills()
        {
            var world = Room();
            var player = With(world, "retreat_slash");
            var dummy = Ahead(world, player);
            var start = player.Position;
            float health = dummy.Health;
            Assert.IsTrue(Use(world, player, "retreat_slash"));
            Assert.Less(dummy.Health, health);
            Assert.AreEqual(3f, start.X - player.Position.X, 0.05f, "three back");
            Assert.AreEqual(2, player.MechanicValue);

            var farWorld = Room();
            var far = With(farWorld, "retreat_slash");
            Fork(far, "retreat_slash", 1);
            start = far.Position;
            Assert.IsTrue(Use(farWorld, far, "retreat_slash"));
            Assert.AreEqual(5f, start.X - far.Position.X, 0.05f, "멀리 물러나기");
        }

        [Test]
        public void TripleDrawStrikesThreeTimesOnOneSheath()
        {
            var world = Room();
            var player = With(world, "triple_draw");
            var dummy = Ahead(world, player);
            player.MechanicValue = 4;
            world.TakeEvents();
            Assert.IsTrue(Use(world, player, "triple_draw"));
            Assert.AreEqual(3, world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Target == dummy.Id));
            Assert.AreEqual(0, player.MechanicValue, "spent at the end");
            Assert.AreEqual(4f / 3f, FirstStrike("triple_draw", fork: 1) / FirstStrike("triple_draw"), 0.15f, "사단 발도");
        }

        [Test]
        public void NoMindDrawsAtFiveWithoutSpending()
        {
            var world = Room();
            var player = With(world, "no_mind", "iaido");
            var dummy = Ahead(world, player);
            Assert.IsTrue(Use(world, player, "no_mind"));
            player.MechanicValue = 1;
            world.TakeEvents();
            Assert.IsTrue(Use(world, player, "iaido"));
            Assert.IsTrue(world.TakeEvents().First(e => e.Type == SimEventType.Hit && e.Target == dummy.Id).Critical);
            Assert.AreEqual(1, player.MechanicValue, "not spent");
        }

        [Test]
        public void GaleSlashPassesThroughAndBlossomCutBleeds()
        {
            var world = Room();
            var player = With(world, "gale_slash");
            var dummy = Ahead(world, player, 3);
            var start = player.Position;
            float health = dummy.Health;
            Assert.IsTrue(Use(world, player, "gale_slash"));
            Assert.Less(dummy.Health, health);
            Assert.That(player.Position.X - start.X, Is.GreaterThan(5.5f), "six tiles on");

            world = Room();
            player = With(world, "blossom_cut");
            dummy = Ahead(world, player, 2);
            Assert.IsTrue(Use(world, player, "blossom_cut"));
            health = dummy.Health;
            Run(world, 1.5f);
            Assert.Less(dummy.Health, health, "bleeding");
        }

        [Test]
        public void IssenCutsTenTilesAndSenbonzakuraBeats()
        {
            var world = Room();
            var player = With(world);
            var dummy = Ahead(world, player, 9);
            float health = dummy.Health;
            world.TakeEvents();
            Assert.IsTrue(Ultimate(world, player, "issen"));
            var hit = world.TakeEvents().First(e => e.Type == SimEventType.Hit && e.Target == dummy.Id);
            Assert.IsTrue(hit.Critical);

            world = Room();
            player = With(world);
            dummy = Ahead(world, player, 3);
            Assert.IsTrue(Ultimate(world, player, "senbonzakura"));
            int hits = 0;
            for (int i = 0; i < World.Ticks(3.5f); i++)
            {
                world.Step();
                hits += world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Target == dummy.Id);
            }
            Assert.AreEqual(12, hits, "a beat each 0.25s for three seconds");
        }
    }
}

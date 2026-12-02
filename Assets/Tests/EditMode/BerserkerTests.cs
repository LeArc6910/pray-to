using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The berserker (W1, Docs/ClassW1/berserker.md): skills that cost health, not mana, rage that fills with it and with
    // blows taken and makes every blow harder, melee leech that pays it back, two passives that take no slot and two
    // ultimates that hold them at 1 or split the ground.
    public class BerserkerTests
    {
        static readonly ClassDefinition Berserker = Classes.Shipped.Find("berserker");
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

        static Player With(World world, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"), Berserker);
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive)
                .Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            foreach (var skill in player.Skills) player.ClearCooldown(skill);
            return player;
        }

        static void Forget(Player player, string id)
        {
            player.SkillRanks.Remove(Classes.Skill(id));
            player.RefreshStats();
        }

        static void Fork(Player player, string id, int fork)
        {
            player.Forks[Classes.Skill(id)] = fork;
            player.RefreshStats();
        }

        static int SlotOf(Player player, string id) => player.Skills.ToList().FindIndex(s => s.Id == id);

        static bool Use(World world, Player player, string id, Vec2 aim = default)
        {
            int slot = SlotOf(player, id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            return world.UseSkill(player.Id, slot, aim);
        }

        static Enemy Sturdy(Enemy enemy)
        {
            enemy.Health = 1e6f;
            return enemy;
        }

        // What a plain blow of 100 takes off a sturdy dummy.
        static float Blow(World world, Player player, Enemy dummy)
        {
            float before = dummy.Health;
            world.Hurt(dummy, player, 100, SkillTag.Melee);
            return before - dummy.Health;
        }

        [Test]
        public void TheSheetHasThirteenSkillsTwoPassivesThatTakeNoSlotAndTwoUltimates()
        {
            Assert.IsNotNull(Berserker);
            Assert.AreEqual(ClassMechanics.Rage, Berserker.Mechanic);
            var skills = Berserker.Skills.ToList();
            Assert.AreEqual(13, skills.Count);
            Assert.AreEqual(2, skills.Count(s => s.IsPassive));
            Assert.AreEqual(2, skills.Count(s => s.IsUltimate));
            Assert.IsTrue(skills.Where(s => !s.IsPassive && !s.IsUltimate).All(s => s.Mana == 0 && (s.HealthCost > 0 || s.RageCost > 0)));
            var world = Room();
            var player = With(world);
            Assert.IsFalse(player.Skills.Any(s => s.IsPassive), "a passive takes no slot");
            Assert.IsTrue(player.Knows(Classes.Skill("frenzy")));
        }

        [Test]
        public void ASkillCostsHealthAndGivesRageAndCannotBeUsedWithoutTheHealth()
        {
            var world = Room();
            var player = With(world, "blood_slash");
            float max = player.Stats.MaxHealth;
            player.Health = max;
            Assert.IsTrue(Use(world, player, "blood_slash", new Vec2(1, 0)));
            Assert.AreEqual(max * 0.955f, player.Health, 0.6f, "4.5% of the most");
            Assert.AreEqual(9, player.MechanicValue, "two rage for each 1% spent");
            player.Health = max * 0.04f;
            Assert.IsFalse(Use(world, player, "blood_slash", new Vec2(1, 0)), "not health enough");
        }

        [Test]
        public void IgnorePainCostsRageAndPutsOffAShareOfEachBlow()
        {
            var world = Room();
            var player = With(world, "ignore_pain");
            player.MechanicValue = 10;
            Assert.IsFalse(Use(world, player, "ignore_pain"), "rage 20 needed");
            player.MechanicValue = 30;
            Assert.IsTrue(Use(world, player, "ignore_pain"));
            Assert.AreEqual(10, player.MechanicValue);
            var biter = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.2f, 0)));
            player.Health = player.Stats.MaxHealth;
            float before = player.Health;
            int taken = world.Hurt(player, biter, 100);
            Assert.Greater(player.Berserk.Pain, 0, "a share put off");
            float now = player.Health;
            Run(world, 5);
            Assert.Less(player.Health, now + player.Stats.HealthRegen * 6, "the share comes in later");
            Assert.AreEqual(0, player.Berserk.Pain, 0.01f);
            Assert.Less(before - now, 100 * 0.9f, "less at once");
            Assert.Greater(taken, 0);
        }

        [Test]
        public void RageMakesBlowsHarderAndFallsOutOfAFight()
        {
            var world = Room();
            var player = With(world);
            Forget(player, "frenzy");
            player.Health = player.Stats.MaxHealth;
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1, 0)));
            float calm = Blow(world, player, dummy);
            player.MechanicValue = 100;
            float raging = Blow(world, player, dummy);
            Assert.AreEqual(calm * 1.3f, raging, calm * 0.05f + 1);
            Run(world, 3);
            Assert.AreEqual(100, player.MechanicValue, "kept a while");
            Run(world, 3);
            Assert.That(player.MechanicValue, Is.InRange(85, 95), "then falls 5 a second");
        }

        [Test]
        public void BlowsTakenFillRage()
        {
            var world = Room();
            var player = With(world);
            var biter = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.2f, 0)));
            world.Hurt(player, biter, 5);
            world.Hurt(player, biter, 5);
            Assert.AreEqual(2, player.MechanicValue);
        }

        [Test]
        public void MeleeBlowsLeechAndHalfOnABoss()
        {
            var world = Room();
            var player = With(world);
            Forget(player, "frenzy");
            player.Health = player.Stats.MaxHealth / 2;
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1, 0)));
            float before = player.Health;
            world.Hurt(dummy, player, 1000, SkillTag.Melee);
            Assert.AreEqual(before + 1000 * 0.02f, player.Health, 3, "2% of the blow");
            before = player.Health;
            world.Hurt(dummy, player, 1000, SkillTag.None);
            Assert.AreEqual(before, player.Health, 0.01f, "no leech off a blow that is no melee");
        }

        [Test]
        public void FrenzyStrikesHarderTheLessHealthIsLeft()
        {
            var world = Room();
            var player = With(world);
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1, 0)));
            player.Health = player.Stats.MaxHealth;
            float whole = Blow(world, player, dummy);
            player.Health = player.Stats.MaxHealth * 0.5f;
            float half = Blow(world, player, dummy);
            // Five tenths lost: +30%, a third more at rank 3 (the sheet's rank).
            Assert.Greater(half, whole * 1.25f);
        }

        [Test]
        public void LastStandHoldsThemAtOneOnce()
        {
            var world = Room();
            var player = With(world, "last_stand");
            player.MechanicValue = 50;
            Assert.IsTrue(Use(world, player, "last_stand"));
            var biter = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.2f, 0)));
            world.Hurt(player, biter, player.Stats.MaxHealth * 5);
            Assert.IsFalse(player.IsDead);
            Assert.AreEqual(1, player.Health, 0.01f);
            Assert.IsFalse(player.HasBuff(SlotOf(player, "last_stand")), "used up");
            player.GuardTicks = 0;
            world.Hurt(player, biter, player.Stats.MaxHealth * 5);
            Assert.IsTrue(player.IsDead, "once");
        }

        [Test]
        public void AutoStandWorksFromTheSlotAndThenCoolsDown()
        {
            var world = Room();
            var player = With(world, "last_stand");
            Fork(player, "last_stand", 2);
            var biter = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.2f, 0)));
            world.Hurt(player, biter, player.Stats.MaxHealth * 5);
            Assert.IsFalse(player.IsDead);
            Assert.Greater(player.CooldownTicks(SlotOf(player, "last_stand")), World.Ticks(100));
        }

        [Test]
        public void BloodFrenzyKeepsThemStandingAndMakesSkillsFree()
        {
            var world = Room();
            var player = With(world, "blood_slash");
            player.SkillRanks[Classes.Skill("blood_frenzy")] = 1;
            Assert.AreEqual("blood_frenzy", player.Ultimate.Id);
            player.Health = player.Stats.MaxHealth;
            Assert.IsTrue(world.UseUltimate(player.Id, new Vec2(1, 0)));
            float before = player.Health;
            Assert.IsTrue(Use(world, player, "blood_slash", new Vec2(1, 0)));
            Assert.AreEqual(before, player.Health, 0.01f, "no health spent");
            var biter = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.2f, 0)));
            player.GuardTicks = 0;
            world.Hurt(player, biter, player.Stats.MaxHealth * 5);
            Assert.IsFalse(player.IsDead);
            Assert.AreEqual(1, player.Health, 0.01f);
            Run(world, 9);
            player.GuardTicks = 0;
            world.Hurt(player, biter, player.Stats.MaxHealth * 5);
            Assert.IsTrue(player.IsDead, "only for its time");
        }

        [Test]
        public void TheWhirlStrikesAroundAgainAndAgain()
        {
            var world = Room();
            var player = With(world, "berserk_whirl");
            var west = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(-1.5f, 0)));
            var east = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.5f, 0)));
            Assert.IsTrue(Use(world, player, "berserk_whirl", new Vec2(1, 0)));
            int hits = 0;
            for (int i = 0; i < World.Ticks(2.2f); i++)
            {
                world.Step();
                hits += world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Target == west.Id);
            }
            Assert.That(hits, Is.InRange(7, 9), "a beat every quarter second");
            Assert.Less(east.Health, 1e6f);
        }

        [Test]
        public void TheLeapLandsWhereAimedAndStrikes()
        {
            var world = Room();
            var player = With(world, "leap_strike");
            var start = player.Position;
            var dummy = Sturdy(world.SpawnEnemy(Dummy, start + new Vec2(4.5f, 0)));
            Assert.IsTrue(Use(world, player, "leap_strike", new Vec2(4, 0)));
            Assert.AreEqual(4, Vec2.Distance(start, player.Position), 0.3f);
            Assert.Less(dummy.Health, 1e6f);
            Assert.Greater(player.GuardTicks, 0);
        }

        [Test]
        public void DoubleLeapLetsASecondLeapGoFree()
        {
            var world = Room();
            var player = With(world, "leap_strike");
            Fork(player, "leap_strike", 2);
            player.Health = player.Stats.MaxHealth;
            int slot = SlotOf(player, "leap_strike");
            Assert.IsTrue(world.UseSkill(player.Id, slot, new Vec2(2, 0)));
            Assert.AreEqual(0, player.CooldownTicks(slot));
            float before = player.Health;
            Assert.IsTrue(world.UseSkill(player.Id, slot, new Vec2(2, 0)));
            Assert.AreEqual(before, player.Health, 0.01f, "the second is free");
            Assert.Greater(player.CooldownTicks(slot), 0);
        }

        [Test]
        public void TheChainPullsTheFirstMonsterToTheFront()
        {
            var world = Room();
            var player = With(world, "chain_pull");
            var far = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(5, 0)));
            Assert.IsTrue(Use(world, player, "chain_pull", new Vec2(1, 0)));
            Assert.Less(Vec2.Distance(far.Position, player.Position), 2);
            Assert.Greater(far.Afflictions.StunTicks, 0);
            Assert.Less(far.Health, 1e6f);
        }

        [Test]
        public void TheChainsBurstIsWhereItBitSoTheLineStopsThere()
        {
            var world = Room();
            var player = With(world, "chain_pull");
            var far = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0)));
            var bit = far.Position;
            world.TakeEvents();
            Assert.IsTrue(Use(world, player, "chain_pull", new Vec2(1, 0)));
            var burst = world.TakeEvents().Single(e => e.Type == SimEventType.Burst && e.Source == player.Id);
            Assert.AreEqual(bit.X, burst.Position.X, 0.01f, "where the chain caught it, not where it was pulled to");
        }

        [Test]
        public void FrenzyAndSlaughterCueTheirLookWhenTheyWork()
        {
            var world = Room();
            var player = With(world);
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1, 0)));
            var frenzy = Classes.Skill("frenzy");
            world.TakeEvents();
            player.Health = player.Stats.MaxHealth * 0.9f;
            Blow(world, player, dummy);
            Assert.IsFalse(world.TakeEvents().Any(e => e.Type == SimEventType.PassiveCue), "a tenth lost is too little to show");
            player.Health = player.Stats.MaxHealth * 0.6f;
            Blow(world, player, dummy);
            var cue = world.TakeEvents().Single(e => e.Type == SimEventType.PassiveCue);
            Assert.AreEqual(frenzy.Index + 1, cue.Target);
            Blow(world, player, dummy);
            Assert.IsFalse(world.TakeEvents().Any(e => e.Type == SimEventType.PassiveCue), "not again at the same step");

            var weak = world.SpawnEnemy(Dummy, player.Position + new Vec2(1, 0));
            weak.Health = 1;
            world.Hurt(weak, player, 100, SkillTag.None);
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.PassiveCue && e.Target == Classes.Skill("slaughter").Index + 1));
        }

        [Test]
        public void CrushBreaksArmor()
        {
            var world = Room();
            var player = With(world, "crush");
            var armored = Monsters.Shipped.Monsters.Where(m => m.Armor >= 10).OrderBy(m => m.Armor).First();
            var target = Sturdy(world.SpawnEnemy(armored, player.Position + new Vec2(1.2f, 0)));
            float plain = Blow(world, player, target);
            Assert.IsTrue(Use(world, player, "crush", new Vec2(1, 0)));
            float broken = Blow(world, player, target);
            Assert.Greater(broken, plain);
        }

        [Test]
        public void SlaughterShortensCooldownsAndHealsOnAKill()
        {
            var world = Room();
            var player = With(world, "blood_slash");
            int slot = SlotOf(player, "blood_slash");
            player.Health = player.Stats.MaxHealth / 2;
            Assert.IsTrue(Use(world, player, "blood_slash", new Vec2(1, 0)));
            int cooling = player.CooldownTicks(slot);
            float before = player.Health;
            var weak = world.SpawnEnemy(Dummy, player.Position + new Vec2(1, 0));
            weak.Health = 1;
            world.Hurt(weak, player, 100, SkillTag.None);
            Assert.IsTrue(weak.IsDead);
            Assert.AreEqual(cooling - World.Ticks(0.5f), player.CooldownTicks(slot), 1);
            Assert.Greater(player.Health, before + player.Stats.MaxHealth * 0.029f);
        }

        [Test]
        public void TheGroundRiftStrikesAlongTheLineAndBurstsAgain()
        {
            var world = Room();
            var player = With(world);
            player.SkillRanks[Classes.Skill("ground_rift")] = 1;
            Assert.AreEqual("ground_rift", player.Ultimate.Id);
            var far = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(8, 0)));
            Assert.IsTrue(world.UseUltimate(player.Id, new Vec2(1, 0)));
            float first = 1e6f - far.Health;
            Assert.Greater(first, 0);
            Assert.Greater(far.Afflictions.StunTicks, 0);
            Run(world, 1.6f);
            Assert.Greater(1e6f - far.Health, first * 1.2f, "the rift bursts again");
        }
    }
}

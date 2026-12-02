using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The electromancer (W1, Docs/ClassW1/electromancer.md): lightning that jumps one monster to the next, harder each
    // jump, sometimes paralysing; 전하 from every jump that makes the next lightning skill jump twice more; shock that
    // turns an ally's blow into a jump; and every skill's two forks and both ultimates.
    public class ElectromancerTests
    {
        static readonly ClassDefinition Electromancer = Classes.Shipped.Find("storm_caller");
        static readonly ClassDefinition Cryomancer = Classes.Shipped.Find("cryomancer");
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

        static Player With(World world, params string[] ids) => With(world, Electromancer, ids);

        static Player With(World world, ClassDefinition kind, params string[] ids)
        {
            var player = world.AddPlayer("a" + world.Players.Count, Gear.Wearing("mithril_sword"), kind);
            player.Experience = Leveling.TotalFor(40);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i)).Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            player.Mana = 1000;
            return player;
        }

        static void Fork(World world, Player player, string id, int way) =>
            Assert.IsTrue(world.ChooseFork(player.Id, Classes.Skill(id), way), id + " fork " + way);

        static void Use(World world, Player player, string id, Vec2 aim = default)
        {
            int slot = player.Skills.ToList().FindIndex(s => s.Id == id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            Assert.IsTrue(world.UseSkill(player.Id, slot, aim.LengthSquared > 0 ? aim : East), id);
        }

        // Small enough that a float still tells a weak jump from none.
        const float Full = 1e6f;

        static Enemy Sturdy(Enemy enemy)
        {
            enemy.Health = Full;
            return enemy;
        }

        // Dummies in a line east of the player, this far apart.
        static Enemy[] Line(World world, Player player, int count, float first = 2, float gap = 2) =>
            Enumerable.Range(0, count).Select(i => Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(first + gap * i, 0)))).ToArray();

        static int Struck(Enemy[] enemies) => enemies.Count(e => e.Health < Full);

        static Player Ultimate(World world, string id)
        {
            var player = world.AddPlayer("u", Gear.Wearing("mithril_sword"), Electromancer);
            var ultimate = Classes.Skill(id);
            Assert.IsTrue(ultimate.IsUltimate);
            player.Experience = Leveling.TotalFor(ultimate.Level);
            Assert.IsTrue(world.LearnSkill(player.Id, ultimate));
            player.Mana = 1000;
            return player;
        }

        [Test]
        public void TheSheetHasElevenForkedSkillsTwoUltimatesAndTheCharge()
        {
            Assert.IsNotNull(Electromancer);
            Assert.AreEqual("전격술사", Electromancer.Name);
            Assert.AreEqual(ClassMechanics.Charge, Electromancer.Mechanic);
            Assert.AreEqual(5, ClassMechanics.MaxCharge);
            var skills = Electromancer.Skills;
            Assert.AreEqual(11, skills.Count(s => !s.IsUltimate));
            Assert.AreEqual(2, skills.Count(s => s.IsUltimate));
            foreach (var skill in skills.Where(s => !s.IsUltimate)) Assert.IsTrue(skill.HasFork, skill.Id);
            foreach (var skill in skills.Where(s => s.IsUltimate)) Assert.AreEqual(90f, skill.Cooldown, skill.Id);
        }

        [Test]
        public void LightningJumpsOnHarderEachTimeShocksAndGathersCharge()
        {
            var world = Room();
            var player = With(world, "chain_lightning");
            var line = Line(world, player, 5);
            Use(world, player, "chain_lightning");
            Run(world, 1);
            Assert.AreEqual(3, Struck(line), "the bolt and two jumps, one after another");
            Assert.AreEqual(2, player.MechanicValue, "a charge for each jump");
            Assert.IsTrue(line[0].Afflictions.Shocked && line[2].Afflictions.Shocked);
            Assert.Greater(Full - line[2].Health, Full - line[1].Health, "the second jump is harder than the first");
        }

        [Test]
        public void AFullChargeMakesTheNextLightningSkillJumpTwiceMore()
        {
            var world = Room();
            var player = With(world, "chain_lightning");
            var line = Line(world, player, 7);
            player.MechanicValue = ClassMechanics.MaxCharge;
            Use(world, player, "chain_lightning");
            Assert.AreEqual(0, player.MechanicValue, "spent");
            Run(world, 1);
            Assert.AreEqual(5, Struck(line), "two jumps more");
        }

        [Test]
        public void ParalysisStopsTheMonsterAndWaitsBeforeAnother()
        {
            var a = new Afflictions();
            a.ParalyzedTicks = 5;
            a.ParalyzeGuard = 90;
            Assert.IsTrue(a.Paralyzed);
            for (int i = 0; i < 5; i++) a.TickBurn();
            Assert.IsFalse(a.Paralyzed);
            Assert.Greater(a.ParalyzeGuard, 0, "still guarded");
            a.ShockTicks = 1;
            Assert.IsTrue(a.Shocked);
            a.Clear();
            Assert.IsFalse(a.Shocked || a.Paralyzed);
        }

        [Test]
        public void TheWireCarriesShockAndParalysisBesideTheBurnStacks()
        {
            var a = new Afflictions();
            byte none = BossFlags.WithAfflictions(BossFlags.WithStacks(BossFlags.Raging, 3), a);
            Assert.AreEqual(0, none & (BossFlags.Shocked | BossFlags.Paralyzed));
            a.ShockTicks = 10;
            a.ParalyzedTicks = 4;
            byte both = BossFlags.WithAfflictions(BossFlags.WithStacks(BossFlags.Raging, 3), a);
            Assert.AreNotEqual(0, both & BossFlags.Shocked);
            Assert.AreNotEqual(0, both & BossFlags.Paralyzed);
            Assert.AreEqual(3, BossFlags.StacksOf(both), "the burn stacks are left as they were");
            Assert.AreNotEqual(0, both & BossFlags.Raging);
        }

        [Test]
        public void AnAllysBlowOnAShockedMonsterJumpsOn()
        {
            var world = Room();
            var player = With(world, "thunderclap");
            var ally = With(world, Cryomancer, "rime_ring");
            var shocked = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.5f, 0)));
            Use(world, player, "thunderclap");
            Assert.IsTrue(shocked.Afflictions.Shocked);
            ally.Position = shocked.Position;
            var other = Sturdy(world.SpawnEnemy(Dummy, shocked.Position + new Vec2(0, 3.2f)));
            float before = other.Health;
            Use(world, ally, "rime_ring");
            Assert.Less(other.Health, before, "rime ring did not reach it; the jump did");
        }

        [Test]
        public void LongChainJumpsFiveAndHeavyBoltDoesNotJump()
        {
            var world = Room();
            var player = With(world, "chain_lightning");
            Fork(world, player, "chain_lightning", 1);
            var line = Line(world, player, 7);
            Use(world, player, "chain_lightning");
            Run(world, 1);
            Assert.AreEqual(6, Struck(line));

            world = Room();
            player = With(world, "chain_lightning");
            Fork(world, player, "chain_lightning", 2);
            line = Line(world, player, 3);
            Use(world, player, "chain_lightning");
            Run(world, 1);
            Assert.AreEqual(1, Struck(line));
            Assert.AreEqual(0, player.MechanicValue);
        }

        [Test]
        public void TheChargeBuffLendsLightningToSwingsAndItsForks()
        {
            var world = Room();
            var player = With(world, "static_charge");
            Fork(world, player, "static_charge", 1);
            Use(world, player, "static_charge");
            player.Attacking = true;
            Run(world, 4);
            Assert.GreaterOrEqual(player.MechanicValue, 1, "충전 완드: a charge every five swings");

            world = Room();
            player = With(world, "static_charge");
            var ally = With(world, Cryomancer);
            ally.Position = player.Position + new Vec2(2, 0);
            Fork(world, player, "static_charge", 2);
            Use(world, player, "static_charge");
            Assert.IsTrue((ally.SharedTags & SkillTag.Lightning) != 0, "나누는 전하");
        }

        [Test]
        public void TheLeapBurstsAtBothEndsAndItsForks()
        {
            var world = Room();
            var player = With(world, "lightning_leap");
            var start = player.Position;
            var behind = Sturdy(world.SpawnEnemy(Dummy, start + new Vec2(-1, 0)));
            var ahead = Sturdy(world.SpawnEnemy(Dummy, start + new Vec2(5, 0)));
            Use(world, player, "lightning_leap");
            Assert.Greater(player.Position.X, start.X + 3);
            Assert.Less(behind.Health, Full);
            Assert.Less(ahead.Health, Full);

            world = Room();
            player = With(world, "lightning_leap");
            Fork(world, player, "lightning_leap", 1);
            Use(world, player, "lightning_leap");
            int slot = player.Skills.ToList().FindIndex(s => s.Id == "lightning_leap");
            Assert.AreEqual(0, player.CooldownTicks(slot), "두 번 도약: once more");
            Run(world, 3.1f);
            Assert.Greater(player.CooldownTicks(slot), 0, "the wait starts when the second is not used");

            world = Room();
            player = With(world, "lightning_leap");
            Fork(world, player, "lightning_leap", 2);
            Use(world, player, "lightning_leap");
            Assert.AreEqual(1, world.StormCount, "남는 전하");
            var left = Sturdy(world.SpawnEnemy(Dummy, player.Position - new Vec2(4, 0)));
            Run(world, 1);
            Assert.Less(left.Health, Full);
            Run(world, 3);
            Assert.AreEqual(0, world.StormCount);
        }

        [Test]
        public void ThunderclapForksStrikeThreeTimesOrParalyse()
        {
            var world = Room();
            var player = With(world, "thunderclap");
            Fork(world, player, "thunderclap", 1);
            Use(world, player, "thunderclap");
            Assert.AreEqual(3, world.TakeEvents().Count(e => e.Type == SimEventType.Burst), "벼락 셋");

            world = Room();
            player = With(world, "thunderclap");
            Fork(world, player, "thunderclap", 2);
            var near = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.5f, 0)));
            Use(world, player, "thunderclap");
            Assert.IsTrue(near.Afflictions.Paralyzed, "천둥 충격");
        }

        [Test]
        public void OverloadBurstsTheShockedAndItsForks()
        {
            var world = Room();
            var player = With(world, "overload");
            var shocked = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0)));
            var calm = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(-4, 0)));
            shocked.Afflictions.ShockTicks = 60;
            Use(world, player, "overload");
            Assert.Less(shocked.Health, Full);
            Assert.AreEqual(Full, calm.Health, "nothing to burst there");

            // 연쇄 과부하: one the burst shocked bursts again.
            world = Room();
            player = With(world, "overload");
            Fork(world, player, "overload", 1);
            shocked = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0)));
            var next = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(5.5f, 0)));
            var far = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(7.2f, 0)));
            shocked.Afflictions.ShockTicks = 60;
            Use(world, player, "overload");
            Assert.IsTrue(next.Afflictions.Shocked);
            float farBefore = far.Health;
            Run(world, 0.5f);
            Assert.Less(far.Health, farBefore, "the second burst reached it");

            // 쌓아 두기: the charge makes it harder.
            float Burst(int charge)
            {
                var w = Room();
                var p = With(w, "overload");
                Fork(w, p, "overload", 2);
                var e = Sturdy(w.SpawnEnemy(Dummy, p.Position + new Vec2(3, 0)));
                e.Afflictions.ShockTicks = 60;
                p.MechanicValue = charge;
                Use(w, p, "overload");
                return Full - e.Health;
            }
            Assert.Greater(Burst(5), Burst(0) * 1.5f);
        }

        [Test]
        public void TheOrbStrikesAsItGoesAndItsForks()
        {
            var world = Room();
            var player = With(world, "ball_lightning");
            var beside = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(3, 1.5f)));
            Use(world, player, "ball_lightning");
            Assert.AreEqual(1, world.Projectiles.Count);
            Run(world, 1.5f);
            Assert.Less(beside.Health, Full, "struck in passing");
            Assert.AreEqual(1, world.Projectiles.Count, "it does not stop at what it touches");
            Run(world, 1);
            Assert.AreEqual(0, world.Projectiles.Count);

            world = Room();
            player = With(world, "ball_lightning");
            Fork(world, player, "ball_lightning", 1);
            Use(world, player, "ball_lightning", new Vec2(4, 0));
            Run(world, 3);
            Assert.AreEqual(1, world.Projectiles.Count, "멈춘 구 stays");
            Assert.AreEqual(0f, world.Projectiles[0].Velocity.Length, 1e-4f);
            Run(world, 4);
            Assert.AreEqual(0, world.Projectiles.Count);

            world = Room();
            player = With(world, "ball_lightning");
            Fork(world, player, "ball_lightning", 2);
            Use(world, player, "ball_lightning");
            Assert.AreEqual(3, world.Projectiles.Count, "구 셋");
        }

        [Test]
        public void TheMantleForksStrikeAroundOrShockTheRoll()
        {
            var world = Room();
            var player = With(world, "storm_mantle");
            Fork(world, player, "storm_mantle", 1);
            var near = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.5f, 0)));
            Use(world, player, "storm_mantle");
            Run(world, 1);
            Assert.Less(near.Health, Full, "폭풍의 눈");

            world = Room();
            player = With(world, "storm_mantle");
            Fork(world, player, "storm_mantle", 2);
            near = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(0.8f, 0)));
            float walk = player.MoveSpeed;
            Use(world, player, "storm_mantle");
            Assert.Greater(player.MoveSpeed, walk);
            player.RollTicks = 10;
            Run(world, 1f / 30);
            Assert.IsTrue(near.Afflictions.Shocked, "번개 걸음");
        }

        [Test]
        public void TheChainBindsFiveAndItsForks()
        {
            var world = Room();
            var player = With(world, "current_chain");
            var bound = Enumerable.Range(0, 6).Select(i => Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(4 + 0.6f * i, 0)))).ToArray();
            Use(world, player, "current_chain", new Vec2(4, 0));
            Assert.AreEqual(5, bound.Count(e => e.Afflictions.Paralyzed));
            Assert.AreEqual(player.DurationFor(Classes.Skill("current_chain")), bound[0].Afflictions.ParalyzedTicks);

            world = Room();
            player = With(world, "current_chain");
            Fork(world, player, "current_chain", 1);
            var one = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0)));
            Use(world, player, "current_chain", new Vec2(4, 0));
            Assert.AreEqual(player.DurationFor(Classes.Skill("current_chain")) + World.Ticks(0.8f), one.Afflictions.ParalyzedTicks, "긴 묶음");
            Assert.AreEqual(Full, one.Health, "no damage");

            world = Room();
            player = With(world, "current_chain");
            Fork(world, player, "current_chain", 2);
            var middle = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0)));
            var aside = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 3)));
            Use(world, player, "current_chain", new Vec2(4, 0));
            Run(world, 0.5f);
            Assert.Less(Vec2.Distance(aside.Position, middle.Position), 3f, "당기는 사슬");
        }

        [Test]
        public void TheRodStrikesNearItAndItsForks()
        {
            var world = Room();
            var player = With(world, "lightning_rod");
            var near = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0)));
            Use(world, player, "lightning_rod", new Vec2(4, 0));
            Run(world, 2.1f);
            Assert.Less(near.Health, Full);
            Use(world, player, "lightning_rod", new Vec2(4, 0));
            Assert.AreEqual(1, world.StormCount, "a new one takes the old one's place");
            Run(world, 10.5f);
            Assert.AreEqual(0, world.StormCount);

            world = Room();
            player = With(world, "lightning_rod");
            Fork(world, player, "lightning_rod", 1);
            Use(world, player, "lightning_rod", new Vec2(4, 0));
            Use(world, player, "lightning_rod", new Vec2(-4, 0));
            Use(world, player, "lightning_rod", new Vec2(0, 4));
            Assert.AreEqual(2, world.StormCount, "두 개");

            world = Room();
            player = With(world, "lightning_rod");
            Fork(world, player, "lightning_rod", 2);
            Use(world, player, "lightning_rod", new Vec2(4, 0));
            Assert.AreEqual(2, world.StormCount, "끌어오는 침 strikes around the rod");
        }

        [Test]
        public void TheStaticFieldParalysesOrJumpsWhateverStrikes()
        {
            var world = Room();
            var player = With(world, "static_field");
            Fork(world, player, "static_field", 1);
            Assert.AreEqual(5f, player.RadiusOf(Classes.Skill("static_field")), 1e-4f, "넓은 장");

            world = Room();
            player = With(world, "static_field");
            Fork(world, player, "static_field", 2);
            var ally = With(world, Cryomancer, "rime_ring");
            Use(world, player, "static_field");
            var inField = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(2, 0)));
            var outside = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(2, 3.3f)));
            ally.Position = player.Position;
            Use(world, ally, "rime_ring");
            Assert.IsTrue(inField.Afflictions.Shocked);
            Assert.Less(outside.Health, Full, "되흐름 jumped to it");
        }

        [Test]
        public void ThunderfallDropsFiveBoltsGatheredOrFollowing()
        {
            var world = Room();
            var player = With(world, "thunderfall");
            Use(world, player, "thunderfall", new Vec2(5, 0));
            int bursts = 0;
            for (int i = 0; i < World.Ticks(2); i++)
            {
                world.Step();
                bursts += world.TakeEvents().Count(e => e.Type == SimEventType.Burst);
            }
            Assert.AreEqual(5, bursts);

            world = Room();
            player = With(world, "thunderfall");
            Fork(world, player, "thunderfall", 1);
            var target = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(5, 0)));
            Use(world, player, "thunderfall", new Vec2(5, 0));
            Run(world, 2);
            float one = Full - target.Health;
            Assert.Greater(one, 0, "모인 낙뢰: all five on one point");

            world = Room();
            player = With(world, "thunderfall");
            Fork(world, player, "thunderfall", 2);
            Use(world, player, "thunderfall", new Vec2(5, 0));
            var follower = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(-3, 0)));
            Run(world, 1.1f);
            Assert.Less(follower.Health, Full, "폭풍 구름 strikes near its player");
            Run(world, 4);
            Assert.AreEqual(0, world.StormCount);
        }

        [Test]
        public void TheThunderGodFollowsHastensAndJumpsThrice()
        {
            var world = Room();
            var player = Ultimate(world, "thunder_god");
            Assert.IsFalse(world.LearnSkill(player.Id, Classes.Skill("thunder_storm")), "one of the two ultimates");
            float walk = player.MoveSpeed;
            var line = Line(world, player, 5, 1.5f, 2.5f);
            Assert.IsTrue(world.UseUltimate(player.Id, East));
            Assert.Greater(player.MoveSpeed, walk * 1.25f);
            Run(world, 1);
            Assert.AreEqual(4, Struck(line), "the near one and three jumps");
            Run(world, 8);
            Assert.AreEqual(0, world.StormCount);
            Assert.AreEqual(walk, player.MoveSpeed, 1e-4f);
        }

        [Test]
        public void TheThunderStormRainsOnTheAim()
        {
            var world = Room();
            var player = Ultimate(world, "thunder_storm");
            // The bolts fall anywhere within 7 of the aim, so spread the dummies over it.
            var spread = new System.Collections.Generic.List<Enemy>();
            for (int x = -2; x <= 2; x++)
                for (int y = -2; y <= 2; y++)
                    spread.Add(Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(8 + x * 2.5f, y * 2.5f))));
            Assert.IsTrue(world.UseUltimate(player.Id, new Vec2(8, 0)));
            Assert.AreEqual(1, world.StormCount);
            Run(world, 5.5f);
            Assert.Greater(Struck(spread.ToArray()), 5);
            Assert.AreEqual(0, world.StormCount);
        }

        [Test]
        public void TheKeystonesParalyseMoreAndStrikeHarder()
        {
            var effects = new GearEffects(GearEffect.ParseList("paralyze_more:100;vs_paralyzed:25;vs_triple:40"));
            Assert.AreEqual(100f, effects.ParalyzeMore);
            Assert.AreEqual(1.25f, effects.DealtFactor(100, 100, false, false, false, false, false, targetParalyzed: true), 1e-4f);
            Assert.AreEqual(1.4f, effects.DealtFactor(100, 100, false, false, false, false, false, targetTriple: true), 1e-4f);
        }
    }
}

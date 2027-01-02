using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The knight (W1, Docs/ClassW1/knight.md; class id warrior): resolve that fills with blows taken, blocks and bashes,
    // falls out of a fight and makes every blow taken smaller; a block that a shield in either weapon slot makes wider and
    // stronger; taunts that draw monsters and (for less long) bosses; the forks, the two ultimates and the three keystones.
    public class KnightTests
    {
        static readonly ClassDefinition Knight = Classes.Shipped.Find("warrior");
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

        static Player With(World world, params string[] ids) => WithAs(world, "a", ids);

        static Player WithAs(World world, string key, params string[] ids)
        {
            var player = world.AddPlayer(key, Gear.Wearing("copper_sword"), Knight);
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

        static void Keystone(Player player, string id)
        {
            player.Passives.Add(Classes.Shipped.FindPassive(id));
            player.RefreshStats();
        }

        static int SlotOf(Player player, string id) => player.Skills.ToList().FindIndex(s => s.Id == id);

        static bool Use(World world, Player player, string id, Vec2 aim = default)
        {
            int slot = SlotOf(player, id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            return world.UseSkill(player.Id, slot, aim.Length > 0 ? aim : East);
        }

        static bool Ultimate(World world, Player player, string id)
        {
            var skill = Classes.Skill(id);
            foreach (var other in Knight.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
            player.SkillRanks[skill] = 1;
            player.RefreshStats();
            player.UltimateCooldown = 0;
            player.Mana = 1000;
            Assert.AreSame(skill, player.Ultimate);
            return world.UseUltimate(player.Id, East);
        }

        static Enemy Sturdy(Enemy enemy)
        {
            enemy.Health = 1e6f;
            return enemy;
        }

        static Enemy Biter(World world, Player player, Vec2 offset) => Sturdy(world.SpawnEnemy(Dummy, player.Position + offset));

        // What a blow of 100 from this monster takes off the player, health put back after.
        static int Taken(World world, Player player, Enemy from, float damage = 100)
        {
            player.Health = player.Stats.MaxHealth;
            player.Knight.HurtGap = 0;
            int taken = world.Hurt(player, from, damage);
            player.Health = player.Stats.MaxHealth;
            return taken;
        }

        // What the skill's first use takes off a sturdy dummy, in a fresh world each time so that every measure rolls the
        // same (critical or not) and the measures compare.
        static float FirstStrike(string id, int fork = 0, int resolve = 0, Vec2 at = default, float after = 0)
        {
            var world = Room();
            var player = With(world, id);
            if (fork > 0) Fork(player, id, fork);
            var dummy = Biter(world, player, at.Length > 0 ? at : new Vec2(-1.3f, 0));
            player.MechanicValue = resolve;
            float health = dummy.Health;
            Assert.IsTrue(Use(world, player, id));
            if (after > 0) Run(world, after);
            return health - dummy.Health;
        }

        [Test]
        public void TheSheetHasElevenSkillsAndTwoUltimatesAndResolve()
        {
            Assert.IsNotNull(Knight);
            Assert.AreEqual("기사", Knight.Name);
            Assert.AreEqual(ClassMechanics.Resolve, Knight.Mechanic);
            var skills = Knight.Skills.ToList();
            Assert.AreEqual(13, skills.Count);
            Assert.AreEqual(2, skills.Count(s => s.IsUltimate));
            Assert.AreEqual("shield_bash", skills[0].Id);
            Assert.AreEqual(ItemSlot.Shield, Gear.Data.FindBase("copper_shield")?.Slot, "a craftable shield");
        }

        [Test]
        public void ResolveComesWithBlowsTakenOnceEachHalfSecond()
        {
            var world = Room();
            var player = With(world);
            var biter = Biter(world, player, new Vec2(1.2f, 0));
            world.Hurt(player, biter, 10);
            world.Hurt(player, biter, 10);
            Assert.AreEqual(1, player.MechanicValue, "twice at once is one");
            Run(world, 0.6f);
            world.Hurt(player, biter, 10);
            Assert.AreEqual(2, player.MechanicValue);
        }

        [Test]
        public void ResolveFallsOutOfAFightAndStaysInIt()
        {
            var world = Room();
            var player = With(world);
            player.MechanicValue = 5;
            Run(world, 4.5f);
            Assert.AreEqual(5, player.MechanicValue, "five seconds before it falls");
            Run(world, 3);
            Assert.That(player.MechanicValue, Is.InRange(2, 4), "then one a second");
            Run(world, 10);
            Assert.AreEqual(0, player.MechanicValue);
        }

        [Test]
        public void ResolveCapsAtTenAndTwelveWithIronWall()
        {
            var world = Room();
            var player = With(world);
            var biter = Biter(world, player, new Vec2(1.2f, 0));
            player.MechanicValue = 10;
            Taken(world, player, biter, 1);
            Assert.AreEqual(10, player.MechanicValue);
            Keystone(player, "grd_k1");
            Assert.AreEqual(12, World.ResolveCapOf(player));
            Taken(world, player, biter, 1);
            Taken(world, player, biter, 1);
            Taken(world, player, biter, 1);
            Assert.AreEqual(12, player.MechanicValue);
        }

        [Test]
        public void EachPointOfResolveTakesTwoPercentLess()
        {
            var world = Room();
            var player = With(world);
            var biter = Biter(world, player, new Vec2(-1.2f, 0));
            player.MechanicValue = 0;
            int plain = Taken(world, player, biter, 100);
            player.MechanicValue = 10;
            int steady = Taken(world, player, biter, 100);
            Assert.AreEqual(plain * 0.8f, steady, plain * 0.03f + 1);
        }

        [Test]
        public void ShieldBashPushesAndGivesResolve()
        {
            var world = Room();
            var player = With(world, "shield_bash");
            var dummy = Biter(world, player, new Vec2(1.2f, 0));
            float health = dummy.Health;
            Assert.IsTrue(Use(world, player, "shield_bash"));
            Assert.Less(dummy.Health, health);
            Assert.AreEqual(1, player.MechanicValue);
            float x = dummy.Position.X;
            Run(world, 0.5f);
            Assert.Greater(dummy.Position.X, x + 0.5f, "pushed away");
        }

        [Test]
        public void ShieldSlamStunsAndWideBashGivesAPointEach()
        {
            var world = Room();
            var player = With(world, "shield_bash");
            Fork(player, "shield_bash", 1);
            var dummy = Biter(world, player, new Vec2(1.2f, 0));
            Use(world, player, "shield_bash");
            Assert.Greater(dummy.Afflictions.StunTicks, 0);

            var world2 = Room();
            var wide = With(world2, "shield_bash");
            Fork(wide, "shield_bash", 2);
            foreach (var at in new[] { new Vec2(1.2f, 0), new Vec2(0.2f, 1.3f), new Vec2(0.2f, -1.3f), new Vec2(1, 1) })
                Biter(world2, wide, at);
            Use(world2, wide, "shield_bash");
            Assert.AreEqual(World.WideBashMost, wide.MechanicValue, "a point a monster, three at most");
        }

        [Test]
        public void BlockStanceTurnsAsideBlowsFromTheFrontOnly()
        {
            var world = Room();
            var player = With(world, "block_stance");
            var front = Biter(world, player, new Vec2(1.2f, 0));
            var back = Biter(world, player, new Vec2(-1.2f, 0));
            int plainFront = Taken(world, player, front, 100);
            player.MechanicValue = 0;
            Assert.IsTrue(Use(world, player, "block_stance"));
            Assert.IsTrue(player.Knight.BlockTicks > 0);
            int blocked = Taken(world, player, front, 100);
            Assert.AreEqual(plainFront * (1 - World.BlockShare), blocked, plainFront * 0.03f + 1);
            Assert.AreEqual(World.BlockResolve + 1, player.MechanicValue, "two for the block, one for the blow");
            player.MechanicValue = 0;
            int behind = Taken(world, player, back, 100);
            Assert.AreEqual(plainFront, behind, plainFront * 0.03f + 1, "not from behind");
            Run(world, 1);
            Assert.AreEqual(0, player.Knight.BlockTicks, "0.6 seconds");
        }

        [Test]
        public void AShieldBlocksWiderAndMore()
        {
            var world = Room();
            var player = With(world, "block_stance");
            // 75° off the front: past the 120° arc, inside the shield's 180°.
            var side = Biter(world, player, Vec2.FromAngle(75 * (float)System.Math.PI / 180) * 1.3f);
            int plain = Taken(world, player, side, 100);
            Use(world, player, "block_stance");
            player.MechanicValue = 0;
            Assert.AreEqual(plain, Taken(world, player, side, 100), plain * 0.03f + 1, "no shield: the side is open");
            player.Equip(Gear.Plain("copper_shield"));
            Assert.IsTrue(World.HasShield(player));
            player.Knight.BlockTicks = 0;
            player.MechanicValue = 0;
            plain = Taken(world, player, side, 100);
            Use(world, player, "block_stance");
            player.MechanicValue = 0;
            int shielded = Taken(world, player, side, 100);
            Assert.AreEqual(plain * (1 - World.ShieldBlockShare), shielded, plain * 0.03f + 1);
        }

        [Test]
        public void RiposteAnswersOnceAndHoldBlockLastsAndDrainsMana()
        {
            var world = Room();
            var player = With(world, "block_stance");
            Fork(player, "block_stance", 1);
            var front = Biter(world, player, new Vec2(1.2f, 0));
            Use(world, player, "block_stance");
            float health = front.Health;
            Taken(world, player, front);
            Assert.Less(front.Health, health, "struck back");
            health = front.Health;
            Taken(world, player, front);
            Assert.AreEqual(health, front.Health, "once a stance");

            var world2 = Room();
            var holder = With(world2, "block_stance");
            Fork(holder, "block_stance", 2);
            Use(world2, holder, "block_stance");
            float mana = holder.Mana;
            Run(world2, 2);
            Assert.Greater(holder.Knight.BlockTicks, 0, "held three seconds");
            Assert.Less(holder.Mana, mana - 5);
            Run(world2, 1.5f);
            Assert.AreEqual(0, holder.Knight.BlockTicks);
        }

        [Test]
        public void TauntDrawsMonstersAndBossesForLessAndTauntedBlowsGiveResolve()
        {
            var world = Room();
            var player = With(world, "taunt");
            var near = Biter(world, player, new Vec2(3, 0));
            var far = Biter(world, player, new Vec2(8, 0));
            var boss = world.PlaceBoss(Bosses.Shipped.Bosses.First(), player.Position + new Vec2(0, 3), 9);
            Assert.IsTrue(Use(world, player, "taunt"));
            // Three seconds at the first rank; ranks lengthen it as they do every duration.
            Assert.AreEqual(player.DurationFor(Classes.Skill("taunt")), near.TauntTicks);
            Assert.GreaterOrEqual(near.TauntTicks, World.Ticks(3));
            Assert.AreEqual(player.Id, near.TauntBy);
            Assert.AreEqual(0, far.TauntTicks, "past four tiles");
            Assert.AreEqual(near.TauntTicks * World.BossTauntShare, boss.TauntTicks, 1, "a boss half as long");
            Assert.AreEqual(player.Id, boss.TauntBy);
            player.MechanicValue = 0;
            Taken(world, player, near, 10);
            Assert.AreEqual(2, player.MechanicValue, "one for the blow, one for the taunted");
        }

        [Test]
        public void AChallengeDrawsOneForLongerAndItStrikesLess()
        {
            var world = Room();
            var player = With(world, "taunt");
            var one = Biter(world, player, new Vec2(2, 0));
            var other = Biter(world, player, new Vec2(-3, 0));
            int plain = Taken(world, player, one, 100);
            Fork(player, "taunt", 1);
            player.MechanicValue = 0;
            Use(world, player, "taunt", new Vec2(2, 0));
            Assert.AreEqual(World.Ticks(World.ChallengeSeconds), one.TauntTicks);
            Assert.AreEqual(0, other.TauntTicks);
            player.MechanicValue = 0;
            Assert.AreEqual(plain * (1 - World.ChallengeLess), Taken(world, player, one, 100), plain * 0.03f + 1);
        }

        [Test]
        public void ARoaringTauntReachesFurtherAndLowersArmor()
        {
            var world = Room();
            var player = With(world, "taunt");
            Fork(player, "taunt", 2);
            var armored = Monsters.Shipped.Monsters.Where(m => m.Armor >= 10).OrderBy(m => m.Armor).First();
            var target = Sturdy(world.SpawnEnemy(armored, player.Position + new Vec2(5, 0)));
            float before = target.Health;
            world.Hurt(target, player, 100, SkillTag.Melee);
            float plain = before - target.Health;
            Use(world, player, "taunt");
            Assert.Greater(target.TauntTicks, 0, "six tiles");
            before = target.Health;
            world.Hurt(target, player, 100, SkillTag.Melee);
            Assert.Greater(before - target.Health, plain);
        }

        [Test]
        public void ChargeStopsAtTheFirstAndStunsItAndBreakthroughGoesOn()
        {
            var world = Room();
            var player = With(world, "charge");
            var first = Biter(world, player, new Vec2(2, 0));
            var second = Biter(world, player, new Vec2(3.5f, 0));
            float health = second.Health;
            Use(world, player, "charge");
            Assert.Greater(first.Afflictions.StunTicks, 0);
            Assert.AreEqual(health, second.Health, "stopped at the first");

            var world2 = Room();
            var through = With(world2, "charge");
            Fork(through, "charge", 1);
            Biter(world2, through, new Vec2(1.5f, 0));
            var past = Biter(world2, through, new Vec2(3, 0));
            health = past.Health;
            Use(world2, through, "charge");
            Assert.Less(past.Health, health);
            Assert.Greater(past.Afflictions.StunTicks, 0);
        }

        [Test]
        public void RushToAllyShieldsBoth()
        {
            var world = Room();
            var player = With(world, "charge");
            Fork(player, "charge", 2);
            var ally = world.AddPlayer("b", null);
            ally.Position = player.Position + new Vec2(3.5f, 0);
            Use(world, player, "charge");
            Assert.Less(Vec2.Distance(player.Position, ally.Position), 1.2f);
            Assert.Greater(player.HolyShield, 0);
            Assert.Greater(ally.HolyShield, 0);
        }

        [Test]
        public void TheOathTakesAShareOfTheAllysBlowsOrAloneGivesResolve()
        {
            var world = Room();
            var player = With(world, "guardian_oath");
            var ally = world.AddPlayer("b", null);
            ally.Position = player.Position + new Vec2(2, 0);
            var biter = Biter(world, ally, new Vec2(-1, 1));
            player.MechanicValue = 0;
            Use(world, player, "guardian_oath", new Vec2(2, 0));
            float knightBefore = player.Health;
            ally.Health = ally.Stats.MaxHealth;
            int taken = world.Hurt(ally, biter, 100);
            Assert.Less(player.Health, knightBefore, "the knight takes a share");
            Assert.AreEqual(1, player.MechanicValue);
            Assert.Less(taken, ally.Stats.MaxHealth);

            var world2 = Room();
            var alone = With(world2, "guardian_oath");
            alone.MechanicValue = 0;
            Use(world2, alone, "guardian_oath");
            Assert.AreEqual(World.LoneOathResolve, alone.MechanicValue);
        }

        [Test]
        public void FirmOathAndOathChainChangeTheShare()
        {
            var world = Room();
            var player = With(world, "guardian_oath");
            Fork(player, "guardian_oath", 1);
            var ally = world.AddPlayer("b", null);
            ally.Position = player.Position + new Vec2(2, 0);
            Use(world, player, "guardian_oath", new Vec2(2, 0));
            Assert.AreEqual(World.FirmOathShare, player.Knight.OathShare);

            var world2 = Room();
            var chain = With(world2, "guardian_oath");
            Fork(chain, "guardian_oath", 2);
            foreach (var (key, at) in new[] { ("b", new Vec2(2, 0)), ("c", new Vec2(-2, 0)) })
            {
                var other = world2.AddPlayer(key, null);
                other.Position = chain.Position + at;
            }
            Use(world2, chain, "guardian_oath");
            Assert.AreEqual(2, chain.Knight.OathAllies.Count);
            Assert.AreEqual(World.OathChainShare, chain.Knight.OathShare);
        }

        [Test]
        public void SpinSlashHitsAroundAndItsForks()
        {
            float plain = FirstStrike("whirlwind");
            Assert.Greater(plain, 0, "behind too");
            // The branch's own share of damage (damage in the sheet) is there with and without the two.
            float fork = FirstStrike("whirlwind", 2, 1);
            Assert.AreEqual(plain * 1.55f, fork, plain * 0.05f, "the branch's own, without two");
            Assert.AreEqual(fork * World.CleaveFactor, FirstStrike("whirlwind", 2, World.CleaveResolve), fork * 0.05f, "결의 베기 spends two for twice");
            Assert.AreEqual(0, FirstStrike("whirlwind", 1), "회오리 strikes in beats");
            Assert.Greater(FirstStrike("whirlwind", 1, after: World.CycloneSeconds + 0.1f), plain * 1.2f, "more in all");
        }

        [Test]
        public void CounterGrowsWithArmorAndItsForks()
        {
            float plain = FirstStrike("counter_strike", at: new Vec2(1.2f, 0));
            Assert.Greater(plain, 0);
            Assert.AreEqual(0, FirstStrike("counter_strike", at: new Vec2(-1.2f, 0)), "the front only");
            Assert.Greater(FirstStrike("counter_strike", 2, at: new Vec2(-1.2f, 0)), 0, "넓은 반격 all round");

            var world = Room();
            var player = With(world, "counter_strike", "block_stance");
            Fork(player, "counter_strike", 1);
            var front = Biter(world, player, new Vec2(1.2f, 0));
            Use(world, player, "block_stance");
            Taken(world, player, front, 100);
            Assert.AreEqual(100 * World.BlockShare, player.Knight.Blocked.Sum(b => b.Amount), 2);
            float health = front.Health;
            Use(world, player, "counter_strike");
            Assert.Greater(health - front.Health, plain + 40, "응징 adds what was blocked");
        }

        [Test]
        public void IronSkinAndItsForks()
        {
            var world = Room();
            var player = With(world, "iron_skin");
            float regen = player.Stats.HealthRegen;
            Use(world, player, "iron_skin");
            Assert.Greater(player.Stats.HealthRegen, regen);
            var at = player.Position;
            world.Affect(player, HitEffect.Push, 2, at - East);
            Assert.Greater(Vec2.Distance(at, player.Position), 1, "without 철갑 the push moves them");
            player.Position = at;

            Fork(player, "iron_skin", 1);
            player.MechanicValue = 0;
            Use(world, player, "iron_skin");
            Run(world, 4.1f);
            Assert.AreEqual(2, player.MechanicValue, "철갑: a point every two seconds");
            var stood = player.Position;
            world.Affect(player, HitEffect.Push, 2, stood - East);
            Assert.AreEqual(stood, player.Position, "철갑: a blow's push does not move the knight");

            Fork(player, "iron_skin", 2);
            player.Equip(Gear.Plain("copper_armor"));
            player.RefreshStats();
            Use(world, player, "iron_skin");
            var biter = Biter(world, player, new Vec2(1.2f, 0));
            float health = biter.Health;
            Taken(world, player, biter);
            Assert.Less(biter.Health, health, "가시 갑옷 strikes back");
        }

        [Test]
        public void ShieldThrowBouncesAndComesBack()
        {
            var world = Room();
            var player = With(world, "shield_throw");
            var first = Biter(world, player, new Vec2(3, 0));
            var second = Biter(world, player, new Vec2(5, 1));
            var third = Biter(world, player, new Vec2(6, -1.5f));
            var fourth = Biter(world, player, new Vec2(8, -3));
            float a = first.Health, b = second.Health, c = third.Health, d = fourth.Health;
            Use(world, player, "shield_throw");
            Assert.AreEqual(a, first.Health, "it flies: nothing struck the moment it leaves the hand");
            Assert.IsTrue(world.Projectiles.Any(p => p.Friendly && p.Source == player.Id), "the shield is in the air");
            Run(world, 1.5f);
            Assert.IsFalse(world.Projectiles.Any(p => p.Friendly && p.Source == player.Id), "back in the hand");
            Assert.Less(second.Health, b);
            Assert.Less(third.Health, c);
            Assert.AreEqual(d, fourth.Health, "three in all");
            Assert.Greater(a - first.Health, (b - second.Health) * 1.5f, "struck again coming back");

            Fork(player, "shield_throw", 2);
            Use(world, player, "shield_throw");
            Run(world, 0.3f);
            Assert.Greater(first.Afflictions.StunTicks, 0, "묵직한 방패 stuns");
            Run(world, 1.5f);

            Fork(player, "shield_throw", 1);
            d = fourth.Health;
            Use(world, player, "shield_throw");
            Run(world, 1.5f);
            Assert.Less(fourth.Health, d, "튀는 방패 goes on");
        }

        [Test]
        public void RallyingCryBlessesAlliesStrongerWithResolveAndItsForks()
        {
            var world = Room();
            var player = With(world, "war_cry");
            var ally = world.AddPlayer("b", Gear.Wearing("copper_armor"));
            ally.Position = player.Position + new Vec2(2, 0);
            float armor = ally.Stats.Armor;
            player.MechanicValue = 0;
            Use(world, player, "war_cry");
            float plain = ally.Stats.Armor - armor;
            Assert.Greater(plain, 0);
            ally.Graces.Clear();
            ally.RefreshStats();
            player.MechanicValue = 5;
            Use(world, player, "war_cry");
            Assert.AreEqual(2, player.MechanicValue, "three spent");
            Assert.Greater(ally.Stats.Armor - armor, plain * 1.3f);

            Fork(player, "war_cry", 2);
            ally.Graces.Clear();
            ally.RefreshStats();
            Use(world, player, "war_cry");
            Assert.AreEqual(armor, ally.Stats.Armor, 0.01f, "분노의 함성 is the knight's alone");

            Fork(player, "war_cry", 1);
            Use(world, player, "war_cry");
            Assert.Greater(player.Knight.BannerTicks, 0, "전장의 깃발 stands");
            Run(world, 1);
            Assert.Greater(ally.Stats.Armor, armor, "inside the banner");
        }

        [Test]
        public void EarthSlamSpendsResolveForMoreAndItsForks()
        {
            var world = Room();
            var player = With(world, "ground_slam");
            var dummy = Biter(world, player, new Vec2(2, 0));
            float health = dummy.Health;
            player.MechanicValue = 0;
            Use(world, player, "ground_slam");
            float plain = health - dummy.Health;
            Assert.Greater(dummy.Afflictions.StunTicks, 0);
            player.MechanicValue = 7;
            health = dummy.Health;
            Use(world, player, "ground_slam");
            Assert.AreEqual(2, player.MechanicValue, "five at most");
            float spent = FirstStrike("ground_slam", resolve: 7, at: new Vec2(2, 0));
            Assert.AreEqual(FirstStrike("ground_slam", at: new Vec2(2, 0)) * (1 + World.SlamResolveMost * World.SlamResolveMore), spent, spent * 0.05f);

            Fork(player, "ground_slam", 1);
            player.MechanicValue = 0;
            Use(world, player, "ground_slam");
            health = dummy.Health;
            Run(world, 1.6f);
            Assert.Less(dummy.Health, health, "여진 strikes again");

            Fork(player, "ground_slam", 2);
            var far = Biter(world, player, new Vec2(5.5f, 0));
            health = far.Health;
            Use(world, player, "ground_slam");
            Assert.Less(far.Health, health, "균열 runs far along the line");
        }

        [Test]
        public void BulwarkSpendsAllResolveOnShields()
        {
            var world = Room();
            var player = With(world);
            var ally = world.AddPlayer("b", null);
            ally.Position = player.Position + new Vec2(3, 0);
            player.MechanicValue = 10;
            Assert.IsTrue(Ultimate(world, player, "bulwark"));
            Assert.AreEqual(0, player.MechanicValue);
            Assert.AreEqual(player.Stats.MaxHealth * World.BulwarkMost, player.HolyShield, 1);
            Assert.AreEqual(ally.Stats.MaxHealth * World.BulwarkMost, ally.HolyShield, 1);

            var world2 = Room();
            var low = With(world2);
            low.MechanicValue = 0;
            Ultimate(world2, low, "bulwark");
            Assert.AreEqual(low.Stats.MaxHealth * World.BulwarkBase, low.HolyShield, 1);
        }

        [Test]
        public void JudgementGrowsWithResolveAndStuns()
        {
            float Strike(int resolve, out Enemy dummy)
            {
                var world = Room();
                var player = With(world);
                dummy = Biter(world, player, new Vec2(4, 0));
                player.MechanicValue = resolve;
                float health = dummy.Health;
                Assert.IsTrue(Ultimate(world, player, "judgement_sword"));
                Assert.AreEqual(0, player.MechanicValue);
                return health - dummy.Health;
            }
            float plain = Strike(0, out var first);
            Assert.Greater(plain, 0);
            Assert.Greater(first.Afflictions.StunTicks, 0);
            float full = Strike(10, out _);
            Assert.AreEqual(plain * 2, full, plain * 0.6f);
            Assert.Greater(full, plain * 1.5f);
        }

        [Test]
        public void GiantHoldsTheStanceLongerAndUnbrokenSendsBlockedHarmBack()
        {
            var world = Room();
            var player = With(world, "block_stance");
            Use(world, player, "block_stance");
            int plain = player.Knight.BlockTicks;
            player.Knight.BlockTicks = 0;
            Keystone(player, "str_k1");
            Assert.AreEqual(0.3f, player.Stats.Effects.BlockLonger, 0.001f);
            Use(world, player, "block_stance");
            Assert.AreEqual(plain + World.Ticks(0.3f), player.Knight.BlockTicks);

            var world2 = Room();
            var unbroken = With(world2, "block_stance");
            Keystone(unbroken, "str_k3");
            var front = Biter(world2, unbroken, new Vec2(1.2f, 0));
            Use(world2, unbroken, "block_stance");
            float health = front.Health;
            Taken(world2, unbroken, front, 100);
            Assert.AreEqual(100 * World.BlockShare * 0.3f, health - front.Health, 2, "30% of what was blocked");
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The W1 class rules held until after R4 (Docs/ClassW1/README.md R4 뒤 구현): 광기의 함성's fear, the beast and the ice
    // giant that monsters go for and strike, the ice wall that stops a boss's charge, a boss slowed or its wind-up put
    // off (weaker and shorter than other monsters, 고를 것 3 가), and 광전사의 피 at full rage.
    public class R4AfterTests
    {
        static World Room(int size = 40) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);

        static List<SimEvent> Run(World world, float seconds)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        static Player Playing(World world, string classId, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Classes.Shipped.Find(classId));
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive)
                .Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            player.Mana = 1000;
            return player;
        }

        static void Use(World world, Player player, string id, Vec2 aim = default)
        {
            int slot = player.Skills.ToList().FindIndex(s => s.Id == id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            Assert.IsTrue(world.UseSkill(player.Id, slot, aim), id);
        }

        static void Fork(World world, Player player, string id, int choice) =>
            Assert.IsTrue(world.ChooseFork(player.Id, Classes.Skill(id), choice), id);

        static Enemy Sturdy(Enemy enemy)
        {
            enemy.Health = 1e9f;
            return enemy;
        }

        static readonly MonsterDefinition Slime = Monsters.Shipped.Find("slime");

        // A boss of one plain blow, or one charge.
        static BossDefinition Plain => Bosses.With("dummy,a,공격,,circle,nearest,0.5,30,2,,,,1,,,0.5,1,\n", health: 100000);
        static BossDefinition Walker => Bosses.With("dummy,b,베기,,cone,nearest,1,5,,3,90,,,,,1,1,\n", health: 100000);
        static BossDefinition Charger => Bosses.With("dummy,c,돌진,,charge,nearest,1,5,,8,,2,,,10,1,1,\n", health: 100000);

        // A boss placed beside a player and woken, past its entrance and roar.
        static Boss Awake(World world, Player player, BossDefinition definition, Vec2 offset)
        {
            var boss = world.PlaceBoss(definition, player.Position + offset, 12);
            for (int i = 0; i < World.Ticks(15) && (boss.State == BossState.Dormant || boss.Invulnerable); i++)
            {
                world.Step();
                world.TakeEvents();
            }
            Assert.IsFalse(boss.Invulnerable, "the boss is awake");
            return boss;
        }

        // ---- 광기의 함성 (berserker) ----

        [Test]
        public void TheMadCryMakesMonstersNearRunAndStrikeNoOneButNotABoss()
        {
            var world = Room();
            var player = Playing(world, "berserker", "berserk_cry");
            Fork(world, player, "berserk_cry", 2);
            var slime = Sturdy(world.SpawnEnemy(Slime, player.Position + new Vec2(1.2f, 0)));
            var far = Sturdy(world.SpawnEnemy(Slime, player.Position + new Vec2(8, 0)));
            Run(world, 0.3f);
            Use(world, player, "berserk_cry");
            Assert.IsTrue(slime.Afflictions.Feared, "afraid");
            Assert.IsTrue(slime.Afflictions.Daunted, "the wire's daunted mark");
            Assert.IsFalse(far.Afflictions.Feared, "only within 3 tiles");
            float before = Vec2.Distance(slime.Position, player.Position);
            float health = player.Health;
            var events = Run(world, 1.5f);
            Assert.Greater(Vec2.Distance(slime.Position, player.Position), before + 1, "it runs from the berserker");
            Assert.IsFalse(events.Any(e => e.Type == SimEventType.Hit && e.Source == slime.Id), "it strikes no one");
            Assert.AreEqual(health, player.Health, 1e-3f);
            Run(world, 0.6f);
            Assert.IsFalse(slime.Afflictions.Feared, "two seconds");
        }

        [Test]
        public void ABossIsNeverAfraid()
        {
            var world = Room();
            var player = Playing(world, "berserker", "berserk_cry");
            Fork(world, player, "berserk_cry", 2);
            var boss = Awake(world, player, Plain, new Vec2(2, 0));
            Use(world, player, "berserk_cry");
            Assert.IsFalse(boss.Afflictions.Feared);
        }

        // ---- The beast and 울부짖음 (summoner) ----

        // A struck summon's health goes on the wire (0.139.0) so the view draws its bar, also to one who joins after
        // it was summoned; a summon that only lasts its time sends none.
        [Test]
        public void ASummonsHealthReachesALateJoiner()
        {
            Assert.AreEqual(0, World.MinionHealthByte(new Minion(1, 1, 0, Classes.Skill("spirits"), 0, Vec2.Zero)), "none: no bar");
            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0 }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
            var first = new WorldClient("k1", "a", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, new[] { "summoner" }, Tiles.Shipped);
            host.Receive(1, first.JoinMessage());
            host.Tick();
            host.TakeOutgoing();
            var world = host.World;
            var player = world.Players.Single();
            player.Experience = Leveling.TotalFor(45);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = new List<int> { natural.FindIndex(sk => sk.Id == "beast_call") };
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive).Take(ClassRules.SkillSlots - 1));
            player.ChangeKit(player.Classes, order);
            Fork(world, player, "beast_call", 2);
            Use(world, player, "beast_call");
            var beast = world.Minions.Single(m => m.Skill.Id == "beast_call");
            Assert.IsTrue(beast.Struck);
            beast.Health = beast.MaxHealth * 0.4f;

            var late = new WorldClient("k2", "b", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, new[] { "warrior" }, Tiles.Shipped);
            host.Receive(2, late.JoinMessage());
            for (int i = 0; i < 3; i++)
            {
                host.Tick();
                foreach (var message in host.TakeOutgoing())
                    if (message.Connection == 2) late.Receive(message.Data);
                late.AdvanceRenderClock(World.TickSeconds);
            }
            var seen = late.Others().Single(e => e.Id == beast.Id);
            Assert.AreEqual(beast.Health / beast.MaxHealth, seen.MinionHealth, 0.01f, "the late joiner sees its health");
        }

        [Test]
        public void AHowledMonsterGoesForTheBeastStrikesItAndTheSpentBeastGoes()
        {
            var world = Room();
            var player = Playing(world, "summoner", "beast_call");
            Fork(world, player, "beast_call", 2);
            var slime = Sturdy(world.SpawnEnemy(Slime, player.Position + new Vec2(3, 0)));
            Use(world, player, "beast_call");
            var beast = world.Minions.Single(m => m.Skill.Id == "beast_call");
            Assert.IsTrue(beast.Struck, "the beast has health");
            Assert.AreEqual(player.Stats.MaxHealth * World.StruckHealthShare, beast.MaxHealth, 1e-3f);
            Assert.AreEqual(beast.Id, slime.TauntBy, "the howl draws it");
            float health = player.Health;
            var events = Run(world, 2.5f);
            Assert.Less(beast.Health, beast.MaxHealth, "it strikes the beast");
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Source == slime.Id && e.Target == beast.Id));
            Assert.AreEqual(health, player.Health, 1e-3f, "not its player");
            beast.Health = 1;
            events = Run(world, 3);
            Assert.IsFalse(world.Minions.Any(m => m.Id == beast.Id), "spent, the beast goes");
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Died && e.Source == beast.Id));
        }

        [Test]
        public void TheBeastsBlowsDrawWhatTheyLandOnWithoutTheHowl()
        {
            var world = Room();
            var player = Playing(world, "summoner", "beast_call");
            var slime = Sturdy(world.SpawnEnemy(Slime, player.Position + new Vec2(2.5f, 0)));
            Use(world, player, "beast_call");
            var beast = world.Minions.Single(m => m.Skill.Id == "beast_call");
            Assert.AreNotEqual(beast.Id, slime.TauntBy, "no howl");
            Run(world, 3);
            Assert.AreEqual(beast.Id, slime.TauntBy, "the beast's blow drew it");
        }

        [Test]
        public void ATauntNeverTakesOnAnAfraidMonster()
        {
            var world = Room();
            var player = Playing(world, "summoner", "beast_call");
            var slime = Sturdy(world.SpawnEnemy(Slime, player.Position + new Vec2(2.5f, 0)));
            slime.Afflictions.FearTicks = World.Ticks(1);
            world.Taunt(slime, 12345, World.Ticks(1));
            Assert.AreEqual(0, slime.TauntTicks);
        }

        // ---- 얼음 거인 and the ice wall (cryomancer) ----

        [Test]
        public void TheIceGiantStrikesAllAroundAndDrawsThem()
        {
            var world = Room();
            var player = Playing(world, "cryomancer", "frost_spirit");
            Fork(world, player, "frost_spirit", 2);
            var a = Sturdy(world.SpawnEnemy(Slime, player.Position + new Vec2(3, 0)));
            var b = Sturdy(world.SpawnEnemy(Slime, player.Position + new Vec2(3, 1.2f)));
            float ha = a.Health, hb = b.Health;
            Use(world, player, "frost_spirit");
            var giant = world.Minions.Single(m => m.Skill.Id == "frost_spirit");
            Assert.AreEqual(1, world.Minions.Count(m => m.Skill.Id == "frost_spirit"), "one giant");
            Assert.IsTrue(giant.Struck, "the giant has health");
            var events = Run(world, 4);
            Assert.Less(a.Health, ha);
            Assert.Less(b.Health, hb, "both within its reach");
            Assert.That(new[] { a, b }.Count(e => e.TauntBy == giant.Id), Is.EqualTo(2), "it draws them");
            int blows = events.Count(e => e.Type == SimEventType.Attack && e.Source == giant.Id);
            Assert.That(blows, Is.InRange(1, 4), "a blow every 1.5 seconds or so");
        }

        [Test]
        public void TheIceGiantWalksAndWallsStopIt()
        {
            var world = Room();
            var player = Playing(world, "cryomancer", "frost_spirit");
            Fork(world, player, "frost_spirit", 2);
            player.Position = new Vec2(2.5f, player.Position.Y);
            Use(world, player, "frost_spirit");
            var giant = world.Minions.Single(m => m.Skill.Id == "frost_spirit");
            // Against the west wall (tile 0), heading into it.
            giant.Position = new Vec2(1 + World.MinionRadius + 0.05f, player.Position.Y + 1);
            giant.Velocity = new Vec2(-6, 0);
            Run(world, 0.2f);
            Assert.IsFalse(Collision.Overlaps(world.Map, giant.Position, World.MinionRadius - 0.01f), "the wall stops it");
            Assert.GreaterOrEqual(giant.Position.X, 1 + World.MinionRadius - 0.01f);
        }

        [Test]
        public void ABossChargeIntoAnIceWallBreaksItAndStops()
        {
            var world = Room(50);
            var player = Playing(world, "cryomancer", "ice_wall");
            var boss = Awake(world, player, Charger, new Vec2(0, 7));
            for (int i = 0; i < World.Ticks(15) && boss.State != BossState.Telegraph; i++)
            {
                world.Step();
                world.TakeEvents();
            }
            Assert.AreEqual(BossState.Telegraph, boss.State);
            var aim = (boss.Position - player.Position).Normalized;
            Use(world, player, "ice_wall", aim * 2);
            int ice = world.IceCount;
            Assert.Greater(ice, 0);
            float health = player.Health;
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(4) && boss.State != BossState.Recover; i++)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            Assert.AreEqual(BossState.Recover, boss.State, "the charge stopped");
            Assert.Less(world.IceCount, ice, "the ice it ran into broke");
            Assert.Greater(Vec2.Distance(boss.Position, player.Position), 2f, "it stopped at the wall");
            Assert.AreEqual(health, player.Health, 1e-3f, "not through the wall");
        }

        // ---- Boss slow and hold ----

        [Test]
        public void ASlowedBossWalksSlowerAndAnotherSlowWaitsOutItsGuard()
        {
            var world = Room(50);
            var player = Playing(world, "cryomancer");
            var boss = Awake(world, player, Walker, new Vec2(0, 9));
            for (int i = 0; i < World.Ticks(5) && boss.State != BossState.Approach; i++) world.Step();
            Assert.AreEqual(BossState.Approach, boss.State);
            var before = boss.Position;
            world.Step();
            float plain = Vec2.Distance(before, boss.Position);
            Assert.IsTrue(world.SlowBoss(boss, 0.6f, 5));
            before = boss.Position;
            world.Step();
            Assert.AreEqual(BossState.Approach, boss.State);
            Assert.AreEqual(plain * 0.4f, Vec2.Distance(before, boss.Position), plain * 0.05f);
            Assert.IsTrue(boss.Afflictions.Daunted);

            Assert.IsFalse(world.SlowBoss(boss, 0.25f, 1), "one at a time");
            Run(world, World.BossSlowMostSeconds);
            Assert.IsFalse(boss.Afflictions.Slowed, "no longer than BossSlowMostSeconds");
            Assert.IsFalse(world.SlowBoss(boss, 0.25f, 1), "the guard");
            Run(world, World.BossSlowGuardSeconds);
            Assert.IsTrue(world.SlowBoss(boss, 0.25f, 1));
            Assert.IsTrue(world.SlowBoss(boss, 0.6f, 2, sure: true), "절대영도 past the guard");
            Assert.AreEqual(0.6f, boss.Afflictions.SlowShare, 1e-5f);
        }

        [Test]
        public void AHeldBossWindsUpLaterOnceInItsGuard()
        {
            int TicksToWindUp(bool hold)
            {
                var world = Room(50);
                var player = Playing(world, "storm_caller");
                var boss = Awake(world, player, Plain, new Vec2(0, 6));
                if (hold)
                {
                    Assert.IsTrue(world.HoldBoss(boss, 5));
                    Assert.AreEqual(World.Ticks(World.BossHoldMostSeconds), boss.Afflictions.HoldTicks, "no more than the most");
                    Assert.IsFalse(world.HoldBoss(boss, 0.2f), "the guard: no endless chain");
                }
                int ticks = 0;
                for (; ticks < World.Ticks(15) && boss.State != BossState.Telegraph; ticks++) world.Step();
                return ticks;
            }
            Assert.AreEqual(World.Ticks(World.BossHoldMostSeconds), TicksToWindUp(true) - TicksToWindUp(false));
        }

        [Test]
        public void ThreeFrostStacksSlowABossAQuarterForTwoSeconds()
        {
            var world = Room(50);
            var player = Playing(world, "cryomancer");
            var boss = Awake(world, player, Plain, new Vec2(0, 4));
            world.Hurt(boss, player, 10, SkillTag.Cold);
            world.Hurt(boss, player, 10, SkillTag.Cold);
            Assert.AreEqual(2, boss.Afflictions.FrostStacks);
            Assert.IsFalse(boss.Afflictions.Slowed);
            world.Hurt(boss, player, 10, SkillTag.Cold);
            Assert.IsTrue(boss.Afflictions.Slowed);
            Assert.IsFalse(boss.Afflictions.Frozen, "a boss is never frozen");
            Assert.AreEqual(World.BossFrostShare, boss.Afflictions.SlowShare, 1e-5f);
            Assert.AreEqual(World.Ticks(World.BossFrostSeconds), boss.Afflictions.SlowTicks);
        }

        [Test]
        public void AbsoluteZeroSlowsABossPastItsGuard()
        {
            var world = Room(50);
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Classes.Shipped.Find("cryomancer"));
            var zero = Classes.Skill("absolute_zero");
            player.Experience = Leveling.TotalFor(zero.Level);
            Assert.IsTrue(world.LearnSkill(player.Id, zero));
            player.Mana = 1000;
            var boss = Awake(world, player, Plain, new Vec2(3, 0));
            Assert.IsTrue(world.SlowBoss(boss, 0.25f, 1));
            Assert.IsTrue(world.UseUltimate(player.Id, new Vec2(3, 0)));
            Assert.IsTrue(boss.Afflictions.Slowed);
            Assert.AreEqual(World.BossDeepColdShare, boss.Afflictions.SlowShare, 1e-5f);
            Assert.LessOrEqual(boss.Afflictions.SlowTicks, World.Ticks(World.BossSlowMostSeconds), "shorter than on other monsters");
        }

        [Test]
        public void TheCurrentChainHoldsABossAndTheLightChainSlowsIt()
        {
            var world = Room(50);
            var caller = Playing(world, "storm_caller", "current_chain");
            var boss = Awake(world, caller, Plain, new Vec2(3, 0));
            Use(world, caller, "current_chain", new Vec2(3, 0));
            Assert.IsTrue(boss.Afflictions.Held, "its wind-up is put off");
            Assert.AreEqual(World.Ticks(World.ChainBindBossSeconds), boss.Afflictions.HoldTicks);

            var other = Room(50);
            var priest = Playing(other, "priest", "light_chain");
            var held = Awake(other, priest, Plain, new Vec2(3, 0));
            Use(other, priest, "light_chain", new Vec2(3, 0));
            Assert.IsTrue(held.Afflictions.Slowed);
            Assert.AreEqual(World.Ticks(World.PriestBossSlowSeconds), held.Afflictions.SlowTicks);
        }

        // ---- 광전사의 피 ----

        [Test]
        public void BerserkersBloodAsksFullRageOfABerserkerAndLowHealthOfTheRest()
        {
            var effects = new GearEffects(new[] { GearEffect.Parse("berserk_blood:50/30") });
            Assert.AreEqual(1f, effects.DealtFactor(10, 100, false, false, false, false, rages: true, fullRage: false), 1e-5f, "a berserker low on health but not raging");
            Assert.AreEqual(1.3f, effects.DealtFactor(100, 100, false, false, false, false, rages: true, fullRage: true), 1e-5f, "a berserker at full rage");
            Assert.AreEqual(1.3f, effects.DealtFactor(40, 100, false, false, false, false), 1e-5f, "another class under half health");
            Assert.AreEqual(1f, effects.DealtFactor(60, 100, false, false, false, false), 1e-5f);
            Assert.AreEqual(0, effects.LowHealthMore, "not the plain low-health effect");
        }
    }
}

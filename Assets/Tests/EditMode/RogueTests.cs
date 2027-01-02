using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The rogue (W2, Docs/ClassW2/rogue.md): hiding that monsters do not see through and bosses pass over, a first blow
    // from hiding that is critical and harder, stabs in the back, poison and wounds that tick on, the forks and the two
    // ultimates.
    public class RogueTests
    {
        static readonly ClassDefinition Rogue = Classes.Shipped.Find("rogue");
        static readonly MonsterDefinition Dummy = Monsters.Dummy;
        static readonly Vec2 East = new Vec2(1, 0);
        static readonly Vec2 West = new Vec2(-1, 0);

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

        static Player With(World world, params string[] ids) => Armed(world, "copper_dagger", ids);

        static Player Armed(World world, string dagger, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing(dagger), Rogue);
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
            foreach (var other in Rogue.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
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

        // A sturdy dummy just east of the player, looking toward them (west) or away (east).
        static Enemy Ahead(World world, Player player, bool turned = false, float gap = 1.1f)
        {
            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * gap));
            dummy.Facing = turned ? East : West;
            return dummy;
        }

        static void Hide(Player player)
        {
            player.Rogue.HideTicks = World.Ticks(3);
            player.Concealed = true;
        }

        // What the skill's first use takes off a sturdy dummy, in a fresh world each time so the rolls are the same.
        static float FirstStrike(string id, bool hidden = false, bool behind = false, int fork = 0, bool marked = false)
        {
            var world = Room();
            var player = With(world, id, "death_mark");
            if (fork > 0) Fork(player, id, fork);
            var dummy = Ahead(world, player, behind);
            if (marked) Assert.IsTrue(Use(world, player, "death_mark"));
            if (hidden) Hide(player);
            float health = dummy.Health;
            Assert.IsTrue(Use(world, player, id));
            return health - dummy.Health;
        }

        [Test]
        public void TheSheetHasElevenSkillsAndTwoUltimatesAndStealth()
        {
            Assert.IsNotNull(Rogue);
            Assert.AreEqual("도적", Rogue.Name);
            Assert.AreEqual(ClassMechanics.Stealth, Rogue.Mechanic);
            var skills = Rogue.Skills.ToList();
            Assert.AreEqual(13, skills.Count);
            Assert.AreEqual(2, skills.Count(s => s.IsUltimate));
            Assert.AreEqual("vital_stab", skills[0].Id);
            Assert.IsTrue(Classes.Skill("evasion_mastery").IsPassive);
            Assert.AreEqual("dagger", Gear.Data.FindBase("copper_dagger")?.Kind?.Id);
        }

        [Test]
        public void MonstersDoNotNoticeTheHiddenAndChasersLoseThem()
        {
            var world = Room();
            var player = With(world, "stealth");
            var slime = world.SpawnEnemy(Monsters.Shipped.Find("slime"), player.Position + new Vec2(3, 0));
            Assert.IsTrue(Use(world, player, "stealth"));
            Assert.IsTrue(player.Concealed);
            Run(world, 1);
            Assert.AreNotEqual(player.Id, slime.TargetId, "hidden: not noticed");

            // Seen once the hiding is over.
            for (int i = 0; i < World.Ticks(10) && player.Concealed; i++) world.Step();
            Assert.IsFalse(player.Concealed);
            Run(world, 1);
            Assert.AreEqual(player.Id, slime.TargetId, "seen again");
            Assert.AreNotEqual(EnemyState.Idle, slime.State);

            // One chasing loses them.
            slime.Position = player.Position + new Vec2(3, 0);
            (slime.TargetId, slime.State) = (player.Id, EnemyState.Chase);
            Hide(player);
            Run(world, 0.2f);
            Assert.AreNotEqual(EnemyState.Chase, slime.State);
        }

        [Test]
        public void AHiddenBlowIsCriticalHarderAndEndsTheHidingWithStealthWaitingFromThen()
        {
            float open = FirstStrike("vital_stab");
            float hidden = FirstStrike("vital_stab", hidden: true);
            Assert.That(hidden / open, Is.GreaterThanOrEqualTo(1.5f * 0.99f), "+50%, and critical too");

            var world = Room();
            var player = With(world, "stealth", "vital_stab");
            var dummy = Ahead(world, player);
            Assert.IsTrue(Use(world, player, "stealth"));
            int slot = SlotOf(player, "stealth");
            Assert.IsTrue(player.HasBuff(slot));
            world.TakeEvents();
            Assert.IsTrue(Use(world, player, "vital_stab"));
            var hit = world.TakeEvents().First(e => e.Type == SimEventType.Hit && e.Target == dummy.Id);
            Assert.IsTrue(hit.Critical, "critical from hiding");
            Assert.IsTrue(player.Concealed, "until the tick is over");
            Run(world, 1 / 30f);
            Assert.IsFalse(player.Concealed);
            Assert.IsFalse(player.HasBuff(slot));
            Assert.AreEqual(player.CooldownFor(Classes.Skill("stealth")), player.CooldownTicks(slot), 1, "the wait from now");
        }

        [Test]
        public void StabsInTheBackStrikeHarderAndVitalStabDoubles()
        {
            float front = FirstStrike("vital_stab");
            Assert.AreEqual(2f, FirstStrike("vital_stab", behind: true) / front, 0.06f);
            Assert.AreEqual(2.6f * 0.65f, FirstStrike("vital_stab", behind: true, fork: 2) / front, 0.08f, "약점 노리기, whose blow is 35% less");
            Assert.AreEqual(2 * 0.5f, FirstStrike("vital_stab", fork: 1) / front, 0.25f, "연속 찌르기: two at −50%");
            Assert.AreEqual(1.3f, FirstStrike("rend", behind: true) / FirstStrike("rend"), 0.06f, "any other blow +30%");
        }

        [Test]
        public void AssassinateComesOnlyFromHidingAndKillsTheWeak()
        {
            var world = Room();
            var player = With(world, "assassinate");
            var dummy = Ahead(world, player);
            float mana = player.Mana = 1000;
            int slot = SlotOf(player, "assassinate");
            Assert.IsFalse(world.UseSkill(player.Id, slot, East), "not hidden");
            Assert.AreEqual(mana, player.Mana);
            Assert.AreEqual(0, player.CooldownTicks(slot));

            dummy.Health = dummy.MaxHealth * 0.3f;
            Hide(player);
            Assert.IsTrue(Use(world, player, "assassinate"));
            Assert.IsTrue(dummy.IsDead, "under 35%: dies outright");

            // A boss does not die outright.
            var boss = world.PlaceBoss(Bosses.Shipped.Bosses.First(), player.Position + East * 2, 9);
            boss.MaxHealth = boss.Health = 1e7f;
            for (int i = 0; i < World.Ticks(20) && (boss.State == BossState.Dormant || boss.State == BossState.Enter); i++) world.Step();
            boss.Position = player.Position + East * 2;
            boss.Health = boss.MaxHealth * 0.2f;
            player.Mana = 1000;
            for (int s = 0; s < player.Skills.Count; s++) player.SetCooldown(s, 0);
            player.Facing = East;
            Hide(player);
            Assert.IsTrue(Use(world, player, "assassinate"));
            Assert.IsTrue(boss.Health < boss.MaxHealth * 0.2f && !boss.IsDead || boss.Health <= 0, "struck");
        }

        [Test]
        public void PoisonCoatPoisonsWhatIsStruck()
        {
            var world = Room();
            var player = With(world, "poison_coat", "vital_stab");
            var dummy = Ahead(world, player);
            Assert.IsTrue(Use(world, player, "poison_coat"));
            float before = dummy.Health;
            Assert.IsTrue(Use(world, player, "vital_stab"));
            float hit = before - dummy.Health;
            float after = dummy.Health;
            Run(world, 3.2f);
            Assert.AreEqual(hit * 0.4f, after - dummy.Health, hit * 0.08f + 3, "40% over three seconds (each beat rounds)");
        }

        // 암습 on the weak with 독 바르기 (번지는 독): what spreads is a share of the health the execution took, not of the
        // blow that made sure of it, and it spreads from where the monster fell.
        [Test]
        public void AnExecutionSpreadsOnlyThePoisonOfTheHealthItTook()
        {
            var world = Room();
            var player = With(world, "poison_coat", "assassinate");
            Fork(player, "poison_coat", 2);
            Assert.IsTrue(player.Forked(Classes.Skill("poison_coat"), SkillForkRules.SpreadingVenom));
            var weak = Ahead(world, player);
            weak.MaxHealth = 1000;
            weak.Health = 300;
            var other = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 3.2f));
            Assert.IsTrue(Use(world, player, "poison_coat"));
            Hide(player);
            Assert.IsTrue(Use(world, player, "assassinate"));
            Assert.IsTrue(weak.IsDead, "under 35%: dies outright");
            float before = other.Health;
            Run(world, 4);
            Assert.That(before - other.Health, Is.InRange(1f, 300 * 0.4f + 5), "at most 40% of the 300 it had left");
        }

        [Test]
        public void RendWoundsAndTheWoundsStack()
        {
            var world = Room();
            // Bleeding takes whole numbers: a dagger that hits hard enough not to weigh the rounding.
            var player = Armed(world, "void_dagger", "rend");
            var dummy = Ahead(world, player);
            // What a wound takes goes by the hit that opened it, and hits differ (criticals): each second's bleeding is
            // looked at beside the last hit.
            float Hit()
            {
                float before = dummy.Health;
                Assert.IsTrue(Use(world, player, "rend"));
                return before - dummy.Health;
            }
            float hit = Hit();
            float after = dummy.Health;
            Run(world, 1);
            float once = (after - dummy.Health) / hit;
            Assert.Greater(once, 0, "bleeds");
            Hit();
            hit = Hit();
            after = dummy.Health;
            Run(world, 1);
            Assert.Greater((after - dummy.Health) / hit, once * 2.5f, "three wounds");
        }

        [Test]
        public void ShadowStepLandsBehindAndCostsNothingWithNoOneThere()
        {
            var world = Room();
            var player = With(world, "shadow_step");
            int slot = SlotOf(player, "shadow_step");
            Assert.IsTrue(Use(world, player, "shadow_step"));
            Assert.AreEqual(0, player.CooldownTicks(slot), "no one to step to");
            Assert.AreEqual(1000, player.Mana, 0.01f);

            var dummy = Sturdy(world.SpawnEnemy(Dummy, player.Position + East * 4));
            dummy.Facing = West;
            Assert.IsTrue(Use(world, player, "shadow_step"));
            Assert.Greater(player.Position.X, dummy.Position.X, "behind it");
            Assert.Less(player.Facing.X, 0, "looking at it");
            Assert.Greater(player.CooldownTicks(slot), 0);

            Fork(player, "shadow_step", 1);
            dummy.Facing = West;
            player.Position = dummy.Position + West * 3;
            Assert.IsTrue(Use(world, player, "shadow_step"));
            Assert.IsTrue(player.Concealed, "기습");
        }

        [Test]
        public void SmokeBombBlindsMonstersForAWhile()
        {
            var world = Room();
            var player = With(world, "smoke_bomb");
            var slime = world.SpawnEnemy(Monsters.Shipped.Find("slime"), player.Position + new Vec2(2, 0));
            (slime.TargetId, slime.State) = (player.Id, EnemyState.Chase);
            Assert.IsTrue(Use(world, player, "smoke_bomb"));
            Assert.AreEqual(EnemyState.Idle, slime.State);
            Run(world, 1.5f);
            Assert.AreNotEqual(EnemyState.Chase, slime.State, "blind");
            Run(world, 2.5f);
            Assert.AreEqual(player.Id, slime.TargetId, "sees again");

            // One mid-blow, beside the rogue, loses its mark too (the web check: the slimes that had come struck on).
            var striker = world.SpawnEnemy(Monsters.Shipped.Find("slime"), player.Position + new Vec2(0, 1));
            (striker.TargetId, striker.State) = (player.Id, EnemyState.Windup);
            Assert.IsTrue(Use(world, player, "smoke_bomb"));
            Assert.AreEqual(EnemyState.Idle, striker.State);
            Assert.AreEqual(0, striker.TargetId);
            Run(world, 1.5f);
            Assert.AreNotEqual(player.Id, striker.TargetId, "blind");

            // Mid-pounce too, and a slime the smoke kills leaves blind halves.
            var leaper = world.SpawnEnemy(Monsters.Shipped.Find("slime"), player.Position + new Vec2(-1, 0));
            (leaper.TargetId, leaper.State) = (player.Id, EnemyState.Charge);
            // Past the first zone a felled slime splits (World.MonsterDied): its halves come between ticks, blind too.
            var weak = world.SpawnEnemy(Monsters.Shipped.Find("slime"), player.Position + new Vec2(0, -1.5f));
            (weak.TargetId, weak.State, weak.Health, weak.ZoneLevels) = (player.Id, EnemyState.Windup, 1, 1);
            // At the very edge the blow reaches (the rogue's body counts), it is struck and blinded both.
            var slimeKind = Monsters.Shipped.Find("slime");
            var edge = world.SpawnEnemy(slimeKind, player.Position + new Vec2(3.5f + slimeKind.Radius + World.PlayerRadius - 0.05f, 0));
            (edge.TargetId, edge.State) = (player.Id, EnemyState.Windup);
            float edgeHealth = edge.Health;
            player.SetCooldown(SlotOf(player, "smoke_bomb"), 0);
            player.Mana = 100;
            Assert.IsTrue(Use(world, player, "smoke_bomb"));
            Assert.AreEqual(EnemyState.Idle, leaper.State);
            Assert.Less(edge.Health, edgeHealth, "edge struck");
            Assert.AreEqual(EnemyState.Idle, edge.State, "edge blind");
            Assert.IsTrue(weak.IsDead);
            Run(world, 0.2f);
            Assert.AreEqual(2, world.Enemies.Count(e => !e.IsDead && e.Small), "halves");
            Run(world, 1.3f);
            Assert.IsFalse(world.Enemies.Any(e => !e.IsDead && e.TargetId == player.Id && e.State != EnemyState.Idle), "none chase");
        }

        [Test]
        public void DeathMarkMakesEveryBlowHarderAndItsFallReadiesStealth()
        {
            float plain = FirstStrike("vital_stab");
            Assert.AreEqual(1.25f, FirstStrike("vital_stab", marked: true) / plain, 0.06f);

            var world = Room();
            var player = With(world, "death_mark", "stealth", "vital_stab");
            var dummy = Ahead(world, player);
            Assert.IsTrue(Use(world, player, "death_mark"));
            int stealth = SlotOf(player, "stealth");
            player.SetCooldown(stealth, 300);
            dummy.Health = 1;
            Assert.IsTrue(Use(world, player, "vital_stab"));
            Assert.IsTrue(dummy.IsDead);
            Run(world, 0.1f);
            Assert.AreEqual(0, player.CooldownTicks(stealth), "stealth ready at once");
        }

        [Test]
        public void EvasionMasteryHidesThroughARoll()
        {
            var world = Room();
            var player = With(world);
            Assert.Greater(player.RankOf(Classes.Skill("evasion_mastery")), 0);
            Assert.IsTrue(world.Roll(player.Id, East));
            Assert.IsTrue(player.Concealed);
            Run(world, 0.3f);
            Assert.IsTrue(player.Concealed);
            Run(world, 1.5f);
            Assert.IsFalse(player.Concealed);
        }

        [Test]
        public void ShadowExecutionStrikesTheWeakestSixTimesAndExecutes()
        {
            var world = Room();
            var player = With(world);
            var weak = world.SpawnEnemy(Dummy, player.Position + new Vec2(3, 0));
            weak.Health = weak.MaxHealth * 0.3f;
            var strong = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(-3, 0)));
            world.TakeEvents();
            Assert.IsTrue(Ultimate(world, player, "shadow_execution"));
            Assert.IsTrue(weak.IsDead, "the weakest first, executed");
            int hits = world.TakeEvents().Count(e => e.Type == SimEventType.Hit);
            for (int i = 0; i < World.Ticks(1.2f); i++)
            {
                world.Step();
                hits += world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Target == strong.Id);
            }
            Assert.AreEqual(6, hits, "six strikes");
        }

        [Test]
        public void SmokeStormHidesItsRogueThroughBlows()
        {
            var world = Room();
            var player = With(world, "vital_stab");
            var dummy = Ahead(world, player);
            Assert.IsTrue(Ultimate(world, player, "smoke_storm"));
            Assert.IsTrue(player.Concealed);
            float before = dummy.Health;
            Run(world, 1);
            Assert.Less(dummy.Health, before, "the storm cuts");
            Assert.IsTrue(Use(world, player, "vital_stab"));
            Run(world, 0.2f);
            Assert.IsTrue(player.Concealed, "still hidden in the storm");
            Run(world, 6);
            Assert.IsFalse(player.Concealed);
        }
    }
}

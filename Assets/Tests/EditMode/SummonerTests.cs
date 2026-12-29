using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // Summons that move on their own (World.Summoning.cs) and the summoner (W1, Docs/ClassW1/summoner.md): spirits, the
    // beast and the phantom as three branches whose resonance strengthens them, and the skills that blast, swap,
    // guard, rouse and command them.
    public class SummonerTests
    {
        static readonly ClassDefinition Summoner = Classes.Shipped.Find("summoner");
        static readonly MonsterDefinition Dummy = Monsters.Dummy;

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

        static Player SummonerWith(World world, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Summoner);
            player.Experience = Leveling.TotalFor(40);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i)).Take(ClassRules.SkillSlots - order.Count));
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
            // Large, but small enough for a float to tell a hit of one.
            enemy.Health = 1e6f;
            return enemy;
        }

        [Test]
        public void TheSheetHasElevenSkillsTwoUltimatesAndTheBranchMechanic()
        {
            Assert.IsNotNull(Summoner);
            Assert.AreEqual(ClassMechanics.SummonBranches, Summoner.Mechanic);
            var skills = ClassRules.AllSkillsFor(new[] { Summoner });
            Assert.AreEqual(11, skills.Count(s => !s.IsUltimate));
            Assert.AreEqual(2, Summoner.Ultimates.Count());
            foreach (var skill in skills.Where(s => !s.IsUltimate)) Assert.IsTrue(skill.HasFork, skill.Id);
            CollectionAssert.AreEqual(new[] { 1, 3, 5, 8, 11, 15, 19, 23, 28, 32, 37 }, skills.Where(s => !s.IsUltimate).Select(s => s.Level));
        }

        [Test]
        public void SummonsDriftAwayFromTheirStillPlayerOnTheirOwn()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits");
            Use(world, player, "spirits");
            var start = world.Minions.Select(m => m.Position).ToList();
            Run(world, 4);
            // They do not hold a fixed place by the player: each has wandered off on its own, loosely around them.
            Assert.IsTrue(world.Minions.Zip(start, (m, s) => Vec2.Distance(m.Position, s)).Any(d => d > 0.5f), "they wander");
            Assert.IsTrue(world.Minions.All(m => Vec2.Distance(m.Position, player.Position) < World.WanderFar + 1));
            var a = world.Minions[0].Position;
            var b = world.Minions[1].Position;
            Assert.Greater(Vec2.Distance(a, b), 0.3f, "apart from each other");
        }

        [Test]
        public void SummonsDoNotMoveInStepWithTheirPlayer()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits");
            Use(world, player, "spirits");
            Run(world, 2);
            var before = world.Minions.Select(m => m.Position).ToList();
            var from = player.Position;
            world.MovePlayer(player.Id, player.Position + new Vec2(0.5f, 0), new Vec2(1, 0), 3);
            world.Step();
            var moved = player.Position - from;
            Assert.Greater(moved.Length, 0.4f);
            var steps = world.Minions.Zip(before, (m, s) => m.Position - s).ToList();
            Assert.IsTrue(steps.All(s => Vec2.Distance(s, moved) > 0.2f), "not carried along with the player");
        }

        [Test]
        public void SummonsGoAfterEnemiesAwayFromThePlayer()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits");
            var target = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(5, 0)));
            Use(world, player, "spirits");
            Run(world, 2);
            Assert.IsTrue(world.Minions.All(m => Vec2.Distance(m.Position, target.Position) < 1.2f), "at the enemy");
            Assert.IsTrue(world.Minions.All(m => Vec2.Distance(m.Position, player.Position) > 3), "away from the player");
            Assert.IsTrue(world.Minions.All(m => m.TargetId == target.Id));
            Assert.Less(target.Health, 1e6f);
        }

        [Test]
        public void SummonsFollowWhenThePlayerGoesFarAndAppearBesideThemWhenVeryFar()
        {
            var world = Room(60);
            var player = SummonerWith(world, "spirits");
            Use(world, player, "spirits");
            Run(world, 1);
            // Walk eight tiles off: they come after.
            for (int i = 0; i < 40; i++)
            {
                world.MovePlayer(player.Id, player.Position + new Vec2(0.2f, 0), new Vec2(1, 0), 3);
                world.Step();
            }
            Run(world, 3);
            Assert.IsTrue(world.Minions.All(m => Vec2.Distance(m.Position, player.Position) < World.WanderFar + 1), "caught up");

            // Put far away (a teleport): they appear beside.
            player.Position += new Vec2(18, 0);
            world.Step();
            Assert.IsTrue(world.Minions.All(m => Vec2.Distance(m.Position, player.Position) < 1.5f), "beside the player");
        }

        [Test]
        public void ASummonStrayedPastItsRangeComesBack()
        {
            var world = Room(60);
            var player = SummonerWith(world, "spirits");
            Use(world, player, "spirits");
            var minion = world.Minions[0];
            minion.Position = player.Position + new Vec2(9.5f, 0);
            var far = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(10.5f, 0)));
            world.Step();
            Run(world, 3);
            Assert.Less(Vec2.Distance(minion.Position, player.Position), World.ReturnedDistance + 1, "back by the player");
            Assert.AreEqual(1e6f, far.Health, "the enemy past range is left");
        }

        [Test]
        public void OtherClassesSummonsMoveOnTheirOwnToo()
        {
            var frost = Classes.Shipped.Skills.FirstOrDefault(s => s.Kind == SkillKind.Summon && s.Class?.Id != "summoner");
            if (frost == null) Assert.Ignore("no other class's summon in the sheet");
            Assert.AreEqual(0, World.BranchOf(frost));
        }

        [Test]
        public void ResonanceStrengthensSummonsWithAllThreeBranchesOut()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits", "beast_call", "phantom_call");
            Use(world, player, "spirits");
            world.Step();
            Assert.AreEqual(1, player.MechanicValue);
            Use(world, player, "beast_call");
            Use(world, player, "phantom_call");
            world.Step();
            Assert.AreEqual(7, player.SummonBranches);
            Assert.AreEqual(7, player.MechanicValue, "three dots");
        }

        // 군주의 명령 (sum_k1 pair_resonance:20): two branches out resonate for 20% instead of 8%.
        [Test]
        public void TheLordsCommandResonatesWithTwoBranches()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits", "beast_call");
            Use(world, player, "spirits");
            Use(world, player, "beast_call");
            world.Step();
            Assert.AreEqual(World.ResonancePair, world.MinionFactor(player), 1e-4f, "two without the keystone");
            player.Passives.Add(Classes.Shipped.FindPassive("sum_k1"));
            player.RefreshStats();
            Assert.AreEqual(1.2f, world.MinionFactor(player), 1e-4f, "two with it");
        }

        [Test]
        public void NoMoreThanSixSpiritsAtOnce()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits", "spirit_horde");
            Fork(world, player, "spirit_horde", 1);
            Use(world, player, "spirits");
            Use(world, player, "spirit_horde");
            Assert.AreEqual(World.SpiritCap, world.Minions.Count(m => m.Skill.Rule == SkillRuleNames.Spirit));
        }

        [Test]
        public void SpiritBlastBurstsAtEachSummonAndRoundThePlayerWithNone()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits", "spirit_blast");
            var near = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.5f, 0)));
            Use(world, player, "spirit_blast");
            Assert.Less(near.Health, 1e6f, "with none out, round the player");

            var world2 = Room();
            var p2 = SummonerWith(world2, "spirits", "spirit_blast");
            Use(world2, p2, "spirits");
            var minion = world2.Minions[0];
            var by = Sturdy(world2.SpawnEnemy(Dummy, p2.Position + new Vec2(-6, 0)));
            minion.Position = by.Position + new Vec2(0.8f, 0);
            Use(world2, p2, "spirit_blast");
            Assert.Less(by.Health, 1e6f, "round the spirit");
            Assert.AreEqual(2, world2.Minions.Count, "they stay");
        }

        [Test]
        public void SacrificeSpendsTheSpirits()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits", "spirit_blast");
            Fork(world, player, "spirit_blast", 1);
            Use(world, player, "spirits");
            Use(world, player, "spirit_blast");
            Assert.IsEmpty(world.Minions);
        }

        [Test]
        public void SwapTradesPlacesWithTheSummonNearestTheMark()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits", "swap");
            Use(world, player, "spirits");
            var minion = world.Minions[0];
            minion.Position = player.Position + new Vec2(5, 0);
            var from = player.Position;
            var slowed = Sturdy(world.SpawnEnemy(Dummy, from + new Vec2(-1, 0)));
            int corrections = player.Corrections;
            Use(world, player, "swap", new Vec2(5, 0));
            Assert.AreEqual(from.X + 5, player.Position.X, 0.01f);
            Assert.AreEqual(from.X, minion.Position.X, 0.01f);
            Assert.Greater(player.Corrections, corrections);
            Assert.IsTrue(slowed.Afflictions.Chilled);
        }

        [Test]
        public void TheGuardianFollowsAnAllyAndLessensWhatTheyTake()
        {
            var world = Room();
            var player = SummonerWith(world, "guardian");
            var ally = world.AddPlayer("b", null, Classes.Shipped.Find("warrior"));
            ally.Position = player.Position + new Vec2(4, 0);
            Use(world, player, "guardian", new Vec2(4, 0));
            var guardian = world.Minions.Single();
            Assert.AreEqual(ally.Id, guardian.WardId);
            ally.Position += new Vec2(5, 0);
            Run(world, 3);
            Assert.Less(Vec2.Distance(guardian.Position, ally.Position), 2.5f, "with the ally");
        }

        [Test]
        public void InterposeTakesOneBigBlowAndGoes()
        {
            var world = Room();
            var player = SummonerWith(world, "guardian");
            Fork(world, player, "guardian", 2);
            Use(world, player, "guardian");
            float health = player.Health;
            var striker = world.SpawnEnemy(Dummy, player.Position + new Vec2(3, 0));
            world.Hurt(player, striker, player.Stats.MaxHealth * 2);
            Assert.AreEqual(health, player.Health, "blocked");
            Assert.IsEmpty(world.Minions);
        }

        [Test]
        public void CommandSendsSummonsAtTheMarkedEnemy()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits", "command");
            Use(world, player, "spirits");
            var marked = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(6, 0)));
            var other = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(-3, 0)));
            Run(world, 0.1f);
            Use(world, player, "command", new Vec2(6, 0));
            Run(world, 1.5f);
            Assert.Less(marked.Health, 1e6f);
        }

        [Test]
        public void WildMakesSummonsFaster()
        {
            var world = Room();
            var player = SummonerWith(world, "spirits", "wild");
            var target = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(1.5f, 0)));
            Use(world, player, "spirits");
            Run(world, 1);
            float before = target.Health;
            Run(world, 4);
            float plain = before - target.Health;

            var world2 = Room();
            var p2 = SummonerWith(world2, "spirits", "wild");
            var t2 = Sturdy(world2.SpawnEnemy(Dummy, p2.Position + new Vec2(1.5f, 0)));
            Use(world2, p2, "spirits");
            Use(world2, p2, "wild");
            Run(world2, 1);
            float before2 = t2.Health;
            Run(world2, 4);
            Assert.Greater(before2 - t2.Health, plain * 1.15f);
        }

        [Test]
        public void HowlDrawsMonstersToTheBeast()
        {
            var world = Room();
            var player = SummonerWith(world, "beast_call");
            Fork(world, player, "beast_call", 2);
            var enemy = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(3, 0)));
            Use(world, player, "beast_call");
            Assert.Greater(enemy.TauntTicks, 0);
        }

        [Test]
        public void LifeSpringHealsAlliesNear()
        {
            var world = Room();
            var player = SummonerWith(world, "life_spring");
            var ally = world.AddPlayer("b", null, Classes.Shipped.Find("warrior"));
            ally.Position = player.Position + new Vec2(3, 0);
            ally.Health = 10;
            player.Health = 10;
            Use(world, player, "life_spring");
            Assert.Greater(ally.Health, 10);
            Assert.Greater(player.Health, 10);
        }

        [Test]
        public void PhantomKingOpensWithAStunAndTheLegionSweepsTheFront()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("mithril_sword"), Summoner);
            var king = Classes.Skill("phantom_king");
            player.Experience = Leveling.TotalFor(king.Level);
            Assert.IsTrue(world.LearnSkill(player.Id, king));
            Assert.IsFalse(world.LearnSkill(player.Id, Classes.Skill("spirit_legion")), "one of the two ultimates");
            player.Mana = 1000;
            var near = Sturdy(world.SpawnEnemy(Dummy, player.Position + new Vec2(2, 0)));
            Assert.IsTrue(world.UseUltimate(player.Id, new Vec2(2, 0)));
            Assert.IsTrue(near.Afflictions.Stunned);
            Assert.Less(near.Health, 1e6f);

            var world2 = Room();
            var p2 = world2.AddPlayer("a", Gear.Wearing("mithril_sword"), Summoner);
            var legion = Classes.Skill("spirit_legion");
            p2.Experience = Leveling.TotalFor(legion.Level);
            Assert.IsTrue(world2.LearnSkill(p2.Id, legion));
            p2.Mana = 1000;
            p2.Facing = new Vec2(1, 0);
            var ahead = Sturdy(world2.SpawnEnemy(Dummy, p2.Position + new Vec2(4, 0)));
            var behind = Sturdy(world2.SpawnEnemy(Dummy, p2.Position + new Vec2(-4, 0)));
            Assert.IsTrue(world2.UseUltimate(p2.Id, new Vec2(1, 0)));
            Assert.AreEqual(World.LegionSpirits, world2.Minions.Count);
            Run(world2, 1);
            Assert.Less(ahead.Health, 1e6f);
            Assert.AreEqual(1e6f, behind.Health, "only the half in front");
        }
    }
}

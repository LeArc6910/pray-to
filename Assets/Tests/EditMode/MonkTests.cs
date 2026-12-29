using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The monk (W2b, Docs/ClassW2/monk.md): ki that fills from blows turned aside (the stances, the roll) and from
    // blows that land, skills that spend it, the taunt, the ultimates, and the gauntlet with its flurry.
    public class MonkTests
    {
        static readonly ClassDefinition Monk = Classes.Shipped.Find("monk");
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
            var player = world.AddPlayer("a", Gear.Wearing("copper_gauntlet"), Monk);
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
            foreach (var other in Monk.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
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
        static float FirstStrike(string id, int ki = 0, float gap = 1.1f)
        {
            var world = Room();
            var player = With(world, id);
            var dummy = Ahead(world, player, gap);
            player.MechanicValue = ki;
            float health = dummy.Health;
            Assert.IsTrue(Use(world, player, id));
            return health - dummy.Health;
        }

        [Test]
        public void TheSheetHasElevenSkillsAndTwoUltimatesAndKi()
        {
            Assert.IsNotNull(Monk);
            Assert.AreEqual("무도가", Monk.Name);
            Assert.AreEqual(ClassMechanics.Ki, Monk.Mechanic);
            Assert.AreEqual(ClassMechanics.KiMax, ClassMechanics.Find(ClassMechanics.Ki).Max);
            var skills = Monk.Skills.ToList();
            Assert.AreEqual(13, skills.Count, string.Join(",", skills.Select(s => s.Id)));
            Assert.AreEqual(2, skills.Count(s => s.IsUltimate));
            Assert.AreEqual("flurry_fist", skills[0].Id);
            foreach (var skill in skills.Where(s => !s.IsUltimate))
            {
                Assert.IsNotNull(skill.ForkA, skill.Id);
                Assert.IsNotNull(skill.ForkB, skill.Id);
            }
        }

        [Test]
        public void TheGauntletIsAQuickFistWithItsFlurry()
        {
            var gauntlet = Gear.Data.FindBase("copper_gauntlet");
            Assert.AreEqual("gauntlet", gauntlet.Kind.Id);
            Assert.AreEqual(SkillTag.Melee, gauntlet.Kind.Branch);
            Assert.Greater(gauntlet.Kind.Speed, Gear.Data.FindBase("copper_dagger").Kind.Speed, "quicker than the dagger");
            Assert.AreEqual(WeaponArtKind.Flurry, gauntlet.Kind.Art.Kind);
            Assert.AreEqual(5, gauntlet.Kind.Art.Count);

            var world = Room();
            var player = With(world);
            var dummy = Ahead(world, player);
            float health = dummy.Health;
            Assert.IsTrue(world.UseWeaponArt(player.Id, East));
            Assert.IsNotNull(player.Art);
            int blows = 0;
            for (int i = 0; i < World.Ticks(0.7f); i++)
            {
                world.Step();
                blows += world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Target == dummy.Id);
            }
            Assert.AreEqual(5, blows, "five blows");
            Assert.Greater(health - dummy.Health, 0);
            Assert.IsNull(player.Art, "over in half a second");
        }

        [Test]
        public void DeflectTurnsBlowsAsideAndFillsKiOnce()
        {
            var world = Room();
            var player = With(world, "deflect");
            float full = player.Health;
            Assert.IsTrue(Use(world, player, "deflect"));
            Assert.AreEqual(0, world.Hurt(player, 10));
            Assert.AreEqual(0, world.Hurt(player, 10));
            Assert.AreEqual(full, player.Health);
            Assert.AreEqual(World.DeflectGain, player.MechanicValue, "once a use");
            Run(world, player.DurationFor(Classes.Skill("deflect")) / (float)World.TicksPerSecond + 0.1f);
            Assert.AreEqual(10, world.Hurt(player, 10), "the stance is over");
        }

        [Test]
        public void LightBodyMakesDeflectReadyAgainWhenItTurnsABlow()
        {
            var world = Room();
            var player = With(world, "deflect");
            Fork(player, "deflect", 2);
            Assert.IsTrue(Use(world, player, "deflect"));
            int slot = SlotOf(player, "deflect");
            Assert.Greater(player.CooldownTicks(slot), 0);
            world.Hurt(player, 10);
            Assert.AreEqual(0, player.CooldownTicks(slot));
        }

        [Test]
        public void RedirectSendsTheBlowOnToAMonsterNear()
        {
            var world = Room();
            var player = With(world, "redirect");
            var dummy = Ahead(world, player);
            float health = dummy.Health;
            Assert.IsTrue(Use(world, player, "redirect"));
            Assert.AreEqual(0, world.Hurt(player, 10));
            Assert.Less(dummy.Health, health, "answered");
            Assert.AreEqual(World.RedirectGain, player.MechanicValue);
            float after = dummy.Health;
            world.Hurt(player, 10);
            Assert.AreEqual(after, dummy.Health, "one answer a use");
        }

        [Test]
        public void ARollThatTurnsABlowGivesKi()
        {
            var world = Room();
            var player = With(world);
            Assert.IsTrue(world.Roll(player.Id, East));
            world.Hurt(player, 10);
            world.Hurt(player, 10);
            Assert.AreEqual(World.RollGain, player.MechanicValue, "once a roll");
        }

        [Test]
        public void FlurryFistFillsKiWhenItLands()
        {
            var world = Room();
            var player = With(world, "flurry_fist");
            Assert.IsTrue(Use(world, player, "flurry_fist"));
            Assert.AreEqual(0, player.MechanicValue, "nothing struck");
            Ahead(world, player);
            Assert.IsTrue(Use(world, player, "flurry_fist"));
            Assert.AreEqual(World.FlurryGain, player.MechanicValue);
        }

        [Test]
        public void CollapseFistSpendsKiForAHarderBlow()
        {
            float plain = FirstStrike("collapse_fist");
            float full = FirstStrike("collapse_fist", World.CollapseKi);
            Assert.AreEqual(plain * (1 + World.CollapseKi * World.CollapseShare), full, 1.5f);

            var world = Room();
            var player = With(world, "collapse_fist");
            Ahead(world, player);
            player.MechanicValue = 8;
            Assert.IsTrue(Use(world, player, "collapse_fist"));
            Assert.AreEqual(8 - World.CollapseKi, player.MechanicValue, "at most five");
        }

        [Test]
        public void KiBurstSpendsItAll()
        {
            float plain = FirstStrike("ki_burst");
            float full = FirstStrike("ki_burst", ClassMechanics.KiMax);
            // Each blow rounds to a whole number: the plain one's half point grows with the share.
            float share = 1 + ClassMechanics.KiMax * World.BurstShare;
            Assert.AreEqual(plain * share, full, 0.5f * share + 0.5f);
        }

        [Test]
        public void BeckonDrawsMonstersLongerForTheKiItSpends()
        {
            var world = Room();
            var player = With(world, "beckon");
            var near = Ahead(world, player, 2);
            player.MechanicValue = 5;
            Assert.IsTrue(Use(world, player, "beckon"));
            Assert.AreEqual(5 - World.BeckonKi, player.MechanicValue);
            Assert.AreEqual(player.Id, near.TauntBy);
            Assert.AreEqual(player.DurationFor(Classes.Skill("beckon")) + World.BeckonKi * World.Ticks(1f), near.TauntTicks);
        }

        [Test]
        public void KiFallsWhenTheMonkStopsFighting()
        {
            var world = Room();
            var player = With(world);
            player.MechanicValue = 4;
            Run(world, ClassMechanics.KiFallSeconds + 1.5f);
            Assert.Less(player.MechanicValue, 4);
        }

        [Test]
        public void ShadowlessStepTurnsEveryBlowForItsTime()
        {
            var world = Room();
            var player = With(world);
            float full = player.Health;
            Assert.IsTrue(Ultimate(world, player, "shadowless_step"));
            Assert.AreEqual(0, world.Hurt(player, 50));
            Run(world, 2);
            Assert.AreEqual(0, world.Hurt(player, 50));
            Assert.AreEqual(full, player.Health);
            Run(world, 3.2f);
            Assert.AreEqual(50, world.Hurt(player, 50), "over after five seconds");
        }

        [Test]
        public void HundredFistsStrikesEveryTenthOfASecond()
        {
            var world = Room();
            var player = With(world);
            var dummy = Ahead(world, player);
            Assert.IsTrue(Ultimate(world, player, "hundred_fists"));
            int blows = 0;
            for (int i = 0; i < World.Ticks(4f); i++)
            {
                world.Step();
                blows += world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Target == dummy.Id);
            }
            // A blow every 0.1s for its time (2s, longer with the ranks).
            Assert.AreEqual(player.DurationFor(Classes.Skill("hundred_fists")) / World.Ticks(0.1f), blows);
            Assert.GreaterOrEqual(blows, 20);
        }

        [Test]
        public void DeathClearsKiAndTheStances()
        {
            var world = Room();
            var player = With(world, "deflect");
            player.MechanicValue = 6;
            var dummy = Ahead(world, player);
            Assert.IsTrue(Use(world, player, "deflect"));
            world.Hurt(player, dummy, 1e7f); // not a blow a stance turns aside
            Assert.IsTrue(player.IsDead);
            Assert.AreEqual(0, player.MechanicValue);
            Assert.AreEqual(0, player.Monk.DeflectTicks);
        }
    }
}

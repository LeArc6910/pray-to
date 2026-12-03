using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The chronomancer (W2b, Docs/ClassW2/chronomancer.md): sand that fills by itself and by striking and is spent on the
    // skills that bend time for allies; cooldowns shortened, players put back a few seconds, a blow seen coming, and
    // monsters slowed or stopped (bosses only slowed). The host remembers ten seconds of each player, unsaved.
    public class ChronomancerTests
    {
        static readonly ClassDefinition Chrono = Classes.Shipped.Find("chronomancer");
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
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
            var player = world.AddPlayer("a", Gear.Wearing("copper_orb"), Chrono);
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
            // Taught everything, 모래시계 too; the tests that count sand forget it.
            Forget(player, "hourglass");
            world.Step();
            return player;
        }

        static void Forget(Player player, string id)
        {
            player.SkillRanks.Remove(Classes.Skill(id));
            player.RefreshStats();
        }

        static int SlotOf(Player player, string id) => player.Skills.ToList().FindIndex(s => s.Id == id);

        static bool Use(World world, Player player, string id, Vec2? aim = null, bool sand = true)
        {
            int slot = SlotOf(player, id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            if (sand) player.MechanicValue = ClassMechanics.SandMax;
            return world.UseSkill(player.Id, slot, aim ?? East * 3);
        }

        static Enemy Sturdy(World world, Vec2 at)
        {
            var dummy = world.SpawnEnemy(Dummy, at);
            dummy.Health = 1e6f;
            return dummy;
        }

        static Player Ally(World world, Vec2 at)
        {
            var ally = world.AddPlayer("b", null, Warrior);
            ally.Position = at;
            return ally;
        }

        static int Ticks(Player player, string id) => player.DurationFor(Classes.Skill(id));
        static float Seconds(Player player, string id) => Ticks(player, id) / (float)World.TicksPerSecond;

        static bool Ultimate(World world, Player player, string id)
        {
            var skill = Classes.Skill(id);
            foreach (var other in Chrono.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
            player.SkillRanks[skill] = 1;
            player.RefreshStats();
            player.UltimateCooldown = 0;
            player.Mana = 1000;
            Assert.AreSame(skill, player.Ultimate);
            return world.UseUltimate(player.Id, East);
        }

        [Test]
        public void TheSheetHasTheSkillsAndTwoUltimatesAndTheSand()
        {
            Assert.IsNotNull(Chrono);
            Assert.AreEqual("시간술사", Chrono.Name);
            Assert.AreEqual(ClassMechanics.Sand, Chrono.Mechanic);
            Assert.AreEqual(13, Chrono.Skills.Count);
            Assert.AreEqual(2, Chrono.Skills.Count(s => s.IsUltimate));
            Assert.IsTrue(Chrono.Skills.Single(s => s.Id == "hourglass").IsPassive);
            Assert.AreEqual("orb", Gear.Data.FindBase("copper_orb").Kind.Id);
            Assert.AreEqual(SkillKind.Projectile, Chrono.Skills.Single(s => s.Id == "time_bolt").Kind);
        }

        [Test]
        public void SandStartsAtHalfAndFillsThreeASecond()
        {
            var world = Room();
            var chrono = With(world);
            Assert.AreEqual(World.SandStart, chrono.MechanicValue);
            Run(world, 10);
            Assert.That(chrono.MechanicValue, Is.InRange(World.SandStart + 29, World.SandStart + 31));
            Run(world, 60);
            Assert.AreEqual(ClassMechanics.SandMax, chrono.MechanicValue, "no more than the most");
        }

        [Test]
        public void ASkillWithoutSandEnoughIsNotUsedAndCostsNothing()
        {
            var world = Room();
            var chrono = With(world, "rewind");
            chrono.MechanicValue = 20;
            int slot = SlotOf(chrono, "rewind");
            chrono.Mana = 100;
            Assert.IsFalse(world.UseSkill(chrono.Id, slot, East));
            Assert.AreEqual(100, chrono.Mana);
            Assert.AreEqual(20, chrono.MechanicValue);
            Assert.AreEqual(0, chrono.CooldownTicks(slot));
            chrono.MechanicValue = 40;
            Assert.IsTrue(world.UseSkill(chrono.Id, slot, East));
            Assert.AreEqual(5, chrono.MechanicValue, "rewind spends 35");
        }

        [Test]
        public void TheHourglassFillsFasterAndCostsLess()
        {
            var world = Room();
            var chrono = With(world, "rewind");
            chrono.SkillRanks[Classes.Skill("hourglass")] = 1;
            chrono.RefreshStats();
            chrono.MechanicValue = 0;
            Run(world, 10);
            Assert.That(chrono.MechanicValue, Is.InRange(44, 46));
            chrono.MechanicValue = 28;
            int slot = SlotOf(chrono, "rewind");
            Assert.IsTrue(world.UseSkill(chrono.Id, slot, East), "35 × 0.8 = 28");
            Assert.AreEqual(0, chrono.MechanicValue);
        }

        [Test]
        public void ATimeBoltSlowsWhatItStrikesAndStrikingFillsSand()
        {
            var world = Room();
            var chrono = With(world, "time_bolt");
            Sturdy(world, chrono.Position + East * 3);
            chrono.MechanicValue = 0;
            Use(world, chrono, "time_bolt", sand: false);
            for (int i = 0; i < World.Ticks(1) && world.TimeSlowed == 0; i++) world.Step();
            Assert.AreEqual(1, world.TimeSlowed);
            Assert.That(chrono.MechanicValue, Is.GreaterThanOrEqualTo(World.SandPerStrike));
            Run(world, 3);
            Assert.AreEqual(0, world.TimeSlowed, "two seconds");
        }

        [Test]
        public void HasteShortensAnAllysCooldowns()
        {
            var world = Room();
            var chrono = With(world, "haste");
            var ally = Ally(world, chrono.Position + East * 3);
            ally.SetCooldown(0, World.Ticks(10));
            Use(world, chrono, "haste", East * 3);
            Assert.That(ally.CooldownTicks(0), Is.EqualTo(World.Ticks(7)).Within(1));
        }

        [Test]
        public void RewindPutsHealthAndPlaceBackButNeverLower()
        {
            var world = Room();
            var chrono = With(world, "rewind");
            var ally = Ally(world, chrono.Position + East * 2);
            Run(world, 4);
            var then = ally.Position;
            float full = ally.Health;
            ally.Position = then + new Vec2(0, 3);
            world.Hurt(ally, full / 2);
            Run(world, 1);
            Use(world, chrono, "rewind", ally.Position - chrono.Position);
            Assert.AreEqual(full, ally.Health, 0.5f);
            Assert.That(Vec2.Distance(ally.Position, then), Is.LessThan(0.01f));

            // Hurt three seconds ago and whole now: nothing taken.
            world.Hurt(ally, full / 2);
            Run(world, 0.6f);
            ally.Position = then;
            HealTo(ally, full);
            Run(world, 3);
            Use(world, chrono, "rewind", ally.Position - chrono.Position);
            Assert.AreEqual(full, ally.Health, 0.5f);
        }

        static void HealTo(Player player, float health) => player.Health = health;

        [Test]
        public void RewindDoesNotPutThroughAWall()
        {
            var world = Room();
            var chrono = With(world, "rewind");
            Run(world, 4);
            // Ten tiles away now: too far to put back.
            var far = chrono.Position + new Vec2(0, 10);
            chrono.Position = far;
            Use(world, chrono, "rewind", Vec2.Zero);
            Assert.AreEqual(far, chrono.Position);
        }

        [Test]
        public void TheMemoryIsTenSecondsAndGoneOnFalling()
        {
            var world = Room();
            var chrono = With(world);
            Run(world, 30);
            Assert.That(chrono.Chrono.Memory.Count, Is.LessThanOrEqualTo(21));
            Assert.That(chrono.Chrono.Memory.First().Tick, Is.GreaterThanOrEqualTo(world.Tick - World.Ticks(10.5f)));
            world.Hurt(chrono, chrono.Health + 1000);
            world.Step();
            Assert.AreEqual(0, chrono.Chrono.Memory.Count);
        }

        [Test]
        public void NoOneIsRememberedWithoutAChronomancer()
        {
            var world = Room();
            var warrior = world.AddPlayer("a", null, Warrior);
            Run(world, 3);
            Assert.AreEqual(0, warrior.Chrono.Memory.Count);
        }

        [Test]
        public void ASlowFieldSlowsMonstersInIt()
        {
            var world = Room();
            var chrono = With(world, "slow_field");
            Sturdy(world, chrono.Position + East * 3);
            Use(world, chrono, "slow_field", East * 3);
            Assert.AreEqual(1, world.TimeFields);
            world.Step();
            Assert.AreEqual(1, world.TimeSlowed);
            Run(world, Seconds(chrono, "slow_field") + 1);
            Assert.AreEqual(0, world.TimeFields);
            Assert.AreEqual(0, world.TimeSlowed);
        }

        [Test]
        public void StasisAndTimeStopHoldMonstersAndBlowsDoNotWakeThem()
        {
            var world = Room();
            var chrono = With(world, "stasis", "time_bolt");
            var dummy = Sturdy(world, chrono.Position + East * 2);
            Use(world, chrono, "stasis");
            Assert.AreEqual(Ticks(chrono, "stasis"), dummy.Afflictions.StunTicks);
            Use(world, chrono, "time_bolt");
            Run(world, 0.5f);
            Assert.That(dummy.Afflictions.StunTicks, Is.GreaterThan(0), "still held");
            Run(world, Seconds(chrono, "stasis"));
            Assert.AreEqual(0, dummy.Afflictions.StunTicks);

            Assert.IsTrue(Ultimate(world, chrono, "time_stop"));
            Assert.AreEqual(Ticks(chrono, "time_stop"), dummy.Afflictions.StunTicks);
        }

        [Test]
        public void AnAfterimageStrikesEachBlowAgain()
        {
            static int Hits(bool image)
            {
                var world = Room();
                var chrono = With(world, "afterimage", "aging");
                var dummy = Sturdy(world, chrono.Position + East * 3);
                if (image) Use(world, chrono, "afterimage");
                world.TakeEvents();
                Use(world, chrono, "aging", East * 3);
                return world.TakeEvents().Count(e => e.Type == SimEventType.Hit && e.Target == dummy.Id);
            }
            Assert.AreEqual(1, Hits(false));
            Assert.AreEqual(2, Hits(true));
        }

        [Test]
        public void TimeLeapMovesAndShortensTheLongestCooldown()
        {
            var world = Room();
            var chrono = With(world, "time_leap", "stasis", "aging");
            var start = chrono.Position;
            chrono.SetCooldown(SlotOf(chrono, "stasis"), World.Ticks(15));
            chrono.SetCooldown(SlotOf(chrono, "aging"), World.Ticks(5));
            chrono.MechanicValue = ClassMechanics.SandMax;
            chrono.Mana = 1000;
            Assert.IsTrue(world.UseSkill(chrono.Id, SlotOf(chrono, "time_leap"), East));
            Assert.AreEqual(5, Vec2.Distance(start, chrono.Position), 0.3f);
            Assert.AreEqual(World.Ticks(11), chrono.CooldownTicks(SlotOf(chrono, "stasis")), 1);
            Assert.AreEqual(World.Ticks(5), chrono.CooldownTicks(SlotOf(chrono, "aging")), 1);
            // Shown only (World.Shown.cs): the path it leapt, from where it stood to where it landed, over for a moment.
            var trail = world.Shown().Single(m => m.Kind == ShownKind.TimeTrail);
            Assert.AreEqual(chrono.Id, trail.Subject);
            Assert.AreEqual(0, Vec2.Distance(start, trail.At), 1e-3f);
            Assert.AreEqual(0, Vec2.Distance(chrono.Position, trail.To), 1e-3f);
            Run(world, World.TrailSeconds + 0.1f);
            Assert.IsFalse(world.Shown().Any(m => m.Kind == ShownKind.TimeTrail), "the trail is gone once over");
        }

        [Test]
        public void ForesightLetsOneBlowPass()
        {
            var world = Room();
            var chrono = With(world, "premonition");
            var ally = Ally(world, chrono.Position + East * 3);
            Use(world, chrono, "premonition", East * 3);
            world.TakeEvents();
            Assert.AreEqual(0, world.Hurt(ally, 10));
            Assert.AreEqual(1, world.TakeEvents().Count(e => e.Type == SimEventType.Dodged && e.Target == ally.Id));
            Assert.AreEqual(10, world.Hurt(ally, 10), "only one");
        }

        [Test]
        public void AgingStrikesAndSlowsLong()
        {
            var world = Room();
            var chrono = With(world, "aging");
            var dummy = Sturdy(world, chrono.Position + East * 3);
            float before = dummy.Health;
            Use(world, chrono, "aging", East * 3);
            Assert.That(dummy.Health, Is.LessThan(before));
            Assert.AreEqual(1, world.TimeSlowed);
            Run(world, Seconds(chrono, "aging") - 1);
            Assert.AreEqual(1, world.TimeSlowed, "eight seconds or more");
            Run(world, 1.5f);
            Assert.AreEqual(0, world.TimeSlowed);
        }

        [Test]
        public void AHasteFieldRunsCooldownsFaster()
        {
            var world = Room();
            var chrono = With(world, "haste_field");
            var ally = Ally(world, chrono.Position + East * 2);
            Use(world, chrono, "haste_field");
            ally.SetCooldown(0, World.Ticks(10));
            Run(world, 4);
            Assert.That(ally.CooldownTicks(0), Is.EqualTo(World.Ticks(4)).Within(2));
        }

        [Test]
        public void RegressionPutsTheTeamBackToTheBestOfTenSecondsAgo()
        {
            var world = Room();
            var chrono = With(world);
            var ally = Ally(world, chrono.Position + East * 20);
            Run(world, 11);
            float full = ally.Health;
            world.Hurt(ally, full / 2);
            ally.SetCooldown(0, World.Ticks(10));
            chrono.MechanicValue = 0;
            Assert.IsTrue(Ultimate(world, chrono, "regression"));
            Assert.AreEqual(full, ally.Health, 0.5f);
            Assert.That(ally.CooldownTicks(0), Is.EqualTo(World.Ticks(5)).Within(1));
        }

        [Test]
        public void TheSameTicksGiveTheSameSand()
        {
            int Sand()
            {
                var world = Room();
                var chrono = With(world, "time_bolt");
                Sturdy(world, chrono.Position + East * 3);
                for (int i = 0; i < 5; i++)
                {
                    Use(world, chrono, "time_bolt", sand: false);
                    Run(world, 1);
                }
                return chrono.MechanicValue;
            }
            Assert.AreEqual(Sand(), Sand());
        }
    }
}

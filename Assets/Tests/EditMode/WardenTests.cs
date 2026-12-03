using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The warden (W2b, Docs/ClassW2/warden.md): ward put into signs, walls and circles that hold off blows, bodies and
    // shots, and comes back when taken back before it breaks; a boss's ground goes past them, the sanctuary's first
    // moment not.
    public class WardenTests
    {
        static readonly ClassDefinition Warden = Classes.Shipped.Find("warden");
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
            var player = world.AddPlayer("a", Gear.Wearing("copper_staff"), Warden);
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
            // Taught everything, 이중 결계 too; the tests that want two at most forget it.
            Forget(player, "dual_ward");
            world.Step();
            return player;
        }

        static void Forget(Player player, string id)
        {
            player.SkillRanks.Remove(Classes.Skill(id));
            player.RefreshStats();
        }

        static int SlotOf(Player player, string id) => player.Skills.ToList().FindIndex(s => s.Id == id);

        static bool Use(World world, Player player, string id, Vec2? aim = null)
        {
            int slot = SlotOf(player, id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            return world.UseSkill(player.Id, slot, aim ?? East * 3);
        }

        static Enemy Sturdy(World world, Vec2 at)
        {
            var dummy = world.SpawnEnemy(Dummy, at);
            dummy.Health = 1e6f;
            return dummy;
        }

        [Test]
        public void TheSheetHasTheSkillsAndTwoUltimatesAndWard()
        {
            Assert.IsNotNull(Warden);
            Assert.AreEqual("결계술사", Warden.Name);
            Assert.AreEqual(ClassMechanics.Ward, Warden.Mechanic);
            Assert.AreEqual(13, Warden.Skills.Count);
            Assert.AreEqual(2, Warden.Skills.Count(s => s.IsUltimate));
            Assert.IsTrue(Warden.Skills.Single(s => s.Id == "dual_ward").IsPassive);
        }

        [Test]
        public void WardStartsFullAWardTakesItAndItComesBackWhenTheWardRunsOut()
        {
            var world = Room();
            var player = With(world, "protect_sign");
            Assert.AreEqual(ClassMechanics.WardMax, player.MechanicValue);
            Assert.IsTrue(Use(world, player, "protect_sign"));
            Assert.AreEqual(ClassMechanics.WardMax - World.SignWard, player.MechanicValue);
            var ward = world.Wards.Single();
            Assert.AreEqual(WardKind.Sign, ward.Kind);
            Assert.AreEqual(player.Id, ward.Bearer, "with no ally near, the warden bears it");
            Assert.That(ward.MaxHealth, Is.EqualTo(World.SignWard * player.Stats.MaxHealth * World.WardHealthShare).Within(0.01f));
            // Nothing fills while a ward stands.
            Run(world, 1);
            Assert.AreEqual(ClassMechanics.WardMax - World.SignWard, player.MechanicValue);
            Run(world, ward.Duration / (float)World.TicksPerSecond + 0.1f);
            Assert.AreEqual(0, world.Wards.Count);
            Assert.AreEqual(ClassMechanics.WardMax, player.MechanicValue, "a whole ward comes back whole");
        }

        [Test]
        public void WardFillsSlowlyWithNoneStanding()
        {
            var world = Room();
            var player = With(world);
            player.MechanicValue = 40;
            Run(world, 2);
            Assert.That(player.MechanicValue, Is.InRange(47, 48), "one a quarter second");
        }

        [Test]
        public void ABrokenWardGivesNothingBackAndASignTakesTheBlow()
        {
            var world = Room();
            var player = With(world, "protect_sign");
            var monster = Sturdy(world, player.Position + East * 5);
            Assert.IsTrue(Use(world, player, "protect_sign"));
            var ward = world.Wards.Single();
            float health = player.Health;
            int small = world.Hurt(player, monster, 5);
            Assert.AreEqual(0, small, "the sign took it all");
            Assert.AreEqual(health, player.Health);
            Assert.Less(ward.Health, ward.MaxHealth);
            ward.Health = 1;
            world.Hurt(player, monster, 5);
            Assert.AreEqual(0, world.Wards.Count, "broken");
            Run(world, 0.1f);
            Assert.AreEqual(ClassMechanics.WardMax - World.SignWard, player.MechanicValue, "nothing came back");
        }

        [Test]
        public void TwoWardsStandAtMostAndTheOldestComesBackAndADualWardMakesItThree()
        {
            var world = Room();
            var player = With(world, "protect_sign", "seal_circle");
            Assert.IsTrue(Use(world, player, "protect_sign"));
            Assert.IsTrue(Use(world, player, "seal_circle"));
            var first = world.Wards.First();
            Assert.IsTrue(Use(world, player, "protect_sign"));
            Assert.AreEqual(World.MostWards, world.Wards.Count);
            Assert.IsFalse(world.Wards.Contains(first), "the oldest went back");
            Assert.AreEqual(ClassMechanics.WardMax - World.SealWard - World.SignWard, player.MechanicValue);

            var other = Room();
            var dual = With(other, "protect_sign", "seal_circle");
            dual.SkillRanks[Classes.Skill("dual_ward")] = 1;
            dual.RefreshStats();
            Assert.AreEqual(3, World.MostWardsOf(dual));
            Assert.IsTrue(Use(other, dual, "protect_sign"));
            Assert.IsTrue(Use(other, dual, "seal_circle"));
            Assert.IsTrue(Use(other, dual, "seal_circle"));
            Assert.AreEqual(3, other.Wards.Count);
        }

        [Test]
        public void WithNoWardARaisingSkillFailsAndCostsNothing()
        {
            var world = Room();
            var player = With(world, "protect_sign", "ward_bolt");
            player.MechanicValue = 0;
            int slot = SlotOf(player, "protect_sign");
            player.Mana = 50;
            Assert.IsFalse(world.UseSkill(player.Id, slot, East));
            Assert.AreEqual(50, player.Mana);
            Assert.AreEqual(0, world.Wards.Count);
            Assert.IsTrue(Use(world, player, "ward_bolt"), "the bolt wants no ward");
        }

        [Test]
        public void AWallKeepsMonstersOutAndStopsTheirShots()
        {
            var world = Room();
            var player = With(world, "raise_barrier");
            Assert.IsTrue(Use(world, player, "raise_barrier", East * 3));
            var wall = world.Wards.Single();
            Assert.AreEqual(WardKind.Wall, wall.Kind);
            Assert.That((wall.End - wall.At).Length, Is.EqualTo(World.BarrierLength).Within(0.01f));
            var middle = (wall.At + wall.End) * 0.5f;
            Assert.That(middle.X, Is.EqualTo(player.Position.X + 3).Within(0.01f));

            // A body in the wall is put out of it.
            var monster = Sturdy(world, middle + East * 0.1f);
            Run(world, 0.1f);
            Assert.That(Combat.DistanceToSegment(monster.Position, wall.At, wall.End),
                Is.GreaterThanOrEqualTo(World.WallThickness / 2 + Dummy.Radius - 0.01f));

            // A shot from beyond it stops there; the wall takes it, the warden nothing.
            float health = player.Health, wallHealth = wall.Health;
            var shot = world.ShootFor(monster.Id, middle + East * 1.5f, East * -8, 5);
            Run(world, 1);
            Assert.IsFalse(world.Projectiles.Contains(shot));
            Assert.AreEqual(health, player.Health);
            Assert.Less(wall.Health, wallHealth);
        }

        [Test]
        public void TheVeilSendsAShotBackAtItsShooter()
        {
            var world = Room();
            var player = With(world, "reflect_veil");
            var monster = Sturdy(world, player.Position + East * 6);
            Assert.IsTrue(Use(world, player, "reflect_veil"));
            float health = player.Health, its = monster.Health;
            world.ShootFor(monster.Id, player.Position + East * 4, East * -8, 20);
            Run(world, 1);
            Assert.AreEqual(health, player.Health);
            Assert.Less(monster.Health, its, "it went back");
        }

        [Test]
        public void TheSealHoldsMonstersInItsCircle()
        {
            var world = Room();
            var player = With(world, "seal_circle");
            var monster = Sturdy(world, player.Position + East * 3);
            Assert.IsTrue(Use(world, player, "seal_circle", East * 3));
            Run(world, 0.1f);
            Assert.Greater(monster.Afflictions.StunTicks, 0);
        }

        [Test]
        public void ABossGroundGoesPastTheWardsButNotTheSanctuarysFirstMoment()
        {
            var world = Room();
            var player = With(world, "protect_sign");
            Assert.IsTrue(Use(world, player, "protect_sign"));
            var sign = world.Wards.Single();
            float health = player.Health;
            Assert.Greater(world.HurtByGround(player, 10), 0, "the ground goes past the sign");
            Assert.AreEqual(sign.MaxHealth, sign.Health);
            Assert.Less(player.Health, health);

            var other = Room();
            var warden = With(other);
            foreach (var ultimate in Warden.Skills.Where(u => u.IsUltimate)) warden.SkillRanks.Remove(ultimate);
            warden.SkillRanks[Classes.Skill("sanctuary")] = 1;
            warden.RefreshStats();
            warden.UltimateCooldown = 0;
            warden.Mana = 1000;
            Assert.IsTrue(other.UseUltimate(warden.Id, East));
            Assert.AreEqual(WardKind.Sanctuary, other.Wards.Single().Kind);
            Assert.AreEqual(0, other.HurtByGround(warden, 10), "nothing reaches into the sanctuary at first");
            Run(other, 3);
            Assert.Greater(other.HurtByGround(warden, 10), 0, "after its first moment the ground comes back");
        }

        [Test]
        public void ASignOnAnAllyFollowsThemAndTheLateJoinerSeesTheWardsOverTheWire()
        {
            var host = new WorldHost(11, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped);
            var warden = With(host.World, "protect_sign", "raise_barrier");
            Assert.IsTrue(Use(host.World, warden, "raise_barrier", East * 3));
            Assert.IsTrue(Use(host.World, warden, "protect_sign"));
            var wall = host.World.Wards.Single(w => w.Kind == WardKind.Wall);

            var client = new WorldClient("key", "앨리스", Monsters.Shipped, Bosses.Staged, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = Tales.Shipped };
            host.Receive(1, client.JoinMessage());
            for (int i = 0; i < World.Ticks(0.3f); i++)
            {
                host.Tick();
                foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
            }
            client.AdvanceRenderClock(1);
            var seen = client.Wards();
            Assert.AreEqual(2, seen.Count);
            var seenWall = seen.Single(w => w.Kind == WardKind.Wall);
            Assert.AreEqual(warden.Id, seenWall.Owner);
            Assert.That(Vec2.Distance(seenWall.At, wall.At), Is.LessThan(0.05f));
            Assert.That(Vec2.Distance(seenWall.End, wall.End), Is.LessThan(0.05f));
            var seenSign = seen.Single(w => w.Kind == WardKind.Sign);
            Assert.AreEqual(warden.Id, seenSign.Bearer);
            Assert.AreEqual(100, seenSign.Health);
        }
    }
}

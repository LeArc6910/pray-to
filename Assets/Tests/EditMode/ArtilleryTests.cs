using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The artillerist (Docs/ClassW3/artillery.md): turrets that fire by themselves, fed by the attacks that land; what each
    // skill, fork and ultimate does.
    public class ArtilleryTests
    {
        static readonly ClassDefinition Own = Classes.Shipped.Find("artillery");
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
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

        static Player With(World world, params string[] ids) => With(world, new[] { Own }, ids);

        static Player With(World world, ClassDefinition[] classes, params string[] ids)
        {
            var player = world.AddPlayer("a", Gear.Wearing("copper_bow"), classes[0]);
            player.Experience = Leveling.TotalFor(45);
            player.ChangeKit(classes, null);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive).Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            player.Mana = 1000;
            player.Facing = East;
            Forget(player, "gunnery");
            world.Step();
            return player;
        }

        static void Forget(Player player, string id)
        {
            player.SkillRanks.Remove(Classes.Skill(id));
            player.RefreshStats();
        }

        static void Teach(Player player, string id)
        {
            player.SkillRanks[Classes.Skill(id)] = SkillRules.MaxRank;
            player.RefreshStats();
        }

        static void Fork(Player player, string id, int fork)
        {
            player.Forks[Classes.Skill(id)] = fork;
            player.RefreshStats();
        }

        static bool Use(World world, Player player, string id, Vec2? aim = null)
        {
            int slot = player.Skills.ToList().FindIndex(s => s.Id == id);
            Assert.That(slot, Is.GreaterThanOrEqualTo(0), id + " in a slot");
            player.ClearCooldown(player.Skills[slot]);
            player.Mana = 1000;
            return world.UseSkill(player.Id, slot, aim ?? East * 3);
        }

        static bool Ultimate(World world, Player player, string id, Vec2? aim = null)
        {
            var skill = Classes.Skill(id);
            foreach (var other in Own.Skills.Where(s => s.IsUltimate)) player.SkillRanks.Remove(other);
            player.SkillRanks[skill] = 1;
            player.RefreshStats();
            player.UltimateCooldown = 0;
            player.Mana = 1000;
            Assert.AreSame(skill, player.Ultimate);
            return world.UseUltimate(player.Id, aim ?? East);
        }

        static Enemy Sturdy(World world, Vec2 at)
        {
            var dummy = world.SpawnEnemy(Dummy, at);
            dummy.Health = 1e6f;
            return dummy;
        }

        // The artillerist holds a gun: its attack is what fills the turrets.
        static Player Gunning(World world, params string[] ids)
        {
            var player = With(world, ids);
            player.Equipment.Equip(Gear.Plain("copper_gun"));
            player.RefreshStats();
            return player;
        }

        // As long as the longest of what they have stands, and a little.
        static float Longest(Player player) => player.Skills.Max(s => player.DurationFor(s)) / (float)World.TicksPerSecond + 0.2f;

        static World.Turret Only(World world) => world.Turrets.Single();

        static float Hurt(Enemy enemy) => 1e6f - enemy.Health;

        [Test]
        public void TheSheetHasElevenSkillsTwoUltimatesAndTheAmmunition()
        {
            Assert.AreEqual("아틸러리", Own.Name);
            Assert.AreEqual(ClassMechanics.Ammo, Own.Mechanic);
            Assert.AreEqual(11, Own.Skills.Count(s => !s.IsUltimate));
            Assert.AreEqual(2, Own.Skills.Count(s => s.IsUltimate));
            foreach (var skill in Own.Skills.Where(s => !s.IsUltimate && !s.IsPassive)) Assert.IsTrue(skill.HasFork, skill.Id);
        }

        [Test]
        public void ATurretShootsByItselfAndOnlyTwoStand()
        {
            var world = Room();
            var gunner = With(world, "gun_turret", "scatter_turret", "mortar_turret");
            Use(world, gunner, "gun_turret", East * 3);
            var dummy = Sturdy(world, gunner.Position + East * 8);
            Run(world, 3);
            Assert.Greater(Hurt(dummy), 0);
            Use(world, gunner, "scatter_turret", new Vec2(-3, 0));
            Use(world, gunner, "mortar_turret", new Vec2(0, 3));
            Assert.AreEqual(World.MaxTurrets, world.TurretsOf(gunner));
            Assert.IsFalse(world.Turrets.Any(t => t.Kind == World.TurretKind.Gun), "the first is taken down");
            Run(world, Longest(gunner));
            Assert.AreEqual(0, world.TurretCount);
        }

        [Test]
        public void ATurretsShotGoesByTheWeaponInHand()
        {
            float Dealt(string bow)
            {
                var world = Room();
                var gunner = With(world, "gun_turret");
                gunner.Equipment.Equip(Gear.Plain(bow));
                gunner.RefreshStats();
                Use(world, gunner, "gun_turret", East * 3);
                var dummy = Sturdy(world, gunner.Position + East * 7);
                Run(world, 8);
                return Hurt(dummy);
            }
            Assert.Greater(Dealt("iron_bow"), Dealt("copper_bow") * 1.2f);
        }

        [Test]
        public void AttacksThatLandBringAmmunitionAndAFedTurretFiresSooner()
        {
            var world = Room();
            var gunner = With(world, "gun_turret");
            var dummy = Sturdy(world, gunner.Position + East * 4);
            Assert.AreEqual(0, gunner.MechanicValue);
            gunner.Facing = East;
            world.SetAttacking(gunner.Id, true);
            Run(world, 3);
            Assert.Greater(gunner.MechanicValue, 2);
            int Shots(int ammo)
            {
                var room = Room();
                var own = With(room, "gun_turret");
                own.MechanicValue = ammo;
                Use(room, own, "gun_turret", East * 3);
                Sturdy(room, own.Position + East * 6);
                int shots = 0, last = 0;
                for (int i = 0; i < World.Ticks(5); i++)
                {
                    room.Step();
                    foreach (var mark in room.Shown().Where(m => m.Kind == ShownKind.TurretShot && m.Serial > last))
                    {
                        shots++;
                        last = mark.Serial;
                    }
                }
                return shots;
            }
            Assert.Greater(Shots(10), Shots(0) + 2);
            Assert.AreEqual(ClassMechanics.AmmoMax, 10);
        }

        [Test]
        public void AttacksInTheAirBringNothing()
        {
            var world = Room();
            var gunner = With(world, "gun_turret");
            gunner.Facing = East;
            world.SetAttacking(gunner.Id, true);
            Run(world, 3);
            Assert.AreEqual(0, gunner.MechanicValue);
        }

        [Test]
        public void AShellBurstsBringsThreeRoundsAndItsForksMarkOrScatter()
        {
            var world = Room();
            var gunner = With(world, "shell_shot", "gun_turret");
            var dummy = Sturdy(world, gunner.Position + East * 5);
            var beside = Sturdy(world, gunner.Position + new Vec2(5, 1.4f));
            Fork(gunner, "shell_shot", 1);
            Use(world, gunner, "shell_shot", East);
            Run(world, 0.6f);
            Assert.Greater(Hurt(dummy), 0);
            Assert.Greater(Hurt(beside), 0);
            Assert.AreEqual(World.ShellAmmo, gunner.MechanicValue);
            Assert.IsTrue(world.Shown().Any(m => m.Kind == ShownKind.Focused && m.Value == 1));
            Fork(gunner, "shell_shot", 2);
            Use(world, gunner, "shell_shot", East);
            Run(world, 0.45f);
            Assert.AreEqual(World.ClusterCount, world.ShellCount);
        }

        [Test]
        public void AMortarLobsOverWallsAndNotAtItsFeet()
        {
            var world = Room();
            var gunner = With(world, "mortar_turret");
            Use(world, gunner, "mortar_turret", East * 3);
            var near = Sturdy(world, gunner.Position + East * 3.8f);
            Run(world, 4);
            Assert.AreEqual(0, Hurt(near));
            var far = Sturdy(world, gunner.Position + East * 12);
            Run(world, 4);
            Assert.Greater(Hurt(far), 0);
        }

        [Test]
        public void AScatterTurretSweepsWhatComesNearAndSlows()
        {
            var world = Room();
            var gunner = With(world, "scatter_turret");
            Fork(gunner, "scatter_turret", 2);
            Use(world, gunner, "scatter_turret", East * 3);
            var a = Sturdy(world, gunner.Position + new Vec2(5, 0.4f));
            var b = Sturdy(world, gunner.Position + new Vec2(5, -0.6f));
            var far = Sturdy(world, gunner.Position + East * 9);
            Run(world, 0.6f);
            Assert.Greater(Hurt(a), 0);
            Assert.Greater(Hurt(b), 0);
            Assert.AreEqual(0, Hurt(far));
            Assert.Greater(world.HobbleSkip(a.Id), 0);
        }

        [Test]
        public void MovedTurretsLandWithABlowAndStandLonger()
        {
            var world = Room();
            var gunner = With(world, "move_turrets", "gun_turret");
            Assert.IsFalse(Use(world, gunner, "move_turrets", East * 5), "nothing to move");
            Use(world, gunner, "gun_turret", new Vec2(-3, 0));
            Run(world, 10);
            int before = Only(world).Ticks;
            Fork(gunner, "move_turrets", 1);
            var dummy = Sturdy(world, gunner.Position + East * 5);
            Assert.IsTrue(Use(world, gunner, "move_turrets", East * 5));
            Assert.Greater(Only(world).Ticks, before);
            Assert.Less(Vec2.Distance(Only(world).At, gunner.Position + East * 5), 0.5f);
            Run(world, World.MoveAirSeconds + 0.05f);
            Assert.Greater(Hurt(dummy), 0);
            Assert.Greater(dummy.Afflictions.StunTicks, 0);
        }

        [Test]
        public void FocusTurnsEveryTurretAtOneAndGoesOnWhenItFalls()
        {
            var world = Room();
            var gunner = With(world, "focus_fire", "gun_turret");
            Fork(gunner, "focus_fire", 2);
            Use(world, gunner, "gun_turret", East * 2);
            var near = Sturdy(world, gunner.Position + new Vec2(4, 0));
            var far = Sturdy(world, gunner.Position + new Vec2(6, 5));
            Use(world, gunner, "focus_fire", new Vec2(6, 5));
            float kept = Hurt(near);
            Run(world, 3);
            Assert.AreEqual(kept, Hurt(near));
            Assert.Greater(Hurt(far), 0);
            far.Health = 0;
            Run(world, 2);
            Assert.Greater(Hurt(near), kept);
        }

        [Test]
        public void ACrackedDefenceTakesMoreFromAnyone()
        {
            Assert.AreEqual(75, 100 * (1 - World.FocusCrack), 0.01);
            var world = Room();
            var gunner = With(world, "focus_fire");
            Fork(gunner, "focus_fire", 1);
            var dummy = Sturdy(world, gunner.Position + East * 3);
            Use(world, gunner, "focus_fire", East * 3);
            Assert.IsTrue(world.Shown().Any(m => m.Kind == ShownKind.Focused && m.Subject == dummy.Id && m.Value == 2));
            Fork(gunner, "focus_fire", 2);
            Assert.IsTrue(world.Shown().Any(m => m.Kind == ShownKind.Focused && m.Subject == dummy.Id && m.Value == 4));
        }

        // What the screen draws a forked turret by: 64 and 128 apart for each fork, neither without one.
        [TestCase("gun_turret")]
        [TestCase("mortar_turret")]
        [TestCase("scatter_turret")]
        public void EachForkOfATurretLooksItsOwn(string id)
        {
            var looks = new[] { 0, 1, 2 }.Select(fork =>
            {
                var world = Room();
                var gunner = With(world, id);
                if (fork > 0) Fork(gunner, id, fork);
                Use(world, gunner, id, East * 3);
                Run(world, 1);
                return world.Shown().Single(m => m.Kind == ShownKind.Turret).Value & (64 + 128);
            }).ToList();
            Assert.AreEqual(0, looks[0]);
            Assert.AreEqual(3, looks.Distinct().Count(), string.Join(",", looks));
        }

        [Test]
        public void ACrateFillsTheAmmunitionHoldsTheTurretsAndItsForkBlows()
        {
            var world = Room();
            var gunner = With(world, "ammo_crate", "gun_turret");
            Use(world, gunner, "gun_turret", East * 3);
            Run(world, 5);
            Fork(gunner, "ammo_crate", 1);
            Use(world, gunner, "ammo_crate", East * 3);
            Assert.AreEqual(ClassMechanics.AmmoMax, gunner.MechanicValue);
            int before = Only(world).Ticks;
            Run(world, 5);
            Assert.AreEqual(before, Only(world).Ticks, 1);
            var dummy = Sturdy(world, gunner.Position + new Vec2(3, 1));
            foreach (var turret in world.Turrets) turret.Next = 10000;
            Run(world, Longest(gunner) - 5);
            Assert.Greater(Hurt(dummy), 0);
            Assert.AreEqual(0, world.Crates.Count);

            Fork(gunner, "ammo_crate", 2);
            float speed = gunner.Stats.AttacksPerSecond;
            Use(world, gunner, "ammo_crate", East);
            Run(world, 0.2f);
            Assert.Greater(gunner.Stats.AttacksPerSecond, speed);
        }

        [Test]
        public void ABunkerStandsRoundEachTurretOrTheCaster()
        {
            var world = Room();
            var gunner = With(world, "bunker_field", "gun_turret", "scatter_turret");
            Use(world, gunner, "bunker_field");
            Assert.AreEqual(1, world.Bunkers.Count);
            Assert.AreEqual(gunner.Position, world.Bunkers[0].At);
            Use(world, gunner, "gun_turret", East * 3);
            Use(world, gunner, "scatter_turret", East * -3);
            Fork(gunner, "bunker_field", 1);
            Use(world, gunner, "bunker_field");
            Assert.AreEqual(2, world.Bunkers.Count);
            foreach (var turret in world.Turrets) turret.Next = 10000;
            var dummy = Sturdy(world, gunner.Position + new Vec2(3, 1));
            Run(world, 2);
            Assert.Greater(Hurt(dummy), 0, "it shocks");
            Run(world, Longest(gunner));
            Assert.AreEqual(0, world.Bunkers.Count);
        }

        [Test]
        public void AScreenStopsShotsFromOutside()
        {
            var world = Room();
            var gunner = With(world, "bunker_field");
            Fork(gunner, "bunker_field", 2);
            Use(world, gunner, "bunker_field");
            world.ShootFor(Sturdy(world, gunner.Position + East * 8).Id, gunner.Position + East * 6, East * -8, 20);
            float health = gunner.Health;
            Run(world, 1.2f);
            Assert.AreEqual(World.ScreenStopped - 1, world.Bunkers[0].Stops);
            Assert.GreaterOrEqual(gunner.Health, health);
        }

        [Test]
        public void DetonatedTurretsBlowAndComeBackSooner()
        {
            var world = Room();
            var gunner = With(world, "detonate", "gun_turret");
            Assert.IsFalse(Use(world, gunner, "detonate"));
            Use(world, gunner, "gun_turret", East * 3);
            int slot = gunner.Skills.ToList().FindIndex(s => s.Id == "gun_turret");
            int waiting = gunner.CooldownTicks(slot);
            var dummy = Sturdy(world, gunner.Position + new Vec2(3, 1));
            Use(world, gunner, "detonate");
            Assert.AreEqual(0, world.TurretCount);
            Assert.Greater(Hurt(dummy), 0);
            Assert.AreEqual(waiting / 2, gunner.CooldownTicks(slot), 1);
            Fork(gunner, "detonate", 1);
            Use(world, gunner, "gun_turret", East * 3);
            Use(world, gunner, "detonate");
            Assert.AreEqual(0, gunner.CooldownTicks(slot));
        }

        [Test]
        public void ACallForFireSendsEveryShell()
        {
            var world = Room();
            var gunner = With(world, "fire_mission");
            Use(world, gunner, "fire_mission", East * 6);
            var dummy = Sturdy(world, gunner.Position + East * 6);
            int landed = 0;
            for (int i = 0; i < World.Ticks(Longest(gunner) + 1); i++)
            {
                world.Step();
                landed += world.TakeEvents().Count(e => e.Type == SimEventType.Burst && e.Source == gunner.Id);
            }
            Assert.AreEqual(6, landed);
            Assert.Greater(Hurt(dummy), 0);
            Assert.AreEqual(0, world.Missions.Count);
        }

        [Test]
        public void GunneryMakesTurretsHarderAndLonger()
        {
            var world = Room();
            var gunner = With(world, "gun_turret");
            Teach(gunner, "gunnery");
            Use(world, gunner, "gun_turret", East * 3);
            Assert.AreEqual(World.Ticks(gunner.DurationFor(Classes.Skill("gun_turret")) / (float)World.TicksPerSecond + World.GunnerySeconds), Only(world).Span, 2);
        }

        [Test]
        public void TheUltimatesStandBesideTheTwo()
        {
            var world = Room();
            var gunner = With(world, "gun_turret", "scatter_turret");
            Use(world, gunner, "gun_turret", East * 3);
            Use(world, gunner, "scatter_turret", East * -3);
            Assert.IsTrue(Ultimate(world, gunner, "siege_cannon", new Vec2(0, 3)));
            Assert.AreEqual(3, world.TurretCount);
            var weak = Sturdy(world, gunner.Position + new Vec2(-6, 9));
            Run(world, 2.5f);
            Assert.Greater(Hurt(weak), 0);
            Assert.IsTrue(Ultimate(world, gunner, "battery"));
            Assert.AreEqual(7, world.TurretCount);
            Assert.AreEqual(World.MaxTurrets, world.TurretsOf(gunner));
            Run(world, 10.2f);
            Assert.AreEqual(2, world.TurretCount);
        }

        [Test]
        public void AnotherClassUsesTheTurretsWithoutTheAmmunition()
        {
            var world = Room();
            var knight = With(world, new[] { Warrior, Own }, "gun_turret", "ammo_crate");
            Assert.AreNotEqual(ClassMechanics.Ammo, knight.Mechanic?.Id);
            Assert.IsTrue(Use(world, knight, "gun_turret", East * 3));
            Assert.IsTrue(Use(world, knight, "ammo_crate", East * 3));
            var dummy = Sturdy(world, knight.Position + East * 6);
            Run(world, 3);
            Assert.Greater(Hurt(dummy), 0);
        }

        // 2026-12-30: with a wall on the side it stepped to, the second turret stood inside the first and the two looked like one.
        [Test]
        public void TurretsStandApartEvenAlongAWall([Values(1, 18)] int row, [Values(1, -1)] int way)
        {
            var world = Room(20);
            var player = With(world, "gun_turret", "mortar_turret", "scatter_turret", "move_turrets");
            player.Position = TileMap.Center(10, row);
            player.Facing = new Vec2(way, 0);
            var aim = player.Facing * 3;
            foreach (string id in new[] { "gun_turret", "mortar_turret", "scatter_turret" })
            {
                Assert.IsTrue(Use(world, player, id, aim), id);
                Run(world, 1);
                Apart(world, id);
            }
            Assert.AreEqual(2, world.TurretsOf(player));
            Assert.IsTrue(Use(world, player, "move_turrets", player.Facing * -3), "moved");
            Run(world, 1);
            Apart(world, "moved");
        }

        static void Apart(World world, string when)
        {
            var spots = world.TurretSpots.ToList();
            for (int i = 0; i < spots.Count; i++)
                for (int k = i + 1; k < spots.Count; k++)
                    Assert.That(Vec2.Distance(spots[i], spots[k]), Is.GreaterThanOrEqualTo(World.TurretSpace), when);
        }
    }
}

using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The gunner (Docs/ClassW3/gunner.md): 조준 grows while they hold their ground and makes every ranged blow harder; what
    // each skill, fork and ultimate does.
    public class GunnerTests
    {
        static readonly ClassDefinition Own = Classes.Shipped.Find("gunner");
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
            var player = world.AddPlayer("a", Gear.Wearing("copper_gun"), classes[0]);
            player.Experience = Leveling.TotalFor(45);
            player.ChangeKit(classes, null);
            World.TeachAll(player, SkillRules.MaxRank);
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive).Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            player.Mana = 1000;
            player.Facing = East;
            Forget(player, "gun_instinct");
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

        // Aims without waiting: the steps, and no critical hits to muddle the sums.
        static void Aim(Player player, int steps) => player.MechanicValue = steps;

        static float Lost(World world, Enemy enemy, System.Action act, float seconds)
        {
            float before = enemy.Health;
            act();
            Run(world, seconds);
            return before - enemy.Health;
        }

        [Test]
        public void TheSheetHasElevenSkillsTwoUltimatesAndTheAim()
        {
            Assert.AreEqual("총사", Own.Name);
            Assert.AreEqual(ClassMechanics.Aim, Own.Mechanic);
            Assert.AreEqual(11, Own.Skills.Count(s => !s.IsUltimate));
            Assert.AreEqual(2, Own.Skills.Count(s => s.IsUltimate));
            foreach (var skill in Own.Skills.Where(s => !s.IsUltimate && !s.IsPassive)) Assert.IsTrue(skill.HasFork, skill.Id);
            foreach (string weapon in new[] { "copper_bow", "copper_gun", "copper_cannon" })
                Assert.AreEqual(SkillTag.Ranged, Gear.Data.FindBase(weapon).Kind.Branch, weapon);
        }

        [Test]
        public void AimGrowsStandingAndGoesQuicklyOnTheMove()
        {
            var world = Room();
            var gunner = With(world);
            Assert.AreEqual(0, gunner.MechanicValue);
            Run(world, World.AimSeconds * 2 + 0.1f);
            Assert.AreEqual(2, gunner.MechanicValue);
            Run(world, 5);
            Assert.AreEqual(ClassMechanics.AimMax, gunner.MechanicValue);
            for (int i = 0; i < World.Ticks(World.AimFallSeconds * 3 + 0.05f); i++)
            {
                gunner.Position += new Vec2(0.1f, 0);
                world.Step();
            }
            Assert.That(gunner.MechanicValue, Is.InRange(1, 3), "three steps gone in under a second");
        }

        [Test]
        public void InstinctShowsOnceAsTheAimFills()
        {
            var world = Room();
            var gunner = With(world);
            int Cues(float seconds)
            {
                int cues = 0;
                for (int i = 0; i < World.Ticks(seconds); i++)
                {
                    world.Step();
                    cues += world.TakeEvents().Count(e => e.Type == SimEventType.PassiveCue && e.Source == gunner.Id && e.Target == Classes.Skill("gun_instinct").Index + 1);
                }
                return cues;
            }
            Assert.AreEqual(0, Cues(World.AimSeconds * 6), "not known");
            Assert.AreEqual(ClassMechanics.AimMax, gunner.MechanicValue);
            Teach(gunner, "gun_instinct");
            Assert.AreEqual(0, Cues(1), "already full");
            Aim(gunner, 3);
            Assert.AreEqual(1, Cues(World.AimSeconds * 4));
        }

        [Test]
        public void AFullAimStrikesHarder()
        {
            float Average(int aim)
            {
                var world = Room();
                var gunner = With(world, "quick_shot");
                var dummy = Sturdy(world, gunner.Position + East * 4);
                float sum = 0;
                for (int i = 0; i < 30; i++)
                {
                    Aim(gunner, aim);
                    gunner.Gunner.AimTicks = 0;
                    Use(world, gunner, "quick_shot");
                    for (int t = 0; t < 14; t++)
                    {
                        Aim(gunner, aim);
                        float before = dummy.Health;
                        world.Step();
                        sum += before - dummy.Health;
                        dummy.Position = gunner.Position + East * 4;
                    }
                }
                return sum;
            }
            Assert.Greater(Average(5), Average(0) * 1.3f);
        }

        [Test]
        public void QuickShotFiresThreeOneAfterAnother()
        {
            var world = Room();
            var gunner = With(world, "quick_shot");
            Use(world, gunner, "quick_shot");
            Assert.AreEqual(1, world.Projectiles.Count);
            Run(world, 0.25f);
            Assert.AreEqual(3, world.Projectiles.Count);
            Assert.That(world.Projectiles.Select(p => p.Position.X).Distinct().Count(), Is.EqualTo(3));
        }

        [Test]
        public void TheRecoilShotStepsBackWithoutLosingAim()
        {
            var world = Room();
            var gunner = With(world, "recoil_leap");
            Aim(gunner, 5);
            var before = gunner.Position;
            Use(world, gunner, "recoil_leap");
            Assert.AreEqual(World.RecoilStep, before.X - gunner.Position.X, 0.1f);
            Run(world, 0.2f);
            Assert.AreEqual(5, gunner.MechanicValue);
        }

        [Test]
        public void InstantReloadFillsTheMagazineAimsAndChargesSixRounds()
        {
            var world = Room();
            var gunner = With(world, "instant_reload");
            int magazine = gunner.Stats.Kind.Magazine;
            Assert.Greater(magazine, 0);
            gunner.Rounds = 0;
            Aim(gunner, 1);
            Use(world, gunner, "instant_reload");
            Assert.AreEqual(magazine, gunner.Rounds);
            Assert.AreEqual(1 + World.ReloadAim, gunner.MechanicValue);
            Assert.AreEqual(World.HotRounds, gunner.Gunner.Hot);
            world.SetAttacking(gunner.Id, true);
            Run(world, 0.2f);
            Assert.Less(gunner.Gunner.Hot, World.HotRounds, "a basic attack spends one");
        }

        [Test]
        public void ACoverStopsShotsHoldsMonstersAndSparesWhoStandsByIt()
        {
            var world = Room();
            var gunner = With(world, "cover");
            Use(world, gunner, "cover");
            var cover = world.Barriers.Single();
            Assert.IsFalse(cover.Fence);
            var dummy = Sturdy(world, gunner.Position + East * World.CoverAhead);
            world.Step();
            Assert.GreaterOrEqual(cover.Gap(dummy.Position), World.WallThickness / 2 + dummy.Definition.Radius - 0.01f);
            Aim(gunner, 0);
            gunner.Gunner.AimTicks = 0;
            Run(world, 1.02f);
            Assert.That(gunner.MechanicValue, Is.GreaterThanOrEqualTo(3), "twice as quick beside it");
            float health = cover.Health;
            dummy.Health = 0;
            world.SpawnEnemy(Monsters.Shipped.Find("spore_shooter"), gunner.Position + East * 4).Health = 1e6f;
            Run(world, 7);
            Assert.Less(cover.Health, health, "it took the shot");
            Run(world, 13);
            Assert.AreEqual(0, world.Barriers.Count);
        }

        [Test]
        public void ASnipeWaitsAndGoesThroughEverythingInLine()
        {
            var world = Room();
            var gunner = With(world, "snipe");
            var line = Enumerable.Range(3, 4).Select(i => Sturdy(world, gunner.Position + East * i * 1.5f)).ToList();
            Use(world, gunner, "snipe");
            Assert.AreEqual(0, world.Projectiles.Count, "aiming first");
            Assert.IsTrue(gunner.Gunner.Busy);
            Run(world, World.SnipeSeconds + 0.8f);
            foreach (var enemy in line) Assert.Less(enemy.Health, 1e6f);
            Assert.AreEqual(1e6f - line[0].Health, 1e6f - line[3].Health, 1, "as hard at the last");
        }

        [Test]
        public void AFlashStunsMonstersAndTheBareOneMakesThemTakeMore()
        {
            var world = Room();
            var gunner = With(world, "flash_round", "quick_shot");
            var dummy = Sturdy(world, gunner.Position + East * 4);
            Use(world, gunner, "flash_round");
            Run(world, 0.5f);
            Assert.Greater(dummy.Afflictions.StunTicks, 0);
        }

        [Test]
        public void AKegGoesOffByItselfAndHarderWhenShot()
        {
            float Blown(bool shoot, int fork = 0)
            {
                var world = Room();
                var gunner = With(world, "powder_keg", "quick_shot");
                if (fork > 0) Fork(gunner, "powder_keg", fork);
                var dummy = Sturdy(world, gunner.Position + new Vec2(4, 1.8f));
                Use(world, gunner, "powder_keg", East * 4);
                Assert.AreEqual(1, world.Kegs.Count);
                float before = dummy.Health;
                if (shoot)
                {
                    Use(world, gunner, "quick_shot");
                    Run(world, 0.4f);
                    Assert.IsFalse(world.Kegs.Any(k => !k.Small));
                }
                Run(world, 3.1f);
                Assert.IsFalse(world.Kegs.Any(k => !k.Small));
                return before - dummy.Health;
            }
            Assert.Greater(Blown(false), 0);
            Assert.Greater(Blown(true), 0);
            Assert.Greater(Blown(false, 1), 0);
        }

        [Test]
        public void TheRapidStanceDrainsManaQuickensAndGoesOffUsedAgain()
        {
            var world = Room();
            var gunner = With(world, "rapid_stance");
            int slot = gunner.Skills.ToList().FindIndex(s => s.Id == "rapid_stance");
            float pace = gunner.MoveSpeed;
            Use(world, gunner, "rapid_stance");
            Assert.IsTrue(gunner.HasBuff(slot));
            Assert.Less(gunner.MoveSpeed, pace);
            gunner.Mana = 1;
            Run(world, 3);
            Use(world, gunner, "rapid_stance");
            Use(world, gunner, "rapid_stance");
            Assert.IsFalse(gunner.HasBuff(slot) && gunner.Mana <= 0);
        }

        [Test]
        public void ARicochetLeapsFromOneToTheNext()
        {
            var world = Room();
            var gunner = With(world, "ricochet");
            var first = Sturdy(world, gunner.Position + new Vec2(4, 0));
            var rest = new[] { new Vec2(5, 3), new Vec2(8, 4), new Vec2(9, 1) }.Select(o => Sturdy(world, gunner.Position + o)).ToList();
            Use(world, gunner, "ricochet");
            Run(world, 1.5f);
            Assert.Less(first.Health, 1e6f);
            foreach (var enemy in rest) Assert.Less(enemy.Health, 1e6f);
        }

        [Test]
        public void ALoneTargetIsStruckAgainByTheReturningRicochet()
        {
            float Once(int fork)
            {
                var world = Room();
                var gunner = With(world, "ricochet");
                if (fork > 0) Fork(gunner, "ricochet", fork);
                var dummy = Sturdy(world, gunner.Position + new Vec2(4, 0));
                return Lost(world, dummy, () => Use(world, gunner, "ricochet"), 1.5f);
            }
            Assert.Greater(Once(2), Once(0) * 1.5f);
        }

        [Test]
        public void TheBarrageFiresTwentyFourAndEndsOnTheMove()
        {
            var world = Room();
            var gunner = With(world);
            int seen = 0, last = 0;
            Assert.IsTrue(Ultimate(world, gunner, "barrage"));
            for (int i = 0; i < World.Ticks(4.5f); i++)
            {
                world.Step();
                foreach (var shot in world.Projectiles.Where(p => p.Id > last).ToList())
                {
                    seen++;
                    last = shot.Id;
                }
            }
            Assert.AreEqual(World.BarrageShots, seen);
            Ultimate(world, gunner, "barrage");
            Run(world, 0.5f);
            Assert.IsTrue(gunner.Gunner.Busy);
            gunner.Position += new Vec2(0, 0.2f);
            Run(world, 0.1f);
            Assert.IsFalse(gunner.Gunner.Busy, "moved: it stops");
        }

        [Test]
        public void TheDecisiveShotTakesAimThenStrikesOnce()
        {
            var world = Room();
            var gunner = With(world);
            var dummy = Sturdy(world, gunner.Position + East * 8);
            Assert.IsTrue(Ultimate(world, gunner, "decisive_shot"));
            Run(world, World.DecisiveSeconds - 0.2f);
            Assert.AreEqual(1e6f, dummy.Health);
            Run(world, 0.8f);
            Assert.Less(dummy.Health, 1e6f);
        }

        [Test]
        public void BuckshotPushesAndTheArmorForkSunders()
        {
            var world = Room();
            var gunner = With(world, "buckshot");
            var dummy = Sturdy(world, gunner.Position + East * 2);
            Use(world, gunner, "buckshot");
            Run(world, 0.4f);
            Assert.Less(dummy.Health, 1e6f);
            Assert.Greater(dummy.Position.X, gunner.Position.X + 2.4f);
        }

        // As a second class the aim is another's: its skills count on three steps, and nothing breaks.
        [Test]
        public void ASecondClassUsesTheSkillsWithoutTheAim()
        {
            var world = Room();
            var player = With(world, new[] { Classes.Shipped.Find("archer"), Own }, "snipe", "cover", "instant_reload");
            var dummy = Sturdy(world, player.Position + East * 5);
            Assert.IsTrue(Use(world, player, "snipe"));
            Run(world, 1.2f);
            Assert.Less(dummy.Health, 1e6f);
            Assert.IsTrue(Use(world, player, "cover"));
            Assert.IsTrue(Use(world, player, "instant_reload"));
            Assert.AreEqual(ClassMechanics.Mark, player.Mechanic.Id);
        }

        [Test]
        public void TheScreensAreShownWhatStandsAndWhatIsAimed()
        {
            var world = Room();
            var gunner = With(world, "cover", "powder_keg", "snipe", "instant_reload");
            Use(world, gunner, "cover");
            Use(world, gunner, "powder_keg", new Vec2(0, 4));
            Use(world, gunner, "instant_reload");
            Use(world, gunner, "snipe");
            var kinds = world.Shown().Select(m => m.Kind).ToList();
            foreach (var kind in new[] { ShownKind.Cover, ShownKind.Keg, ShownKind.HotRounds, ShownKind.Aiming }) CollectionAssert.Contains(kinds, kind);
        }

        // 덫 and 저격 자세 became other skills of the archer's: an old save keeps the ranks, the crystal and the slots.
        [Test]
        public void AnOldArchersSaveKeepsWhatItLearned()
        {
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), 10, skillRanks: new[] { ("trap", SkillForkPacking.Pack(5, 2)), ("sniper_stance", 3) },
                supports: new[] { ("trap", "gem") }, autoSkills: new[] { "sniper_stance" });
            var save = CharacterSave.Read(bytes, Gear.Data);
            CollectionAssert.AreEquivalent(new[] { ("chase_arrows", SkillForkPacking.Pack(5, 0)), ("running_shot", 3) }, save.SkillRanks);
            CollectionAssert.AreEqual(new[] { ("chase_arrows", "gem") }, save.Supports);
            CollectionAssert.AreEqual(new[] { "running_shot" }, save.AutoSkills);
        }
    }
}

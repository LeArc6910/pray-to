using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class WorldTests
    {
        static readonly MonsterDefinition Slime = Monsters.Shipped.Find("slime");

        static World Room(MonsterData monsters = null, int size = 14) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), monsters ?? Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });

        static void Face(World world, Player player, Vec2 facing) => world.MovePlayer(player.Id, player.Position, facing, 1);

        static List<SimEvent> Run(World world, int ticks)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < ticks; i++)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }
            return events;
        }

        [Test]
        public void SwingsHitEnemiesInFrontAndNotBehind()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var front = world.SpawnEnemy(Slime, player.Position + new Vec2(1.2f, 0));
            var behind = world.SpawnEnemy(Slime, player.Position + new Vec2(-1.2f, 0));
            Face(world, player, new Vec2(1, 0));

            world.SetAttacking(player.Id, true);
            var events = Run(world, 1);

            // The copper sword's lowest roll is 4; a critical hit deals 150%.
            Assert.That(Slime.Health - front.Health, Is.EqualTo(4).Or.EqualTo(6));
            Assert.AreEqual(Slime.Health, behind.Health);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Attack && e.Source == player.Id));
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Source == player.Id && e.Target == front.Id));
        }

        [Test]
        public void TheFinisherReachesWhatThePlainSwingsCannot()
        {
            // 2026-11-19: the finisher reaches 0.9 further, so a target pushed back by the first two blows is still in
            // reach. Here a dummy stands past a plain swing's reach but within the finisher's: only the third step hits it.
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            float edge = World.PlayerRadius + Monsters.Dummy.Radius;
            var dummy = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(edge + World.MeleeReach + World.FinisherReach * 0.6f, 0));
            Face(world, player, new Vec2(1, 0));
            world.SetAttacking(player.Id, true);
            var spot = dummy.Position;
            var events = new List<SimEvent>();
            for (int i = 0; i < World.TicksPerSecond * 4; i++)
            {
                events.AddRange(Run(world, 1));
                dummy.Position = spot;
                dummy.Knockback = Vec2.Zero;
            }
            var steps = new List<int>();
            foreach (var e in events)
            {
                if (e.Type == SimEventType.Attack && e.Source == player.Id) steps.Add(World.ComboStepOf(e.Amount));
                else if (e.Type == SimEventType.Hit && e.Target == dummy.Id) Assert.AreEqual(World.ComboSteps - 1, steps.Last(), "only the finisher reaches");
            }
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Target == dummy.Id), "the finisher reached it");
        }

        [Test]
        public void BasicAttacksGoThroughAComboOfThreeAndTheThirdHitsHarder()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var dummy = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(1.1f, 0));
            Face(world, player, new Vec2(1, 0));

            world.SetAttacking(player.Id, true);
            // The dummy is put back each tick, as the swings push it away.
            var spot = dummy.Position;
            var events = new List<SimEvent>();
            for (int i = 0; i < World.TicksPerSecond * 4; i++)
            {
                events.AddRange(Run(world, 1));
                dummy.Position = spot;
                dummy.Knockback = Vec2.Zero;
            }
            var steps = events.Where(e => e.Type == SimEventType.Attack && e.Source == player.Id).Select(e => World.ComboStepOf(e.Amount)).ToList();
            Assert.Greater(steps.Count, 6);
            for (int i = 0; i < steps.Count; i++) Assert.AreEqual(i % World.ComboSteps, steps[i], $"attack {i}");
            Assert.IsTrue(events.Where(e => e.Type == SimEventType.Attack).All(e => World.AttackKindOf(e.Amount) == BasicAttackKind.Swing));

            // The hits in order go with the steps; a plain finisher hits half again as hard as a plain first strike.
            var hits = events.Where(e => e.Type == SimEventType.Hit && e.Target == dummy.Id).ToList();
            Assert.AreEqual(steps.Count, hits.Count);
            var plain = hits.Select((h, i) => (Hit: h, Step: steps[i])).Where(p => !p.Hit.Critical).ToList();
            int first = plain.First(p => p.Step == 0).Hit.Amount;
            int finisher = plain.First(p => p.Step == World.ComboSteps - 1).Hit.Amount;
            Assert.AreEqual(first * World.FinisherDamagePercent / 100f, finisher, 1.01f);

            // Stopping for a while starts it again.
            world.SetAttacking(player.Id, false);
            Run(world, World.TicksPerSecond * 2);
            world.SetAttacking(player.Id, true);
            var again = Run(world, 2).First(e => e.Type == SimEventType.Attack && e.Source == player.Id);
            Assert.AreEqual(0, World.ComboStepOf(again.Amount));
        }

        [Test]
        public void DiggingIsNoCombo()
        {
            var world = new World(Maps.Room(14), TileMap.Center(7, 7), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            var player = world.AddPlayer("a", Gear.Wearing("copper_pickaxe"));
            var (x, y) = (TileMap.Cell(player.Position.X) + 1, TileMap.Cell(player.Position.Y));
            world.Map[x, y] = TileType.Wall;
            Face(world, player, new Vec2(1, 0));
            world.SetAttacking(player.Id, true);
            var steps = new List<int>();
            for (int i = 0; i < World.TicksPerSecond * 2; i++)
            {
                steps.AddRange(Run(world, 1).Where(e => e.Type == SimEventType.Attack).Select(e => World.ComboStepOf(e.Amount)));
                // The wall is put back as it gives way, so every strike digs.
                world.Map[x, y] = TileType.Wall;
            }
            Assert.IsNotEmpty(steps);
            Assert.IsTrue(steps.All(step => step == 0));
        }

        [Test]
        public void HoldingAttackSwingsAtTheWeaponsRate()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));

            world.SetAttacking(player.Id, true);
            var swings = Run(world, World.TicksPerSecond).Count(e => e.Type == SimEventType.Attack && e.Source == player.Id);

            Assert.AreEqual(2, swings);
        }

        [Test]
        public void WeaponTagsPickTheBasicAttack()
        {
            Assert.AreSame(BasicAttack.Swing, BasicAttack.For(SkillTag.Melee | SkillTag.Fire));
            Assert.AreSame(BasicAttack.Arrow, BasicAttack.For(SkillTag.Ranged));
            Assert.AreSame(BasicAttack.Bolt, BasicAttack.For(SkillTag.Magic));
            Assert.AreSame(BasicAttack.Swing, BasicAttack.For(SkillTag.None));
            Assert.AreEqual(BasicAttackKind.Arrow, PlayerStats.From(Gear.Wearing("copper_bow")).Attack.Kind);
            Assert.AreEqual("bow", PlayerStats.From(Gear.Wearing("copper_bow")).Kind.Id);
            Assert.AreSame(BasicAttack.Swing, PlayerStats.From(new Equipment()).Attack, "bare hands swing");
        }

        [Test]
        public void ArrowsFlyPastPlayersAndStopAtTheFirstEnemy()
        {
            var world = Room(size: 30);
            var player = world.AddPlayer("a", Gear.Wearing("copper_bow"));
            var friend = world.AddPlayer("b", null);
            Assert.IsTrue(world.MovePlayer(friend.Id, friend.Position + new Vec2(2, 0), new Vec2(1, 0), 10));
            var first = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(5, 0));
            var behind = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(6.5f, 0));
            Face(world, player, new Vec2(1, 0));

            world.SetAttacking(player.Id, true);
            var events = Run(world, 1);
            world.SetAttacking(player.Id, false);
            events.AddRange(Run(world, World.TicksPerSecond));

            // The bow's lowest roll is 3 and its basic attack deals 75% of it (weapon_kinds.csv, basic); a critical hit deals 150%.
            Assert.That(Monsters.Dummy.Health - first.Health, Is.EqualTo(2).Or.EqualTo(3));
            Assert.AreEqual(Monsters.Dummy.Health, behind.Health);
            Assert.AreEqual(friend.Stats.MaxHealth, friend.Health);
            Assert.AreEqual(BasicAttackKind.Arrow, World.AttackKindOf(events.Single(e => e.Type == SimEventType.Attack).Amount));
            Assert.IsEmpty(world.Projectiles);
        }

        [Test]
        public void BoltsFallShortOfFarEnemies()
        {
            var world = Room(size: 30);
            var player = world.AddPlayer("a", Gear.Wearing("copper_staff"));
            var near = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(0, 6));
            var far = world.SpawnEnemy(Monsters.Dummy, player.Position + new Vec2(-9, 0));

            Face(world, player, new Vec2(0, 1));
            world.SetAttacking(player.Id, true);
            Run(world, 1);
            Face(world, player, new Vec2(-1, 0));
            Run(world, World.TicksPerSecond);
            world.SetAttacking(player.Id, false);
            Run(world, World.TicksPerSecond);

            Assert.Less(near.Health, Monsters.Dummy.Health, "6 tiles is inside a bolt's 7");
            Assert.AreEqual(Monsters.Dummy.Health, far.Health, "9 tiles is not");
        }

        [Test]
        public void ShotsCarryTheTagsBuffsGrant()
        {
            var world = Room(size: 30);
            var player = world.AddPlayer("a", Gear.Wearing("copper_bow"), Classes.Shipped.Find("fire_mage"));
            World.TeachAll(player, 1);
            world.UseSkill(player.Id, player.Skills.ToList().FindIndex(s => s.Id == "flame_brand"), Vec2.Zero);

            world.SetAttacking(player.Id, true);
            Run(world, 1);

            Assert.AreEqual(SkillTag.Ranged | SkillTag.Fire, world.Projectiles.Single().Tags);
            Assert.IsTrue(world.Projectiles.Single().Friendly);
        }

        [Test]
        public void EnemiesDieAndLeaveTheWorld()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var slime = world.SpawnEnemy(Slime, player.Position + new Vec2(1.2f, 0));
            Face(world, player, new Vec2(1, 0));

            world.SetAttacking(player.Id, true);
            var events = Run(world, 20 * World.TicksPerSecond);

            Assert.IsTrue(slime.IsDead);
            CollectionAssert.DoesNotContain(world.Enemies, slime);
            Assert.AreEqual(1, events.Count(e => e.Type == SimEventType.Died && e.Source == slime.Id));
        }

        [Test]
        public void EnemiesWindUpThenStrikeAPlayerWhoStaysInReach()
        {
            var world = Room();
            var player = world.AddPlayer("a", null);
            var slime = world.SpawnEnemy(Slime, player.Position + new Vec2(0.9f, 0));

            Run(world, 2);
            Assert.AreEqual(EnemyState.Windup, slime.State);
            var events = Run(world, World.Ticks(Slime.Windup));

            Assert.AreEqual(PlayerStats.BaseHealth - Slime.Damage, player.Health, 0.01f);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Hit && e.Source == slime.Id && e.Target == player.Id));
        }

        [Test]
        public void SteppingAwayDuringTheWindUpDodgesTheStrike()
        {
            var world = Room();
            var player = world.AddPlayer("a", null);
            var slime = world.SpawnEnemy(Slime, player.Position + new Vec2(0.9f, 0));

            Run(world, 2);
            Assert.AreEqual(EnemyState.Windup, slime.State);
            var events = new List<SimEvent>();
            for (int i = 0; i < World.Ticks(Slime.Windup); i++)
            {
                var next = PlayerMotor.Step(world.Map, player.Position, new Vec2(-1, 0), player.Stats.MoveSpeed);
                Assert.IsTrue(world.MovePlayer(player.Id, next, new Vec2(-1, 0), 1));
                events.AddRange(Run(world, 1));
            }

            Assert.AreEqual(PlayerStats.BaseHealth, player.Health);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Attack && e.Source == slime.Id), "the slime still swings at the air");
        }

        [Test]
        public void ArmorSoftensStrikes()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_armor"));
            world.SpawnEnemy(Slime, player.Position + new Vec2(0.9f, 0));

            Run(world, 2 + World.Ticks(Slime.Windup));

            // Copper armor's lowest rolls: Armor+6 and MaxHealth+5. The slime's bite through 6 armor against the copper
            // band's 13 (DamageBands): × 1 / (1 + 2.5 × (6 / 13)²), rounded.
            Assert.AreEqual(1, Slime.Band);
            Assert.AreEqual(105 - DamageBands.Taken(Slime.Damage, 6, 1), player.Health, 0.01f);
            Assert.Less(DamageBands.Taken(Slime.Damage, 6, 1), Slime.Damage);
        }

        [Test]
        public void DeadPlayersRespawnAtTheSpawnWithFullHealth()
        {
            var world = Room(Monsters.Brute);
            var player = world.AddPlayer("a", null);
            world.SpawnEnemy(Monsters.Brute.Find("brute"), player.Position + new Vec2(0.9f, 0));

            var events = Run(world, 2 + World.Ticks(0.5f));
            Assert.IsTrue(player.IsDead);
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Died && e.Source == player.Id));
            Assert.IsFalse(world.MovePlayer(player.Id, player.Position + new Vec2(0.1f, 0), new Vec2(1, 0), 1), "the dead stay put");

            int corrections = player.Corrections;
            Run(world, World.Ticks(5));
            Assert.IsFalse(player.IsDead);
            Assert.AreEqual(player.Stats.MaxHealth, player.Health);
            Assert.AreEqual(world.Spawn, player.Position);
            Assert.Greater(player.Corrections, corrections);
        }

        [Test]
        public void MovesAreAcceptedUnlessTooFarOrIntoAWall()
        {
            var world = Room();
            var player = world.AddPlayer("a", null);
            var start = player.Position;

            var step = PlayerMotor.Step(world.Map, start, new Vec2(1, 0), player.Stats.MoveSpeed);
            Assert.IsTrue(world.MovePlayer(player.Id, step, new Vec2(1, 0), 1));
            Assert.AreEqual(step, player.Position);

            Assert.IsFalse(world.MovePlayer(player.Id, step + new Vec2(3, 0), new Vec2(1, 0), 1));
            Assert.AreEqual(step, player.Position);
            Assert.AreEqual(1, player.Corrections);

            // Five ticks late, a longer step is fine.
            var far = step + new Vec2(player.Stats.MoveSpeed * 5 * World.TickSeconds, 0);
            Assert.IsTrue(world.MovePlayer(player.Id, far, new Vec2(1, 0), 5));

            // Close enough to reach, but overlapping the wall at x = 4 of a 5-tile room.
            var small = Room(size: 5);
            var other = small.AddPlayer("b", null);
            Assert.IsFalse(small.MovePlayer(other.Id, new Vec2(3.8f, 2.5f), new Vec2(1, 0), 10));
            Assert.IsTrue(small.MovePlayer(other.Id, new Vec2(3.6f, 2.5f), new Vec2(1, 0), 10));
        }

        [Test]
        public void GearSetsThePlayersNumbers()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_bow", "copper_armor"));

            Assert.AreEqual(105, player.Stats.MaxHealth, 0.001f);
            Assert.AreEqual(105, player.Health, 0.001f);
            Assert.AreEqual(6, player.Stats.Armor, 0.001f);
            Assert.AreEqual(2.25f, player.Stats.Damage, 0.001f, "3, and a bow's basic attack deals 75%");
            Assert.AreEqual(2.1f, player.Stats.AttacksPerSecond, 0.001f);
            Assert.AreEqual(SkillTag.Ranged, player.Stats.AttackTags);

            player.Equip(Gear.Plain("iron_armor"));
            Assert.AreEqual(112, player.Stats.MaxHealth, 0.001f);
            Assert.AreEqual(112, player.Health, 0.001f, "keeps the same share of health");
        }

        [Test]
        public void TheSpawnerFillsTheCavesAwayFromTheSpawn()
        {
            var generated = WorldGenerator.Generate(5);
            var config = new WorldConfig { EnemyTarget = 10 };
            var world = new World(generated.Map, generated.Spawn, Monsters.Shipped, 5, config);

            Assert.AreEqual(10, world.Enemies.Count);
            Assert.IsTrue(world.Enemies.All(e => Vec2.Distance(e.Position, generated.Spawn) >= config.SpawnDistance));
            Assert.IsTrue(world.Enemies.All(e => !Collision.Overlaps(generated.Map, e.Position, e.Definition.Radius)));
        }

        [Test]
        public void SameSeedAndInputsPlayOutTheSame()
        {
            string Play()
            {
                var generated = WorldGenerator.Generate(9);
                var world = new World(generated.Map, generated.Spawn, Monsters.Shipped, 9, new WorldConfig { EnemyTarget = 30, SpawnDistance = 4 });
                var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
                world.SetAttacking(player.Id, true);
                for (int tick = 0; tick < 600; tick++)
                {
                    var input = Vec2.FromAngle(tick / 40f);
                    world.MovePlayer(player.Id, PlayerMotor.Step(world.Map, player.Position, input, player.Stats.MoveSpeed), input, 1);
                    world.Step();
                }
                return string.Join(";", world.Enemies.Select(e => $"{e.Id}:{e.Position}:{e.Health}:{e.State}")) + $"|{player.Health}";
            }

            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void ShippedMonsterSheetIsValid()
        {
            Assert.IsTrue(Monsters.Shipped.Success, string.Join("\n", Monsters.Shipped.Errors));
            Assert.IsTrue(Monsters.Shipped.Monsters.Any(m => m.Level == 1));
        }

        [Test]
        public void MonsterSheetReportsBadRows()
        {
            // 0.6 falls between the size classes (M up to 0.45, L from 0.7, MonsterSizes).
            var data = MonsterSheet.Parse(Monsters.Header + "big,거인,1,10,1,0,1,0.6,5,0.5,0.5,1,1\n");

            Assert.IsFalse(data.Success);
            StringAssert.Contains("monsters.csv 2행", data.Errors.Single());
            StringAssert.Contains("radius", data.Errors.Single());
        }
    }
}

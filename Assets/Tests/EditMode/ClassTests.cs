using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class ClassTests
    {
        static readonly ClassDefinition Warrior = Classes.Shipped.Find("warrior");
        static readonly ClassDefinition FireMage = Classes.Shipped.Find("fire_mage");
        static readonly ClassDefinition Archer = Classes.Shipped.Find("archer");
        static readonly ClassDefinition Summoner = Classes.Shipped.Find("summoner");
        static readonly MonsterDefinition Slime = Monsters.Shipped.Find("slime");
        static readonly MonsterDefinition Dummy = Monsters.Dummy;

        static World Room(int size = 30, MonsterData monsters = null) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), monsters ?? Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });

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

        static int Slot(Player player, string skillId) => player.Skills.ToList().FindIndex(s => s.Id == skillId);

        // The knight's numbers as the sheet gives them (Docs/ClassW1/knight.md).
        const string WarCryNumbers = "8초 동안 방어도 30% 증가, 근접 피해 25% 증가 · 마나 22 · 재사용 26초";
        const string KnightPassive = "최대 생명력 20% 증가, 방어도 15% 증가";

        // These skills first in the slots, the rest after in the classes' order.
        static Player Kit(Player player, params string[] ids)
        {
            var natural = ClassRules.AllSkillsFor(player.Classes);
            var order = ids.Select(id => natural.FindIndex(s => s.Id == id)).ToList();
            order.AddRange(Enumerable.Range(0, natural.Count).Where(i => !order.Contains(i) && !natural[i].IsPassive)
                .Take(ClassRules.SkillSlots - order.Count));
            player.ChangeKit(player.Classes, order);
            foreach (var skill in player.Skills) player.ClearCooldown(skill);
            return player;
        }

        // Every skill of the player's classes learned at rank 1, as a character that has spent its points would.
        static Player Learned(Player player)
        {
            World.TeachAll(player, 1);
            return player;
        }

        static void AssertError(ClassData data, params string[] parts) =>
            Assert.IsTrue(
                data.Errors.Any(error => parts.All(error.Contains)),
                $"No error mentions {string.Join(" + ", parts)}. Errors:\n{string.Join("\n", data.Errors)}");

        [Test]
        public void ShippedSheetsLoad()
        {
            Assert.IsTrue(Classes.Shipped.Success, string.Join("\n", Classes.Shipped.Errors));
            // The knight of W1 (Docs/ClassW1/knight.md; class id warrior): eleven skills and its two ultimates.
            CollectionAssert.AreEqual(new[] { "shield_bash", "block_stance", "taunt", "charge", "guardian_oath", "whirlwind", "counter_strike", "iron_skin", "shield_throw", "war_cry", "ground_slam" }, Warrior.Skills.Where(s => !s.IsUltimate).Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { 1, 3, 5, 8, 11, 15, 19, 23, 28, 32, 37 }, Warrior.Skills.Where(s => !s.IsUltimate).Select(s => s.Level));
            CollectionAssert.AreEqual(new[] { "bulwark", "judgement_sword" }, Warrior.Ultimates.Select(s => s.Id));
            // The pyromancer of W1 (Docs/ClassW1/pyromancer.md): eleven skills and its two ultimates.
            CollectionAssert.AreEqual(new[] { "fireball", "flame_brand", "fire_ring", "burning_ground", "ignite", "meteor", "flame_burst", "flame_shield", "fire_pillar", "combustion", "inferno" }, FireMage.Skills.Where(s => !s.IsUltimate).Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { 1, 3, 5, 8, 11, 15, 19, 23, 28, 32, 37 }, FireMage.Skills.Where(s => !s.IsUltimate).Select(s => s.Level));
            CollectionAssert.AreEqual(new[] { "meteor_shower", "phoenix_descent" }, FireMage.Ultimates.Select(s => s.Id));
            // The ranger of W1 (Docs/ClassW1/ranger.md).
            CollectionAssert.AreEqual(new[] { "volley", "hunters_mark", "gale_step", "power_shot", "chase_arrows", "eagle_eye", "explosive_arrow", "piercing_arrow", "hunting_hawk", "running_shot", "arrow_rain" }, Archer.Skills.Where(s => !s.IsUltimate).Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { 1, 3, 5, 8, 11, 15, 19, 23, 28, 32, 37 }, Archer.Skills.Where(s => !s.IsUltimate).Select(s => s.Level));
            CollectionAssert.AreEqual(new[] { "arrow_storm", "sky_piercer" }, Archer.Ultimates.Select(s => s.Id));
            // The gunner, the hunter, the artillery and the alchemist (Docs/ClassW3): the same levels, two ultimates each.
            var gunner = Classes.Shipped.Find("gunner");
            CollectionAssert.AreEqual(new[] { "quick_shot", "recoil_leap", "buckshot", "instant_reload", "cover", "snipe", "flash_round", "powder_keg", "gun_instinct", "rapid_stance", "ricochet" }, gunner.Skills.Where(s => !s.IsUltimate).Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { "barrage", "decisive_shot" }, gunner.Ultimates.Select(s => s.Id));
            var hunter = Classes.Shipped.Find("hunter");
            CollectionAssert.AreEqual(new[] { "snare", "bear_trap", "hunters_shot", "net_throw", "thorn_fence", "decoy", "hunter_roll", "blast_trap", "trapper", "hunting_instinct", "trap_volley" }, hunter.Skills.Where(s => !s.IsUltimate).Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { "hunting_field", "drive_hunt" }, hunter.Ultimates.Select(s => s.Id));
            var artillery = Classes.Shipped.Find("artillery");
            CollectionAssert.AreEqual(new[] { "gun_turret", "shell_shot", "mortar_turret", "move_turrets", "scatter_turret", "focus_fire", "ammo_crate", "bunker_field", "gunnery", "detonate", "fire_mission" }, artillery.Skills.Where(s => !s.IsUltimate).Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { "siege_cannon", "battery" }, artillery.Ultimates.Select(s => s.Id));
            var alchemist = Classes.Shipped.Find("alchemist");
            CollectionAssert.AreEqual(new[] { "acid_flask", "healing_flask", "power_flask", "blast_vial", "haste_flask", "guard_flask", "spill_step", "first_aid", "concentration", "catalyst", "bouncing_vial" }, alchemist.Skills.Where(s => !s.IsUltimate).Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { "sages_elixir", "grand_transmutation" }, alchemist.Ultimates.Select(s => s.Id));
            foreach (var ranged in new[] { gunner, hunter, artillery, alchemist }) CollectionAssert.AreEqual(new[] { 1, 3, 5, 8, 11, 15, 19, 23, 28, 32, 37 }, ranged.Skills.Where(s => !s.IsUltimate).Select(s => s.Level));
            // The summoner of W1 (Docs/ClassW1/summoner.md).
            CollectionAssert.AreEqual(new[] { "spirits", "spirit_pact", "life_spring", "beast_call", "spirit_horde", "spirit_blast", "phantom_call", "swap", "guardian", "wild", "command" }, Summoner.Skills.Where(s => !s.IsUltimate).Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { "phantom_king", "spirit_legion" }, Summoner.Ultimates.Select(s => s.Id));
            // Each class's skills open up at the same levels; the first is the free basic skill.
            foreach (var owner in new[] { Warrior })
            {
                Assert.IsTrue(owner.Skills[0].IsBasic);
                Assert.IsFalse(owner.Skills[1].IsBasic);
            }
        }

        [Test]
        public void SkillsDescribeTheirNumbers()
        {
            Assert.AreEqual("피해 470% · 주변 1.8칸 · 마나 15 · 재사용 6초", SkillText.Numbers(Classes.Skill("whirlwind")));
            Assert.AreEqual("피해 36% · 사거리 10칸 · 폭발 1.2칸 · 마나 8 · 재사용 2초", SkillText.Numbers(Classes.Skill("fireball")));
            Assert.AreEqual(WarCryNumbers, SkillText.Numbers(Classes.Skill("war_cry")));
            Assert.AreEqual("8초 동안 모든 공격에 화염 태그 · 마나 22 · 재사용 24초", SkillText.Numbers(Classes.Skill("flame_brand")));
            Assert.AreEqual(KnightPassive, SkillText.Passive(Warrior));
            Assert.AreEqual("피해 205% × 5발 · 사거리 9칸 · 마나 18 · 재사용 6초", SkillText.Numbers(Classes.Skill("volley")));
            Assert.AreEqual("2마리 · 15초 · 한 번에 피해 51% · 7칸 안의 적 · 마나 38 · 재사용 27초", SkillText.Numbers(Classes.Skill("spirits")));
        }

        [Test]
        public void SheetErrorsNameTheRowAndWhatIsMissing()
        {
            var data = ClassSheet.Parse(
                Classes.ClassesHeader +
                "mage,마법사,,\n" +
                "lucky,행운아,,CritChance+1~3\n" +
                "busy,바쁜 이,,\n",
                Classes.SkillsHeader +
                "bolt,번개 화살,mage,projectile,magic|lightning,100,1,0,,10,,,,\n" +
                "aura,기운,mage,buff,,,10,,,,5,,,\n" +
                "spark,불티,busy,nova,fire,50,2,1,,,,,,\n" +
                "flare,불꽃,busy,nova,fire,50,2,1,,,,,,\n" +
                "extra,하나 더,busy,nova,fire,50,2,1,,,,,,\n" +
                "fourth,넷째,busy,nova,fire,50,2,1,,,,,,\n" +
                "fifth,다섯째,busy,nova,fire,50,2,1,,,,,,\n" +
                "sixth,여섯째,busy,nova,fire,50,2,1,,,,,,\n" +
                "seventh,일곱째,busy,nova,fire,50,2,1,,,,,,\n" +
                "eighth,여덟째,busy,nova,fire,50,2,1,,,,,,\n" +
                "ninth,아홉째,busy,nova,fire,50,2,1,,,,,,\n" +
                "tenth,열째,busy,nova,fire,50,2,1,,,,,,\n" +
                "eleventh,열하나째,busy,nova,fire,50,2,1,,,,,,\n" +
                "twelfth,열둘째,busy,nova,fire,50,2,1,,,,,,\n" +
                "lost,길 잃은,nobody,nova,,50,2,1,,,,,,\n");

            AssertError(data, "classes.csv 3행", "범위로 적을 수 없습니다");
            AssertError(data, "skills.csv 2행", "projectile 스킬은 speed 칸을 채워야 합니다");
            AssertError(data, "skills.csv 3행", "modifiers나 grants");
            AssertError(data, "skills.csv 15행", "'busy'의 일반 스킬이 11개를 넘습니다");
            AssertError(data, "skills.csv 16행", "클래스 'nobody'가 classes.csv에 없습니다");
            Assert.AreEqual(5, data.Errors.Count, string.Join("\n", data.Errors));
        }

        [Test]
        public void ChoosingKeepsKnownClassesOnceUpToTheLimit()
        {
            var chosen = ClassRules.Choose(Classes.Shipped, new[] { "fire_mage", "nobody", "fire_mage", "warrior" }, 2);

            CollectionAssert.AreEqual(new[] { FireMage, Warrior }, chosen);
            CollectionAssert.AreEqual(new[] { Warrior }, ClassRules.Choose(Classes.Shipped, new[] { "warrior", "fire_mage" }, 1));
            Assert.IsEmpty(ClassRules.Choose(Classes.Shipped, null, 2));
        }

        [Test]
        public void SkillsTakeSlotsInTheOrderClassesWereChosen()
        {
            var world = Room();

            var warriorFirst = Learned(world.AddPlayer("a", null, Warrior, FireMage));
            var mageFirst = Learned(world.AddPlayer("b", null, FireMage, Warrior));
            var classless = Learned(world.AddPlayer("c", null));

            CollectionAssert.AreEqual(new[] { "shield_bash", "block_stance", "taunt", "charge", "fireball", "flame_brand", "fire_ring", "burning_ground" }, warriorFirst.Skills.Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { "fireball", "flame_brand", "fire_ring", "burning_ground", "shield_bash", "block_stance", "taunt", "charge" }, mageFirst.Skills.Select(s => s.Id));
            Assert.IsEmpty(classless.Skills);
            Assert.IsFalse(world.UseSkill(classless.Id, 0, Vec2.Zero));
        }

        [Test]
        public void PassivesCountOnlyForTheirTags()
        {
            var warrior = PlayerStats.From(Gear.Wearing("copper_sword"), new[] { Warrior });
            var mage = PlayerStats.From(Gear.Wearing("copper_sword"), new[] { FireMage });

            Assert.AreEqual(120, warrior.MaxHealth, 0.001f);
            Assert.AreEqual(4, warrior.Damage, 0.001f, "the knight's passive is health and armour, not damage");
            Assert.AreEqual(4, mage.Damage, 0.001f, "fire damage does nothing for a plain sword swing");
            Assert.AreEqual(4 * 1.15f, mage.DamageFor(mage.ContextFor(Classes.Skill("fireball"))), 0.001f);
        }

        [Test]
        public void FlameBrandTurnsEveryAttackFire()
        {
            var both = new[] { Warrior, FireMage };
            var plain = PlayerStats.From(Gear.Wearing("copper_sword"), both);
            var branded = PlayerStats.From(Gear.Wearing("copper_sword"), both, new[] { Classes.Skill("flame_brand") });
            var whirlwind = Classes.Skill("whirlwind");

            Assert.AreEqual(SkillTag.Melee, plain.AttackTags);
            Assert.AreEqual(SkillTag.Melee | SkillTag.Fire, branded.AttackTags);
            Assert.AreEqual(4, plain.DamageFor(plain.ContextFor(whirlwind)), 0.001f);
            // The fire mage's fire 15% now counts for a melee skill.
            Assert.AreEqual(4 * 1.15f, branded.DamageFor(branded.ContextFor(whirlwind)), 0.001f);
            Assert.AreEqual(4 * 1.15f, branded.Damage, 0.001f);
        }

        [Test]
        public void WhirlwindHitsEveryoneAroundOnce()
        {
            var world = Room();
            var player = Kit(Learned(world.AddPlayer("a", Gear.Wearing("copper_sword"), Warrior)), "whirlwind");
            var near = new[] { new Vec2(1.2f, 0), new Vec2(-1.2f, 0), new Vec2(0, 1.5f) }
                .Select(offset => world.SpawnEnemy(Slime, player.Position + offset))
                .ToList();
            var far = world.SpawnEnemy(Slime, player.Position + new Vec2(4, 0));
            int slot = Slot(player, "whirlwind");

            Assert.IsTrue(world.UseSkill(player.Id, slot, Vec2.Zero));
            var events = world.TakeEvents();

            // 4 × 470% = 19, or 28 on a crit; one roll for every target.
            int dealt = Slime.Health - (int)near[0].Health;
            Assert.That(dealt, Is.EqualTo(19).Or.EqualTo(28));
            foreach (var enemy in near) Assert.AreEqual(Slime.Health - dealt, enemy.Health);
            Assert.AreEqual(Slime.Health, far.Health);
            Assert.AreEqual(3, events.Count(e => e.Type == SimEventType.Hit && e.Source == player.Id));
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.SkillUsed && e.Source == player.Id && e.Amount == slot));
        }

        [Test]
        public void SkillsCoolDownEachOnTheirOwn()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", null, Warrior));
            int whirlwind = Slot(player, "shield_bash");
            int warCry = Slot(player, "block_stance");

            Assert.IsTrue(world.UseSkill(player.Id, whirlwind, Vec2.Zero));
            Assert.IsFalse(world.UseSkill(player.Id, whirlwind, Vec2.Zero), "still cooling down");
            Assert.IsTrue(world.UseSkill(player.Id, warCry, Vec2.Zero), "another slot is ready");

            Run(world, player.Skills[whirlwind].CooldownTicks - 1);
            Assert.AreEqual(1, player.CooldownTicks(whirlwind));
            Assert.IsFalse(world.UseSkill(player.Id, whirlwind, Vec2.Zero));
            Run(world, 1);
            Assert.IsTrue(world.UseSkill(player.Id, whirlwind, Vec2.Zero));
        }

        [Test]
        public void FireballFliesPastPlayersAndBurstsOnTheFirstEnemy()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", Gear.Wearing("copper_staff"), FireMage));
            var friend = Learned(world.AddPlayer("b", null));
            Assert.IsTrue(world.MovePlayer(friend.Id, friend.Position + new Vec2(2, 0), new Vec2(1, 0), 10));
            var aimedAt = player.Position + new Vec2(5, 0);
            var target = world.SpawnEnemy(Dummy, aimedAt);
            var beside = world.SpawnEnemy(Dummy, player.Position + new Vec2(5, 1));
            var behind = world.SpawnEnemy(Dummy, player.Position + new Vec2(8, 0));

            Assert.IsTrue(world.UseSkill(player.Id, Slot(player, "fireball"), new Vec2(1, 0)));
            var events = Run(world, World.TicksPerSecond);

            // The staff's lowest roll is 3, raised by its own magic 30% and the fire mage's fire 15%: 3 × 145% × 30%
            // = 1.3, or 2 on a crit (fireball 30%, Docs/BalanceCheck.md). Everything in the burst takes the same roll (and the same burn after it).
            int dealt = events.First(e => e.Type == SimEventType.Hit && e.Target == target.Id).Amount;
            Assert.That(dealt, Is.EqualTo(1).Or.EqualTo(2));
            Assert.AreEqual(target.Health, beside.Health);
            Assert.AreEqual(Dummy.Health, behind.Health);
            Assert.AreEqual(friend.Stats.MaxHealth, friend.Health);
            var burst = events.Single(e => e.Type == SimEventType.Burst);
            Assert.AreEqual(player.Id, burst.Source);
            Assert.Less(Vec2.Distance(burst.Position, aimedAt), 1, "on the near side of the first enemy");
            Assert.IsEmpty(world.Projectiles);
        }

        [Test]
        public void FireballBurstsAtTheEndOfItsRangeOrOnAWall()
        {
            var world = Room(40);
            var player = Learned(world.AddPlayer("a", null, FireMage));
            int fireball = Slot(player, "fireball");

            world.UseSkill(player.Id, fireball, new Vec2(1, 0));
            var open = Run(world, World.TicksPerSecond * 2).Single(e => e.Type == SimEventType.Burst);
            Assert.AreEqual(10, Vec2.Distance(open.Position, player.Position), 0.5f);

            // The room's wall is 19 tiles down.
            Run(world, player.Skills[fireball].CooldownTicks);
            world.MovePlayer(player.Id, player.Position, new Vec2(0, -1), 1);
            Assert.IsTrue(world.UseSkill(player.Id, fireball, Vec2.Zero), "aims the way the player faces");
            var walled = Run(world, World.TicksPerSecond * 2).Single(e => e.Type == SimEventType.Burst);
            Assert.Less(walled.Position.Y, player.Position.Y);
        }

        [Test]
        public void IronSkinLastsItsDuration()
        {
            var world = Room();
            var player = Kit(Learned(world.AddPlayer("a", Gear.Wearing("copper_sword"), Warrior)), "iron_skin");
            int slot = Slot(player, "iron_skin");
            float regen = player.Stats.HealthRegen;

            Assert.IsTrue(world.UseSkill(player.Id, slot, Vec2.Zero));
            Assert.IsTrue(player.HasBuff(slot));
            Assert.AreEqual(regen + 6, player.Stats.HealthRegen, 0.001f, "HealthRegen+6");

            Run(world, player.Skills[slot].DurationTicks);

            Assert.IsFalse(player.HasBuff(slot));
            Assert.AreEqual(regen, player.Stats.HealthRegen, 0.001f);
        }

        [Test]
        public void FallingEndsBuffs()
        {
            var world = Room(14, Monsters.Brute);
            var player = Kit(Learned(world.AddPlayer("a", null, Warrior)), "iron_skin");
            int slot = Slot(player, "iron_skin");
            world.UseSkill(player.Id, slot, Vec2.Zero);
            world.SpawnEnemy(Monsters.Brute.Monsters[0], player.Position + new Vec2(1, 0));

            Run(world, World.TicksPerSecond);

            Assert.IsTrue(player.IsDead);
            Assert.IsFalse(player.HasBuff(slot));
            Assert.AreEqual(1, player.Stats.Damage, 0.001f);
            Assert.IsFalse(world.UseSkill(player.Id, Slot(player, "shield_bash"), Vec2.Zero), "the fallen cannot use skills");
        }

        [Test]
        public void SkillsHurtBosses()
        {
            var world = new World(Maps.Room(40), TileMap.Center(20, 16), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(Bosses.Shipped.Bosses[0], TileMap.Center(20, 26), 8);
            var player = Learned(world.AddPlayer("a", null, FireMage));
            Assert.AreEqual(BossState.Dormant, boss.State);
            // Asleep it takes no blow (Docs/BossEncounters.md 2절): woken first, its entrance over.
            player.Position = TileMap.Center(20, 20);
            world.Step();
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            boss.State = BossState.Recover;

            world.UseSkill(player.Id, Slot(player, "fireball"), new Vec2(0, 1));
            Run(world, World.TicksPerSecond);

            Assert.AreNotEqual(BossState.Dormant, boss.State);
            Assert.Less(boss.Health, boss.MaxHealth);
        }
    
        [Test]
        public void SummonAndVolleySheetErrors()
        {
            var data = ClassSheet.Parse(
                Classes.ClassesHeader + "caller,부르는 이,,\n",
                Classes.SkillsHeader.Replace("duration,", "duration,count,") +
                "call,부르기,caller,summon,summon,40,10,,5,6,,2,,,\n" +
                "rain,화살비,caller,projectile,ranged,50,3,,10,8,,9,,,\n");

            AssertError(data, "skills.csv 2행", "summon", "duration");
            AssertError(data, "skills.csv 3행", "count");
        }

        [Test]
        public void VolleyFansItsArrowsOutAroundTheAim()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", Gear.Wearing("copper_bow"), Archer));
            var ahead = world.SpawnEnemy(Dummy, player.Position + new Vec2(5, 0));
            // 24 degrees off the aim, where the outermost arrows go.
            var aside = world.SpawnEnemy(Dummy, player.Position + new Vec2(5 * 0.9135f, 5 * 0.4067f));

            Assert.IsTrue(world.UseSkill(player.Id, Slot(player, "volley"), new Vec2(1, 0)));
            Assert.AreEqual(5, world.Projectiles.Count);
            var angles = world.Projectiles.Select(p => MathF.Atan2(p.Velocity.Y, p.Velocity.X) * 180 / MathF.PI).OrderBy(a => a).ToList();
            for (int i = 0; i < 5; i++) Assert.AreEqual(-24 + 12 * i, angles[i], 0.01f);

            Run(world, World.TicksPerSecond);
            Assert.Less(ahead.Health, Dummy.Health);
            Assert.Less(aside.Health, Dummy.Health);
            Assert.IsEmpty(world.Projectiles);
        }

        [Test]
        public void SpiritsGoAfterEnemiesNearTheirPlayerAndTheirHitsCountAsThePlayers()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", Gear.Wearing("copper_sword"), Summoner));
            var near = world.SpawnEnemy(Dummy, player.Position + new Vec2(4, 0));
            var far = world.SpawnEnemy(Dummy, player.Position + new Vec2(-10, 0));
            int slot = Slot(player, "spirits");

            Assert.IsTrue(world.UseSkill(player.Id, slot, Vec2.Zero));
            Assert.AreEqual(2, world.Minions.Count);
            Assert.IsTrue(world.Minions.All(m => m.OwnerId == player.Id && m.Slot == slot));
            var events = Run(world, World.TicksPerSecond * 3);

            Assert.Less(near.Health, Dummy.Health);
            Assert.AreEqual(Dummy.Health, far.Health, "beyond the skill's 7 tiles from the player");
            var hits = events.Where(e => e.Type == SimEventType.Hit && e.Target == near.Id).ToList();
            Assert.IsNotEmpty(hits);
            Assert.IsTrue(hits.All(e => e.Source == player.Id && e.Cause == slot + 1));
            // The sword's lowest roll is 4, raised by the summoner's summon 20%: 4 × 120% × 15% = 0.7, which lands as 1, more on a crit.
            Assert.IsTrue(hits.All(e => e.Amount >= 1 && e.Amount <= 2), string.Join(", ", hits.Select(e => e.Amount)));
            Assert.IsTrue(events.Any(e => e.Type == SimEventType.Attack && world.Minions.Any(m => m.Id == e.Source)));
            Assert.IsTrue(world.Minions.All(m => Vec2.Distance(m.Position, near.Position) < 1.2f), "close to what they strike");
        }

        [Test]
        public void SpiritsFollowTheirPlayerAndLeaveWhenTheirTimeIsUp()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", null, Summoner));
            int slot = Slot(player, "spirits");
            world.UseSkill(player.Id, slot, Vec2.Zero);
            var first = world.Minions.Select(m => m.Id).ToList();

            var moved = player.Position + new Vec2(3, 0);
            for (int i = 0; i < 10; i++)
            {
                world.MovePlayer(player.Id, player.Position + new Vec2(0.3f, 0), new Vec2(1, 0), 3);
                Run(world, 3);
            }
            Assert.AreEqual(moved.X, player.Position.X, 0.01f);
            // They catch up and drift loosely around the player, each on its own.
            Run(world, World.TicksPerSecond * 3);
            Assert.IsTrue(world.Minions.All(m => Vec2.Distance(m.Position, player.Position) < World.WanderFar + 1), "near the player");

            var events = Run(world, player.Skills[slot].DurationTicks - World.TicksPerSecond * 4);
            Assert.IsEmpty(world.Minions);
            CollectionAssert.AreEquivalent(first, events.Where(e => e.Type == SimEventType.Died).Select(e => e.Source));
        }

        [Test]
        public void SummoningAgainSendsTheOldSpiritsAway()
        {
            var data = ClassSheet.Parse(
                Classes.ClassesHeader + "caller,부르는 이,,\n",
                Classes.SkillsHeader.Replace("duration,", "duration,count,") + "call,부르기,caller,summon,summon,40,1,,5,6,10,3,,,\n");
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            var world = Room();
            var player = Learned(world.AddPlayer("a", null, data.Find("caller")));
            world.UseSkill(player.Id, 0, Vec2.Zero);
            var first = world.Minions.Select(m => m.Id).ToList();
            Assert.AreEqual(3, first.Count);

            Run(world, World.TicksPerSecond);
            Assert.IsTrue(world.UseSkill(player.Id, 0, Vec2.Zero));
            var events = world.TakeEvents();
            Assert.AreEqual(3, world.Minions.Count);
            CollectionAssert.IsEmpty(world.Minions.Select(m => m.Id).Intersect(first));
            CollectionAssert.AreEquivalent(first, events.Where(e => e.Type == SimEventType.Died).Select(e => e.Source));
        }

        [Test]
        public void SpiritsLeaveDormantBossesAlone()
        {
            var world = new World(Maps.Room(40), TileMap.Center(20, 16), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 });
            var boss = world.PlaceBoss(Bosses.Shipped.Bosses[0], TileMap.Center(20, 20), 2);
            var player = Learned(world.AddPlayer("a", null, Summoner));
            world.UseSkill(player.Id, Slot(player, "spirits"), Vec2.Zero);

            Run(world, World.TicksPerSecond * 2);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.AreEqual(boss.MaxHealth, boss.Health);
        }

        [Test]
        public void SpiritsLeaveWithTheirFallenPlayer()
        {
            var world = Room(14, Monsters.Brute);
            var player = Learned(world.AddPlayer("a", null, Summoner));
            world.UseSkill(player.Id, Slot(player, "spirits"), Vec2.Zero);
            world.SpawnEnemy(Monsters.Brute.Monsters[0], player.Position + new Vec2(1, 0));

            Run(world, World.TicksPerSecond);

            Assert.IsTrue(player.IsDead);
            Assert.IsEmpty(world.Minions);
        }
    
        [Test]
        public void TwoClassesEachKeepTheirWholePassive()
        {
            // The class overhaul (2026-11-29, Docs/ClassOverhaul.md): two classes at most, each passive in full.
            Assert.AreEqual(2, ClassRules.DefaultMaxClasses);
            Assert.AreEqual(1f, ClassRules.PassiveShare(2));

            var world = Room();
            var one = Learned(world.AddPlayer("a", null, Warrior));
            var two = Learned(world.AddPlayer("b", null, Warrior, FireMage));
            float bare = Learned(world.AddPlayer("c", null)).Stats.MaxHealth;
            Assert.AreEqual(bare * 1.2f, one.Stats.MaxHealth, 0.01f, "MaxHealth+20%");
            Assert.AreEqual(bare * 1.2f, two.Stats.MaxHealth, 0.01f, "the warrior's whole 20% with another class");
            // Four skills of each (the eight slots, 2026-12-03) until a player picks.
            CollectionAssert.AreEqual(new[] { "shield_bash", "block_stance", "taunt", "charge", "fireball", "flame_brand", "fire_ring", "burning_ground" }, two.Skills.Select(s => s.Id));
            Assert.AreEqual(22, ClassRules.AllSkillsFor(two.Classes).Count, "the knight's eleven and the pyromancer's eleven to pick the eight from");
        }

        [Test]
        public void SkillsCanBeReorderedAnywhereAndKeepTheirCooldowns()
        {
            var world = Room();
            var player = Learned(world.AddPlayer("a", null, Warrior, FireMage));
            CollectionAssert.AreEqual(new[] { "shield_bash", "block_stance", "taunt", "charge", "fireball", "flame_brand", "fire_ring", "burning_ground" }, player.Skills.Select(s => s.Id));
            world.UseSkill(player.Id, Slot(player, "shield_bash"), Vec2.Zero);
            int cooling = player.CooldownTicks(0);

            // Indexes into every skill the two have: the knight's eleven (shield_bash 0, block_stance 1, ...), then the
            // pyromancer's (fireball 11, flame_brand 12, fire_ring 13, burning_ground 14, ignite 15, meteor 16, ...).
            // Four picked of the eight slots: they go in front and the defaults fill the rest (as an old save's four do).
            Assert.IsTrue(world.ChangeClasses(player.Id, player.Classes, new[] { 11, 0, 12, 1 }));
            CollectionAssert.AreEqual(new[] { "fireball", "shield_bash", "flame_brand", "block_stance", "taunt", "charge", "fire_ring", "burning_ground" },
                player.Skills.Select(s => s.Id));
            CollectionAssert.AreEqual(new[] { 11, 0, 12, 1, 2, 3, 13, 14 }, player.SkillOrder);
            Assert.AreEqual(cooling, player.CooldownTicks(1), "the shield bash's cooldown went with it");
            Assert.AreEqual(0, player.CooldownTicks(0));

            // A skill not in the slots can take one: meteor in place of block_stance.
            Assert.IsTrue(world.ChangeClasses(player.Id, player.Classes, new[] { 11, 0, 12, 16 }));
            CollectionAssert.AreEqual(new[] { "fireball", "shield_bash", "flame_brand", "meteor", "block_stance", "taunt", "charge", "fire_ring" },
                player.Skills.Select(s => s.Id));
            Assert.AreEqual(Slot(player, "meteor"), 3);
            Assert.Greater(player.CooldownTicks(3), 0, "a skill new to the slots starts cooling down");

            Assert.IsTrue(world.ChangeClasses(player.Id, player.Classes, new[] { 0, 0, 1, 2 }), "the same skill twice: the defaults");
            CollectionAssert.AreEqual(new[] { "shield_bash", "block_stance", "taunt", "charge", "fireball", "flame_brand", "fire_ring", "burning_ground" }, player.Skills.Select(s => s.Id));
        }

        [Test]
        public void ClassSlotsOpenAtLevelsOneAndTwentyFive()
        {
            Assert.AreEqual(1, ClassRules.SlotsAt(1));
            Assert.AreEqual(1, ClassRules.SlotsAt(24));
            Assert.AreEqual(2, ClassRules.SlotsAt(25));
            Assert.AreEqual(2, ClassRules.SlotsAt(50));
            Assert.AreEqual(1, ClassRules.SlotsAt(30, max: 1), "a host may allow fewer");
            Assert.AreEqual(25, ClassRules.NextSlotLevel(3));
            Assert.AreEqual(0, ClassRules.NextSlotLevel(25), "all open");
        }

        [Test]
        public void AClassIsPickedIntoAnOpenSlotFreeAndAnywhere()
        {
            // 2026-11-09, the owner's call: no class at the start; one picked in the game, more as the level opens slots.
            var world = new World(Maps.Room(30), TileMap.Center(15, 15), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var player = world.AddPlayer("a", null);
            CollectionAssert.IsEmpty(player.Classes);
            CollectionAssert.IsEmpty(player.Skills, "no class, no skills: basic attacks only");

            Assert.IsTrue(world.ChangeClasses(player.Id, new[] { Warrior }, null), "the first, with no workbench and no coins");
            CollectionAssert.AreEqual(new[] { "shield_bash" }, player.Skills.Select(s => s.Id), "its first skill comes with it");
            Assert.AreEqual(0, player.SkillPoints, "and costs no point");
            Assert.IsFalse(world.ChangeClasses(player.Id, new[] { Warrior, FireMage }, null), "one slot at level 1");

            player.Experience = Leveling.TotalFor(24);
            Assert.IsFalse(world.ChangeClasses(player.Id, new[] { Warrior, FireMage }, null), "a second waits for 25");
            player.Experience = Leveling.TotalFor(25);
            int version = player.InventoryVersion;
            Assert.IsTrue(world.ChangeClasses(player.Id, new[] { Warrior, FireMage }, null), "a second at level 25, free");
            Assert.Greater(player.InventoryVersion, version, "the new first skill's rank goes out with the bag though no coins changed hands");
            CollectionAssert.AreEqual(new[] { "shield_bash", "fireball" }, player.Skills.Select(s => s.Id));
            player.Experience = Leveling.TotalFor(50);
            Assert.IsFalse(world.ChangeClasses(player.Id, new[] { Warrior, FireMage, Archer }, null), "two at most");
            Assert.AreEqual(2, player.Classes.Count);
        }

        [Test]
        public void GivingAClassUpTakesAWorkbenchAndCoinsAndTheSkillsThatStayKeepTheirState()
        {
            // With the loot sheets, so changing classes asks for coins.
            var world = new World(Maps.Room(30), TileMap.Center(15, 15), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var player = Learned(world.AddPlayer("a", null, Warrior));
            player.Experience = Leveling.TotalFor(25);
            Assert.IsFalse(world.ChangeClasses(player.Id, new[] { FireMage }, null), "giving the warrior up: no workbench near");
            Assert.AreSame(Warrior, player.Classes.Single());

            world.UseSkill(player.Id, Slot(player, "block_stance"), Vec2.Zero);
            Assert.IsTrue(player.HasBuff(Slot(player, "block_stance")));
            // Taking a class into the open second slot is free anywhere (2026-11-09).
            var coin = Gear.Data.FindMaterial(World.Coin);
            Assert.IsTrue(world.ChangeClasses(player.Id, new[] { FireMage, Warrior }, null), "a second class, free, no workbench");
            Assert.AreEqual(0, player.Inventory.CountOf(coin));
            // Only learned skills take slots: of the fire mage's, the free fireball; the warrior's fill the rest.
            CollectionAssert.AreEqual(new[] { "fireball", "shield_bash", "block_stance", "taunt", "charge", "guardian_oath", "whirlwind", "counter_strike" },
                player.Skills.Select(s => s.Id));
            Assert.AreEqual(Classes.Skill("fireball").CooldownTicks, player.CooldownTicks(0), "a new skill starts as if just used");
            Assert.IsTrue(player.HasBuff(2), "the block stance stayed, buff and all");

            // Giving one up for another is a change: beside a workbench, for coins (2026-11-09).
            int x = TileMap.Cell(player.Position.X) + 1;
            int y = TileMap.Cell(player.Position.Y);
            Assert.IsFalse(world.ChangeClasses(player.Id, new[] { Archer, Warrior }, null), "no workbench near");
            world.Map[x, y] = TileType.Workbench;
            Assert.IsFalse(world.ChangeClasses(player.Id, new[] { Archer, Warrior }, null), "no coins");
            Assert.IsTrue(world.ChangeClasses(player.Id, new[] { Warrior, FireMage }, null), "reordering is free");
            player.Inventory.AddMaterial(coin, ClassRules.ChangeCoins(player.Level) + 3);
            Assert.IsTrue(world.ChangeClasses(player.Id, new[] { Archer, Warrior }, null));
            Assert.AreEqual(3, player.Inventory.CountOf(coin));
            CollectionAssert.AreEqual(new[] { Archer, Warrior }, player.Classes);
        }
}
}

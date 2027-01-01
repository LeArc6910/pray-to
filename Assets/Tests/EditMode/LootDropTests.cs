using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class LootDropTests
    {
        static readonly MonsterDefinition Slime = Monsters.Shipped.Find("slime");

        static World Room(int size = 14, MonsterData monsters = null) =>
            new World(Maps.Room(size), TileMap.Center(size / 2, size / 2), monsters ?? Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);

        // A monster that always drops an item and a rune, and dies to one sword hit.
        static readonly MonsterData Pinata = MonsterSheet.Parse(
            Monsters.Header.TrimEnd('\n') + ",drop_chance,rune_chance\npinata,피냐타,1,1,0,0,1,0.4,0,0.5,1,1,1,100,100\n");

        static void Kill(World world, Player player, MonsterDefinition monster)
        {
            world.SpawnEnemy(monster, player.Position + new Vec2(1.2f, 0));
            world.MovePlayer(player.Id, player.Position, new Vec2(1, 0), 1);
            world.SetAttacking(player.Id, true);
            world.Step();
            world.SetAttacking(player.Id, false);
            for (int i = 0; i < World.Ticks(0.5f); i++) world.Step();
        }

        // What a boss, an elite or a summoner calls gives no items, runes, coins or experience, so a caller left alive is not a farm (2026-11-29).
        [Test]
        public void SummonsDropNothing()
        {
            var pinata = Pinata.Find("pinata");
            var world = Room(monsters: Pinata);
            var player = world.AddPlayer("a", null);
            for (int i = 0; i < 20; i++)
            {
                var called = world.SpawnEnemy(pinata, player.Position + new Vec2(1.2f, 0));
                // A boss's summon, then an elite's or a summoner's call (2026-11-29: "정예 졸개도 보상 없게").
                if (i % 2 == 0) called.FromBoss = true;
                else called.Called = true;
                world.Hurt(called, player, 1000);
                world.Step();
            }
            Assert.AreEqual(0, world.GroundLoot.Count, "no items, runes or coins");
            Assert.AreEqual(0, player.Experience, "no experience");

            var wild = world.SpawnEnemy(pinata, player.Position + new Vec2(1.2f, 0));
            world.Hurt(wild, player, 1000);
            world.Step();
            Assert.Greater(world.GroundLoot.Count, 0, "the same monster from the field still drops");
            Assert.Greater(player.Experience, 0);
        }

        [Test]
        public void ShippedSheetsGiveSlimesAndTheBossSomethingToDrop()
        {
            Assert.Greater(Slime.DropChance, 0);
            Assert.Greater(Slime.RuneChance, 0);
            var warden = Bosses.Shipped.Find("cave_warden");
            Assert.Greater(warden.DropCount, 0);
            Assert.AreEqual(10, warden.DropLevel, "the first boss opens the iron step");
            Assert.AreEqual(Rarity.Rare, warden.DropRarity);
        }

        [Test]
        public void MonstersDropAtTheirChance()
        {
            var world = Room();
            // Dressed well past the slimes' band, so the odd bite of one does not fell them (Docs/Difficulty.md).
            var player = world.AddPlayer("a", Gear.Wearing("obsidian_sword", "obsidian_armor", "obsidian_helmet"));

            // Few enough that the ground never fills (World keeps 200 things lying about and drops the oldest).
            int kills = 250;
            for (int i = 0; i < kills; i++)
            {
                world.SpawnEnemy(Slime, player.Position + new Vec2(1.2f, 0));
                world.MovePlayer(player.Id, player.Position, new Vec2(1, 0), 1);
                world.SetAttacking(player.Id, true);
                for (int t = 0; t < 20 && world.Enemies.Count > 0; t++) world.Step();
            }

            int items = world.GroundLoot.Count(l => l.Item != null) + player.Inventory.Items.Count;
            int runes = world.GroundLoot.Count(l => l.Rune != null) + player.Inventory.Runes.Values.Sum();
            Assert.That(items / (double)kills, Is.InRange(0.14, 0.26), "about 20%");
            Assert.That(runes / (double)kills, Is.InRange(0.03, 0.10), "about 6%");
        }

        [Test]
        public void DropsArePickedUpByWalkingOverThem()
        {
            var world = Room(monsters: Pinata);
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            Kill(world, player, Pinata.Find("pinata"));
            // Close enough already: the scatter keeps drops within a tile of where the monster stood.
            var events = new List<SimEvent>();
            for (int i = 0; i < 30 && world.GroundLoot.Count > 0; i++)
            {
                var next = world.GroundLoot[0].Position;
                world.MovePlayer(player.Id, next, new Vec2(1, 0), 10);
                world.Step();
                events.AddRange(world.TakeEvents());
            }

            Assert.AreEqual(0, world.GroundLoot.Count);
            Assert.AreEqual(1, player.Inventory.Items.Count);
            Assert.AreEqual(1, player.Inventory.Runes.Values.Sum());
            Assert.AreNotEqual(0, player.Inventory.Items[0].Id, "items get an id when they appear");
            // The item and the rune, and coins or essence besides when the roll gives them.
            Assert.GreaterOrEqual(events.Count(e => e.Type == SimEventType.Pickup && e.Source == player.Id), 2);
        }

        [Test]
        public void AFullBagLeavesItemsOnTheFloorButStillTakesRunes()
        {
            var world = Room();
            var player = world.AddPlayer("a", null);
            for (int i = 0; i < Inventory.Capacity; i++) player.Inventory.TryAdd(Gear.Plain("copper_ring"));
            world.DropItem(Gear.Plain("copper_sword"), player.Position);
            world.DropRune(Gear.Data.FindRune("ember"), player.Position);

            world.Step();

            Assert.AreEqual(1, world.GroundLoot.Count);
            Assert.IsNotNull(world.GroundLoot[0].Item);
            Assert.AreEqual(1, player.Inventory.CountOf(Gear.Data.FindRune("ember")));
        }

        [Test]
        public void BeatingTheBossDropsRareNextStepGearForEachPlayerAndRaisesLaterDrops()
        {
            var world = new World(Maps.Room(40), TileMap.Center(20, 20), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data);
            var definition = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",drop_count,drop_level,drop_rarity,rune_count\n" +
                "dummy,허수아비,10,0,0,2,1,,1,3,10,2,10,rare,1\n",
                Bosses.AttacksHeader + "dummy,a,가,,circle,nearest,1,1,1,,,,1,,,1,1,\n").Find("dummy");
            var boss = world.PlaceBoss(definition, TileMap.Center(20, 20), 8);
            var alice = world.AddPlayer("a", Gear.Wearing("iron_sword"));
            var bob = world.AddPlayer("b", null);
            world.MovePlayer(alice.Id, boss.Position + new Vec2(0, -2), new Vec2(0, 1), 10);
            world.MovePlayer(bob.Id, boss.Position + new Vec2(0, 2), new Vec2(0, -1), 10);

            Assert.AreEqual(1, world.ProgressLevel);
            world.SetAttacking(alice.Id, true);
            for (int i = 0; i < 90 && world.Bosses.Count > 0 && !boss.IsDead; i++) world.Step();

            Assert.IsTrue(boss.IsDead);
            Assert.AreEqual(10, world.ProgressLevel);
            var items = world.GroundLoot.Where(l => l.Item != null).Select(l => l.Item).Concat(alice.Inventory.Items).Concat(bob.Inventory.Items).ToList();
            Assert.AreEqual(4, items.Count, "two for each of the two players");
            Assert.IsTrue(items.All(i => i.Level == 10 && i.Rarity >= Rarity.Rare && i.Base.Level == 10));
        }

        [Test]
        public void EquippingSwapsWithTheWornItemInPlace()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var worn = player.Equipment[ItemSlot.Weapon];
            var ring = world.DropItem(Gear.Plain("copper_ring"), player.Position).Item;
            var iron = world.DropItem(Gear.Plain("iron_sword"), player.Position).Item;
            world.Step();
            int version = player.InventoryVersion;

            Assert.IsFalse(world.EquipItem(player.Id, iron.Id), "iron asks for level 5");
            world.GainExperience(player, Leveling.TotalFor(5));
            Assert.IsTrue(world.EquipItem(player.Id, iron.Id));

            Assert.AreSame(iron, player.Equipment[ItemSlot.Weapon]);
            CollectionAssert.AreEqual(new[] { ring, worn }, player.Inventory.Items);
            Assert.AreEqual(9 * (1 + Leveling.DamageAt(5) / 100f), player.Stats.Damage, 0.001f, "the sword's 9, and what four levels add");
            Assert.Greater(player.InventoryVersion, version);
            Assert.IsFalse(world.EquipItem(player.Id, iron.Id), "already worn, not in the bag");
        }

        [Test]
        public void UnequippingNeedsRoomInTheBag()
        {
            var world = Room();
            var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));

            Assert.IsTrue(world.UnequipItem(player.Id, ItemSlot.Weapon));
            Assert.IsNull(player.Equipment[ItemSlot.Weapon]);
            Assert.AreEqual(1, player.Stats.Damage, 0.001f, "bare hands");

            world.EquipItem(player.Id, player.Inventory.Items[0].Id);
            for (int i = 0; i < Inventory.Capacity; i++) player.Inventory.TryAdd(Gear.Plain("copper_ring"));
            Assert.IsFalse(world.UnequipItem(player.Id, ItemSlot.Weapon));
            Assert.IsNotNull(player.Equipment[ItemSlot.Weapon]);
        }

        [Test]
        public void RunesGoIntoTheFirstEmptySocketAndCanCompleteARuneword()
        {
            var world = Room();
            var player = world.AddPlayer("a", null);
            var sword = world.DropItem(Gear.Plain("copper_sword", sockets: 2), player.Position).Item;
            world.DropRune(Gear.Data.FindRune("wind"), player.Position);
            world.DropRune(Gear.Data.FindRune("spark"), player.Position);
            world.Step();
            world.EquipItem(player.Id, sword.Id);

            Assert.IsTrue(world.InsertRune(player.Id, sword.Id, Gear.Data.FindRune("wind")));
            Assert.IsFalse(world.InsertRune(player.Id, sword.Id, Gear.Data.FindRune("wind")), "no wind rune left");
            Assert.IsTrue(world.InsertRune(player.Id, sword.Id, Gear.Data.FindRune("spark")));

            Assert.AreEqual("storm", sword.Runeword?.Id);
            Assert.AreEqual(0, player.Inventory.Runes.Count);
            // Increases add up: the wind rune's 6% and the runeword's 10%.
            Assert.AreEqual(2 * (1 + 0.06f + 0.10f), player.Stats.AttacksPerSecond, 0.01f, "the runeword counts once it is worn");
        }

        [Test]
        public void DiscardedItemsLandInFrontAndAreNotPickedStraightBackUp()
        {
            var world = Room();
            var player = world.AddPlayer("a", null);
            var ring = world.DropItem(Gear.Plain("copper_ring"), player.Position).Item;
            world.Step();
            world.MovePlayer(player.Id, player.Position, new Vec2(1, 0), 1);

            Assert.IsTrue(world.DiscardItem(player.Id, ring.Id));
            Assert.AreEqual(0, player.Inventory.Items.Count);
            var loot = world.GroundLoot.Single();
            Assert.Greater(loot.Position.X, player.Position.X + 1);

            world.MovePlayer(player.Id, loot.Position, new Vec2(1, 0), 10);
            world.Step();
            Assert.AreEqual(0, player.Inventory.Items.Count, "too soon");
            for (int i = 0; i < World.Ticks(5); i++) world.Step();
            Assert.AreEqual(1, player.Inventory.Items.Count);
        }

        [Test]
        public void ItemRarityOnGearImprovesDropsFromKills()
        {
            double RareShare(params Item[] gear)
            {
                var equipment = new Equipment();
                foreach (var item in gear) equipment.Equip(item);
                var world = Room(monsters: Pinata);
                var player = world.AddPlayer("a", equipment);

                // Every item seen as it lands, since the floor only keeps the newest few hundred.
                var dropped = new Dictionary<int, Rarity>();
                for (int i = 0; i < 1500; i++)
                {
                    Kill(world, player, Pinata.Find("pinata"));
                    foreach (var item in world.GroundLoot.Where(l => l.Item != null).Select(l => l.Item).Concat(player.Inventory.Items))
                    {
                        dropped[item.Id] = item.Rarity;
                    }
                }
                return dropped.Values.Count(r => r >= Rarity.Rare) / (double)dropped.Count;
            }

            var luckyRing = Gear.Plain("copper_ring", 0, Rarity.Uncommon, Gear.Affix("lucky", 200));
            double plain = RareShare(Gear.Plain("copper_sword"));
            double lucky = RareShare(Gear.Plain("copper_sword"), luckyRing);

            // 8% of drops are rare or better without the bonus, 15% with +200%.
            Assert.That(plain, Is.InRange(0.06, 0.10));
            Assert.That(lucky, Is.InRange(0.12, 0.18));
        }
            [Test]
        public void BossesHaveLegendariesThatNeverDropAtRandom()
        {
            Assert.IsTrue(Gear.Data.Success, string.Join("\n", Gear.Data.Errors));
            var generator = new LootGenerator(Gear.Data);
            foreach (string boss in new[] { "cave_warden", "crystal_queen", "lava_titan" })
            {
                var legendaries = generator.LegendariesOf(boss).ToList();
                Assert.AreEqual(3, legendaries.Select(b => b.Slot).Distinct().Count(), boss + ": a three-piece set (Docs/Gear.md), its weapon of several kinds (Docs/WeaponTable.md)");
                Assert.IsTrue(legendaries.All(b => b.LegendaryChance > 0 && b.RequiredLevel == b.Level), boss);
            }
            for (int level = 1; level <= 40; level++) Assert.IsFalse(generator.BasesAt(level).Any(b => b.IsLegendary), $"level {level}");

            var maul = Gear.Data.FindBase("warden_maul");
            var item = generator.RollLegendary(maul, new GameRandom(3));
            Assert.AreEqual(Rarity.Legendary, item.Rarity);
            Assert.AreEqual(maul.MaxSockets, item.Sockets.Count, "every socket open");
            Assert.AreEqual(0, item.Affixes.Count);
            Assert.AreEqual(maul.Implicits.Count, item.Implicits.Count);
            Assert.AreEqual("[전설] 수호자의 바위망치 (레벨 10)", ItemText.Describe(item)[0]);

            var broken = TestLoot.Parse(TestLoot.Bases.Replace("weight\n", "weight,tool,legendary,chance,require\n") + "odd,이상한 검,weapon,1,melee,Damage+1~2,1,0,,dummy,0,\n");
            TestLoot.AssertError(broken, "chance");
            string Odd(string chance) => TestLoot.Bases.Replace("weight\n", "weight,tool,legendary,chance,require\n") + $"odd,이상한 검,weapon,1,melee,Damage+1~2,1,0,,dummy,{chance},\n";
            TestLoot.AssertError(TestLoot.Parse(Odd("12.25")), "chance");
            Assert.AreEqual(12.5f, TestLoot.Parse(Odd("12.5")).FindBase("odd").LegendaryChance);
        }

        [Test]
        public void ABossDropsItsLegendariesAndEveryoneLevelsUp()
        {
            var bases = TestLoot.Bases.Replace("weight\n", "weight,tool,legendary,chance,require\n") + "dummy_blade,허수아비의 칼,weapon,10,melee,Damage+20,2,0,,dummy,100,\n";
            var loot = TestLoot.Parse(bases);
            Assert.IsTrue(loot.Success, string.Join("\n", loot.Errors));
            var world = new World(Maps.Room(40), TileMap.Center(20, 20), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, loot);
            var definition = Bosses.Parse(
                Bosses.BossesHeader.TrimEnd('\n') + ",drop_count,drop_level,drop_rarity,rune_count\n" +
                "dummy,허수아비,10,0,0,2,1,,1,3,10,0,10,rare,0\n",
                Bosses.AttacksHeader + "dummy,a,가,,circle,nearest,1,1,1,,,,1,,,1,1,\n").Find("dummy");
            var boss = world.PlaceBoss(definition, TileMap.Center(20, 20), 8);
            var alice = world.AddPlayer("a", Gear.Wearing("copper_sword"));
            var bob = world.AddPlayer("b", null);
            world.MovePlayer(alice.Id, boss.Position + new Vec2(0, -2), new Vec2(0, 1), 10);
            world.MovePlayer(bob.Id, boss.Position + new Vec2(0, 2), new Vec2(0, -1), 10);
            float health = alice.Stats.MaxHealth;

            world.SetAttacking(alice.Id, true);
            var events = new List<SimEvent>();
            for (int i = 0; i < 300 && !boss.IsDead; i++)
            {
                world.Step();
                events.AddRange(world.TakeEvents());
            }

            Assert.IsTrue(boss.IsDead);
            var blades = world.GroundLoot.Where(l => l.Item != null).Select(l => l.Item).Concat(alice.Inventory.Items).Concat(bob.Inventory.Items)
                .Where(i => i.Base.Id == "dummy_blade").ToList();
            Assert.AreEqual(2, blades.Count, "one for each fighter at 100%");
            Assert.IsTrue(blades.All(i => i.Rarity == Rarity.Legendary));
            foreach (var player in new[] { alice, bob })
            {
                Assert.AreEqual(Leveling.ForBoss(definition), player.Experience, "the boss's experience to each fighter");
                Assert.AreEqual(Leveling.LevelFor(Leveling.ForBoss(definition)), player.Level);
                Assert.IsTrue(events.Count(e => e.Type == SimEventType.LevelUp && e.Source == player.Id) == player.Level - 1);
            }
            Assert.AreEqual(health + Leveling.HealthAt(alice.Level), alice.Stats.MaxHealth, 0.01f, "more health a level");
        }

        // Every boss, the pair too, as it first is and awakened: 25% of its gear is Epic and the rest Rare (2027-01-01).
        [Test]
        public void EveryBossDropsEpicGearAtItsOwnChance([Values(0, 3)] int awakening)
        {
            int all = 0, epic = 0;
            foreach (var definition in Bosses.Shipped.Bosses)
            {
                var world = Room(40);
                var boss = world.PlaceBoss(definition, TileMap.Center(20, 20), 12);
                world.ForceAwakening(boss, awakening);
                int last = 0, mine = 0;
                for (int i = 0; i < 60; i++)
                {
                    world.DropFrom(boss);
                    // Legendaries have chances of their own. Only what fell this time: the floor keeps 200 things.
                    var gear = world.GroundLoot.Where(l => l.Id > last && l.Item != null && l.Item.Rarity != Rarity.Legendary).Select(l => l.Item).ToList();
                    last = world.GroundLoot.Max(l => l.Id);
                    Assert.AreEqual(definition.DropCount, gear.Count, definition.Id);
                    Assert.IsTrue(gear.All(item => item.Rarity == Rarity.Rare || item.Rarity == Rarity.Epic), definition.Id);
                    all += gear.Count;
                    mine += gear.Count(item => item.Rarity == Rarity.Epic);
                }
                Assert.Greater(mine, 0, $"{definition.Id}: none in 60 kills");
                epic += mine;
            }
            Assert.That(epic / (double)all, Is.InRange(0.23, 0.27));
        }

        // 2027-01-01, "전설 확률을 지금의 절반 정도로": a boss's 25% is 12.5% and its 10% is 5%. Elites and rifts keep theirs.
        [Test]
        public void OnlyTheBossesLegendariesAreHalfAsLikely()
        {
            var legendaries = Gear.Data.Bases.Where(b => b.IsLegendary).ToList();
            var bosses = legendaries.Where(b => Bosses.Shipped.Bosses.Any(d => d.Id == b.Legendary)).ToList();
            CollectionAssert.AreEquivalent(new[] { 12.5f, 5f }, bosses.Select(b => b.LegendaryChance).Distinct());
            Assert.IsTrue(bosses.Where(b => b.SetId.Length > 0).All(b => b.LegendaryChance == 12.5f), "every set piece");
            Assert.IsTrue(legendaries.Where(b => b.IsEliteUnique).All(b => b.LegendaryChance == 10), "elites");
            var rifts = legendaries.Except(bosses).Where(b => !b.IsEliteUnique).ToList();
            Assert.IsTrue(rifts.All(b => b.Legendary.StartsWith("rift") && (b.LegendaryChance == 4 || b.LegendaryChance == 1)), "rifts");
        }

        [Test]
        public void ALegendaryChanceIsRolledToTheTenth()
        {
            var world = Room(40);
            double Share(float percent) => Enumerable.Range(0, 200000).Count(_ => world.RollLegendaryChance(percent)) / 2000.0;
            Assert.That(Share(12.5f), Is.InRange(12.25, 12.75), "not 12, not 13");
            Assert.That(Share(5), Is.InRange(4.8, 5.2));
            Assert.That(Share(12.5f + 9), Is.InRange(21.2, 21.8), "awakened three times");
            Assert.AreEqual(0, Share(0));
            Assert.AreEqual(100, Share(100));
        }

        // What lies there after many kills: each of its other legendaries by its own roll, its weapons by one for them all.
        [Test]
        public void ABossDropsItsLegendariesAtHalfTheOldChanceAndSoDoesAnAwakening([Values(0, 3)] int awakening)
        {
            Assert.AreEqual(1.5f, World.AwakeningLegendaryPerStep, "half the three a step it was");
            Assert.AreEqual(3, World.RiftLegendaryPerStage, "a rift's stages add what they did");
            const int Kills = 60;
            var generator = new LootGenerator(Gear.Data);
            double expected = 0;
            int found = 0;
            foreach (var definition in Bosses.Shipped.Bosses)
            {
                var world = Room(40);
                var boss = world.PlaceBoss(definition, TileMap.Center(20, 20), 12);
                world.ForceAwakening(boss, awakening);
                float luck = 1.5f * boss.Awakening;
                var weapons = generator.WeaponsOf(definition.Id);
                expected += Kills * (generator.OthersOf(definition.Id).Sum(b => b.LegendaryChance + luck) + (weapons.Count > 0 ? weapons[0].LegendaryChance + luck : 0)) / 100;
                Assert.AreEqual(1, Math.Max(1, weapons.Select(w => w.LegendaryChance).Distinct().Count()), $"{definition.Id}: one roll for its weapons, so one chance");
                int last = 0;
                for (int i = 0; i < Kills; i++)
                {
                    world.DropFrom(boss);
                    found += world.GroundLoot.Count(l => l.Id > last && l.Item != null && l.Item.Rarity == Rarity.Legendary);
                    last = world.GroundLoot.Max(l => l.Id);
                }
            }
            TestContext.WriteLine($"awakening {awakening}: {found} found, {expected:0} expected");
            Assert.That(found / expected, Is.InRange(0.85, 1.15));
        }

        // XP3a (Docs/LevelCurve.md): the bosses before the rifts give half a level at their own level, at least 150;
        // the later ones keep 30 × drop_level for now.
        [Test]
        public void TheBossesBeforeTheRiftsGiveHalfALevelAndTheLaterOnesKeepTheirTier()
        {
            int Of(string id) => Leveling.ForBoss(Bosses.Shipped.Find(id));
            Assert.AreEqual(150, Of("cave_warden"), "level 3: half a level is 35, so the floor");
            Assert.AreEqual(150, Of("antlion"), "level 10: half a level is 133, so the floor");
            Assert.AreEqual((Leveling.TotalFor(13) - Leveling.TotalFor(12)) / 2, Of("crystal_queen"), "level 12: half a level");
            var morg = Bosses.Shipped.Find("mad_general");
            Assert.AreEqual(30 * morg.DropLevel, Leveling.ForBoss(morg), "past the queen the tier stays");
        }

        [Test]
        public void AMonsterFarUnderThePlayerGivesLessAndABossDoesNotRaiseIt()
        {
            var world = Room(44);
            var low = world.AddPlayer("low", Gear.Wearing("mithril_sword"));
            var high = world.AddPlayer("high", null);
            world.GainExperience(high, Leveling.TotalFor(12));
            Moves.Walk(world, high, low.Position + new Vec2(2, 0));
            world.Restore(Array.Empty<TileChange>(), Enumerable.Empty<(CropDefinition, int, int, long, long)>(), 20);
            var slime = Monsters.Shipped.Find("slime");
            int had = high.Experience;
            var target = world.SpawnEnemy(slime, low.Position + new Vec2(0, -1));
            world.SetAttacking(low.Id, true);
            for (int i = 0; i < 60 && !target.IsDead; i++) world.Step();
            Assert.IsTrue(target.IsDead);
            Assert.AreEqual(Leveling.ForMonster(slime.Level), low.Experience, "the world's drop level (20) does not raise it");
            Assert.AreEqual(Leveling.ForGap(Leveling.ForMonster(slime.Level), slime.Level, 12), high.Experience - had, "each by their own level");
            Assert.Less(high.Experience - had, low.Experience);
        }

        [Test]
        public void MonstersGiveExperienceToEveryoneNearAndMoreAfterABoss()
        {
            // Wide enough for one player to stand beyond the share range of the other.
            var world = Room(44);
            var near = world.AddPlayer("near", Gear.Wearing("mithril_sword"));
            var far = world.AddPlayer("far", null);
            Moves.Walk(world, far, near.Position + new Vec2(Leveling.ShareRange + 2, 0));
            var slime = Monsters.Shipped.Find("slime");
            Assert.That(Vec2.Distance(far.Position, near.Position), Is.GreaterThan(Leveling.ShareRange));
            var target = world.SpawnEnemy(slime, near.Position + new Vec2(0, -1));
            world.SetAttacking(near.Id, true);
            for (int i = 0; i < 60 && !target.IsDead; i++) world.Step();
            Assert.IsTrue(target.IsDead);
            Assert.AreEqual(Leveling.ForMonster(slime.Level), near.Experience, "one that came alone gives it all");
            Assert.AreEqual(0, far.Experience, "too far away");

            // One of a pack gives its share (monsters.csv reward, 2026-11-22): many come at once.
            Assert.Less(slime.RewardPercent, 100);
            var packed = world.SpawnEnemy(slime, near.Position + new Vec2(0, -1));
            world.Gather(new[] { packed });
            for (int i = 0; i < 60 && !packed.IsDead; i++) world.Step();
            Assert.IsTrue(packed.IsDead);
            Assert.AreEqual(Leveling.ForMonster(slime.Level) + Math.Max(1, (int)MathF.Round(Leveling.ForMonster(slime.Level) * slime.RewardPercent / 100f)), near.Experience);
            world.SetAttacking(near.Id, false);

            // XP1 (Docs/LevelCurve.md): the monster's own level, not the world's drop level, and the gap to each player.
            Assert.AreEqual(100, Leveling.GapPercent(5, 8), "three under: all of it");
            Assert.AreEqual(80, Leveling.GapPercent(5, 9), "four under: a fifth less");
            Assert.AreEqual(20, Leveling.GapPercent(5, 12));
            Assert.AreEqual(10, Leveling.GapPercent(1, 30), "never under a tenth");
            Assert.AreEqual(110, Leveling.GapPercent(6, 5), "one over: a tenth more");
            Assert.AreEqual(150, Leveling.GapPercent(20, 5), "never over half more");
            Assert.AreEqual(1, Leveling.ForGap(3, 1, 40), "never nothing");
            Assert.AreEqual(1, Leveling.LevelFor(0));
            Assert.AreEqual(5, Leveling.LevelFor(Leveling.TotalFor(5)));
            Assert.AreEqual(4, Leveling.LevelFor(Leveling.TotalFor(5) - 1));
            Assert.AreEqual(Leveling.MaxLevel, Leveling.LevelFor(int.MaxValue));
            Assert.AreEqual(5, Gear.Data.FindBase("iron_sword").RequiredLevel);
            Assert.AreEqual(15, Gear.Data.FindBase("mithril_sword").RequiredLevel);
            Assert.AreEqual(1, Gear.Data.FindBase("copper_sword").RequiredLevel);
        }
}
}

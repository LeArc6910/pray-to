using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Game.Core.Tests.Builds;

namespace Game.Core.Tests
{
    // Life skills, the reel gauge, the coop and the crab pot (Docs/LifeSkills.md, Docs/Animals.md, Docs/Fishing.md).
    public class LifeTests
    {
        static readonly MaterialDefinition Rod = Gear.Data.FindMaterial(World.FishingRod);
        static readonly MaterialDefinition ChickenItem = Gear.Data.FindMaterial(World.Chicken);
        static readonly MaterialDefinition FeedItem = Gear.Data.FindMaterial(World.Feed);
        static readonly MaterialDefinition EggItem = Gear.Data.FindMaterial(World.Egg);
        static readonly MaterialDefinition BaitItem = Gear.Data.FindMaterial(World.Bait);
        static readonly MachineDefinition Coop = Tiles.Shipped.Machine(TileType.Coop);
        static readonly MachineDefinition Pot = Tiles.Shipped.Machine(TileType.CrabPot);

        // A room with a pool down its right side (x 13), the player at its middle.
        static World Pond(out Player player, Equipment wearing = null)
        {
            var map = Maps.Room(16);
            for (int y = 1; y < 15; y++) map[13, y] = TileType.Water;
            var world = new World(map, TileMap.Center(8, 8), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            player = world.AddPlayer("a", wearing);
            return world;
        }

        static LifeSkillData Sheet => Classes.Shipped.Life;

        // The pond with the shipped life sheets, so levels give their bonuses.
        static World LivelyPond(out Player player, Equipment wearing = null)
        {
            var world = Pond(out player, wearing);
            world.LifeSheet = Sheet;
            return world;
        }

        [Test]
        public void LevelsTakeMoreExperienceEachTime()
        {
            Assert.AreEqual(0, LifeSkills.TotalFor(1));
            Assert.AreEqual(10, LifeSkills.TotalFor(2));
            Assert.AreEqual(450, LifeSkills.TotalFor(10));
            Assert.AreEqual(1900, LifeSkills.TotalFor(20));
            Assert.AreEqual(49500, LifeSkills.TotalFor(LifeSkills.MaxLevel));
            Assert.AreEqual(1, LifeSkills.LevelOf(9));
            Assert.AreEqual(2, LifeSkills.LevelOf(10));
            Assert.AreEqual(LifeSkills.MaxLevel, LifeSkills.LevelOf(int.MaxValue));
            Assert.AreEqual(0.5f, LifeSkills.Progress(LifeSkills.TotalFor(5) + 25), 0.001f, "halfway from 5 (200) to 6 (300)");
            Assert.AreEqual(1, LifeSkills.Progress(int.MaxValue));
        }

        [Test]
        public void TheShippedSheetsHaveNineSkillsWithAPassiveEveryTwentyLevels()
        {
            Assert.IsTrue(Sheet.Success, string.Join("\n", Sheet.Errors));
            Assert.AreEqual(LifeSkills.Count, Sheet.Skills.Count);
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(LifeSkill)), Sheet.Skills.Select(s => s.Skill));
            Assert.AreEqual(LifeSkill.Smithing, Sheet.Skills[0].Skill, "the order the person gave: 대장장이 first");
            foreach (var skill in Sheet.Skills)
            {
                CollectionAssert.AreEqual(new[] { 20, 40, 60, 80, 100 }, skill.Passives.Select(p => p.Level), skill.Name);
                Assert.Greater(skill.PerLevel, 0, skill.Name);
                Assert.AreEqual(0, skill.BonusAt(1), "nothing at level 1");
            }
            Assert.AreEqual(45, Sheet.Passives.Count);
            Assert.AreEqual(39.6f, Sheet.Find(LifeSkill.Mining).BonusAt(100), 0.001f);
        }

        [Test]
        public void ABadSheetSaysWhatIsWrong()
        {
            var data = LifeSkillSheet.Parse("id,name,bonus,per_level,description\nmining,채굴,dig_speed,4,\nsinging,노래,dig_speed,1,\nfarming,농사,luck,1,\n",
                "id,name,skill,level,effect,value,description\na,가,mining,20,dig_speed,10,\nb,나,mining,30,dig_speed,10,\nc,다,mining,20,ore_extra,5,\nd,라,fishing,40,fishing,5,\n");
            Assert.AreEqual(1, data.Skills.Count);
            Assert.AreEqual(1, data.Passives.Count);
            Assert.AreEqual(5, data.Errors.Count, string.Join("\n", data.Errors));
            Assert.AreEqual("extra_crop", LifeSkillSheet.NameOf(LifeEffect.ExtraCrop));
            Assert.IsTrue(LifeSkillSheet.TryParseEffect("fish_hold", out var hold) && hold == LifeEffect.FishHold);
            Assert.IsFalse(LifeSkillSheet.TryParseEffect("fishhold", out _));
        }

        [Test]
        public void BonusesAddUpFromLevelsAndOpenPassives()
        {
            var world = LivelyPond(out var player);
            Assert.AreEqual(0, world.LifeBonus(player, LifeEffect.DigSpeed), "level 1 gives nothing");
            player.LifeExperience[(int)LifeSkill.Mining] = LifeSkills.TotalFor(19);
            Assert.AreEqual(18 * 0.4f, world.LifeBonus(player, LifeEffect.DigSpeed), 0.001f);
            player.LifeExperience[(int)LifeSkill.Mining] = LifeSkills.TotalFor(20);
            Assert.AreEqual(19 * 0.4f + 15, world.LifeBonus(player, LifeEffect.DigSpeed), 0.001f, "날쌘 곡괭이 opens at 20");
            player.LifeExperience[(int)LifeSkill.Mining] = LifeSkills.TotalFor(100);
            Assert.AreEqual(39.6f + 15 + 30, world.LifeBonus(player, LifeEffect.DigSpeed), 0.001f, "and 산을 옮기는 손 at 100");
            Assert.AreEqual(25 + 50, world.LifeBonus(player, LifeEffect.OreExtra), 0.001f, "광부 and 광맥 부자 add up");
        }

        [Test]
        public void DiggingTeachesMiningAndMiningDigsFaster()
        {
            var world = LivelyPond(out var player, Gear.Wearing("copper_pickaxe"));
            world.Map[8, 10] = TileType.Wall;
            Face(world, player, 8, 10, new Vec2(0, 1));
            for (int i = 0; i < 40 && world.Map[8, 10] == TileType.Wall; i++)
            {
                world.SetAttacking(player.Id, true);
                Run(world, 0.6f);
            }
            Assert.AreEqual(TileType.Floor, world.Map[8, 10]);
            Assert.AreEqual(1, player.LifeExperience[(int)LifeSkill.Mining], "plain rock: a third of its hardness 3");

            float before = world.DigPowerOf(player);
            Assert.AreEqual(World.DigPowerWith(player), before, 0.001f, "nothing yet at level 1");
            player.LifeExperience[(int)LifeSkill.Mining] = LifeSkills.TotalFor(10);
            Assert.AreEqual(before * 1.036f, world.DigPowerOf(player), 0.001f);
        }

        [Test]
        public void ReachingALevelIsAnEventAndAPassiveOpensEveryTwenty()
        {
            var world = LivelyPond(out var player);
            world.GainLifeExperience(player, LifeSkill.Farming, 9);
            Assert.IsFalse(world.TakeEvents().Any(e => e.Type == SimEventType.LifeLevel));
            world.GainLifeExperience(player, LifeSkill.Farming, 1);
            var level = world.TakeEvents().Single(e => e.Type == SimEventType.LifeLevel);
            Assert.AreEqual((int)LifeSkill.Farming * 128 + 2, level.Amount);
            Assert.AreEqual(2, World.LifeLevel(player, LifeSkill.Farming));

            world.GainLifeExperience(player, LifeSkill.Puppetry, LifeSkills.TotalFor(20));
            var up = world.TakeEvents().Single(e => e.Type == SimEventType.LifeLevel);
            Assert.AreEqual((int)LifeSkill.Puppetry * 128 + 20, up.Amount, "several levels at once say the last");
            Assert.AreEqual("손놀림", Sheet.PassiveAt(LifeSkill.Puppetry, 20).Name);
            Assert.AreEqual(1, Sheet.OpenAt(LifeSkill.Puppetry, 20).Count());

            world.GainLifeExperience(player, LifeSkill.Exploring, int.MaxValue);
            Assert.AreEqual(LifeSkills.TotalFor(LifeSkills.MaxLevel), player.LifeExperience[(int)LifeSkill.Exploring], "no further than the top");
            Assert.AreEqual(9.9f + 3, player.LifeSpeedPercent, 0.001f, "the explorer walks faster: level 100 and 바람 걸음");
        }

        [Test]
        public void TheSmithPaysLessEssenceAndBreaksDownForMore()
        {
            Assert.AreEqual(9, World.Discounted(10, 15));
            Assert.AreEqual(1, World.Discounted(1, 80), "at least one");
            Assert.AreEqual(2, World.Discounted(10, 500), "no more than 80% off");
            Assert.AreEqual(0, World.Discounted(0, 50));
            Assert.AreEqual(5, World.SalvageWith(4, 25));
            Assert.AreEqual(4, World.SalvageWith(4, 0));
        }

        [Test]
        public void APotionFillsMoreAndAFoodLastsLongerWithTheirSkills()
        {
            var world = LivelyPond(out var player);
            var potion = Gear.Data.Consumables.First(c => c.Heal > 0 && !c.IsFood && !c.RestoresMana);
            player.Health = 1;
            player.Inventory.AddConsumable(potion, 2);
            Assert.IsTrue(world.UseConsumable(player.Id, potion));
            float plain = player.HealPerTick;
            int wait = player.ConsumableCooldown;

            player.ConsumableCooldown = 0;
            player.LifeExperience[(int)LifeSkill.Alchemy] = LifeSkills.TotalFor(40);
            Assert.IsTrue(world.UseConsumable(player.Id, potion));
            Assert.AreEqual(plain * (100 + 19.5f) / 100f, player.HealPerTick, 0.01f, "level 40's 19.5% more");
            Assert.AreEqual((int)(wait * 0.8f), player.ConsumableCooldown, 1, "빠른 손: a fifth less waiting");
        }

        [Test]
        public void OldLifeClassesFoldIntoTheirSkills()
        {
            var life = new List<int> { 5, 0, 7 };
            CharacterSave.FoldLifeClass(life, "chef", 100);
            CharacterSave.FoldLifeClass(life, "puppeteer", 30);
            CharacterSave.FoldLifeClass(life, "nobody", 30);
            Assert.AreEqual(LifeSkills.Count, life.Count);
            Assert.AreEqual(100, life[(int)LifeSkill.Cooking]);
            Assert.AreEqual(30, life[(int)LifeSkill.Puppetry]);
            Assert.AreEqual(5 + 0 + 7 + 100 + 30, life.Sum(), "the unknown one dropped");
        }

        [Test]
        public void TheGaugeSlidesToAndFroAndHarderFishHaveSmallerZones()
        {
            Assert.AreEqual(0, World.GaugeAt(0, 1), 0.001f);
            Assert.AreEqual(0.5f, World.GaugeAt(World.CenterTicks(1), 1), 0.05f);
            Assert.AreEqual(0.5f, World.GaugeAt(World.CenterTicks(5), 5), 0.1f);
            Assert.Less(World.CatchHalfWidth(5, 0), World.CatchHalfWidth(1, 0));
            Assert.Greater(World.CatchHalfWidth(5, 30), World.CatchHalfWidth(5, 0), "the fishing skill widens it");
            Assert.LessOrEqual(World.CatchHalfWidth(1, 10000), 0.45f, "never the whole gauge");
            Assert.IsFalse(World.InCatchZone(0, 1, 60), "the very edge never catches");
        }

        static void Bite(World world, Player player)
        {
            player.Inventory.AddMaterial(Rod);
            Face(world, player, 13, 8, new Vec2(1, 0));
            Assert.IsTrue(world.Fish(player.Id));
            for (int i = 0; i < World.Ticks(World.BiteMaxSeconds + 1) && !IsBiting(player); i++) world.Step();
            Assert.IsTrue(IsBiting(player), "a bite");
        }

        static bool IsBiting(Player player) => player.Fishing != null && player.Fishing.BiteTicks > 0;

        [Test]
        public void PressingAtTheEdgeLosesTheFishAndInTheMiddleLandsIt()
        {
            var world = Pond(out var player);
            Bite(world, player);
            world.Step();
            Assert.IsTrue(world.Fish(player.Id, 0), "pressed with the marker at the end");
            Assert.IsNull(player.Fishing);
            Assert.AreEqual(0, player.Inventory.Materials.Keys.Count(m => m.Fish != null));

            Bite(world, player);
            int difficulty = player.Fishing.Difficulty;
            Reels.Land(world, player);
            Assert.AreEqual(1, player.Inventory.Materials.Keys.Count(m => m.Fish != null));
            Assert.AreEqual(3 + 2 * difficulty, player.LifeExperience[(int)LifeSkill.Fishing]);
        }

        [Test]
        public void APressCannotClaimMoreTimeThanHasPassed()
        {
            var world = Pond(out var player);
            Bite(world, player);
            // The middle is some ticks away; claiming it now counts as now, the end of the gauge.
            Assert.IsTrue(world.Fish(player.Id, World.CenterTicks(player.Fishing.Difficulty)));
            Assert.AreEqual(0, player.Inventory.Materials.Keys.Count(m => m.Fish != null));
        }

        [Test]
        public void ChickensLayAnEggADayEachWhileThereIsFeed()
        {
            var world = Pond(out var player);
            Place(world, player, Gear.Data.FindMaterial("coop"), 8, 10, new Vec2(0, 1));
            player.Inventory.AddMaterial(ChickenItem, 5);
            player.Inventory.AddMaterial(FeedItem, 6);
            Assert.AreEqual(World.CoopChickens, world.LoadMachine(player.Id, ChickenItem, 5), "four at most");
            Assert.AreEqual(6, world.LoadMachine(player.Id, FeedItem, 6));
            Assert.AreEqual(4, World.ChickensIn(world.MachineAt(8, 10)));

            Run(world, Coop.Seconds + 1);
            Assert.AreEqual(4, world.MachineAt(8, 10).Outputs.GetValueOrDefault(EggItem));
            Run(world, Coop.Seconds + 1);
            Assert.AreEqual(6, world.MachineAt(8, 10).Outputs.GetValueOrDefault(EggItem), "only two feed were left");
            Assert.AreEqual(6, world.UnloadMachine(player.Id));
            Assert.AreEqual(6, player.Inventory.CountOf(EggItem));
        }

        [Test]
        public void ABaitedPotByTheWaterCatchesSomething()
        {
            var world = Pond(out var player);
            // (12, 8) is beside the water; (8, 10) is not.
            Place(world, player, Gear.Data.FindMaterial("crab_pot"), 12, 8, new Vec2(1, 0));
            player.Inventory.AddMaterial(BaitItem, 2);
            Assert.AreEqual(2, world.LoadMachine(player.Id, BaitItem, 5));
            Walk(world, player, TileMap.Center(8, 8), new Vec2(0, 1));
            Place(world, player, Gear.Data.FindMaterial("crab_pot"), 8, 10, new Vec2(0, 1));
            player.Inventory.AddMaterial(BaitItem, 2);
            Assert.AreEqual(2, world.LoadMachine(player.Id, BaitItem, 5));

            Run(world, Pot.Seconds * 2 + 1);
            var wet = world.MachineAt(12, 8);
            Assert.AreEqual(2, wet.Outputs.Values.Sum());
            Assert.IsTrue(wet.Outputs.Keys.All(m => m.PotCatch));
            Assert.AreEqual(0, world.MachineAt(8, 10).Outputs.Count, "no water beside it");
        }

        [Test]
        public void LifeSkillsAreKeptWithTheCharacterAndSentToThePlayer()
        {
            var data = CharacterSave.Write(new Equipment(), new Inventory(), 0, null, null, null, new[] { 120, 0, 400, 30 });
            CollectionAssert.AreEqual(new[] { 120, 0, 400, 30 }, CharacterSave.Read(data, Gear.Data).LifeExperience);

            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0 }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped);
            var client = new WorldClient("key", "앨리스", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Character = data };
            host.Receive(1, client.JoinMessage());
            for (int i = 0; i < 8; i++)
            {
                host.Tick();
                foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
            }
            Assert.AreEqual(400, host.World.Players.Single().LifeExperience[(int)LifeSkill.Mining]);
            Assert.AreEqual(5, client.LifeLevel(LifeSkill.Farming), "120 is past 100 (level 5)");
            CollectionAssert.AreEqual(new[] { 120, 0, 400, 30, 0, 0, 0, 0, 0 }, CharacterSave.Read(client.SaveCharacter(), Gear.Data).LifeExperience, "all nine kept");
        }
    
        [Test]
        public void TheWeatherComesInFourKinds()
        {
            var days = Enumerable.Range(1, 2000).Select(World.WeatherOf).ToList();
            Assert.AreEqual(Weather.Clear, days[0], "never on the first day");
            Assert.That(days.Count(w => w == Weather.Storm), Is.InRange(100, 230));
            Assert.That(days.Count(w => w == Weather.Fog), Is.InRange(160, 330));
            for (int day = 1; day <= 2000; day++)
                Assert.AreEqual(World.WeatherOf(day) is Weather.Rain or Weather.Storm, World.IsRainy(day), $"day {day}: a storm wets the crops too");
        }

        [Test]
        public void InFogMonstersNoticePlayersLater()
        {
            var slime = Monsters.Shipped.Find("slime");
            bool Noticed(Weather weather)
            {
                var world = new World(Maps.Room(30), TileMap.Center(15, 15), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
                int day = Enumerable.Range(2, 400).First(d => World.WeatherOf(d) == weather);
                world.RestoreClock((day - 1) * Calendar.TicksPerDay);
                var player = world.AddPlayer("a", null);
                var monster = world.SpawnEnemy(slime, player.Position + new Vec2(slime.Aggro * 0.85f, 0));
                world.Step();
                world.Step();
                return monster.State != EnemyState.Idle;
            }
            Assert.IsTrue(Noticed(Weather.Clear));
            Assert.IsFalse(Noticed(Weather.Fog), $"fog: only {World.FogAggroPercent}% as far");
        }

        [Test]
        public void AStormHidesTheSunAndSwellsTheWater()
        {
            var map = Maps.Room(16);
            map[8, 10] = TileType.Water;
            var world = new World(map, TileMap.Center(8, 4), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            var player = world.AddPlayer("a", null);
            Place(world, player, Gear.Data.FindMaterial("water_wheel"), 8, 9, new Vec2(0, 1));
            Place(world, player, Gear.Data.FindMaterial("solar_panel"), 2, 2, new Vec2(0, 1));
            int Supply(int x, int y) => world.GridOf(world.MachineAt(x, y)).Supply;

            world.Step();
            Assert.AreEqual(4, Supply(8, 9));
            Assert.AreEqual(3, Supply(2, 2));
            int stormy = Enumerable.Range(2, 400).First(d => World.WeatherOf(d) == Weather.Storm);
            world.RestoreClock((stormy - 1) * Calendar.TicksPerDay);
            world.Step();
            Assert.AreEqual(6, Supply(8, 9), "half again in a storm");
            Assert.AreEqual(0, Supply(2, 2), "no sun in a storm");
        }

        [Test]
        public void TheCalendarHasMarketDaysFestivalsAndFullMoons()
        {
            Assert.AreEqual(DayEvent.None, World.EventOf(1));
            Assert.AreEqual(DayEvent.Market, World.EventOf(5));
            Assert.AreEqual(DayEvent.Harvest, World.EventOf(7));
            Assert.AreEqual(DayEvent.FullMoon, World.EventOf(8));
            Assert.AreEqual(DayEvent.Harvest, World.EventOf(35), "the rarer wins");
            Assert.AreEqual(DayEvent.FullMoon, World.EventOf(40));

            var seeds = People.Shipped.Shop.First(e => e.Buy >= 20 && e.Material != null);
            Assert.AreEqual(World.BuyPrice(seeds, 0) * World.MarketPercent / 100f, World.BuyPrice(seeds, 0, 5), 1);
            var crop = People.Shipped.Shop.First(e => e.Sell >= 10 && e.Material?.HasQuality == true);
            var bar = People.Shipped.Shop.First(e => e.Sell > 0 && e.Material?.Id == "iron_bar");
            Assert.AreEqual(World.SellPrice(crop, 0) * World.HarvestPercent / 100, World.SellPrice(crop, 0, 0, 7));
            Assert.AreEqual(World.SellPrice(bar, 0), World.SellPrice(bar, 0, 0, 7), "only crops");

            // A full moon's night: half again the experience for a kill.
            int Experience(int day, float hour)
            {
                var world = new World(Maps.Room(20), TileMap.Center(10, 10), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
                world.RestoreClock((long)((day - 1 + hour / 24) * Calendar.TicksPerDay));
                var player = world.AddPlayer("a", Gear.Wearing("copper_sword"));
                var slime = world.SpawnEnemy(Monsters.Shipped.Find("slime"), player.Position + new Vec2(1, 0));
                slime.Health = 1;
                world.MovePlayer(player.Id, player.Position, new Vec2(1, 0), 1);
                world.SetAttacking(player.Id, true);
                for (int i = 0; i < 10 && !slime.IsDead; i++) world.Step();
                return player.Experience;
            }
            Assert.AreEqual(Experience(9, 18) * World.FullMoonExperiencePercent / 100, Experience(8, 18), 1, "the full moon's night (22:00 is 16 hours past six)");
        }

        [Test]
        public void DaylightFallsThroughWellsNearTheSpawnAndHereAndThere()
        {
            var generated = WorldGenerator.Generate(7);
            var wells = World.SkyWells(generated.Map, generated.Spawn, 7);
            CollectionAssert.AreEqual(wells, World.SkyWells(generated.Map, generated.Spawn, 7), "the same from the seed");
            Assert.Greater(wells.Count, 3);
            Assert.IsTrue(wells.All(w => generated.Map[w.X, w.Y] == TileType.Floor));
            Assert.LessOrEqual(Vec2.Distance(TileMap.Center(wells[0].X, wells[0].Y), generated.Spawn), 9, "one by the spawn");
            Assert.IsTrue(TileMap.IsPaving(TileType.Skylight), "a skylight is laid like a floor");
        }

        [Test]
        public void SomeDaysRainAndWetEveryCrop()
        {
            var rainy = Enumerable.Range(1, 400).Count(World.IsRainy);
            Assert.That(rainy, Is.InRange(60, 140), "about one day in four");
            Assert.IsFalse(World.IsRainy(1), "never the first");

            var world = Pond(out var player);
            int day = Enumerable.Range(2, 100).First(World.IsRainy);
            var crop = Tiles.Shipped.Crops.Single(c => c.Id == "mushroom");
            Face(world, player, 8, 6, new Vec2(0, -1));
            player.Inventory.AddMaterial(crop.Seed);
            Assert.IsTrue(world.Plant(player.Id, crop));
            Assert.IsFalse(world.CropAt(8, 6).IsWet(world.Tick), "a dry first day");
            world.RestoreClock((day - 1) * Calendar.TicksPerDay);
            world.Step();
            Assert.IsTrue(world.CropAt(8, 6).IsWet(world.Tick), "the rain watered it");
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.Rain && e.Amount == 1));
        }

        [Test]
        public void CookingAtAFurnaceTeachesCooking()
        {
            var world = Pond(out var player);
            Place(world, player, Gear.Data.FindMaterial("furnace"), 8, 6, new Vec2(0, -1));
            var roast = Gear.Data.Recipes.Single(r => r.Id == "roasted_mushroom");
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("mushroom"), 2);
            Assert.IsTrue(world.Craft(player.Id, roast));
            Assert.AreEqual(2 + 2, player.LifeExperience[(int)LifeSkill.Cooking]);
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("slime_gel"), 3);
            Assert.IsTrue(world.Craft(player.Id, Gear.Data.Recipes.Single(r => r.Id == "healing_potion")));
            Assert.AreEqual(4, player.LifeExperience[(int)LifeSkill.Cooking], "a potion is no cooking");
        }
    
        [Test]
        public void CowsGiveMilkForTwoFeedEach()
        {
            var world = Pond(out var player);
            Place(world, player, Gear.Data.FindMaterial("barn"), 8, 10, new Vec2(0, 1));
            var cow = Gear.Data.FindMaterial(World.Cow);
            var milk = Gear.Data.FindMaterial(World.Milk);
            player.Inventory.AddMaterial(cow, 3);
            player.Inventory.AddMaterial(FeedItem, 5);
            Assert.AreEqual(2, world.LoadMachine(player.Id, cow, 3), "two at most");
            Assert.AreEqual(0, world.LoadMachine(player.Id, ChickenItem, 1), "no chickens in a barn");
            Assert.AreEqual(5, world.LoadMachine(player.Id, FeedItem, 5));
            var barn = Tiles.Shipped.Machine(TileType.Barn);
            Run(world, barn.Seconds + 1);
            Assert.AreEqual(2, world.MachineAt(8, 10).Outputs.GetValueOrDefault(milk));
            Run(world, barn.Seconds + 1);
            Assert.AreEqual(2, world.MachineAt(8, 10).Outputs.GetValueOrDefault(milk), "one feed left is not enough for a cow");
            Assert.AreEqual(2, World.AnimalsIn(world.MachineAt(8, 10)));
        }

        [Test]
        public void PennedAnimalsGrazeAndGiveWithoutFeedMoreSlowly()
        {
            var world = Pond(out var player);
            Place(world, player, Gear.Data.FindMaterial("fold"), 6, 6, new Vec2(0, 1));
            var fold = world.MachineAt(6, 6);
            var (fx, fy) = fold.Front;
            int dx = fx - 6, dy = fy - 6, px = dy, py = dx;
            var sheep = Gear.Data.FindMaterial(World.Sheep);
            var wool = Gear.Data.FindMaterial(World.Wool);
            player.Position = TileMap.Center(11, 12);
            fold.Input[sheep] = 2;
            Assert.IsFalse(World.Grazes(world.Map, fx, fy, 2), "no pen: the room is too big to count");

            // A 3×3 pen in front of the fold, fenced round.
            var pen = new HashSet<(int, int)>();
            for (int i = 0; i < 3; i++)
                for (int j = -1; j <= 1; j++) pen.Add((6 + dx * (1 + i) + px * j, 6 + dy * (1 + i) + py * j));
            foreach (var (x, y) in pen)
                foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (!pen.Contains((x + ox, y + oy)) && (x + ox, y + oy) != (6, 6)) world.Build(x + ox, y + oy, TileType.Fence);
            Assert.AreEqual(9, World.PenOf(world.Map, fx, fy).Count);
            Assert.IsTrue(World.Grazes(world.Map, fx, fy, 2), "four tiles a sheep");
            Assert.IsFalse(World.Grazes(world.Map, fx, fy, 3), "too small for three");

            // No feed: wool all the same, the day half as long again.
            var seconds = Tiles.Shipped.Machine(TileType.Fold).Seconds;
            Run(world, seconds + 1);
            Assert.AreEqual(0, wool.AllQualities.Sum(w => fold.Outputs.GetValueOrDefault(w)), "slower without feed");
            Run(world, seconds * (World.GrazingSlowdown - 1) + 1);
            Assert.AreEqual(2, wool.AllQualities.Sum(w => fold.Outputs.GetValueOrDefault(w)));
        }

        [Test]
        public void SheepGiveWoolAndPettedAnimalsGiveBetterThings()
        {
            var world = Pond(out var player);
            Place(world, player, Gear.Data.FindMaterial("fold"), 8, 10, new Vec2(0, 1));
            var sheep = Gear.Data.FindMaterial(World.Sheep);
            var wool = Gear.Data.FindMaterial(World.Wool);
            var fold = world.MachineAt(8, 10);
            Assert.IsFalse(world.PetAnimals(player.Id), "an empty fold has no one to pet");
            player.Inventory.AddMaterial(sheep, 4);
            player.Inventory.AddMaterial(FeedItem, 10);
            Assert.AreEqual(3, world.LoadMachine(player.Id, sheep, 4), "three at most");
            Assert.AreEqual(10, world.LoadMachine(player.Id, FeedItem, 10));

            // Once a day.
            Assert.IsTrue(world.PetAnimals(player.Id));
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.AnimalsPetted && e.Amount == 1));
            Assert.IsFalse(world.PetAnimals(player.Id), "already petted today");
            Assert.AreEqual(1, fold.Affection);

            // Two days for three wool, one feed each.
            Run(world, Tiles.Shipped.Machine(TileType.Fold).Seconds + 1);
            Assert.AreEqual(3, wool.AllQualities.Sum(w => fold.Outputs.GetValueOrDefault(w)));
            Assert.AreEqual(7, fold.Inputs.GetValueOrDefault(FeedItem));
            Assert.IsTrue(world.PetAnimals(player.Id), "a new day");
            Assert.AreEqual(2, fold.Affection);

            // Fond animals give silver and gold more often; none at all, only plain.
            var egg = Gear.Data.FindMaterial(World.Egg);
            int fine = Enumerable.Range(0, 1000).Count(_ => world.AnimalQuality(egg, World.AffectionMost) != egg);
            Assert.That(fine, Is.InRange(600, 760), "about 68% silver or gold at the most");
            Assert.IsTrue(Enumerable.Range(0, 200).All(_ => world.AnimalQuality(egg, 0) == egg));

            // Left alone too long, they cool by one each time they give, but keep half their fondness.
            fold.Affection = 7;
            fold.PettedDay = world.Today - World.AffectionPatience - 1;
            Run(world, Tiles.Shipped.Machine(TileType.Fold).Seconds + 1);
            Assert.AreEqual(6, fold.Affection);
            fold.Affection = World.AffectionFloor;
            Run(world, Tiles.Shipped.Machine(TileType.Fold).Seconds + 1);
            Assert.AreEqual(World.AffectionFloor, fold.Affection, "not below half");
        }
    }
}

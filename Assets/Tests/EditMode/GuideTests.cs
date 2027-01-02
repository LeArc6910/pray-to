using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class GuideTests
    {
        // A character with a class, as one is a minute in (the first goal, 2026-11-09).
        static GuideFacts Facts(Dictionary<string, int> counts = null, TileType[] tiles = null, bool crop = false, float distance = 0, int classes = 1) =>
            new GuideFacts(
                id => counts != null && counts.TryGetValue(id, out int count) ? count : 0,
                type => tiles != null && tiles.Contains(type),
                crop,
                distance,
                classes: classes);

        static Goal Shipped(string id) => Guide.Shipped.Goals.Single(goal => goal.Id == id);

        // The first half hour is one line: dig, make, the first boss (Docs/Guide.md 첫 30분, 2026-11-11, the research
        // report's candidate 4). Farming, fishing and selling wait until after it; a count saved long ago still means
        // the goals it meant then.
        [Test]
        public void FarmingAndFishingWaitUntilAfterTheFirstBoss()
        {
            var ids = Guide.Shipped.Goals.Select(g => g.Id).ToList();
            int boss = ids.IndexOf("boss");
            foreach (string later in new[] { "plant", "hoe", "fishing", "merchant", "life_mining" })
                Assert.Greater(ids.IndexOf(later), boss, later);
            foreach (string sooner in new[] { "stone", "workbench", "copper", "copper_gear", "furnace", "level3" })
                Assert.Less(ids.IndexOf(sooner), boss, sooner);
            CollectionAssert.AreEqual(new[] { "stone", "workbench", "torch", "floor", "copper", "copper_gear", "plant", "hoe", "fishing", "furnace" },
                GuideProgress.FromCount(Guide.Shipped, 10).ToArray(), "a count from before 2026-11-03 keeps its old order");
        }

        // The order review (2026-12-26, Docs/Guide.md 목표 순서): a goal comes after what it needs, and each new thing is
        // brought in when it first comes in useful.
        [Test]
        public void AGoalComesAfterWhatItNeeds()
        {
            var ids = Guide.Shipped.Goals.Select(g => g.Id).ToList();
            void After(string later, params string[] needs)
            {
                CollectionAssert.Contains(ids, later);
                foreach (string need in needs)
                {
                    CollectionAssert.Contains(ids, need);
                    Assert.Greater(ids.IndexOf(later), ids.IndexOf(need), $"{later} after {need}");
                }
            }
            After("copper_gear", "furnace"); // bars
            After("skill", "level3");
            After("boss", "skill", "copper_armor_set");
            After("cook", "furnace", "fishing");
            After("iron_gear", "iron_bar", "boss", "level5");
            After("belt", "drill");
            After("power_pole", "generator");
            After("sprinkler", "hoe", "iron_bar");
            After("turret", "ward");
            After("free_power", "generator", "biome"); // a solar panel takes ice crystals
            After("arc_furnace", "mithril_gear", "free_power");
            After("obsidian_ore", "mithril_pickaxe");
            After("obsidian_gear", "titan", "second_class"); // worn from 25, the second class's level
            After("void_ore", "obsidian_pickaxe");
            After("rift_altar", "void_ore");
        }

        // The bosses come in the order of their levels, so the guide never sends anyone to a level 60 boss before a
        // level 23 one. The last three after the story's end are all 60, in the story's order.
        [Test]
        public void TheBossGoalsGoUpInLevel()
        {
            var bosses = Bosses.Shipped.Bosses;
            var levels = new System.Collections.Generic.List<(string Goal, int Level)>();
            foreach (var goal in Guide.Shipped.Goals)
                foreach (var condition in goal.Conditions)
                {
                    var boss = condition.Kind == "boss" ? bosses.FirstOrDefault(b => b.Id == condition.Id)
                        : condition.Kind == "have" ? bosses.FirstOrDefault(b => b.MaterialId == condition.Id && goal.Conditions.Count == 1)
                        : null;
                    if (boss != null && goal.Id != "void_ore" && goal.Id != "obsidian_ore") levels.Add((goal.Id, boss.Level));
                }
            Assert.GreaterOrEqual(levels.Count, 20);
            for (int i = 1; i < levels.Count; i++)
                Assert.GreaterOrEqual(levels[i].Level, levels[i - 1].Level, $"{levels[i].Goal} after {levels[i - 1].Goal}");
        }

        // The places lay stone floor and soil from the start (2026-11-11, the first-hour bot): "lay a floor" and "till a
        // field" count only tiles changed since the map was made, wherever they stand.
        [Test]
        public void FloorsAndFieldsLaidByThePlacesDoNotMeetTheGoals()
        {
            var host = new WorldHost(7, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0 }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped,
                story: Tales.Shipped);
            var world = host.World;
            var player = world.AddPlayer("a", null);
            Assert.IsTrue(world.Places.Count > 0);
            bool laid = false;
            for (int y = 0; y < world.Map.Height && !laid; y++)
                for (int x = 0; x < world.Map.Width && !laid; x++)
                    laid = world.Map[x, y] == TileType.StoneFloor;
            Assert.IsTrue(laid, "a place lays stone floor");

            var facts = GuideFacts.Of(world, player);
            Assert.IsFalse(facts.HasTile(TileType.StoneFloor), "the places' floors are not the player's");

            // One laid in the village at the spawn counts, though the village is a place.
            var spawn = world.Spawn;
            Assert.IsNotNull(world.PlaceAt(spawn), "the village stands at the spawn");
            world.Build(TileMap.Cell(spawn.X) + 2, TileMap.Cell(spawn.Y), TileType.StoneFloor);
            Assert.IsTrue(GuideFacts.Of(world, player).HasTile(TileType.StoneFloor), "one the player laid is");
            Assert.IsFalse(GuideFacts.Of(world, player).HasTile(TileType.Soil), "the hut's garden is still not theirs");
        }

        // boss:<id> asks for the fight itself (2026-11-11, the content audit): the void lord's essence is also sold.
        [Test]
        public void ABossGoalIsMetByFellingTheBossNotByHavingItsDrop()
        {
            var lord = Guide.Shipped.Goals.Single(g => g.Id == "void_lord");
            Assert.AreEqual("boss", lord.Conditions.Single().Kind);
            foreach (var goal in Guide.Shipped.Goals)
                foreach (var condition in goal.Conditions.Where(c => c.Kind == "boss"))
                    Assert.IsNotNull(Bosses.Shipped.Find(condition.Id), $"{goal.Id}: {condition.Id}");

            GuideFacts With(int essence, int felled) => new GuideFacts(id => id == "void_essence" ? essence : 0, _ => false, false, 0,
                bossesFelled: id => id == "void_lord" ? felled : 0);
            Assert.IsFalse(GuideProgress.IsMet(lord.Conditions.Single(), With(5, 0)), "bought essence is not the fight");
            Assert.IsTrue(GuideProgress.IsMet(lord.Conditions.Single(), With(0, 1)));
            Assert.AreEqual(1, GuideSheet.Parse("id,text,hint,done\na,가,힌트,boss:\n", Gear.Data).Errors.Count);
        }

        // Goals for systems the guide never named (2026-11-11, the content audit): a pet, a rune, a request, defense,
        // belts, pens, cooking, the wraith; pet, rune and request are conditions of their own.
        [Test]
        public void TheGuideNamesPetsRunesRequestsAndDefense()
        {
            var ids = Guide.Shipped.Goals.Select(g => g.Id).ToList();
            foreach (string id in new[] { "cook", "request", "rune", "enchant", "core", "belt", "harvester", "pen", "ward", "turret", "pet", "wraith" })
                Assert.Contains(id, ids);
            Assert.Less(ids.IndexOf("request"), ids.IndexOf("friend"), "a request before two hearts");
            Assert.Less(ids.IndexOf("ward"), ids.IndexOf("turret"));
            GuideFacts With(bool pet = false, bool rune = false, bool request = false) =>
                new GuideFacts(_ => 0, _ => false, false, 0, hasPet: pet, hasRune: rune, didRequest: request);
            Assert.IsFalse(GuideProgress.IsMet(Shipped("pet").Conditions.Single(), With()));
            Assert.IsTrue(GuideProgress.IsMet(Shipped("pet").Conditions.Single(), With(pet: true)));
            Assert.IsTrue(GuideProgress.IsMet(Shipped("rune").Conditions.Single(), With(rune: true)));
            Assert.IsTrue(GuideProgress.IsMet(Shipped("request").Conditions.Single(), With(request: true)));
            Assert.AreEqual(1, GuideSheet.Parse("id,text,hint,done\na,가,힌트,pet:2\n", Gear.Data).Errors.Count, "pet takes no value");

            // The host's facts: a hatched pet, a socketed rune, a request done.
            var world = new World(Maps.Room(12), TileMap.Center(6, 6), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            var player = world.AddPlayer("a", null);
            var facts = GuideFacts.Of(world, player);
            Assert.IsFalse(facts.HasPet || facts.HasRune || facts.DidRequest || facts.HasEnchant);
            world.Give(player, Gear.Enchanted("iron_sword", SkillTag.Holy).Items.Single());
            Assert.IsTrue(GuideProgress.IsMet(Shipped("enchant").Conditions.Single(), GuideFacts.Of(world, player)), "a weapon with an element on it");
            player.Friendships["merchant"] = new Friendship { RequestDay = 1 };
            Assert.IsTrue(GuideFacts.Of(world, player).DidRequest);
        }

        [Test]
        public void ShippedGoalsStartWithDiggingAndBuilding()
        {
            var data = Guide.Shipped;
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            Assert.AreEqual("class", data.Goals[0].Id, "a class first, picked in the game (2026-11-09)");
            Assert.AreEqual("stone", data.Goals[1].Id);
            Assert.AreEqual("workbench", data.Goals[2].Id);
            Assert.IsTrue(data.Goals.All(goal => goal.Hint.Length > 0), "every goal says how");
            var copperGear = data.Goals.Single(goal => goal.Id == "copper_gear");
            Assert.Greater(copperGear.Conditions.Count, 1, "any of several items");
        }

        // Docs/HintText.md 안 B: a goal's how-to fits a line or two, and on a phone it names the phone's buttons.
        [Test]
        public void HintsAreShortAndSayTheDevicesButtons()
        {
            foreach (var goal in Guide.Shipped.Goals)
                foreach (string text in new[] { goal.Hint, goal.HintTouch, goal.Rumor })
                    Assert.LessOrEqual(text.Length, 60, $"{goal.Id}: {text}");
            foreach (var goal in Guide.Shipped.Goals)
            {
                StringAssert.DoesNotContain("휴대폰", goal.Hint, goal.Id);
                StringAssert.DoesNotContain("PC는", goal.HintTouch, goal.Id);
            }
            StringAssert.Contains("[메뉴]", Shipped("class").HowTo(touch: true, rumors: false));
            StringAssert.Contains("K", Shipped("class").HowTo(touch: false, rumors: true), "no rumour: the hint");

            var sheet = GuideSheet.Parse("id,text,hint,hint_touch,done,reward,rumor\na,가,키로,탭으로,place:Workbench,,\nb,나,키로,,place:Workbench,,소문\n", Gear.Data);
            Assert.IsTrue(sheet.Success, string.Join("\n", sheet.Errors));
            Assert.AreEqual("탭으로", sheet.Goals[0].HowTo(true, false));
            Assert.AreEqual("키로", sheet.Goals[0].HowTo(false, false));
            Assert.AreEqual("키로", sheet.Goals[1].HowTo(true, false), "no hint_touch: the hint");
            Assert.AreEqual("소문", sheet.Goals[1].HowTo(true, true));
        }

        [Test]
        public void TheGoalListShowsHowFarAlong()
        {
            var stone = Shipped("stone");
            var count = stone.Conditions[0].Count;
            Assert.AreEqual($"3/{count}", GuideProgress.Progress(stone, Facts(new Dictionary<string, int> { [stone.Conditions[0].Id] = 3 })));
            Assert.AreEqual($"{count}/{count}", GuideProgress.Progress(stone, Facts(new Dictionary<string, int> { [stone.Conditions[0].Id] = 99 })), "never past the count");
            Assert.IsNull(GuideProgress.Progress(Shipped("workbench"), Facts()), "a workbench to place has nothing to count");
        }

        [Test]
        public void GoalsPassInOrderAndSkipWhatIsAlreadyDone()
        {
            var progress = new GuideProgress(Guide.Shipped, 0);
            Assert.AreEqual("class", progress.Current.Id);
            Assert.IsEmpty(progress.Update(Facts(classes: 0)), "no class yet");
            CollectionAssert.AreEqual(new[] { "class" }, progress.Update(Facts()).Select(goal => goal.Id));
            Assert.AreEqual("stone", progress.Current.Id);

            var passed = progress.Update(Facts(new Dictionary<string, int> { ["stone"] = 12 }, new[] { TileType.Workbench, TileType.Torch }));

            CollectionAssert.AreEqual(new[] { "stone", "workbench", "torch" }, passed.Select(goal => goal.Id));
            Assert.AreEqual("floor", progress.Current.Id, "laying a floor comes next");
        }

        [Test]
        public void APassedGoalStaysDone()
        {
            var progress = new GuideProgress(Guide.Shipped, 0);
            progress.Update(Facts(new Dictionary<string, int> { ["stone"] = 10 }));
            Assert.AreEqual(2, progress.Done, "the class and the stones");

            progress.Update(Facts());

            Assert.AreEqual(2, progress.Done, "the stones went into a workbench");
        }

        [Test]
        public void SavedProgressIsKeptInRange()
        {
            Assert.AreEqual(0, new GuideProgress(Guide.Shipped, -3).Done);
            var finished = new GuideProgress(Guide.Shipped, 999);
            Assert.AreEqual(Guide.Shipped.Goals.Count, finished.Done);
            Assert.IsNull(finished.Current);
        }

        [Test]
        public void EveryKindOfConditionIsChecked()
        {
            var data = GuideSheet.Parse(
                "id,text,hint,done\n" +
                "a,가,힌트,have:copper_ore:3\n" +
                "b,나,힌트,place:Chest\n" +
                "c,다,힌트,plant\n" +
                "d,라,힌트,reach:40\n" +
                "e,마,힌트,have:iron_sword|have:iron_bow\n",
                Gear.Data);
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            var progress = new GuideProgress(data, 0);

            progress.Update(Facts(new Dictionary<string, int> { ["copper_ore"] = 2 }));
            Assert.AreEqual("a", progress.Current.Id, "two of three");
            progress.Update(Facts(new Dictionary<string, int> { ["copper_ore"] = 3 }, new[] { TileType.Chest }, crop: true, distance: 39));
            Assert.AreEqual("d", progress.Current.Id, "39 tiles is not 40");
            progress.Update(Facts(new Dictionary<string, int> { ["iron_bow"] = 1 }, distance: 40));
            Assert.IsNull(progress.Current);
        }

        [Test]
        public void PassivesLifeSkillsRiftsAndFriendsAreChecked()
        {
            var data = GuideSheet.Parse(
                "id,text,hint,done\n" +
                "a,가,힌트,passive:2\n" +
                "b,나,힌트,life:fishing:3\n" +
                "c,다,힌트,rift:2\n" +
                "d,라,힌트,friend:1\n",
                Gear.Data);
            Assert.IsTrue(data.Success, string.Join("\n", data.Errors));
            var progress = new GuideProgress(data, 0);
            GuideFacts With(int passives = 0, int fishing = 1, int rift = 1, int hearts = 0) =>
                new GuideFacts(_ => 0, _ => false, false, 0, 1, passives, skill => skill == LifeSkill.Fishing ? fishing : 1, rift, hearts);

            progress.Update(With(passives: 1));
            Assert.AreEqual("a", progress.Current.Id);
            progress.Update(With(passives: 2, fishing: 3));
            Assert.AreEqual("c", progress.Current.Id);
            progress.Update(With(passives: 2, fishing: 3, rift: 2, hearts: 1));
            Assert.IsNull(progress.Current);

            var bad = GuideSheet.Parse("id,text,hint,done\na,가,힌트,life:dancing:2\nb,나,힌트,friend:0\n", Gear.Data);
            Assert.AreEqual(2, bad.Errors.Count, string.Join("\n", bad.Errors));
        }

        [Test]
        public void ProgressIsKeptByIdSoNewGoalsComeUpInTheirPlace()
        {
            var data = Guide.Shipped;
            // Someone who had passed the first nine goals before new ones went in among them.
            var progress = new GuideProgress(data, GuideProgress.FromCount(data, 9));
            Assert.AreEqual(9, progress.Passed.Count);
            CollectionAssert.AreEquivalent(GuideProgress.CountOrder.Take(9), progress.Passed, "none of the new ones");
            Assert.AreEqual("class", progress.Current.Id, "the first new goal before where they were: picking a class, which a character from then has");
            Assert.IsTrue(GuideProgress.CountOrder.All(id => data.Goals.Any(g => g.Id == id)), "every goal from then is still in the sheet");
        }

        [Test]
        public void SheetErrorsNameTheRow()
        {
            var data = GuideSheet.Parse(
                "id,text,hint,done\n" +
                "a,가,힌트,have:gold\n" +
                "b,나,힌트,place:Castle\n" +
                "c,,힌트,plant\n" +
                "d,라,힌트,fly\n" +
                "e,마,힌트,plant\n" +
                "e,바,힌트,plant\n",
                Gear.Data);

            Assert.AreEqual(5, data.Errors.Count, string.Join("\n", data.Errors));
            StringAssert.Contains("2행", data.Errors[0]);
            StringAssert.Contains("gold", data.Errors[0]);
            StringAssert.Contains("Castle", data.Errors[1]);
            StringAssert.Contains("text", data.Errors[2]);
            StringAssert.Contains("fly", data.Errors[3]);
            StringAssert.Contains("7행", data.Errors[4]);
            StringAssert.Contains("이미", data.Errors[4]);
        }
            [Test]
        public void GoalsGiveTheirRewardOnceAndOnlyWhenMet()
        {
            var stone = Guide.Shipped.Goals.Single(g => g.Id == "stone");
            Assert.AreEqual("회복 물약 1", stone.RewardText);
            var world = new World(Maps.Room(12), TileMap.Center(6, 6), Monsters.Shipped, 1, new WorldConfig { EnemyTarget = 0 }, Gear.Data, Tiles.Shipped);
            var player = world.AddPlayer("a", null);
            var potion = Gear.Data.Consumables.Single(c => c.Id == "healing_potion");
            int before = player.Inventory.CountOf(potion);

            Assert.IsFalse(world.ClaimGoal(player.Id, stone, 0), "not met yet");
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("stone"), 10);
            Assert.IsTrue(world.ClaimGoal(player.Id, stone, 0));
            Assert.AreEqual(before + 1, player.Inventory.CountOf(potion));
            Assert.IsTrue(world.TakeEvents().Any(e => e.Type == SimEventType.GoalReward && e.Source == player.Id && e.Amount == 0));
            Assert.IsFalse(world.ClaimGoal(player.Id, stone, 0), "once");
            Assert.AreEqual(before + 1, player.Inventory.CountOf(potion));

            // Experience rewards and the level condition.
            var level5 = Guide.Shipped.Goals.Single(g => g.Id == "level5");
            Assert.IsFalse(world.ClaimGoal(player.Id, level5, 1));
            world.GainExperience(player, Leveling.TotalFor(5));
            Assert.IsTrue(world.ClaimGoal(player.Id, level5, 1));
            var copper = Guide.Shipped.Goals.Single(g => g.Id == "copper");
            Assert.IsTrue(copper.Rewards.Single().IsExperience);
            player.Inventory.AddMaterial(Gear.Data.FindMaterial("copper_ore"), 6);
            int xp = player.Experience;
            Assert.IsTrue(world.ClaimGoal(player.Id, copper, 2));
            Assert.AreEqual(xp + 20, player.Experience);

            // Claims ride in the character save.
            var saved = CharacterSave.Read(CharacterSave.Write(player.Equipment, player.Inventory, player.Experience, player.ClaimedGoals), Gear.Data);
            CollectionAssert.AreEquivalent(new[] { "stone", "level5", "copper" }, saved.ClaimedGoals);
        }

        [Test]
        public void EveryGoalHasARewardAndTheNewContentIsInTheGuide()
        {
            Assert.IsTrue(Guide.Shipped.Success, string.Join("\n", Guide.Shipped.Errors));
            Assert.IsTrue(Guide.Shipped.Goals.All(g => g.Rewards.Count > 0));
            foreach (string id in new[] { "floor", "hoe", "fishing", "bed", "sprinkler", "generator", "void_lord" })
            {
                Assert.IsTrue(Guide.Shipped.Goals.Any(g => g.Id == id), id);
            }
            var broken = GuideSheet.Parse("id,text,hint,done,reward\na,가,,plant,nothing:1\nb,나,,level:99,xp:5\n", Gear.Data);
            Assert.IsTrue(broken.Errors.Any(e => e.Contains("nothing")), string.Join("\n", broken.Errors));
            Assert.IsTrue(broken.Errors.Any(e => e.Contains("레벨")), string.Join("\n", broken.Errors));
        }

    
        // The string table (Docs/Strings.md, 2026-11-11): read as a sheet; a line it lacks shows the Korean given; and
        // every line the code reads through it keeps the same Korean in the code and in the sheet's ko column.
        [Test]
        public void TheStringSheetGivesEachLanguageAndKeepsTheCodesKorean()
        {
            var data = StringSheet.Parse("id,ko,en\na,가,A\nb,나,\na,다,C\n,라,D\n");
            Assert.AreEqual(2, data.Errors.Count, "a repeated id and a missing one");
            Assert.AreEqual("A", data.Get("a", "en", "가"));
            Assert.AreEqual("나", data.Get("b", "en", "나"), "no English: the Korean");
            Assert.AreEqual("없음", data.Get("missing", "en", "없음"));
            CollectionAssert.AreEqual(new[] { "ko", "en" }, data.Languages);

            var shipped = StringSheet.Parse(System.IO.File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Strings/" + StringSheet.File)));
            Assert.IsTrue(shipped.Success, string.Join("\n", shipped.Errors));
            var calls = new System.Text.RegularExpressions.Regex("Strings\\.T\\(\"([a-z_.]+)\", \"([^\"]*)\"\\)");
            var root = System.IO.Path.GetDirectoryName(RepoFile.Find("Assets/_Project/Scripts/Client/Strings.cs"));
            int seen = 0;
            foreach (string file in System.IO.Directory.GetFiles(root, "*.cs", System.IO.SearchOption.AllDirectories))
            {
                foreach (System.Text.RegularExpressions.Match call in calls.Matches(System.IO.File.ReadAllText(file)))
                {
                    seen++;
                    Assert.AreEqual(call.Groups[2].Value, shipped.Get(call.Groups[1].Value, "ko", "(시트에 없음)"), $"{call.Groups[1].Value} in {System.IO.Path.GetFileName(file)}");
                }
            }
            Assert.Greater(seen, 10, "the menu reads through the table");
        }
    }
}

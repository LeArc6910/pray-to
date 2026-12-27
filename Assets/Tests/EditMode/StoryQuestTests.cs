using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The side quests (quests.csv, StoryQuests.cs, World.Quests.cs, Docs/Story.md 곁이야기): each kept by its name, several of
    // one person at once, each kind of thing to do, and what they change of the talk around them. The rules are tried on a
    // sheet of the test's own; the shipped one is only looked over.
    public class StoryQuestTests
    {
        const string Head = "quest,stage,chapter,slot,name,who,opens,lines,goal,todo,time,found,leaves,reward,hint,rumor,choices,next,thanks,gone\n";
        const string Chapter = "3장 · 숨겨진 왕";
        const string Maren = "harbor_master", Ida = "fisher_ida";

        static string Tale(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Story/" + file));

        // One row by its columns' names, in the sheet's order.
        static string Row(params (string Column, string Value)[] values)
        {
            var columns = Head.Trim().Split(',');
            foreach (var (column, _) in values) CollectionAssert.Contains(columns, column);
            return string.Join(",", columns.Select(c => values.FirstOrDefault(v => v.Column == c).Value ?? "")) + "\n";
        }

        static string First(string quest, string stage, string who, params (string, string)[] more) =>
            Row(new[] { ("quest", quest), ("stage", stage), ("who", who), ("chapter", Chapter), ("slot", "person"), ("name", quest) }.Concat(Said(more)).ToArray());

        static string Then(string quest, string stage, string who, params (string, string)[] more) =>
            Row(new[] { ("quest", quest), ("stage", stage), ("who", who) }.Concat(Said(more)).ToArray());

        static (string, string)[] Said((string Column, string Value)[] more) =>
            more.Any(m => m.Column == "lines") ? more : more.Append(("lines", "[보통] 말.")).ToArray();

        static StoryData Read(string rows, string characters = null) =>
            StorySheet.Parse(Tale(StorySheet.PlacesFile), characters ?? Tale(StorySheet.CharactersFile), Tale(StorySheet.StoryFile), Gear.Data, Bosses.Staged, questsCsv: Head + rows);

        static StoryData Good(string rows, string characters = null)
        {
            var story = Read(rows, characters);
            // The shipped people speak of the shipped quests, which these rows stand in for.
            var shipped = Tales.Shipped.Quests.Select(q => $"'{q.Id}'").ToList();
            var errors = story.Errors.Where(e => !(e.Contains("quests.csv에 없습니다") && shipped.Any(e.Contains))).ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors));
            return story;
        }

        static WorldHost Host(StoryData story, int enemies = 0) => new WorldHost(4, Monsters.Shipped, Gear.Data, new HostConfig { MapVersion = WorldGenerator.LairVersion, MapSize = WorldGenerator.GameSize },
            new WorldConfig { EnemyTarget = enemies }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: story);

        static void StandBeside(World world, Player player, string id) =>
            player.Position = world.Places.SelectMany(p => p.PeopleAt(world.Clock, world.DayMinutes, player.StoryChoices)).First(p => p.Character.Id == id).At + new Vec2(0, -0.9f);

        static void Run(World world, int ticks)
        {
            for (int i = 0; i < ticks; i++) world.Step();
        }

        static string StageOf(World world, Player player, int quest) => world.QuestOf(player, world.Story.Quests[quest])?.Stage.Id;

        // The clock moved on to a part of the day (Calendar.Phase).
        static void Until(World world, DayPhase phase)
        {
            for (int i = 0; i < 48 && Calendar.Phase(world.Clock) != phase; i++) world.RestoreClock(world.Clock + Calendar.TicksPerDay / 48);
            Assert.AreEqual(phase, Calendar.Phase(world.Clock));
        }

        [Test]
        public void TheShippedSheetKeepsItsPromises()
        {
            var story = Tales.Shipped;
            Assert.IsEmpty(story.Errors, string.Join("\n", story.Errors));
            StoryAssert(story);
        }

        // What Docs/StoryReview.md 3절 asks of the quests, for whatever is in the sheet: at most two to a place of a chapter,
        // things to bring only in the place for them, and something in the world that changes once each is done.
        static void StoryAssert(StoryData story)
        {
            foreach (var slot in story.Quests.GroupBy(q => (q.Chapter, q.Slot))) Assert.LessOrEqual(slot.Count(), 2, $"{slot.Key}");
            // A chapter goes in whole: ten, two to each place.
            foreach (var chapter in story.Quests.GroupBy(q => q.Chapter)) Assert.AreEqual(10, chapter.Count(), chapter.Key + ": 한 장은 열 개입니다");
            var conditions = story.EveryLook.SelectMany(c => c.Lines.Select(l => l.When).Append(c.When))
                .Concat(story.Steps.SelectMany(s => s.Lines.Select(l => l.When)))
                .Concat(story.Asks.SelectMany(a => a.Lines.Select(l => l.When).Append(a.When)))
                .Concat(story.Townsfolk.SelectMany(t => t.Says.Select(s => s.When)))
                .Where(w => w != null).SelectMany(w => w.Terms).Where(t => t.Quest != null).Select(t => t.Quest).ToHashSet();
            foreach (var quest in story.Quests)
            {
                if (quest.Stages.Any(s => s.Goal == QuestGoal.Have)) Assert.AreEqual(QuestSlot.Life, quest.Slot, quest.Id + ": 모아 오기는 생활 자리에만");
                Assert.IsTrue(quest.Stages.Any(s => s.Rewards.Count > 0), quest.Id + ": 보상이 없습니다");
                Assert.IsTrue(conditions.Contains(quest.Id), quest.Id + ": 마친 뒤 바뀌는 말이나 사람이 없습니다(?quest:" + quest.Id + ")");
                foreach (var (_, text, _) in quest.Stages.SelectMany(s => s.Lines.Concat(s.Found)))
                    Assert.LessOrEqual(StoryMood.Split(text).Text.Length, 45, quest.Id + ": " + text);
            }
        }

        // The things the shipped quests send to look at, and those they leave, are there in the towns as they are laid out now:
        // a sheet that asks for a thing the town may lack would send the player to the middle of it.
        [Test]
        public void WhatTheShippedQuestsPointAtIsInEveryTown([Values(1UL, 2UL, 3UL)] ulong seed)
        {
            var made = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Shipped.Arenas, WorldGenerator.LairVersion, Tiles.Shipped.Terrain);
            // A step or two from the nth thing of the kind, there being that many; not in a wall and not past the place's edge.
            void Near(PlaceDefinition place, TileType? what, int nth, System.Func<PlaceSite, Vec2> spot, string quest)
            {
                var site = made.Places.Single(p => p.Definition == place);
                var at = spot(site);
                Assert.IsFalse(made.Map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y)), quest + ": 벽 속입니다");
                if (what == null) return;
                var all = new List<Vec2>();
                for (int y = site.Y - site.Radius; y <= site.Y + site.Radius; y++)
                    for (int x = site.X - site.Radius; x <= site.X + site.Radius; x++)
                        if (made.Map.InBounds(x, y) && made.Map[x, y] == what) all.Add(TileMap.Center(x, y));
                Assert.GreaterOrEqual(all.Count, nth, $"{quest}: {place.Id}에 {what}");
                Assert.LessOrEqual(all.Min(t => (t - at).Length), 4.5f, $"{quest}: {what}에서 멉니다");
            }
            var leftAt = new Dictionary<(int, int), string>();
            foreach (var stage in Tales.Shipped.Quests.SelectMany(q => q.Stages))
            {
                if (stage.Goal == QuestGoal.Look) Near(stage.Place, stage.Beside, stage.BesideNth, s => Quests.SpotOf(made.Map, s, stage), stage.Quest.Id);
                if (stage.Leaves is QuestKeepsake left)
                {
                    Near(left.Place, left.Beside, left.BesideNth, s => Quests.SpotOf(made.Map, s, left), stage.Quest.Id);
                    var at = Quests.SpotOf(made.Map, made.Places.Single(p => p.Definition == left.Place), left);
                    Assert.IsFalse(Structures.IsDecor(made.Map[TileMap.Cell(at.X), TileMap.Cell(at.Y)]), stage.Quest.Id + ": 다른 물건 위에 놓입니다");
                    // Every one of them may stand at once: no two quests' on the same tile, nor under someone's feet.
                    var cell = (TileMap.Cell(at.X), TileMap.Cell(at.Y));
                    if (leftAt.TryGetValue(cell, out string other)) Assert.AreEqual(other, stage.Quest.Id, "두 곁이야기의 물건이 한 칸에 겹칩니다");
                    leftAt[cell] = stage.Quest.Id;
                    var site = made.Places.Single(p => p.Definition == left.Place);
                    Assert.IsFalse(site.People.Any(p => (TileMap.Cell(p.At.X), TileMap.Cell(p.At.Y)) == cell), stage.Quest.Id + ": 사람이 선 자리입니다");
                    // Seen whole: nothing solid or drawn right before it (a stall hid half the pot by the well, 2026-12-27).
                    var before = made.Map[cell.Item1, cell.Item2 - 1];
                    Assert.IsFalse(made.Map.IsSolid(cell.Item1, cell.Item2 - 1) || Structures.IsDecor(before) || TileMap.IsDoor(before), $"{stage.Quest.Id}: 앞의 {before}에 가립니다");
                }
            }
        }

        // A thing that a quest leaves is there for those who did that stage, the choice they took included, and for no one else.
        [Test]
        public void WhatAQuestLeavesIsForThoseWhoDidIt()
        {
            var story = Good(First("lamp", "ask", Maren, ("leaves", "Lantern:old_temple:2:1"), ("choices", "불을 켠다>lit|그냥 둔다>dark"))
                + Then("lamp", "lit", Maren, ("leaves", "Bench:dawn_village:Well"), ("next", "end")) + Then("lamp", "dark", Maren, ("leaves", "Barrel:dawn_village:Well:1")));
            var world = Host(story).World;
            var player = world.AddPlayer("a", null);
            var other = world.AddPlayer("b", null);
            TileType[] Left(Player p) => Quests.Left(story, p.Quests).Select(l => l.What).ToArray();
            StandBeside(world, player, Maren);
            Assert.IsEmpty(Left(player));
            Assert.IsTrue(world.TalkInQuest(player.Id, 0));
            Assert.IsEmpty(Left(player), "not before it is answered");
            Assert.IsTrue(world.ChooseInQuest(player.Id, 0, 0));
            CollectionAssert.AreEqual(new[] { TileType.Lantern }, Left(player));
            Assert.IsTrue(world.TalkInQuest(player.Id, 0));
            CollectionAssert.AreEqual(new[] { TileType.Lantern, TileType.Bench }, Left(player));
            Assert.IsEmpty(Left(other));
        }

        [Test]
        public void ABrokenSheetSaysWhere()
        {
            void Wrong(string rows, string says)
            {
                var errors = Read(rows).Errors;
                Assert.IsTrue(errors.Any(e => e.Contains(QuestSheet.File) && e.Contains(says)), $"'{says}': {string.Join(" / ", errors)}");
            }
            Wrong(First("A b", "s", Maren), "A b");
            Wrong(First("a", "end", Maren), "end");
            Wrong(First("a", "s", "nobody"), "nobody");
            Wrong(First("a", "s", Maren).Replace(Chapter, "9장"), "9장");
            Wrong(First("a", "s", Maren).Replace("person", "kitchen"), "kitchen");
            Wrong(First("a", "s", Maren, ("lines", "?past:1 말")), "조건 없는");
            Wrong(First("a", "s", Maren, ("lines", "")), "lines");
            Wrong(First("a", "s", Maren, ("goal", "fly:up")), "fly:up");
            Wrong(First("a", "s", Maren, ("goal", "reach:nowhere")), "nowhere");
            Wrong(First("a", "s", Maren, ("goal", "look:old_temple:50:0"), ("todo", "본다"), ("found", "글")), "안이어야");
            Wrong(First("a", "s", Maren, ("goal", "look:dawn_village:Fountainn"), ("todo", "본다"), ("found", "글")), "Fountainn");
            Wrong(First("a", "s", Maren, ("goal", "look:dawn_village:Well:0"), ("todo", "본다"), ("found", "글")), "1~99");
            Wrong(First("a", "s", Maren, ("goal", "look:dawn_village:3"), ("todo", "본다"), ("found", "글")), "<칸 종류>");
            Wrong(First("a", "s", Maren, ("leaves", "Lantern")), "leaves");
            Wrong(First("a", "s", Maren, ("leaves", "Lantern:nowhere")), "nowhere");
            Wrong(First("a", "s", Maren, ("leaves", "Wall:dawn_village")), "한 칸짜리 꾸밈");
            Wrong(First("a", "s", Maren, ("goal", "look:old_temple"), ("found", "글")), "todo");
            Wrong(First("a", "s", Maren, ("goal", "look:old_temple"), ("todo", "본다")), "found");
            Wrong(First("a", "s", Maren, ("goal", "poi:chest")), "do:poi");
            Wrong(First("a", "s", Maren, ("goal", "elite:0")), "1~99");
            Wrong(First("a", "s", Maren, ("goal", "do:nothing:1"), ("todo", "한다")), "nothing");
            Wrong(First("a", "s", Maren, ("goal", "boss:crown_wraith"), ("time", "night")), "time");
            Wrong(First("a", "s", Maren, ("time", "noon")), "noon");
            Wrong(First("a", "s", Maren, ("choices", "하나>end")), "choices");
            Wrong(First("a", "s", Maren, ("choices", "하나>t|둘>end")), "'t'");
            Wrong(First("a", "s", Maren, ("next", "end")) + Then("a", "t", Maren), "'t'로 가는");
            Wrong(First("a", "s", Maren) + Then("a", "t", Maren, ("next", "s")), "닿지");
            Wrong(First("a", "s", Maren) + First("b", "s", Maren) + Then("a", "t", Maren), "이어서");
            Wrong(First("a", "s", Maren) + First("a", "t", Maren), "첫 줄");
            Wrong(First("a", "s", Maren, ("gone", "t")), "'t'");
            Wrong(First("a", "s", Maren, ("gone", "end")), "'end'");
            Wrong(First("a", "s", Maren, ("next", "end"), ("gone", "t")) + Then("a", "t", Maren), "다른 사람");
            Wrong(First("a", "s", Maren, ("next", "end"), ("gone", "t")) + Then("a", "t", Ida, ("goal", "have:slime_gel:1")), "말만 하는");
            Wrong(First("a", "s", Maren, ("next", "end"), ("gone", "t")) + Then("a", "t", Ida, ("time", "night")), "말만 하는");
            Wrong(First("a", "s", Maren, ("opens", "quest:none")), "none");
            Wrong(First("a", "s", Maren, ("opens", "quest:a/none")), "none");
            Wrong(First("a", "s", Maren, ("opens", "quest:a/s=1")), "답");
            Assert.IsNotEmpty(StorySheet.Parse(Tale(StorySheet.PlacesFile), Tale(StorySheet.CharactersFile), Tale(StorySheet.StoryFile), Gear.Data, Bosses.Staged, questsCsv: "quest,stage\n").Errors);
            // The other sheets' conditions are looked at too.
            Assert.IsTrue(Read("", Tale(StorySheet.CharactersFile).Replace("[", "?quest:none [")).Errors.Any(e => e.Contains(StorySheet.CharactersFile) && e.Contains("none")));
            // Without the sheet there are none.
            Assert.IsEmpty(StorySheet.Parse(Tale(StorySheet.PlacesFile), Tale(StorySheet.CharactersFile), Tale(StorySheet.StoryFile), Gear.Data, Bosses.Staged).Quests);
        }

        [Test]
        public void SeveralOfOnePersonGoOnApart()
        {
            var story = Good(First("talk", "ask", Maren, ("choices", "그래>yes|아니>no")) + Then("talk", "yes", Maren, ("reward", "xp:50"), ("next", "end")) + Then("talk", "no", Ida)
                + First("later", "s", Maren, ("opens", "quest:talk")) + First("bold", "s", Maren, ("opens", "quest:talk/ask=1")) + First("shy", "s", Maren, ("opens", "quest:talk/ask=2"))
                + First("bring", "s", Maren, ("goal", "have:slime_gel:3"), ("reward", "xp:10")));
            var world = Host(story).World;
            var player = world.AddPlayer("a", null);
            var other = world.AddPlayer("b", null);
            string[] Open(Player p) => world.QuestsOf(p).Select(q => q.Quest.Id).ToArray();
            CollectionAssert.AreEqual(new[] { "talk", "bring" }, Open(player));
            Assert.IsFalse(world.TalkInQuest(player.Id, 0), "far away");
            StandBeside(world, player, Maren);
            Assert.IsFalse(world.TalkInQuest(player.Id, 99));
            Assert.IsFalse(world.TalkInQuest(player.Id, 1), "not open yet");
            Assert.IsTrue(world.TalkInQuest(player.Id, 0));
            Assert.IsFalse(world.TalkInQuest(player.Id, 0), "told again, nothing changes");
            Assert.IsTrue(world.TalkInQuest(player.Id, 4), "another of the same person's at the same time");
            Assert.AreEqual("ask", StageOf(world, player, 0));
            Assert.IsFalse(world.ChooseInQuest(player.Id, 0, 2));
            Assert.IsFalse(world.ChooseInQuest(player.Id, 4, 0), "it asked nothing");
            Assert.IsTrue(world.ChooseInQuest(player.Id, 0, 0));
            Assert.AreEqual("yes", StageOf(world, player, 0));
            Assert.AreEqual((0, false), (player.JourneyStep, player.JourneyTaken), "the main story stays where it is");
            int before = player.Experience;
            Assert.IsTrue(world.TalkInQuest(player.Id, 0));
            Assert.AreEqual(before + 50, player.Experience);
            CollectionAssert.AreEqual(new[] { "later", "bold", "bring" }, Open(player), "what opens with it done, and with that answer");
            // Things to bring: told, held, handed over.
            Assert.IsFalse(world.TalkInQuest(player.Id, 4));
            var gel = Gear.Data.Materials.Single(m => m.Id == "slime_gel");
            player.Inventory.AddMaterial(gel, 5);
            Assert.IsTrue(world.TalkInQuest(player.Id, 4));
            Assert.AreEqual(2, player.Inventory.CountOf(gel));
            CollectionAssert.AreEqual(new[] { "talk", "bring" }, Open(other), "each has their own");
        }

        [Test]
        public void ASpotIsLookedAtAndTheNextFollowsBySelf()
        {
            var story = Good(First("trace", "ask", Maren, ("goal", "look:old_temple:3:-2"), ("todo", "발자국을 살펴본다"), ("found", "젖은 발자국이다."))
                + Then("trace", "second", Maren, ("lines", ""), ("goal", "look:old_temple"), ("todo", "제단을 살펴본다"), ("time", "night"), ("found", "글자가 빛난다.|@harbor_master 저건 뭐지?"))
                + Then("trace", "tell", Maren, ("reward", "xp:20")));
            Assert.IsNull(story.Quests[0].Stages[0].Found[0].Speaker, "what is seen has no speaker");
            var world = Host(story).World;
            var player = world.AddPlayer("a", null);
            Until(world, DayPhase.Day);
            Assert.IsFalse(world.LookInQuest(player.Id, 0), "not taken");
            StandBeside(world, player, Maren);
            Assert.IsTrue(world.TalkInQuest(player.Id, 0));
            Assert.IsFalse(world.LookInQuest(player.Id, 0), "not there");
            var site = world.SiteOf(story.Place("old_temple"));
            var spot = Quests.SpotOf(world.Map, site, story.Quests[0].Stages[0]);
            Assert.IsFalse(world.Map.IsSolid(TileMap.Cell(spot.X), TileMap.Cell(spot.Y)));
            player.Position = spot;
            Assert.IsTrue(world.LookInQuest(player.Id, 0));
            Assert.AreEqual("second", StageOf(world, player, 0));
            Assert.IsTrue(world.QuestOf(player, story.Quests[0]).Value.Taken, "nothing said for it: theirs at once");
            player.Position = Quests.SpotOf(world.Map, site, story.Quests[0].Stages[1]);
            Assert.IsFalse(world.LookInQuest(player.Id, 0), "not at night yet");
            Until(world, DayPhase.Night);
            Assert.IsTrue(world.LookInQuest(player.Id, 0));
            StandBeside(world, player, Maren);
            Assert.IsTrue(world.TalkInQuest(player.Id, 0));
            Assert.IsNull(StageOf(world, player, 0));
            CollectionAssert.AreEqual(new[] { "ask", "second", "tell" }, player.Quests["trace"].Passed.Select(p => p.Stage));
        }

        [Test]
        public void ATalkMayWaitForItsTime()
        {
            var story = Good(First("dawn", "s", Maren, ("time", "night")));
            var world = Host(story).World;
            var player = world.AddPlayer("a", null);
            Until(world, DayPhase.Day);
            StandBeside(world, player, Maren);
            Assert.IsFalse(world.TalkInQuest(player.Id, 0));
            Until(world, DayPhase.Night);
            StandBeside(world, player, Maren);
            Assert.IsTrue(world.TalkInQuest(player.Id, 0));
        }

        [Test]
        public void APlaceABossAndAThingDoneFinishByThemselves()
        {
            var story = Good(First("reach", "s", Maren, ("goal", "reach:old_temple")) + First("boss", "s", Maren, ("goal", "boss:crown_wraith"))
                + First("level", "s", Maren, ("goal", "do:level:3"), ("todo", "레벨을 올린다")));
            var world = Host(story).World;
            var player = world.AddPlayer("a", null);
            StandBeside(world, player, Maren);
            for (int i = 0; i < 3; i++) Assert.IsTrue(world.TalkInQuest(player.Id, i));
            Run(world, World.TicksPerSecond);
            Assert.AreEqual(3, world.QuestsOf(player).Count);
            var site = world.SiteOf(story.Place("old_temple"));
            player.Position = Quests.SpotOf(world.Map, site, story.Quests[0].Stages[0]);
            player.Records[(RecordKind.Boss, "crown_wraith")] = 1;
            Run(world, World.TicksPerSecond);
            CollectionAssert.AreEqual(new[] { "level" }, world.QuestsOf(player).Select(q => q.Quest.Id));
            player.Experience = Leveling.TotalFor(3);
            Run(world, World.TicksPerSecond);
            Assert.IsEmpty(world.QuestsOf(player));
        }

        [Test]
        public void CampsAndShrinesCountFromTheAsking()
        {
            var story = Good(First("camp", "s", Maren, ("goal", "poi:camp:2")) + First("pray", "s", Maren, ("goal", "poi:shrine")));
            var world = Host(story).World;
            var player = world.AddPlayer("a", null);
            var camp = world.Pois.First(p => p.Kind == PoiKind.Camp);
            var shrine = world.Pois.First(p => p.Kind == PoiKind.Shrine);
            void Rest()
            {
                player.Position = camp.Center + new Vec2(0, -1);
                Run(world, World.TicksPerSecond * 8);
                player.Position = shrine.Center + new Vec2(0, -1);
                Run(world, 2);
            }
            Rest();
            StandBeside(world, player, Maren);
            Assert.IsTrue(world.TalkInQuest(player.Id, 0));
            Assert.IsTrue(world.TalkInQuest(player.Id, 1));
            Assert.AreEqual(0, world.QuestOf(player, story.Quests[0]).Value.Count, "the rest before does not count");
            Rest();
            Assert.AreEqual(1, world.QuestOf(player, story.Quests[0]).Value.Count);
            Rest();
            Run(world, World.TicksPerSecond);
            Assert.IsNull(world.QuestOf(player, story.Quests[0]));
            player.Position = shrine.Center + new Vec2(0, -1);
            Assert.IsTrue(world.UsePoi(player.Id, shrine.Index));
            Run(world, World.TicksPerSecond);
            Assert.IsEmpty(world.QuestsOf(player));
        }

        [Test]
        public void ABandOfElitesCountsOnceForAllNear()
        {
            var story = Good(First("band", "s", Maren, ("goal", "elite:1")) + First("bands", "s", Maren, ("goal", "elite:2")));
            var host = Host(story, 200);
            var world = host.World;
            var players = new[] { world.AddPlayer("a", null), world.AddPlayer("b", null), world.AddPlayer("c", null) };
            foreach (var player in players)
            {
                StandBeside(world, player, Maren);
                Assert.IsTrue(world.TalkInQuest(player.Id, 0));
                Assert.IsTrue(world.TalkInQuest(player.Id, 1));
            }
            int fallen = 0;
            foreach (var camp in host.Generated.Rooms.Nodes.Where(n => n.Role == RoomRole.Elite && !world.InSafePlace(n.Center)))
            {
                players[0].Position = players[1].Position = camp.Center;
                foreach (var player in players.Take(2)) player.Health = player.Stats.MaxHealth;
                world.Step();
                var pack = world.Packs.SingleOrDefault(p => p.Room == camp && p.Elite != EliteRank.None);
                if (pack == null || !pack.Active) continue;
                var band = world.MembersOf(pack).ToList();
                Assert.IsNotEmpty(band);
                foreach (var enemy in band)
                {
                    enemy.Health = 0;
                    world.Step();
                }
                foreach (var player in players.Take(2)) player.Health = player.Stats.MaxHealth;
                Run(world, World.TicksPerSecond);
                fallen++;
                foreach (var near in players.Take(2))
                {
                    Assert.IsNull(world.QuestOf(near, story.Quests[0]));
                    Assert.AreEqual(fallen == 1 ? 1 : (int?)null, world.QuestOf(near, story.Quests[1])?.Count, "a band is one, however many fell");
                }
                if (fallen == 2) break;
            }
            Assert.AreEqual(2, fallen);
            Assert.AreEqual(0, world.QuestOf(players[2], story.Quests[0]).Value.Count, "far away");
        }

        [Test]
        public void WhatIsDoneChangesWhoIsThereAndWhatIsSaid()
        {
            // Ida keeps away until the quest is done, and says another thing after it.
            string characters = Tale(StorySheet.CharactersFile);
            var table = characters.Split('\n');
            string ida = table.First(l => l.StartsWith(Ida + ","));
            var columns = table[0].Trim().Split(',').ToList();
            var fields = ida.Split(',');
            Assert.AreEqual(columns.Count, fields.Length, "the row has no quoted commas");
            string With(string place, string when)
            {
                var row = fields.ToArray();
                row[columns.IndexOf("place")] = place;
                row[columns.IndexOf("when")] = when;
                return string.Join(",", row);
            }
            string changed = characters.Replace(ida, With("iron_valley", "quest:move") + "\n" + With("mist_harbor", ""));
            var story = Good(First("move", "s", Maren), changed);
            var world = Host(story).World;
            var player = world.AddPlayer("a", null);
            string PlaceOf(Player p) => world.Places.First(s => s.PeopleAt(world.Clock, world.DayMinutes, p.StoryChoices).Any(x => x.Character.Id == Ida)).Definition.Id;
            Assert.AreEqual("mist_harbor", PlaceOf(player));
            StandBeside(world, player, Maren);
            Assert.IsTrue(world.TalkInQuest(player.Id, 0));
            Assert.AreEqual("iron_valley", PlaceOf(player));
            Assert.AreEqual("mist_harbor", PlaceOf(world.AddPlayer("b", null)));
            Assert.IsTrue(StoryWhen.Parse("quest:move").Holds(world.PastOf(player)));
            Assert.IsFalse(StoryWhen.Parse("!quest:move").Holds(world.PastOf(player)));
            Assert.IsTrue(StoryWhen.Parse("quest:move/s").Holds(world.PastOf(player)));
        }

        [Test]
        public void AQuestReachesTheClientItsSaveAndAnotherHost()
        {
            var story = Good(First("bring", "s", Maren, ("goal", "have:slime_gel:3")) + First("ask", "s", Maren, ("choices", "하나>end|둘>end")));
            var host = Host(story);
            WorldClient Join(WorldHost to, ulong connection, byte[] character)
            {
                var client = new WorldClient("key" + connection, "앨리스", Monsters.Shipped, Bosses.Staged, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = story, Character = character };
                to.Receive(connection, client.JoinMessage());
                return client;
            }
            void Pass(WorldHost from, params (ulong Connection, WorldClient Client)[] clients)
            {
                for (int i = 0; i < 4; i++)
                {
                    from.Tick();
                    foreach (var message in from.TakeOutgoing())
                        foreach (var (connection, client) in clients) if (message.Connection == connection) client.Receive(message.Data);
                }
            }
            var first = Join(host, 1, null);
            var second = Join(host, 2, null);
            Pass(host, (1, first), (2, second));
            var player = host.World.Players.First();
            StandBeside(host.World, player, Maren);
            CollectionAssert.AreEqual(new[] { "bring", "ask" }, first.QuestsFrom(story.Character(Maren)).Select(q => q.Quest.Id));
            host.Receive(1, first.TalkQuestCommand(story.Quests[0]));
            host.Receive(1, first.ChooseQuestCommand(story.Quests[1], 1));
            Pass(host, (1, first), (2, second));
            Assert.IsTrue(first.CurrentQuests.Single().Taken);
            Assert.AreEqual(2, first.Quests["ask"].Passed.Single().Answer);
            Assert.AreEqual(3, first.NeededMaterials()[Gear.Data.Materials.Single(m => m.Id == "slime_gel")].Count);
            Assert.IsEmpty(second.Quests);

            var saved = first.SaveCharacter();
            var again = Host(story);
            var later = Join(again, 3, saved);
            Pass(again, (3, later));
            Assert.IsTrue(later.CurrentQuests.Single().Taken);
            Assert.IsTrue(later.Quests["ask"].Done);
        }

        [Test]
        public void ASaveStandsWhereItStoodWhenRowsComeAndGo()
        {
            var old = Good(First("a", "one", Maren) + Then("a", "two", Maren) + Then("a", "three", Maren) + First("gone", "s", Maren));
            var world = Host(old).World;
            var player = world.AddPlayer("a", null);
            StandBeside(world, player, Maren);
            for (int i = 0; i < 1; i++) Assert.IsTrue(world.TalkInQuest(player.Id, 0));
            Assert.IsTrue(world.TalkInQuest(player.Id, 1));
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), 7, quests: player.Quests.Select(q => (q.Key, q.Value)).ToList());
            // A row before, its stage taken out, and one quest gone from the sheet.
            var changed = Good(First("new", "s", Ida) + First("a", "zero", Maren) + Then("a", "one", Maren) + Then("a", "three", Maren));
            var read = CharacterSave.Read(bytes, Gear.Data);
            var there = Host(changed).World;
            var back = there.AddPlayer("a", null);
            there.RestoreQuests(back, read.Quests);
            Assert.AreEqual("three", StageOf(there, back, 1), "the one after the last passed");
            Assert.IsTrue(back.Quests["gone"].Done, "kept for the build that has it");
            StandBeside(there, back, Maren);
            Assert.IsTrue(there.TalkInQuest(back.Id, 1));
            Assert.IsTrue(back.Quests["a"].Done);

            // Format 30 ended where the quests begin.
            var plain = CharacterSave.Write(new Equipment(), new Inventory(), 77);
            var before = plain.Take(plain.Length - 2).ToArray();
            before[4] = CharacterSave.QuestVersion - 1;
            Assert.AreEqual(77, CharacterSave.Read(before, Gear.Data).Experience);
            Assert.IsEmpty(CharacterSave.Read(before, Gear.Data).Quests);
        }

        // The quests Kyle has a stage of: all of them had no end once he lay down by the door (54=3, Docs/StoryReview.md 7.1).
        static readonly string[] Kyles =
        {
            "lost_signs", "night_steps", "short_coat", "sword_by_mouth", "three_cures", "hot_porridge", "knock_below", "snore_guard", "empty_grave", "queen_supper",
        };
        const int EndingAsk = 53, QueenAsk = 8;

        // A player past the question of how it ends (before it for an ending of 0), with those answers (from 1), as a save of theirs brings them in.
        static Player Loaded(World world, int queen, int ending, params (string Quest, QuestState State)[] quests)
        {
            var read = CharacterSave.Read(CharacterSave.Write(new Equipment(), new Inventory(), 7, quests: quests.ToList()), Gear.Data);
            var player = world.AddPlayer("a", null);
            if (ending == 0) world.RestoreJourney(player, 50, false, null, new[] { (QueenAsk, queen - 1) });
            else world.RestoreJourney(player, 58, false, null, new[] { (QueenAsk, queen - 1), (EndingAsk, ending - 1) });
            world.RestoreQuests(player, read.Quests);
            return player;
        }

        // At a stage, by the first way there; what it counts is done, so that only the people are left to find.
        static QuestState Standing(QuestStage at, bool taken)
        {
            var from = new Dictionary<int, (int Stage, int Answer)>();
            var next = new Queue<QuestStage>(new[] { at.Quest.Stages[0] });
            while (next.Count > 0)
            {
                var stage = next.Dequeue();
                var ways = stage.Choices.Count > 0 ? stage.Choices.Select((c, i) => (To: c.Next, Answer: i + 1)) : new[] { (To: stage.Next, Answer: 0) };
                foreach (var (to, answer) in ways)
                    if (to > 0 && to < at.Quest.Stages.Count && !from.ContainsKey(to))
                    {
                        from[to] = (stage.Index, answer);
                        next.Enqueue(at.Quest.Stages[to]);
                    }
            }
            var state = new QuestState { Stage = at.Id, Taken = taken, Count = taken && at.Counts ? at.Count : 0 };
            for (int i = at.Index; i > 0; i = from[i].Stage) state.Passed.Insert(0, (at.Quest.Stages[from[i].Stage].Id, from[i].Answer));
            return state;
        }

        // Plays a quest on to its end, or as far as there is someone to talk to; the stages gone through.
        static List<string> PlayOn(World world, Player player, QuestDefinition quest, int answer)
        {
            var went = new List<string>();
            for (int i = 0; i < 20 && world.QuestOf(player, quest) is QuestNow now; i++)
            {
                var stage = now.Stage;
                went.Add(stage.Id);
                if (!now.Taken || stage.ByTalk)
                {
                    if (!world.Places.SelectMany(p => p.PeopleAt(world.Clock, world.DayMinutes, player.StoryChoices)).Any(p => p.Character.Id == stage.Who.Id)) return went;
                    StandBeside(world, player, stage.Who.Id);
                    if (stage.Goal == QuestGoal.Have && stage.Material != null) player.Inventory.AddMaterial(stage.Material, stage.Count);
                    else if (stage.Goal == QuestGoal.Have) player.Inventory.AddConsumable(stage.Consumable, stage.Count);
                    bool told = world.TalkInQuest(player.Id, quest.Index);
                    if (stage.Choices.Count > 0) Assert.IsTrue(world.ChooseInQuest(player.Id, quest.Index, answer), $"{quest.Id}/{stage.Id}");
                    else Assert.IsTrue(told, $"{quest.Id}/{stage.Id}");
                }
                else if (stage.Goal == QuestGoal.Look)
                {
                    if (stage.Times.Count > 0) Until(world, stage.Times[0]);
                    player.Position = Quests.SpotOf(world.Map, world.SiteOf(stage.Place), stage);
                    Assert.IsTrue(world.LookInQuest(player.Id, quest.Index), $"{quest.Id}/{stage.Id}");
                }
                else
                {
                    Assert.IsTrue(stage.Counts && now.Count >= stage.Count, $"{quest.Id}/{stage.Id}");
                    Run(world, World.TicksPerSecond);
                }
            }
            return went;
        }

        // Whoever took one of Kyle's to the end where he sleeps can still finish it, from wherever they stood in it: an old
        // save too, which is read here as it was written before.
        [Test]
        public void AQuestOfKylesEndsWithoutHim([ValueSource(nameof(Kyles))] string id, [Values(1, 2)] int queen)
        {
            var quest = Tales.Shipped.Quests.Single(q => q.Id == id);
            var world = Host(Tales.Shipped).World;
            var stuck = new List<string>();
            foreach (var stage in quest.Stages.Where(s => s.Who.Id == "hero"))
                foreach (bool taken in new[] { false, true })
                    foreach (int answer in new[] { 0, 1 })
                    {
                        var player = Loaded(world, queen, 3, (id, Standing(stage, taken)));
                        var went = PlayOn(world, player, quest, answer);
                        if (!player.Quests[id].Done) stuck.Add($"{stage.Id}{(taken ? "*" : "")} → {string.Join(" → ", went)}");
                        world.RemovePlayer(player.Id);
                    }
            Assert.IsEmpty(stuck, "카일이 없으면 끝낼 수 없습니다:\n" + string.Join("\n", stuck));
        }

        // Whoever an ending takes out of the world has someone who speaks for them, in every quest there is, and who is there.
        [Test]
        public void WhoeverAnEndingTakesHasSomeoneToSpeakForThem([Values(1, 2)] int queen, [Values(1, 2, 3, 4)] int ending)
        {
            var before = new Dictionary<int, int> { [QueenAsk] = queen - 1 };
            var after = new Dictionary<int, int>(before) { [EndingAsk] = ending - 1 };
            var stages = Tales.Shipped.Quests.SelectMany(q => q.Stages).Where(s => !s.Who.As(before).Hidden && s.Who.As(after).Hidden).ToList();
            foreach (var stage in stages)
            {
                Assert.IsNotNull(stage.Gone, $"{stage.Quest.Id}/{stage.Id}: gone이 없습니다");
                Assert.IsFalse(stage.Gone.Who.As(after).Hidden, $"{stage.Quest.Id}/{stage.Gone.Id}");
            }
            CollectionAssert.AreEquivalent(ending == 3 ? Kyles : new string[0], stages.Select(s => s.Quest.Id).Distinct());
        }

        // Before the end and in the other three, each stage is Kyle's as it was.
        [Test]
        public void WhereKyleIsHisQuestsAreHisOwn([Values(0, 1, 2, 4)] int ending)
        {
            var world = Host(Tales.Shipped).World;
            foreach (var stage in Kyles.SelectMany(id => Tales.Shipped.Quest(id).Stages).Where(s => !s.StandsIn))
                foreach (bool taken in new[] { false, true })
                {
                    var state = Standing(stage, taken);
                    var player = Loaded(world, 1, ending, (stage.Quest.Id, state));
                    var now = world.QuestOf(player, stage.Quest).Value;
                    Assert.AreEqual((stage.Id, taken, state.Count), (now.Stage.Id, now.Taken, now.Count), $"{stage.Quest.Id}/{stage.Id}");
                    world.RemovePlayer(player.Id);
                }
        }

        // What needs nobody goes on as it was, a quest never begun is not begun, and when the ending is answered anew and he
        // is back, so is his stage.
        [Test]
        public void OnlyWhatNeedsHimIsSpokenForWhileHeIsGone()
        {
            var world = Host(Tales.Shipped).World;
            var steps = Tales.Shipped.Quest("night_steps");
            var player = Loaded(world, 1, 3, ("night_steps", Standing(steps.Stage("still"), true)));
            Assert.AreEqual("still", world.QuestOf(player, steps)?.Stage.Id, "the tree can still be looked at");
            foreach (string id in Kyles.Where(k => k != "night_steps")) Assert.IsNull(world.QuestOf(player, Tales.Shipped.Quest(id)), id);

            world.RestoreQuests(player, new[] { ("night_steps", Standing(steps.Stage("tell"), false)) });
            Assert.AreEqual("left", world.QuestOf(player, steps)?.Stage.Id);
            Assert.AreEqual("tell", player.Quests["night_steps"].Stage, "nothing of it is saved until it is told");
            world.RestoreJourney(player, 58, false, null, new[] { (QueenAsk, 0), (EndingAsk, 0) });
            Assert.AreEqual("tell", world.QuestOf(player, steps)?.Stage.Id);
        }

        // The player's own screen has the same stage, with whom it can be pressed, and it is paid for once.
        [Test]
        public void TheClientIsLedToWhoSpeaksForHim()
        {
            var story = Tales.Shipped;
            var quest = story.Quest("night_steps");
            var host = Host(story);
            var client = new WorldClient("key1", "앨리스", Monsters.Shipped, Bosses.Staged, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = story };
            host.Receive(1, client.JoinMessage());
            void Pass()
            {
                for (int i = 0; i < 4; i++)
                {
                    host.Tick();
                    foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
                }
            }
            Pass();
            var player = host.World.Players.First();
            host.World.RestoreJourney(player, 58, false, null, new[] { (QueenAsk, 1), (EndingAsk, 2) });
            host.World.RestoreQuests(player, new[] { (quest.Id, Standing(quest.Stage("tell"), true)) });
            StandBeside(host.World, player, "lu");
            Pass();
            var now = client.QuestsFrom(story.Character("lu")).Single(q => q.Quest == quest);
            Assert.AreEqual("left", now.Stage.Id);
            Assert.IsTrue(client.Reports(now));
            Assert.IsFalse(client.CurrentQuests.Any(q => q.Stage.Who.Id == "hero"));

            var coin = Gear.Data.Materials.Single(m => m.Id == "coin");
            int coins = player.Inventory.CountOf(coin);
            host.Receive(1, client.TalkQuestCommand(quest));
            host.Receive(1, client.TalkQuestCommand(quest));
            Pass();
            Assert.IsTrue(client.Quests[quest.Id].Done);
            Assert.AreEqual(coins + 50, player.Inventory.CountOf(coin));
            Assert.AreEqual("left", client.Quests[quest.Id].Passed.Last().Stage);
        }

        // An ending moves people (characters.csv when: Lu to the nest, the city or the village), and what is told of them has
        // to follow (Docs/StoryReview.md 7.1): every step and stage, under every ending and either answer to the queen's
        // question, leads to where its person really stands, or is told for them by another (gone).
        static IEnumerable<(World World, Player Player, int Queen, int Ending)> Endings(StoryData story)
        {
            var world = Host(story).World;
            foreach (int queen in new[] { 1, 2 })
                foreach (int ending in new[] { 0, 1, 2, 3, 4 })
                {
                    var player = Loaded(world, queen, ending);
                    yield return (world, player, queen, ending);
                    world.RemovePlayer(player.Id);
                }
        }

        static PlaceDefinition StandsAt(World world, Player player, CharacterDefinition who) =>
            world.Places.FirstOrDefault(p => p.PeopleAt(world.Clock, world.DayMinutes, player.StoryChoices).Any(c => c.Character.Id == who.Id))?.Definition;

        // The stage as it is had by this player, whatever stage of whichever quest it is.
        static QuestNow Had(World world, Player player, QuestStage stage, bool taken)
        {
            world.RestoreQuests(player, new[] { (stage.Quest.Id, Standing(stage, taken)) });
            return world.QuestOf(player, stage.Quest).Value;
        }

        [Test]
        public void EveryStageLeadsToWhereItsPersonIs()
        {
            var story = Tales.Shipped;
            var wrong = new List<string>();
            foreach (var (world, player, queen, ending) in Endings(story))
            {
                void Check(string what, CharacterDefinition who, PlaceDefinition to)
                {
                    var at = StandsAt(world, player, who);
                    if (at == null || to != at) wrong.Add($"{queen}/{ending} {what}: {who.Id} is at {at?.Id ?? "nowhere"}, led to {to?.Id ?? "nowhere"}");
                    if (ending == 0 && to != who.Place) wrong.Add($"before the ending {what}: {to?.Id}");
                }
                foreach (var quest in story.Quests)
                    foreach (var stage in quest.Stages.Where(s => !s.StandsIn))
                        foreach (bool taken in new[] { false, true })
                        {
                            var now = Had(world, player, stage, taken);
                            var to = now.Stage.LeadsTo(now.Taken, player.StoryChoices);
                            // Out in the world, it is the place it names.
                            if (now.Taken && !now.Stage.ByTalk) Assert.AreEqual(now.Stage.Place, to, quest.Id + "/" + stage.Id);
                            else Check($"{quest.Id}/{stage.Id} {(taken ? "taken" : "")}", now.Stage.Who, to);
                        }
                // Of the story's own steps, those one can stand at with these answers: the last ones follow the ending.
                foreach (var step in story.Steps.Where(s => ending == 0 ? s.Index <= EndingAsk : s.Index > EndingAsk))
                {
                    if (step.Who.As(player.StoryChoices).Hidden) continue;
                    Check($"step {step.Index + 1}", step.Who, step.LeadsTo(false, player.StoryChoices));
                    if (step.Goal == StoryGoal.Reach) Assert.AreEqual(step.Place, step.LeadsTo(true, player.StoryChoices));
                    else Check($"step {step.Index + 1} taken", step.Who, step.LeadsTo(true, player.StoryChoices));
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // Nor is Lu told of at the hut once she has left it, by the way there, the thanks or what is said: Kyle is not at her
        // side to speak, nor she at his. Before the ending, and under the one she stays for, all of it is as it was.
        [Test]
        public void NobodySpeaksWhereTheyNoLongerLive()
        {
            var story = Tales.Shipped;
            var wrong = new List<string>();
            foreach (var (world, player, queen, ending) in Endings(story))
                foreach (var stage in story.Quests.SelectMany(q => q.Stages).Where(s => !s.StandsIn && (s.Who.Id == "lu" || s.Who.Id == "hero")))
                    foreach (bool taken in new[] { false, true })
                    {
                        var now = Had(world, player, stage, taken);
                        string at = $"{queen}/{ending} {stage.Quest.Id}/{stage.Id}";
                        bool home = ending < 2;
                        if (home)
                        {
                            Assert.AreEqual(now.Stage.Rumor.Replace("{place}", "용사의 오두막"), now.Stage.HintFor(true, world.PastOf(player)), at);
                            Assert.AreEqual(now.Stage.Hint.Replace("{place}", "용사의 오두막"), now.Stage.HintFor(false, world.PastOf(player)), at);
                            continue;
                        }
                        var other = now.Stage.Who.Id == "lu" ? "hero" : "lu";
                        foreach (var (speaker, text, _) in now.Stage.LinesFor(world.PastOf(player)))
                            if (speaker != null && speaker.Id == other) wrong.Add($"{at}: {other} says \"{text}\"");
                        if (now.Stage.Who.Id != "lu") continue;
                        foreach (bool rumors in new[] { false, true })
                        {
                            string hint = now.Stage.HintFor(rumors, world.PastOf(player));
                            if (now.Stage.Hint.Contains("{place}")) StringAssert.StartsWith(StandsAt(world, player, now.Stage.Who).Name + " 루", hint, at);
                            if (hint.Contains("오두막의 루") || hint.Contains("오두막 루") || hint.Contains("오두막에서 루")) wrong.Add($"{at}: \"{hint}\"");
                        }
                    }
            Assert.IsEmpty(wrong, string.Join("\n", wrong.Distinct()));
        }

        // The rift altar takes the ending back and another is chosen (ChooseEndingAgain): the goal list and the map go where she has gone.
        [Test]
        public void TheScreensFollowAnEndingChosenAgain()
        {
            var story = Tales.Shipped;
            var host = Host(story);
            var client = new WorldClient("key1", "앨리스", Monsters.Shipped, Bosses.Staged, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = story };
            host.Receive(1, client.JoinMessage());
            void Pass()
            {
                for (int i = 0; i < 4; i++)
                {
                    host.Tick();
                    foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
                }
            }
            Pass();
            var player = host.World.Players.First();
            var stage = story.Quest("star_bowl").Stage("give");
            var lu = story.Character("lu");
            foreach (var (queen, ending, place, name) in new[]
            {
                (2, 0, "hero_hut", lu.Name), (2, 1, "hero_hut", "소녀 루"), (2, 2, "demon_nest", "루시엔"), (1, 3, "royal_city", null),
                (2, 3, "dawn_village", null), (2, 4, "royal_city", null), (2, 1, "hero_hut", "소녀 루"),
            })
            {
                var answers = new List<(int, int)> { (QueenAsk, queen - 1) };
                if (ending > 0) answers.Add((EndingAsk, ending - 1));
                host.World.RestoreJourney(player, ending == 0 ? 50 : 58, false, null, answers.ToArray());
                host.World.RestoreQuests(player, new[] { (stage.Quest.Id, Standing(stage, false)) });
                Pass();
                var now = client.CurrentQuests.Single(q => q.Stage == stage);
                Assert.AreEqual(place, client.SiteOf(now)?.Definition.Id, $"{queen}/{ending}");
                Assert.IsTrue(client.SiteOf(now).PeopleAt(client.Clock, client.DayMinutes, client.StoryChoices).Any(p => p.Character.Id == "lu"), $"{queen}/{ending}");
                if (name != null) Assert.AreEqual(name, client.Now(lu).Name, $"{queen}/{ending}");
            }
        }
    }
}

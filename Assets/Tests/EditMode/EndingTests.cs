using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The four endings (EB7, Docs/Scenario.md 4.8 and 4.12): what opens each, its scene and closing words, the story after
    // it, answering again by a rift altar, and what stays in the save and reaches the client.
    public class EndingTests
    {
        // The step that asks and the four after it (indexes), and the step they all lead on to.
        const int Asks = 53, Dawn = 54, After = 58;

        static WorldHost Host(ulong seed = 7) =>
            new WorldHost(seed, Monsters.Shipped, Gear.Data, null, new WorldConfig { EnemyTarget = 0 }, Bosses.Shipped, Classes.Shipped, Tiles.Shipped,
                story: Tales.Shipped);

        static Dictionary<int, int> Given(int queen, int memory, int ending = -1)
        {
            var given = new Dictionary<int, int>();
            if (queen >= 0) given[8] = queen;
            if (memory >= 0) given[24] = memory;
            if (ending >= 0) given[Asks] = ending;
            return given;
        }

        static void StandBeside(World world, Player player, string id) =>
            player.Position = world.Places.SelectMany(p => p.PeopleAt(world.Clock, world.DayMinutes, player.StoryChoices)).Single(p => p.Character.Id == id).At + new Vec2(0, -0.9f);

        static Player At(World world, int step, Dictionary<int, int> given, int seen = 0)
        {
            var player = world.AddPlayer("a", null);
            world.RestoreJourney(player, step, false, null, given.Select(g => (g.Key, g.Value)), endingsSeen: seen);
            return player;
        }

        static void AtAPortal(World world, Player player)
        {
            var city = world.Places.Single(p => p.Definition.Id == "royal_city");
            player.Position = TileMap.Center(city.X, city.Y);
            Assert.IsNotNull(world.RiftPortalNear(player.Position), "a town's waypoint is a rift's portal");
        }

        [Test]
        public void TheSheetHasFourEndingsAfterTheTempleKeepersQuestion()
        {
            var story = Tales.Shipped;
            Assert.AreEqual(Asks, story.EndingAsk.Index);
            CollectionAssert.AreEqual(new[] { 54, 55, 56, 57 }, story.EndingAsk.Choices.Select(c => c.Step));
            CollectionAssert.AreEqual(new[] { "새벽", "문지기의 왕", "용사의 마지막 칼", "철의 평화" }, story.EndingAsk.Choices.Select(c => story.Steps[c.Step].Title));
            foreach (var ending in story.Steps.Where(s => s.IsEnding))
            {
                Assert.AreEqual(After, ending.Next, ending.Title);
                Assert.AreEqual(3, ending.Epilogue.Count, ending.Title);
                Assert.AreEqual("gate", ending.SceneAt(0), $"{ending.Title}: every ending begins at the door");
                Assert.AreNotEqual("gate", ending.SceneAt(ending.Lines.Count - 1), ending.Title);
                // Whatever was answered before, both pictures have something said over them.
                foreach (int queen in new[] { 0, 1 })
                    foreach (int memory in new[] { 0, 1, 2 })
                    {
                        var said = Enumerable.Range(0, ending.Lines.Count).Where(i => ending.Lines[i].When?.Holds(Given(queen, memory)) ?? true).Select(ending.SceneAt).Distinct().ToList();
                        // Lu's last line in the third is said at the castle or in the village, by what the queen knew.
                        var pictures = ending.Title != "용사의 마지막 칼" ? ending.Scenes.Select(s => s.Scene) : new[] { "gate", queen == 0 ? "castle" : "dawn" };
                        CollectionAssert.AreEqual(pictures, said, $"{ending.Title} after {queen}, {memory}");
                    }
            }
            Assert.AreEqual(4, story.Steps.Count(s => s.IsEnding));
        }

        // Together (A) is open where the queen knew (step 9, first answer) or was given the crown (step 25, third).
        [Test]
        public void TheDawnIsOpenOnlyWhereTheQueenAllowsIt([Values(-1, 0, 1)] int queen, [Values(-1, 0, 1, 2)] int memory)
        {
            var choices = Tales.Shipped.EndingAsk.Choices;
            Assert.AreEqual(queen == 0 || memory == 2, choices[0].OpenTo(Given(queen, memory)));
            Assert.IsNotEmpty(choices[0].Reason);
            for (int i = 1; i < 4; i++) Assert.IsTrue(choices[i].OpenTo(Given(queen, memory)), choices[i].Text);
        }

        [Test]
        public void AShutAnswerIsRefusedByTheHost()
        {
            var world = Host().World;
            var player = At(world, Asks, Given(1, 0));
            StandBeside(world, player, "temple_keeper");
            Assert.IsTrue(world.TalkInStory(player.Id));
            Assert.IsFalse(world.ChooseInStory(player.Id, 0));
            Assert.AreEqual(Asks, player.JourneyStep);
            Assert.IsFalse(player.StoryChoices.ContainsKey(Asks));
            Assert.IsTrue(world.ChooseInStory(player.Id, 3), "the others are open");
            Assert.AreEqual(57, player.JourneyStep);
        }

        // The answer, the scene's end told from wherever they stand, and the story waiting at the red star after.
        [Test]
        public void EachAnswerPlaysItsEndingAndTheStoryGoesOn([Values(0, 1, 2, 3)] int answer)
        {
            var world = Host().World;
            var player = At(world, Asks, Given(0, 1));
            StandBeside(world, player, "temple_keeper");
            Assert.IsTrue(world.TalkInStory(player.Id));
            Assert.IsTrue(world.ChooseInStory(player.Id, answer));
            Assert.AreEqual(Dawn + answer, player.JourneyStep);
            Assert.AreEqual(-1, world.EndingOf(player), "not lived through until its scene is over");
            Assert.AreEqual(0, player.EndingsSeen);
            player.Position = world.Spawn;
            Assert.IsTrue(world.TalkInStory(player.Id), "the scene's end is told from anywhere");
            Assert.AreEqual(After, player.JourneyStep);
            Assert.AreEqual(answer, world.EndingOf(player));
            Assert.AreEqual(1 << answer, player.EndingsSeen);
            Assert.AreEqual("붉은 별", Tales.Shipped.Steps[After].Title);
        }

        [Test]
        public void ByAPortalTheEndingIsAnsweredAgain()
        {
            var world = Host().World;
            var player = At(world, After, Given(1, 0, 3), seen: 8);
            player.Position = world.Spawn + new Vec2(60, 60);
            Assert.IsFalse(world.ChooseEndingAgain(player.Id, 1), "away from a portal");
            AtAPortal(world, player);
            int before = player.JourneyVersion;
            Assert.IsFalse(world.ChooseEndingAgain(player.Id, 0), "still shut to them");
            Assert.IsFalse(world.ChooseEndingAgain(player.Id, 4));
            Assert.IsFalse(world.ChooseEndingAgain(player.Id, -1));
            Assert.AreEqual(before, player.JourneyVersion);
            Assert.IsTrue(world.ChooseEndingAgain(player.Id, 1));
            Assert.AreEqual(1, world.EndingOf(player));
            Assert.AreEqual(8 | 2, player.EndingsSeen, "the first is kept as seen");
            Assert.AreEqual(After, player.JourneyStep, "the story stands where it stood");
            Assert.Greater(player.JourneyVersion, before, "sent to the client");
        }

        [Test]
        public void BeforeAnEndingThereIsNoneToAnswerAgain()
        {
            var world = Host().World;
            var player = At(world, Asks, Given(0, 0));
            AtAPortal(world, player);
            Assert.IsFalse(world.ChooseEndingAgain(player.Id, 1));
            Assert.AreEqual(0, player.EndingsSeen);
        }

        // Who lives where after each (Docs/Scenario.md 4.12), and nobody moved before one.
        [TestCase(-1, 1, "hero_hut", "소녀 루", "hero_hut")]
        [TestCase(0, 0, "hero_hut", "소녀 루", "hero_hut")]
        [TestCase(1, 1, "demon_nest", "루시엔", "hero_hut")]
        [TestCase(2, 0, "royal_city", "소녀 루", null)]
        [TestCase(2, 1, "dawn_village", "소녀 루", null)]
        [TestCase(3, 1, "royal_city", "소녀 루", "hero_hut")]
        public void PeopleLiveWhereTheEndingLeavesThem(int ending, int queen, string lu, string name, string kyle)
        {
            var world = Host().World;
            var given = Given(queen, 0, ending);
            var people = world.Places.SelectMany(site => site.PeopleAt(world.Clock, world.DayMinutes, given).Select(p => (p.Character, p.At, site.Definition.Id))).ToList();
            var her = people.Single(p => p.Character.Id == "lu");
            Assert.AreEqual((lu, name), (her.Item3, her.Character.Name));
            Assert.IsFalse(world.Map.IsSolid(TileMap.Cell(her.At.X), TileMap.Cell(her.At.Y)), "on open floor");
            Assert.AreEqual(kyle, people.Where(p => p.Character.Id == "hero").Select(p => p.Item3).SingleOrDefault());
            CollectionAssert.AllItemsAreUnique(people.Select(p => p.Character.Id));
            Assert.IsFalse(people.Any(p => p.Character.Id == "lucien" || p.Character.Id == "old_king_voice"), "a voice is never in the world");
            // The rest stay where they were.
            foreach (var (character, _, place) in people.Where(p => p.Character.Id != "lu" && p.Character.Id != "hero"))
                Assert.AreEqual(Tales.Shipped.Character(character.Id).Place.Id, place, character.Id);
        }

        // A place's floor is the same whichever ending: each player's people stand in one world.
        [Test]
        public void TheMovedStandOnOpenFloorOfEveryWorld([Range(1, 12)] int seed)
        {
            var world = Host((ulong)seed).World;
            foreach (var site in world.Places)
                foreach (var (character, own, at) in site.Moved)
                {
                    Assert.IsFalse(world.Map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y)), $"seed {seed}: {character.Id} in {site.Definition.Id}");
                    Assert.AreNotEqual(site.Definition, own.Place == site.Definition && character.Spot.Length == 0 ? own.Place : null);
                    foreach (var (other, home) in site.People)
                        Assert.Greater(Vec2.Distance(home, at), 1.5f, $"seed {seed}: {character.Id} on {other.Id} in {site.Definition.Id}");
                }
        }

        // The worlds the game makes, rooms and grown towns (and the last without either): the same people find a spot, the
        // wall's by a town's gate, and her dream's gate stands by her within reach of the feet.
        [Test]
        public void AWorldOfRoomsHasTheirSpotsToo([Values(1, 2, 3)] int seed, [Values(WorldGenerator.RoomVersion, WorldGenerator.NewWorldVersion)] int version)
        {
            var world = new WorldHost((ulong)seed, Monsters.Shipped, Gear.Data, new HostConfig { MapSize = WorldGenerator.GameSize, MapVersion = version }, new WorldConfig { EnemyTarget = 0 },
                Bosses.Shipped, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped).World;
            var lu = Tales.Shipped.Character("lu");
            foreach (int ending in new[] { -1, 0, 1, 2, 3 })
                foreach (int queen in new[] { 0, 1 })
                {
                    var given = Given(queen, 0, ending);
                    string where = $"seed {seed}, version {version}, ending {ending}, queen {queen}";
                    var (_, at) = world.Places.SelectMany(p => p.PeopleAt(0, Calendar.BaseDayMinutes, given)).Single(p => p.Character.Id == "lu");
                    Assert.IsFalse(world.Map.IsSolid(TileMap.Cell(at.X), TileMap.Cell(at.Y)), where);
                    var gate = world.Gates.Single(g => g.Lair?.Id == "old_demon_king" && g.ShownTo(given));
                    Assert.AreEqual(lu.As(given).Place.Id, gate.Place.Id, where);
                    Assert.IsFalse(world.Map.IsSolid(gate.X, gate.Y), where);
                    if (ending > 0) Assert.Less(Vec2.Distance(gate.Center, at), 14, where);
                }
            foreach (var site in world.Places)
                foreach (var (character, _, at) in site.Moved)
                    foreach (var (other, home) in site.People)
                        Assert.Greater(Vec2.Distance(home, at), 1.5f, $"seed {seed}, version {version}: {character.Id} on {other.Id} in {site.Definition.Id}");
        }

        // The king's dream stands by Lu's bed (EB5): where she lives now, one gate to each player.
        [Test]
        public void TheDreamsGateFollowsHer([Values(-1, 0, 1, 2, 3)] int ending, [Values(0, 1)] int queen)
        {
            var world = Host().World;
            var given = Given(queen, 0, ending);
            var shown = world.Gates.Where(g => g.Lair?.Id == "old_demon_king" && g.ShownTo(given)).ToList();
            Assert.AreEqual(1, shown.Count);
            Assert.AreEqual(Tales.Shipped.Character("lu").As(given).Place.Id, shown[0].Place.Id);
        }

        [Test]
        public void TheEndingsSeenAreKeptAndReachTheClient()
        {
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), 10, journeyStep: After, waypoints: new[] { "dawn_village", "royal_city" },
                storyChoices: new[] { (8, 0), (24, 1), (Asks, 2) }, endingsSeen: 5);
            Assert.AreEqual(5, CharacterSave.Read(bytes, Gear.Data).EndingsSeen);

            var host = Host();
            var client = new WorldClient("key", "앨리스", Monsters.Shipped, Bosses.Shipped, Gear.Data, Classes.Shipped, null, Tiles.Shipped)
            {
                Story = Tales.Shipped,
                Character = bytes,
            };
            void Pass()
            {
                for (int i = 0; i < 4; i++)
                {
                    host.Tick();
                    foreach (var message in host.TakeOutgoing()) client.Receive(message.Data);
                }
            }
            host.Receive(1, client.JoinMessage());
            Pass();
            Assert.AreEqual(5, client.EndingsSeen);
            Assert.AreEqual(2, client.Ending);
            Assert.AreEqual(1, client.GatesShown.Count(g => g.Lair?.Id == "old_demon_king"));

            var player = host.World.Players.Single();
            AtAPortal(host.World, player);
            host.Receive(1, client.ChooseEndingCommand(1));
            Pass();
            Assert.AreEqual(1, client.Ending);
            Assert.AreEqual(7, client.EndingsSeen);
            var back = CharacterSave.Read(client.SaveCharacter(), Gear.Data);
            Assert.AreEqual(7, back.EndingsSeen);
            CollectionAssert.Contains(back.StoryChoices, (Asks, 1));
            Assert.AreEqual(After, back.JourneyStep);
        }

        // Left in the middle of a scene: the save stands at the ending's own step, and it is played again.
        [Test]
        public void AnEndingLeftHalfWayIsStillToBeSeen()
        {
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), 10, journeyStep: Dawn, storyChoices: new[] { (8, 0), (Asks, 0) });
            var saved = CharacterSave.Read(bytes, Gear.Data);
            Assert.AreEqual(0, saved.EndingsSeen);
            Assert.AreEqual(-1, Tales.Shipped.EndingOf(saved.JourneyStep, saved.StoryChoices.ToDictionary(c => c.Step, c => c.Choice)));
            Assert.IsTrue(Tales.Shipped.Steps[saved.JourneyStep].IsEnding);
        }

        static string Errors(string characters, string steps, string columns = "step,title,who,lines,goal,choices,next,epilogue,scene") =>
            string.Join("\n", StorySheet.Parse("id,name,distance,radius,road\na,가,0,7,\n", characters, columns + "\n" + steps, Gear.Data, Bosses.Shipped).Errors);

        const string One = "id,name,place,look,color,lines,when\np,사람,a,elder,#808080,안녕,\n";

        [Test]
        public void ConditionsJoinAndTurnRound()
        {
            const string asks = "1,하나,p,안녕,,예>2|아니오>2,,,\n2,둘,p,안녕,,이>3|저>3,,,\n";
            var story = StorySheet.Parse("id,name,distance,radius,road\na,가,0,7,\n", One,
                "step,title,who,lines,goal,choices,next,epilogue,scene\n" + asks + "3,셋,p,끝|?1=1;?2=2 또는|?1=1&?2=2 그리고|?!1=1 아님|?!1=1&?!2=2 둘 다 아님,,,,,\n", Gear.Data, Bosses.Shipped);
            CollectionAssert.IsEmpty(story.Errors);
            string Said(int first, int second)
            {
                var given = new Dictionary<int, int>();
                if (first >= 0) given[0] = first;
                if (second >= 0) given[1] = second;
                return string.Join(",", story.Steps[2].LinesFor(given).Select(l => l.Text));
            }
            Assert.AreEqual("끝,또는", Said(0, 0));
            Assert.AreEqual("끝,또는,그리고", Said(0, 1));
            Assert.AreEqual("끝,또는,아님", Said(1, 1));
            Assert.AreEqual("끝,아님,둘 다 아님", Said(1, 0));
            Assert.AreEqual("끝,아님,둘 다 아님", Said(-1, -1));
        }

        [Test]
        public void EndingSheetErrorsSayWhatIsWrong()
        {
            StringAssert.Contains("epilogue는", Errors(One, "1,하나,p,안녕,reach:a,,,끝났다,\n"));
            StringAssert.Contains("scene 'gate'", Errors(One, "1,하나,p,안녕,,,,끝났다,gate\n"));
            StringAssert.Contains("scene 'gate:3'", Errors(One, "1,하나,p,안녕,,,,끝났다,gate:3\n"));
            StringAssert.Contains("조건은", Errors(One, "1,하나,p,안녕,,예{?1=1}>2|아니오>2,,,\n2,둘,p,안녕,,,,,\n"));
            StringAssert.Contains("조건 없는 답", Errors(One, "1,하나,p,안녕,,예>2|아니오>2,,,\n2,둘,p,안녕,,이{?1=1|왜}>3|저{?1=2|왜}>3,,,\n3,셋,p,안녕,,,,,\n"));
            StringAssert.Contains("when이 빈 줄이 없습니다", Errors(One + "q,손님,a,elder,#808080,안녕,?1=1\n", "1,하나,p,안녕,,예>2|아니오>2,,,\n2,둘,p,안녕,,,,,\n"));
            StringAssert.Contains("빈 줄보다 앞에", Errors(One + "p,손님,a,elder,#808080,안녕,?1=1\n", "1,하나,p,안녕,,예>2|아니오>2,,,\n2,둘,p,안녕,,,,,\n"));
        }
    }
}

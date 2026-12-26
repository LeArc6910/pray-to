using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The seven slips the story review found (Docs/StoryReview.md 1.4), each held to what the rest of the story says,
    // and the two steps added at the end (63, 64): a save from before them, its lair door, and a friend's screen.
    public class StoryMendTests
    {
        static StoryData Story => Tales.Shipped;

        // The answers by the sheet's own numbers: step 9 (told or hid), 25 (the crown), 54 (the ending).
        static Dictionary<int, int> Answers(int told, int crown, int ending = 1) =>
            new Dictionary<int, int> { [8] = told - 1, [24] = crown - 1, [53] = ending - 1 };

        static List<(string Who, string Text)> Said(int step, Dictionary<int, int> answers) =>
            Story.Step(step - 1).LinesFor(answers).Select(l => (l.Speaker.Id, l.Text)).ToList();

        static readonly int[] Told = { 1, 2 }, Crowns = { 1, 2, 3 }, Endings = { 1, 2, 3, 4 };

        static WorldHost Host() => new WorldHost(4, Monsters.Shipped, Gear.Data, new HostConfig { MapVersion = WorldGenerator.LairVersion, MapSize = WorldGenerator.GameSize },
            new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped);

        static WorldClient Join(WorldHost host, ulong connection, byte[] character)
        {
            var client = new WorldClient("key" + connection, "손님" + connection, Monsters.Shipped, Bosses.Staged, Gear.Data, Classes.Shipped, null, Tiles.Shipped)
            {
                Story = Tales.Shipped,
                Character = character,
            };
            host.Receive(connection, client.JoinMessage());
            return client;
        }

        static void Exchange(WorldHost host, params WorldClient[] clients)
        {
            for (int i = 0; i < World.TicksPerSecond; i++)
            {
                host.Tick();
                foreach (var message in host.TakeOutgoing())
                    for (int c = 0; c < clients.Length; c++)
                        if (message.Connection == (ulong)(c + 1)) clients[c].Receive(message.Data);
            }
        }

        static Vec2 Beside(World world, string who) =>
            world.Places.SelectMany(p => p.PeopleAt(world.Clock)).Single(p => p.Character.Id == who).At + new Vec2(0, -0.9f);

        // A character that finished the story when it ended at step 62: saved at the sheet's end then (62), with the
        // side stories done, which were saved at the same number.
        static byte[] FinishedBefore() => CharacterSave.Write(new Equipment(), new Inventory(), 60, journeyStep: 62,
            waypoints: new[] { "dawn_village" }, storyChoices: new[] { (8, 1), (24, 0), (53, 1) }, sideStories: new[] { ("harbor", 62, false), ("mine", 62, false) });

        [Test]
        public void TheWingOnTheStoneLeadsToTheApostle()
        {
            Assert.AreEqual(64, Story.Steps.Count);
            Assert.AreEqual(62, Story.Step(61).Next);
            var wing = Story.Step(62);
            Assert.AreEqual("temple_keeper", wing.Who.Id, "Maren sends them to Aila");
            Assert.AreEqual("fallen_apostle", wing.Boss);
            Assert.IsFalse(wing.Unmade);
            Assert.AreEqual(63, wing.Next);
            Assert.AreEqual(63, Bosses.Staged.Find("fallen_apostle").Arena.Clue, "whose door that step opens");
            var name = Story.Step(63);
            Assert.AreEqual("temple_keeper", name.Who.Id);
            Assert.AreEqual(StoryGoal.None, name.Goal);
            Assert.IsFalse(name.IsEnding, "no ending of its own: the four stay the four");
            Assert.AreEqual(Story.Steps.Count, name.Next, "and there the story rests");
            foreach (int ending in Endings)
                Assert.AreEqual(ending == 2, Said(63, Answers(1, 1, ending)).Any(l => l.Text.Contains("루시엔")), "only the ending with Lucien at the nest has a letter");
        }

        [Test]
        public void TheLetterFromTheNestIsToThePlayerNotToAnUncle()
        {
            foreach (int step in Enumerable.Range(59, Story.Steps.Count - 58).Where(n => Story.Step(n - 1).Chain.Length == 0))
                foreach (var (who, text) in Said(step, Answers(1, 1, 2)))
                    StringAssert.DoesNotContain("삼촌", text, $"{step} {who}: the uncle is Kyle");
            StringAssert.Contains("네게도 알려 두마", string.Join("\n", Said(59, Answers(1, 1, 2)).Select(l => l.Text)));
        }

        [Test]
        public void TheDevourersHintNamesThePlaceItsDoorIsAt()
        {
            string name = Story.Place(Bosses.Staged.Find("void_devourer").GatePlace).Name;
            StringAssert.Contains(name, Story.Step(52).Hint);
            StringAssert.DoesNotContain("균열 제단", Story.Step(52).Hint);
        }

        [Test]
        public void OnlyALuWhoRemembersTellsOfTheSeals()
        {
            foreach (int told in Told)
                foreach (int crown in Crowns)
                {
                    var lines = Said(32, Answers(told, crown)).Where(l => l.Text.Contains("공허 등불 셋")).ToList();
                    Assert.AreEqual(1, lines.Count, $"{told} {crown}: said once");
                    Assert.AreEqual(crown == 1, lines[0].Text.Contains("루가 그러는데"), $"{told} {crown}: the memories come back only with the crown given back (step 26)");
                    Assert.AreEqual(crown != 1, lines[0].Text.Contains("우르가 그러는데"), $"{told} {crown}");
                }
        }

        [Test]
        public void TheQueenLearnsOfTheChildBeforeSheSpeaksOfThem()
        {
            foreach (int told in Told)
                foreach (int crown in Crowns)
                {
                    // Told at step 10, or at 28 with the crown: else the colossus' walk is how she knows.
                    bool knew = told == 1 || crown == 3;
                    var queen = Said(42, Answers(told, crown)).Where(l => l.Who == "queen").ToList();
                    Assert.AreEqual(!knew, queen.Any(l => l.Text.Contains("오두막의 아이가 마왕이었")), $"{told} {crown}: 42");
                    var kyle = Said(46, Answers(told, crown)).Where(l => l.Who == "hero").ToList();
                    Assert.IsFalse(kyle.Any(l => l.Text.Contains("너한테만 지운 비밀")), $"{told} {crown}: 46, no secret of two by then");
                    Assert.AreEqual(!knew, kyle.Any(l => l.Text.Contains("너한테 지운 비밀")), $"{told} {crown}: 46");
                    Assert.AreEqual(knew, kyle.Any(l => l.Text.Contains("이번엔 숨지 않아")), $"{told} {crown}: 46");
                }
        }

        [Test]
        public void HearsayIsToldInTheTellersOwnVoice()
        {
            foreach (string id in new[] { "temple_keeper", "miner" })
            {
                var who = Story.Character(id);
                Assert.IsFalse(who.Lines.Any(l => l.Text.TrimEnd('.', '?', '!').EndsWith("요")), id + ": speaks plainly");
                Assert.AreEqual(2, who.Rumors.Count, id);
                foreach (var (_, text) in who.Rumors)
                    foreach (string sentence in text.Split('.'))
                        Assert.IsFalse(sentence.TrimEnd().EndsWith("요"), $"{id}: {text}");
            }
        }

        [Test]
        public void TheTradersWishFitsWhateverBecameOfTheCrown()
        {
            var ask = People.Shipped.Requests.Single(r => r.Id == "r_story3");
            StringAssert.DoesNotContain("되찾으셨다", ask.Text, "the first crown may be broken, given back or sealed by then");
            StringAssert.DoesNotContain("돌려주", ask.Text);
            StringAssert.Contains("망령", ask.Text, "it says where one is had");
            Assert.AreEqual("sunken_crown", ((MaterialDefinition)ask.Need.Single().Thing).Id);
        }

        // The steps are saved by their number, so the rows added at the end start where a finished story stood.
        [Test]
        public void AStoryFinishedBeforeGoesOnAtTheApostleAlone()
        {
            var host = Host();
            var client = Join(host, 1, FinishedBefore());
            Exchange(host, client);
            var player = host.World.FindPlayer(client.PlayerId);
            Assert.AreEqual(62, player.JourneyStep);
            Assert.IsFalse(player.JourneyTaken, "Aila has not been spoken to");
            Assert.AreEqual(1, host.World.EndingOf(player), "the ending lived through stays");
            Assert.AreEqual(Story.Steps.Count, player.SideSteps["harbor"], "a side story done is done");
            Assert.AreEqual(Story.Steps.Count, player.SideSteps["mine"]);
            Assert.AreEqual("fallen_apostle", client.CurrentStep.Boss);
            CollectionAssert.AreEqual(new[] { "", "temple" }, client.CurrentSteps.Select(s => s.Step.Chain));

            var back = CharacterSave.Read(client.SaveCharacter(), Gear.Data);
            Assert.AreEqual(62, back.JourneyStep);
            CollectionAssert.AreEquivalent(new[] { (8, 1), (24, 0), (53, 1) }, back.StoryChoices);
            // Saved anew it is done at the new end; and one half way keeps its step.
            CollectionAssert.AreEquivalent(new[] { ("harbor", Story.Steps.Count, false), ("mine", Story.Steps.Count, false) }, back.SideStories);
            var half = host.World.AddPlayer("half", null);
            host.World.RestoreJourney(half, 60, true, null);
            Assert.AreEqual(60, half.JourneyStep);
            Assert.IsTrue(half.JourneyTaken);
            Assert.AreEqual("black_hydra", host.World.StepOf(half).Boss);
        }

        // The hint sends the player to the east of the temple: so it stands in every world, not only in one.
        [Test]
        public void TheApostlesHintPointsTheWayItsDoorStands()
        {
            StringAssert.Contains("신전 동쪽 문", Story.Steps[62].Hint);
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var world = new WorldHost(seed, Monsters.Shipped, Gear.Data, new HostConfig { MapVersion = WorldGenerator.LairVersion, MapSize = WorldGenerator.GameSize },
                    new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: Story).World;
                var gate = world.Gates.Single(g => g.Lair?.Id == "fallen_apostle");
                var temple = world.Places.Single(p => p.Definition.Id == gate.Lair.GatePlace);
                Assert.Greater(gate.X, temple.X, $"world {seed}: east of the temple's middle");
                Assert.Greater(gate.Center.X, Beside(world, "temple_keeper").X, $"world {seed}: east of Aila");
            }
        }

        // The whole of it as the game goes, with the host's player and a friend: the door shut before Aila speaks and
        // open after, the lair, the fall, the name, the end.
        [Test]
        public void TheApostlesDoorOpensOnceAilaHasSpokenForHostAndFriendAlike()
        {
            var host = Host();
            var world = host.World;
            var client = Join(host, 1, FinishedBefore());
            var friend = Join(host, 2, FinishedBefore());
            Exchange(host, client, friend);
            var gate = world.Gates.Single(g => g.Lair?.Id == "fallen_apostle");
            var player = world.FindPlayer(client.PlayerId);
            var other = world.FindPlayer(friend.PlayerId);
            foreach (var each in new[] { player, other })
            {
                each.Position = gate.Center;
                Assert.IsTrue(world.LairUnheard(each, gate));
                Assert.IsFalse(world.EnterDungeon(each.Id, gate.Index), "shut");
            }

            player.Position = Beside(world, "temple_keeper");
            Assert.IsTrue(world.TalkInStory(player.Id));
            Exchange(host, client, friend);
            Assert.AreEqual(62, client.JourneyStep);
            Assert.IsTrue(client.JourneyTaken);
            Assert.IsFalse(friend.JourneyTaken, "each hears it for themselves");
            Assert.IsFalse(world.LairUnheard(player, gate));
            Assert.IsTrue(world.LairUnheard(other, gate));

            other.Position = Beside(world, "temple_keeper");
            Assert.IsTrue(world.TalkInStory(other.Id));
            Exchange(host, client, friend);
            Assert.IsTrue(friend.JourneyTaken);
            other.Position = gate.Center;
            Assert.IsTrue(world.EnterDungeon(other.Id, gate.Index), "the friend opens it");
            var boss = world.Bosses.Single(b => b.Definition.Id == "fallen_apostle");
            Assert.AreEqual(6, boss.Definition.Arena.Steps[0].Count, "the six lamps of the yard");

            foreach (var each in new[] { player, other }) each.Records[(RecordKind.Boss, "fallen_apostle")] = 1;
            Exchange(host, client, friend);
            Assert.AreEqual(63, client.JourneyStep);
            Assert.AreEqual(63, friend.JourneyStep);
            player.Position = other.Position = Beside(world, "temple_keeper");
            Assert.IsTrue(world.TalkInStory(player.Id));
            Assert.IsTrue(world.TalkInStory(other.Id));
            Exchange(host, client, friend);
            Assert.AreEqual(Story.Steps.Count, client.JourneyStep);
            Assert.AreEqual(Story.Steps.Count, friend.JourneyStep);
            Assert.IsNull(client.CurrentStep, "the story is told");
            Assert.AreEqual(1, world.EndingOf(player), "and the ending stands");
            // Aila's own side story may still be hers to give; the main one stays where it ended.
            world.TalkInStory(player.Id);
            Exchange(host, client, friend);
            Assert.AreEqual(Story.Steps.Count, client.JourneyStep);
        }
    }
}

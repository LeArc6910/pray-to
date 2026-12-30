using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The talk box's frame (Docs/StoryReview.md 2절): what may be asked once a talk is over (asks.csv), what is said only
    // after a step or a boss (StoryWhen past:, boss:), a word of thanks of one's own, and the towns' people's own words.
    public class TalkFrameTests
    {
        const string Wraith = "crown_wraith";
        const string Maren = "harbor_master";
        const string Ida = "fisher_ida";
        const int Step23 = 22;

        static string Tale(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Story/" + file));

        static StoryData Read(string characters = null, string steps = null, string asks = null) =>
            StorySheet.Parse(Tale(StorySheet.PlacesFile), characters ?? Tale(StorySheet.CharactersFile), steps ?? Tale(StorySheet.StoryFile), Gear.Data, Bosses.Staged,
                File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + BossHintSheet.File)), File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + BossHintSheet.RulesFile)), asks ?? Tale(StoryAskSheet.File), questsCsv: Tale(QuestSheet.File));

        static readonly (string, int, bool)[] SidesDone = Tales.Shipped.Steps.Where(s => s.Chain.Length > 0).Select(s => s.Chain).Distinct()
            .Select(chain => (chain, Tales.Shipped.Steps.Count, false)).ToArray();

        static StoryPast Past(int step, bool taken = false, params string[] felled) => new StoryPast(Tales.Shipped, step, taken,
            new Dictionary<string, int>(), new HashSet<string>(), new Dictionary<int, int>(), felled.ToDictionary(b => (RecordKind.Boss, b), _ => 1));

        static WorldHost Host() => new WorldHost(4, Monsters.Shipped, Gear.Data, new HostConfig { MapVersion = WorldGenerator.LairVersion, MapSize = WorldGenerator.GameSize },
            new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: Tales.Shipped);

        static void StandBeside(World world, Player player, string id) =>
            player.Position = world.Places.SelectMany(p => p.PeopleAt(world.Clock, world.DayMinutes, player.StoryChoices)).Single(p => p.Character.Id == id).At + new Vec2(0, -0.9f);

        static int AskOf(string id) => Tales.Shipped.Asks.Single(a => a.Id == id).Index;

        [Test]
        public void TheShippedSheetsRead()
        {
            Assert.IsEmpty(Tales.Shipped.Errors, string.Join("\n", Tales.Shipped.Errors));
            Assert.GreaterOrEqual(Tales.Shipped.Asks.Count, 2);
            foreach (var ask in Tales.Shipped.Asks)
                foreach (var (_, text, _) in ask.Lines) Assert.LessOrEqual(StoryMood.Split(text).Text.Length, 45, ask.Id + ": " + text);
            var errors = new List<string>();
            var kinds = TownsfolkSheet.Parse(Tale(TownsfolkSheet.File), errors, Tales.Shipped, Bosses.Shipped);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.IsTrue(kinds.Any(k => k.Says.Count > 0));
            // Everyone who is brought things has a word of their own for it.
            foreach (var who in Tales.Shipped.Steps.Where(s => s.Goal == StoryGoal.Have).Select(s => s.Who)) Assert.IsNotEmpty(who.Thanks, who.Id);
        }

        [Test]
        public void ABrokenSheetSaysWhere()
        {
            const string head = "id,who,step,ask,lines,when\n";
            void Wrong(string row, string says)
            {
                var errors = Read(asks: head + row).Errors;
                Assert.IsTrue(errors.Any(e => e.Contains(StoryAskSheet.File) && e.Contains(says)), $"'{says}': {string.Join(" / ", errors)}");
            }
            Wrong("a,nobody,23,왜?,말,\n", "nobody");
            Wrong("a,harbor_master,999,왜?,말,\n", "999");
            Wrong("a,harbor_master,23,,말,\n", "ask");
            Wrong("a,harbor_master,23," + new string('가', StoryAskSheet.MaxQuestion + 1) + ",말,\n", "ask");
            Wrong("a,harbor_master,23,왜?,말,boss:nobody\n", "nobody");
            Wrong("a,harbor_master,23,왜?,말,past:999\n", "999");
            Wrong("a,harbor_master,23,왜?,?past:23 말,\n", "조건 없는");
            Wrong("a,harbor_master,23,왜?,말,\na,harbor_master,23,왜?,말,\n", "두 번");
            Assert.IsNotEmpty(Read(asks: "id,who\n").Errors);
            // A save's or an older game's data without the sheet still reads.
            Assert.IsEmpty(StorySheet.Parse(Tale(StorySheet.PlacesFile), Tale(StorySheet.CharactersFile), Tale(StorySheet.StoryFile), Gear.Data, Bosses.Staged).Asks);

            var says = new List<string>();
            TownsfolkSheet.Parse("id,name,place,look,color,count,walk,says\na,가,dawn_village,villager,#ffffff,1,wander,?boss:nobody 말|" + new string('가', TownsfolkSheet.MaxSaid + 1) + "\n", says, Tales.Shipped, Bosses.Shipped);
            Assert.AreEqual(2, says.Count, string.Join(" / ", says));
        }

        [Test]
        public void AConditionLooksAtTheStepsPassedAndTheBossesFelled()
        {
            StoryWhen When(string written) => StoryWhen.Parse(written);
            Assert.IsFalse(When("past:23").Holds(Past(Step23, true)), "given, but not done");
            Assert.IsTrue(When("past:23").Holds(Past(Step23 + 1)));
            Assert.IsTrue(When("!past:23").Holds(Past(Step23)));
            Assert.IsFalse(When("boss:crown_wraith").Holds(Past(0)));
            Assert.IsTrue(When("boss:crown_wraith").Holds(Past(0, false, Wraith)));
            Assert.IsFalse(When("!boss:crown_wraith").Holds(Past(0, false, Wraith)));
        }

        [Test]
        public void TheQuestionsOpenWithTheirStepAndStayTheUnaskedFirst()
        {
            // The two of the wraith's step alone, so that what is written later for the same people changes nothing here.
            const string two = "id,who,step,ask,lines,when\nsinking,harbor_master,23,그 밤에는?,말,\nwraith,harbor_master,23,무섭지 않아?,말,!boss:crown_wraith\n";
            var tale = Read(asks: two);
            Assert.IsEmpty(tale.Errors, string.Join("\n", tale.Errors));
            var maren = tale.Character(Maren);
            var step = tale.Step(Step23);
            var none = new HashSet<string>();
            string[] Of(StoryPast past, ICollection<string> asked, StoryStep hearing = null) => tale.AsksOf(maren, past, asked, hearing).Select(a => a.Id).ToArray();
            CollectionAssert.IsEmpty(Of(Past(Step23), none), "not yet told of the wraith");
            CollectionAssert.AreEqual(new[] { "sinking", "wraith" }, Of(Past(Step23), none, step), "being told just now");
            CollectionAssert.AreEqual(new[] { "sinking", "wraith" }, Of(Past(Step23, true), none));
            CollectionAssert.AreEqual(new[] { "sinking", "wraith" }, Of(Past(Step23, true), new HashSet<string> { "sinking" }), "asked ones stay");
            CollectionAssert.AreEqual(new[] { "sinking" }, Of(Past(Step23 + 1, false, Wraith), none), "nobody fears it once it is gone");
            Assert.IsEmpty(tale.AsksOf(tale.Character(Ida), Past(Step23, true), none));

            // Five to ask: the three not asked yet show, in the sheet's order.
            var many = Read(asks: "id,who,step,ask,lines\n" + string.Concat(Enumerable.Range(1, 5).Select(i => $"q{i},harbor_master,23,물음{i}?,답{i}\n")));
            Assert.IsEmpty(many.Errors, string.Join("\n", many.Errors));
            var past = new StoryPast(many, Step23, true, new Dictionary<string, int>(), new HashSet<string>(), new Dictionary<int, int>(), null);
            CollectionAssert.AreEqual(new[] { "q2", "q4", "q5" }, many.AsksOf(many.Character(Maren), past, new HashSet<string> { "q1", "q3" }).Select(a => a.Id));
            Assert.AreEqual(StoryAskSheet.Shown, many.AsksOf(many.Character(Maren), past, many.Asks.Select(a => a.Id).ToList()).Count);
        }

        [Test]
        public void AQuestionOfAStepPutInLaterIsOpenOncePassed()
        {
            // Step 34 stands between 22 and 23: told of the wraith, one has carried Maren's people across already.
            var maren = Tales.Shipped.Character(Maren);
            string[] Of(int step) => Tales.Shipped.AsksOf(maren, Past(step), null, Tales.Shipped.Step(step)).Select(a => a.Id).ToArray();
            CollectionAssert.DoesNotContain(Of(Step23 - 1), "maren_ferry");
            CollectionAssert.IsSubsetOf(new[] { "maren_ferry", "maren_sinking", "maren_wraith" }, Of(Step23));
        }

        [Test]
        public void AskingChangesNothingButThatItWasAsked()
        {
            var world = Host().World;
            var player = world.AddPlayer("a", null);
            var other = world.AddPlayer("b", null);
            foreach (var p in new[] { player, other })
            {
                world.RestoreJourney(p, Step23, false, null, sides: SidesDone);
                world.RestoreClues(p, null);
            }
            int sinking = AskOf("maren_sinking");
            Assert.IsFalse(world.AskInStory(player.Id, sinking), "far away");
            StandBeside(world, player, Ida);
            Assert.IsFalse(world.AskInStory(player.Id, sinking), "not Ida's to answer");
            StandBeside(world, player, Maren);
            Assert.IsFalse(world.AskInStory(player.Id, -1));
            Assert.IsFalse(world.AskInStory(player.Id, Tales.Shipped.Asks.Count));
            Assert.IsTrue(world.AskInStory(player.Id, sinking), "while she tells of it");
            Assert.IsFalse(world.AskInStory(player.Id, sinking), "once is remembered");
            Assert.AreEqual((Step23, false), (player.JourneyStep, player.JourneyTaken), "the step is taken at the talk's end, not by asking");
            Assert.IsTrue(world.TalkInStory(player.Id));
            Assert.IsTrue(player.JourneyTaken);

            // How long one has been stuck, and what was heard of the waking, are as they were (hint_rules.csv).
            var clue = player.Clues[Wraith];
            long stuck = clue.StuckTicks;
            int heard = clue.Heard.Count, stage = Tales.Shipped.Hints.Single(h => h.Boss == Wraith).StageOf(clue);
            Assert.IsTrue(world.AskInStory(player.Id, AskOf("maren_wraith")));
            Assert.AreEqual((stuck, heard, stage), (clue.StuckTicks, clue.Heard.Count, Tales.Shipped.Hints.Single(h => h.Boss == Wraith).StageOf(clue)));
            Assert.AreEqual(2, player.Asked.Count);
            Assert.IsEmpty(other.Asked, "each asks for themselves");
        }

        [Test]
        public void WhatWasAskedReachesTheClientAndItsSave()
        {
            var host = Host();
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), 10, journeyStep: Step23, sideStories: SidesDone.ToList());
            WorldClient Join(ulong connection, byte[] character)
            {
                var client = new WorldClient("key" + connection, "앨리스", Monsters.Shipped, Bosses.Staged, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = Tales.Shipped, Character = character };
                host.Receive(connection, client.JoinMessage());
                return client;
            }
            var first = Join(1, bytes);
            var second = Join(2, bytes);
            void Pass(params (ulong Connection, WorldClient Client)[] clients)
            {
                for (int i = 0; i < 4; i++)
                {
                    host.Tick();
                    foreach (var message in host.TakeOutgoing())
                        foreach (var (connection, client) in clients) if (message.Connection == connection) client.Receive(message.Data);
                }
            }
            Pass((1, first), (2, second));
            var player = host.World.Players.First();
            StandBeside(host.World, player, Maren);
            var maren = Tales.Shipped.Character(Maren);
            var ask = first.AsksOf(maren, first.StepGivenBy(maren)?.Step).First();
            host.Receive(1, first.AskStoryCommand(ask));
            Pass((1, first), (2, second));
            CollectionAssert.AreEqual(new[] { ask.Id }, first.Asked);
            Assert.IsEmpty(second.Asked);

            var saved = first.SaveCharacter();
            CollectionAssert.AreEqual(new[] { ask.Id }, CharacterSave.Read(saved, Gear.Data).Asked);
            var later = Join(3, saved);
            Pass((3, later));
            CollectionAssert.AreEqual(new[] { ask.Id }, later.Asked);
        }

        [Test]
        public void ASaveFromBeforeTheQuestionsReads()
        {
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), 77, journeyStep: Step23);
            Assert.AreEqual(CharacterSave.FormatVersion, bytes[4], "the version after the four letters");
            // Format 29 ended where the questions begin: without their count, an empty list's two bytes, or the quests' after it.
            var old = bytes.Take(bytes.Length - 4).ToArray();
            old[4] = CharacterSave.AskedVersion - 1;
            var read = CharacterSave.Read(old, Gear.Data);
            Assert.AreEqual((77, Step23), (read.Experience, read.JourneyStep));
            Assert.IsEmpty(read.Asked);
        }

        [Test]
        public void AQuestionNoLongerInTheSheetIsLetGo()
        {
            var world = Host().World;
            var player = world.AddPlayer("a", null);
            world.RestoreAsked(player, new[] { "gone", "maren_wraith" });
            CollectionAssert.AreEqual(new[] { "maren_wraith" }, player.Asked);
            world.RestoreAsked(player, null);
            Assert.AreEqual(1, player.Asked.Count);
        }

        [Test]
        public void TheTownsPeopleSayAWordNowAndThenAndTurnWithTheStory()
        {
            var kinds = TownsfolkSheet.Parse(Tale(TownsfolkSheet.File), null, Tales.Shipped, Bosses.Shipped);
            var world = WorldGenerator.Generate(2, WorldGenerator.GameSize, WorldGenerator.GameSize, Tales.Shipped, Bosses.Shipped.Arenas, WorldGenerator.LairVersion, Tiles.Shipped.Terrain);
            var harbor = world.Places.Single(p => p.Definition.Id == "mist_harbor");
            var person = Townsfolk.Of(harbor, world.Map, kinds, 2).First(p => p.Kind.Says.Count > 0);
            int round = World.Ticks(TownPerson.SayEvery);
            List<string> Heard(StoryPast past) => Enumerable.Range(0, round * 6).Select(tick => person.SaysAt(tick, past)).ToList();
            var before = Heard(Past(0));
            float share = before.Count(s => s.Length > 0) / (float)before.Count;
            Assert.AreEqual(TownPerson.SaySeconds / TownPerson.SayEvery, share, 0.03f, "quiet most of the time");
            var after = Heard(Past(Step23 + 1, false, Wraith));
            Assert.AreEqual(2, before.Where(s => s.Length > 0).Distinct().Count());
            Assert.AreEqual(2, after.Where(s => s.Length > 0).Distinct().Count());
            Assert.IsEmpty(before.Intersect(after).Where(s => s.Length > 0));
        }

        // What the whole story says: chapters 1 to 4 (Docs/StoryReview.md 7절 5번), 5 to 7 and after the ending (6번), 2026-12-27.

        static readonly int[] Asked = { 8, 24, 53 };

        // Every way through the questions of steps 9, 25 and 54: not answered yet, and each answer.
        static IEnumerable<Dictionary<int, int>> Ways()
        {
            IEnumerable<int> Answers(int step) => Enumerable.Range(-1, Tales.Shipped.Steps[step].Choices.Count + 1);
            foreach (int told in Answers(8))
                foreach (int gave in Answers(24))
                    foreach (int ended in Answers(53))
                    {
                        var way = new Dictionary<int, int>();
                        if (told >= 0) way[8] = told;
                        if (gave >= 0) way[24] = gave;
                        if (ended >= 0) way[53] = ended;
                        yield return way;
                    }
        }

        // Everyone who has come this far, whichever way they went: each step of each way through, with only the answers
        // given before it. The last of a way is one who has done everything.
        // With an answer (from 1), every quest that is open by then is done as well, that answer given wherever it asks.
        static IEnumerable<(List<StoryStep> Behind, StoryStep At, StoryPast Past)> Roads(bool felled = false, int answer = 0)
        {
            var sides = SidesDone.ToDictionary(c => c.Item1, c => c.Item2);
            var quests = Tales.Shipped.Quests.ToDictionary(q => q.Id, q => Finished(q, answer));
            var records = felled ? Bosses.Shipped.Fights.ToDictionary(b => (RecordKind.Boss, b.Id), _ => 1) : null;
            foreach (var way in Ways().Where(w => w.Count == Asked.Length))
            {
                var road = Tales.Shipped.Passed(0, Tales.Shipped.Steps.Count, way);
                Assert.AreEqual(64, road.Last().Index + 1, "every way ends at the last step");
                for (int i = 0; i <= road.Count; i++)
                {
                    var behind = road.Take(i).ToList();
                    var given = way.Where(w => behind.Any(s => s.Index == w.Key)).ToDictionary(w => w.Key, w => w.Value);
                    int at = i < road.Count ? road[i].Index : Tales.Shipped.Steps.Count;
                    StoryPast With(IReadOnlyDictionary<string, QuestState> done)
                    {
                        var choices = new StoryAnswers(done);
                        foreach (var (step, chosen) in given) choices[step] = chosen;
                        return new StoryPast(Tales.Shipped, at, true, sides, new HashSet<string>(), choices, records);
                    }
                    var past = With(null);
                    if (answer > 0)
                    {
                        var all = With(quests);
                        past = With(Tales.Shipped.Quests.Where(q => q.Opens == null || q.Opens.Holds(all)).ToDictionary(q => q.Id, q => quests[q.Id]));
                    }
                    yield return (behind, i < road.Count ? road[i] : null, past);
                }
            }
        }

        static QuestState Finished(QuestDefinition quest, int answer)
        {
            var state = new QuestState { Done = true };
            for (var stage = quest.Stages[0]; stage != null;)
            {
                int given = Math.Min(answer, stage.Choices.Count);
                state.Passed.Add((stage.Id, given));
                stage = quest.Stage(given > 0 ? stage.Choices[given - 1].Next : stage.Next);
            }
            return state;
        }

        static string Bare(string text) => StoryMood.Split(text).Text;

        [Test]
        public void ATalkStaysShort()
        {
            foreach (var step in Tales.Shipped.Steps)
            {
                foreach (var (_, text, _) in step.Lines) Assert.LessOrEqual(Bare(text).Length, 45, $"{step.Index + 1}: {text}");
                // An ending is a scene of its own, longer than a talk.
                foreach (var way in Ways()) Assert.That(step.LinesFor(way).Count, Is.InRange(2, step.IsEnding ? 12 : 7), $"step {step.Index + 1}");
                // The last line is said again to one who comes back, so it is for all; 19 ends with a word to the answer given,
                // and an ending is always told whole, each way to its own end.
                if (step.Index != 18 && !step.IsEnding) Assert.IsNull(step.Lines.Last().When, $"step {step.Index + 1}");
            }
            foreach (var ask in Tales.Shipped.Asks) Assert.That(ask.Lines.Count, Is.InRange(2, 5), ask.Id);
            foreach (var who in Tales.Shipped.Characters.SelectMany(c => c.Others.Append(c)))
                foreach (var (text, _) in who.Lines) Assert.LessOrEqual(Bare(text).Length, 45, $"{who.Id}: {text}");
        }

        [Test]
        public void EveryoneMetInTheStoryMayBeAskedSomething()
        {
            foreach (var who in Tales.Shipped.Steps.Where(s => s.Who != null).Select(s => s.Who.Id).Append("mina").Append("captain").Distinct())
                Assert.IsTrue(Tales.Shipped.Asks.Any(a => a.Who.Id == who), who);
            // From the fifth chapter on, nobody still in the world is left with nothing to ask,
            // but while the ending itself is told.
            foreach (var (behind, _, past) in Roads().Where(r => r.Behind.Any(s => s.Index == 27) && !(r.At?.IsEnding ?? false)))
                foreach (string who in Tales.Shipped.Asks.Select(a => a.Who.Id).Distinct())
                {
                    var person = Tales.Shipped.Character(who);
                    if (!person.As(past.Choices).Hidden) Assert.IsNotEmpty(Tales.Shipped.AsksOf(person, past, null), $"{who} after {behind.Count}");
                }
        }

        [Test]
        public void EveryQuestionIsOpenToSomeone()
        {
            // Some are asked only of one who has done a quest.
            var roads = Roads().Concat(Roads(true)).Concat(Roads(answer: 1)).Concat(Roads(answer: 2)).ToList();
            foreach (var ask in Tales.Shipped.Asks.Where(a => a.Step.Chain.Length > 0))
            {
                // One of a side story, to someone just then on that step of it.
                var past = new StoryPast(Tales.Shipped, Tales.Shipped.Steps.Count, true, new Dictionary<string, int> { [ask.Step.Chain] = ask.Step.Index }, new HashSet<string> { ask.Step.Chain },
                    new Dictionary<int, int>(), null);
                Assert.IsTrue(ask.OpenTo(ask.Who, past), ask.Id);
            }
            foreach (var ask in Tales.Shipped.Asks.Where(a => a.Step.Chain.Length == 0)) Assert.IsTrue(roads.Any(r => ask.OpenTo(ask.Who, r.Past, r.At) && !ask.Who.As(r.Past.Choices).Hidden), ask.Id);
        }

        [Test]
        public void SomeoneOfEveryTownHasAWordWhateverHasPassed()
        {
            var kinds = TownsfolkSheet.Parse(Tale(TownsfolkSheet.File), null, Tales.Shipped, Bosses.Shipped);
            foreach (var (behind, _, past) in Roads().Concat(Roads(true)))
            {
                foreach (var kind in kinds) Assert.IsTrue(kind.Says.Any(s => s.When == null || s.When.Holds(past)), $"{kind.Place} {kind.Id} after {behind.Count}");
                foreach (var who in Tales.Shipped.Characters.Select(c => c.As(past.Choices)).Where(c => !c.Hidden)) Assert.IsNotEmpty(who.LineFor(0, past), $"{who.Id} after {behind.Count}");
            }
        }

        [Test]
        public void TheMerchantsSpeakOfWhatHasHappened()
        {
            foreach (var npc in People.Shipped.Npcs)
            {
                Assert.IsTrue(npc.Lines.Any(l => l.When == null), npc.Id);
                foreach (var (text, when) in npc.Lines)
                {
                    Assert.LessOrEqual(text.Length, 45, $"{npc.Id}: {text}");
                    Assert.IsNull(StorySheet.Wrong(when, Tales.Shipped.Steps, Bosses.Shipped), $"{npc.Id}: {text}");
                }
                List<string> Said(StoryPast past) => Enumerable.Range(0, 60).Select(day => npc.LineFor(day, 0, past)).Distinct().ToList();
                var start = Said(Past(0));
                foreach (var (behind, _, past) in Roads().Where(r => r.At == null)) Assert.IsNotEmpty(Said(past).Except(start), $"{npc.Id} after {behind.Count}");
                // One who has not said how far they have come hears only what is for all.
                foreach (string text in Said(null)) Assert.IsTrue(npc.Lines.Any(l => l.Text == text), npc.Id);
            }
            var errors = NpcSheet.Parse("id,name,tile,loves,likes,dislikes,lines\na,가,MerchantStall,,,,?past:3 말\n", "", Gear.Data).Errors;
            Assert.IsTrue(errors.Any(e => e.Contains("조건 없는")), string.Join(" / ", errors));
        }

        // Everything one may hear outside the talk that gives a step, with that much of the story done.
        static IEnumerable<string> HeardAt(StoryPast past, StoryStep hearing, IReadOnlyList<TownsfolkKind> kinds)
        {
            foreach (var who in Tales.Shipped.Characters.Select(c => c.As(past.Choices)).Where(c => !c.Hidden))
                foreach (var (text, when) in who.Lines)
                    if (when == null || when.Holds(past)) yield return Bare(text);
            foreach (var ask in Tales.Shipped.Asks.Where(a => a.OpenTo(a.Who, past, hearing)))
            {
                yield return ask.Question;
                foreach (var (_, text, _) in ask.LinesFor(past)) yield return Bare(text);
            }
            foreach (var npc in People.Shipped.Npcs)
                foreach (var (text, when) in npc.Lines)
                    if (when == null || when.Holds(past)) yield return text;
            foreach (var kind in kinds)
                foreach (var (text, when) in kind.Says)
                    if (when == null || when.Holds(past)) yield return text;
        }

        [Test]
        public void NothingAskedGivesAwayWhatIsToldLater()
        {
            // The step (its number) that tells it, and the words that would give it away before.
            var later = new[]
            {
                (7, new[] { "루가 마왕", "마왕 루", "루는 마왕" }), (30, new[] { "문지기" }), (35, new[] { "봉인" }), (36, new[] { "시구레" }),
                (42, new[] { "거신" }), (53, new[] { "포식자" }), (59, new[] { "붉은 별", "붉은 용" }), (61, new[] { "히드라" }), (63, new[] { "사도" }),
            };
            var kinds = TownsfolkSheet.Parse(Tale(TownsfolkSheet.File), null, Tales.Shipped, Bosses.Shipped);
            foreach (var (behind, at, past) in Roads().Concat(Roads(answer: 1)).Concat(Roads(answer: 2)))
            {
                var texts = HeardAt(past, at, kinds).ToList();
                foreach (var (told, words) in later)
                {
                    if (at == null || at.Index == told - 1 || behind.Any(s => s.Index == told - 1)) continue;
                    foreach (string text in texts)
                        foreach (string word in words) StringAssert.DoesNotContain(word, text.Replace("용사도", ""), $"at step {at.Index + 1}, told at {told}");
                }
            }
        }

        [Test]
        public void NothingAskedOrOverheardTellsHowABossIsWoken()
        {
            // What only the hints tell (Docs/BossEncounters.md 4.2절), after the player has asked for them.
            string[] ways =
            {
                "문양을 밟", "발판", "첨탑을", "알을 깨", "군기", "옛 등불을", "등불 셋", "촛대", "차례로", "꾸러미를 놓", "받침",
                "쐐기 넷", "쐐기를 캐", "광맥 셋", "석등 다섯", "석등 여섯", "안뜰의 종", "종을 울", "부하 셋", "고치 넷", "고치를 찢", "빈 갑옷", "사슬 셋", "사슬을 끊", "검은 문",
                "허수아비 넷", "허수아비를", "기억 셋", "등불 다섯", "가장 먼 방", "하나씩 켜",
            };
            var kinds = TownsfolkSheet.Parse(Tale(TownsfolkSheet.File), null, Tales.Shipped, Bosses.Shipped);
            var texts = Tales.Shipped.Asks.SelectMany(a => a.Lines.Select(l => l.Text).Append(a.Question))
                .Concat(Tales.Shipped.Characters.SelectMany(c => c.Others.Append(c)).SelectMany(c => c.Lines.Select(l => l.Text).Append(c.Thanks ?? "")))
                .Concat(Tales.Shipped.Steps.SelectMany(s => s.Lines.Select(l => l.Text)))
                .Concat(People.Shipped.Npcs.SelectMany(n => n.Lines.Select(l => l.Text)))
                .Concat(kinds.SelectMany(k => k.Says.Select(s => s.Text)));
            var told = texts.SelectMany(text => ways.Where(way => text.Contains(way)).Select(way => way + ": " + text)).ToList();
            Assert.IsEmpty(told, string.Join("\n", told));
        }
    }
}

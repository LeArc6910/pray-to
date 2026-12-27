using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // How a boss's waking is found out (Docs/BossEncounters.md 4절, boss_hints.csv, World.BossClue.cs): asked of the people
    // who know, who say more the longer one is stuck. The crown wraith is the first made so.
    public class BossClueTests
    {
        const string Wraith = "crown_wraith";
        const string Ida = "fisher_ida";
        const string Keeper = "temple_keeper";
        const string Maren = "harbor_master";
        const int Asked = 22; // story.csv step 23

        static string Sheet(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + file));
        static string Tale(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Story/" + file));

        static StoryData Story(string hints, string rules) =>
            StorySheet.Parse(Tale(StorySheet.PlacesFile), Tale(StorySheet.CharactersFile), Tale(StorySheet.StoryFile), Gear.Data, Bosses.Staged, hints, rules, questsCsv: Tale(QuestSheet.File));

        static BossHints Hints => Tales.Shipped.Hints.Single(h => h.Boss == Wraith);

        // Every side story over: nobody has one to give or be said again.
        static readonly (string, int, bool)[] SidesDone = Tales.Shipped.Steps.Where(s => s.Chain.Length > 0).Select(s => s.Chain).Distinct()
            .Select(chain => (chain, Tales.Shipped.Steps.Count, false)).ToArray();

        static WorldHost Host(StoryData story = null) => new WorldHost(4, Monsters.Shipped, Gear.Data, new HostConfig { MapVersion = WorldGenerator.LairVersion, MapSize = WorldGenerator.GameSize },
            new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: story ?? Tales.Shipped);

        // A world with the wraith asleep in its lair and a player who has had its step from Maren.
        static (World World, Boss Boss, Player Player) Given(StoryData story = null)
        {
            var world = Host(story).World;
            var player = Joined(world, "a");
            var boss = world.OpenLairOf(Wraith);
            return (world, boss, player);
        }

        static Player Joined(World world, string name)
        {
            var player = world.AddPlayer(name, null);
            world.RestoreJourney(player, Asked, false, null, sides: SidesDone);
            world.RestoreClues(player, null); // the bosses before it are known
            StandBeside(world, player, Maren);
            Assert.IsTrue(world.TalkInStory(player.Id));
            Assert.IsTrue(player.JourneyTaken);
            return player;
        }

        static void StandBeside(World world, Player player, string id) =>
            player.Position = world.Places.SelectMany(p => p.PeopleAt(world.Clock, world.DayMinutes, player.StoryChoices)).Single(p => p.Character.Id == id).At + new Vec2(0, -0.9f);

        static bool Ask(World world, Player player, string id)
        {
            StandBeside(world, player, id);
            return world.TalkInStory(player.Id);
        }

        static int HeardFrom(Player player, string id) => player.Clues.TryGetValue(Wraith, out var clue) && clue.Heard.TryGetValue(id, out int stage) ? stage : 0;

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
        }

        static BossProp[] Candles(World world, Boss boss) => world.Props.Where(p => p.Owner == boss.Id && p.Wakes).OrderBy(p => p.Order).ToArray();

        static void Light(World world, Player player, BossProp candle)
        {
            player.Position = candle.Position + new Vec2(0, -0.8f);
            Assert.IsTrue(world.Kindle(player.Id, candle.Id));
            for (int i = 0; i < World.Ticks(World.KindleSeconds + 0.3f); i++)
            {
                player.Position = candle.Position + new Vec2(0, -0.8f);
                player.Health = player.Stats.MaxHealth;
                world.Step();
            }
        }

        [Test]
        public void TheShippedSheetsRead()
        {
            Assert.IsTrue(Tales.Shipped.Success, string.Join("\n", Tales.Shipped.Errors));
            Assert.AreEqual(Asked, Hints.Step);
            CollectionAssert.AreEquivalent(new[] { Ida, Keeper }, Hints.Asked.Select(w => w.Id));
            CollectionAssert.AreEquivalent(new[] { (2, Ida), (3, Maren) }, Hints.Hints.Where(h => h.Stage > 1).Select(h => (h.Stage, h.Who.Id)));
            // What is seen says neither the hand's work nor the order.
            foreach (string seen in new[] { Hints.SeenWith(0, 0, 4), Hints.SeenWith(0, 2, 4) })
            {
                StringAssert.DoesNotContain("차례", seen);
                StringAssert.DoesNotContain("순서", seen);
            }
            Assert.AreEqual("켜진 촛대 2/4", Hints.SeenWith(0, 2, 4));
        }

        [Test]
        public void ABrokenSheetSaysWhere()
        {
            string rules = Sheet(BossHintSheet.RulesFile);
            void Wrong(string hints, string rule, string says)
            {
                var errors = Story(hints, rule).Errors;
                Assert.IsTrue(errors.Any(e => e.Contains(says)), $"'{says}': {string.Join(" / ", errors)}");
            }
            string hintSheet = Sheet(BossHintSheet.File);
            Wrong(hintSheet.Replace("crown_wraith,2,fisher_ida", "crown_wraith,2,nobody"), rules, "nobody");
            Wrong(hintSheet.Replace("crown_wraith,2,", "no_boss,2,"), rules, "no_boss");
            Wrong(hintSheet.Replace("[놀람] 아직 못 불러냈어", "[졸림] 아직 못 불러냈어"), rules, "표정");
            Wrong(string.Join("\n", hintSheet.Split('\n').Where(l => !l.StartsWith("crown_wraith,see"))), rules, "see");
            Wrong(hintSheet.Replace("…이다한테 좀 더 물어봐야겠어", ""), rules, "혼잣말");
            Wrong(hintSheet, rules.Split('\n')[0] + "\n*,2,1,,\n", "3단계");
            Wrong(hintSheet, rules + "*,2,2,,\n", "두 번");
            Wrong(hintSheet, rules.Replace(",10,", ",0,"), "minutes");
        }

        static long Minutes(float minutes) => (long)(minutes * 60 * World.TicksPerSecond);

        [Test]
        public void TenMinutesInItsArenaThenThirty()
        {
            foreach (var (minutes, stage) in new[] { (0f, 1), (9.9f, 1), (10f, 2), (29.9f, 2), (30f, 3), (300f, 3) })
                Assert.AreEqual(stage, Hints.StageOf(new BossClue { Given = true, StuckTicks = Minutes(minutes) }), $"{minutes}");
            // A boss's own row stands before everyone's, for that stage alone.
            var own = Story(Sheet(BossHintSheet.File), Sheet(BossHintSheet.RulesFile) + "crown_wraith,2,3,,\n").Hints.Single(h => h.Boss == Wraith);
            Assert.AreEqual(2, own.StageOf(new BossClue { StuckTicks = Minutes(3) }));
            Assert.AreEqual(3, own.StageOf(new BossClue { StuckTicks = Minutes(30) }));
        }

        [Test]
        public void GettingStuckIsAThoughtOnce()
        {
            BossClue At(float minutes, bool given = true, bool woken = false) => new BossClue { Given = given, Woken = woken, StuckTicks = Minutes(minutes) };
            Assert.AreEqual("…이다한테 좀 더 물어봐야겠어", Hints.ThoughtOn(At(9), At(10)));
            Assert.AreEqual("…마렌한테도 더 물어봐야겠어", Hints.ThoughtOn(At(29), At(30)));
            Assert.AreEqual("", Hints.ThoughtOn(At(10), At(11)));
            Assert.AreEqual("", Hints.ThoughtOn(null, At(1)));
            Assert.AreEqual("", Hints.ThoughtOn(At(9), At(10, given: false)));
            Assert.AreEqual("", Hints.ThoughtOn(At(9), At(10, woken: true)));
        }

        [Test]
        public void TheGoalListKeepsWhatWasSaid()
        {
            var clue = new BossClue { Given = true };
            CollectionAssert.AreEqual(new[] { Hints.Ask }, Hints.Lines(clue));
            Assert.AreEqual("어부 이다, 신전지기 에일라에게 물어보기", Hints.ShortLine(clue));
            BossHint Said(string who, int stage) => Hints.Hints.Single(h => h.Who.Id == who && h.Stage == stage);
            clue.Hear(Said(Ida, 1));
            CollectionAssert.AreEqual(new[] { "어부 이다: \"불이 그 사람을 따라서 켜졌어\"", "신전지기 에일라에게도 물어보자" }, Hints.Lines(clue));
            clue.Hear(Said(Keeper, 1));
            Assert.AreEqual(2, Hints.Lines(clue).Count, "both heard, no one has more");
            Assert.AreEqual("", Hints.ShortLine(clue));
            clue.StuckTicks = Minutes(99);
            StringAssert.Contains("어부 이다에게 다시 물어보자", string.Join("\n", Hints.Lines(clue)));
            StringAssert.Contains("마렌에게도 물어보자", string.Join("\n", Hints.Lines(clue)));
            clue.Woken = true;
            CollectionAssert.AreEqual(new[] { Hints.Known }, Hints.Lines(clue));
        }

        [Test]
        public void TheCandlesStandAlongTheWayToTheSeat()
        {
            var (world, boss, _) = Given();
            var candles = Candles(world, boss);
            Assert.AreEqual(4, candles.Length);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, candles.Select(c => c.Order));
            for (int i = 1; i < candles.Length; i++) Assert.Greater(candles[i].Position.Y, candles[i - 1].Position.Y + 2, "each further in than the one before");
            Assert.IsTrue(candles.All(c => boss.Arena.Holds(c.Position, 0)));
            Assert.Less(candles[0].Position.Y, boss.Home.Y);
            Assert.Greater(candles[3].Position.Y, boss.Home.Y);
        }

        [Test]
        public void TheTwoWhoKnowEachTellTheirPiece()
        {
            var (world, boss, player) = Given();
            Assert.AreEqual(0, HeardFrom(player, Ida));
            Assert.IsTrue(Ask(world, player, Ida));
            Assert.AreEqual(1, HeardFrom(player, Ida));
            Assert.IsFalse(Ask(world, player, Ida), "nothing more until one is stuck");
            Assert.IsTrue(Ask(world, player, Keeper));
            Ask(world, player, Maren); // her step, said again
            Assert.AreEqual(0, HeardFrom(player, Maren), "she does not know yet");
            CollectionAssert.AreEquivalent(new[] { Ida, Keeper }, Hints.HeardBy(player.Clues[Wraith]).Select(h => h.Who.Id));
            Assert.AreEqual(0, world.PropMark(Candles(world, boss)[0], player) >> 1, "no number over the candles");
        }

        [Test]
        public void NobodyTellsOneWhoWasNotAsked()
        {
            var world = Host().World;
            var player = world.AddPlayer("a", null);
            world.RestoreJourney(player, Asked, false, null, sides: SidesDone);
            Assert.IsFalse(Ask(world, player, Ida));
            Assert.AreEqual(0, HeardFrom(player, Ida));
        }

        [Test]
        public void AskedOfTheBossTheyTellOfItBeforeAFavourOfTheirOwn()
        {
            var world = Host().World;
            var player = world.AddPlayer("a", null);
            world.RestoreJourney(player, Asked, false, null);
            world.RestoreClues(player, null);
            world.RestoreJourney(player, Asked, true, null);
            Run(world, 1);
            Assert.IsTrue(Ask(world, player, Ida));
            Assert.AreEqual(1, HeardFrom(player, Ida));
            CollectionAssert.IsEmpty(player.SideTaken);
            Assert.IsTrue(Ask(world, player, Ida), "then the minnows");
            Assert.AreEqual(1, player.SideTaken.Count);

            // What was brought is handed over first.
            var minnows = Tales.Shipped.Steps.Single(s => s.Chain == player.SideTaken.Single() && s.Who.Id == Ida && s.Goal == StoryGoal.Have);
            player.Inventory.AddMaterial(minnows.Material, minnows.Count);
            player.Clues[Wraith].StuckTicks = Minutes(10);
            Assert.IsTrue(Ask(world, player, Ida));
            Assert.AreEqual(1, HeardFrom(player, Ida));
            CollectionAssert.IsEmpty(player.SideTaken);
            Assert.IsTrue(Ask(world, player, Ida));
            Assert.AreEqual(2, HeardFrom(player, Ida));
        }

        [Test]
        public void OutOfTurnPutsThemOutAndTellsNothingMore()
        {
            var (world, boss, player) = Given();
            Ask(world, player, Ida);
            for (int i = 0; i < 3; i++) Light(world, player, Candles(world, boss)[2]);
            Assert.AreEqual(BossState.Dormant, boss.State);
            Assert.IsTrue(Candles(world, boss).All(c => !c.Lit));
            Assert.AreEqual(1, Hints.StageOf(player.Clues[Wraith]));
            Assert.IsFalse(Ask(world, player, Ida));
        }

        [Test]
        public void TimeInItsArenaAddsUpOverVisits_ForThoseThereAlone()
        {
            var (world, boss, player) = Given();
            var away = Joined(world, "b");
            var unasked = world.AddPlayer("c", null);
            unasked.Position = player.Position = boss.Home;
            Run(world, 3);
            Assert.AreEqual(World.Ticks(3), player.Clues[Wraith].StuckTicks, World.TicksPerSecond / 2);
            StandBeside(world, player, Maren);
            Run(world, 3);
            player.Position = boss.Home;
            Run(world, 3);
            Assert.AreEqual(World.Ticks(6), player.Clues[Wraith].StuckTicks, World.TicksPerSecond);
            Assert.AreEqual(0, away.Clues[Wraith].StuckTicks);
            Assert.IsFalse(unasked.Clues.ContainsKey(Wraith), "nobody asked them for it");
            // The game's days are not looked at.
            world.RestoreClock(world.Clock + 3 * Calendar.TicksPerDay);
            Run(world, 1);
            Assert.AreEqual(1, Hints.StageOf(player.Clues[Wraith]));
        }

        [Test]
        public void StuckLongerThePeopleSayMore_AndTheNumbersShow()
        {
            var (world, boss, player) = Given();
            player.Clues[Wraith].StuckTicks = Minutes(10);
            // One who never asked hears the first word first, then the next.
            Assert.IsTrue(Ask(world, player, Ida));
            Assert.AreEqual(1, HeardFrom(player, Ida));
            Assert.IsTrue(Ask(world, player, Ida));
            Assert.AreEqual(2, HeardFrom(player, Ida));
            Ask(world, player, Maren); // her step, said again
            Assert.AreEqual(0, HeardFrom(player, Maren));
            player.Clues[Wraith].StuckTicks = Minutes(30);
            Assert.AreEqual(0, world.PropMark(Candles(world, boss)[0], player) >> 1, "not before she is asked");
            Assert.IsTrue(Ask(world, player, Maren));
            Assert.AreEqual(3, HeardFrom(player, Maren));
            Assert.AreEqual(1, world.PropMark(Candles(world, boss)[0], player) >> 1);
        }

        [Test]
        public void ItWakesWithNoWordHeard_AndAllThereLearnIt()
        {
            var (world, boss, player) = Given();
            var stranger = world.AddPlayer("b", null);
            stranger.Position = boss.Home + new Vec2(3, 0);
            foreach (var candle in Candles(world, boss)) Light(world, player, candle);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            Assert.IsTrue(player.Clues[Wraith].Open);
            Assert.IsTrue(stranger.Clues[Wraith].Open);
            Assert.IsFalse(Ask(world, player, Ida), "no more hints of what is known");
        }

        [Test]
        public void PlayingWithEverythingToldShowsTheOrderFromTheStep()
        {
            var (world, boss, player) = Given();
            var candle = Candles(world, boss)[1];
            Assert.AreEqual(0, world.PropMark(candle, player) >> 1);
            world.TellAll(player.Id, true);
            Assert.AreEqual(2, world.PropMark(candle, player) >> 1);
            var early = world.AddPlayer("b", null);
            world.TellAll(early.Id, true);
            Assert.AreEqual(0, world.PropMark(candle, early) >> 1, "still not before the story step");
        }

        [Test]
        public void ASaveFromBeforeTheHintsKnowsItWhole_AndAFreshOneDoesNot()
        {
            var world = Host().World;
            void Is(bool open, int step, bool taken, bool given, string why)
            {
                var player = world.AddPlayer("a", null);
                world.RestoreJourney(player, step, taken, null);
                world.RestoreClues(player, null);
                Assert.AreEqual(given, player.Clues.ContainsKey(Wraith), why);
                if (given) Assert.AreEqual(open, player.Clues[Wraith].Open, why);
            }
            Is(true, Asked, true, true, "the step taken");
            Is(true, Asked + 1, false, true, "past it");
            Is(false, Asked, false, false, "not yet given");
        }

        [Test]
        public void WhatIsFoundOutIsSavedAndReachesTheClient()
        {
            var bytes = CharacterSave.Write(new Equipment(), new Inventory(), 10, journeyStep: Asked, sideStories: SidesDone.ToList());
            // (The bosses before it are taken for known: nothing is saved of them.)
            Assert.AreEqual(0, CharacterSave.Read(bytes, Gear.Data).Clues.Count);
            var host = Host();
            WorldClient Join(ulong connection, byte[] character)
            {
                var client = new WorldClient("key" + connection, "앨리스", Monsters.Shipped, Bosses.Staged, Gear.Data, Classes.Shipped, null, Tiles.Shipped) { Story = Tales.Shipped, Character = character };
                host.Receive(connection, client.JoinMessage());
                return client;
            }
            void Pass(ulong connection, WorldClient client)
            {
                for (int i = 0; i < 4; i++)
                {
                    host.Tick();
                    foreach (var message in host.TakeOutgoing()) if (message.Connection == connection) client.Receive(message.Data);
                }
            }
            var first = Join(1, bytes);
            Pass(1, first);
            var player = host.World.Players.Single();
            var ida = Tales.Shipped.Character(Ida);
            Assert.IsNull(first.HintFrom(ida));
            StandBeside(host.World, player, Maren);
            host.Receive(1, first.TalkStoryCommand());
            Pass(1, first);
            Assert.AreEqual(1, first.HintFrom(ida)?.Stage);
            StandBeside(host.World, player, Ida);
            host.Receive(1, first.TalkStoryCommand());
            host.Receive(1, first.TellAllCommand(true));
            Pass(1, first);
            Assert.IsNull(first.HintFrom(ida));
            Assert.AreEqual(1, first.HeardFrom(ida)?.Stage);
            Assert.IsTrue(player.TellsAll);

            var saved = first.SaveCharacter();
            Assert.AreEqual(1, CharacterSave.Read(saved, Gear.Data).Clues.Single(c => c.Boss == Wraith).Clue.Heard[Ida]);
            var later = Join(2, saved);
            Pass(2, later);
            var back = later.ClueOf(Wraith);
            Assert.IsTrue(back.Given && !back.Open);
            Assert.AreEqual(1, back.Heard[Ida]);

            // The moment ten minutes in the arena are full, and on that player's own screen alone.
            Assert.AreEqual(0, later.ThoughtVersion);
            var stuck = host.World.Players.Last();
            stuck.Clues[Wraith].StuckTicks = Minutes(10) - World.TicksPerSecond / 2;
            stuck.Position = host.World.OpenLairOf(Wraith).Home;
            for (int i = 0; i < 10; i++) Pass(2, later);
            Assert.AreEqual(1, later.ThoughtVersion);
            Assert.AreEqual("…이다한테 좀 더 물어봐야겠어", later.Thought);
            Assert.AreEqual(2, later.HintFrom(ida)?.Stage);
            Assert.AreEqual(0, first.ThoughtVersion);

            // Come back to with the save, it is not thought again.
            var again = Join(3, later.SaveCharacter());
            Pass(3, again);
            Assert.AreEqual(2, Hints.StageOf(again.ClueOf(Wraith)));
            Assert.AreEqual(0, again.ThoughtVersion);
        }

        [Test]
        public void ASaveThatStillCountedTheRestReads()
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write((byte)1);
            w.Write(Wraith);
            w.Write((byte)4);
            w.Write(3); // times out of turn
            w.Write(Minutes(12));
            w.Write(5L);
            w.Write(1);
            w.Write(2L);
            w.Write(3L);
            w.Write((byte)1);
            w.Write(Ida);
            w.Write((byte)1);
            w.Flush();
            stream.Position = 0;
            var (boss, clue) = BossClue.Read(new BinaryReader(stream), counted: true).Single();
            Assert.AreEqual(Wraith, boss);
            Assert.IsTrue(clue.Given && !clue.Open);
            Assert.AreEqual(Minutes(12), clue.StuckTicks);
            Assert.AreEqual(1, clue.Heard[Ida]);
            Assert.AreEqual(stream.Length, stream.Position);
        }
    }
}

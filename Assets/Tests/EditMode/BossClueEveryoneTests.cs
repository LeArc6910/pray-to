using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    // The clues of every boss (boss_hints.csv, Docs/BossEncounters.md 4절), after the crown wraith's (BossClueTests): that
    // what the people say is what the game asks, and that nothing tells it before they do.
    public class BossClueEveryoneTests
    {
        static readonly string[] AtOnce = { "plague_marshal", "gate_twins", "red_dragon", "black_hydra" };

        static StoryData Tale => Tales.Shipped;
        static ArenaDefinition ArenaOf(BossHints hints) => Bosses.Staged.Find(hints.Boss).Arena;

        // What is done to a step's things, as the people would put it.
        static readonly Dictionary<GimmickKind, string[]> Deeds = new Dictionary<GimmickKind, string[]>
        {
            [GimmickKind.Plates] = new[] { "밟" },
            [GimmickKind.Light] = new[] { "켜면", "켜라", "켜야", "켜렴", "켜게", "켜고", "켜는", "켜자", "켜." },
            [GimmickKind.Strike] = new[] { "울리", "울려", "치렴", "종을 치" },
            [GimmickKind.Props] = new[] { "깨", "부수", "부숴", "찢", "쓰러뜨" },
            [GimmickKind.Wedge] = new[] { "캐" },
            [GimmickKind.Bait] = new[] { "받침에", "받침까지" },
            [GimmickKind.Duel] = new[] { "이긴", "이겨", "이기" },
            [GimmickKind.Chains] = new[] { "끊" },
            [GimmickKind.Dawn] = new[] { "새벽 4시" },
            [GimmickKind.Memories] = new[] { "만지", "만져" },
        };

        static readonly string[] Numbers = { "", "", "둘", "셋", "넷", "다섯", "여섯" };

        static string Told(BossHints hints, int stage) => string.Join(" ", hints.Hints.Where(h => h.Stage == stage).SelectMany(h => h.Lines));

        static WorldHost Host(ulong seed = 4) => new WorldHost(seed, Monsters.Shipped, Gear.Data, new HostConfig { MapVersion = WorldGenerator.LairVersion, MapSize = WorldGenerator.GameSize },
            new WorldConfig { EnemyTarget = 0 }, Bosses.Staged, Classes.Shipped, Tiles.Shipped, story: Tale);

        static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++)
            {
                foreach (var player in world.Players) player.Health = player.Stats.MaxHealth;
                world.Step();
            }
        }

        [Test]
        public void EveryBossIsAskedAfter()
        {
            CollectionAssert.AreEquivalent(Bosses.Staged.Fights.Select(b => b.Id), Tale.Hints.Select(h => h.Boss));
            foreach (var hints in Tale.Hints)
            {
                Assert.AreEqual(hints.Boss, Tale.Step(hints.Step).Boss, "the step that asks for it");
                Assert.AreEqual(2, hints.Asked.Count(), hints.Boss);
                Assert.AreEqual(1, hints.Hints.Count(h => h.Stage == 2), hints.Boss);
                Assert.AreEqual(1, hints.Hints.Count(h => h.Stage == 3), hints.Boss);
                // Who is named to be asked is who can be, and the thoughts name whom to go back to.
                foreach (var who in hints.Asked) StringAssert.Contains(who.Name.Split(' ').Last(), hints.Ask, hints.Boss);
                foreach (var hint in hints.Hints.Where(h => h.Stage > 1)) StringAssert.Contains(hint.Who.Id == "queen" ? "폐하" : hint.Who.Name.Split(' ').Last(), hint.Think, hints.Boss);
            }
        }

        [Test]
        public void TheLastWordAndTheKnownWayAreWhatTheGameAsks()
        {
            foreach (var hints in Tale.Hints)
            {
                var arena = ArenaOf(hints);
                foreach (string way in new[] { hints.Known, Told(hints, 3) })
                {
                    // The wraith's, the first one written: its lamps by where they stand, not by a number.
                    if (hints.Boss == "crown_wraith" && way != hints.Known) { StringAssert.Contains("앞에서부터 하나씩", way); continue; }
                    foreach (var step in arena.Wake == BossWake.Gimmick ? arena.Steps : new GimmickStep[0])
                    {
                        Assert.IsTrue(Deeds[step.Kind].Any(way.Contains), $"{hints.Boss} {step.Kind}: {way}");
                        if (step.Count > 1) StringAssert.Contains(Numbers[step.Count], way, $"{hints.Boss} {step.Kind}");
                        Assert.AreEqual(step.Walk, arena.Steps.Any(s => s.Walk) && way.Contains("건너뛰"), $"{hints.Boss} {step.Kind}: skipped");
                        if (step.Walk) break; // the rest of a walk's boss has no order of its own
                    }
                    if (!arena.Steps.Any(s => s.Ordered)) StringAssert.DoesNotContain("건너뛰", way, hints.Boss);
                }
                Assert.IsFalse(arena.Steps.Any(s => s.Ordered && !s.Walk), $"{hints.Boss}: an order the words cannot tell");
            }
        }

        [Test]
        public void NothingTellsTheWayBeforeThePeopleDo()
        {
            foreach (var hints in Tale.Hints.Where(h => ArenaOf(h).Wake == BossWake.Gimmick))
            {
                var step = Tale.Step(hints.Step);
                var sights = hints.Sights.SelectMany(s => new[] { s.None, s.Some }).ToList();
                // What is seen once some are done ("끊어진 사슬 1/3") only names what the player has found out by doing it.
                foreach (string text in hints.Sights.Select(s => s.None).Concat(new[] { hints.Ask, step.Rumor }).Concat(step.Lines.Select(l => l.Text)))
                    foreach (var kind in ArenaOf(hints).Steps.Select(s => s.Kind))
                        foreach (string deed in Deeds[kind].Where(d => d != "깨" && d != "쓰러뜨"))
                            StringAssert.DoesNotContain(deed, text, hints.Boss);
                foreach (string sight in sights)
                {
                    StringAssert.DoesNotContain("차례", sight, hints.Boss);
                    StringAssert.DoesNotContain("순서", sight, hints.Boss);
                }
                Assert.AreNotEqual("", step.Rumor, hints.Boss);
            }
            foreach (string boss in AtOnce)
            {
                var step = Tale.Step(Tale.Hints.Single(h => h.Boss == boss).Step);
                foreach (string text in step.Lines.Select(l => l.Text).Concat(new[] { step.Rumor })) StringAssert.DoesNotContain("가장 먼", text, boss);
                StringAssert.Contains("가장 먼", step.Hint, boss + ": told outright to one who wants an arrow");
            }
        }

        [Test]
        public void WhoeverIsToBeAskedIsThereToAsk()
        {
            var world = Host().World;
            foreach (var hints in Tale.Hints)
                for (int told = 0; told < 2; told++)
                    for (int crown = 0; crown < 3; crown++)
                        for (int ending = -1; ending < (hints.Step >= 54 ? 4 : 0); ending++)
                        {
                            if (hints.Step >= 54 && ending < 0) continue;
                            var answers = new Dictionary<int, int> { [8] = told };
                            if (hints.Step >= 25) answers[24] = crown;
                            if (ending >= 0) answers[53] = ending;
                            var there = world.Places.SelectMany(p => p.PeopleAt(world.Clock, world.DayMinutes, answers)).Select(p => p.Character.Id).ToList();
                            foreach (var hint in hints.Hints) Assert.Contains(hint.Who.Id, there, $"{hints.Boss} {told} {crown} {ending}");
                        }
        }

        [Test]
        public void TheBossAskedForLastIsToldOfFirst()
        {
            // The antlion is a side story's, so it may still be waiting when the titan is asked for: Dor knows of both.
            var dor = Tale.Character("foreman");
            var clues = new Dictionary<string, BossClue> { ["antlion"] = new BossClue { Given = true }, ["lava_titan"] = new BossClue { Given = true } };
            foreach (string boss in new[] { "lava_titan", "antlion" })
            {
                var hint = Tale.HintFrom(dor, clues);
                Assert.AreEqual(boss, hint?.Boss);
                clues[boss].Hear(hint);
            }
            Assert.IsNull(Tale.HintFrom(dor, clues));
            Assert.AreEqual("lava_titan", Tale.HeardFrom(dor, clues)?.Boss);
            clues["lava_titan"].Woken = true;
            Assert.AreEqual("antlion", Tale.HeardFrom(dor, clues)?.Boss);
        }

        [Test]
        public void DoneAsTheySayItWakes()
        {
            var world = Host().World;
            var player = world.AddPlayer("a", null);
            foreach (var hints in Tale.Hints.Where(h => ArenaOf(h).Wake == BossWake.Gimmick))
            {
                string id = hints.Boss;
                var boss = ArenaOf(hints).Lair ? world.OpenLairOf(id) : world.Bosses.Single(b => b.Definition.Id == id);
                Assert.IsNotNull(boss, id);
                player.Position = boss.Home + new Vec2(0, -boss.ArenaRadius * 0.5f);
                world.RestoreClock(world.Clock / Calendar.TicksPerDay * Calendar.TicksPerDay + Calendar.TicksPerDay / 24 * 12);
                Run(world, 0.6f);
                foreach (var step in ArenaOf(hints).Steps)
                {
                    Assert.AreEqual(BossState.Dormant, boss.State, id);
                    Assert.AreEqual(step.Kind, World.StepNow(boss).Kind, id);
                    var things = world.Props.Where(p => p.Owner == boss.Id && p.Wakes).ToList();
                    if (!(step.Kind == GimmickKind.Bait || step.Kind == GimmickKind.Duel || step.Kind == GimmickKind.Dawn)) Assert.AreEqual(step.Count, things.Count, id);
                    if (step.Walk)
                    {
                        // From the way in, at the bottom, upward: the place is the order.
                        things = things.OrderBy(t => t.Position.Y).ToList();
                        CollectionAssert.AreEqual(Enumerable.Range(1, step.Count), things.Select(t => t.Order), id);
                        for (int i = 1; i < things.Count; i++) Assert.Greater(things[i].Position.Y, things[i - 1].Position.Y + 1, id);
                    }
                    else things.Reverse(); // any order does
                    switch (step.Kind)
                    {
                        case GimmickKind.Plates:
                            foreach (var plate in things)
                            {
                                player.Position = plate.Position;
                                Run(world, 0.1f);
                            }
                            break;
                        case GimmickKind.Light:
                        case GimmickKind.Chains:
                        case GimmickKind.Memories:
                            foreach (var lamp in things)
                            {
                                player.Position = lamp.Position + new Vec2(0, -0.8f);
                                Assert.IsTrue(world.Kindle(player.Id, lamp.Id), id);
                                Run(world, System.Math.Max(World.KindleSeconds, World.ChainSeconds) + 0.2f);
                            }
                            break;
                        case GimmickKind.Strike:
                        case GimmickKind.Props:
                        case GimmickKind.Wedge:
                            foreach (var thing in things) world.ForceBreak(thing);
                            break;
                        case GimmickKind.Bait:
                            player.Inventory.AddMaterial(Gear.Data.FindMaterial(step.Item));
                            player.Position = boss.Home + new Vec2(0, -1.5f);
                            Assert.IsTrue(world.Offer(player.Id, boss.Id), id);
                            break;
                        case GimmickKind.Duel:
                            for (int i = 0; i < step.Count; i++)
                            {
                                var foe = world.Enemies.Single(e => e.Id == boss.DuelFoe);
                                Assert.Less(Vec2.Distance(foe.Position, boss.Home), 4, $"{id}: in the middle");
                                foe.Health = 0;
                                Run(world, 0.1f);
                            }
                            break;
                        case GimmickKind.Dawn:
                            // Four in the morning: a day turns at six.
                            world.RestoreClock((world.Clock / Calendar.TicksPerDay + 1) * Calendar.TicksPerDay - Calendar.TicksPerDay / 24 * 2 + 1);
                            break;
                    }
                    Run(world, 0.2f);
                }
                Assert.AreNotEqual(BossState.Dormant, boss.State, id);
                Assert.IsTrue(player.Clues[id].Woken, id);
                player.Position = world.Spawn;
                Run(world, 0.5f);
            }
        }

        [Test]
        public void TheDoorIsWhereTheySay()
        {
            var names = new Dictionary<string, string> { ["plague_marshal"] = "버섯 숲", ["gate_twins"] = "얼음 동굴", ["red_dragon"] = "공허의 심연", ["black_hydra"] = "지하 호수" };
            foreach (ulong seed in new ulong[] { 2, 6, 9 })
            {
                var generated = WorldGenerator.Generate(seed, WorldGenerator.GameSize, WorldGenerator.GameSize, Tale, arenas: Bosses.Staged.Arenas, version: WorldGenerator.LairVersion);
                var gates = DungeonPocket.LairGates(generated, Bosses.Staged, 0);
                foreach (string boss in AtOnce)
                {
                    var hints = Tale.Hints.Single(h => h.Boss == boss);
                    var gate = gates.Single(g => g.Lair.Id == boss);
                    Assert.AreEqual(names[boss], BiomeMap.Name(gate.Biome), boss);
                    foreach (string way in new[] { hints.Known, Told(hints, 3) }) StringAssert.Contains($"가장 먼 쪽의 {names[boss]} 방", way, boss);
                    float at = Vec2.Distance(TileMap.Center(gate.X, gate.Y), generated.Spawn);
                    var rooms = generated.Rooms.Nodes.Where(n => n.Biome == gate.Biome && n.Kind == RoomKind.Room).ToList();
                    // No room of that ground lies much farther (one with ore can, a little: the door keeps to rooms with no business of their own).
                    var farther = rooms.Select(r => Vec2.Distance(r.Center, generated.Spawn)).Where(d => d > at + 5).ToList();
                    Assert.LessOrEqual(farther.Count, 3, $"{seed} {boss}");
                    foreach (float d in farther) Assert.Less(d, at + 50, $"{seed} {boss}");
                }
            }
        }

        [Test]
        public void OneThatFightsAtOnceIsTimedFromTheAsking()
        {
            var world = Host().World;
            var player = world.AddPlayer("a", null);
            CollectionAssert.AreEquivalent(AtOnce, Tale.Hints.Where(h => h.FromAsking).Select(h => h.Boss));
            CollectionAssert.AreEquivalent(AtOnce, Tale.Hints.Where(h => ArenaOf(h).Wake != BossWake.Gimmick).Select(h => h.Boss));
            var hints = Tale.Hints.Single(h => h.Boss == "gate_twins");
            Assert.AreEqual(1, hints.StageOf(new BossClue { StuckTicks = 15 * 60 * World.TicksPerSecond - 1 }));
            Assert.AreEqual(2, hints.StageOf(new BossClue { StuckTicks = 15 * 60 * World.TicksPerSecond }));
            Assert.AreEqual(3, hints.StageOf(new BossClue { StuckTicks = 30 * 60 * World.TicksPerSecond }));

            Run(world, 2);
            Assert.IsFalse(player.Clues.ContainsKey(hints.Boss), "not asked for yet");
            world.RestoreJourney(player, hints.Step, false, null);
            world.RestoreClues(player, null);
            world.RestoreJourney(player, hints.Step, true, null);
            Run(world, 3);
            Assert.AreEqual(World.Ticks(3), player.Clues[hints.Boss].StuckTicks, World.TicksPerSecond, "in the village, and counted");

            // Found with no word heard, it is known.
            Assert.IsFalse(player.Clues[hints.Boss].Open);
            var boss = world.OpenLairOf(hints.Boss);
            player.Position = boss.Home;
            Run(world, 1);
            Assert.AreNotEqual(BossState.Dormant, boss.State);
            Assert.IsTrue(player.Clues[hints.Boss].Woken);
        }

        static List<string> Errors(System.Func<string, string> hints = null, System.Func<string, string> rules = null)
        {
            string Sheet(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + file));
            string Story(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Story/" + file));
            string h = Sheet(BossHintSheet.File), r = Sheet(BossHintSheet.RulesFile);
            return StorySheet.Parse(Story(StorySheet.PlacesFile), Story(StorySheet.CharactersFile), Story(StorySheet.StoryFile), Gear.Data, Bosses.Staged, hints?.Invoke(h) ?? h, rules?.Invoke(r) ?? r, questsCsv: Story(QuestSheet.File)).Errors.ToList();
        }

        [Test]
        public void TheSheetsRefuseWhatDoesNotFitTheWaking()
        {
            void Wrong(List<string> errors, string says) => Assert.IsTrue(errors.Any(e => e.Contains(says)), $"'{says}': {string.Join(" / ", errors)}");
            Assert.IsEmpty(Errors());
            string Without(string sheet, string start) => string.Join("\n", sheet.Split('\n').Where(l => !l.StartsWith(start)));
            Wrong(Errors(h => Without(h, "crystal_queen,see2")), "crystal_queen");
            Wrong(Errors(h => h.TrimEnd() + "\ngate_twins,see,,문 둘,,\n"), "gate_twins");
            Wrong(Errors(rules: r => Without(r, "red_dragon")), "red_dragon");
            Wrong(Errors(rules: r => Without(r, "red_dragon,3")), "from");
            Wrong(Errors(rules: r => r.Replace("red_dragon,2,15,ask", "red_dragon,2,15,noon")), "from");
        }

        [Test]
        public void TheSecondStepIsSeenOnceTheFirstIsDone()
        {
            var queen = Tale.Hints.Single(h => h.Boss == "crystal_queen");
            Assert.AreEqual("잠잠한 수정 첨탑 넷", queen.SeenWith(0, 0, 4));
            Assert.AreEqual("소리 내는 수정 첨탑 1/4", queen.SeenWith(0, 1, 4));
            Assert.AreEqual("수정벽에서 드러난 알 셋", queen.SeenWith(1, 0, 3));
            Assert.AreEqual("깨진 알 2/3", queen.SeenWith(1, 2, 3));
            Assert.AreEqual("", queen.SeenWith(2, 0, 0));
        }
    }
}

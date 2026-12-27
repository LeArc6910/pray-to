using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The side quests (quests.csv, Docs/Story.md 곁이야기, Docs/StoryReview.md 3절, 2026-12-27): favours people ask, apart
    // from the main story and from each other, as many of a person as the sheet gives them. Everything about them is kept
    // by name (the quest's and the stage's), never by row, so rows may be added anywhere without moving an old save.

    // Which of a chapter's five places the quest fills (사람, 세계, 모험, 싸움, 생활): two to each.
    public enum QuestSlot : byte { Person, World, Venture, Fight, Life }

    public enum QuestGoal : byte
    {
        // Done on talking (or on answering, where the stage asks).
        None,
        // Arrive at a place.
        Reach,
        // Fell a boss (once is enough, before or after).
        Boss,
        // Bring things to whoever gives the stage, who takes them.
        Have,
        // Look closely at a spot in a place.
        Look,
        // Fell bands of elites, counted from the moment it is taken.
        Elite,
        // Rest at camps or pray at shrines, counted the same way.
        Poi,
        // Anything the guide can tell (goals.csv conditions): a rune set, a crop planted, a friend made.
        Do,
    }

    // Where a player is in one quest (Player.Quests, WorldClient.Quests), by the quest's id.
    public sealed class QuestState
    {
        // The stage they are at, by its id; "" once the quest is done.
        public string Stage { get; internal set; } = "";
        public bool Taken { get; internal set; }
        // How many of what the stage counts, since it was taken.
        public int Count { get; internal set; }
        public bool Done { get; internal set; }
        // The stages behind them in the order they went, each with the answer given there (from 1; 0 where it asked nothing).
        public List<(string Stage, int Answer)> Passed { get; } = new List<(string Stage, int Answer)>();
        // The player's QuestVersion when it last changed, for sending only what did.
        internal int Version;

        internal static void Write(System.IO.BinaryWriter w, IReadOnlyCollection<(string Quest, QuestState State)> quests)
        {
            w.Write((ushort)quests.Count);
            foreach (var (id, state) in quests)
            {
                w.Write(id);
                w.Write(state.Stage);
                w.Write((byte)((state.Taken ? 1 : 0) | (state.Done ? 2 : 0)));
                w.Write((ushort)Math.Min(state.Count, ushort.MaxValue));
                w.Write((ushort)state.Passed.Count);
                foreach (var (stage, answer) in state.Passed)
                {
                    w.Write(stage);
                    w.Write((byte)answer);
                }
            }
        }

        internal static List<(string Quest, QuestState State)> Read(System.IO.BinaryReader r)
        {
            var quests = new List<(string, QuestState)>();
            for (int n = r.ReadUInt16(); n > 0; n--)
            {
                string id = r.ReadString();
                var state = new QuestState { Stage = r.ReadString() };
                byte flags = r.ReadByte();
                state.Taken = (flags & 1) != 0;
                state.Done = (flags & 2) != 0;
                state.Count = r.ReadUInt16();
                for (int passed = r.ReadUInt16(); passed > 0; passed--) state.Passed.Add((r.ReadString(), r.ReadByte()));
                quests.Add((id, state));
            }
            return quests;
        }
    }

    // An answer to a stage that asks: the stage it leads to (index in the quest, or its count for the end).
    public sealed class QuestChoice
    {
        internal QuestChoice(string text, int next, StoryWhen when, string reason)
        {
            Text = text;
            Next = next;
            When = when;
            Reason = reason;
        }

        public string Text { get; }
        public int Next { get; }
        public StoryWhen When { get; }
        public string Reason { get; }
        public bool OpenTo(StoryPast past) => When == null || When.Holds(past);
    }

    // A small thing that a quest leaves standing: only drawn, so it is in nobody's way and nobody can take it.
    public sealed class QuestKeepsake
    {
        public TileType What { get; internal set; }
        public PlaceDefinition Place { get; internal set; }
        public (int X, int Y) Spot { get; internal set; }
        public TileType? Beside { get; internal set; }
        public int BesideNth { get; internal set; } = 1;
        // How many the quests before leave at the same spot: each has its own tile there, whichever of them are done.
        public int After { get; internal set; }
    }

    // One row of the sheet: who to talk to, what they say, and what to do then.
    public sealed class QuestStage
    {
        public QuestDefinition Quest { get; internal set; }
        // Its place in the quest.
        public int Index { get; internal set; }
        public string Id { get; internal set; }
        public CharacterDefinition Who { get; internal set; }
        public IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> Lines { get; internal set; }
        public QuestGoal Goal { get; internal set; }
        // The place to reach, or the one with the spot to look at, Spot being that many tiles right and up of its middle.
        public PlaceDefinition Place { get; internal set; }
        public (int X, int Y) Spot { get; internal set; }
        // The kind of thing the spot is beside, for a look at the well of a town laid out anew in every world; the first
        // or a later one, counted from the middle out. None when the sheet gives a tile instead.
        public TileType? Beside { get; internal set; }
        public int BesideNth { get; internal set; } = 1;
        // What stands in a place from when this stage is done, seen by those who did it (leaves), or null.
        public QuestKeepsake Leaves { get; internal set; }
        public string Boss { get; internal set; }
        public MaterialDefinition Material { get; internal set; }
        public ConsumableDefinition Consumable { get; internal set; }
        public int Count { get; internal set; }
        // Where the elites must fall, or null for anywhere.
        public Biome? Biome { get; internal set; }
        // "camp" or "shrine".
        public string PoiKind { get; internal set; } = "";
        public GoalCondition Condition { get; internal set; }
        // The parts of the day it can be done in; empty for any.
        public IReadOnlyList<DayPhase> Times { get; internal set; } = Array.Empty<DayPhase>();
        // What to do in the sheet's words, or "" for the common ones (the screen makes them from the goal).
        public string Todo { get; internal set; } = "";
        // What is read once the spot is looked at; a line with no speaker is what the player sees.
        public IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> Found { get; internal set; } =
            Array.Empty<(CharacterDefinition, string, StoryWhen)>();
        // What is said on taking what was brought, or "" for the person's own words (CharacterDefinition.Thanks).
        public string Thanks { get; internal set; } = "";
        public IReadOnlyList<GoalReward> Rewards { get; internal set; } = Array.Empty<GoalReward>();
        public string Hint { get; internal set; } = "";
        public string Rumor { get; internal set; } = "";
        public IReadOnlyList<QuestChoice> Choices { get; internal set; } = Array.Empty<QuestChoice>();
        // The stage after it (index in the quest, or its count for the end).
        public int Next { get; internal set; }
        // The stage had in its place while its person is nowhere in the world (gone: Kyle asleep by the door, 54=3), so that
        // one begun can still be finished; or null.
        public QuestStage Gone { get; internal set; }
        // Whether it is had in place of others' (their Gone).
        public bool StandsIn { get; internal set; }

        public string RewardText => string.Join(" · ", Rewards.Select(r => r.Text));
        // Whether it is counted as it is done.
        public bool Counts => Goal == QuestGoal.Elite || Goal == QuestGoal.Poi;
        // Whether talking to its person is what finishes it.
        public bool ByTalk => Goal == QuestGoal.None || Goal == QuestGoal.Have;
        // Where it leads one who gave these answers: where its person is by then while they are to be talked to or brought
        // something, else the place it names; null when it can be done anywhere. As StoryStep.LeadsTo.
        public PlaceDefinition LeadsTo(bool taken, IReadOnlyDictionary<int, int> choices) =>
            taken && !ByTalk ? Place : Who.As(choices).Place;

        // How to do it once taken, by the player's own setting: told as hearsay, or outright. The hearsay is how its person
        // was seen where they asked for it ("Lu at the hut..."), so once they live elsewhere and it is asked no more, the plain way.
        // {place} in it is the name of where its person is by now.
        public string HintFor(bool rumors, StoryPast past)
        {
            var place = Who.As(past.Choices).Place;
            bool gone = place != Who.Place && Quest.Opens != null && !Quest.Opens.Holds(past);
            return (rumors && Rumor.Length > 0 && !gone ? Rumor : Hint).Replace("{place}", place.Name);
        }

        // Nothing is said for it: it is taken the moment the stage before is done.
        public bool Silent => Lines.Count == 0;
        // Whether its person speaks of it at that time: one that is only a talk waits for its time (밤에 찾아가기).
        public bool OfferedAt(long clock) => Goal != QuestGoal.None || InTime(clock);
        public bool InTime(long clock) => Times.Count == 0 || Times.Contains(Calendar.Phase(clock));
        // "밤", "저녁·밤", or "" for any time.
        public string TimeText => string.Join("·", Times.Select(Calendar.PhaseName));

        public IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> LinesFor(StoryPast past) =>
            Lines.Where(l => l.When == null || l.When.Holds(past)).ToList();
        public IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> FoundFor(StoryPast past) =>
            Found.Where(l => l.When == null || l.When.Holds(past)).ToList();
    }

    public sealed class QuestDefinition
    {
        public int Index { get; internal set; }
        public string Id { get; internal set; }
        // As story.csv writes it ("4장 · 가라앉은 왕관").
        public string Chapter { get; internal set; }
        public QuestSlot Slot { get; internal set; }
        public string Name { get; internal set; }
        // What must be behind the player before anyone asks it, or null for from the start.
        public StoryWhen Opens { get; internal set; }
        public IReadOnlyList<QuestStage> Stages { get; internal set; }

        public QuestStage Stage(string id) => Stages.FirstOrDefault(s => s.Id == id);
        public QuestStage Stage(int index) => index >= 0 && index < Stages.Count ? Stages[index] : null;

        // The stage a player with that state is at: the one it names, or, when the sheet has it no more, the one after the
        // last they passed that is still there, else the first. Null once done.
        public QuestStage At(QuestState state)
        {
            if (state == null) return Stages[0];
            if (state.Done) return null;
            if (Stage(state.Stage) is QuestStage at) return at;
            for (int i = state.Passed.Count - 1; i >= 0; i--)
            {
                if (!(Stage(state.Passed[i].Stage) is QuestStage last)) continue;
                int answer = state.Passed[i].Answer;
                return Stage(answer > 0 && answer <= last.Choices.Count ? last.Choices[answer - 1].Next : last.Next) ?? last;
            }
            return Stages[0];
        }
    }

    // A quest a player has or could have now: its stage and whether that is taken.
    public readonly struct QuestNow
    {
        public QuestNow(QuestStage stage, bool taken, int count)
        {
            Stage = stage;
            Taken = taken;
            Count = count;
        }

        public QuestStage Stage { get; }
        public QuestDefinition Quest => Stage.Quest;
        public bool Taken { get; }
        public int Count { get; }
    }

    // What host and client both work out about the quests.
    public static class Quests
    {
        // How near the spot to look at it.
        public const float LookReach = 1.6f;

        // The quest as the player has it, or null when it is done or not open to them. One begun stays open.
        public static QuestNow? NowOf(QuestDefinition quest, IReadOnlyDictionary<string, QuestState> states, StoryPast past)
        {
            if (quest == null) return null;
            QuestState state = null;
            states?.TryGetValue(quest.Id, out state);
            if (state == null && quest.Opens != null && !quest.Opens.Holds(past)) return null;
            var stage = quest.At(state);
            if (stage == null) return null;
            // What was taken or counted belongs to the stage it was saved with.
            bool same = state != null && state.Stage == stage.Id;
            bool taken = stage.Silent || same && state.Taken;
            // One begun whose person is gone from the world goes on with whoever speaks for them. Only read, never saved, so
            // an old save is let on as well, and the stage is theirs again if the person comes back (the ending told anew).
            if (state != null && stage.Gone != null && (!taken || stage.ByTalk) && stage.Who.As(past.Choices).Hidden) return new QuestNow(stage.Gone, false, 0);
            return new QuestNow(stage, taken, same ? state.Count : 0);
        }

        // Every quest the player has or could have, in sheet order.
        public static List<QuestNow> Current(StoryData story, IReadOnlyDictionary<string, QuestState> states, StoryPast past)
        {
            var now = new List<QuestNow>();
            foreach (var quest in story?.Quests ?? Array.Empty<QuestDefinition>())
                if (NowOf(quest, states, past) is QuestNow one) now.Add(one);
            return now;
        }

        // Where the stage's spot is: the tile the sheet names, or the nearest one there is room to stand on (a house or a
        // player's wall may be there). The same on host and client, whose maps are.
        public static Vec2 SpotOf(TileMap map, PlaceSite site, QuestStage stage) => SpotOf(map, site, stage.Spot, stage.Beside, stage.BesideNth);
        public static Vec2 SpotOf(TileMap map, PlaceSite site, QuestKeepsake left) => SpotOf(map, site, left.Spot, left.Beside, left.BesideNth, true, left.After);

        static Vec2 SpotOf(TileMap map, PlaceSite site, (int X, int Y) spot, TileType? beside, int nth, bool bare = false, int after = 0)
        {
            var (x, y) = beside is TileType what ? ThingOf(map, site, what, nth) : (site.X + spot.X, site.Y + spot.Y);
            // What is left is also kept from behind anything: a stall or a tree a tile or two before it would hide half of it.
            // In a corner with no such room it stands where it can.
            for (int clear = bare ? 2 : 0; clear >= 0; clear--)
            {
                int skip = after;
                for (int ring = 0; ring <= (clear > 0 ? Math.Min(LeftReach, site.Radius) : site.Radius); ring++)
                    for (int dy = -ring; dy <= ring; dy++)
                        for (int dx = -ring; dx <= ring; dx++)
                        {
                            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring) continue;
                            int cx = x + dx, cy = y + dy;
                            if (!map.InBounds(cx, cy) || map.IsSolid(cx, cy) || map[cx, cy] == TileType.Water || map[cx, cy] == TileType.Lava) continue;
                            // What is left stands where nothing else is drawn, a flowerbed or a doorway included, and no one of the
                            // story stands before it.
                            if (bare && (Drawn(map, cx, cy) || site.People.Any(p => TileMap.Cell(p.At.X) == cx && TileMap.Cell(p.At.Y) == cy))) continue;
                            if (clear >= 1 && Drawn(map, cx, cy - 1) || clear >= 2 && Drawn(map, cx, cy - 2)) continue;
                            if (skip-- == 0) return TileMap.Center(cx, cy);
                        }
            }
            return TileMap.Center(x, y);
        }

        // How far from the thing it is left beside a clear tile is looked for.
        const int LeftReach = 3;

        // Whether something stands on the tile that would be drawn over what is behind it.
        static bool Drawn(TileMap map, int x, int y) => map.InBounds(x, y) && (map.IsSolid(x, y) || Structures.IsDecor(map[x, y]) || TileMap.IsDoor(map[x, y]));

        // Asked every frame while a quest sends there, and the search is over the whole town.
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TileMap, Dictionary<(int, int, TileType, int), (int X, int Y)>> Found =
            new System.Runtime.CompilerServices.ConditionalWeakTable<TileMap, Dictionary<(int, int, TileType, int), (int X, int Y)>>();

        // Where the place's nth thing of the kind from the middle stands; the last there is when there are fewer, and the
        // middle itself when there are none (a world made before the towns were laid out this way).
        static (int X, int Y) ThingOf(TileMap map, PlaceSite site, TileType what, int nth)
        {
            var known = Found.GetOrCreateValue(map);
            var key = (site.X, site.Y, what, nth);
            lock (known)
            {
                if (known.TryGetValue(key, out var at) && (map[at.X, at.Y] == what || at == (site.X, site.Y))) return at;
                var all = new List<(int Far, int X, int Y)>();
                for (int dy = -site.Radius; dy <= site.Radius; dy++)
                    for (int dx = -site.Radius; dx <= site.Radius; dx++)
                        if (dx * dx + dy * dy <= site.Radius * site.Radius && map.InBounds(site.X + dx, site.Y + dy) && map[site.X + dx, site.Y + dy] == what)
                            all.Add((dx * dx + dy * dy, site.X + dx, site.Y + dy));
                all.Sort();
                at = all.Count == 0 ? (site.X, site.Y) : (all[Math.Min(nth, all.Count) - 1].X, all[Math.Min(nth, all.Count) - 1].Y);
                return known[key] = at;
            }
        }

        // What the quests done so far have left standing.
        public static IEnumerable<QuestKeepsake> Left(StoryData story, IReadOnlyDictionary<string, QuestState> states)
        {
            if (story == null || states == null || states.Count == 0) yield break;
            foreach (var quest in story.Quests)
            {
                if (!states.TryGetValue(quest.Id, out var state)) continue;
                foreach (var stage in quest.Stages)
                    if (stage.Leaves != null && state.Passed.Exists(p => p.Stage == stage.Id)) yield return stage.Leaves;
            }
        }
    }

    // Reads Assets/_Project/Data/Story/quests.csv (columns in Docs/Story.md 곁이야기).
    public static class QuestSheet
    {
        // Tiles to the right and up from a place's middle; less than none is to the left and down.
        static int Offset(string raw, string label) => raw.StartsWith("-", StringComparison.Ordinal) ? -SheetValues.ParseNumber(raw.Substring(1), label) : SheetValues.ParseNumber(raw, label);

        public const string File = "quests.csv";
        // How long a quest's name may be, to stay on one line of the talk's buttons and the goal list.
        public const int MaxName = 16;
        public const int MaxChoices = 4;
        // An answer goes to the host with its quest in one number (World.ChooseInQuest).
        public const int ChoiceStep = 16;
        public static readonly string[] Slots = { "person", "world", "venture", "fight", "life" };
        public static readonly string[] SlotNames = { "사람", "세계", "모험", "싸움", "생활" };
        // The things to find that can be used again and again, so counting them can never run out.
        static readonly string[] CountedPois = { "camp", "shrine" };

        internal static IReadOnlyList<QuestDefinition> Parse(string csv, StoryData story, LootData loot, BossData bosses, List<string> errors)
        {
            var quests = new List<QuestDefinition>();
            if (string.IsNullOrWhiteSpace(csv)) return quests;
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("quest", "stage", "chapter", "slot", "name", "who", "opens", "lines", "goal", "reward");
            if (missing.Count > 0)
            {
                errors.Add($"{File}: 열이 없습니다: {string.Join(", ", missing)}");
                return quests;
            }
            var stages = new Dictionary<QuestDefinition, List<QuestStage>>();
            var links = new List<(QuestStage Stage, string Choices, string Next, string Gone, int Line)>();
            foreach (var row in table.Rows)
            {
                try
                {
                    string id = row["quest"];
                    if (!Named(id)) throw new FormatException($"quest '{id}'는 영문 소문자·숫자·_로 적습니다.");
                    var quest = quests.Count > 0 && quests[quests.Count - 1].Id == id ? quests[quests.Count - 1] : null;
                    if (quest == null)
                    {
                        if (quests.Any(q => q.Id == id)) throw new FormatException($"quest '{id}'의 줄은 이어서 적습니다.");
                        quest = Head(row, id, quests.Count, story);
                        quests.Add(quest);
                        stages[quest] = new List<QuestStage>();
                        quest.Stages = stages[quest];
                    }
                    else if (row["chapter"].Length + row["slot"].Length + row["name"].Length + row["opens"].Length > 0)
                        throw new FormatException("chapter, slot, name, opens는 곁이야기의 첫 줄에만 적습니다.");
                    var stage = Stage(row, quest, stages[quest], story, loot, bosses);
                    stage.Index = stages[quest].Count;
                    stages[quest].Add(stage);
                    links.Add((stage, row["choices"], row["next"], row["gone"], row.Line));
                }
                catch (FormatException e)
                {
                    errors.Add($"{File} {row.Line}줄: {e.Message}");
                }
            }
            quests.RemoveAll(q => q.Stages.Count == 0);
            for (int i = 0; i < quests.Count; i++) quests[i].Index = i;
            // The answers of one quest leave theirs on the same tile, only one of them being taken.
            foreach (var quest in quests)
                foreach (var left in quest.Stages.Where(s => s.Leaves != null).Select(s => s.Leaves))
                    left.After = quests.Take(quest.Index).Count(q => q.Stages.Any(s => s.Leaves is QuestKeepsake other
                        && other.Place == left.Place && other.Spot == left.Spot && other.Beside == left.Beside && other.BesideNth == left.BesideNth));
            foreach (var (stage, choices, next, gone, line) in links)
            {
                try
                {
                    Link(stage, choices, next);
                    StandIn(stage, gone);
                }
                catch (FormatException e)
                {
                    errors.Add($"{File} {line}줄: {e.Message}");
                }
            }
            foreach (var quest in quests)
            {
                if (Lost(quest) is string lost) errors.Add($"{File} '{quest.Id}': {lost}");
                foreach (var when in Conditions(quest))
                {
                    if (StorySheet.Wrong(when, story.Steps, bosses) is string wrong) errors.Add($"{File} '{quest.Id}': {wrong}");
                    if (Wrong(when, quests) is string other) errors.Add($"{File} '{quest.Id}': {other}");
                }
            }
            return quests;
        }

        static bool Named(string id) => id.Length > 0 && id.All(c => c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_');

        // The quest's own columns, on its first row.
        static QuestDefinition Head(CsvRow row, string id, int index, StoryData story)
        {
            string chapter = row["chapter"];
            if (story.Steps.All(s => s.Chapter != chapter)) throw new FormatException($"chapter '{chapter}'는 {StorySheet.StoryFile}에 있는 장 이름 그대로 적습니다.");
            int slot = Array.IndexOf(Slots, row["slot"]);
            if (slot < 0) throw new FormatException($"slot '{row["slot"]}'은 {string.Join(", ", Slots)} 가운데 하나여야 합니다.");
            string name = row["name"];
            if (name.Length == 0 || name.Length > MaxName) throw new FormatException($"name은 1~{MaxName}자로 적습니다(버튼과 목록 한 줄).");
            return new QuestDefinition
            {
                Index = index,
                Id = id,
                Chapter = chapter,
                Slot = (QuestSlot)slot,
                Name = name,
                Opens = row["opens"].Length == 0 ? null : StoryWhen.Parse(row["opens"]),
            };
        }

        static QuestStage Stage(CsvRow row, QuestDefinition quest, List<QuestStage> before, StoryData story, LootData loot, BossData bosses)
        {
            string id = row["stage"];
            if (!Named(id) || id == "end") throw new FormatException($"stage '{id}'는 end가 아닌 영문 소문자·숫자·_로 적습니다.");
            if (before.Any(s => s.Id == id)) throw new FormatException($"stage '{id}'가 두 번 있습니다.");
            var who = story.Characters.FirstOrDefault(c => c.Id == row["who"]) ?? throw new FormatException($"who '{row["who"]}'가 {StorySheet.CharactersFile}에 없습니다.");
            var everyone = story.Characters.Concat(story.Voices).ToList();
            var stage = new QuestStage { Quest = quest, Id = id, Who = who };
            stage.Lines = row["lines"].Length == 0 ? Array.Empty<(CharacterDefinition, string, StoryWhen)>() : (IReadOnlyList<(CharacterDefinition, string, StoryWhen)>)StorySheet.Said(row["lines"], who, everyone);
            if (stage.Silent && (before.Count == 0 || row["goal"].Length == 0)) throw new FormatException("lines는 앞줄에서 바로 이어지는, goal이 있는 줄에서만 비웁니다.");
            if (!stage.Silent && stage.Lines.All(l => l.When != null)) throw new FormatException("lines에 조건 없는 말을 하나 이상 적어야 합니다.");
            Goal(stage, row["goal"], story, loot, bosses);
            stage.Todo = row["todo"];
            if (stage.Todo.Length == 0 && (stage.Goal == QuestGoal.Look || stage.Goal == QuestGoal.Do)) throw new FormatException("look과 do 목표에는 할 일(todo)을 적어야 합니다.");
            var times = new List<DayPhase>();
            foreach (string time in row["time"].Split('|').Select(t => t.Trim()).Where(t => t.Length > 0))
            {
                if (!Enum.TryParse<DayPhase>(time, true, out var phase) || int.TryParse(time, out _)) throw new FormatException($"time '{time}'은 morning, day, evening, night 가운데서 적습니다.");
                times.Add(phase);
            }
            if (times.Count > 0 && (stage.Goal == QuestGoal.Boss || stage.Goal == QuestGoal.Have || stage.Goal == QuestGoal.Do)) throw new FormatException("time은 말하기, reach, look, elite, poi에만 적습니다.");
            stage.Times = times;
            if (row["found"].Length > 0)
            {
                if (stage.Goal != QuestGoal.Look) throw new FormatException("found는 look 목표에만 적습니다.");
                stage.Found = StorySheet.Said(row["found"], null, everyone);
                if (stage.Found.All(l => l.When != null)) throw new FormatException("found에 조건 없는 글을 하나 이상 적어야 합니다.");
            }
            else if (stage.Goal == QuestGoal.Look) throw new FormatException("look 목표에는 살펴본 글(found)을 적어야 합니다.");
            stage.Thanks = row["thanks"];
            if (stage.Thanks.Length > 0 && stage.Goal != QuestGoal.Have) throw new FormatException("thanks는 have 목표에만 적습니다.");
            StoryMood.Check(stage.Thanks);
            if (row["reward"].Length > 0 && loot != null) stage.Rewards = row["reward"].Split('|').Select(part => GuideSheet.Reward(part.Trim(), loot)).ToList();
            stage.Leaves = Leaves(row["leaves"], story);
            stage.Hint = row["hint"];
            stage.Rumor = row["rumor"].Length > 0 ? row["rumor"] : stage.Hint;
            if (row["choices"].Length > 0 && stage.Goal != QuestGoal.None) throw new FormatException("choices는 goal이 빈 줄(말만 하는 줄)에만 적습니다.");
            return stage;
        }

        // <place>[:<right>:<up>] or <place>:<kind of tile>[:<which, from the middle out>], from the part given.
        static (PlaceDefinition Place, (int X, int Y) Spot, TileType? Beside, int Nth) Spot(string[] parts, int from, string column, StoryData story)
        {
            var place = story.Place(parts[from]) ?? throw new FormatException($"{column}의 장소 '{parts[from]}'가 {StorySheet.PlacesFile}에 없습니다.");
            if (parts.Length == from + 1) return (place, (0, 0), null, 1);
            if (char.IsLetter(parts[from + 1][0]))
                return (place, (0, 0), SheetValues.ParseEnum<TileType>(parts[from + 1], $"{column}의 칸 종류"), parts.Length == from + 3 ? Number(parts[from + 2]) : 1);
            if (parts.Length != from + 3) throw new FormatException($"{column}의 자리는 <오른쪽>:<위>나 <칸 종류>[:<몇째>]로 적습니다.");
            var spot = (X: Offset(parts[from + 1], $"{column}의 오른쪽 칸"), Y: Offset(parts[from + 2], $"{column}의 위쪽 칸"));
            int far = place.Radius - 1;
            if (spot.X * spot.X + spot.Y * spot.Y > far * far) throw new FormatException($"{column}의 자리는 '{parts[from]}'의 한가운데에서 {far}칸 안이어야 합니다.");
            return (place, spot, null, 1);
        }

        // leaves: <kind of tile>:<a spot as in look>. One tile big and standing by itself.
        static QuestKeepsake Leaves(string text, StoryData story)
        {
            if (text.Length == 0) return null;
            string[] parts = text.Split(':');
            if (parts.Length < 2 || parts.Length > 4) throw new FormatException($"leaves '{text}'는 <칸 종류>:<장소>[:<자리>]로 적습니다.");
            var what = SheetValues.ParseEnum<TileType>(parts[0], "leaves의 칸 종류");
            if (!Structures.IsDecor(what) || Structures.Footprint(what) != (1, 1)) throw new FormatException($"leaves의 '{parts[0]}'는 한 칸짜리 꾸밈이 아닙니다.");
            var (place, spot, beside, nth) = Spot(parts, 1, "leaves", story);
            return new QuestKeepsake { What = what, Place = place, Spot = spot, Beside = beside, BesideNth = nth };
        }

        // "" (talk), reach:<place>, boss:<id>, have:<id>:<n>, look:<place>[:<right>:<up>] or look:<place>:<kind of tile>[:<which>], elite:<n>[:<biome>],
        // poi:<camp|shrine>[:<n>] or do:<a condition of goals.csv>.
        static void Goal(QuestStage stage, string text, StoryData story, LootData loot, BossData bosses)
        {
            string[] parts = text.Split(':');
            switch (parts[0])
            {
                case "look" when parts.Length >= 2 && parts.Length <= 4:
                    stage.Goal = QuestGoal.Look;
                    (stage.Place, stage.Spot, stage.Beside, stage.BesideNth) = Spot(parts, 1, "look", story);
                    return;
                case "elite" when parts.Length == 2 || parts.Length == 3:
                    stage.Goal = QuestGoal.Elite;
                    stage.Count = Number(parts[1]);
                    if (parts.Length == 3) stage.Biome = SheetValues.ParseEnum<Biome>(parts[2], "생물군계");
                    return;
                case "poi" when parts.Length == 2 || parts.Length == 3:
                    if (Array.IndexOf(CountedPois, parts[1]) < 0) throw new FormatException($"goal '{text}'의 poi는 {string.Join(", ", CountedPois)}만 셉니다. 한 번만 열리는 것은 do:poi:<종류>로 적습니다.");
                    stage.Goal = QuestGoal.Poi;
                    stage.PoiKind = parts[1];
                    stage.Count = parts.Length == 3 ? Number(parts[2]) : 1;
                    return;
                case "do" when parts.Length > 1:
                    stage.Goal = QuestGoal.Do;
                    if (loot != null) stage.Condition = GuideSheet.Condition(text.Substring(3), loot);
                    return;
                case "":
                case "reach":
                case "boss":
                case "have":
                    var (goal, place, boss, material, consumable, count) = StorySheet.Goal(text, story.Places, loot, bosses);
                    stage.Goal = goal switch { StoryGoal.Reach => QuestGoal.Reach, StoryGoal.Boss => QuestGoal.Boss, StoryGoal.Have => QuestGoal.Have, _ => QuestGoal.None };
                    stage.Place = place;
                    stage.Boss = boss;
                    stage.Material = material;
                    stage.Consumable = consumable;
                    stage.Count = count;
                    return;
            }
            throw new FormatException($"goal '{text}'는 비우거나 reach:<장소>, boss:<보스>, have:<id>:<개수>, look:<장소>[:<오른쪽>:<위>] 또는 look:<장소>:<칸 종류>[:<몇째>], elite:<무리 수>[:<생물군계>], poi:<camp|shrine>[:<개수>], do:<goals.csv의 조건>으로 적습니다.");
        }

        static int Number(string text)
        {
            int count = SheetValues.ParseNumber(text, "개수");
            if (count < 1 || count > 99) throw new FormatException("개수는 1~99여야 합니다.");
            return count;
        }

        static void Link(QuestStage stage, string choices, string next)
        {
            int To(string id, string what)
            {
                if (id == "end") return stage.Quest.Stages.Count;
                return stage.Quest.Stage(id)?.Index ?? throw new FormatException($"{what} '{id}'는 이 곁이야기의 stage이거나 end여야 합니다.");
            }
            stage.Next = next.Length == 0 ? stage.Index + 1 : To(next, "next");
            var answers = new List<QuestChoice>();
            foreach (string part in StorySheet.Answers(choices).Select(c => c.Trim()).Where(c => c.Length > 0))
            {
                var (words, to, when, reason) = StorySheet.Answer(part);
                answers.Add(new QuestChoice(words, To(to, "choices의 stage"), when, reason));
            }
            if (answers.Count == 1 || answers.Count > MaxChoices) throw new FormatException($"choices는 2~{MaxChoices}개 적습니다.");
            if (answers.Count > 0 && next.Length > 0) throw new FormatException("choices가 있는 줄의 next는 비웁니다.");
            if (answers.Count > 0 && answers.All(a => a.When != null)) throw new FormatException("choices에 조건 없는 답을 하나 이상 적어야 합니다.");
            stage.Choices = answers;
        }

        // gone: a stage of the quest that is only a talk, with someone else.
        static void StandIn(QuestStage stage, string gone)
        {
            if (gone.Length == 0) return;
            var other = stage.Quest.Stage(gone) ?? throw new FormatException($"gone '{gone}'는 이 곁이야기의 stage여야 합니다.");
            if (other.Who == stage.Who || other.Goal != QuestGoal.None || other.Times.Count > 0) throw new FormatException($"gone '{gone}'는 다른 사람과 말만 하는 줄(goal과 time이 빈 줄)이어야 합니다.");
            stage.Gone = other;
            other.StandsIn = true;
        }

        static IEnumerable<int> Ways(QuestStage stage)
        {
            var ways = stage.Choices.Count > 0 ? stage.Choices.Select(c => c.Next) : new[] { stage.Next };
            return stage.Gone != null ? ways.Append(stage.Gone.Index) : ways;
        }

        // A stage nobody comes to, or one from which the end is never reached; or null.
        static string Lost(QuestDefinition quest)
        {
            int end = quest.Stages.Count;
            bool[] From(int start)
            {
                var seen = new bool[end + 1];
                var way = new Stack<int>();
                way.Push(start);
                while (way.Count > 0)
                {
                    int at = way.Pop();
                    if (seen[at]) continue;
                    seen[at] = true;
                    if (at < end) foreach (int next in Ways(quest.Stages[at])) way.Push(next);
                }
                return seen;
            }
            var begun = From(0);
            foreach (var stage in quest.Stages)
            {
                if (!begun[stage.Index]) return $"stage '{stage.Id}'로 가는 줄이 없습니다.";
                if (!From(stage.Index)[end]) return $"stage '{stage.Id}'에서 end에 닿지 않습니다.";
            }
            return null;
        }

        static IEnumerable<StoryWhen> Conditions(QuestDefinition quest) =>
            quest.Stages.SelectMany(s => s.Lines.Concat(s.Found).Select(l => l.When).Concat(s.Choices.Select(c => c.When))).Append(quest.Opens).Where(w => w != null);

        // What is wrong with a condition's quest terms (?quest:<id>, ?quest:<id>/<stage>, ?quest:<id>/<stage>=<answer>), or null.
        internal static string Wrong(StoryWhen when, IReadOnlyList<QuestDefinition> quests)
        {
            if (when == null) return null;
            foreach (var term in when.Terms)
            {
                if (term.Quest == null) continue;
                var quest = quests.FirstOrDefault(q => q.Id == term.Quest);
                if (quest == null) return $"조건 '{when.Text}'의 곁이야기 '{term.Quest}'가 {File}에 없습니다.";
                if (term.Stage.Length == 0) continue;
                var stage = quest.Stage(term.Stage);
                if (stage == null) return $"조건 '{when.Text}'의 stage '{term.Stage}'가 곁이야기 '{term.Quest}'에 없습니다.";
                if (term.Choice >= stage.Choices.Count) return $"조건 '{when.Text}'의 답은 1~{stage.Choices.Count}이어야 합니다.";
            }
            return null;
        }

        // The conditions of the other story sheets that name a quest, looked at once the quests are read.
        internal static void Check(StoryData story, List<string> errors)
        {
            void Look(string file, string what, StoryWhen when)
            {
                if (Wrong(when, story.Quests) is string wrong) errors.Add($"{file} '{what}': {wrong}");
            }
            foreach (var character in story.EveryLook)
            {
                Look(StorySheet.CharactersFile, character.Id, character.When);
                foreach (var said in character.Lines) Look(StorySheet.CharactersFile, character.Id, said.When);
            }
            foreach (var step in story.Steps)
            {
                foreach (var said in step.Lines) Look(StorySheet.StoryFile, $"{step.Index + 1}", said.When);
                foreach (var choice in step.Choices) Look(StorySheet.StoryFile, $"{step.Index + 1}", choice.When);
            }
            foreach (var ask in story.Asks)
            {
                Look(StoryAskSheet.File, ask.Id, ask.When);
                foreach (var said in ask.Lines) Look(StoryAskSheet.File, ask.Id, said.When);
            }
        }
    }
}

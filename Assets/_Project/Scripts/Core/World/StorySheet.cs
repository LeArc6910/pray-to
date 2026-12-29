using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // A place people live (Docs/Story.md, 장소, 2026-11-10): carved into the caves when the world is made, round a
    // plaza of its floor, joined to an earlier place by a road, with a waypoint in the middle.
    public sealed class PlaceDefinition
    {
        internal PlaceDefinition(int index, string id, string name, string kind, int distance, int radius, string road, bool waypoint, TileType floor, string text,
            string style = "", int arenas = 0, int shops = 0, IReadOnlyList<string> links = null)
        {
            Links = links ?? new string[0];
            Arenas = arenas;
            Shops = shops;
            Style = style;
            Index = index;
            Id = id;
            Name = name;
            Kind = kind;
            Distance = distance;
            Radius = radius;
            Road = road;
            Waypoint = waypoint;
            Floor = floor;
            Text = text;
        }

        public int Index { get; }
        public string Id { get; }
        public string Name { get; }
        // What it is (village, kingdom, hut, nest), for the screen.
        public string Kind { get; }
        // Tiles from the spawn; 0 is round the spawn itself.
        public int Distance { get; }
        public int Radius { get; }
        // The place its road comes from (an earlier row), or "" for none.
        public string Road { get; }
        public bool Waypoint { get; }
        // What the plaza is laid with (Floor for bare cave floor).
        public TileType Floor { get; }
        // A line about it: under its name on arriving, and in the waypoint list.
        public string Text { get; }
        // How it is dressed (WorldGenerator.Decorate): village, kingdom, hut, nest, or "" for a bare plaza with lamps.
        public string Style { get; }
        // Whether a boss arena is carved beside it (places.csv arena, 2026-11-11), for a boss with this place.
        public bool Arena => Arenas > 0;
        // How many (yes is one; 2 carves a second, 2026-11-13, for a boss whose place is "<id>:2").
        public int Arenas { get; }
        // How many shop buildings stand round it (places.csv shops, 2026-11-11): small timber rooms with a door, where
        // the people who keep shop there stand behind their stalls (World.PlaceNpcs).
        public int Shops { get; }
        // The places a by-way runs to besides its road (places.csv links, 2026-11-22, Docs/WorldRework.md 길과 고리): a
        // narrow way with no lamps and a cracked wall half way, laid only in a world of rooms (generator version 2), so
        // the roads make rings. Each pair is written once, on either place's row.
        public IReadOnlyList<string> Links { get; }
    }

    // Someone in the story (Docs/Story.md, 인물): where they live, how they look, and what they say when it is not
    // their turn in the story.
    public sealed class CharacterDefinition
    {
        internal CharacterDefinition(int index, string id, string name, PlaceDefinition place, string look, string color, IReadOnlyList<(string Text, StoryWhen When)> lines,
            string walk = "wander", IReadOnlyList<(RumorKind Kind, string Text)> rumors = null, StoryWhen when = null, bool hidden = false, string spot = "", string thanks = "")
        {
            When = when;
            Hidden = hidden;
            Spot = spot;
            Rumors = rumors ?? Array.Empty<(RumorKind, string)>();
            Walk = walk;
            Index = index;
            Id = id;
            Name = name;
            Place = place;
            Look = look;
            Color = color;
            Lines = lines;
            Thanks = thanks;
        }

        public int Index { get; }
        public string Id { get; }
        public string Name { get; }
        public PlaceDefinition Place { get; }
        // Which drawing (queen, hero, elder, girl, demon, guard, villager); any other is a villager.
        public string Look { get; }
        public string Color { get; }
        // How they spend the day (characters.csv walk, 2026-11-11): "wander" round the plaza, "run" round it quicker
        // (children), or "stay" where they stand (PlaceSite.PersonAt).
        public string Walk { get; }
        // What they say when it is not their turn, each line maybe only after an answer (StoryWhen).
        public IReadOnlyList<(string Text, StoryWhen When)> Lines { get; }
        // What they say on taking what they asked to be brought (characters.csv thanks), or "" for the common words. A row
        // with a condition and none of its own keeps the person's.
        public string Thanks { get; internal set; }
        // What they tell of the things to find (characters.csv rumor, 묶음 4c): for each kind they speak of, a line with
        // {dir} and {biome} for the way and the biome (Rumors.Tell). None for one who tells no rumours.
        public IReadOnlyList<(RumorKind Kind, string Text)> Rumors { get; }

        // The same person once the story has gone some way (characters.csv when, EB7, Docs/Scenario.md 4.12): each row
        // with this one's id and a condition, in sheet order. Their place, name, look and lines are the row's own.
        public IReadOnlyList<CharacterDefinition> Others { get; internal set; } = Array.Empty<CharacterDefinition>();
        // The row's condition (null for the person's own row), and whether they are out of the world while it holds.
        public StoryWhen When { get; }
        public bool Hidden { get; }
        // Where in the place a row with a condition stands: "gate" by the town's gate under its wall, or "" on the plaza.
        public string Spot { get; }

        // The person as one who gave these answers meets them: the first row whose condition holds, or their own.
        public CharacterDefinition As(IReadOnlyDictionary<int, int> choices)
        {
            foreach (var other in Others)
                if (other.When.Holds(choices)) return other;
            return this;
        }

        // The day's line among those that hold for the answers given (none given: the lines without a condition).
        public string LineFor(int day, IReadOnlyDictionary<int, int> choices = null)
        {
            var lines = Lines.Where(l => l.When == null || l.When.Holds(choices)).ToList();
            return lines.Count == 0 ? "" : lines[Math.Max(0, day) % lines.Count].Text;
        }

        // The same with the conditions on what is behind the player too (past:, boss:).
        public string LineFor(int day, StoryPast past)
        {
            var lines = Lines.Where(l => l.When == null || l.When.Holds(past)).ToList();
            return lines.Count == 0 ? "" : lines[Math.Max(0, day) % lines.Count].Text;
        }
    }

    // A condition on a line (story.csv and characters.csv lines, 2026-11-11): "?9=1 ..." is said only to one who gave
    // the first answer where step 9 asked, "?9=0 ..." only to one who has not answered there yet. Terms join with "&"
    // (and) and ";" (or, looser than and), and "?!9=1" is not (EB7, Docs/Scenario.md 4.12). The same for a character's
    // row (characters.csv when) and an answer that is open only to some (StoryChoice).
    // What is said may also hang on what is behind the player (2026-12-26, Docs/StoryReview.md 2.5절): "?past:23" once
    // step 23 is done, "?boss:crown_wraith" once they have felled that boss. A row and an answer may not: the host
    // settles those by the answers alone.
    public sealed class StoryWhen
    {
        // One term: the step that asked (index), the answer (index, or -1 for not answered yet), and whether it is
        // turned round. Or, with Past, the step to be done; or, with Boss, the boss to be felled.
        internal readonly struct Term
        {
            public readonly int Step, Choice;
            public readonly bool Not, Past;
            public readonly string Boss;
            // Or the side quest that must be done or, with Stage, the stage of it to be passed (Choice the answer given
            // there, or -1 for any).
            public readonly string Quest, Stage;

            public Term(int step, int choice, bool not, bool past = false, string boss = null, string quest = null, string stage = "")
            {
                Quest = quest;
                Stage = stage;
                Step = step;
                Choice = choice;
                Not = not;
                Past = past;
                Boss = boss;
            }

            // Whether what the player chose alone settles it (the answers, and the quests: StoryAnswers carries both).
            public bool OfAnswers => !Past && Boss == null;

            public bool Holds(IReadOnlyDictionary<int, int> choices) =>
                Quest != null ? ((choices as StoryAnswers)?.Did(Quest, Stage, Choice) ?? false) != Not :
                (OfAnswers && (choices != null && choices.TryGetValue(Step, out int given) ? given == Choice : Choice < 0)) != Not;

            public bool Holds(StoryPast past) =>
                OfAnswers ? Holds(past?.Choices) : (past != null && (Past ? past.Passed(Step) : past.Felled(Boss))) != Not;
        }

        readonly IReadOnlyList<IReadOnlyList<Term>> _any;

        StoryWhen(IReadOnlyList<IReadOnlyList<Term>> any, string text)
        {
            _any = any;
            Text = text;
        }

        internal IEnumerable<Term> Terms => _any.SelectMany(all => all);
        // As written, for errors.
        public string Text { get; }

        public bool Holds(IReadOnlyDictionary<int, int> choices) => _any.Any(all => all.All(t => t.Holds(choices)));
        public bool Holds(StoryPast past) => _any.Any(all => all.All(t => t.Holds(past)));

        // "?9=1;?25=3", "?past:23&?!boss:tide_serpent" and the like, with no space in it; the "?" before each term may be left out.
        internal static StoryWhen Parse(string written)
        {
            var any = new List<IReadOnlyList<Term>>();
            foreach (string group in written.Split(';'))
            {
                var all = new List<Term>();
                foreach (string term in group.Split('&'))
                {
                    string text = term.StartsWith("?") ? term.Substring(1) : term;
                    bool not = text.StartsWith("!");
                    if (not) text = text.Substring(1);
                    if (text.StartsWith("past:"))
                    {
                        int past = SheetValues.ParseNumber(text.Substring(5), "조건의 past");
                        if (past < 1) throw new FormatException($"조건 '{written}'의 past는 1 이상이어야 합니다.");
                        all.Add(new Term(past - 1, -1, not, past: true));
                        continue;
                    }
                    if (text.StartsWith("boss:") && text.Length > 5)
                    {
                        all.Add(new Term(-1, -1, not, boss: text.Substring(5)));
                        continue;
                    }
                    if (text.StartsWith("quest:") && text.Length > 6)
                    {
                        string quest = text.Substring(6), stage = "";
                        int slash = quest.IndexOf('/'), choice = -1;
                        if (slash >= 0)
                        {
                            stage = quest.Substring(slash + 1);
                            quest = quest.Substring(0, slash);
                            int equals = stage.IndexOf('=');
                            if (equals >= 0)
                            {
                                choice = SheetValues.ParseNumber(stage.Substring(equals + 1), "조건의 답 번호") - 1;
                                stage = stage.Substring(0, equals);
                                if (choice < 0) throw new FormatException($"조건 '{written}'의 답 번호는 1 이상이어야 합니다.");
                            }
                            if (stage.Length == 0) throw new FormatException($"조건 '{written}'의 quest는 quest:<곁이야기>, quest:<곁이야기>/<stage>, quest:<곁이야기>/<stage>=<답 번호>로 적습니다.");
                        }
                        all.Add(new Term(-1, choice, not, quest: quest, stage: stage));
                        continue;
                    }
                    string[] parts = text.Split('=');
                    if (parts.Length != 2) throw new FormatException($"조건 '{written}'은 ?<step>=<답 번호>, ?past:<지난 step>, ?boss:<잡은 보스>, ?quest:<마친 곁이야기>으로 적습니다. 예: ?9=1 (0은 아직 답하지 않음), ?9=1;?25=3 (또는), ?9=1&?past:25 (그리고), ?!9=1 (아님)");
                    int step = SheetValues.ParseNumber(parts[0], "조건의 step");
                    int answer = SheetValues.ParseNumber(parts[1], "조건의 답 번호");
                    if (step < 1 || answer < 0) throw new FormatException($"조건 '{written}'의 step은 1 이상, 답 번호는 0 이상이어야 합니다.");
                    all.Add(new Term(step - 1, answer - 1, not));
                }
                any.Add(all);
            }
            return new StoryWhen(any, written.StartsWith("?") ? written : "?" + written);
        }
    }

    // The answers a player gave, by step (index), with where they are in the side quests beside them: a condition that looks
    // only at what was chosen (who stands where, an answer that is open to some) sees the quests by it too.
    public sealed class StoryAnswers : Dictionary<int, int>
    {
        readonly IReadOnlyDictionary<string, QuestState> _quests;

        public StoryAnswers(IReadOnlyDictionary<string, QuestState> quests) => _quests = quests;

        internal bool Did(string quest, string stage, int answer) =>
            _quests != null && _quests.TryGetValue(quest, out var state)
            && (stage.Length == 0 ? state.Done : state.Passed.Any(p => p.Stage == stage && (answer < 0 || p.Answer == answer + 1)));
    }

    // An answer to a step that asks (story.csv choices): what is said, the step it leads to (index) and, for one not
    // open to everyone ("말{조건|까닭}>55", EB7), its condition and the reason shown to those it is shut to.
    public sealed class StoryChoice
    {
        internal StoryChoice(string text, int step, StoryWhen when, string reason)
        {
            Text = text;
            Step = step;
            When = when;
            Reason = reason;
        }

        public string Text { get; }
        public int Step { get; }
        public StoryWhen When { get; }
        public string Reason { get; }

        public bool OpenTo(IReadOnlyDictionary<int, int> choices) => When == null || When.Holds(choices);
    }

    // A side story (story.csv chain, 2026-11-11): rows with the same chain id, gone through apart from the main story
    // and from each other. It opens once the main story is past After steps.
    public sealed class StoryChain
    {
        internal StoryChain(int index, string id, StoryStep first, int after)
        {
            Index = index;
            Id = id;
            First = first;
            After = after;
        }

        public int Index { get; }
        public string Id { get; }
        public StoryStep First { get; }
        // How many main steps come first (story.csv after on the chain's first row): open while JourneyStep >= After.
        public int After { get; }
    }

    public enum StoryGoal
    {
        // Done on talking.
        None,
        // Arrive at a place.
        Reach,
        // Fell a boss (once is enough, before or after).
        Boss,
        // Bring things back to whoever gave the step, who takes them.
        Have,
    }

    // One step of the story (Docs/Story.md, 이야기 단계): who gives it and what they say, then what to do.
    public sealed class StoryStep
    {
        internal StoryStep(int index, string chapter, string title, CharacterDefinition who, IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> lines,
            StoryGoal goal, PlaceDefinition place, string boss, MaterialDefinition material, ConsumableDefinition consumable, int count,
            IReadOnlyList<GoalReward> rewards, string hint, string chain = "", string rumor = "", string needs = "", bool unmade = false, int level = 0,
            IReadOnlyList<string> epilogue = null, IReadOnlyList<(string Scene, int Line)> scenes = null)
        {
            Epilogue = epilogue ?? Array.Empty<string>();
            Scenes = scenes ?? Array.Empty<(string, int)>();
            Needs = needs ?? "";
            Unmade = unmade;
            Level = level;
            Rumor = string.IsNullOrEmpty(rumor) ? hint : rumor;
            Chain = chain;
            Index = index;
            Chapter = chapter;
            Title = title;
            Who = who;
            Lines = lines;
            Goal = goal;
            Place = place;
            Boss = boss;
            Material = material;
            Consumable = consumable;
            Count = count;
            Rewards = rewards;
            Hint = hint;
        }

        public int Index { get; }
        public string Chapter { get; }
        public string Title { get; }
        // The boss the step waits for (story.csv needs, EB0, Docs/EndgameBosses.md 3절): until that boss is in the boss
        // sheet the step is Unmade, and a player who comes to it waits there (nobody gives it) until a later build has
        // the boss, so a save keeps its place whatever is made in between.
        public string Needs { get; }
        public bool Unmade { get; }
        // The level the player must have before the giver gives the step (story.csv level, EB0: chapter 6 at 40), or 0.
        public int Level { get; }
        public CharacterDefinition Who { get; }
        // What is said on talking to Who: each line by Who, or by another character when it began with @id, and maybe
        // only after an answer (?step=n before it).
        public IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> Lines { get; }
        // The side story it belongs to (story.csv chain), or "" for the main story.
        public string Chain { get; }
        public StoryGoal Goal { get; }
        public PlaceDefinition Place { get; }
        public string Boss { get; }
        public MaterialDefinition Material { get; }
        public ConsumableDefinition Consumable { get; }
        public int Count { get; }
        public IReadOnlyList<GoalReward> Rewards { get; }
        public string Hint { get; }
        // The hint as hearsay, for the goal list when rumours guide (story.csv rumor, 묶음 4c): no ring on the map or
        // exact spot in it. The hint itself where the sheet has none.
        public string Rumor { get; }
        // What the player may answer at the end of the talk (story.csv choices, 2026-11-10), each with the step it
        // leads to (index); none for a step that only talks or asks for something.
        public IReadOnlyList<StoryChoice> Choices { get; internal set; } = Array.Empty<StoryChoice>();
        // Whether talking to its giver does something with it now: given, asked, or done. A step only said again waits
        // behind what the person has to tell of a boss (World.TalkInStory; StoryScreen shows them in the same order), and so
        // does a side story but for what is brought: whoever came to ask of the boss is not first asked for a favour.
        public bool ComesFirst(bool taken, bool met) =>
            Chain.Length > 0 ? taken && met : !taken || Choices.Count > 0 || Goal == StoryGoal.None || met;
        // The step that follows this one when done (story.csv next): the next row unless the sheet says another, or
        // the end (Steps.Count).
        public int Next { get; internal set; }

        // The closing words shown in the middle of the screen once the talk is over (story.csv epilogue, EB7), or none. A
        // step with them is an ending: its scene plays by itself wherever the player is, right after the answer that
        // leads to it (World.TalkInStory), and its number is the answer's (StoryData.EndingAsk).
        public IReadOnlyList<string> Epilogue { get; }
        public bool IsEnding => Epilogue.Count > 0;
        // The pictures behind the scene (story.csv scene, "gate:1|dawn:5"): each from that line of the sheet on (index).
        public IReadOnlyList<(string Scene, int Line)> Scenes { get; }

        // The picture behind a line of Lines, or "" for none.
        public string SceneAt(int line)
        {
            string scene = "";
            foreach (var (name, from) in Scenes)
                if (line >= from) scene = name;
            return scene;
        }

        public string RewardText => string.Join(" · ", Rewards.Select(r => r.Text));

        // The lines said to one who gave these answers (StoryWhen); at least the ones without a condition.
        public IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> LinesFor(IReadOnlyDictionary<int, int> choices) =>
            Lines.Where(l => l.When == null || l.When.Holds(choices)).ToList();
        public IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> LinesFor(StoryPast past) =>
            Lines.Where(l => l.When == null || l.When.Holds(past)).ToList();

        // Where the step leads one who gave these answers: once taken the place to reach, or else where its giver is by
        // then. An ending moves some of them (characters.csv when: Lu), so nothing may read Who.Place for the way.
        public PlaceDefinition LeadsTo(bool taken, IReadOnlyDictionary<int, int> choices) =>
            taken && Goal == StoryGoal.Reach ? Place : Who.As(choices).Place;
    }

    // The face a line is said with (2026-11-30, the person: "change the portrait's expression to what the person
    // feels in the talk"): a line may open with a mood in brackets, "[슬픔] ...", after its condition and speaker
    // ("?9=1 @lu [기쁨] ..."). The talk box shows that face and not the bracket; a line without one has its face
    // guessed from its words as before (StoryScreen.ExpressionOf). The moods are in the order of the portraits'
    // expressions (PortraitArt Expression). 기쁨 is a broad laugh and 눈물 the rare tears; most lines are one of the
    // calmer ones (Docs/NpcPortraits.md). Someone not painted with a face shows the nearest they have.
    public static class StoryMood
    {
        public static readonly string[] Names =
        {
            "보통", "기쁨", "놀람", "화남", "슬픔", "생각",
            "미소", "뿌듯함", "회상", "안타까움", "씁쓸함", "난처함", "결연함", "장난", "불안", "눈물",
        };
        public const int None = -1;

        // The mood the line opens with (its index in Names, or None) and the words without it.
        public static (int Mood, string Text) Split(string line)
        {
            if (string.IsNullOrEmpty(line) || line[0] != '[') return (None, line);
            int close = line.IndexOf(']');
            if (close < 0) return (None, line);
            int mood = Array.IndexOf(Names, line.Substring(1, close - 1).Trim());
            return mood < 0 ? (None, line) : (mood, line.Substring(close + 1).TrimStart());
        }

        // A line opening with a bracket must name a mood and have words after it.
        internal static void Check(string line)
        {
            if (string.IsNullOrEmpty(line) || line[0] != '[') return;
            var (mood, text) = Split(line);
            if (mood == None) throw new FormatException($"'{line.Substring(0, Math.Min(line.Length, 12))}': 표정은 [{string.Join("], [", Names)}] 가운데 하나로 적습니다.");
            if (text.Length == 0) throw new FormatException($"표정 [{Names[mood]}] 뒤에 할 말을 적어야 합니다.");
        }
    }

    public sealed class StoryData
    {
        public StoryData(IReadOnlyList<PlaceDefinition> places, IReadOnlyList<CharacterDefinition> characters, IReadOnlyList<StoryStep> steps, IReadOnlyList<string> errors,
            IReadOnlyList<StoryChain> chains = null, IReadOnlyList<CharacterDefinition> voices = null)
        {
            Voices = voices ?? Array.Empty<CharacterDefinition>();
            Chains = chains ?? Array.Empty<StoryChain>();
            Places = places;
            Characters = characters;
            Steps = steps;
            Errors = errors;
        }

        public IReadOnlyList<PlaceDefinition> Places { get; }
        // The grown towns' people (townsfolk.csv, Townsfolk.cs): none when the sheet is not given.
        public IReadOnlyList<TownsfolkKind> Townsfolk { get; private set; } = Array.Empty<TownsfolkKind>();
        public StoryData WithTownsfolk(IReadOnlyList<TownsfolkKind> kinds)
        {
            Townsfolk = kinds ?? Array.Empty<TownsfolkKind>();
            return this;
        }
        // How the bosses' wakings are found out (boss_hints.csv, BossHints.cs): none when the sheet is not given.
        public IReadOnlyList<BossHints> Hints { get; internal set; } = Array.Empty<BossHints>();

        // What the person has new to tell a player of a boss they were asked for and cannot wake yet, or null. The same
        // on host and client. Of two bosses still asked after, the later of the story first (a side story's left for later
        // does not come before the one just asked for).
        public BossHint HintFrom(CharacterDefinition who, IReadOnlyDictionary<string, BossClue> clues) =>
            LatestOf(clues, (hints, clue) => hints.Next(who, clue));

        // What the person last told the player of such a boss, said again when they have nothing new; or null.
        public BossHint HeardFrom(CharacterDefinition who, IReadOnlyDictionary<string, BossClue> clues) =>
            LatestOf(clues, (hints, clue) => hints.LastFrom(who, clue));

        BossHint LatestOf(IReadOnlyDictionary<string, BossClue> clues, Func<BossHints, BossClue, BossHint> said)
        {
            BossHint latest = null;
            int step = int.MinValue;
            foreach (var hints in Hints)
            {
                if (hints.Step <= step || !clues.TryGetValue(hints.Boss, out var clue) || !clue.Given || clue.Open || !(said(hints, clue) is BossHint hint)) continue;
                latest = hint;
                step = hints.Step;
            }
            return latest;
        }

        // What may be asked of people once a talk is over (asks.csv, StoryAsks.cs): none when the sheet is not given.
        public IReadOnlyList<StoryAsk> Asks { get; internal set; } = Array.Empty<StoryAsk>();

        // Those to show a player who talks with who, in sheet order: at most StoryAskSheet.Shown, the ones not asked yet
        // before the others and of those the later step's first. Hearing is the step who is giving them just now.
        public List<StoryAsk> AsksOf(CharacterDefinition who, StoryPast past, ICollection<string> asked, StoryStep hearing = null) =>
            Asks.Where(a => a.OpenTo(who, past, hearing))
                .OrderBy(a => asked != null && asked.Contains(a.Id)).ThenByDescending(a => a.Step.Index).ThenBy(a => a.Index)
                .Take(StoryAskSheet.Shown).OrderBy(a => a.Index).ToList();

        // The favours people ask (quests.csv, StoryQuests.cs): none when the sheet is not given.
        public IReadOnlyList<QuestDefinition> Quests { get; internal set; } = Array.Empty<QuestDefinition>();
        public QuestDefinition Quest(string id) => Quests.FirstOrDefault(q => q.Id == id);

        // Everyone who lives in a place, each once: their own rows (the rows with a condition are in their Others).
        public IReadOnlyList<CharacterDefinition> Characters { get; }
        // Those who only speak in the story and are never in the world (characters.csv when "hidden" with no condition).
        public IReadOnlyList<CharacterDefinition> Voices { get; }
        // Every row there is to draw: everyone, as they are and as they become, and the voices.
        public IEnumerable<CharacterDefinition> EveryLook => Characters.SelectMany(c => c.Others.Prepend(c)).Concat(Voices);
        public IReadOnlyList<StoryStep> Steps { get; }
        // The side stories, in the order of their first rows.
        public IReadOnlyList<StoryChain> Chains { get; }
        public IReadOnlyList<string> Errors { get; }
        public bool Success => Errors.Count == 0;

        public PlaceDefinition Place(string id) => Places.FirstOrDefault(p => p.Id == id);
        public CharacterDefinition Character(string id) => Characters.FirstOrDefault(c => c.Id == id) ?? Voices.FirstOrDefault(c => c.Id == id);
        public StoryStep Step(int index) => index >= 0 && index < Steps.Count ? Steps[index] : null;
        public StoryChain Chain(string id) => Chains.FirstOrDefault(c => c.Id == id);

        // The step that asks how it ends (EB7): the one whose every answer leads to an ending, or null.
        public StoryStep EndingAsk => _endingAsk ??= Steps.FirstOrDefault(s => s.Choices.Count > 0 && s.Choices.All(c => Step(c.Step)?.IsEnding ?? false));
        StoryStep _endingAsk;

        // The ending the player has lived through (0 to 3 for A to D), or -1 while the story has not come past one.
        public int EndingOf(int journeyStep, IReadOnlyDictionary<int, int> choices)
        {
            var ask = EndingAsk;
            if (ask == null || choices == null || !choices.TryGetValue(ask.Index, out int answer) || answer < 0 || answer >= ask.Choices.Count) return -1;
            int scene = ask.Choices[answer].Step;
            return journeyStep != scene && Passed(0, journeyStep, choices).Any(s => s.Index == scene) ? answer : -1;
        }

        // The steps a player has now and whether each is taken: the main story's, then each open side story's that is
        // not done, in sheet order. The same on host (Player) and client (WorldClient).
        public List<(StoryStep Step, bool Taken)> Current(int journeyStep, bool journeyTaken, Dictionary<string, int> sideSteps, HashSet<string> sideTaken)
        {
            var steps = new List<(StoryStep, bool)>();
            var main = Step(journeyStep);
            if (main != null && main.Chain.Length == 0) steps.Add((main, journeyTaken));
            foreach (var chain in Chains)
            {
                if (journeyStep < chain.After) continue;
                int at = sideSteps != null && sideSteps.TryGetValue(chain.Id, out int saved) ? saved : chain.First.Index;
                var step = Step(at);
                if (step != null && step.Chain == chain.Id) steps.Add((step, sideTaken != null && sideTaken.Contains(chain.Id)));
            }
            return steps;
        }

        // The steps passed on the way from first to the step reached (the main story from 0, a side story from its
        // first row), following the answers given where it asked; for the journal (2026-11-11).
        public List<StoryStep> Passed(int first, int reached, IReadOnlyDictionary<int, int> choices)
        {
            var passed = new List<StoryStep>();
            int at = first;
            for (int guard = 0; guard < Steps.Count && at != reached && Step(at) is StoryStep step; guard++)
            {
                passed.Add(step);
                at = step.Choices.Count > 0 && choices != null && choices.TryGetValue(step.Index, out int answer) && answer < step.Choices.Count
                    ? step.Choices[answer].Step
                    : step.Next;
            }
            return passed;
        }

        // Whether a player has been given the step at index: it is the one they hold and have taken, or one they passed
        // on the way (the main story follows next and the answers given, so a step inserted later in the sheet, like 34
        // between 22 and 23, counts once passed; a side story's step once its story is open and past it).
        public bool Heard(int index, int journeyStep, bool journeyTaken, IReadOnlyDictionary<string, int> sideSteps,
            ICollection<string> sideTaken, IReadOnlyDictionary<int, int> choices)
        {
            var step = Step(index);
            if (step == null) return false;
            if (step.Chain.Length == 0)
                return journeyStep == index ? journeyTaken : Passed(0, journeyStep, choices).Any(s => s.Index == index);
            var chain = Chain(step.Chain);
            if (chain == null || journeyStep < chain.After) return false;
            int at = sideSteps != null && sideSteps.TryGetValue(chain.Id, out int saved) ? saved : chain.First.Index;
            if (at == index) return sideTaken != null && sideTaken.Contains(chain.Id);
            return Passed(chain.First.Index, at, choices).Any(s => s.Index == index);
        }

        // The step the character gives now, if any (main story first), and whether it is taken.
        public (StoryStep Step, bool Taken)? GivenBy(CharacterDefinition who, int journeyStep, bool journeyTaken, Dictionary<string, int> sideSteps, HashSet<string> sideTaken)
        {
            foreach (var current in Current(journeyStep, journeyTaken, sideSteps, sideTaken))
            {
                if (current.Step.Who.Id == who.Id) return current;
            }
            return null;
        }
    }

    // Reads Assets/_Project/Data/Story/places.csv, characters.csv and story.csv (Docs/Story.md). A row that does not
    // read is left out with a reason in Errors, as the other sheets do.
    public static class StorySheet
    {
        public const string PlacesFile = "places.csv";
        public const string CharactersFile = "characters.csv";
        public const string StoryFile = "story.csv";
        public const int MaxRadius = 12;
        public const int MaxShops = 4;
        public static readonly string[] Styles = { "village", "kingdom", "hut", "nest", "harbor", "ruins", "mine" };

        public static StoryData Parse(string placesCsv, string charactersCsv, string storyCsv, LootData loot, BossData bosses = null, string hintsCsv = null, string hintRulesCsv = null, string asksCsv = null, string questsCsv = null)
        {
            var errors = new List<string>();
            var places = new List<PlaceDefinition>();
            var characters = new List<CharacterDefinition>();
            var others = new List<CharacterDefinition>();
            var voices = new List<CharacterDefinition>();
            var steps = new List<StoryStep>();
            var chains = new List<StoryChain>();

            var placeTable = CsvTable.Read(placesCsv ?? "");
            var missing = placeTable.MissingColumns("id", "name", "distance", "radius");
            if (missing.Count > 0) errors.Add($"{PlacesFile}: 열이 없습니다: {string.Join(", ", missing)}");
            else
            {
                int line = 1;
                foreach (var row in placeTable.Rows)
                {
                    line++;
                    try
                    {
                        string id = row["id"];
                        if (id.Length == 0 || row["name"].Length == 0) throw new FormatException("id와 name을 적어야 합니다.");
                        if (places.Any(p => p.Id == id)) throw new FormatException($"'{id}'가 두 번 있습니다.");
                        int distance = SheetValues.ParseNumber(row["distance"], "distance");
                        int radius = SheetValues.ParseNumber(row["radius"], "radius");
                        if (distance < 0) throw new FormatException("distance는 0 이상이어야 합니다.");
                        if (radius < 3 || radius > MaxRadius) throw new FormatException($"radius는 3~{MaxRadius}이어야 합니다.");
                        string road = row["road"];
                        if (road.Length > 0 && places.All(p => p.Id != road)) throw new FormatException($"road '{road}'는 위에 적은 장소여야 합니다.");
                        var floor = row["floor"].Length == 0 ? TileType.Floor : SheetValues.ParseEnum<TileType>(row["floor"], "floor");
                        if (floor != TileType.Floor && !TileMap.IsPaving(floor)) throw new FormatException("floor는 비우거나(맨바닥) 깔 수 있는 바닥이어야 합니다.");
                        bool waypoint = row["waypoint"].Length == 0 || row["waypoint"] == "yes";
                        string style = row["style"];
                        if (style.Length > 0 && !Styles.Contains(style)) throw new FormatException($"style은 비우거나 {string.Join(", ", Styles)} 가운데 하나여야 합니다.");
                        int arena = row["arena"] == "yes" ? 1 : row["arena"].Length == 0 ? 0 : SheetValues.ParseNumber(row["arena"], "arena");
                        if (arena < 0 || arena > 2) throw new FormatException("arena는 비우거나 yes(하나), 2(둘)여야 합니다.");
                        int shops = row["shops"].Length == 0 ? 0 : SheetValues.ParseNumber(row["shops"], "shops");
                        if (shops < 0 || shops > MaxShops) throw new FormatException($"shops는 0~{MaxShops}이어야 합니다.");
                        var links = row["links"].Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                        if (links.Contains(id)) throw new FormatException("links에 제 id를 적을 수 없습니다.");
                        places.Add(new PlaceDefinition(places.Count, id, row["name"], row["kind"], distance, radius, road, waypoint, floor, row["text"], style, arena, shops, links));
                    }
                    catch (FormatException e)
                    {
                        errors.Add($"{PlacesFile} {line}줄: {e.Message}");
                    }
                }
            }

            // A by-way may run to a place further down the sheet, so the names are looked up once all are read.
            foreach (var place in places)
                foreach (string link in place.Links)
                    if (places.All(p => p.Id != link)) errors.Add($"{PlacesFile}: {place.Id}의 links '{link}'는 시트에 없는 장소입니다.");

            var characterTable = CsvTable.Read(charactersCsv ?? "");
            missing = characterTable.MissingColumns("id", "name", "place");
            if (missing.Count > 0) errors.Add($"{CharactersFile}: 열이 없습니다: {string.Join(", ", missing)}");
            else
            {
                int line = 1;
                foreach (var row in characterTable.Rows)
                {
                    line++;
                    try
                    {
                        string id = row["id"];
                        if (id.Length == 0 || row["name"].Length == 0) throw new FormatException("id와 name을 적어야 합니다.");
                        // when (EB7): "<조건>", "<조건> hidden" or "hidden" alone for one who is only a voice.
                        var whenParts = row["when"].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                        bool hidden = whenParts.Remove("hidden");
                        if (whenParts.Count > 1) throw new FormatException($"when '{row["when"]}'은 비우거나 <조건>, <조건> hidden, hidden으로 적습니다.");
                        var condition = whenParts.Count == 0 ? null : StoryWhen.Parse(whenParts[0]);
                        if (condition == null && (characters.Any(c => c.Id == id) || voices.Any(c => c.Id == id))) throw new FormatException($"'{id}'의 when이 빈 줄이 두 번 있습니다.");
                        if (condition != null && characters.Concat(voices).Any(c => c.Id == id)) throw new FormatException($"'{id}'의 when이 있는 줄은 빈 줄보다 앞에 적습니다.");
                        string[] standing = row["place"].Split(':');
                        string spot = standing.Length > 1 ? standing[1] : "";
                        if (standing.Length > 2 || spot.Length > 0 && (spot != "gate" || condition == null)) throw new FormatException($"place '{row["place"]}'의 자리는 when이 있는 줄에 <장소>:gate로만 적습니다.");
                        bool voice = hidden && condition == null;
                        var place = places.FirstOrDefault(p => p.Id == standing[0]) ?? (voice ? null : throw new FormatException($"place '{standing[0]}'가 {PlacesFile}에 없습니다."));
                        var lines = row["lines"].Split('|').Select(l => l.Trim()).Where(l => l.Length > 0).Select(When).ToList();
                        foreach (var said in lines) StoryMood.Check(said.Text);
                        string walk = row["walk"].Length == 0 ? "wander" : row["walk"];
                        if (walk != "wander" && walk != "run" && walk != "stay") throw new FormatException($"walk '{walk}'는 비우거나 wander, run, stay 가운데 하나여야 합니다.");
                        var rumors = new List<(RumorKind, string)>();
                        foreach (string written in row["rumor"].Split('|').Select(l => l.Trim()).Where(l => l.Length > 0))
                        {
                            int colon = written.IndexOf(':');
                            if (colon <= 0 || !Game.Core.Rumors.TryParseKind(written.Substring(0, colon).Trim(), out var kind))
                                throw new FormatException($"rumor '{written}'는 <종류>:<할 말>로 적습니다(camp, shrine, chest, hidden, vault, cart, station, waystone, elite, wanderer, arena).");
                            string said = written.Substring(colon + 1).Trim();
                            if (said.Length == 0) throw new FormatException($"rumor '{written}'에 할 말이 없습니다.");
                            rumors.Add((kind, said));
                        }
                        StoryMood.Check(row["thanks"]);
                        // A row with a condition is numbered after everyone, so nobody's round moves for it.
                        var list = condition != null ? others : voice ? voices : characters;
                        list.Add(new CharacterDefinition(characters.Count, id, row["name"], place, row["look"], row["color"], lines, walk, rumors, condition, hidden, spot, row["thanks"]));
                    }
                    catch (FormatException e)
                    {
                        errors.Add($"{CharactersFile} {line}줄: {e.Message}");
                    }
                }
                foreach (var character in characters) character.Others = others.Where(o => o.Id == character.Id).ToList();
                foreach (var character in characters)
                    foreach (var other in character.Others)
                        if (other.Thanks.Length == 0) other.Thanks = character.Thanks;
                foreach (string id in others.Select(o => o.Id).Distinct().Where(id => characters.All(c => c.Id != id)))
                    errors.Add($"{CharactersFile}: '{id}'에 when이 빈 줄이 없습니다.");
                foreach (var place in places)
                {
                    if (characters.Count(c => c.Place == place) > place.Radius * 2) errors.Add($"{CharactersFile}: '{place.Id}'에 인물이 너무 많습니다(반지름의 두 배까지).");
                }
            }

            var storyTable = CsvTable.Read(storyCsv ?? "");
            missing = storyTable.MissingColumns("step", "title", "who", "lines");
            if (missing.Count > 0) errors.Add($"{StoryFile}: 열이 없습니다: {string.Join(", ", missing)}");
            else
            {
                int line = 1;
                var links = new List<(StoryStep Step, string Choices, string Next, string After, int Line)>();
                foreach (var row in storyTable.Rows)
                {
                    line++;
                    try
                    {
                        int number = SheetValues.ParseNumber(row["step"], "step");
                        if (number != steps.Count + 1) throw new FormatException($"step은 1부터 차례로 적습니다(여기는 {steps.Count + 1}).");
                        var who = characters.FirstOrDefault(c => c.Id == row["who"]) ?? throw new FormatException($"who '{row["who"]}'가 {CharactersFile}에 없습니다.");
                        var lines = Said(row["lines"], who, characters.Concat(voices));
                        if (lines.All(l => l.When != null)) throw new FormatException("lines에 조건(?step=n) 없는 말을 하나 이상 적어야 합니다.");
                        string chain = row["chain"];
                        if (chain.Length > 0 && !chain.All(c => char.IsLetterOrDigit(c) || c == '_')) throw new FormatException($"chain '{chain}'은 영문·숫자·_로 적습니다.");
                        if (chain.Length > 0 && steps.Count == 0) throw new FormatException("step 1은 큰 이야기여야 합니다(chain을 비운다).");
                        string needs = row["needs"];
                        bool unmade = needs.Length > 0 && bosses != null && bosses.Bosses.All(b => b.Id != needs);
                        var (goal, place, boss, material, consumable, count) = Goal(row["goal"], places, loot, unmade && row["goal"] == "boss:" + needs ? null : bosses);
                        var rewards = row["reward"].Length == 0 || loot == null
                            ? new List<GoalReward>()
                            : row["reward"].Split('|').Select(part => GuideSheet.Reward(part.Trim(), loot)).ToList();
                        if (row["choices"].Length > 0 && goal != StoryGoal.None) throw new FormatException("choices는 goal이 빈 단계(말만 하는 단계)에만 적습니다.");
                        int level = row["level"].Length == 0 ? 0 : SheetValues.ParseNumber(row["level"], "level");
                        if (level < 0 || level > 60) throw new FormatException("level은 비우거나 1~60으로 적습니다.");
                        if (needs.Length > 0 && chain.Length > 0) throw new FormatException("needs는 큰 이야기의 단계에만 적습니다.");
                        var epilogue = row["epilogue"].Split('|').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                        if (epilogue.Count > 0 && (goal != StoryGoal.None || row["choices"].Length > 0 || chain.Length > 0)) throw new FormatException("epilogue는 큰 이야기의 말만 하는 단계(goal과 choices가 빈 단계)에만 적습니다.");
                        var scenes = new List<(string, int)>();
                        foreach (string part in row["scene"].Split('|').Select(l => l.Trim()).Where(l => l.Length > 0))
                        {
                            string[] pair = part.Split(':');
                            int from = pair.Length == 2 ? SheetValues.ParseNumber(pair[1], "scene의 줄") : throw new FormatException($"scene '{part}'는 <그림>:<몇째 말부터>로 적습니다. 예: gate:1|dawn:5");
                            if (from < 1 || from > lines.Count || scenes.Count > 0 && from - 1 <= scenes[scenes.Count - 1].Item2) throw new FormatException($"scene '{part}'의 줄은 1~{lines.Count}에서 차례로 커져야 합니다.");
                            scenes.Add((pair[0], from - 1));
                        }
                        steps.Add(new StoryStep(steps.Count, row["chapter"], row["title"], who, lines, goal, place, boss, material, consumable, count, rewards, row["hint"], chain, row["rumor"], needs, unmade, level, epilogue, scenes));
                        links.Add((steps[steps.Count - 1], row["choices"], row["next"], row["after"], line));
                    }
                    catch (FormatException e)
                    {
                        errors.Add($"{StoryFile} {line}줄: {e.Message}");
                    }
                }
                // Where each step leads, once every step is read (a choice or next may point at a later row).
                int StepNumber(string text, string what, string chain)
                {
                    if (text == "end") return steps.Count;
                    int number = SheetValues.ParseNumber(text, what);
                    if (number < 1 || number > steps.Count) throw new FormatException($"{what} '{text}'은 1~{steps.Count}의 step이거나 end여야 합니다.");
                    if (steps[number - 1].Chain != chain) throw new FormatException($"{what} '{text}'은 같은 이야기(chain '{chain}')의 step이어야 합니다.");
                    return number - 1;
                }
                foreach (var (step, choices, next, after, at) in links)
                {
                    try
                    {
                        // Unless the sheet says, the next row of the same story, or its end.
                        var following = steps.Skip(step.Index + 1).FirstOrDefault(s => s.Chain == step.Chain);
                        step.Next = next.Length == 0 ? following?.Index ?? steps.Count : StepNumber(next, "next", step.Chain);
                        bool first = steps.First(s => s.Chain == step.Chain) == step;
                        if (after.Length > 0 && (step.Chain.Length == 0 || !first)) throw new FormatException("after는 곁이야기(chain)의 첫 줄에만 적습니다.");
                        if (step.Chain.Length > 0 && first)
                        {
                            int opens = after.Length == 0 ? 0 : SheetValues.ParseNumber(after, "after");
                            if (opens < 0 || opens > steps.Count) throw new FormatException($"after는 0~{steps.Count}의 step이어야 합니다.");
                            if (opens > 0 && steps[opens - 1].Chain.Length > 0) throw new FormatException($"after '{after}'는 큰 이야기의 step이어야 합니다.");
                            chains.Add(new StoryChain(chains.Count, step.Chain, step, opens));
                        }
                        var answers = new List<StoryChoice>();
                        foreach (string part in Answers(choices).Select(c => c.Trim()).Where(c => c.Length > 0))
                        {
                            var (words, to, open, reason) = Answer(part);
                            answers.Add(new StoryChoice(words, StepNumber(to, "choices의 step", step.Chain), open, reason));
                        }
                        if (answers.Count == 1) throw new FormatException("choices는 둘 이상 적습니다.");
                        if (answers.Count > 0 && answers.All(a => a.When != null)) throw new FormatException("choices에 조건 없는 답을 하나 이상 적어야 합니다.");
                        step.Choices = answers;
                    }
                    catch (FormatException e)
                    {
                        errors.Add($"{StoryFile} {at}줄: {e.Message}");
                    }
                }
                foreach (var (step, _, _, _, at) in links)
                {
                    foreach (var said in step.Lines)
                    {
                        if (Wrong(said.When, steps, bosses) is string error) errors.Add($"{StoryFile} {at}줄: {error}");
                    }
                    foreach (var answer in step.Choices)
                    {
                        if (Wrong(answer.When, steps, bosses, answersOnly: true) is string error) errors.Add($"{StoryFile} {at}줄: {error}");
                    }
                }
                foreach (var character in others.Concat(characters))
                {
                    if (Wrong(character.When, steps, bosses, answersOnly: true) is string whenError) errors.Add($"{CharactersFile} '{character.Id}': {whenError}");
                    foreach (var said in character.Lines)
                    {
                        if (Wrong(said.When, steps, bosses) is string error) errors.Add($"{CharactersFile} '{character.Id}': {error}");
                    }
                }
            }
            var data = new StoryData(places, characters, steps, errors, chains, voices);
            data.Hints = BossHintSheet.Parse(hintsCsv, hintRulesCsv, data, bosses, errors);
            data.Asks = StoryAskSheet.Parse(asksCsv, data, bosses, errors);
            data.Quests = QuestSheet.Parse(questsCsv, data, loot, bosses, errors);
            QuestSheet.Check(data, errors);
            return data;
        }

        // What is said, a line to each "|": by who, or by another after "@<id> ", and maybe only on a condition before it.
        internal static List<(CharacterDefinition Speaker, string Text, StoryWhen When)> Said(string written, CharacterDefinition who, IEnumerable<CharacterDefinition> everyone)
        {
            var lines = new List<(CharacterDefinition Speaker, string Text, StoryWhen When)>();
            foreach (string line in written.Split('|').Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                var (text, when) = When(line);
                var speaker = who;
                if (text.StartsWith("@"))
                {
                    int space = text.IndexOf(' ');
                    string id = space < 0 ? text.Substring(1) : text.Substring(1, space - 1);
                    speaker = everyone.FirstOrDefault(c => c.Id == id) ?? throw new FormatException($"말하는 사람 '@{id}'가 {CharactersFile}에 없습니다.");
                    text = space < 0 ? "" : text.Substring(space + 1).Trim();
                    if (text.Length == 0) throw new FormatException($"'@{id}' 뒤에 할 말을 적어야 합니다.");
                }
                StoryMood.Check(text);
                lines.Add((speaker, text, when));
            }
            if (lines.Count == 0) throw new FormatException("lines에 할 말을 하나 이상 적어야 합니다.");
            return lines;
        }

        // What is wrong with a condition, or null: it must name a step that asks and one of its answers, a step there is or
        // a boss there is; and, where the answers alone settle it (a person's row, an answer), nothing but answers.
        internal static string Wrong(StoryWhen when, IReadOnlyList<StoryStep> steps, BossData bosses, bool answersOnly = false)
        {
            if (when == null) return null;
            foreach (var term in when.Terms)
            {
                // A quest's are looked at once the quests are read (QuestSheet.Check).
                if (term.Quest != null) continue;
                if (!term.OfAnswers && answersOnly) return $"조건 '{when.Text}'의 past와 boss는 하는 말(lines, says, asks.csv)에만 적습니다. 여기에는 고른 답과 quest만 적습니다.";
                if (term.Boss != null)
                {
                    if (bosses != null && bosses.Bosses.All(b => b.Id != term.Boss)) return $"조건 '{when.Text}'의 보스 '{term.Boss}'가 보스 시트에 없습니다.";
                    continue;
                }
                if (term.Past)
                {
                    if (term.Step >= steps.Count) return $"조건 '{when.Text}'의 past는 1~{steps.Count}의 step이어야 합니다.";
                    continue;
                }
                var asked = term.Step < steps.Count ? steps[term.Step] : null;
                if (asked == null || asked.Choices.Count == 0) return $"조건 '{when.Text}'의 step은 choices가 있는 step이어야 합니다.";
                if (term.Choice >= asked.Choices.Count) return $"조건 '{when.Text}'의 답은 0~{asked.Choices.Count}이어야 합니다.";
            }
            return null;
        }

        // The answers of a step, apart at each "|" outside braces (an answer's condition and its reason stand in them).
        internal static IEnumerable<string> Answers(string choices)
        {
            int from = 0, depth = 0;
            for (int i = 0; i < choices.Length; i++)
            {
                if (choices[i] == '{') depth++;
                else if (choices[i] == '}') depth--;
                else if (choices[i] == '|' && depth == 0)
                {
                    yield return choices.Substring(from, i - from);
                    from = i + 1;
                }
            }
            yield return choices.Substring(from);
        }

        // One answer: "<고를 말>><갈 곳>", or with a condition and its reason, "<고를 말>{<조건>|<까닭>}><갈 곳>".
        internal static (string Words, string To, StoryWhen When, string Reason) Answer(string part)
        {
            int arrow = part.LastIndexOf('>');
            if (arrow < 1) throw new FormatException($"choices '{part}'는 <고를 말>><step>로 적습니다. 예: 말한다>10");
            string words = part.Substring(0, arrow).Trim();
            StoryWhen open = null;
            string reason = "";
            int brace = words.IndexOf('{');
            if (brace >= 0)
            {
                string[] inside = words.Substring(brace + 1).TrimEnd('}').Split('|');
                if (brace == 0 || !words.EndsWith("}") || inside.Length != 2 || inside[1].Trim().Length == 0) throw new FormatException($"choices '{part}'의 조건은 <고를 말>{{<조건>|<까닭>}}><step>로 적습니다.");
                open = StoryWhen.Parse(inside[0].Trim());
                reason = inside[1].Trim();
                words = words.Substring(0, brace).Trim();
            }
            return (words, part.Substring(arrow + 1).Trim(), open, reason);
        }

        // "?9=1 말" → the words and the condition (answer 1 at step 9), or the line as it is.
        internal static (string Text, StoryWhen When) When(string line)
        {
            if (!line.StartsWith("?")) return (line, null);
            int space = line.IndexOf(' ');
            string condition = space < 0 ? line.Substring(1) : line.Substring(1, space - 1);
            var when = StoryWhen.Parse(condition);
            string text = space < 0 ? "" : line.Substring(space + 1).Trim();
            if (text.Length == 0) throw new FormatException($"조건 '?{condition}' 뒤에 할 말을 적어야 합니다.");
            return (text, when);
        }

        // "" (done on talking), "reach:<place>", "boss:<boss id>" or "have:<material or consumable>:<count>".
        internal static (StoryGoal, PlaceDefinition, string, MaterialDefinition, ConsumableDefinition, int) Goal(string text, IReadOnlyList<PlaceDefinition> places, LootData loot, BossData bosses)
        {
            if (text.Length == 0) return (StoryGoal.None, null, null, null, null, 0);
            string[] parts = text.Split(':');
            switch (parts[0])
            {
                case "reach" when parts.Length == 2:
                    var place = places.FirstOrDefault(p => p.Id == parts[1]) ?? throw new FormatException($"goal의 장소 '{parts[1]}'가 {PlacesFile}에 없습니다.");
                    return (StoryGoal.Reach, place, null, null, null, 0);
                case "boss" when parts.Length == 2:
                    if (bosses != null && bosses.Bosses.All(b => b.Id != parts[1])) throw new FormatException($"goal의 보스 '{parts[1]}'가 보스 시트에 없습니다.");
                    return (StoryGoal.Boss, null, parts[1], null, null, 1);
                case "have" when parts.Length == 3:
                    int count = SheetValues.ParseNumber(parts[2], "개수");
                    if (count < 1) throw new FormatException("have의 개수는 1 이상이어야 합니다.");
                    var material = loot?.Materials.FirstOrDefault(m => m.Id == parts[1]);
                    var consumable = loot?.Consumables.FirstOrDefault(c => c.Id == parts[1]);
                    if (loot != null && material == null && consumable == null) throw new FormatException($"goal의 '{parts[1]}'는 재료나 소모품이 아닙니다.");
                    return (StoryGoal.Have, null, null, material, consumable, count);
            }
            throw new FormatException($"goal '{text}'는 비우거나 reach:<장소>, boss:<보스>, have:<id>:<개수>로 적습니다.");
        }
    }
}

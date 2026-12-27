using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // How far a player has come, for what is said to them (StoryWhen "past:<step>" and "boss:<id>", StoryAsk): the
    // answers they gave, the steps they passed and the bosses they felled. The same on host (Player) and client
    // (WorldClient). Made anew when one of them changes; it only looks.
    public sealed class StoryPast
    {
        readonly StoryData _story;
        readonly int _journeyStep;
        readonly bool _journeyTaken;
        readonly IReadOnlyDictionary<string, int> _sideSteps;
        readonly ICollection<string> _sideTaken;
        readonly IReadOnlyDictionary<(RecordKind Kind, string Id), int> _records;
        readonly Dictionary<int, bool> _passed = new Dictionary<int, bool>();

        public StoryPast(StoryData story, int journeyStep, bool journeyTaken, IReadOnlyDictionary<string, int> sideSteps, ICollection<string> sideTaken,
            IReadOnlyDictionary<int, int> choices, IReadOnlyDictionary<(RecordKind Kind, string Id), int> records)
        {
            _story = story;
            _journeyStep = journeyStep;
            _journeyTaken = journeyTaken;
            _sideSteps = sideSteps;
            _sideTaken = sideTaken;
            _records = records;
            Choices = choices ?? new Dictionary<int, int>();
        }

        public IReadOnlyDictionary<int, int> Choices { get; }

        // Whether the step (index) is done and behind the player, on the way they went.
        public bool Passed(int step)
        {
            if (_passed.TryGetValue(step, out bool passed)) return passed;
            return _passed[step] = _story != null && _story.Heard(step, _journeyStep, false, _sideSteps, null, Choices);
        }

        // Whether they were given the step: passed, or held now.
        public bool Heard(int step) => _story != null && _story.Heard(step, _journeyStep, _journeyTaken, _sideSteps, _sideTaken, Choices);

        public bool Felled(string boss) => _records != null && _records.TryGetValue((RecordKind.Boss, boss), out int felled) && felled > 0;
    }

    // Something a player may ask a person once a talk is over (asks.csv, Docs/StoryReview.md 2.2절): never needed to go
    // on, and only words. It opens with the step it belongs to and stays open after it, unless its condition shuts it.
    public sealed class StoryAsk
    {
        internal StoryAsk(int index, string id, CharacterDefinition who, StoryStep step, string question,
            IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> lines, StoryWhen when)
        {
            Index = index;
            Id = id;
            Who = who;
            Step = step;
            Question = question;
            Lines = lines;
            When = when;
        }

        // Its place in the sheet, told to the host on asking; a save keeps the Id.
        public int Index { get; }
        public string Id { get; }
        public CharacterDefinition Who { get; }
        public StoryStep Step { get; }
        // What the player says, on the button.
        public string Question { get; }
        public IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> Lines { get; }
        public StoryWhen When { get; }

        public IReadOnlyList<(CharacterDefinition Speaker, string Text, StoryWhen When)> LinesFor(StoryPast past) =>
            Lines.Where(l => l.When == null || l.When.Holds(past)).ToList();

        // Whether the player may ask it of who; hearing is the step who is giving them just now, which counts as given.
        public bool OpenTo(CharacterDefinition who, StoryPast past, StoryStep hearing = null) =>
            who != null && who.Id == Who.Id && past != null && (hearing == Step || past.Heard(Step.Index)) && (When == null || When.Holds(past));
    }

    // Reads Assets/_Project/Data/Story/asks.csv (Docs/Story.md 더 물어보기).
    public static class StoryAskSheet
    {
        public const string File = "asks.csv";
        // How many are shown at once.
        public const int Shown = 3;
        // How long a question may be, to stay on one line of a phone's button.
        public const int MaxQuestion = 24;

        internal static IReadOnlyList<StoryAsk> Parse(string csv, StoryData story, BossData bosses, List<string> errors)
        {
            var asks = new List<StoryAsk>();
            if (string.IsNullOrWhiteSpace(csv)) return asks;
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("id", "who", "step", "ask", "lines");
            if (missing.Count > 0)
            {
                errors.Add($"{File}: 열이 없습니다: {string.Join(", ", missing)}");
                return asks;
            }
            foreach (var row in table.Rows)
            {
                try
                {
                    string id = row["id"];
                    if (id.Length == 0) throw new FormatException("id를 적어야 합니다.");
                    if (asks.Any(a => a.Id == id)) throw new FormatException($"'{id}'가 두 번 있습니다.");
                    var who = story.Characters.FirstOrDefault(c => c.Id == row["who"]) ?? throw new FormatException($"who '{row["who"]}'가 {StorySheet.CharactersFile}에 없습니다.");
                    int number = SheetValues.ParseNumber(row["step"], "step");
                    var step = story.Step(number - 1) ?? throw new FormatException($"step '{number}'은 1~{story.Steps.Count}이어야 합니다.");
                    if (step.IsEnding) throw new FormatException($"step '{number}'은 엔딩이라 물을 수 없습니다.");
                    string question = row["ask"];
                    if (question.Length == 0 || question.Length > MaxQuestion) throw new FormatException($"ask는 1~{MaxQuestion}자로 적습니다(버튼 한 줄).");
                    var lines = StorySheet.Said(row["lines"], who, story.Characters.Concat(story.Voices));
                    if (lines.All(l => l.When != null)) throw new FormatException("lines에 조건 없는 말을 하나 이상 적어야 합니다.");
                    var when = row["when"].Length == 0 ? null : StoryWhen.Parse(row["when"]);
                    foreach (var condition in lines.Select(l => l.When).Append(when))
                        if (StorySheet.Wrong(condition, story.Steps, bosses) is string wrong) throw new FormatException(wrong);
                    asks.Add(new StoryAsk(asks.Count, id, who, step, question, lines, when));
                }
                catch (FormatException e)
                {
                    errors.Add($"{File} {row.Line}줄: {e.Message}");
                }
            }
            return asks;
        }
    }
}

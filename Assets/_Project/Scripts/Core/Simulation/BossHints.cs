using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Core
{
    // What someone of the story knows of how a boss is woken (boss_hints.csv, Docs/BossEncounters.md 4절): said from the
    // stage of being stuck on, the short line of it the goal list keeps, and what sends the player to them.
    public sealed class BossHint
    {
        internal BossHint(string boss, int stage, CharacterDefinition who, IReadOnlyList<string> lines, string note, string think)
        {
            Boss = boss;
            Stage = stage;
            Who = who;
            Lines = lines;
            Note = note;
            Think = think;
        }

        public string Boss { get; }
        public int Stage { get; }
        public CharacterDefinition Who { get; }
        public IReadOnlyList<string> Lines { get; }
        public string Note { get; }
        // What the player says to themselves, over their own head, the moment this stage opens: whom to ask some more.
        public string Think { get; }
    }

    // When a player counts as stuck enough for a stage's words (hint_rules.csv): so many minutes in the arena while it
    // sleeps, all their visits together; or, for a boss that fights whoever steps in, so many since they were asked. The
    // numbers are the sheet's alone, and a boss may have its own.
    public sealed class HintRule
    {
        internal HintRule(int stage, float minutes, bool marks, bool fromAsking = false)
        {
            Stage = stage;
            Minutes = minutes;
            Marks = marks;
            FromAsking = fromAsking;
        }

        public int Stage { get; }
        public float Minutes { get; }
        // Whether one who has heard this stage's words sees the order over the things (PropMark).
        public bool Marks { get; }
        // Whether the minutes are the player's since the step was given, wherever they are, and not the arena's.
        public bool FromAsking { get; }

        public bool Met(BossClue clue) => clue != null && clue.StuckTicks >= Minutes * 60 * World.TicksPerSecond;
    }

    // How a boss's waking is found out (boss_hints.csv, hint_rules.csv): whom to ask, what its arena shows to one who does
    // not know, the way once known, and the hints by stage. A boss with none tells its way with the story step, as before.
    public sealed class BossHints
    {
        internal BossHints(string boss) => Boss = boss;

        public string Boss { get; }
        // The story step (index) from which people can be asked: the arena's clue, or the step whose goal the boss is.
        public int Step { get; internal set; } = -1;
        public string Ask { get; internal set; } = "";
        // What can be seen of each step of its waking: before anything is done, and with how many are done ("켜진 촛대
        // {0}/{1}"). None for a boss that fights whoever steps in.
        public IReadOnlyList<(string None, string Some)> Sights { get; internal set; } = Array.Empty<(string, string)>();
        public string Known { get; internal set; } = "";
        // In stage order, and the sheet's within one.
        public IReadOnlyList<BossHint> Hints { get; internal set; } = Array.Empty<BossHint>();
        public IReadOnlyList<HintRule> Rules { get; internal set; } = Array.Empty<HintRule>();

        // Those to ask first, each once.
        public IEnumerable<CharacterDefinition> Asked => Hints.Where(h => h.Stage == 1).Select(h => h.Who);

        public string SeenWith(int step, int done, int total)
        {
            if (step < 0 || step >= Sights.Count) return "";
            var (none, some) = Sights[step];
            return done <= 0 || some.Length == 0 ? none : string.Format(System.Globalization.CultureInfo.InvariantCulture, some, done, total);
        }

        // Whether being stuck is counted from the asking and not in the arena (all of a boss's stages the same way).
        public bool FromAsking => Rules.Any(r => r.FromAsking);

        // How stuck the player is: the highest stage whose rule is met, 1 from the start.
        public int StageOf(BossClue clue) => Rules.Where(r => r.Met(clue)).Select(r => r.Stage).DefaultIfEmpty(1).Max();

        // What the player says to themselves on getting stuck enough for a new stage, or "" with none newly open.
        public string ThoughtOn(BossClue before, BossClue now)
        {
            if (now == null || !now.Given || now.Open) return "";
            int stage = StageOf(now);
            return stage <= StageOf(before) ? "" : Hints.FirstOrDefault(h => h.Stage == stage && h.Think.Length > 0)?.Think ?? "";
        }

        // What the person has still to say to the player, the earliest first; null with nothing new.
        public BossHint Next(CharacterDefinition who, BossClue clue)
        {
            int heard = clue != null && clue.Heard.TryGetValue(who.Id, out int stage) ? stage : 0;
            int now = StageOf(clue);
            return Hints.FirstOrDefault(h => h.Who.Id == who.Id && h.Stage > heard && h.Stage <= now);
        }

        // What the player has heard, in the sheet's order.
        public IEnumerable<BossHint> HeardBy(BossClue clue) =>
            clue == null ? Enumerable.Empty<BossHint>() : Hints.Where(h => clue.Heard.TryGetValue(h.Who.Id, out int stage) && h.Stage <= stage);

        // The last thing the person told the player, or null.
        public BossHint LastFrom(CharacterDefinition who, BossClue clue) => HeardBy(clue).LastOrDefault(h => h.Who.Id == who.Id);

        // Those with something new to tell the player, each once.
        public IEnumerable<CharacterDefinition> ToAsk(BossClue clue) =>
            Hints.Select(h => h.Who).Distinct().Where(who => Next(who, clue) != null);

        // The goal list's lines on it (Docs/StoryReview.md 5.3): whom to ask; then what each said last, in their words,
        // and who has more to say; the way itself once known.
        public IReadOnlyList<string> Lines(BossClue clue)
        {
            if (clue != null && clue.Open) return new[] { Known };
            if (clue == null || clue.Heard.Count == 0) return new[] { Ask };
            var lines = Hints.Select(h => h.Who).Distinct().Select(who => LastFrom(who, clue)).Where(h => h != null).Select(h => $"{h.Who.Name}: \"{h.Note}\"").ToList();
            string fresh = string.Join(", ", ToAsk(clue).Where(who => !clue.Heard.ContainsKey(who.Id)).Select(who => who.Name));
            string again = string.Join(", ", ToAsk(clue).Where(who => clue.Heard.ContainsKey(who.Id)).Select(who => who.Name));
            if (again.Length > 0) lines.Add($"{again}에게 다시 물어보자");
            if (fresh.Length > 0) lines.Add($"{fresh}에게도 물어보자");
            return lines;
        }

        // The same in one short line for a low screen: who to ask now, or "" with no one.
        public string ShortLine(BossClue clue)
        {
            string ask = clue != null && clue.Open ? "" : string.Join(", ", ToAsk(clue).Select(who => who.Name));
            return ask.Length == 0 ? "" : $"{ask}에게 물어보기";
        }

        // Whether what the player has heard is plain enough to show the order (hint_rules.csv marks).
        public bool ShowsOrder(BossClue clue) => HeardBy(clue).Any(h => Rules.Any(r => r.Marks && r.Stage == h.Stage));
    }

    // What one player has found out of a boss's waking, and how long they have been at it. Kept in their save
    // (CharacterSave format 29) and told to their client (CluesMessage).
    public sealed class BossClue
    {
        // All of it told: one whose story was already past the asking when the hints came in (Docs/StoryReview.md 4.4).
        public bool All { get; internal set; }
        // The story step that asks for it was given to them: its people can be asked.
        public bool Given { get; internal set; }
        // It woke once with them there.
        public bool Woken { get; internal set; }
        // By person, the last stage of theirs heard.
        public SortedDictionary<string, int> Heard { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);
        // How long they have been at it since the step was given: the time in its arena while it sleeps, every visit added
        // up, or all their time in the game for a boss counted from the asking (BossHints.FromAsking).
        public long StuckTicks { get; internal set; }

        public bool Open => All || Woken;

        internal void Hear(BossHint hint) =>
            Heard[hint.Who.Id] = Math.Max(hint.Stage, Heard.TryGetValue(hint.Who.Id, out int stage) ? stage : 0);

        // The same bytes in the save and on the wire.
        internal static void Write(BinaryWriter w, IReadOnlyList<(string Boss, BossClue Clue)> clues)
        {
            int count = Math.Min(clues.Count, byte.MaxValue);
            w.Write((byte)count);
            foreach (var (boss, clue) in clues.Take(count))
            {
                w.Write(boss);
                w.Write((byte)((clue.All ? 1 : 0) | (clue.Woken ? 2 : 0) | (clue.Given ? 4 : 0)));
                w.Write(clue.StuckTicks);
                w.Write((byte)clue.Heard.Count);
                foreach (var pair in clue.Heard)
                {
                    w.Write(pair.Key);
                    w.Write((byte)pair.Value);
                }
            }
        }

        // counted: the save of format 28, which also kept the times out of turn and the game's days, no longer looked at.
        internal static List<(string Boss, BossClue Clue)> Read(BinaryReader r, bool counted = false)
        {
            var clues = new List<(string, BossClue)>();
            for (int count = r.ReadByte(); count > 0; count--)
            {
                string boss = r.ReadString();
                int flags = r.ReadByte();
                var clue = new BossClue
                {
                    All = (flags & 1) != 0,
                    Woken = (flags & 2) != 0,
                    Given = (flags & 4) != 0,
                };
                if (counted) r.ReadInt32();
                clue.StuckTicks = Math.Max(0, r.ReadInt64());
                if (counted) r.ReadBytes(8 + 4 + 8 + 8);
                for (int heard = r.ReadByte(); heard > 0; heard--) clue.Heard[r.ReadString()] = r.ReadByte();
                clues.Add((boss, clue));
            }
            return clues;
        }
    }

    // Reads Assets/_Project/Data/Bosses/boss_hints.csv and hint_rules.csv (format in Docs/BossEncounters.md 4절).
    public static class BossHintSheet
    {
        public const string File = "boss_hints.csv";
        public const string RulesFile = "hint_rules.csv";
        public const int Stages = 3;
        const string Everyone = "*";

        internal static List<BossHints> Parse(string csv, string rulesCsv, StoryData story, BossData bosses, List<string> errors)
        {
            var all = new List<BossHints>();
            if (string.IsNullOrWhiteSpace(csv)) return all;
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("boss", "when", "who", "lines", "note", "think");
            if (missing.Count > 0)
            {
                errors.Add($"{File}: 열이 없습니다: {string.Join(", ", missing)}");
                return all;
            }
            var said = new Dictionary<BossHints, List<BossHint>>();
            var seen = new Dictionary<BossHints, SortedDictionary<int, (string, string)>>();
            foreach (var row in table.Rows)
            {
                try
                {
                    string id = row["boss"];
                    if (id.Length == 0 || bosses != null && bosses.Bosses.All(b => b.Id != id)) throw new FormatException($"보스 '{id}'가 없습니다.");
                    var hints = all.FirstOrDefault(h => h.Boss == id);
                    if (hints == null)
                    {
                        all.Add(hints = new BossHints(id));
                        said[hints] = new List<BossHint>();
                        seen[hints] = new SortedDictionary<int, (string, string)>();
                    }
                    var lines = row["lines"].Split('|').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                    if (lines.Count == 0) throw new FormatException("lines가 비었습니다.");
                    switch (row["when"])
                    {
                        case "ask":
                            hints.Ask = lines[0];
                            break;
                        // see, see2, see3: a step of its waking each.
                        case string see when see.StartsWith("see", StringComparison.Ordinal):
                            int nth = see.Length == 3 ? 1 : SheetValues.ParseNumber(see.Substring(3), "see");
                            if (seen[hints].ContainsKey(nth)) throw new FormatException($"'{see}'가 두 번 있습니다.");
                            seen[hints][nth] = (lines[0], lines.Count > 1 ? lines[1] : "");
                            break;
                        case "known":
                            hints.Known = lines[0];
                            break;
                        default:
                            int stage = SheetValues.ParseNumber(row["when"], "when");
                            if (stage < 1 || stage > Stages) throw new FormatException($"when은 ask, see(see2, see3), known이나 1~{Stages}입니다.");
                            var who = story.Characters.FirstOrDefault(c => c.Id == row["who"]) ?? throw new FormatException($"인물 '{row["who"]}'가 {StorySheet.CharactersFile}에 없습니다.");
                            foreach (string line in lines) StoryMood.Check(line);
                            if (row["note"].Length == 0) throw new FormatException("note(퀘스트 창에 남는 한 줄)가 비었습니다.");
                            if (stage == 1 && row["think"].Length > 0) throw new FormatException("think(혼잣말)은 2단계부터 적습니다.");
                            if (said[hints].Any(h => h.Who == who && h.Stage == stage)) throw new FormatException($"'{who.Id}'의 {stage}단계가 두 번 있습니다.");
                            said[hints].Add(new BossHint(id, stage, who, lines, row["note"], row["think"]));
                            break;
                    }
                }
                catch (FormatException e)
                {
                    errors.Add($"{File} {row.Line}행: {e.Message}");
                }
            }
            var rules = Rules(rulesCsv, all, errors);
            foreach (var hints in all)
            {
                hints.Hints = said[hints].OrderBy(h => h.Stage).ToList();
                hints.Rules = rules.Where(r => r.Boss == hints.Boss || r.Boss == Everyone && !rules.Any(own => own.Boss == hints.Boss && own.Rule.Stage == r.Rule.Stage)).Select(r => r.Rule).ToList();
                hints.Sights = seen[hints].Values.ToList();
                var arena = bosses?.Bosses.FirstOrDefault(b => b.Id == hints.Boss)?.Arena;
                int clue = arena?.Clue ?? 0;
                hints.Step = clue > 0 ? clue - 1 : story.Steps.FirstOrDefault(s => s.Boss == hints.Boss)?.Index ?? -1;
                if (hints.Ask.Length == 0 || hints.Known.Length == 0) errors.Add($"{File}: '{hints.Boss}'에 ask, known 줄이 모두 있어야 합니다.");
                int steps = arena?.Wake == BossWake.Gimmick ? arena.Steps.Count : 0;
                if (arena != null && (seen[hints].Count != steps || !seen[hints].Keys.SequenceEqual(Enumerable.Range(1, steps))))
                    errors.Add($"{File}: '{hints.Boss}'의 see 줄은 깨우는 걸음마다 하나입니다(see, see2, …; 걸음 {steps}).");
                // Nobody waits asleep in the arena of a boss that fights whoever steps in: its time is from the asking.
                if (hints.Rules.Any(r => r.FromAsking != hints.FromAsking)) errors.Add($"{RulesFile}: '{hints.Boss}'의 단계마다 from이 다릅니다.");
                if (arena != null && steps == 0 && !hints.FromAsking) errors.Add($"{RulesFile}: '{hints.Boss}'는 들어가면 바로 싸우므로 from이 ask인 줄이 있어야 합니다.");
                if (!hints.Asked.Any()) errors.Add($"{File}: '{hints.Boss}'에 1단계 힌트가 없습니다.");
                if (hints.Step < 0) errors.Add($"{File}: '{hints.Boss}'를 부탁하는 이야기 단계가 없습니다.");
                foreach (var hint in hints.Hints.Where(h => h.Stage > 1 && hints.Rules.All(r => r.Stage != h.Stage)))
                    errors.Add($"{File}: '{hints.Boss}' {hint.Stage}단계의 기준이 {RulesFile}에 없습니다.");
                // Nothing else tells the player that someone has more to say.
                foreach (int stage in hints.Hints.Select(h => h.Stage).Distinct().Where(stage => stage > 1 && hints.Hints.All(h => h.Stage != stage || h.Think.Length == 0)))
                    errors.Add($"{File}: '{hints.Boss}' {stage}단계에 think(혼잣말)가 없습니다.");
            }
            return all;
        }

        static List<(string Boss, HintRule Rule)> Rules(string csv, List<BossHints> all, List<string> errors)
        {
            var rules = new List<(string Boss, HintRule Rule)>();
            if (string.IsNullOrWhiteSpace(csv)) return rules;
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("boss", "stage", "minutes", "from", "marks");
            if (missing.Count > 0)
            {
                errors.Add($"{RulesFile}: 열이 없습니다: {string.Join(", ", missing)}");
                return rules;
            }
            foreach (var row in table.Rows)
            {
                try
                {
                    string boss = row["boss"];
                    if (boss != Everyone && all.All(h => h.Boss != boss)) throw new FormatException($"'{boss}'는 {File}에 없습니다(모두에게는 {Everyone}).");
                    int stage = SheetValues.ParseNumber(row["stage"], "stage");
                    if (stage < 2 || stage > Stages) throw new FormatException($"stage는 2~{Stages}입니다(1단계는 처음부터 열린다).");
                    if (rules.Any(r => r.Boss == boss && r.Rule.Stage == stage)) throw new FormatException($"'{boss}' {stage}단계가 두 번 있습니다.");
                    float minutes = SheetValues.ParseDecimal(row["minutes"], "minutes");
                    if (minutes <= 0) throw new FormatException("minutes는 0보다 커야 합니다.");
                    string from = row["from"];
                    if (from.Length > 0 && from != "ask") throw new FormatException("from은 비우거나(아레나에 머문 시간) ask(부탁받은 때부터)입니다.");
                    rules.Add((boss, new HintRule(stage, minutes, row["marks"] == "yes", from == "ask")));
                }
                catch (FormatException e)
                {
                    errors.Add($"{RulesFile} {row.Line}행: {e.Message}");
                }
            }
            return rules;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Game.Core
{
    // What someone of the story knows of how a boss is woken (boss_hints.csv, Docs/BossEncounters.md 4절): said from the
    // stage of being stuck on, and the short line of it the goal list keeps.
    public sealed class BossHint
    {
        internal BossHint(string boss, int stage, CharacterDefinition who, IReadOnlyList<string> lines, string note)
        {
            Boss = boss;
            Stage = stage;
            Who = who;
            Lines = lines;
            Note = note;
        }

        public string Boss { get; }
        public int Stage { get; }
        public CharacterDefinition Who { get; }
        public IReadOnlyList<string> Lines { get; }
        public string Note { get; }
    }

    // When a player counts as stuck enough for a stage's words (hint_rules.csv): out of turn so many times, so many
    // minutes in the arena while it sleeps, so many of the game's days. 0 is not looked at. The numbers and how they
    // join are the sheet's alone, so they change without the code.
    public sealed class HintRule
    {
        internal HintRule(int stage, int fumbles, float minutes, float days, bool all, bool fromAsked, bool marks)
        {
            Stage = stage;
            Fumbles = fumbles;
            Minutes = minutes;
            Days = days;
            All = all;
            FromAsked = fromAsked;
            Marks = marks;
        }

        public int Stage { get; }
        public int Fumbles { get; }
        public float Minutes { get; }
        public float Days { get; }
        // Every one of them (match all), or any one (any).
        public bool All { get; }
        // Counted from the first hint heard (from asked) and not from the story step (from given).
        public bool FromAsked { get; }
        // Whether one who has heard this stage's words sees the order over the things (PropMark).
        public bool Marks { get; }

        public bool Met(BossClue clue)
        {
            if (clue == null || FromAsked && clue.Heard.Count == 0) return false;
            int fumbles = clue.Fumbles - (FromAsked ? clue.AskedFumbles : 0);
            float minutes = (clue.ArenaTicks - (FromAsked ? clue.AskedArenaTicks : 0)) / (60f * World.TicksPerSecond);
            float days = (clue.Waited - (FromAsked ? clue.AskedWaited : 0)) / (float)Calendar.TicksPerDay;
            var asked = new List<bool>();
            if (Fumbles > 0) asked.Add(fumbles >= Fumbles);
            if (Minutes > 0) asked.Add(minutes >= Minutes);
            if (Days > 0) asked.Add(days >= Days);
            return asked.Count > 0 && (All ? asked.All(met => met) : asked.Any(met => met));
        }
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
        // What can be seen of it: before anything is done, and with how many are done ("켜진 촛대 {0}/{1}").
        public string See { get; internal set; } = "";
        public string SeeSome { get; internal set; } = "";
        public string Known { get; internal set; } = "";
        // In stage order, and the sheet's within one.
        public IReadOnlyList<BossHint> Hints { get; internal set; } = Array.Empty<BossHint>();
        public IReadOnlyList<HintRule> Rules { get; internal set; } = Array.Empty<HintRule>();

        // Those to ask first, each once.
        public IEnumerable<CharacterDefinition> Asked => Hints.Where(h => h.Stage == 1).Select(h => h.Who);

        public string SeenWith(int done, int total) =>
            done <= 0 || SeeSome.Length == 0 ? See : string.Format(System.Globalization.CultureInfo.InvariantCulture, SeeSome, done, total);

        // How stuck the player is: the highest stage whose rule is met, 1 from the start.
        public int StageOf(BossClue clue) => Rules.Where(r => r.Met(clue)).Select(r => r.Stage).DefaultIfEmpty(1).Max();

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
    // (CharacterSave format 28) and told to their client (CluesMessage).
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
        public int Fumbles { get; internal set; }
        // How long they have stood in its arena while it sleeps, and how much of the game's clock has gone by since the
        // step was given.
        public long ArenaTicks { get; internal set; }
        public long Waited { get; internal set; }
        // The three as they were when the first hint was heard (hint_rules.csv from).
        public int AskedFumbles { get; internal set; }
        public long AskedArenaTicks { get; internal set; }
        public long AskedWaited { get; internal set; }

        public bool Open => All || Woken;

        internal void Hear(BossHint hint)
        {
            if (Heard.Count == 0)
            {
                AskedFumbles = Fumbles;
                AskedArenaTicks = ArenaTicks;
                AskedWaited = Waited;
            }
            Heard[hint.Who.Id] = Math.Max(hint.Stage, Heard.TryGetValue(hint.Who.Id, out int stage) ? stage : 0);
        }

        // The same bytes in the save and on the wire.
        internal static void Write(BinaryWriter w, IReadOnlyList<(string Boss, BossClue Clue)> clues)
        {
            int count = Math.Min(clues.Count, byte.MaxValue);
            w.Write((byte)count);
            foreach (var (boss, clue) in clues.Take(count))
            {
                w.Write(boss);
                w.Write((byte)((clue.All ? 1 : 0) | (clue.Woken ? 2 : 0) | (clue.Given ? 4 : 0)));
                w.Write(clue.Fumbles);
                w.Write(clue.ArenaTicks);
                w.Write(clue.Waited);
                w.Write(clue.AskedFumbles);
                w.Write(clue.AskedArenaTicks);
                w.Write(clue.AskedWaited);
                w.Write((byte)clue.Heard.Count);
                foreach (var pair in clue.Heard)
                {
                    w.Write(pair.Key);
                    w.Write((byte)pair.Value);
                }
            }
        }

        internal static List<(string Boss, BossClue Clue)> Read(BinaryReader r)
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
                    Fumbles = Math.Max(0, r.ReadInt32()),
                    ArenaTicks = Math.Max(0, r.ReadInt64()),
                    Waited = Math.Max(0, r.ReadInt64()),
                    AskedFumbles = Math.Max(0, r.ReadInt32()),
                    AskedArenaTicks = Math.Max(0, r.ReadInt64()),
                    AskedWaited = Math.Max(0, r.ReadInt64()),
                };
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
            var missing = table.MissingColumns("boss", "when", "who", "lines", "note");
            if (missing.Count > 0)
            {
                errors.Add($"{File}: 열이 없습니다: {string.Join(", ", missing)}");
                return all;
            }
            var said = new Dictionary<BossHints, List<BossHint>>();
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
                    }
                    var lines = row["lines"].Split('|').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
                    if (lines.Count == 0) throw new FormatException("lines가 비었습니다.");
                    switch (row["when"])
                    {
                        case "ask":
                            hints.Ask = lines[0];
                            break;
                        case "see":
                            hints.See = lines[0];
                            hints.SeeSome = lines.Count > 1 ? lines[1] : "";
                            break;
                        case "known":
                            hints.Known = lines[0];
                            break;
                        default:
                            int stage = SheetValues.ParseNumber(row["when"], "when");
                            if (stage < 1 || stage > Stages) throw new FormatException($"when은 ask, see, known이나 1~{Stages}입니다.");
                            var who = story.Characters.FirstOrDefault(c => c.Id == row["who"]) ?? throw new FormatException($"인물 '{row["who"]}'가 {StorySheet.CharactersFile}에 없습니다.");
                            foreach (string line in lines) StoryMood.Check(line);
                            if (row["note"].Length == 0) throw new FormatException("note(퀘스트 창에 남는 한 줄)가 비었습니다.");
                            if (said[hints].Any(h => h.Who == who && h.Stage == stage)) throw new FormatException($"'{who.Id}'의 {stage}단계가 두 번 있습니다.");
                            said[hints].Add(new BossHint(id, stage, who, lines, row["note"]));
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
                int clue = bosses?.Bosses.FirstOrDefault(b => b.Id == hints.Boss)?.Arena?.Clue ?? 0;
                hints.Step = clue > 0 ? clue - 1 : story.Steps.FirstOrDefault(s => s.Boss == hints.Boss)?.Index ?? -1;
                if (hints.Ask.Length == 0 || hints.See.Length == 0 || hints.Known.Length == 0) errors.Add($"{File}: '{hints.Boss}'에 ask, see, known 줄이 모두 있어야 합니다.");
                if (!hints.Asked.Any()) errors.Add($"{File}: '{hints.Boss}'에 1단계 힌트가 없습니다.");
                if (hints.Step < 0) errors.Add($"{File}: '{hints.Boss}'를 부탁하는 이야기 단계가 없습니다.");
                foreach (var hint in hints.Hints.Where(h => h.Stage > 1 && hints.Rules.All(r => r.Stage != h.Stage)))
                    errors.Add($"{File}: '{hints.Boss}' {hint.Stage}단계의 기준이 {RulesFile}에 없습니다.");
            }
            return all;
        }

        static List<(string Boss, HintRule Rule)> Rules(string csv, List<BossHints> all, List<string> errors)
        {
            var rules = new List<(string Boss, HintRule Rule)>();
            if (string.IsNullOrWhiteSpace(csv)) return rules;
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("boss", "stage", "fumbles", "minutes", "days", "match", "from", "marks");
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
                    int fumbles = row["fumbles"].Length == 0 ? 0 : SheetValues.ParseNumber(row["fumbles"], "fumbles");
                    float minutes = row["minutes"].Length == 0 ? 0 : SheetValues.ParseDecimal(row["minutes"], "minutes");
                    float days = row["days"].Length == 0 ? 0 : SheetValues.ParseDecimal(row["days"], "days");
                    if (fumbles < 0 || minutes < 0 || days < 0) throw new FormatException("fumbles, minutes, days는 0보다 작을 수 없습니다.");
                    if (fumbles == 0 && minutes == 0 && days == 0) throw new FormatException("fumbles, minutes, days 가운데 하나는 적어야 합니다.");
                    rules.Add((boss, new HintRule(stage, fumbles, minutes, days, OneOf(row, "match", "any", "all"), OneOf(row, "from", "given", "asked"), row["marks"] == "yes")));
                }
                catch (FormatException e)
                {
                    errors.Add($"{RulesFile} {row.Line}행: {e.Message}");
                }
            }
            return rules;
        }

        // Whether the column holds the second word; blank is the first.
        static bool OneOf(CsvRow row, string column, string first, string second)
        {
            string text = row[column];
            if (text.Length > 0 && text != first && text != second) throw new FormatException($"{column}은 {first}나 {second}입니다.");
            return text == second;
        }
    }
}

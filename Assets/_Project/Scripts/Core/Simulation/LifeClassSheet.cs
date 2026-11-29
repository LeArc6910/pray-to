using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // The life classes (Docs/ClassW0.md W0d, Docs/ClassOverhaul.md 3절): two chosen apart from the combat classes, any
    // time; each grows from its own actions (not the character's level) to level 10, opening its six skills at levels
    // 1, 2, 4, 6, 8 and 10. The life skills of before (farming, fishing, mining, cooking; World.Life.cs) stay as they
    // are for everyone. W0 is the frame: the sheets, the choosing, the experience; what each skill does comes in W1.
    public sealed class LifeClassDefinition
    {
        readonly List<LifeSkillDefinition> _skills = new List<LifeSkillDefinition>();

        internal LifeClassDefinition(string id, string name, string description, IReadOnlyList<string> actions)
        {
            Id = id;
            Name = name;
            Description = description;
            Actions = actions;
        }

        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        // The actions it grows from (LifeClassRules.Actions).
        public IReadOnlyList<string> Actions { get; }
        public IReadOnlyList<LifeSkillDefinition> Skills => _skills;
        // Its place in the sheet, which the network and the saves name it by.
        public int Index { get; internal set; }

        internal void Add(LifeSkillDefinition skill) => _skills.Add(skill);
    }

    public sealed class LifeSkillDefinition
    {
        internal LifeSkillDefinition(string id, string name, LifeClassDefinition owner, int level, string description)
        {
            Id = id;
            Name = name;
            Class = owner;
            Level = level;
            Description = description;
        }

        public string Id { get; }
        public string Name { get; }
        public LifeClassDefinition Class { get; }
        // The life class level it opens at.
        public int Level { get; }
        public string Description { get; }
    }

    public static class LifeClassRules
    {
        public const string ClassesFile = "life_classes.csv";
        public const string SkillsFile = "life_skills.csv";
        public const int Slots = 2;
        public const int MaxLevel = 10;
        public const int SkillsPerClass = 6;
        // The levels the six skills open at.
        public static readonly int[] SkillLevels = { 1, 2, 4, 6, 8, 10 };
        // Coins to give a chosen life class up for another (taking one into an empty slot is free).
        public const int ChangeCoins = 200;

        // The actions experience comes from (life_classes.csv actions), and what one of each is worth.
        public const string Brew = "brew";
        public const string Herb = "herb";
        public const string Doll = "doll";
        public const string Machine = "machine";
        public const string Cook = "cook";
        public const string Anvil = "anvil";
        public const string Explore = "explore";
        public const string Dungeon = "dungeon";
        public static readonly IReadOnlyList<string> Actions = new[] { Brew, Herb, Doll, Machine, Cook, Anvil, Explore, Dungeon };

        public static int WorthOf(string action) => action switch
        {
            Dungeon => 60,
            Anvil => 12,
            Machine => 10,
            Brew or Cook or Doll => 8,
            Explore => 2,
            _ => 3,
        };

        // Experience to have reached the level: 0, 60, 180, 360 … 2700 for level 10 (a few evenings of its work).
        public static int TotalFor(int level) => 30 * (Math.Clamp(level, 1, MaxLevel) - 1) * Math.Clamp(level, 1, MaxLevel);

        public static int LevelOf(int experience)
        {
            int level = 1;
            while (level < MaxLevel && experience >= TotalFor(level + 1)) level++;
            return level;
        }

        // How far through its level (0 to 1; 1 at the top).
        public static float Progress(int experience)
        {
            int level = LevelOf(experience);
            if (level >= MaxLevel) return 1;
            return (experience - TotalFor(level)) / (float)Math.Max(1, TotalFor(level + 1) - TotalFor(level));
        }
    }

    public sealed class LifeClassData
    {
        internal LifeClassData(List<LifeClassDefinition> classes, List<LifeSkillDefinition> skills, List<string> errors)
        {
            Classes = classes;
            Skills = skills;
            Errors = errors;
        }

        public static readonly LifeClassData Empty = new LifeClassData(new List<LifeClassDefinition>(), new List<LifeSkillDefinition>(), new List<string>());

        public IReadOnlyList<LifeClassDefinition> Classes { get; }
        public IReadOnlyList<LifeSkillDefinition> Skills { get; }
        public IReadOnlyList<string> Errors { get; }
        public bool Success => Errors.Count == 0;

        public LifeClassDefinition Find(string id) => Classes.FirstOrDefault(c => c.Id == id);
    }

    public static class LifeClassSheet
    {
        // life_classes.csv: id, name, description, actions (| between, LifeClassRules.Actions). life_skills.csv: id, name,
        // class, level (1, 2, 4, 6, 8, 10 in order), description. Six skills a class at most.
        public static LifeClassData Parse(string classesCsv, string skillsCsv)
        {
            var errors = new List<string>();
            var classes = new List<LifeClassDefinition>();
            var skills = new List<LifeSkillDefinition>();
            if (string.IsNullOrWhiteSpace(classesCsv)) return new LifeClassData(classes, skills, errors);

            var table = CsvTable.Read(classesCsv);
            var missing = table.MissingColumns("id", "name", "description", "actions");
            if (missing.Count > 0) errors.Add($"{LifeClassRules.ClassesFile}: 열이 없습니다: {string.Join(", ", missing)}");
            else
            {
                foreach (var row in table.Rows)
                {
                    Try(LifeClassRules.ClassesFile, row, errors, () =>
                    {
                        string id = row["id"];
                        if (!SheetValues.IsValidId(id)) throw new FormatException($"id '{id}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
                        if (classes.Any(c => c.Id == id)) throw new FormatException($"id '{id}'가 이미 있습니다.");
                        if (row["name"].Length == 0) throw new FormatException("name이 비어 있습니다.");
                        var actions = row["actions"].Split('|').Select(a => a.Trim()).Where(a => a.Length > 0).ToList();
                        if (actions.Count == 0) throw new FormatException("actions가 비어 있습니다.");
                        foreach (string action in actions)
                        {
                            if (!LifeClassRules.Actions.Contains(action))
                                throw new FormatException($"행동 '{action}'이 없습니다({string.Join(", ", LifeClassRules.Actions)}).");
                        }
                        classes.Add(new LifeClassDefinition(id, row["name"], row["description"], actions) { Index = classes.Count });
                    });
                }
            }

            if (string.IsNullOrWhiteSpace(skillsCsv)) return new LifeClassData(classes, skills, errors);
            var skillTable = CsvTable.Read(skillsCsv);
            missing = skillTable.MissingColumns("id", "name", "class", "level", "description");
            if (missing.Count > 0)
            {
                errors.Add($"{LifeClassRules.SkillsFile}: 열이 없습니다: {string.Join(", ", missing)}");
                return new LifeClassData(classes, skills, errors);
            }
            foreach (var row in skillTable.Rows)
            {
                Try(LifeClassRules.SkillsFile, row, errors, () =>
                {
                    string id = row["id"];
                    if (!SheetValues.IsValidId(id)) throw new FormatException($"id '{id}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
                    if (skills.Any(s => s.Id == id)) throw new FormatException($"id '{id}'가 이미 있습니다.");
                    var owner = classes.FirstOrDefault(c => c.Id == row["class"])
                        ?? throw new FormatException($"생활 클래스 '{row["class"]}'가 {LifeClassRules.ClassesFile}에 없습니다.");
                    if (owner.Skills.Count >= LifeClassRules.SkillsPerClass)
                        throw new FormatException($"'{owner.Id}'의 스킬이 {LifeClassRules.SkillsPerClass}개를 넘습니다.");
                    if (!int.TryParse(row["level"], out int level)) throw new FormatException($"level '{row["level"]}'은 정수가 아닙니다.");
                    int expected = LifeClassRules.SkillLevels[owner.Skills.Count];
                    if (level != expected) throw new FormatException($"'{owner.Id}'의 {owner.Skills.Count + 1}번째 스킬은 level {expected}입니다.");
                    var skill = new LifeSkillDefinition(id, row["name"], owner, level, row["description"]);
                    owner.Add(skill);
                    skills.Add(skill);
                });
            }
            return new LifeClassData(classes, skills, errors);
        }

        static void Try(string file, CsvRow row, List<string> errors, Action read)
        {
            try
            {
                read();
            }
            catch (FormatException e)
            {
                errors.Add($"{file} {row.Line}행: {e.Message}");
            }
        }
    }
}

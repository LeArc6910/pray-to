using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a life skill's level bonus or passive does (Docs/LifeSkills.md). Named in the sheets in snake_case
    // (extra_crop); the same effect from several places adds up (World.LifeEffect).
    public enum LifeEffect
    {
        ExtraCrop,
        CropPrice,
        SeedChance,
        Fishing,
        FishHold,
        FishTreasure,
        FishDouble,
        BaitKeep,
        ExtraDish,
        DishPrice,
        FoodTime,
        RefineDiscount,
        SalvageBonus,
        CraftRarity,
        MachineExtra,
        TurretDamage,
        BrewExtra,
        PotionPower,
        PotionCooldown,
        DigSpeed,
        OreExtra,
        OreRune,
        MoveSpeed,
        RecallSpeed,
        FindDouble,
        MinionDamage,
        MinionHealth,
        PetExp,
    }

    // A life skill as life_skills.csv tells it: its name and the bonus each level above the first gives.
    public sealed class LifeSkillDefinition
    {
        readonly List<LifePassiveDefinition> _passives = new List<LifePassiveDefinition>();

        internal LifeSkillDefinition(LifeSkill skill, string name, LifeEffect bonus, int perLevel, string description)
        {
            Skill = skill;
            Name = name;
            Bonus = bonus;
            PerLevel = perLevel;
            Description = description;
        }

        public LifeSkill Skill { get; }
        public string Id => LifeSkillSheet.IdOf(Skill);
        public string Name { get; }
        public LifeEffect Bonus { get; }
        // Tenths of a percent a level.
        public int PerLevel { get; }
        public string Description { get; }
        // Its passives, by level.
        public IReadOnlyList<LifePassiveDefinition> Passives => _passives;

        // The bonus at a level, percent: nothing at level 1.
        public float BonusAt(int level) => (Math.Clamp(level, 1, LifeSkills.MaxLevel) - 1) * PerLevel / 10f;

        internal void Add(LifePassiveDefinition passive)
        {
            _passives.Add(passive);
            _passives.Sort((a, b) => a.Level.CompareTo(b.Level));
        }
    }

    // A passive a life skill opens at its level (20, 40, 60, 80, 100), for everyone who gets there.
    public sealed class LifePassiveDefinition
    {
        internal LifePassiveDefinition(string id, string name, LifeSkill skill, int level, LifeEffect effect, int value, string description)
        {
            Id = id;
            Name = name;
            Skill = skill;
            Level = level;
            Effect = effect;
            Value = value;
            Description = description;
        }

        public string Id { get; }
        public string Name { get; }
        public LifeSkill Skill { get; }
        public int Level { get; }
        public LifeEffect Effect { get; }
        public int Value { get; }
        public string Description { get; }
    }

    public sealed class LifeSkillData
    {
        internal LifeSkillData(List<LifeSkillDefinition> skills, List<LifePassiveDefinition> passives, List<string> errors)
        {
            Skills = skills;
            Passives = passives;
            Errors = errors;
        }

        public static readonly LifeSkillData Empty = new LifeSkillData(new List<LifeSkillDefinition>(), new List<LifePassiveDefinition>(), new List<string>());

        // In the sheet's order, which is the order the screen shows them in.
        public IReadOnlyList<LifeSkillDefinition> Skills { get; }
        public IReadOnlyList<LifePassiveDefinition> Passives { get; }
        public IReadOnlyList<string> Errors { get; }
        public bool Success => Errors.Count == 0;

        public LifeSkillDefinition Find(LifeSkill skill) => Skills.FirstOrDefault(s => s.Skill == skill);

        // The passive the skill opens at exactly that level, or null.
        public LifePassiveDefinition PassiveAt(LifeSkill skill, int level) => Find(skill)?.Passives.FirstOrDefault(p => p.Level == level);

        // The sum of an effect at these levels, percent (seconds for fish_hold): the level bonuses of it and the passives
        // open that are of it. The host's World.LifeBonus and the client's view both use it, so they agree.
        public float BonusOf(Func<LifeSkill, int> levelOf, LifeEffect effect)
        {
            float sum = 0;
            foreach (var skill in Skills)
            {
                int level = levelOf(skill.Skill);
                if (skill.Bonus == effect) sum += skill.BonusAt(level);
                foreach (var passive in skill.Passives)
                {
                    if (passive.Level > level) break;
                    if (passive.Effect == effect) sum += passive.Value;
                }
            }
            return sum;
        }

        // The passives open at a level of the skill.
        public IEnumerable<LifePassiveDefinition> OpenAt(LifeSkill skill, int level) =>
            Find(skill)?.Passives.Where(p => p.Level <= level) ?? Enumerable.Empty<LifePassiveDefinition>();
    }

    // How the screens say a life effect: "캐는 속도 +7.6%", "모루 정수 값 -15%", "낚아챌 시간 +1초".
    public static class LifeText
    {
        public static string NameOf(LifeEffect effect) => effect switch
        {
            LifeEffect.ExtraCrop => "작물 하나 더",
            LifeEffect.CropPrice => "작물 판매가",
            LifeEffect.SeedChance => "씨앗 받기",
            LifeEffect.Fishing => "입질·잡는 칸",
            LifeEffect.FishHold => "낚아챌 시간",
            LifeEffect.FishTreasure => "낚시 보물",
            LifeEffect.FishDouble => "두 마리",
            LifeEffect.BaitKeep => "미끼 남기기",
            LifeEffect.ExtraDish => "요리 하나 더",
            LifeEffect.DishPrice => "요리 판매가",
            LifeEffect.FoodTime => "음식 버프 시간",
            LifeEffect.RefineDiscount => "모루 정수 값",
            LifeEffect.SalvageBonus => "분해 정수",
            LifeEffect.CraftRarity => "고급 장비",
            LifeEffect.MachineExtra => "기계 하나 더",
            LifeEffect.TurretDamage => "포탑 피해",
            LifeEffect.BrewExtra => "물약 하나 더",
            LifeEffect.PotionPower => "물약 채우는 양",
            LifeEffect.PotionCooldown => "물약 재사용 대기시간",
            LifeEffect.DigSpeed => "캐는 속도",
            LifeEffect.OreExtra => "광석 하나 더",
            LifeEffect.OreRune => "광맥 룬",
            LifeEffect.MoveSpeed => "이동 속도",
            LifeEffect.RecallSpeed => "귀환 시간",
            LifeEffect.FindDouble => "보상 두 번",
            LifeEffect.MinionDamage => "소환수·펫 피해",
            LifeEffect.MinionHealth => "소환수 생명력",
            _ => "펫 경험치",
        };

        // Whether the effect takes away (a cost or a wait) rather than adds.
        public static bool IsCut(LifeEffect effect) =>
            effect is LifeEffect.RefineDiscount or LifeEffect.PotionCooldown or LifeEffect.RecallSpeed;

        public static string Amount(LifeEffect effect, float value)
        {
            string number = Math.Round(value, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            return effect == LifeEffect.FishHold ? $"+{number}초" : IsCut(effect) ? $"-{number}%" : $"+{number}%";
        }

        public static string Of(LifeEffect effect, float value) => $"{NameOf(effect)} {Amount(effect, value)}";
    }

    public static class LifeSkillSheet
    {
        public const string SkillsFile = "life_skills.csv";
        public const string PassivesFile = "life_passives.csv";

        public static string IdOf(LifeSkill skill) => skill.ToString().ToLowerInvariant();

        public static bool TryParseSkill(string id, out LifeSkill skill) =>
            Enum.TryParse(id, true, out skill) && Enum.IsDefined(typeof(LifeSkill), skill) && IdOf(skill) == id;

        public static bool TryParseEffect(string name, out LifeEffect effect) =>
            Enum.TryParse(name.Replace("_", ""), true, out effect) && Enum.IsDefined(typeof(LifeEffect), effect) && NameOf(effect) == name;

        // extra_crop for ExtraCrop.
        public static string NameOf(LifeEffect effect) =>
            string.Concat(effect.ToString().Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));

        // life_skills.csv: id (LifeSkill, each once), name, bonus (LifeEffect), per_level (tenths of a percent),
        // description. life_passives.csv: id, name, skill, level (a multiple of LifeSkills.PassiveEvery, once a skill),
        // effect, value, description.
        public static LifeSkillData Parse(string skillsCsv, string passivesCsv)
        {
            var errors = new List<string>();
            var skills = new List<LifeSkillDefinition>();
            var passives = new List<LifePassiveDefinition>();
            if (string.IsNullOrWhiteSpace(skillsCsv)) return new LifeSkillData(skills, passives, errors);

            var table = CsvTable.Read(skillsCsv);
            var missing = table.MissingColumns("id", "name", "bonus", "per_level", "description");
            if (missing.Count > 0) errors.Add($"{SkillsFile}: 열이 없습니다: {string.Join(", ", missing)}");
            else
            {
                foreach (var row in table.Rows)
                {
                    Try(SkillsFile, row, errors, () =>
                    {
                        if (!TryParseSkill(row["id"], out var skill))
                            throw new FormatException($"생활 스킬 '{row["id"]}'이 없습니다({string.Join(", ", Enum.GetValues(typeof(LifeSkill)).Cast<LifeSkill>().Select(IdOf))}).");
                        if (skills.Any(s => s.Skill == skill)) throw new FormatException($"id '{row["id"]}'가 이미 있습니다.");
                        if (row["name"].Length == 0) throw new FormatException("name이 비어 있습니다.");
                        if (!TryParseEffect(row["bonus"], out var bonus)) throw new FormatException($"효과 '{row["bonus"]}'이 없습니다.");
                        int perLevel = SheetValues.ParseNumber(row["per_level"], "per_level");
                        skills.Add(new LifeSkillDefinition(skill, row["name"], bonus, perLevel, row["description"]));
                    });
                }
            }

            if (string.IsNullOrWhiteSpace(passivesCsv)) return new LifeSkillData(skills, passives, errors);
            var passiveTable = CsvTable.Read(passivesCsv);
            missing = passiveTable.MissingColumns("id", "name", "skill", "level", "effect", "value", "description");
            if (missing.Count > 0)
            {
                errors.Add($"{PassivesFile}: 열이 없습니다: {string.Join(", ", missing)}");
                return new LifeSkillData(skills, passives, errors);
            }
            foreach (var row in passiveTable.Rows)
            {
                Try(PassivesFile, row, errors, () =>
                {
                    string id = row["id"];
                    if (!SheetValues.IsValidId(id)) throw new FormatException($"id '{id}'에는 영문, 숫자, _, -만 쓸 수 있습니다.");
                    if (passives.Any(p => p.Id == id)) throw new FormatException($"id '{id}'가 이미 있습니다.");
                    if (row["name"].Length == 0) throw new FormatException("name이 비어 있습니다.");
                    var owner = TryParseSkill(row["skill"], out var skill) ? skills.FirstOrDefault(s => s.Skill == skill) : null;
                    if (owner == null) throw new FormatException($"skill '{row["skill"]}'이 {SkillsFile}에 없습니다.");
                    int level = SheetValues.ParseNumber(row["level"], "level");
                    if (level < LifeSkills.PassiveEvery || level > LifeSkills.MaxLevel || level % LifeSkills.PassiveEvery != 0)
                        throw new FormatException($"level은 {LifeSkills.PassiveEvery}의 배수(최대 {LifeSkills.MaxLevel})여야 합니다.");
                    if (owner.Passives.Any(p => p.Level == level)) throw new FormatException($"{owner.Name}의 {level}레벨 패시브가 이미 있습니다.");
                    if (!TryParseEffect(row["effect"], out var effect)) throw new FormatException($"효과 '{row["effect"]}'이 없습니다.");
                    int value = SheetValues.ParseNumber(row["value"], "value");
                    var passive = new LifePassiveDefinition(id, row["name"], skill, level, effect, value, row["description"]);
                    owner.Add(passive);
                    passives.Add(passive);
                });
            }
            return new LifeSkillData(skills, passives, errors);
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

using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // How hard a world is (Docs/Difficulty.md 난이도 고르기, 2026-12-03): chosen when the world is made, kept in its save
    // and told to whoever joins. Easy is the game as it was before there was a choice; an old save is easy.
    public enum WorldDifficulty : byte
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
    }

    // One row of difficulty.csv: how many times its sheet's health every monster and boss has, and how many times its
    // sheet's damage every blow of theirs deals.
    public sealed class DifficultyLevel
    {
        public DifficultyLevel(WorldDifficulty difficulty, string name, float health, float damage)
        {
            Difficulty = difficulty;
            Name = name ?? "";
            Health = health;
            Damage = damage;
        }

        public WorldDifficulty Difficulty { get; }
        public string Name { get; }
        public float Health { get; }
        public float Damage { get; }
    }

    public sealed class DifficultyData
    {
        public DifficultyData(IReadOnlyList<DifficultyLevel> levels, IReadOnlyList<string> errors)
        {
            Levels = levels;
            Errors = errors;
        }

        public IReadOnlyList<DifficultyLevel> Levels { get; }
        public IReadOnlyList<string> Errors { get; }
        public bool Success => Errors.Count == 0;

        // The row of a difficulty; one the sheet leaves out is the design's (DifficultySheet.Default).
        public DifficultyLevel Of(WorldDifficulty difficulty) =>
            Levels.FirstOrDefault(l => l.Difficulty == difficulty) ?? DifficultySheet.Default.Levels.First(l => l.Difficulty == difficulty);
    }

    // Reads Assets/_Project/Data/World/difficulty.csv (format in Docs/Codebase.md 시트 형식, Docs/Difficulty.md 난이도 고르기).
    public static class DifficultySheet
    {
        public const string File = "difficulty.csv";

        // The table as the person chose it (2026-12-03), for a game that did not read the sheet (tests, sims, an older asset).
        public static readonly DifficultyData Default = new DifficultyData(new[]
        {
            new DifficultyLevel(WorldDifficulty.Easy, "쉬움", 1.0f, 1.0f),
            new DifficultyLevel(WorldDifficulty.Normal, "보통", 1.5f, 1.1f),
            new DifficultyLevel(WorldDifficulty.Hard, "어려움", 2.5f, 1.3f),
        }, Array.Empty<string>());

        // The table the game plays by: the sheet once the game read it (GameRoot), else Default. The same on the host
        // and every client, as every sheet is.
        public static DifficultyData Current { get; private set; } = Default;

        public static void Use(DifficultyData data) => Current = data != null && data.Success && data.Levels.Count > 0 ? data : Default;

        // Every difficulty in order, for the new world page's choice.
        public static IReadOnlyList<WorldDifficulty> All { get; } = new[] { WorldDifficulty.Easy, WorldDifficulty.Normal, WorldDifficulty.Hard };

        // A saved or sent byte as a difficulty; one this game does not know is easy.
        public static WorldDifficulty FromByte(int value) => value is >= 0 and <= (int)WorldDifficulty.Hard ? (WorldDifficulty)value : WorldDifficulty.Easy;

        public static DifficultyData Parse(string csv)
        {
            var errors = new List<string>();
            var levels = new List<DifficultyLevel>();
            if (string.IsNullOrWhiteSpace(csv)) return new DifficultyData(levels, errors);
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("difficulty", "name", "health", "damage");
            if (missing.Count > 0)
            {
                errors.Add($"{File}: 열이 없습니다: {string.Join(", ", missing)}");
                return new DifficultyData(levels, errors);
            }
            foreach (var row in table.Rows)
            {
                try
                {
                    var difficulty = SheetValues.ParseEnum<WorldDifficulty>(row["difficulty"], "difficulty");
                    if (levels.Any(l => l.Difficulty == difficulty)) throw new FormatException($"difficulty '{row["difficulty"]}'가 두 번 있습니다.");
                    float health = SheetValues.ParseDecimal(row["health"], "health");
                    float damage = SheetValues.ParseDecimal(row["damage"], "damage");
                    if (health <= 0 || damage <= 0) throw new FormatException("health와 damage는 0보다 커야 합니다.");
                    levels.Add(new DifficultyLevel(difficulty, row["name"], health, damage));
                }
                catch (FormatException e)
                {
                    errors.Add($"{File} {row.Line}행: {e.Message}");
                }
            }
            return new DifficultyData(levels, errors);
        }
    }
}

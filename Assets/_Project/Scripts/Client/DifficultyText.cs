using System.Globalization;
using Game.Core;

namespace Game.Client
{
    // How a world's difficulty reads on the screens (Docs/Difficulty.md 난이도 고르기): its name, and what it does to the
    // monsters. The numbers are the sheet's (DifficultySheet.Current); the rule itself is Core's.
    internal static class DifficultyText
    {
        public static string Key(WorldDifficulty difficulty) => difficulty.ToString().ToLowerInvariant();

        public static string Name(WorldDifficulty difficulty)
        {
            var level = DifficultySheet.Current.Of(difficulty);
            return Strings.T("difficulty." + Key(difficulty), level.Name);
        }

        // "몬스터 체력 1.5배 · 공격력 1.1배", or for easy (nothing changed) the words that say so.
        public static string Effect(WorldDifficulty difficulty)
        {
            var level = DifficultySheet.Current.Of(difficulty);
            if (level.Health == 1 && level.Damage == 1) return Strings.T("difficulty.as_sheet", "몬스터 생명력·공격력 그대로");
            return string.Format(Strings.T("difficulty.effect", "몬스터 생명력 {0}배 · 공격력 {1}배"), Times(level.Health), Times(level.Damage));
        }

        // "보통 — 몬스터 체력 1.5배 · 공격력 1.1배".
        public static string Line(WorldDifficulty difficulty) => Name(difficulty) + " — " + Effect(difficulty);

        static string Times(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}

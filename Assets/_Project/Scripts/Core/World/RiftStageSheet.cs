using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // One stage of the rift defense (Docs/RiftDefense.md 6절 단계표): how much stronger and more its monsters are, how
    // many of them come as elites, and what the end chest holds for each player.
    public sealed class RiftStage
    {
        public RiftStage(int stage, float health, float damage, float count, int elitePercent, int gear, int rare, int epic, int runes, bool oldAffix, int bonusPercent, int rebuilds)
        {
            Stage = stage;
            Health = health;
            Damage = damage;
            Count = count;
            ElitePercent = elitePercent;
            Gear = gear;
            Rare = rare;
            Epic = epic;
            Runes = runes;
            OldAffix = oldAffix;
            BonusPercent = bonusPercent;
            Rebuilds = rebuilds;
        }

        public int Stage { get; }
        // Against a monster of the rift's level: its health, its hits and how many come.
        public float Health { get; }
        public float Damage { get; }
        public float Count { get; }
        // How many of a wave's monsters (out of a hundred) come as elites.
        public int ElitePercent { get; }
        // Pieces of gear in each player's chest; how many of them at least rare, and at least epic (the rest uncommon or
        // better); runes and support crystals.
        public int Gear { get; }
        public int Rare { get; }
        public int Epic { get; }
        public int Runes { get; }
        // From stage 7: one of the old rift's four affixes at random, and this much more reward.
        public bool OldAffix { get; }
        public int BonusPercent { get; }
        // How many things each player of the party may put down after the challenge (between waves), all of the party's
        // from one pool (D8: the spares a run holds, so a bag of machines does not hold every stage, 12절).
        public int Rebuilds { get; }
    }

    public sealed class RiftStageData
    {
        public RiftStageData(IReadOnlyList<RiftStage> stages, IReadOnlyList<string> errors)
        {
            Stages = stages;
            Errors = errors;
        }

        public IReadOnlyList<RiftStage> Stages { get; }
        public IReadOnlyList<string> Errors { get; }
        public bool Success => Errors.Count == 0;
        public int Count => Stages.Count;

        // The row of a stage (1 to Count); the nearest one past either end.
        public RiftStage Of(int stage) => Stages.Count == 0 ? RiftStageSheet.Default.Of(stage) : Stages[Math.Clamp(stage, 1, Stages.Count) - 1];
    }

    // Reads Assets/_Project/Data/World/rift_stages.csv (format in Docs/RiftDefense.md 13절, 2026-12-01). The predator awakening
    // (E7) reads the same table.
    public static class RiftStageSheet
    {
        public const string File = "rift_stages.csv";

        // The table as the design has it, for a game that did not read the sheet (tests, sims, an older asset).
        public static readonly RiftStageData Default = new RiftStageData(new[]
        {
            new RiftStage(1, 1.00f, 1.0f, 1.00f, 5, 4, 0, 0, 1, false, 0, 15),
            new RiftStage(2, 1.20f, 1.1f, 1.11f, 9, 5, 0, 0, 2, false, 0, 17),
            new RiftStage(3, 1.43f, 1.2f, 1.22f, 13, 7, 0, 0, 2, false, 0, 20),
            new RiftStage(4, 1.71f, 1.3f, 1.33f, 17, 8, 1, 0, 3, false, 0, 23),
            new RiftStage(5, 2.04f, 1.4f, 1.44f, 21, 10, 1, 0, 4, false, 0, 26),
            new RiftStage(6, 2.12f, 1.6f, 1.47f, 22, 12, 2, 0, 5, false, 0, 28),
            new RiftStage(7, 2.20f, 1.8f, 1.50f, 23, 14, 2, 0, 6, true, 10, 33),
            new RiftStage(8, 2.28f, 2.0f, 1.53f, 24, 16, 3, 0, 7, true, 10, 35),
            new RiftStage(9, 2.36f, 2.2f, 1.56f, 25, 18, 3, 1, 8, true, 10, 38),
            new RiftStage(10, 2.44f, 2.4f, 1.60f, 26, 21, 4, 1, 10, true, 10, 41),
        }, Array.Empty<string>());

        // The table the game plays by: the sheet once the game read it (GameRoot), else Default. The same on the host
        // and every client, as every sheet is.
        public static RiftStageData Current { get; private set; } = Default;

        public static void Use(RiftStageData data) => Current = data != null && data.Success && data.Count > 0 ? data : Default;

        public static RiftStageData Parse(string csv)
        {
            var errors = new List<string>();
            var stages = new List<RiftStage>();
            if (string.IsNullOrWhiteSpace(csv)) return new RiftStageData(stages, errors);
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("stage", "health", "damage", "count", "elite_percent", "gear", "rare", "epic", "runes", "old_affix", "bonus_percent", "rebuilds");
            if (missing.Count > 0)
            {
                errors.Add($"{File}: 열이 없습니다: {string.Join(", ", missing)}");
                return new RiftStageData(stages, errors);
            }
            foreach (var row in table.Rows)
            {
                try
                {
                    int stage = SheetValues.ParseNumber(row["stage"], "stage");
                    if (stage != stages.Count + 1) throw new FormatException($"stage는 1부터 차례로 적어야 합니다({stages.Count + 1}이어야 함).");
                    int gear = SheetValues.ParseNumber(row["gear"], "gear");
                    int rare = SheetValues.ParseNumber(row["rare"], "rare");
                    int epic = SheetValues.ParseNumber(row["epic"], "epic");
                    if (rare + epic > gear) throw new FormatException("rare와 epic을 더한 수가 gear보다 많습니다.");
                    stages.Add(new RiftStage(stage, SheetValues.ParseDecimal(row["health"], "health"), SheetValues.ParseDecimal(row["damage"], "damage"),
                        SheetValues.ParseDecimal(row["count"], "count"), SheetValues.ParseNumber(row["elite_percent"], "elite_percent"), gear, rare, epic,
                        SheetValues.ParseNumber(row["runes"], "runes"), SheetValues.ParseBool(row["old_affix"], "old_affix"),
                        SheetValues.ParseNumber(row["bonus_percent"], "bonus_percent"), SheetValues.ParseNumber(row["rebuilds"], "rebuilds")));
                }
                catch (FormatException e)
                {
                    errors.Add($"{File} {row.Line}행: {e.Message}");
                }
            }
            return new RiftStageData(stages, errors);
        }
    }
}

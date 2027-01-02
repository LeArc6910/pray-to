using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What a boss's health and blows are times at one awakening (World.BossAwaken).
    public readonly struct BossAwakenStep
    {
        public static readonly BossAwakenStep None = new BossAwakenStep(1, 1, 1);

        public BossAwakenStep(float health, float damage, float device)
        {
            Health = health;
            Damage = damage;
            Device = device;
        }

        public float Health { get; }
        public float Damage { get; }
        // What must be struck down within a time is times this, not its health (World.DeviceShare, 2027-01-02): a fight many
        // times as long would else ask for many times the blows in the same few seconds.
        public float Device { get; }
    }

    // Reads Assets/_Project/Data/Bosses/boss_awaken.csv (format in Docs/Bosses.md 각성 단계, 2026-12-24): the bosses whose
    // awakenings have a table of their own, a row a step, all of them from 1 to the boss's awaken (bosses.csv). A boss not
    // in it takes the rift defence's (rift_stages.csv). Without a device column, or a blank in it, its devices grow as its health. A pair's rows are its first body's, for both.
    public static class BossAwakenSheet
    {
        public const string File = "boss_awaken.csv";

        internal static void Parse(string csv, List<BossDefinition> bosses, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(csv)) return;
            var table = CsvTable.Read(csv);
            var missing = table.MissingColumns("boss", "stage", "health", "damage");
            if (missing.Count > 0)
            {
                errors.Add($"{File}: 열이 없습니다: {string.Join(", ", missing)}");
                return;
            }
            var steps = new Dictionary<BossDefinition, List<BossAwakenStep>>();
            foreach (var row in table.Rows)
            {
                try
                {
                    var boss = bosses.FirstOrDefault(b => b.Id == row["boss"]) ?? throw new FormatException($"보스 '{row["boss"]}'가 없습니다.");
                    if (boss.IsSecond) throw new FormatException($"짝 보스는 첫 몸 '{boss.Twin.Id}'에 적습니다.");
                    if (!steps.TryGetValue(boss, out var list)) steps[boss] = list = new List<BossAwakenStep>();
                    int stage = SheetValues.ParseNumber(row["stage"], "stage");
                    if (stage != list.Count + 1) throw new FormatException($"stage는 보스마다 1부터 차례로 적어야 합니다({list.Count + 1}이어야 함).");
                    float health = SheetValues.ParseDecimal(row["health"], "health");
                    string device = table.Header.Contains("device") ? row["device"] : "";
                    var step = new BossAwakenStep(health, SheetValues.ParseDecimal(row["damage"], "damage"), device.Length == 0 ? health : SheetValues.ParseDecimal(device, "device"));
                    if (step.Health <= 0 || step.Damage <= 0 || step.Device <= 0) throw new FormatException("health와 damage, device는 0보다 커야 합니다.");
                    list.Add(step);
                }
                catch (FormatException e)
                {
                    errors.Add($"{File} {row.Line}행: {e.Message}");
                }
            }
            foreach (var pair in steps)
            {
                if (pair.Value.Count != pair.Key.Awakenings) errors.Add($"{File}: '{pair.Key.Id}'는 {pair.Key.Awakenings}단계까지 모두 적어야 합니다(지금 {pair.Value.Count}줄).");
                pair.Key.AwakenSteps = pair.Value;
                if (pair.Key.Twin != null) pair.Key.Twin.AwakenSteps = pair.Value;
            }
        }
    }
}

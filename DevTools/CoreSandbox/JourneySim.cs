using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // The level a character comes to each boss at (Docs/LevelCurve.md, XP1): FirstHourBot follows the guide past the
    // first hour up to the fourth boss (the warden, the antlion, the crystal queen and Morg) and the run writes, for
    // each boss, the level when its goal came up (before the bot hunts to BossMargin over it), the level it was felled
    // at, and when. Run it before and after a change to the experience rules to see the slope.
    static class JourneySim
    {
        static readonly string[] Bosses = { "cave_warden", "antlion", "crystal_queen", "mad_general" };
        static readonly Dictionary<string, string> GoalOf = new Dictionary<string, string>
        {
            ["boss"] = "cave_warden", ["antlion"] = "antlion", ["queen"] = "crystal_queen", ["mad_general"] = "mad_general",
        };

        // gates false: no boss gates (World.KnowBosses(null)), to see the experience rules alone (XP1 without XP2).
        public static void Run(BotSheets sheets, int minutes, string seeds, int mapSize, int mapVersion, bool gates = true)
        {
            var rows = new List<string>();
            var reached = Bosses.ToDictionary(b => b, b => new List<int>());
            var felled = Bosses.ToDictionary(b => b, b => new List<int>());
            foreach (string text in seeds.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                ulong seed = ulong.Parse(text.Trim());
                var watch = Stopwatch.StartNew();
                var cameAt = new Dictionary<string, (int Level, long Tick)>();
                var fellAt = new Dictionary<string, (int Level, long Tick)>();
                FirstHourBot last = null;
                var run = BotRun.FirstHour(sheets, seed, minutes, "mad_general", bot =>
                {
                    if (last == null && !gates) bot.World.KnowBosses(null);
                    last = bot;
                    if (Environment.GetEnvironmentVariable("JOURNEY_TRACE") is string trace && bot.Current?.Id == trace && bot.World.Tick % (30 * World.TicksPerSecond) == 0)
                        Console.Error.WriteLine($"{BotReport.Time(bot.World.Tick)} Lv {bot.Player.Level} ({bot.Player.Experience}) 죽음 {bot.Memory.Deaths} {bot.Doing} | 건너뜀 {string.Join(",", bot.Memory.Skipped.Keys)}");
                    if (bot.Current != null && GoalOf.TryGetValue(bot.Current.Id, out string boss) && !cameAt.ContainsKey(boss))
                        cameAt[boss] = (bot.Player.Level, bot.World.Tick);
                    foreach (string id in Bosses)
                    {
                        if (!fellAt.ContainsKey(id) && bot.Player.Records.TryGetValue((RecordKind.Boss, id), out int n) && n > 0)
                            fellAt[id] = (bot.Player.Level, bot.World.Tick);
                    }
                }, mapSize: mapSize, mapVersion: mapVersion, director: Program.Director);
                var cells = new List<string>();
                foreach (string id in Bosses)
                {
                    string came = cameAt.TryGetValue(id, out var c) ? $"{c.Level}" : "-";
                    string fell = fellAt.TryGetValue(id, out var f) ? $"{f.Level} ({BotReport.Time(f.Tick)})" : "-";
                    if (cameAt.ContainsKey(id)) reached[id].Add(c.Level);
                    if (fellAt.ContainsKey(id)) felled[id].Add(f.Level);
                    cells.Add($"{came} → {fell}");
                }
                string skipped = last == null ? "" : string.Join(", ", last.Memory.Skipped.Where(k => GoalOf.ContainsKey(k.Key)).Select(k => $"{k.Key}({k.Value})"));
                rows.Add($"| {seed} | {string.Join(" | ", cells)} | {run.Level}{(last?.Player.SealedExperience > 0 ? $" (봉인 {last.Player.SealedExperience})" : "")} | {BotReport.Time(run.Ticks)} | {skipped} |");
                Console.Error.WriteLine($"시드 {seed}: 게임 {BotReport.Time(run.Ticks)}을 {watch.Elapsed.TotalSeconds:0.0}초에");
            }
            Console.WriteLine($"## 보스 도착 레벨 봇 ({minutes}분까지, 모르그에서 멈춤, 생성기 {mapVersion}판{(gates ? "" : ", 관문 끔")})");
            Console.WriteLine();
            Console.WriteLine("칸: 그 보스 목표가 왔을 때 레벨 → 쓰러뜨렸을 때 레벨(시각). 봇은 보스 레벨 +2까지 사냥하고 들어간다. 끝에 봉인된 경험치.");
            Console.WriteLine();
            Console.WriteLine("| 시드 | 수호자 | 개미귀신 | 수정 여왕 | 모르그 | 끝 레벨 | 시간 | 건너뛴 보스 |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|");
            foreach (string row in rows) Console.WriteLine(row);
            string Avg(List<int> list) => list.Count == 0 ? "-" : $"{list.Average():0.#}";
            Console.WriteLine($"| 평균 | {string.Join(" | ", Bosses.Select(b => $"{Avg(reached[b])} → {Avg(felled[b])}"))} | | | |");
        }
    }
}

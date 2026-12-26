using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // --patterns <boss,boss|new|old|all> [seed] (Docs/BossRework.md 1): each attack of a boss, in the first phase it comes
    // in and in its last, measured by PatternProbe: the ground it takes, what one must do, how fast, and what comes on top,
    // each 0 to 3, and easy, fair or hard from the four. --md writes the rows as a table for the document.
    static class PatternSim
    {
        public static readonly string[] Remade = { "silk_mother", "black_knight", "void_lord", "shrine_samurai", "vein_eater", "lava_titan", "crown_wraith", "tide_serpent", "mad_general", "crystal_queen", "antlion", "cave_warden" };
        public static readonly string[] Endgame = { "gate_twins", "hero_kyle", "royal_colossus", "plague_marshal", "old_demon_king", "void_devourer", "fallen_apostle", "red_dragon", "black_hydra" };

        public static void Run(LootData loot, MonsterData monsters, BossData bosses, string which, ulong seed, bool table)
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "_Project", "Data", "Bosses", ArenaSheet.File);
            if (bosses.Fights.All(b => b.Arena == null)) ArenaSheet.Parse(File.ReadAllText(Path.GetFullPath(folder)), bosses);
            // After the arenas are read: before it nobody has one, and "all" was nobody.
            var ids = which == "new" ? Endgame : which == "old" ? Remade : which == "all" ? bosses.Fights.Where(b => b.Arena != null).Select(b => b.Id).ToArray() : which.Split(',');
            foreach (string id in ids)
            {
                var definition = bosses.Find(id);
                Console.WriteLine();
                Console.WriteLine(table ? $"**{definition.Name}**\n\n| 패턴 | 페이즈 | ① 넓이 · 한순간 · 갈 곳(거리/크기) | ② 발 떼기 · 걸으면 맞음 · 구르기 · 한 동작 | ③ 예고 · 여유 · 빠르기 | ④ 박자 · 사이 · 함께 뜬 표시 · 종류 | 점수 | 판정 |\n|---|---|---|---|---|---|---|---|" : $"{definition.Name} ({id})");
                var rows = new List<PatternReport>();
                foreach (int phase in new[] { 1, 2, 3 })
                {
                    var probe = PatternProbe.Stage(loot, monsters, definition, seed);
                    var bodies = definition.Twin == null ? new[] { definition } : new[] { definition, definition.Twin };
                    probe.Ready(phase);
                    foreach (var attack in bodies.SelectMany(b => b.Attacks).GroupBy(a => a.Id).Select(g => g.First()))
                    {
                        // The first phase it is in and the third.
                        int first = attack.Phases.Any() ? attack.Phases.Min() : 1, last = attack.Phases.Any() ? attack.Phases.Max() : 3;
                        if (phase != first && (phase != last || first == last)) continue;
                        PatternReport r;
                        try { r = probe.Measure(attack.Id); }
                        catch (Exception e) { Console.WriteLine($"  {attack.Id}: {e.GetType().Name} {e.Message}"); continue; }
                        if (r == null || r.Beats == 0) { Console.WriteLine(table ? $"| {attack.Name} | {phase} | 때리지 않음 | | | | | |" : $"  {phase} {attack.Id}: 때리지 않음"); continue; }
                        rows.Add(r);
                        string rolls = r.Rolls < 0 ? "길 없음" : r.Rolls.ToString();
                        string one = r.Step >= 0 && r.Step <= PatternProbe.OneStep ? $"옆으로 {r.Step:0.0}칸" : r.OneRoll ? "구르기 하나" : "없음";
                        string far = r.Moves == 0 ? "-" : $"{r.Far:0.0}칸/{Math.Max(0, r.Refuge):0}", slack = r.Acts == 0 ? "-" : $"{r.Slack:0.0}초", fast = r.Fastest > 0 ? $"{r.Fastest:0}칸/초" : "-", gap = r.LeastGap < 0 ? "-" : $"{r.LeastGap:0.0}초";
                        string points = $"{r.Ground}+{r.Deeds}+{r.Haste}+{r.Press}={r.Points}";
                        Console.WriteLine(table
                            ? $"| {attack.Name}{(r.Strong ? "(필)" : "")} | {phase} | {r.Covered * 100:0}% · {r.Peak * 100:0}% · {far} | {r.Acts} · {r.Caught} · {rolls} · {one} | {r.Warning:0.0}초 · {slack} · {fast} | {r.Beats} · {gap} · {r.Reads} · {r.Kinds} | {points} | {Word(r)} |"
                            : $"  {phase} {attack.Id,-20}{(r.Strong ? "*" : " ")} 넓이 {r.Covered * 100,3:0}% 한순간 {r.Peak * 100,3:0}% 갈 곳 {far,-10} 발 {r.Acts,2} 걸으면 맞음 {r.Caught} 구르기 {rolls,-4} 예고 {r.Warning,4:0.0} 여유 {slack,-6} 빠르기 {fast,-7} 박자 {r.Beats,2} 사이 {gap,-5} 표시 {r.Reads} 종류 {r.Kinds} | {points,-11} {Word(r)}{(r.Thoughtless ? " ← " + one : "")}");
                    }
                }
                var plain = rows.Where(r => !r.Strong).ToList();
                var strong = rows.Where(r => r.Strong).ToList();
                Console.WriteLine($"\n평타 {plain.Count}: 넓이 {Mean(plain, r => r.Covered) * 100:0}% · 한순간 {Mean(plain, r => r.Peak) * 100:0}% · 박자 {Mean(plain, r => r.Beats):0.0} · 생각 없이 {plain.Count(r => r.Thoughtless)}개 | 필살기 {strong.Count}: 넓이 {Mean(strong, r => r.Covered) * 100:0}% · 박자 {Mean(strong, r => r.Beats):0.0} · 생각 없이 {strong.Count(r => r.Thoughtless)}개");
                Console.WriteLine($"\n판정(쉬움/보통/어려움): 평타 {Tally(plain)} · 필살기 {Tally(strong)}");
            }
        }

        static string Word(PatternReport r) => r.Grade switch { PatternGrade.Easy => "쉬움", PatternGrade.Fair => "보통", PatternGrade.Hard => "어려움", _ => "길 없음" };

        static string Tally(List<PatternReport> rows) => string.Join("/", new[] { PatternGrade.Easy, PatternGrade.Fair, PatternGrade.Hard }.Select(g => rows.Count(r => r.Grade == g)))
            + (rows.Any(r => r.Grade == PatternGrade.Unfair) ? $" (길 없음 {rows.Count(r => r.Grade == PatternGrade.Unfair)})" : "");

        static float Mean(List<PatternReport> rows, Func<PatternReport, float> of) => rows.Count == 0 ? 0 : rows.Average(of);
    }
}

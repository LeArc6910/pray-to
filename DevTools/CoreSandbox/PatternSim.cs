using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // --patterns <boss,boss|new|all> [seed] (Docs/BossRework.md 1): each attack of a boss, in the first phase it comes
    // in and in its last, measured by PatternProbe: how much of the arena it takes, how many blows, and whether a step
    // aside or one roll is the whole answer. --md writes the rows as a table for the document.
    static class PatternSim
    {
        public static readonly string[] Endgame = { "gate_twins", "hero_kyle", "royal_colossus", "plague_marshal", "old_demon_king", "void_devourer", "fallen_apostle" };

        public static void Run(LootData loot, MonsterData monsters, BossData bosses, string which, ulong seed, bool table)
        {
            var ids = which == "new" ? Endgame : which == "all" ? bosses.Fights.Where(b => b.Arena != null).Select(b => b.Id).ToArray() : which.Split(',');
            string folder = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "_Project", "Data", "Bosses", ArenaSheet.File);
            if (bosses.Fights.All(b => b.Arena == null)) ArenaSheet.Parse(File.ReadAllText(Path.GetFullPath(folder)), bosses);
            foreach (string id in ids)
            {
                var definition = bosses.Find(id);
                Console.WriteLine();
                Console.WriteLine(table ? $"**{definition.Name}**\n\n| 패턴 | 페이즈 | 예고 | 박자 | 덮는 넓이 | 한순간 | 한 걸음 | 구르기 한 번 | 필요한 구르기 |\n|---|---|---|---|---|---|---|---|---|" : $"{definition.Name} ({id})");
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
                        if (r == null || r.Beats == 0) { Console.WriteLine(table ? $"| {attack.Name} | {phase} | 때리지 않음 | | | | | | |" : $"  {phase} {attack.Id}: 때리지 않음"); continue; }
                        rows.Add(r);
                        string step = !r.Aimed ? "안 맞음" : r.Step < 0 ? "없음" : $"{r.Step:0.0}칸", rolls = !r.Aimed ? "-" : r.Rolls < 0 ? "길 없음" : r.Rolls.ToString();
                        Console.WriteLine(table
                            ? $"| {attack.Name}{(r.Strong ? "(필)" : "")} | {phase} | {r.Warning:0.0}초 | {r.Beats} | {r.Covered * 100:0}% | {r.Peak * 100:0}% | {step} | {(r.OneRoll ? "예" : "아니오")} | {rolls} |"
                            : $"  {phase} {attack.Id,-20} {attack.Shape,-9}{(r.Strong ? "*" : " ")} 예고 {r.Warning,4:0.0} 길이 {r.Length,4:0.0} 박자 {r.Beats,2} (틈 {r.LeastGap:0.0}) 넓이 {r.Covered * 100,3:0}% 한순간 {r.Peak * 100,3:0}% 한 걸음 {step,-6} 구르기 한 번 {(r.OneRoll ? "예" : "- ")} 구르기 {rolls,-5}{(r.Thoughtless ? " ← 생각 없이" : "")}");
                    }
                }
                var plain = rows.Where(r => !r.Strong).ToList();
                var strong = rows.Where(r => r.Strong).ToList();
                Console.WriteLine($"\n평타 {plain.Count}: 넓이 {Mean(plain, r => r.Covered) * 100:0}% · 한순간 {Mean(plain, r => r.Peak) * 100:0}% · 박자 {Mean(plain, r => r.Beats):0.0} · 생각 없이 {plain.Count(r => r.Thoughtless)}개 | 필살기 {strong.Count}: 넓이 {Mean(strong, r => r.Covered) * 100:0}% · 박자 {Mean(strong, r => r.Beats):0.0} · 생각 없이 {strong.Count(r => r.Thoughtless)}개");
            }
        }

        static float Mean(List<PatternReport> rows, Func<PatternReport, float> of) => rows.Count == 0 ? 0 : rows.Average(of);
    }
}

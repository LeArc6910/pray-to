using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Game.Core;

namespace CoreSandbox
{
    // --balance-again: the builds --balance found, fought again with the same gear, nodes and play under the rules as they
    // are now. Two searches land on different builds and differ by half even with the same rules; this shows what a change of
    // the rules alone did to what people wear (Docs/BalanceCheck.md 19).
    static partial class BalanceSim
    {
        // With a file, the builds are also written to it with their new numbers, for --balance-table (an old elemental weapon's
        // build with the better of its two).
        public static void RunAgain(LootData loot, ClassData classes, string only, string stages, string file = null)
        {
            BalanceFight.Load(loot);
            var nodes = classes.Passives.GroupBy(n => n.Name).ToDictionary(g => g.Key, g => g.First());
            foreach (var stage in BalanceStage.All.Where(s => stages == "all" || stages.Split(',').Contains(s.Name)))
            {
                var rows = Found.Where(r => r.Stage == stage.Name && !r.Classes.Contains('+') && (only == "all" || only.Split(',').Contains(r.Classes))).ToList();
                if (rows.Count == 0) continue;
                Console.WriteLine($"\n### {stage.Name}: 같은 빌드를 지금 규칙으로 다시 (적힌 값이 1.00)\n\n| 직업 | 무기 | 한 대상 | 무리 | 순간 | 순간 무리 |\n|---|---|---|---|---|---|");
                foreach (string line in rows.AsParallel().AsOrdered().Select(r => Again(loot, classes, nodes, stage, r))) Console.WriteLine(line);
                if (file != null) File.AppendAllLines(file, rows.Select(r => JsonSerializer.Serialize(r, Json)));
            }
        }

        static string Again(LootData loot, ClassData classes, Dictionary<string, PassiveNode> nodes, BalanceStage stage, Row row)
        {
            var owner = classes.Classes.First(c => c.Id == row.Classes);
            // An elemental weapon the game no longer has comes back as an older save's does (OldWeapons): the one that took its
            // place, with its element as the enchant. Both are written: as it comes, then with the enchant taken off.
            string first = row.Gear[0], id = first.Substring(0, first.IndexOf('['));
            var element = OldWeapons.ElementOf(id);
            var gear = row.Gear.Select((g, i) => i == 0 ? OldWeapons.NowCalled(id) + first.Substring(id.Length) : g).ToList();
            var build = new BalanceBuild { Classes = new[] { owner }, Level = stage.Level, Rank = row.Rank };
            build.Passives = Spend(classes, build, row.Keystones.Select(k => nodes[k]).ToList());
            double single = row.Single, pack = row.Pack, burstSingle = row.BurstSingle, burstPack = row.BurstPack, away = row.Away, best = 0;
            string Fought(SkillTag put)
            {
                BalanceResult alone, crowd, rush, flood;
                BalanceResult Of(string text, bool many, bool burst)
                {
                    build.Items = BalanceGear.Make(loot, stage, gear.Select(g => Piece(loot, g)));
                    build.Enchant = put;
                    return Average(loot, build, Fit(Plan(text ?? row.Plan), build), many, burst ? Burst : Long, burst);
                }
                (alone, crowd) = (Of(row.Plan, false, false), Of(row.PackPlan, true, false));
                (rush, flood) = (Of(row.BurstPlan, false, true), Of(row.BurstPackPlan, true, true));
                double a = alone.Main, b = crowd.Pack, c = rush.Main, d = flood.Pack;
                if (a * b * c * d > best)
                {
                    best = a * b * c * d;
                    (row.Single, row.Pack, row.BurstSingle, row.BurstPack) = (a, b, c, d);
                    // What did it, too; what it deals from afar was not fought again, and moves with the rest.
                    (row.By, row.PackBy, row.BurstPackBy) = (alone.By, crowd.By, flood.By);
                    row.Away = single > 0 ? away * a / single : 0;
                }
                return $"{a / single:0.00} | {b / pack:0.00} | {c / burstSingle:0.00} | {d / burstPack:0.00} |";
            }
            string line = $"| {owner.Name} | {OldWeapons.NowCalled(id)}{(element == SkillTag.None ? "" : " + " + element)} | {Fought(element)}";
            return element == SkillTag.None ? line : line + $"\n| {owner.Name} | {OldWeapons.NowCalled(id)} | {Fought(SkillTag.None)}";
        }
    }
}

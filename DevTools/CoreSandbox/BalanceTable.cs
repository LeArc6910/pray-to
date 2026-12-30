using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Game.Core;

namespace CoreSandbox
{
    // --balance-table: the rows --balance wrote, as shares of what the melee classes do at the same stage
    // (Docs/BalanceCheck.md). 1 is the middle one of the five melee classes, each number on its own.
    static class BalanceTable
    {
        static readonly string[] Stages = { "초반", "중반", "후반", "최종" };
        static readonly string[] Summoners = { "summoner", "necromancer", "artillery" };

        static readonly (string Name, Func<BalanceSim.Row, double> Of)[] Numbers =
        {
            ("한 대상", r => r.Single), ("무리", r => r.Pack), ("순간", r => r.BurstSingle), ("순간 무리", r => r.BurstPack),
        };

        static double Middle(IEnumerable<double> of)
        {
            var sorted = of.OrderBy(v => v).ToList();
            return sorted.Count == 0 ? 1 : sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;
        }

        // What the owner asked for: melee 1, ranged and magic 0.7~0.9, summoners (and the turrets of the artillery) 0.6~0.8.
        static (string Kind, double Low, double High) Aim(ClassDefinition owner) =>
            owner.Weapon == SkillTag.Melee ? ("근거리", 0.85, 1.15) : Summoners.Contains(owner.Id) ? ("소환", 0.6, 0.8) : ("원거리", 0.7, 0.9);

        static string Mark(double share, double low, double high) => share < low - 0.005 ? $"{share:0.00} ▼" : share > high + 0.005 ? $"{share:0.00} ▲" : $"{share:0.00}";

        // Every kind of weapon as the last tier has it, the hidden ones too: a skill's damage goes by one hit of the
        // weapon in hand, the basic attack by hits a second.
        static void Kinds(LootData loot)
        {
            double Of(ItemBase item, StatType stat, ModifierKind kind) =>
                item.Implicits.Where(m => m.Stat == stat && m.Kind == kind).Sum(m => (m.Min + m.Max) / 2.0);
            string tier = DamageBands.TierNames[DamageBands.TierNames.Count() - 1] + "_";
            var all = loot.Bases.Where(b => b.Slot == ItemSlot.Weapon && !b.IsPickaxe && !b.IsLegendary && b.Id.StartsWith(tier, StringComparison.Ordinal)).ToList();
            double Hit(ItemBase b) => Of(b, StatType.Damage, ModifierKind.Flat);
            double Rate(ItemBase b) => b.Kind.Pace * (1 + Of(b, StatType.AttackSpeed, ModifierKind.Increased) / 100);
            Console.WriteLine($"\n### 무기 종류 ({tier}, 갈래의 첫 무기를 1로)\n\n| 무기 | 갈래 | 한 방 | 한 방의 비율(스킬이 쓰는 것) | 빠르기 | 초당 피해 비율(평타) | 드랍 |\n|---|---|---|---|---|---|---|");
            foreach (var branch in all.GroupBy(b => b.Kind.Branch))
            {
                var first = branch.First();
                foreach (var b in branch)
                    Console.WriteLine($"| {b.Kind.Name} | {branch.Key} | {Hit(b):0} | {Hit(b) / Hit(first):0.00} | {Rate(b):0.00} | {Hit(b) * Rate(b) / Hit(first) / Rate(first):0.00} | {(b.IsHidden ? "숨김" : "")} |");
            }
        }

        public static void Print(LootData loot, ClassData classes, string[] files)
        {
            // Every search is stuck on its own small hill: of the same class and stage the best line is kept, and each
            // number is the best any of them found.
            var rows = files.SelectMany(File.ReadLines).Where(l => l.Length > 0).Select(l => JsonSerializer.Deserialize<BalanceSim.Row>(l))
                .GroupBy(r => r.Classes + "/" + r.Stage).Select(g =>
                {
                    var best = g.OrderByDescending(r => r.Single).First();
                    best.Single = Math.Max(best.Single, g.Max(r => r.Away));
                    best.Away = g.Max(r => r.Away);
                    best.BurstSingle = g.Max(r => r.BurstSingle);
                    foreach (string weapon in best.Weapons.Keys.ToList()) best.Weapons[weapon] = g.Max(r => r.Weapons.GetValueOrDefault(weapon));
                    var crowd = g.OrderByDescending(r => r.Pack).First();
                    (best.Pack, best.PackBy) = (crowd.Pack, crowd.PackBy);
                    var rush = g.OrderByDescending(r => r.BurstPack).First();
                    (best.BurstPack, best.BurstPackBy) = (rush.BurstPack, rush.BurstPackBy);
                    return best;
                }).ToList();
            var single = rows.Where(r => !r.Classes.Contains('+')).ToList();
            string Name(string ids) => string.Join("+", ids.Split('+').Select(id => classes.Classes.First(c => c.Id == id).Name));
            var melee = classes.Classes.Where(c => c.Weapon == SkillTag.Melee).Select(c => c.Id).ToHashSet();
            var one = Stages.Where(s => single.Any(r => r.Stage == s && melee.Contains(r.Classes)))
                .ToDictionary(s => s, s => Numbers.Select(n => Middle(single.Where(r => r.Stage == s && melee.Contains(r.Classes)).Select(n.Of))).ToArray());
            double Whole(BalanceSim.Row r) => Math.Pow(Numbers.Select((n, i) => n.Of(r) / one[r.Stage][i]).Aggregate(1.0, (a, b) => a * b), 1.0 / Numbers.Length);

            foreach (string stage in one.Keys)
            {
                Console.WriteLine($"\n### {stage} (1 = 한 대상 {one[stage][0]:0}, 무리 {one[stage][1]:0}, 순간 {one[stage][2]:0}, 순간 무리 {one[stage][3]:0})\n");
                Console.WriteLine("| 직업 | 구분 | 한 대상 | 무리 | 순간 | 순간 무리 | 종합 | 초당 피해(한 대상) |\n|---|---|---|---|---|---|---|---|");
                foreach (var owner in classes.Classes.OrderBy(c => Aim(c).High).ThenBy(c => c.Weapon).Reverse())
                {
                    var r = single.Find(x => x.Stage == stage && x.Classes == owner.Id);
                    if (r == null) continue;
                    var (kind, low, high) = Aim(owner);
                    Console.WriteLine($"| {owner.Name} | {kind} | " + string.Join(" | ", Numbers.Select((n, i) => Mark(n.Of(r) / one[stage][i], low, high))) + $" | {Mark(Whole(r), low, high)} | {r.Single:0} |");
                }
            }

            Kinds(loot);
            Console.WriteLine("\n### 무기 (같은 직업의 가장 센 무기를 1로)\n");
            foreach (string stage in one.Keys)
            {
                foreach (var branch in single.Where(r => r.Stage == stage).GroupBy(r => string.Join(",", r.Weapons.Keys)))
                {
                    var kinds = branch.Key.Split(',');
                    Console.WriteLine($"\n| {stage} | " + string.Join(" | ", kinds) + " |\n|---|" + string.Concat(kinds.Select(_ => "---|")));
                    foreach (var r in branch) Console.WriteLine($"| {Name(r.Classes)} | " + string.Join(" | ", kinds.Select(k => $"{r.Weapons[k] / r.Weapons.Values.Max():0.00}")) + " |");
                }
            }

            foreach (string stage in one.Keys)
            {
                var keys = single.Where(r => r.Stage == stage).SelectMany(r => r.Without.Keys).Distinct().ToList();
                var here = single.Where(r => r.Stage == stage).ToList();
                Console.WriteLine($"\n### 성장 요소, {stage} (그 요소만 바꿨을 때 한 대상 피해의 배율)\n\n| 요소 | " + string.Join(" | ", here.Select(r => Name(r.Classes))) + " |\n|---|" + string.Concat(here.Select(_ => "---|")));
                foreach (string key in keys) Console.WriteLine($"| {key} | " + string.Join(" | ", here.Select(r => r.Without.TryGetValue(key, out double v) ? $"{v:0.00}" : "")) + " |");
            }

            foreach (var stage in rows.Where(r => r.Classes.Contains('+')).GroupBy(r => r.Stage))
            {
                if (!one.ContainsKey(stage.Key)) continue;
                Console.WriteLine($"\n### 두 직업, {stage.Key} (1은 위와 같다)\n\n| 순위 | 직업 | 종합 | 한 대상 | 무리 | 순간 | 순간 무리 |\n|---|---|---|---|---|---|---|");
                int place = 0;
                foreach (var r in stage.OrderByDescending(Whole))
                    Console.WriteLine($"| {++place} | {Name(r.Classes)} | {Whole(r):0.00} | " + string.Join(" | ", Numbers.Select((n, i) => $"{n.Of(r) / one[stage.Key][i]:0.00}")) + " |");
            }
        }
    }
}

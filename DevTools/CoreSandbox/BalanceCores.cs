using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // --balance-cores: the builds --balance found with cores in their gear (Docs/CraftingCombos.md 7): each weapon core and
    // each trinket core alone against one target and against a pack, then the best of both with the best armor core. Every
    // number is over the same build's without one; the aim is under 6% for the three together and 3 points between classes.
    // The target does not hit back, so what wakes at low health, after a roll or after a blow shows nothing here.
    static partial class BalanceSim
    {
        sealed class CoreGain
        {
            public string Name;
            public Dictionary<(SlotCategory, string), (double Main, double Pack)> Alone = new Dictionary<(SlotCategory, string), (double, double)>();
            public string MainBy, PackBy;
            public double Main, Pack;
        }

        public static void RunCores(LootData loot, ClassData classes, string only, string stages)
        {
            BalanceFight.Load(loot);
            foreach (var stage in BalanceStage.All.Where(s => stages == "all" || stages.Split(',').Contains(s.Name)))
            {
                var owners = classes.Classes.Where(c => (only == "all" || only.Split(',').Contains(c.Id)) && Found.Any(r => r.Classes == c.Id && r.Stage == stage.Name)).ToList();
                if (owners.Count == 0) continue;
                var gains = owners.AsParallel().AsOrdered().Select(o => GainOf(loot, classes, stage, o)).ToList();
                Console.WriteLine($"\n### {stage.Name}: 핵심 셋 (핵심 없이 1.00)\n\n| 직업 | 한 대상 | 그 핵심 | 무리 | 그 핵심 |\n|---|---|---|---|---|");
                foreach (var g in gains) Console.WriteLine($"| {g.Name} | {g.Main:0.000} | {g.MainBy} | {g.Pack:0.000} | {g.PackBy} |");
                Console.WriteLine($"| 가장 작은·큰 | {gains.Min(g => g.Main):0.000}~{gains.Max(g => g.Main):0.000} | | {gains.Min(g => g.Pack):0.000}~{gains.Max(g => g.Pack):0.000} | |");
                Console.WriteLine($"\n### {stage.Name}: 핵심 하나씩 (직업 {gains.Count}의 가운데, 가장 큰 직업)\n\n| 칸 | 핵심 | 한 대상 | 가장 큰 | 무리 | 가장 큰 |\n|---|---|---|---|---|---|");
                foreach (var key in gains[0].Alone.Keys)
                {
                    var mains = gains.Select(g => (g.Name, Value: g.Alone[key].Main)).OrderBy(v => v.Value).ToList();
                    var packs = gains.Select(g => (g.Name, Value: g.Alone[key].Pack)).OrderBy(v => v.Value).ToList();
                    Console.WriteLine($"| {key.Item1} | {key.Item2} | {mains[mains.Count / 2].Value:0.000} | {mains[^1].Value:0.000} {mains[^1].Name} | {packs[packs.Count / 2].Value:0.000} | {packs[^1].Value:0.000} {packs[^1].Name} |");
                }
            }
        }

        static CoreGain GainOf(LootData loot, ClassData classes, BalanceStage stage, ClassDefinition owner)
        {
            var row = Found.Where(r => r.Classes == owner.Id && r.Stage == stage.Name).OrderByDescending(r => r.Single).First();
            var nodes = classes.Passives.GroupBy(n => n.Name).ToDictionary(g => g.Key, g => g.First());
            var build = new BalanceBuild { Classes = new[] { owner }, Level = stage.Level, Rank = row.Rank };
            build.Passives = Spend(classes, build, row.Keystones.Select(k => nodes[k]).ToList());
            double Deal(bool pack, params (SlotCategory Category, GearCore Core)[] cores)
            {
                var held = build.Copy();
                var items = BalanceGear.Make(loot, stage, row.Gear.Select(g => Piece(loot, g)));
                foreach (var (category, core) in cores)
                {
                    int at = items.FindIndex(i => i.Base.Category == category && i.Core == null && GearCore.Fits(i.Base));
                    if (at < 0) at = items.FindIndex(i => i.Base.Category == category && i.Core == null);
                    if (at >= 0) items[at] = Combining.With(items[at], core, loot);
                }
                held.Items = items;
                var fought = Average(loot, held, Fit(Plan(pack ? row.PackPlan ?? row.Plan : row.Plan), held), pack, Long, false);
                return pack ? fought.Pack : fought.Main;
            }
            double main = Deal(false), crowd = Deal(true);
            var gain = new CoreGain { Name = owner.Name };
            foreach (var category in new[] { SlotCategory.Weapon, SlotCategory.Jewelry, SlotCategory.Armor })
                foreach (var core in loot.Cores)
                    gain.Alone[(category, core.Name)] = (Deal(false, (category, core)) / main, Deal(true, (category, core)) / crowd);
            (SlotCategory, GearCore)[] Best(Func<(double Main, double Pack), double> by) =>
                new[] { SlotCategory.Weapon, SlotCategory.Jewelry, SlotCategory.Armor }.Select(c => (c, loot.Cores.OrderByDescending(k => by(gain.Alone[(c, k.Name)])).First())).ToArray();
            var single = Best(a => a.Main);
            var many = Best(a => a.Pack);
            gain.Main = Deal(false, single) / main;
            gain.Pack = Deal(true, many) / crowd;
            gain.MainBy = string.Join(" + ", single.Select(s => s.Item2.Name));
            gain.PackBy = string.Join(" + ", many.Select(s => s.Item2.Name));
            return gain;
        }
    }
}

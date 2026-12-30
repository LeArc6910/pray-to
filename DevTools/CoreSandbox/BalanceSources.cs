using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Game.Core;

namespace CoreSandbox
{
    // --balance-sources: in the build --balance found, every kind of weapon from every place one is got (the anvil's ore
    // weapon, hunting sets, elites, rifts, bosses), and each hunting set worn whole. One target.
    static partial class BalanceSim
    {
        public static readonly string[] Sources = { "광석", "사냥 세트", "정예", "균열", "보스", "세트 한 벌" };

        static string SourceOf(ItemBase b) => b.IsEliteUnique ? "정예" : World.IsRiftSource(b.Legendary) ? "균열" : b.IsLegendary ? "보스" : b.Set != null ? "사냥 세트" : "광석";

        public static void RunSources(LootData loot, ClassData classes, string only, string stages, string file, int tries)
        {
            BalanceFight.Load(loot);
            var jobs = new List<(BalanceStage Stage, ClassDefinition Owner, Row Row, string Kind)>();
            foreach (var stage in BalanceStage.All.Where(s => stages == "all" || stages.Split(',').Contains(s.Name)))
            foreach (var owner in classes.Classes.Where(c => only == "all" || only.Split(',').Contains(c.Id)))
            {
                var row = Found.Where(r => r.Classes == owner.Id && r.Stage == stage.Name).OrderByDescending(r => r.Single).FirstOrDefault();
                if (row == null) throw new InvalidOperationException($"--from에 {stage.Name} {owner.Id} 줄이 없다");
                foreach (string kind in row.Weapons.Keys) jobs.Add((stage, owner, row, kind));
            }
            var lines = new ConcurrentBag<SourceRow>();
            Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, job =>
            {
                foreach (var line in Sourced(loot, classes, job.Stage, job.Owner, job.Row, job.Kind, tries))
                {
                    lines.Add(line);
                    lock (Json) File.AppendAllText(file, JsonSerializer.Serialize(line, Json) + "\n");
                }
            });
            PrintSources(classes, lines.ToList());
        }

        public sealed class SourceRow
        {
            public string Class { get; set; }
            public string Stage { get; set; }
            public string Kind { get; set; }
            public string Source { get; set; }
            public string Weapon { get; set; }
            public double Single { get; set; }
        }

        static IEnumerable<SourceRow> Sourced(LootData loot, ClassData classes, BalanceStage stage, ClassDefinition owner, Row row, string kind, int tries)
        {
            var build = new BalanceBuild { Classes = new[] { owner }, Level = stage.Level, Rank = row.Rank };
            var nodes = classes.Passives.GroupBy(n => n.Name).ToDictionary(g => g.Key, g => g.First());
            var pieces = row.Gear.Select(g => Piece(loot, g)).ToList();
            build.Items = BalanceGear.Make(loot, stage, pieces);
            build.Passives = Spend(classes, build, row.Keystones.Select(k => nodes[k]).ToList());
            var plan = Fit(Plan(row.Plan), build);
            var ore = loot.FindBase($"{DamageBands.TierNames[stage.Tier - 1]}_{kind}");

            BalancePiece As(BalancePiece old, ItemBase b)
            {
                var next = new BalancePiece { Base = b, Runes = old.Runes.Take(b.MaxSockets).ToList() };
                while (next.Runes.Count < b.MaxSockets && old.Runes.Count > 0) next.Runes.Add(old.Runes[0]);
                if (!b.IsLegendary) next.Affixes = old.Affixes.Count > 0 ? new List<Affix>(old.Affixes) : BalanceGear.Fill(loot, stage, b);
                return next;
            }
            BalanceBuild Worn(List<BalancePiece> worn)
            {
                var other = build.Copy();
                other.Items = BalanceGear.Make(loot, stage, worn);
                return other;
            }

            var choices = new Dictionary<string, List<(string Name, List<BalancePiece> Worn)>>();
            void Add(string source, string name, List<BalancePiece> worn)
            {
                if (!choices.TryGetValue(source, out var list)) choices[source] = list = new List<(string, List<BalancePiece>)>();
                list.Add((name, worn));
            }
            List<BalancePiece> Hold(ItemBase weapon)
            {
                var worn = pieces.Select(p => p.Copy()).ToList();
                worn[0] = As(pieces[0], weapon);
                return worn;
            }
            Add("광석", ore.Id, Hold(ore));
            foreach (var b in loot.Bases.Where(b => b.Slot == ItemSlot.Weapon && !b.IsHidden && !b.IsPickaxe && !b.IsElemental && b.Kind.Id == kind
                && Math.Max(b.Level, b.RequiredLevel) <= stage.Level && SourceOf(b) != "광석"))
            {
                // A rift's weapon is worn five levels before the tier it hits like, so at 25 and 45 the newest one is a
                // tier ahead of the ore weapon it is set against.
                if (SourceOf(b) == "균열" && b.Level > ore.Level) continue;
                Add(SourceOf(b), b.Id, Hold(b));
                if (SourceOf(b) != "사냥 세트") continue;
                var whole = Hold(b);
                for (int i = 1; i < whole.Count; i++)
                {
                    var part = loot.Bases.FirstOrDefault(x => x.Set == b.Set && x.Slot == whole[i].Base.Slot && Math.Max(x.Level, x.RequiredLevel) <= stage.Level);
                    if (part != null) whole[i] = As(pieces[i], part);
                }
                Add("세트 한 벌", b.Set.Id, whole);
            }
            foreach (string source in Sources.Where(choices.ContainsKey))
            {
                // The two that look best with the plan as it is, played for.
                var tried = choices[source].OrderByDescending(c => BalanceSearch.Score(loot, Worn(c.Worn), plan, false, Look)).Take(2)
                    .Select(c => (c.Name, Build: Worn(c.Worn))).Select((c, i) => (c.Name, Score: BalanceSearch.Improve(loot, c.Build, plan, false, Look, tries, (ulong)(90 + i)).Score))
                    .OrderByDescending(c => c.Score).First();
                yield return new SourceRow { Class = owner.Id, Stage = stage.Name, Kind = kind, Source = source, Weapon = tried.Name, Single = tried.Score };
            }
        }

        static double MiddleOf(IEnumerable<double> of)
        {
            var sorted = of.OrderBy(v => v).ToList();
            return sorted.Count == 0 ? double.NaN : (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2;
        }

        static void PrintSources(ClassData classes, List<SourceRow> lines)
        {
            string Name(string id) => classes.Classes.First(c => c.Id == id).Name;
            foreach (var stage in BalanceStage.All.Where(s => lines.Any(l => l.Stage == s.Name)))
            {
                var here = lines.Where(l => l.Stage == stage.Name).ToList();
                double Ore(SourceRow l) => here.First(o => o.Class == l.Class && o.Kind == l.Kind && o.Source == "광석").Single;
                string Cell(IEnumerable<SourceRow> of)
                {
                    var shares = of.Select(l => l.Single / Ore(l)).ToList();
                    return shares.Count == 0 ? "-" : $"{MiddleOf(shares):0.00} ({shares.Min():0.00}~{shares.Max():0.00})";
                }
                Console.WriteLine($"\n### {stage.Name}, 같은 직업·같은 종류의 광석 무기 = 1 (가운데 값, 가장 낮은 직업~가장 높은 직업)\n\n| 종류 | " + string.Join(" | ", Sources.Skip(1)) + " |\n|---|" + string.Concat(Sources.Skip(1).Select(_ => "---|")));
                foreach (string kind in BalanceGear.Weapons)
                    Console.WriteLine($"| {kind} | " + string.Join(" | ", Sources.Skip(1).Select(s => Cell(here.Where(l => l.Kind == kind && l.Source == s)))) + " |");
                Console.WriteLine("| 전체 | " + string.Join(" | ", Sources.Skip(1).Select(s => Cell(here.Where(l => l.Source == s)))) + " |");
                Console.WriteLine($"\n| {stage.Name} 직업 | " + string.Join(" | ", Sources) + " | 가장 센 무기 |\n|---|" + string.Concat(Sources.Select(_ => "---|")) + "---|");
                foreach (var g in here.GroupBy(l => l.Class))
                {
                    double top = g.Max(l => l.Single);
                    Console.WriteLine($"| {Name(g.Key)} | " + string.Join(" | ", Sources.Select(s => g.Where(l => l.Source == s).Select(l => l.Single / top).DefaultIfEmpty(0).Max() is double v && v > 0 ? $"{v:0.00}" : "-")) + $" | {g.OrderByDescending(l => l.Single).First().Weapon} |");
                }
            }
        }
    }
}

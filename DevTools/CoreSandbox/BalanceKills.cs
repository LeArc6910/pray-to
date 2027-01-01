using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // --balance-kill: the builds --balance found against the game's own bosses, life, phases and devices as they are and
    // everything ready as the fight begins. The player is never touched and never misses for
    // having to dodge, so this is the shortest a fight can be, not what one is. enchant: none, an element, or best (each
    // boss fought with every element on the weapon and without, the soonest kept).
    static partial class BalanceSim
    {
        static readonly Dictionary<string, string[]> Preys = new Dictionary<string, string[]>
        {
            ["초반"] = new[] { "antlion", "crystal_queen" },
            ["중반"] = new[] { "tide_serpent", "crown_wraith", "lava_titan", "vein_eater" },
            ["후반"] = new[] { "black_knight", "silk_mother", "plague_marshal" },
            ["최종"] = new[] { "royal_colossus", "hero_kyle", "old_demon_king", "fallen_apostle", "void_devourer", "red_dragon", "black_hydra" },
        };

        public static void RunKills(LootData loot, ClassData classes, BossData bosses, MonsterData monsters, string only, string stages, string enchant = "none")
        {
            const float Longest = 300;
            BalanceFight.Load(loot);
            var puts = enchant == "best" ? Puts : new[] { enchant == "none" ? SkillTag.None : ElementResists.Element(enchant) };
            foreach (var stage in BalanceStage.All.Where(s => stages == "all" || stages.Split(',').Contains(s.Name)))
            {
                List<(BossDefinition Boss, int Awaken)> preys = Preys[stage.Name].Select(id => bosses.Bosses.First(b => b.Id == id)).SelectMany(b => b.Awakenings > 0 && stage.Name == "최종"
                    ? new[] { (Boss: b, Awaken: 0), (Boss: b, Awaken: 10) } : new[] { (Boss: b, Awaken: 0) }).ToList();
                var owners = classes.Classes.Where(c => only == "all" || only.Split(',').Contains(c.Id)).ToList();
                var jobs = owners.SelectMany(o => preys.Select(p => (Owner: o, Prey: p))).ToList();
                var times = jobs.AsParallel().AsOrdered().Select(job =>
                {
                    var row = Found.Where(r => r.Classes == job.Owner.Id && r.Stage == stage.Name).OrderByDescending(r => r.Single).First();
                    var build = new BalanceBuild { Classes = new[] { job.Owner }, Level = stage.Level, Rank = row.Rank };
                    build.Items = BalanceGear.Make(loot, stage, row.Gear.Select(g => Piece(loot, g)));
                    var nodes = classes.Passives.GroupBy(n => n.Name).ToDictionary(g => g.Key, g => g.First());
                    build.Passives = Spend(classes, build, row.Keystones.Select(k => nodes[k]).ToList());
                    var prey = new BalancePrey { Boss = job.Prey.Boss, Monsters = monsters, Awaken = job.Prey.Awaken };
                    return new[] { row.Plan, row.BurstPlan }.SelectMany(p => puts.Select(e =>
                        {
                            var held = build.Copy();
                            // Each fight its own weapon: the enchant is written on the thing itself.
                            held.Items = BalanceGear.Make(loot, stage, row.Gear.Select(g => Piece(loot, g)));
                            held.Enchant = e;
                            return BalanceFight.Run(loot, held, Fit(Plan(p), held), false, Longest, 1, true, prey);
                        }))
                        .OrderBy(r => r.Fell > 0 ? r.Fell : double.MaxValue).First();
                }).ToList();
                Console.WriteLine($"\n### {stage.Name}: 쓰러뜨리는 데 걸리는 초 (괄호는 그중 때릴 수 있던 초)\n\n| 직업 | " + string.Join(" | ", preys.Select(p => p.Boss.Name + (p.Awaken > 0 ? $" 각성 {p.Awaken}" : ""))) + " |\n|---|" + string.Concat(preys.Select(_ => "---|")));
                Console.WriteLine("| 생명력 | " + string.Join(" | ", preys.Select(p => $"{p.Boss.Health * p.Boss.AwakenStep(p.Awaken).Health:0}")) + " |");
                string Cell(BalanceResult r) => r.Fell > 0 ? $"{r.Fell:0.0} ({r.Open:0.0})" : "못 잡음";
                for (int i = 0; i < owners.Count; i++) Console.WriteLine($"| {owners[i].Name} | " + string.Join(" | ", times.Skip(i * preys.Count).Take(preys.Count).Select(Cell)) + " |");
                Console.WriteLine("| 가운데 | " + string.Join(" | ", preys.Select((_, p) => Enumerable.Range(0, owners.Count).Select(i => times[i * preys.Count + p]).Where(r => r.Fell > 0).ToList())
                    .Select(of => of.Count == 0 ? "-" : $"{MiddleOf(of.Select(r => r.Fell)):0.0} ({MiddleOf(of.Select(r => r.Open)):0.0})")) + " |");
            }
        }
    }
}

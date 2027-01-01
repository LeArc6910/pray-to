using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Game.Core;

namespace CoreSandbox
{
    // --balance-farm: the builds --balance found, in gear farmed for a shorter or a longer while at the same level, fought again
    // (Docs/BalanceCheck.md 17절). Passives and skills stay, for they come with levels and not with farming.
    static partial class BalanceSim
    {
        sealed class Farm
        {
            public string Name;
            // How many pieces out of a hundred are the legendary or the set piece the build wants, and how many affixes the ones it wants.
            public int Best, Wanted;
            // Affixes come as they drop: any tier the item level allows, any roll. Otherwise the highest tier.
            public bool AsDropped;
            // Where in its range a roll is, 0 to 1; below 0 anywhere.
            public double Roll;
            // 0 none, 1 half the sockets, 2 all of them.
            public int Runes;
            public Func<BalanceStage, Rarity> Rarity;
            public Func<BalanceStage, int> Affixes, Upgrade;
            public int Draws;
        }

        static readonly Farm[] Farms =
        {
            new Farm
            {
                Name = "막 옴", Best = 0, Wanted = 0, AsDropped = true, Roll = -1, Runes = 0, Draws = 8,
                Rarity = s => s.Rarity == Rarity.Uncommon ? Rarity.Common : s.Rarity == Rarity.Rare ? Rarity.Uncommon : Rarity.Rare,
                Affixes = s => s.Rarity == Rarity.Uncommon ? 0 : s.Rarity == Rarity.Rare ? 1 : 3,
                Upgrade = s => s.Upgrade >= 3 ? 1 : 0,
            },
            new Farm
            {
                Name = "보통", Best = 50, Wanted = 50, Roll = 0.5, Runes = 1, Draws = 8,
                Rarity = s => s.Rarity, Affixes = s => s.Rarity == Rarity.Epic ? 5 : s.Affixes, Upgrade = s => s.Upgrade >= 5 ? 3 : s.Upgrade >= 3 ? 2 : s.Upgrade,
            },
            new Farm
            {
                Name = "거의 끝", Best = 75, Wanted = 80, Roll = 0.5, Runes = 2, Draws = 8,
                Rarity = s => s.Rarity, Affixes = s => s.Affixes, Upgrade = s => s.Upgrade >= 3 ? s.Upgrade - 1 : s.Upgrade,
            },
            new Farm { Name = "끝", Best = 100, Wanted = 100, Roll = 0.5, Runes = 2, Draws = 1, Rarity = s => s.Rarity, Affixes = s => s.Affixes, Upgrade = s => s.Upgrade },
            new Farm { Name = "끝+최대 굴림", Best = 100, Wanted = 100, Roll = 1, Runes = 2, Draws = 1, Rarity = s => s.Rarity, Affixes = s => s.Affixes, Upgrade = s => s.Upgrade },
        };

        public sealed class FarmRow
        {
            public string Classes { get; set; }
            public string Stage { get; set; }
            public string Farm { get; set; }
            public double Single { get; set; }
            public double Pack { get; set; }
            public double BurstSingle { get; set; }
            public double BurstPack { get; set; }
            // The single target of each draw, to see how much luck does.
            public List<double> Draws { get; set; } = new List<double>();
        }

        static Item Farmed(LootData loot, BalanceStage stage, Farm farm, BalancePiece want, GameRandom random)
        {
            bool special = want.Base.IsLegendary || want.Base.Set != null;
            var itemBase = want.Base;
            if (special && random.Next(100) >= farm.Best)
            {
                string kind = itemBase.Slot == ItemSlot.Weapon ? itemBase.Kind.Id : itemBase.Slot == ItemSlot.Chest ? "armor" : itemBase.Slot.ToString().ToLowerInvariant();
                itemBase = loot.FindBase($"{DamageBands.TierNames[stage.Tier - 1]}_{kind}")
                    ?? throw new InvalidOperationException($"{stage.Name} 광석 장비에 {kind}가 없다");
            }
            Modifier Rolled(ModifierRange r) => farm.Roll < 0 ? r.Roll(random) : new Modifier(r.Stat, r.Kind, farm.Roll == 0.5 ? (r.Min + r.Max) / 2 : (int)Math.Round(r.Min + (r.Max - r.Min) * farm.Roll), r.Tags);
            var rarity = itemBase.IsLegendary ? Rarity.Legendary : farm.Rarity(stage);
            int level = farm.AsDropped ? itemBase.Level : Math.Max(itemBase.Level, stage.Level);
            var affixes = new List<ItemAffix>();
            if (!itemBase.IsLegendary)
            {
                int count = farm.Affixes(stage), perKind = new LootConfig().RuleFor(farm.Rarity(stage)).MaxPerKind;
                bool Fits(Affix a) => a.AllowedOn(itemBase.Slot) && affixes.All(t => t.Affix != a) && affixes.Count(t => t.Affix.Kind == a.Kind) < perKind
                    && a.Tiers.Any(t => t.Level <= level && t.Weight > 0);
                void Add(Affix a)
                {
                    var tiers = a.Tiers.Where(t => t.Level <= level && t.Weight > 0).OrderByDescending(t => t.Level).ToList();
                    var tier = farm.AsDropped ? random.PickWeighted(tiers, t => t.Weight) : tiers[0];
                    affixes.Add(new ItemAffix(tier, Rolled(tier.Modifier)));
                }
                // What the build wants there; a piece it wears a legendary in has the plain filling.
                var wanted = want.Affixes.Count > 0 ? want.Affixes : BalanceGear.Fill(loot, stage, itemBase);
                foreach (var affix in wanted)
                {
                    if (affixes.Count < count && Fits(affix) && random.Next(100) < farm.Wanted) Add(affix);
                }
                while (affixes.Count < count)
                {
                    var pool = loot.Affixes.Where(Fits).ToList();
                    if (pool.Count == 0) break;
                    Add(pool[random.Next(pool.Count)]);
                }
            }
            var item = new Item(itemBase, level, rarity, itemBase.Implicits.Select(Rolled).ToList(), affixes, itemBase.MaxSockets) { Upgrade = farm.Upgrade(stage) };
            int runes = farm.Runes == 0 ? 0 : farm.Runes == 1 ? (item.Sockets.Count + 1) / 2 : item.Sockets.Count;
            for (int i = 0; i < runes && i < want.Runes.Count; i++) item.TryInsertRune(i, want.Runes[i], loot.Runewords);
            return item;
        }

        public static void RunFarm(LootData loot, ClassData classes, string only, string stages, string file, int tries)
        {
            BalanceFight.Load(loot);
            var nodes = classes.Passives.GroupBy(n => n.Name).ToDictionary(g => g.Key, g => g.First());
            var jobs = Found.Where(r => !r.Classes.Contains('+') && (only == "all" || only.Split(',').Contains(r.Classes)) && (stages == "all" || stages.Split(',').Contains(r.Stage)))
                .GroupBy(r => (r.Classes, r.Stage)).Select(g => g.OrderByDescending(r => r.Single).First()).SelectMany(r => Farms.Select(f => (Row: r, Farm: f))).ToList();
            if (jobs.Count == 0) throw new InvalidOperationException("--from에 잴 줄이 없다");
            Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, job =>
            {
                var (row, farm) = job;
                var stage = BalanceStage.All.First(s => s.Name == row.Stage);
                var owners = new[] { classes.Classes.First(c => c.Id == row.Classes) };
                var want = row.Gear.Select(g => Piece(loot, g)).ToList();
                var got = new FarmRow { Classes = row.Classes, Stage = row.Stage, Farm = farm.Name };
                for (int draw = 0; draw < farm.Draws; draw++)
                {
                    var random = new GameRandom((ulong)(1000 + draw));
                    var build = new BalanceBuild { Classes = owners, Level = stage.Level, Rank = Rank(owners, stage.Level) };
                    build.Items = want.Select(p => Farmed(loot, stage, farm, p, random)).ToList();
                    build.Passives = Spend(classes, build, row.Keystones.Select(k => nodes[k]).ToList());
                    // The same way of playing, looked over again a little: less mana and slower hands ask for another order.
                    BalanceResult Play(string plan, bool many, float look, float seconds, bool burst, ulong seed) =>
                        Average(loot, build, BalanceSearch.Improve(loot, build, Fit(Plan(plan), build), many, look, tries, seed, burst).Plan, many, seconds, burst);
                    double single = Play(row.Plan, false, Look, Long, false, 61).Main;
                    got.Draws.Add(single);
                    got.Single += single / farm.Draws;
                    got.Pack += Play(row.PackPlan, true, Look, Long, false, 62).Pack / farm.Draws;
                    got.BurstSingle += Play(row.BurstPlan, false, Burst, Burst, true, 63).Main / farm.Draws;
                    got.BurstPack += Play(row.BurstPackPlan, true, Burst, Burst, true, 64).Pack / farm.Draws;
                }
                lock (Json)
                {
                    File.AppendAllText(file, JsonSerializer.Serialize(got, Json) + "\n");
                    Console.WriteLine($"{got.Stage} {got.Classes,-14} {got.Farm,-8} 한 대상 {got.Single,8:0} 무리 {got.Pack,8:0} 순간 {got.BurstSingle,8:0} / {got.BurstPack,8:0}");
                }
            });
        }
    }
}

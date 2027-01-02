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
    // --balance: how much every class can deal at each stage with the gear, passives, runes and play that suit it best
    // (Docs/BalanceCheck.md). The answers go to a json file; --balance-table reads them back.
    static partial class BalanceSim
    {
        public const float Long = 90, Burst = 12;
        // What a search tries is fought for a shorter while; what is kept is measured over the long one.
        const float Look = 45;

        // What a run found for one class (or two) at one stage.
        public sealed class Row
        {
            public string Classes { get; set; }
            public string Stage { get; set; }
            public string Weapon { get; set; }
            public int Rank { get; set; }
            public double Single { get; set; }
            public double Pack { get; set; }
            public double BurstSingle { get; set; }
            public double BurstPack { get; set; }
            // Sword, bow or staff in hand and nothing else: the basic attack of the same build.
            public double Basic { get; set; }
            public double ManaShort { get; set; }
            public float Health { get; set; }
            public float Far { get; set; }
            // What it deals keeping five tiles off the whole fight, played for that.
            public double Away { get; set; }
            public Dictionary<string, double> By { get; set; }
            public Dictionary<string, double> PackBy { get; set; }
            public Dictionary<string, double> BurstPackBy { get; set; }
            public Dictionary<string, int> Uses { get; set; }
            public Dictionary<string, double> Weapons { get; set; } = new Dictionary<string, double>();
            // The single-target number with one growth taken away or put on, over the number with it as it was.
            public Dictionary<string, double> Without { get; set; } = new Dictionary<string, double>();
            public List<string> Gear { get; set; }
            public List<string> Keystones { get; set; }
            public string Plan { get; set; }
            public string PackPlan { get; set; }
            public string BurstPlan { get; set; }
            public string BurstPackPlan { get; set; }
        }

        static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            WriteIndented = false, IncludeFields = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        public static PoiDefinition Might;

        // --from: what earlier runs found, to go on from instead of from nothing.
        public static readonly List<Row> Found = new List<Row>();

        public static void Remember(IEnumerable<string> files)
        {
            foreach (string line in files.SelectMany(File.ReadLines).Where(l => l.Length > 0)) Found.Add(JsonSerializer.Deserialize<Row>(line));
        }

        static BalancePlan Plan(string text) => text == null ? null : JsonSerializer.Deserialize<BalancePlan>(text, Json);

        // The plan with what the build has no level for left out, and with what the plan never saw at the end.
        static BalancePlan Fit(BalancePlan plan, BalanceBuild build)
        {
            var known = BalanceSearch.Start(build);
            plan.Order.RemoveAll(id => !known.Order.Contains(id));
            plan.Order.AddRange(known.Order.Where(id => !plan.Order.Contains(id)));
            if (plan.Ultimate == null || !known.Order.Contains(plan.Ultimate)) plan.Ultimate = known.Ultimate;
            foreach (var held in plan.Crystals.Values)
            {
                int slots = SkillSupports.SlotsFor(build.Rank);
                if (held.Count > slots) held.RemoveRange(slots, held.Count - slots);
            }
            return plan;
        }

        // "base[affix,affix|rune,rune]" as Row.Gear has it.
        static BalancePiece Piece(LootData loot, string text)
        {
            int open = text.IndexOf('[');
            string[] inside = text.Substring(open + 1).TrimEnd(']').Split('|');
            return new BalancePiece
            {
                // A weapon the game no longer has comes back as an older save's does.
                Base = loot.FindBase(OldWeapons.NowCalled(text.Substring(0, open))),
                Affixes = inside[0].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(id => loot.Affixes.First(a => a.Id == id)).ToList(),
                Runes = inside[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(id => loot.Runes.First(r => r.Id == id)).ToList(),
            };
        }

        public static void Run(LootData loot, ClassData classes, string only, string stages, int effort, string file, int seed)
        {
            BalanceFight.Load(loot);
            BalanceSearch.Seed = (ulong)seed;
            var jobs = new List<(ClassDefinition[], BalanceStage)>();
            foreach (var stage in BalanceStage.All.Where(s => stages == "all" || stages.Split(',').Contains(s.Name)))
            {
                if (only == "pairs")
                {
                    for (int a = 0; a < classes.Classes.Count; a++)
                    for (int b = a + 1; b < classes.Classes.Count; b++) jobs.Add((new[] { classes.Classes[a], classes.Classes[b] }, stage));
                }
                else
                {
                    foreach (var owner in classes.Classes.Where(c => only == "all" || only.Split(',').Contains(c.Id))) jobs.Add((new[] { owner }, stage));
                }
            }
            if (only == "pairs" && File.Exists(file))
            {
                // 190 pairs take long, so a run that was cut short goes on with the ones the file does not have. Either order of the two is the same pair.
                static string Key(string stage, IEnumerable<string> ids) => stage + ":" + string.Join("+", ids.OrderBy(i => i, StringComparer.Ordinal));
                var done = File.ReadLines(file).Where(l => l.Length > 0).Select(l => JsonSerializer.Deserialize<Row>(l, Json)).Select(r => Key(r.Stage, r.Classes.Split('+'))).ToHashSet();
                jobs.RemoveAll(j => done.Contains(Key(j.Item2.Name, j.Item1.Select(o => o.Id))));
            }
            var rows = new ConcurrentBag<Row>();
            Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, job =>
            {
                var row = Measure(loot, classes, job.Item1, job.Item2, effort);
                rows.Add(row);
                lock (Json)
                {
                    File.AppendAllText(file, JsonSerializer.Serialize(row, Json) + "\n");
                    Console.WriteLine($"{row.Stage} {row.Classes,-28} {row.Weapon,-22} 한 대상 {row.Single,8:0} 무리 {row.Pack,8:0} 순간 {row.BurstSingle,8:0} / {row.BurstPack,8:0} 마나 부족 {row.ManaShort:P0}");
                }
            });
        }

        // Effort 0 is only to see that everything runs.
        static int Tries(int tries, int effort) => effort > 0 ? tries * effort : 3;

        static SkillTag BranchOf(ClassDefinition owner) => owner.Weapon;

        static Row Measure(LootData loot, ClassData classes, ClassDefinition[] owners, BalanceStage stage, int effort)
        {
            bool pair = owners.Length > 1;
            var build = new BalanceBuild { Classes = owners, Level = stage.Level };
            build.Rank = Rank(owners, stage.Level);
            var weapons = BalanceGear.Weapons.Where(w => owners.Any(o => o.Weapon == BalanceGear.BranchOf(w))).ToList();
            var pieces = BalanceGear.Plain(loot, stage, weapons[0]);
            build.Items = BalanceGear.Make(loot, stage, pieces);
            build.Passives = Spend(classes, build, new List<PassiveNode>());

            BalancePlan plan = null;
            double score = 0;
            var before = Found.Where(r => r.Classes == string.Join("+", owners.Select(o => o.Id))).ToList();
            if (before.Count > 0) return GoOn(loot, classes, build, stage, before, effort);
            if (pair && owners.All(o => Found.Any(r => r.Classes == o.Id && r.Stage == stage.Name))) return GoOnTogether(loot, classes, build, stage, effort);
            // The first look for a way to play is taken from more than one start, for a hill climb stops on small hills.
            for (int start = 0; start < 2; start++)
            {
                var (found, got) = BalanceSearch.Improve(loot, build, BalanceSearch.Start(build, start == 1), false, Look, Tries(120, effort), (ulong)start + 1);
                if (got > score) (plan, score) = (found, got);
            }
            if (pair)
            {
                // Only the first class's device works, so the other order is another build.
                var turned = build.Copy();
                turned.Classes = owners = owners.Reverse().ToArray();
                var (found, got) = BalanceSearch.Improve(loot, turned, BalanceSearch.Start(turned), false, Look, Tries(120, effort), 3);
                if (got > score) (plan, score, build) = (found, got, turned);
                else owners = build.Classes;
            }
            double With(List<BalancePiece> worn)
            {
                var other = build.Copy();
                other.Items = BalanceGear.Make(loot, stage, worn);
                return BalanceSearch.Score(loot, other, plan, false, Look);
            }
            void Search(int tries, ulong seed) => (plan, score) = BalanceSearch.Improve(loot, build, plan, false, Look, tries, seed);
            void Wear(List<BalancePiece> worn)
            {
                pieces = worn;
                build.Items = BalanceGear.Make(loot, stage, worn);
            }

            Wear(BalanceGear.Tune(loot, stage, pieces, With, Useful(build) | build.Items[0].Base.Kind.Branch));
            // Each kind of weapon in the same hands, its own affixes and way of playing looked for again.
            var row = new Row { Classes = string.Join("+", owners.Select(o => o.Id)), Stage = stage.Name, Rank = build.Rank };
            var kept = (Pieces: pieces, Plan: plan, Score: With(pieces));
            var firstPlan = plan;
            var firstPieces = pieces;
            foreach (string weapon in weapons)
            {
                plan = firstPlan;
                var worn = firstPieces.Select(p => p.Copy()).ToList();
                worn[0].Base = loot.FindBase($"{DamageBands.TierNames[stage.Tier - 1]}_{weapon}");
                Wear(worn);
                Search(Tries(pair ? 25 : 60, effort), 11);
                Wear(BalanceGear.Tune(loot, stage, worn, With, Useful(build) | build.Items[0].Base.Kind.Branch));
                if (!pair) Search(Tries(40, effort), 12);
                row.Weapons[weapon] = score;
                if (score > kept.Score) kept = (pieces, plan, score);
            }
            plan = kept.Plan;
            Wear(kept.Pieces);
            return Finish(loot, classes, build, stage, pieces, plan, row, effort, new List<BalancePlan>());
        }

        // The best of what was found before (at this stage with its gear, at another only the way to play), gone on from.
        static Row GoOn(LootData loot, ClassData classes, BalanceBuild build, BalanceStage stage, List<Row> before, int effort)
        {
            var here = before.Where(r => r.Stage == stage.Name).OrderByDescending(r => r.Single).ToList();
            if (here.Count == 0) throw new InvalidOperationException($"--from에 {stage.Name} {before[0].Classes} 줄이 없다");
            BalanceBuild best = null;
            List<BalancePiece> pieces = null;
            BalancePlan plan = null;
            double score = -1;
            var nodes = classes.Passives.GroupBy(n => n.Name).ToDictionary(g => g.Key, g => g.First());
            void Try(Row worn, string text, ulong seed)
            {
                var next = build.Copy();
                var gear = worn.Gear.Select(g => Piece(loot, g)).ToList();
                next.Items = BalanceGear.Make(loot, stage, gear);
                next.Passives = Spend(classes, next, worn.Keystones.Select(k => nodes[k]).ToList());
                var (found, got) = BalanceSearch.Improve(loot, next, Fit(Plan(text), next), false, Look, Tries(40, effort), seed);
                if (got > score) (best, pieces, plan, score) = (next, gear, found, got);
            }
            ulong n = 50;
            foreach (var r in here.Take(3)) Try(r, r.Plan, n++);
            // A way to play that did best somewhere else may do well here too.
            foreach (var r in before.Where(r => r.Stage != stage.Name).GroupBy(r => r.Stage).Select(g => g.OrderByDescending(r => r.Single).First())) Try(here[0], r.Plan, n++);
            var row = new Row { Classes = here[0].Classes, Stage = stage.Name, Rank = build.Rank };
            var plans = before.SelectMany(r => new[] { r.Plan, r.PackPlan, r.BurstPlan, r.BurstPackPlan }).Where(p => p != null).Distinct().Select(p => Fit(Plan(p), best)).ToList();
            foreach (string weapon in here[0].Weapons.Keys) row.Weapons[weapon] = here.Max(r => r.Weapons.GetValueOrDefault(weapon));
            Finish(loot, classes, best, stage, pieces, plan, row, effort, plans);
            if (row.Classes.Contains('+')) return row;
            // The kinds of weapon side by side: the tier's plain one of each in the finished build, played for it.
            var last = row.Gear.Select(g => Piece(loot, g)).ToList();
            foreach (string weapon in here[0].Weapons.Keys)
            {
                var worn = last.Select(p => p.Copy()).ToList();
                worn[0].Base = loot.FindBase($"{DamageBands.TierNames[stage.Tier - 1]}_{weapon}");
                if (worn[0].Affixes.Count == 0) worn[0].Affixes = BalanceGear.Fill(loot, stage, worn[0].Base);
                worn[0].Runes = worn[0].Runes.Take(worn[0].Base.MaxSockets).ToList();
                var other = best.Copy();
                other.Items = BalanceGear.Make(loot, stage, worn);
                row.Weapons[weapon] = BalanceSearch.Improve(loot, other, Plan(row.Plan), false, Look, Tries(40, effort), n++).Score;
            }
            return row;
        }

        // Two classes, gone on from the best each found alone: either one first (only the first's device works) in its own
        // gear, with the other's skills left off, after its own, or in turn with them. So a pair is never far below the
        // better of the two.
        static Row GoOnTogether(LootData loot, ClassData classes, BalanceBuild build, BalanceStage stage, int effort)
        {
            Row Best(ClassDefinition owner) => Found.Where(r => r.Classes == owner.Id && r.Stage == stage.Name).OrderByDescending(r => r.Single).First();
            var nodes = classes.Passives.GroupBy(n => n.Name).ToDictionary(g => g.Key, g => g.First());
            BalanceBuild best = null;
            List<BalancePiece> pieces = null;
            BalancePlan plan = null;
            double score = -1;
            ulong n = 70;
            foreach (var owners in new[] { build.Classes, build.Classes.Reverse().ToArray() })
            {
                Row first = Best(owners[0]), second = Best(owners[1]);
                foreach (var worn in new[] { first, second })
                {
                    var next = build.Copy();
                    next.Classes = owners;
                    var gear = worn.Gear.Select(g => Piece(loot, g)).ToList();
                    next.Items = BalanceGear.Make(loot, stage, gear);
                    next.Passives = Spend(classes, next, worn.Keystones.Select(k => nodes[k]).ToList());
                    var starts = Enumerable.Range(0, 3).Select(way => Fit(Joined(Plan(worn.Plan), Plan((worn == first ? second : first).Plan), way), next)).ToList();
                    var start = starts.OrderByDescending(p => BalanceSearch.Score(loot, next, p, false, Look)).First();
                    var (found, got) = BalanceSearch.Improve(loot, next, start, false, Look, Tries(60, effort), n++);
                    if (got > score) (best, pieces, plan, score) = (next, gear, found, got);
                }
            }
            var row = new Row { Classes = string.Join("+", best.Classes.Select(o => o.Id)), Stage = stage.Name, Rank = build.Rank };
            Row one = Best(best.Classes[0]), two = Best(best.Classes[1]);
            var plans = new List<BalancePlan>();
            foreach (var (a, b) in new[] { (one, two), (two, one) })
            foreach (var part in new Func<Row, string>[] { r => r.PackPlan, r => r.BurstPlan, r => r.BurstPackPlan })
            foreach (int way in new[] { 0, 2 }) plans.Add(Fit(Joined(Plan(part(a)), Plan(part(b)), way), best));
            return Finish(loot, classes, best, stage, pieces, plan, row, effort, plans);
        }

        // The rank the skills in use reach. Two classes have twice the skills to learn but the same eight slots, so a pair
        // learns what it uses and no more: it gets the rank one class gets, not the points spread over both.
        internal static int Rank(IReadOnlyList<ClassDefinition> owners, int level) =>
            owners.Max(o => TestKit.BuiltRank(ClassRules.AllSkillsFor(new[] { o }).Where(s => s.Level <= level).ToList(), level));

        // way 0: the second's skills are off, 1: after the first's, 2: one of each in turn.
        static BalancePlan Joined(BalancePlan first, BalancePlan second, int way)
        {
            var plan = first.Copy();
            var more = second.Order.Where(id => !plan.Order.Contains(id)).ToList();
            if (way < 2) plan.Order.AddRange(more);
            else for (int i = 0; i < more.Count; i++) plan.Order.Insert(Math.Min(plan.Order.Count, 2 * i + 1), more[i]);
            foreach (string id in more)
            {
                if (way == 0 || second.Off.Contains(id)) plan.Off.Add(id);
                if (second.Gates.TryGetValue(id, out var gate)) plan.Gates[id] = gate;
                if (second.Crystals.TryGetValue(id, out var held)) plan.Crystals[id] = new List<SupportKind>(held);
                if (second.Still.Contains(id)) plan.Still.Add(id);
            }
            foreach (var fork in second.Forks) plan.Forks.TryAdd(fork.Key, fork.Value);
            return plan;
        }

        static Row Finish(LootData loot, ClassData classes, BalanceBuild build, BalanceStage stage, List<BalancePiece> pieces, BalancePlan plan, Row row, int effort, List<BalancePlan> others)
        {
            bool pair = build.Classes.Length > 1;
            double score = 0;
            double With(List<BalancePiece> worn)
            {
                var other = build.Copy();
                other.Items = BalanceGear.Make(loot, stage, worn);
                return BalanceSearch.Score(loot, other, plan, false, Look);
            }
            void Search(int tries, ulong seed) => (plan, score) = BalanceSearch.Improve(loot, build, plan, false, Look, tries, seed);
            void Wear(List<BalancePiece> worn)
            {
                pieces = worn;
                build.Items = BalanceGear.Make(loot, stage, worn);
            }
            GrowKeystones(loot, classes, build, () => BalanceSearch.Score(loot, build, plan, false, Look));
            Wear(BalanceGear.Upgrade(loot, stage, pieces, With, pieces[0].Base.Kind.Branch));
            Search(Tries(80, effort), 21);
            Wear(BalanceGear.Tune(loot, stage, pieces, With, Useful(build) | build.Items[0].Base.Kind.Branch));
            Search(Tries(80, effort), 22);

            var single = Average(loot, build, plan, false, Long, false);
            row.Single = single.Main;
            row.By = single.By;
            row.Uses = single.Uses;
            row.ManaShort = single.ManaShort;
            row.Health = plan.Health;
            row.Far = plan.Far;
            row.Weapon = pieces[0].Base.Id;
            row.Gear = pieces.Select(p => p.Base.Id + "[" + string.Join(",", p.Affixes.Select(a => a.Id)) + "|" + string.Join(",", p.Runes.Select(r => r.Id)) + "]").ToList();
            row.Keystones = build.Passives.Where(n => n.Id.Contains("_k")).Select(n => n.Name).ToList();
            row.Plan = JsonSerializer.Serialize(plan, Json);
            var bare = build.Copy();
            bare.NoSkills = bare.NoUltimate = bare.NoArt = true;
            row.Basic = Average(loot, bare, plan, false, 30, false).Main;

            // The same gear in other fights, played for them. What was found for one fight is a start for the next, for
            // the long fight can hide what a short one shows.
            BalancePlan From(bool many, float seconds, bool burst, int tries, ulong seed, params BalancePlan[] starts)
            {
                var first = starts.Concat(others).OrderByDescending(p => BalanceSearch.Score(loot, build, p, many, seconds, burst)).First();
                return BalanceSearch.Improve(loot, build, first, many, seconds, Tries(tries, effort), seed, burst).Plan;
            }
            var opening = BalanceSearch.Start(build);
            var packPlan = From(true, Look, false, 60, 31, plan, opening);
            var burstPlan = From(false, Burst, true, 200, 32, plan, opening);
            var burstPack = From(true, Burst, true, 100, 33, packPlan, burstPlan, opening);
            packPlan = From(true, Look, false, 60, 36, packPlan, burstPack);
            var pack = Average(loot, build, packPlan, true, Long, false);
            row.Pack = pack.Pack;
            row.PackBy = pack.By;
            row.BurstSingle = Average(loot, build, burstPlan, false, Burst, true).Main;
            row.PackPlan = JsonSerializer.Serialize(packPlan, Json);
            row.BurstPlan = JsonSerializer.Serialize(burstPlan, Json);
            row.BurstPackPlan = JsonSerializer.Serialize(burstPack, Json);
            var burstMany = Average(loot, build, burstPack, true, Burst, true);
            row.BurstPack = burstMany.Pack;
            row.BurstPackBy = burstMany.By;
            row.Away = row.Single;
            if (pieces[0].Base.Kind.Branch != SkillTag.Melee && plan.Far < 5)
            {
                var off = build.Copy();
                off.Far = 5;
                row.Away = Average(loot, off, BalanceSearch.Improve(loot, off, plan, false, Look, Tries(80, effort), 34).Plan, false, Long, false).Main;
            }
            if (!pair) Weigh(loot, classes, build, plan, stage, pieces, row, effort);
            return row;
        }

        // Several seeds, so that one lucky row of criticals does not make a class.
        static BalanceResult Average(LootData loot, BalanceBuild build, BalancePlan plan, bool pack, float seconds, bool burst)
        {
            const int Runs = 6;
            var sum = new BalanceResult();
            for (int i = 0; i < Runs; i++)
            {
                var one = BalanceFight.Run(loot, build, plan, pack, seconds, (ulong)(100 + i), burst);
                sum.Main += one.Main / Runs;
                sum.Pack += one.Pack / Runs;
                sum.ManaShort += one.ManaShort / Runs;
                foreach (var p in one.By) sum.By[p.Key] = sum.By.GetValueOrDefault(p.Key) + p.Value / Runs;
                if (i == 0) sum.Uses = one.Uses;
            }
            return sum;
        }

        // Each growth on its own: what is left without it (or gained with it), the plan kept.
        static void Weigh(LootData loot, ClassData classes, BalanceBuild build, BalancePlan plan, BalanceStage stage, List<BalancePiece> pieces, Row row, int effort)
        {
            double all = row.Single;
            void Say(string name, BalanceBuild other, BalancePlan other_ = null) =>
                row.Without[name] = Average(loot, other, other_ ?? plan, false, Long, false).Main / all;
            BalanceBuild Worn(Action<BalancePiece> change, BalanceStage at = null)
            {
                var worn = pieces.Select(p => p.Copy()).ToList();
                foreach (var piece in worn) change(piece);
                var other = build.Copy();
                other.Items = BalanceGear.Make(loot, at ?? stage, worn);
                return other;
            }
            BalanceBuild But(Action<BalanceBuild> change)
            {
                var other = build.Copy();
                change(other);
                return other;
            }
            Say("룬 없이", Worn(p => p.Runes.Clear()));
            Say("접사 없이", Worn(p => p.Affixes.Clear()));
            Say("강화 없이", Worn(_ => { }, new BalanceStage { Level = stage.Level, Tier = stage.Tier, Rarity = stage.Rarity, Affixes = stage.Affixes }));
            Say("전설·세트 없이", Worn(p =>
            {
                if (!p.Base.IsLegendary && p.Base.Set == null) return;
                string kind = p.Base.Slot == ItemSlot.Weapon ? row.Weapons.OrderByDescending(w => w.Value).First().Key
                    : p.Base.Slot == ItemSlot.Chest ? "armor" : p.Base.Slot.ToString().ToLowerInvariant();
                p.Base = loot.FindBase($"{DamageBands.TierNames[stage.Tier - 1]}_{kind}");
                if (p.Affixes.Count == 0) p.Affixes = BalanceGear.Fill(loot, stage, p.Base);
                p.Runes = p.Runes.Take(p.Base.MaxSockets).ToList();
            }));
            Say("특성 없이", But(b => b.Passives.Clear()));
            Say("결정 없이", But(b => b.NoCrystals = true));
            Say("갈래 없이", But(b => b.NoForks = true));
            Say("필살기 없이", But(b => b.NoUltimate = true));
            Say("무기 기술 없이", But(b => b.NoArt = true));
            Say("스킬 1단계", But(b => b.Rank = 1));
            Say("평타 없이", But(b => b.NoBasic = true));
            void Again(string name, BalanceBuild other, int tries = 40) => Say(name, other, BalanceSearch.Improve(loot, other, plan, false, Look, effort > 0 ? tries : 0, 35).Plan);
            Again("보통 적", But(b => b.Common = true));
            if (plan.Health < 1)
            {
                var whole = plan.Copy();
                whole.Health = 1;
                Say("생명력 가득", build, whole);
            }
            Again("등 뒤", But(b => b.Behind = true));
            Again("1초 걸러 움직임", But(b => b.Moving = true));
            Again("곁의 적이 2초마다 쓰러짐", But(b => b.Falls = 60));
            Again("힘의 제단", But(b => { b.Blessing = Might.Id; b.Shrine = Might; }), 0);
            foreach (var food in loot.Consumables.Where(c => c.Id is "spicy_fry" or "eel_skewer" or "abyss_feast" or "star_punch" or "grilled_corn" or "kimchi_stew"))
                Say("음식 " + food.Name, But(b => b.Food = food.Id));
            foreach (var rune in loot.Runes.Where(r => r.Level <= stage.Level))
                Say("룬 " + rune.Name + "만", Worn(p => p.Runes = Enumerable.Repeat(rune, p.Base.MaxSockets).ToList()));
            foreach (var word in loot.Runewords.Where(w => w.Runes.All(r => r.Level <= stage.Level)))
                Say("문장 " + word.Name, Worn(p => { if (word.Slots.Contains(p.Base.Slot) && p.Base.MaxSockets >= word.Runes.Count) p.Runes = word.Runes.ToList(); }));
        }

        // ---- 특성 ----

        static float Worth(PassiveNode node, SkillTag useful) => node.Modifiers.Where(m => m.Tags == SkillTag.None || (m.Tags & useful) != 0).Sum(m =>
        {
            float sign = m.Kind == ModifierKind.More ? 1.5f : 1;
            return m.Stat switch
            {
                StatType.Damage => m.Kind == ModifierKind.Flat ? 3f * m.Value : sign * m.Value,
                StatType.AttackSpeed => 0.8f * sign * m.Value,
                StatType.CritChance => 1.2f * m.Value,
                StatType.CritDamage => 0.4f * m.Value,
                StatType.SkillRank => 15f * m.Value,
                StatType.CooldownRecovery => 0.8f * m.Value,
                StatType.SkillDuration => 0.2f * m.Value,
                StatType.ManaRegen => 1.5f * m.Value,
                StatType.MaxMana => 0.1f * m.Value,
                _ => 0f,
            };
        });

        static SkillTag Useful(BalanceBuild build)
        {
            var tags = SkillTag.None;
            foreach (var owner in build.Classes)
            {
                tags |= owner.Weapon;
                foreach (var skill in owner.Skills) if (skill.Damage > 0 || skill.Kind == SkillKind.Buff) tags |= skill.Tags;
            }
            return tags;
        }

        // Points spent: first the shortest way to each of the wanted nodes, then what helps the class most next to
        // what is held already.
        internal static List<PassiveNode> Spend(ClassData classes, BalanceBuild build, List<PassiveNode> wanted)
        {
            int points = build.Level - 1;
            var useful = Useful(build);
            var held = new List<PassiveNode>();
            foreach (var goal in wanted)
            {
                foreach (var step in Way(classes, held, goal))
                {
                    if (held.Count < points) held.Add(step);
                }
            }
            while (held.Count < points)
            {
                var open = classes.Passives.Where(n => !n.IsStart && !held.Contains(n) && n.Links.Any(l => l.IsStart || held.Contains(l))).ToList();
                if (open.Count == 0) break;
                held.Add(open.OrderByDescending(n => Worth(n, useful) + 0.5f * n.Links.Where(l => !l.IsStart && !held.Contains(l)).Select(l => Worth(l, useful)).DefaultIfEmpty(0).Max()).First());
            }
            return held;
        }

        static List<PassiveNode> Way(ClassData classes, List<PassiveNode> held, PassiveNode goal)
        {
            if (held.Contains(goal)) return new List<PassiveNode>();
            var from = new Dictionary<PassiveNode, PassiveNode>();
            var queue = new Queue<PassiveNode>();
            foreach (var node in classes.Passives.Where(n => n.IsStart || held.Contains(n)))
            {
                from[node] = null;
                queue.Enqueue(node);
            }
            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                if (node == goal) break;
                foreach (var next in node.Links.Concat(classes.Passives.Where(n => n.Links.Contains(node))))
                {
                    if (from.ContainsKey(next)) continue;
                    from[next] = node;
                    queue.Enqueue(next);
                }
            }
            var way = new List<PassiveNode>();
            if (!from.ContainsKey(goal)) return way;
            for (var node = goal; node != null && !node.IsStart && !held.Contains(node); node = from[node]) way.Insert(0, node);
            return way;
        }

        // Up to four keystones, each kept only when the fight says so.
        static void GrowKeystones(LootData loot, ClassData classes, BalanceBuild build, Func<double> score)
        {
            var wanted = new List<PassiveNode>();
            double best = score();
            for (int round = 0; round < 4; round++)
            {
                PassiveNode pick = null;
                var bestHeld = build.Passives;
                foreach (var node in classes.Passives.Where(n => n.Id.Contains("_k") && !wanted.Contains(n)))
                {
                    build.Passives = Spend(classes, build, wanted.Append(node).ToList());
                    if (!build.Passives.Contains(node)) continue;
                    double got = score();
                    if (got <= best * 1.003) continue;
                    (best, pick, bestHeld) = (got, node, build.Passives);
                }
                build.Passives = bestHeld;
                if (pick == null) break;
                wanted.Add(pick);
            }
        }
    }
}

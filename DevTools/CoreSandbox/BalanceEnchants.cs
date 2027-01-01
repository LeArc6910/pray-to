using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // --balance-enchant: the builds --balance found against targets that resist the class's own element or are weak to one,
    // with the weapon plain and with each element the smith puts on it (Docs/ElementRework.md 4.4, Docs/BalanceCheck.md 19).
    // Every number is over the same build's against a target with no resistances and nothing on the weapon.
    static partial class BalanceSim
    {
        static readonly SkillTag[] Puts = new[] { SkillTag.None }.Concat(World.ElementOrder).ToArray();

        // What a boss and a monster of the game commonly have: the caps the one way, a middling weakness the other.
        const int BossWeak = 20, MonsterWeak = 25;
        // A class whose numbers fall by less than this against a boss that resists any one element has none of its own.
        const double Plain = 0.03;

        sealed class Against
        {
            public SkillTag Own;
            public double Dps, Pack, Share;
            public double Free, Weak, Resisted, Met, Turned;
            public SkillTag FreeBy, MetBy;
            public double PackResisted, PackMet, PackTurned;
        }

        public static void RunEnchants(LootData loot, ClassData classes, string only, string stages)
        {
            BalanceFight.Load(loot);
            foreach (var stage in BalanceStage.All.Where(s => stages == "all" || stages.Split(',').Contains(s.Name)))
            {
                var owners = classes.Classes.Where(c => only == "all" || only.Split(',').Contains(c.Id)).ToList();
                var found = owners.AsParallel().AsOrdered().Select(o => Weigh(loot, classes, stage, o)).ToList();
                Console.WriteLine($"\n### {stage.Name}: 보스 하나 (인첸트 없이 저항 없는 상대를 때린 것이 1.00)\n\n| 직업 | 제 속성 | 그 몫 | 보통 상대, 가장 좋은 인첸트 | 제 속성이 약점(−{BossWeak}) | 제 속성 저항 {ElementResists.BossCap} | 거기에 다른 인첸트 | 저항 {ElementResists.BossCap}에 다른 약점 −{BossWeak}, 그 인첸트 |");
                Console.WriteLine("|---|---|---|---|---|---|---|---|");
                string Name(SkillTag e) => e == SkillTag.None ? "-" : e.ToString();
                for (int i = 0; i < owners.Count; i++)
                {
                    var f = found[i];
                    Console.WriteLine($"| {owners[i].Name} | {Name(f.Own)} | {f.Share:0.00} | {f.Free:0.00} {Name(f.FreeBy)} | {f.Weak:0.00} | {f.Resisted:0.00} | {f.Met:0.00} {Name(f.MetBy)} | {f.Turned:0.00} |");
                }
                Console.WriteLine($"\n### {stage.Name}: 무리 (저항 {ElementResists.MonsterCap}, 다른 약점 −{MonsterWeak})\n\n| 직업 | 제 속성 저항 | 거기에 다른 인첸트 | 다른 약점까지 있을 때 그 인첸트 |\n|---|---|---|---|");
                for (int i = 0; i < owners.Count; i++) Console.WriteLine($"| {owners[i].Name} | {found[i].PackResisted:0.00} | {found[i].PackMet:0.00} | {found[i].PackTurned:0.00} |");
            }
        }

        static Against Weigh(LootData loot, ClassData classes, BalanceStage stage, ClassDefinition owner)
        {
            var row = Found.Where(r => r.Classes == owner.Id && r.Stage == stage.Name).OrderByDescending(r => r.Single).First();
            var build = new BalanceBuild { Classes = new[] { owner }, Level = stage.Level, Rank = row.Rank };
            build.Items = BalanceGear.Make(loot, stage, row.Gear.Select(g => Piece(loot, g)));
            var nodes = classes.Passives.GroupBy(n => n.Name).ToDictionary(g => g.Key, g => g.First());
            build.Passives = Spend(classes, build, row.Keystones.Select(k => nodes[k]).ToList());
            double Deal(bool pack, SkillTag put, string resist)
            {
                var held = build.Copy();
                // Each fight its own weapon: the enchant is written on the thing itself.
                held.Items = BalanceGear.Make(loot, stage, row.Gear.Select(g => Piece(loot, g)));
                held.Enchant = put;
                held.Resist = resist;
                var fought = BalanceFight.Run(loot, held, Fit(Plan(pack ? row.PackPlan ?? row.Plan : row.Plan), held), pack, Long);
                return pack ? fought.Pack : fought.Main;
            }
            string Of(SkillTag e, int percent) => e.ToString().ToLowerInvariant() + ":" + percent;
            var got = new Against { Dps = Deal(false, SkillTag.None, null), Pack = Deal(true, SkillTag.None, null) };
            var cut = World.ElementOrder.Select(e => (Element: e, Dps: Deal(false, SkillTag.None, Of(e, ElementResists.BossCap)))).OrderBy(c => c.Dps).First();
            bool plain = cut.Dps > got.Dps * (1 - Plain);
            got.Own = plain ? SkillTag.None : cut.Element;
            got.Share = plain ? 0 : (1 - cut.Dps / got.Dps) * 100 / ElementResists.BossCap;
            var free = Puts.Select(e => (Element: e, Dps: Deal(false, e, null))).OrderByDescending(c => c.Dps).First();
            (got.Free, got.FreeBy) = (free.Dps / got.Dps, free.Element);
            var other = got.Own == SkillTag.Fire ? SkillTag.Cold : SkillTag.Fire;
            string resisted = plain ? null : Of(got.Own, ElementResists.BossCap), bare = plain ? "" : resisted + "|";
            got.Weak = plain ? 1 : Deal(false, SkillTag.None, Of(got.Own, -BossWeak)) / got.Dps;
            got.Resisted = plain ? 1 : cut.Dps / got.Dps;
            var met = Puts.Select(e => (Element: e, Dps: Deal(false, e, resisted))).OrderByDescending(c => c.Dps).First();
            (got.Met, got.MetBy) = (met.Dps / got.Dps, met.Element);
            got.Turned = Deal(false, other, bare + Of(other, -BossWeak)) / got.Dps;
            string many = plain ? null : Of(got.Own, ElementResists.MonsterCap), few = plain ? "" : many + "|";
            got.PackResisted = plain ? 1 : Deal(true, SkillTag.None, many) / got.Pack;
            got.PackMet = Deal(true, other, many) / got.Pack;
            got.PackTurned = Deal(true, other, few + Of(other, -MonsterWeak)) / got.Pack;
            return got;
        }
    }
}

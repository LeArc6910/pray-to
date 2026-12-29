using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace CoreSandbox
{
    // What a boss weapon's trait adds to its basic attack (Docs/WeaponTable.md 4절). Every weapon goes through the same
    // scripted fight twice, with and without its trait: it stands and swings, steps aside, rolls every five seconds, is
    // struck every four, and the target winds up a third of the time. What it adds is then weighed by how much of a
    // player's damage is basic attacks at that level, and the weapon's own damage is lowered by that.
    static class TraitGauge
    {
        const float Seconds = 60;
        const string File = "DevTools/WeaponTable/trait_gain.csv";

        // The basic attack's share of a build's damage on one target, by the level its boss is met (Docs/BalanceCheck.md, "평타 없이").
        static double BasicShare(int level)
        {
            var known = new (int Level, double Share)[] { (10, 0.67), (25, 0.17), (45, 0.12), (60, 0.10) };
            if (level <= known[0].Level) return known[0].Share;
            for (int i = 1; i < known.Length; i++)
            {
                if (level > known[i].Level) continue;
                double t = (level - known[i - 1].Level) / (double)(known[i].Level - known[i - 1].Level);
                return known[i - 1].Share + (known[i].Share - known[i - 1].Share) * t;
            }
            return known[known.Length - 1].Share;
        }

        // TraitWave → trait_wave, as the sheet writes it.
        static string NameOf(GearEffectKind kind) => "trait_" + kind.ToString().Substring("Trait".Length).ToLowerInvariant();

        public static void Run(LootData loot, bool write)
        {
            var rows = loot.Bases.Where(b => b.Trait != null).AsParallel().AsOrdered().Select(weapon =>
            {
                double one = 0, pack = 0;
                for (ulong seed = 1; seed <= 3; seed++)
                {
                    one += Fight(loot, weapon, 1, false, seed) / Fight(loot, weapon, 1, true, seed) - 1;
                    pack += Fight(loot, weapon, 4, false, seed) / Fight(loot, weapon, 4, true, seed) - 1;
                }
                return (Trait: NameOf(weapon.Trait.Value.Kind), Boss: weapon.Legendary, Weapon: weapon.Kind.Id, One: one / 3, Pack: pack / 3, Share: BasicShare(weapon.Level));
            }).ToList();
            var gains = new List<string>();
            Console.WriteLine("보스 | 특성 | 하나(평균, 최소~최대) | 무리 넷 | 평타 몫 | 전체 피해로 치면 | 종류별(하나/무리)");
            foreach (var g in rows.GroupBy(r => (r.Boss, r.Trait)))
            {
                double one = g.Average(r => r.One), pack = g.Average(r => r.Pack), share = g.First().Share;
                // Half fights with one, half with a few.
                double worth = (one + pack) / 2 * share;
                Console.WriteLine($"{g.Key.Boss} | {g.Key.Trait} | {one:+0%} ({g.Min(r => r.One):0%}~{g.Max(r => r.One):0%}) | {pack:+0%} | {share:0%} | {worth:+0.0%} | "
                    + string.Join(", ", g.Select(r => $"{r.Weapon} {r.One:0%}/{r.Pack:0%}")));
                gains.Add($"{g.Key.Trait},{worth * 100:0.0}");
            }
            if (!write) return;
            System.IO.File.WriteAllText(File, string.Join("\n", gains) + "\n");
            Console.WriteLine($"{File}에 적었다. python3 DevTools/WeaponTable/make_weapons.py를 다시 돌린다.");
        }

        // --traits compare: each band's weapons by where they come from (Docs/WeaponTable.md 5절), against that band's hunting
        // set weapon of the same kind: the basic attack on one and on four, the damage a skill does with it, and the two
        // weighed by the basic attack's share at that level. The boss weapons once more with their traits off.
        public static void Compare(LootData loot)
        {
            string Source(ItemBase b) => b.IsEliteUnique ? "정예" : World.IsRiftSource(b.Legendary) ? "균열" : b.Trait != null ? "보스" : !b.IsLegendary && b.Set != null ? "사냥" : null;
            int Band(ItemBase b) => DamageBands.BandOfLevel(StepOf(b));
            var rows = loot.Bases.Where(b => b.Slot == ItemSlot.Weapon && !b.IsElemental).Select(b => (Weapon: b, Source: Source(b))).Where(r => r.Source != null)
                .SelectMany(r => r.Source == "보스" ? new[] { (r.Weapon, r.Source, Plain: false), (r.Weapon, Source: "보스(특성 없이)", Plain: true) } : new[] { (r.Weapon, r.Source, Plain: false) })
                .AsParallel().AsOrdered().Select(r => (r.Weapon, r.Source, One: Fight(loot, r.Weapon, 1, r.Plain, 1), Pack: Fight(loot, r.Weapon, 4, r.Plain, 1), Skill: SkillHit(loot, r.Weapon)))
                .ToList();
            var ratios = new List<(int Band, string Source, string Kind, double One, double Pack, double Skill, double All)>();
            foreach (var g in rows.GroupBy(r => (Band: Band(r.Weapon), Kind: r.Weapon.Kind.Id)))
            {
                var hunt = g.Where(r => r.Source == "사냥").ToList();
                if (hunt.Count == 0) continue;
                double one = hunt.Average(r => r.One), pack = hunt.Average(r => r.Pack), skill = hunt.Average(r => r.Skill), share = BasicShare(hunt[0].Weapon.Level);
                foreach (var r in g)
                    ratios.Add((g.Key.Band, r.Source, g.Key.Kind, r.One / one, r.Pack / pack, r.Skill / skill, share * (r.One / one + r.Pack / pack) / 2 + (1 - share) * r.Skill / skill));
            }
            Console.WriteLine("구간 | 얻는 곳 | 자루 | 평타 하나 | 평타 무리 넷 | 스킬 | 함께(평타 몫으로) | 가장 낮은 종류 | 가장 높은 종류   (같은 종류의 사냥 세트 = 1)");
            foreach (var g in ratios.GroupBy(r => (r.Band, r.Source)).OrderBy(g => g.Key.Band).ThenBy(g => Array.IndexOf(new[] { "사냥", "정예", "균열", "보스(특성 없이)", "보스" }, g.Key.Source)))
            {
                var low = g.OrderBy(r => r.All).First();
                var high = g.OrderBy(r => r.All).Last();
                Console.WriteLine($"{g.Key.Band} | {g.Key.Source} | {g.Count()} | {g.Average(r => r.One):0.00} | {g.Average(r => r.Pack):0.00} | {g.Average(r => r.Skill):0.00} | {g.Average(r => r.All):0.00} | "
                    + $"{low.Kind} {low.All:0.00} | {high.Kind} {high.All:0.00}");
            }
        }

        // What a skill of 100% does with it on average, criticals counted.
        static double SkillHit(LootData loot, ItemBase weapon)
        {
            var world = Stage(loot, weapon, true, 1, out var player, out _);
            var stats = player.Stats;
            return stats.SkillDamageFor(stats.AttackTags) * (1 + stats.CritChance / 100f * (stats.CritDamage / 100f - 1));
        }

        // The ore step of its band: a rift weapon's level is the level it is worn at, below that (45 and 48: stardust, 50).
        static int StepOf(ItemBase weapon) => World.IsRiftSource(weapon.Legendary) ? (weapon.Level / 10 + 1) * 10 : weapon.Level;

        // An open room with a player of the weapon's level holding it, in that level's plain gear.
        static World Stage(LootData loot, ItemBase weapon, bool plain, ulong seed, out Player player, out MonsterData monsters)
        {
            const int width = 27, height = 17;
            var map = new TileMap(width, height, TileType.Floor);
            for (int x = 0; x < width; x++) map[x, 0] = map[x, height - 1] = TileType.Wall;
            for (int y = 0; y < height; y++) map[0, y] = map[width - 1, y] = TileType.Wall;
            var centre = TileMap.Center(9, height / 2);
            monsters = MonsterSheet.Parse("id,name,level,health,damage,armor,speed,radius,aggro,reach,windup,cooldown,weight\ndummy,허수아비,1,1000000000,0,0,0.01,0.4,0,0.5,0.5,1,1\n");
            var world = new World(map, centre, monsters, seed, new WorldConfig { EnemyTarget = 0 }, loot) { NoTraits = plain };
            var stage = BalanceStage.All.OrderBy(s => Math.Abs(s.Level - StepOf(weapon))).First();
            var pieces = BalanceGear.Plain(loot, stage, "sword");
            pieces[0] = new BalancePiece { Base = weapon };
            var equipment = new Equipment();
            foreach (var item in BalanceGear.Make(loot, stage, pieces)) equipment.Equip(item);
            player = world.AddPlayer("bot", equipment);
            player.Experience = Leveling.TotalFor(stage.Level);
            player.RefreshStats();
            return world;
        }

        static double Fight(LootData loot, ItemBase weapon, int targets, bool plain, ulong seed)
        {
            var world = Stage(loot, weapon, plain, seed, out var player, out var monsters);
            var centre = player.Position;
            player.Facing = new Vec2(1, 0);
            world.MonstersHold = true;
            bool shoots = weapon.Kind.Attack.Shoots;
            var target = centre + new Vec2(shoots ? 4.5f : 1.1f, 0);
            var places = new[] { target, target + new Vec2(0.9f, 0.7f), target + new Vec2(0.9f, -0.7f), target + new Vec2(1.8f, 0) }.Take(targets).ToArray();
            var dummies = places.Select(p => world.SpawnEnemy(monsters.Find("dummy"), p)).ToArray();
            var ids = new HashSet<int>(dummies.Select(d => d.Id));
            world.SetAttacking(player.Id, true);
            double total = 0;
            const int cycle = 5 * World.TicksPerSecond;
            for (int tick = 0; tick < Seconds * World.TicksPerSecond; tick++)
            {
                int at = tick % cycle;
                // Three seconds and a half on the spot, two steps aside and back, then a roll in place of the last of it.
                double walk = at > cycle * 0.7 && at < cycle * 0.94 ? Math.Sin((at - cycle * 0.7) / (cycle * 0.24) * Math.PI * 4) * 0.8 : 0;
                if (at == (int)(cycle * 0.94)) world.Roll(player.Id, new Vec2(0, 1));
                player.Position = centre + new Vec2(0, (float)walk);
                player.Facing = (target - player.Position).Normalized;
                if (tick % (4 * World.TicksPerSecond) == 2 * World.TicksPerSecond) world.TraitHurt(player);
                bool winding = tick % (3 * World.TicksPerSecond) < World.TicksPerSecond;
                for (int i = 0; i < dummies.Length; i++)
                {
                    dummies[i].Position = places[i];
                    dummies[i].Health = dummies[i].MaxHealth;
                    dummies[i].State = winding ? EnemyState.Windup : EnemyState.Idle;
                    dummies[i].StateTicks = 100;
                }
                world.Step();
                foreach (var e in world.TakeEvents()) if (e.Type == SimEventType.Hit && ids.Contains(e.Target)) total += e.Amount;
            }
            return total;
        }
    }
}

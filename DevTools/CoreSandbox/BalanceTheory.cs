using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Game.Core;

namespace CoreSandbox
{
    // --balance-theory: what every class should deal by the sheets and the rules alone, worked out on paper: damage a
    // hundredth × the skill's percent × hits ÷ cooldown, with the class's own device at the share of time it can be
    // held up (Docs/BalanceCheck.md 3절). Everyone wears the same plain set and nothing is chosen for them (no
    // crystals, no ways, no weapon art), and the same build is then fought (BalanceFight) to see how far paper is off.
    static class BalanceTheory
    {
        // A skill's whole percent on one target from one use, where the sheet's number is not that by itself, and how
        // many of a pack of thirteen it reaches where the radius does not tell. "x" on the first: times the sheet.
        // Read from the rules (World.*.cs) by hand; the fight checks them.
        const string Hits = @"
counter_strike,armor; ground_slam,x2; judgement_sword,x2; shield_throw,x2,3; war_cry,0; shield_bash,x1,5; charge,x1,3
ground_rift,4800,8; berserk_whirl,zone,9; chain_pull,x1,1; blood_slash,x1,6; crush,x1,5; leap_strike,x1,6
vital_stab,x1,3; rend,x1.8,5; assassinate,x1.5,4; shadow_clone,spirit,1; fan_of_knives,x5,5; shadow_execution,x1,1; smoke_storm,zone,13
iaido,iai,4; triple_draw,iai3,4; waning_moon,x3,5; blossom_cut,x1.6,9; issen,x2.25,5; senbonzakura,zone,13; gale_slash,x1,5; foresight,x1,1; flying_swallow,x1,3
flurry_fist,x3,4; redirect,x1,1; iron_mountain,x1,4; whirlwind_kick,x1,9; collapse_fist,x3,3; ki_wave,x1.5,5; ki_burst,x3,13; hundred_fists,x20,5; shadowless_step,x2,1
volley,x5,5; chase_arrows,x5,5; power_shot,x1,1; explosive_arrow,x1,6; piercing_arrow,x1,3; hunting_hawk,hawk,1; arrow_storm,x2,13; sky_piercer,x1.3,5; arrow_rain,zone,11
quick_shot,x3,3; recoil_leap,x1,4; buckshot,x1,6; snipe,x1,5; flash_round,x1,7; powder_keg,x1,8; ricochet,x1,4; barrage,x24,6; decisive_shot,x1,5
snare,x1,4; bear_trap,x1,1; hunters_shot,x3,3; net_throw,x1,7; thorn_fence,x8,5; decoy,0,1; blast_trap,x1,7; trap_volley,x2,6; hunting_field,x1,13; drive_hunt,x1,13
gun_turret,x37,1; shell_shot,x1,6; mortar_turret,x12.5,6; move_turrets,x1,8; scatter_turret,x22,8; ammo_crate,0,1; detonate,x2,9; fire_mission,x6,3; siege_cannon,x10,8; battery,x120,3
acid_flask,x6,7; blast_vial,x1.4,7; bouncing_vial,x3,3; grand_transmutation,x10,13
fireball,x1,3; burning_ground,zone,6; meteor,x1,7; flame_burst,x3,3; fire_pillar,zone,5; combustion,x1,3; meteor_shower,4300,26; phoenix_descent,x2,5; flame_shield,zone8,4; ignite,x1,13; inferno,x1,13
chain_lightning,x1,4; lightning_leap,x1,5; ball_lightning,x0.3,6; current_chain,x1,5; lightning_rod,0,1; thunderfall,zone2,16; thunder_god,x1,13; thunder_storm,x0.12,13; overload,x1,90
ice_field,zone,7; deep_freeze,x1,13; shatter,0,0; frost_spirit,spirit,1; chill_aura,x10,9; snowstorm,zone,11; absolute_zero,x1,13; glacier,x1,7; frost_spear,x1,4; ice_bolt,x1,1
holy_bolt,x1,2; light_chain,x1,3; heavens_grace,x10,13; holy_nova,x1,9
spirits,spirit2,1; beast_call,beast,3; spirit_horde,spirit4,1; phantom_call,phantom,6; guardian,beast,3; spirit_blast,x6,5; command,x6,2; phantom_king,3460,9; spirit_legion,x10,13
soul_bolt,x1,1; raise_skeleton,0,1; skeleton_mage,0,1; corpse_explosion,0,0; life_drain,x1,5; plague,x4,9; army_of_dead,15000,2; soul_harvest,x1,13; bone_prison,x1,1; curse,0
thorn_vine,zone,4; claw,x3,5; maul,x1,8; pack_hunt,wolves,1; nature_wrath,zone,12; entangling_roots,x1,8
ward_bolt,x1,1; recall_wards,x1,6; ward_burst,x3,9; net_of_heaven,x1,13
sound_note,x1,1; discord,x1,12; echo,x1,3; requiem,x6,13
time_bolt,x1,1; aging,x1,1
";

        // What a class's device and marks are worth on everything it deals, single target: how it was reckoned is in
        // the document. The last is what it is worth before level 25, when half of them are not learned yet.
        static readonly Dictionary<string, (float Late, float Early)> Device = new Dictionary<string, (float, float)>
        {
            // 분노 평균 80(×1.24), 생명력 50%의 광폭화(×1.48), 강타 방어도 깎기(×1.1)
            ["berserker"] = (1.24f * 1.48f * 1.1f, 1.2f),
            // 독칠 40%·유지율 0.64(×1.25), 죽음의 표식(×1.14)
            ["rogue"] = (1.25f * 1.14f, 1.15f),
            // 무심 +30%·유지율 0.26, 고요한 물 치명
            ["samurai"] = (1.08f * 1.08f, 1f),
            // 표식 다섯 층(×1.2), 4칸 밖(×1.09)
            ["archer"] = (1.2f * 1.09f, 1.15f),
            // 조준 다섯 단(피해 +35%, 치명 확률 +12.5의 몫 ×1.08), 직감(×1.08). 서 있을 때의 값이다
            ["gunner"] = (1.35f * 1.08f * 1.08f, 1.4f),
            // 걸린 적 +18%(덫꾼), 유지율 0.9(×1.16), 사냥 본능 +20%·유지율 0.42(×1.08)
            ["hunter"] = (1.16f * 1.08f, 1.1f),
            // 탄약이 찬 포탑은 40% 빨리 쏜다(유지율 0.9), 숙련 +35%, 집중 포화 +40%·유지율 0.35
            ["artillery"] = (1.36f * 1.35f * 1.14f, 1.36f),
            // 힘의 병 +15%·유지율 0.6, 산의 방어도 -20~35%, 조합의 터짐
            ["alchemist"] = (1.09f * 1.12f * 1.1f, 1.1f),
            // 소환수 갈래 셋 공명(×1.2), 결속·야성(소환 몫에)
            ["summoner"] = (1.2f, 1f),
            // 저주 +20%, 유지율 0.93
            ["necromancer"] = (1.19f, 1.1f),
            // 전쟁의 노래 +15%, 박자(×1.25), 불협화음 방어도 −30%(×1.1)
            ["bard"] = (1.15f * 1.25f * 1.1f, 1.3f),
            // 잔상 40%·유지율 0.52, 노화
            ["chronomancer"] = (1.21f * 1.1f, 1.1f),
            // 혼자일 때 축복 +35%·유지율 0.58
            ["priest"] = (1.15f, 1.1f),
            // 용 10초 ×1.6
            ["druid"] = (1.09f, 1f),
            // 화상 다섯 층
            ["fire_mage"] = (1.1f, 1.1f),
        };

        public sealed class Row
        {
            public string Class { get; set; }
            public string Stage { get; set; }
            public string Weapon { get; set; }
            public double Basic { get; set; }
            public double Skills { get; set; }
            public double Ultimate { get; set; }
            public double Single { get; set; }
            public double Pack { get; set; }
            public double Burst { get; set; }
            public double BurstPack { get; set; }
            // Mana the chosen skills ask for each second, over what comes back.
            public double ManaNeed { get; set; }
            public double Fought { get; set; }
            public double FoughtPack { get; set; }
            public Dictionary<string, double> By { get; set; } = new Dictionary<string, double>();
            public Dictionary<string, double> FoughtBy { get; set; }
            // What one use of a skill deals on paper without the class's device, and that over what it deals when
            // nothing else is used.
            public Dictionary<string, double> Cast { get; set; } = new Dictionary<string, double>();
            public Dictionary<string, double> Alone { get; set; }
            public Dictionary<string, double> Weapons { get; set; } = new Dictionary<string, double>();
        }

        public static void Run(LootData loot, ClassData classes, string only, string stages, int tries, string file)
        {
            BalanceFight.Load(loot);
            var table = Hits.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim().Split(',')).Where(c => c.Length > 1).ToDictionary(c => c[0]);
            foreach (string id in table.Keys.Where(id => classes.Classes.All(c => c.Skills.All(s => s.Id != id)))) throw new InvalidOperationException("없는 스킬: " + id);
            var jobs = classes.Classes.Where(c => only == "all" || only.Split(',').Contains(c.Id))
                .SelectMany(c => BalanceStage.All.Where(s => stages == "all" || stages.Split(',').Contains(s.Name)).Select(s => (Class: c, Stage: s))).ToList();
            var rows = new Row[jobs.Count];
            Parallel.For(0, jobs.Count, i => rows[i] = Work(loot, classes, table, jobs[i].Class, jobs[i].Stage, tries));
            Console.WriteLine("단계 직업 무기 | 평타 스킬 필살기 | 한 대상 무리 | 순간 순간 무리 | 마나 요구/회복 | 싸워 본 값 (이론/싸움) 무리(이론/싸움)");
            foreach (var r in rows)
                Console.WriteLine($"{r.Stage} {r.Class,-12} {r.Weapon,-10} | {r.Basic,7:0} {r.Skills,7:0} {r.Ultimate,6:0} | {r.Single,7:0} {r.Pack,8:0} | {r.Burst,7:0} {r.BurstPack,8:0} | {r.ManaNeed,4:0.0} | {r.Fought,7:0} ({r.Single / Math.Max(1, r.Fought):0.00}) {r.FoughtPack,8:0} ({r.Pack / Math.Max(1, r.FoughtPack):0.00})");
            if (file != null) File.WriteAllLines(file, rows.Select(r => JsonSerializer.Serialize(r, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })));
        }

        static Row Work(LootData loot, ClassData classes, Dictionary<string, string[]> table, ClassDefinition owner, BalanceStage stage, int tries)
        {
            Row best = null;
            BalanceBuild worn = null;
            var weapons = new Dictionary<string, double>();
            foreach (string weapon in BalanceGear.Weapons.Where(w => BalanceGear.BranchOf(w) == owner.Weapon))
            {
                var build = new BalanceBuild { Classes = new[] { owner }, Level = stage.Level, NoCrystals = true, NoForks = true, NoArt = true };
                build.Rank = TestKit.BuiltRank(ClassRules.AllSkillsFor(build.Classes).Where(s => s.Level <= stage.Level).ToList(), stage.Level);
                build.Items = BalanceGear.Make(loot, stage, BalanceGear.Plain(loot, stage, weapon));
                build.Passives = BalanceSim.Spend(classes, build, new List<PassiveNode>());
                var row = Reckon(loot, table, build, stage);
                row.Weapon = weapon;
                weapons[weapon] = row.Single;
                if (best == null || row.Single > best.Single) (best, worn) = (row, build);
            }
            best.Weapons = weapons;
            if (tries > 0)
            {
                var plan = BalanceSearch.Improve(loot, worn, BalanceSearch.Start(worn), false, 45, tries, 5).Plan;
                var fought = BalanceFight.Run(loot, worn, plan, false, 90, 9);
                best.Alone = new Dictionary<string, double>();
                foreach (var cast in best.Cast)
                {
                    var one = BalanceSearch.Start(worn, true);
                    one.Off.UnionWith(one.Order.Where(id => id != cast.Key));
                    one.Order.Remove(cast.Key);
                    one.Order.Insert(0, cast.Key);
                    if (owner.Ultimates.Any(u => u.Id == cast.Key)) one.Ultimate = cast.Key;
                    var alone = worn.Copy();
                    alone.NoBasic = true;
                    var did = BalanceFight.Run(loot, alone, one, false, 90, 9);
                    best.Alone[cast.Key] = did.Main * 90 / Math.Max(1, did.Uses.GetValueOrDefault(cast.Key)) / Math.Max(1, cast.Value);
                }
                best.Fought = fought.Main;
                best.FoughtBy = fought.By;
                best.FoughtPack = BalanceFight.Run(loot, worn, BalanceSearch.Improve(loot, worn, plan, true, 45, tries / 2, 6).Plan, true, 90, 9).Pack;
            }
            return best;
        }

        static Row Reckon(LootData loot, Dictionary<string, string[]> table, BalanceBuild build, BalanceStage stage)
        {
            var owner = build.Classes[0];
            var world = new World(new TileMap(5, 5, TileType.Floor), TileMap.Center(2, 2), MonsterSheet.Parse("id,name,level,health,damage,armor,speed,radius,aggro,reach,windup,cooldown,weight\nx,x,1,1,1,0,1,0.3,0,0.5,0.5,1,1\n"), 1, new WorldConfig { EnemyTarget = 0 }, loot);
            var plan = BalanceSearch.Start(build);
            plan.Ultimate = null;
            var player = BalanceFight.Dress(world, loot, build, plan);
            foreach (var u in owner.Ultimates.Where(u => u.Level <= build.Level)) player.SkillRanks[u] = Math.Min(build.Rank, u.MaxRank);
            double Seconds(int ticks) => ticks / (double)World.TicksPerSecond;
            double Uptime(SkillDefinition s) => Math.Min(1, Seconds(player.DurationFor(s)) / Seconds(player.WaitFor(s)));
            // Buffs that only change numbers go in at the share of the time they are up, as if worn.
            var extra = new List<Modifier>();
            foreach (var s in owner.Skills.Where(s => s.Kind == SkillKind.Buff && player.Knows(s) && !s.IsFormSkill))
                extra.AddRange(s.Modifiers.Select(m => new Modifier(m.Stat, m.Kind, (int)Math.Round(m.Value * Uptime(s)), m.Tags)));
            if (extra.Count > 0)
            {
                var first = build.Items[1];
                var with = new Item(first.Base, first.Level, first.Rarity, first.Implicits.Concat(extra).ToList(), first.Affixes, 0) { Upgrade = 0 };
                // The extra piece stands in for the helmet, so its own small growth is lost to nobody but the anvil.
                player.Equipment.Equip(with);
                player.RefreshStats();
            }
            var stats = player.Stats;
            float armor = BalanceFight.ArmorAt(build.Level);
            double Crit(SkillTag tags) => 1 + Math.Min(1, stats.CritChanceFor(tags) / 100) * (stats.CritDamageFor(tags) / 100 - 1);
            double device = !Device.TryGetValue(owner.Id, out var d) ? 1 : build.Level >= 32 ? d.Late : d.Early;
            double through = 100 / (100 + armor) * device;
            var row = new Row { Class = owner.Id, Stage = stage.Name };
            double swing = stats.Damage * Crit(stats.AttackTags) * 1.06 * stats.AverageAttacksPerSecond * through;
            bool melee = owner.Weapon == SkillTag.Melee;
            row.Basic = swing;
            var used = new List<(SkillDefinition Skill, double Hit, double Many, double Wait, double Mana)>();
            foreach (var s in owner.Skills.Where(player.Knows))
            {
                if (s.IsPassive || s.Damage <= 0 && !table.ContainsKey(s.Id) || s.IsFormSkill && s.Id != "claw") continue;
                var cells = table.TryGetValue(s.Id, out var c) ? c : new[] { s.Id, "x1" };
                double lasts = Seconds(player.DurationFor(s)), wait = Seconds(player.WaitFor(s));
                // Called again, a summon sends the one before it home, so it is there no longer than the wait.
                if (s.Kind == SkillKind.Summon && !s.IsUltimate) lasts = Math.Min(lasts, wait);
                double percent = cells[1] switch
                {
                    // 장판·도는 베기: 한 번 칠 때의 몫은 그대로고 지속이 늘면 그만큼 더 친다.
                    "zone" => s.Damage * lasts / s.Duration,
                    "zone2" => 2 * s.Damage * lasts / s.Duration,
                    "zone8" => 8 * s.Damage * lasts / s.Duration,
                    "armor" => s.Damage * (1 + Math.Min(World.CounterArmorMost, stats.Armor / World.CounterArmorStep)),
                    "iai" => s.Damage * 1.9,
                    "iai3" => s.Damage * 3 * 2.2,
                    "hawk" => s.Damage * lasts / 0.7,
                    "spirit" => s.Damage * lasts / 0.8,
                    "spirit2" => 2 * s.Damage * lasts / 0.8,
                    "spirit4" => 4 * s.Damage * lasts / 0.8,
                    "beast" => s.Damage * lasts,
                    "phantom" => s.Damage * lasts / 1.5,
                    "wolves" => 2 * s.Damage * lasts,
                    _ => cells[1][0] == 'x' ? s.Damage * float.Parse(cells[1].Substring(1), CultureInfo.InvariantCulture) : float.Parse(cells[1], CultureInfo.InvariantCulture),
                };
                if (percent <= 0) continue;
                var tags = player.ContextFor(s);
                double scale = SkillRules.DamageScale(player.PowerOf(s));
                // 결속(×1.4, 유지율)과 야성(빠르기 ×1.4, 유지율)은 소환수에만.
                double pets = 1;
                if (owner.Id == "summoner" && s.Kind == SkillKind.Summon && player.Knows(owner.Skills.First(x => x.Id == "wild"))) pets = 1 + 0.4 * Uptime(owner.Skills.First(x => x.Id == "wild"));
                double hit = stats.ForSkill(s).SkillDamageFor(tags) * percent / 100 * scale * Crit(tags) * through * pets;
                int reached = cells.Length > 2 ? int.Parse(cells[2]) : s.Radius >= 3 ? 13 : s.Radius >= 2.2f ? 9 : s.Radius >= 1.5f ? 6 : 3;
                row.Cast[s.Id] = hit / device;
                used.Add((s, hit, hit * reached, wait, player.ManaCost(s)));
            }
            // Eight at most, the best by the second; one ultimate.
            var skills = used.Where(u => !u.Skill.IsUltimate).OrderByDescending(u => u.Hit / u.Wait).Take(ClassRules.SkillSlots).ToList();
            var ultimates = used.Where(u => u.Skill.IsUltimate).OrderByDescending(u => u.Hit).Take(1).ToList();
            double income = Math.Max(0.1, stats.ManaRegen) + stats.MaxMana / BalanceSim.Long;
            double need = skills.Concat(ultimates).Sum(u => u.Mana / u.Wait);
            row.ManaNeed = owner.Mechanic == ClassMechanics.Rage ? 0 : need / income;
            // What mana does not cover is left out, the least worth its mana first.
            double Spent(IEnumerable<(SkillDefinition Skill, double Hit, double Many, double Wait, double Mana)> from, Func<(SkillDefinition Skill, double Hit, double Many, double Wait, double Mana), double> worth, double mana, double seconds, bool all, out Dictionary<string, double> by)
            {
                by = new Dictionary<string, double>();
                double sum = 0;
                foreach (var u in from.OrderByDescending(u => worth(u) / Math.Max(1, u.Mana)))
                {
                    double times = u.Skill.IsUltimate ? all ? 1 : seconds / u.Wait : all ? 1 + Math.Floor(seconds / u.Wait) : seconds / u.Wait;
                    if (u.Mana > 0 && row.ManaNeed > 0) times = Math.Min(times, mana / u.Mana);
                    mana -= times * u.Mana;
                    by[u.Skill.Id] = times * worth(u) / seconds;
                    sum += times * worth(u) / seconds;
                }
                return sum;
            }
            const double T = BalanceSim.Long, B = BalanceSim.Burst;
            var everything = skills.Concat(ultimates).ToList();
            double total = Spent(everything, u => u.Hit, income * T, T, false, out var by);
            row.By = by;
            row.By["@basic"] = swing;
            row.Ultimate = ultimates.Sum(u => by.GetValueOrDefault(u.Skill.Id));
            row.Skills = total - row.Ultimate;
            row.Single = swing + total;
            double crowd = swing * (melee ? 4 : 1);
            var wide = used.Where(u => !u.Skill.IsUltimate).OrderByDescending(u => u.Many / u.Wait).Take(ClassRules.SkillSlots).Concat(used.Where(u => u.Skill.IsUltimate).OrderByDescending(u => u.Many).Take(1)).ToList();
            row.Pack = crowd + Spent(wide, u => u.Many, income * T, T, false, out _);
            row.Burst = swing + Spent(everything, u => u.Hit, stats.MaxMana + stats.ManaRegen * B, B, true, out _);
            row.BurstPack = crowd + Spent(wide, u => u.Many, stats.MaxMana + stats.ManaRegen * B, B, true, out _);
            return row;
        }
    }
}

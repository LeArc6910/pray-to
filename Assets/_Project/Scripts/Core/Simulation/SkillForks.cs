using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game.Core
{
    // One of the two ways a skill may go at rank 5 (W1, Docs/ClassW1/README.md 5단계 갈림길; skills.csv fork_a, fork_b):
    // a name, how its numbers change and, for one that plays differently, a rule called by name (SkillForkRules).
    // Written in the sheet as "name=불씨 셋;damage=-10;radius=4;rule=embers", items without "=" being modifiers
    // (for a buff, added while it is on).
    public sealed class SkillFork
    {
        internal SkillFork(string name, IReadOnlyList<Modifier> modifiers, int damage, float cooldown, float radius, float duration,
            int count, int stacks, int pierce, string rule, float zone)
        {
            Name = name ?? "";
            Modifiers = modifiers ?? Array.Empty<Modifier>();
            Damage = damage;
            Cooldown = cooldown;
            Radius = radius;
            Duration = duration;
            Count = count;
            Stacks = stacks;
            Pierce = pierce;
            Rule = rule ?? "";
            Zone = zone;
        }

        public string Name { get; }
        public IReadOnlyList<Modifier> Modifiers { get; }
        // Percent more (or less) damage: -10 deals 90% of it, 120 deals 220%.
        public int Damage { get; }
        // Seconds added to the cooldown (negative takes off).
        public float Cooldown { get; }
        // The reach in its place (0 keeps the sheet's).
        public float Radius { get; }
        // Seconds added to how long it lasts.
        public float Duration { get; }
        // Projectiles, spirits or pillars in its place (0 keeps the sheet's).
        public int Count { get; }
        // Burn or frost stacks each hit leaves in its place (0 keeps the sheet's).
        public int Stacks { get; }
        // Monsters it goes through besides crystals' (99: all of them).
        public int Pierce { get; }
        public string Rule { get; }
        // Seconds of ground it leaves where it lands (SkillForkRules.AfterZone).
        public float Zone { get; }

        public float DamageFactor => Math.Max(0, 1 + Damage / 100f);

        // What it does in a line, for the skill window: its numbers and its rule.
        public string Summary
        {
            get
            {
                var parts = new List<string>();
                if (Rule.Length > 0) parts.Add(SkillForkRules.Text(Rule));
                if (Damage != 0) parts.Add($"피해 {(Damage > 0 ? "+" : "")}{Damage}%");
                if (Radius > 0) parts.Add($"범위 {Radius.ToString("0.#", CultureInfo.InvariantCulture)}칸");
                if (Count > 0) parts.Add($"{Count}개");
                if (Stacks > 0) parts.Add($"층 {Stacks}");
                if (Pierce > 0) parts.Add(Pierce >= 99 ? "끝까지 관통" : $"관통 +{Pierce}");
                if (Cooldown != 0) parts.Add($"대기 {(Cooldown > 0 ? "+" : "")}{Cooldown.ToString("0.#", CultureInfo.InvariantCulture)}초");
                if (Duration != 0) parts.Add($"지속 {(Duration > 0 ? "+" : "")}{Duration.ToString("0.#", CultureInfo.InvariantCulture)}초");
                if (Zone > 0) parts.Add($"땅 {Zone.ToString("0.#", CultureInfo.InvariantCulture)}초");
                parts.AddRange(Modifiers.Select(m => m.ToString()));
                return string.Join(", ", parts);
            }
        }

        internal static SkillFork Parse(string cell, Func<string, List<Modifier>> modifiers)
        {
            if (string.IsNullOrWhiteSpace(cell)) return null;
            string name = "", rule = "";
            int damage = 0, count = 0, stacks = 0, pierce = 0;
            float cooldown = 0, radius = 0, duration = 0, zone = 0;
            var plain = new List<string>();
            foreach (var raw in cell.Split(';'))
            {
                string item = raw.Trim();
                if (item.Length == 0) continue;
                int eq = item.IndexOf('=');
                if (eq < 0)
                {
                    plain.Add(item);
                    continue;
                }
                string key = item.Substring(0, eq).Trim(), value = item.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "name": name = value; break;
                    case "rule": rule = value; break;
                    case "damage": damage = SheetValues.ParseSigned(value.TrimEnd('%'), "fork damage"); break;
                    case "cooldown": cooldown = SheetValues.ParseSignedDecimal(value, "fork cooldown"); break;
                    case "radius": radius = SheetValues.ParseDecimal(value, "fork radius"); break;
                    case "duration": duration = SheetValues.ParseSignedDecimal(value, "fork duration"); break;
                    case "count": count = SheetValues.ParseNumber(value, "fork count"); break;
                    case "stacks": stacks = SheetValues.ParseNumber(value, "fork stacks"); break;
                    case "pierce": pierce = SheetValues.ParseNumber(value, "fork pierce"); break;
                    case "zone": zone = SheetValues.ParseDecimal(value, "fork zone"); break;
                    default: throw new FormatException($"갈림 칸의 '{key}'는 없는 이름입니다(name, damage, cooldown, radius, duration, count, stacks, pierce, rule, zone).");
                }
            }
            if (!SkillForkRules.Known(rule)) throw new FormatException($"갈림 rule '{rule}'은 없는 규칙입니다.");
            if (damage < -100) throw new FormatException("갈림 damage는 -100 이상입니다.");
            return new SkillFork(name, modifiers(string.Join(";", plain)), damage, cooldown, radius, duration, count, stacks, pierce, rule, zone);
        }
    }

    // What a fork may do past its numbers, by name (skills.csv fork_a, fork_b rule=).
    public static class SkillForkRules
    {
        // A projectile's burst throws three shards (each SkillForkRules.ShardShare of it) outward. 불씨 셋, 얼음 파편.
        public const string Shards = "shards";
        // While the buff is on, basic attacks add two burn stacks. 불타는 무기.
        public const string HeavyBrand = "heavy_brand";
        // The buff's tags also go to allies within ShareReach for ShareSeconds. 나누는 불.
        public const string Share = "share";
        // Monsters in the ground are slowed. 용암 웅덩이.
        public const string Slow = "slow";
        // The ground follows its caster's feet. 걸으며 태우기, 움직이는 눈보라.
        public const string Follow = "follow";
        // Each monster set off gives two stacks to those within SpreadReach of it. 번지는 점화.
        public const string Spread = "spread";
        // Half the stacks stay. 남는 불.
        public const string KeepHalf = "keep_half";
        // The projectiles turn toward the nearest monster. 따라가는 불.
        public const string Homing = "homing";
        // As the buff runs out it bursts around its caster (EndReach, its damage EndShare of the weapon's). 터지는 방패.
        public const string EndBurst = "end_burst";
        // 화염 방패 lessens blows by HardenLess instead, with no fire about its owner. 불꽃 갑옷.
        public const string Harden = "harden";
        // Three pillars in a line toward the aim. 기둥 셋.
        public const string Line = "line";
        // Monsters within PullReach are drawn to the middle (not bosses). 빨아들이는 기둥.
        public const string Pull = "pull";
        // The stacks passed on are one more each. 큰 불.
        public const string MoreStacks = "more_stacks";
        // Nothing passed on: each stack strikes the target once more, as hard. 태워 없애기.
        public const string Consume = "consume";
        // Freezes a second longer, and its shattering strikes harder. 깊은 동결.
        public const string DeepFreeze = "deep_freeze";
        // Strikes each frost stack instead of freezing. 냉기 폭발.
        public const string FrostBurst = "frost_burst";
        // A shattered monster's shards shatter the other frozen ones in reach. 연쇄 파쇄.
        public const string ChainShatter = "chain_shatter";
        // With nothing frozen it bursts around its caster instead. 언 적 없이도.
        public const string Fallback = "fallback";
        // A frozen monster shattering within it heals its caster. 얼어붙는 심장.
        public const string Heart = "heart";
        // As it ends it freezes everything in it. 빙하기.
        public const string EndFreeze = "end_freeze";

        // While the buff is on, monsters within FrostAuraReach take a frost stack a second. 냉기 오라.
        public const string FrostAura = "frost_aura";
        // As the ground ends spikes rise in it, EndSpikesShare of its whole. 솟는 가시.
        public const string EndSpikes = "end_spikes";
        // The wall strikes and frosts what touches it. 가시 벽.
        public const string Spiked = "spiked";
        // A ring of ice around the monster nearest the aim instead (not bosses). 얼음 감옥.
        public const string Prison = "prison";

        public const float ShardShare = 0.4f;
        public const float FrostAuraReach = 2f;
        public const float EndSpikesShare = 0.5f;
        public const int SpikedShare = 50;
        public const float PrisonSeconds = 3f;
        public const float ShareReach = 5f;
        public const float ShareSeconds = 6f;
        public const float SpreadReach = 2f;
        public const float EndReach = 2.5f;
        public const int EndShare = 300;
        public const float PullReach = 3f;
        public const float HeartShare = 0.02f;
        public const float HardenLess = 0.2f;

        static readonly Dictionary<string, string> Texts = new Dictionary<string, string>
        {
            [Shards] = "터진 뒤 파편 셋",
            [HeavyBrand] = "켜진 동안 기본 공격이 층 2",
            [Share] = "둘레 5칸 동료에게도 6초",
            [Slow] = "안의 적 느려짐",
            [Follow] = "나를 따라온다",
            [Spread] = "터진 적 둘레 2칸에 층 2",
            [KeepHalf] = "층을 절반 남긴다",
            [Homing] = "가까운 적을 따라간다",
            [EndBurst] = "끝날 때 둘레 2.5칸 300%",
            [Harden] = "받는 피해 20% 감소, 둘레 불 없음",
            [Line] = "일직선으로 셋",
            [Pull] = "둘레 3칸 적을 가운데로 끈다",
            [MoreStacks] = "옮긴 층 +1",
            [Consume] = "옮기지 않고 층마다 더 친다",
            [DeepFreeze] = "얼림 +1초, 깰 때 더 아프다",
            [FrostBurst] = "얼리지 않고 층마다 친다",
            [ChainShatter] = "깨진 조각이 다른 언 적도 깬다",
            [Fallback] = "언 적이 없으면 내 둘레를 친다",
            [Heart] = "둘레에서 언 적이 깨질 때 생명력 2%",
            [EndFreeze] = "끝나면 안의 적 모두 얼림",
            [FrostAura] = "켜진 동안 둘레 2칸 적에게 초당 층 1",
            [EndSpikes] = "끝날 때 가시가 솟아 절반 더",
            [Spiked] = "닿은 적에게 층 1과 50%",
            [Prison] = "겨눈 적 둘레를 3초 가둔다(보스 빼고)",
        };

        public static bool Known(string rule) => string.IsNullOrEmpty(rule) || Texts.ContainsKey(rule);
        public static string Text(string rule) => rule != null && Texts.TryGetValue(rule, out var text) ? text : rule ?? "";
    }

    public static class SkillForkPacking
    {
        // A learned rank and the fork picked (0 none, 1 ㄱ, 2 ㄴ) ride in one byte, the fork above the rank: on the network
        // (the inventory message) and in a character save, where a byte from before forks (the rank alone) reads as none.
        public static int Pack(int rank, int fork) => (rank & 15) | ((fork & 3) << 4);
        public static int RankOf(int packed) => packed & 15;
        public static int ForkOf(int packed) => (packed >> 4) & 3;
    }
}

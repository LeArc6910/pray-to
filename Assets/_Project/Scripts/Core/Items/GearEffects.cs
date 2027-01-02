using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Game.Core
{
    // What a piece of gear or a set does besides its stats (Docs/Gear.md, 특이 기능): written in item_bases.csv and
    // sets.csv as "kill_heal:3;roll_ward:8/4/6", the numbers of one effect parted by '/'.
    public enum GearEffectKind
    {
        // A kill heals A% of the most health.
        KillHeal,
        // A kill gives back A mana.
        KillMana,
        // A roll raises a ward of A% of the most health for B seconds, at most once in C seconds.
        RollWard,
        // A blow taken deals A% of it back to the monster that struck.
        Thorns,
        // Under A% health: B% more damage dealt and C% less taken.
        LowHealth,
        // A% more damage to a monster still at full health.
        FirstStrike,
        // A critical hit sets the target burning for A% of the hit.
        CritBurn,
        // A% more damage to a burning target.
        VsBurning,
        // A% more damage to a chilled (slowed) target.
        VsChilled,
        // A% more damage while a ward holds.
        WardDamage,
        // A critical hit chills (slows) the target for A seconds (Docs/ClassW0.md P1b, 영구 동토).
        CritChill,
        // A% more damage to a target with B burn stacks or more (업화의 군주; any burning target while no pyromancer plays).
        VsStacked,
        // A critical hit lays A burn stacks (업화의 군주; a burn of A×10% of the hit while no pyromancer plays).
        CritStacks,
        // Paralysis chances A% higher (천둥의 사슬, 100 doubles them; Docs/ClassW1/electromancer.md).
        ParalyzeMore,
        // A% more damage to a paralysed target (천둥의 사슬).
        VsParalyzed,
        // A% more damage to a target burning, chilled and shocked at once (원소 폭주).
        VsTriple,
        // The summoner's resonance comes with two branches out at A% (군주의 명령, Docs/ClassW1/summoner.md).
        PairResonance,
        // A% more damage to a target with the full five mark stacks (사냥꾼의 눈, Docs/ClassW1/ranger.md).
        VsMarked,
        // 광전사의 피 (W1 R4 뒤, Docs/ClassW1/berserker.md): B% more damage at full rage for a berserker, under A% health
        // for anyone else.
        BerserkBlood,
        // The knight's block stance lasts A seconds longer (거인, Docs/ClassW1/knight.md).
        BlockLonger,
        // A blow the knight blocks sends A% of what was blocked back to the one that struck (불굴).
        BlockReflect,
        // The knight's resolve holds A more at most (철벽).
        ResolveMore,
        // What only cores give (cores.csv, Docs/CraftingCombos.md 3절). "Near" is within GearEffects.NearTiles, a boss is one.
        // A% less damage taken while standing still for a second or more.
        StillGuard,
        // After a roll, A% faster for B seconds.
        RollHaste,
        // A% less damage taken for each monster near, B% at most.
        NearGuard,
        // Potions heal A% more.
        PotionMore,
        // Under A% health: B% less damage taken.
        LowGuard,
        // A blow that takes A% of the most health raises a ward of B%, at most once in C seconds.
        HurtWard,
        // A% more damage for each monster near, B% at most.
        NearMore,
        // Over A% mana: B% more damage.
        ManaMore,
        // Under A% health: B% more damage.
        LowMore,
        // Attacks A% faster.
        AttackSpeed,
        // Moves A% faster.
        MoveSpeed,
        // For B seconds after a roll: A% more damage.
        RollMore,
        // Each basic hit: A% less damage taken for C seconds, B% at most.
        HitGuard,
        // A% more armor.
        ArmorMore,
        // A% more of the most health.
        HealthMore,
        // Critical hits deal A more percent.
        CritMore,
        // A roll leaves burning ground of radius B for C seconds, A% of a hit each second.
        RollScorch,
        // Each C seconds of fighting: A% more damage, B% at most.
        FightMore,
        // Whoever strikes the player is slowed for A seconds.
        HurtChill,
        // Every B basic hits raise a ward of A% for C seconds.
        HitsWard,
        // Summons have A% more health.
        SummonHealth,
        // Summons deal A% more damage.
        SummonMore,
        // The boss weapons' traits (Docs/WeaponTable.md 4절, World.WeaponTraits.cs): how the basic attack changes, one for
        // each boss. Kept last and together (GearEffect.FirstTrait).
        // The cave warden: a finisher sends a shockwave B tiles straight on for A% of a hit.
        TraitWave,
        // The antlion: a finisher digs a pit of radius B that draws monsters in, A% over its time.
        TraitSandpit,
        // The crystal queen: a hit plants a seed, the next bursts it for A% within B.
        TraitSeed,
        // Morg, the mad general: every fifth hit bursts for A% within B.
        TraitPlague,
        // The tide serpent: a finisher sends a wave B tiles out and back, A% each way.
        TraitTide,
        // The crown wraith: a finisher draws a soul that flies to another within B for A%.
        TraitSoul,
        // The lava titan: heat gathers with rest or time; the hit that spends it leaves a pool of radius B, A% over C seconds.
        TraitLava,
        // The vein eater: each hit in a row on one target deals A% more, up to B times.
        TraitGnaw,
        // The shrine samurai: a hit on one winding up a blow draws the blade for A%, once in B seconds.
        TraitIai,
        // The void lord: a critical hit is struck again by its echo for A% of it.
        TraitEcho,
        // The black knight: the first hit after being struck slams everything within B for A%.
        TraitGrudge,
        // Arane, the silk mother: a hit is tied to another within B, which takes A% of it; alone, the thread tightens on the one.
        TraitThread,
        // The royal colossus: hits dealt standing still quake for A% within B.
        TraitStand,
        // The plague marshal: a rat clings for B seconds and bites for A% each half second, jumping on when its prey falls.
        TraitRats,
        // The gate twins: every second attack the other twin strikes from the far side for A%.
        TraitTwin,
        // Kyle: the first hit after walking B tiles is a wide cut of dawn for A%.
        TraitDawn,
        // The old demon king: what basic attacks deal in B seconds falls again as A% of it.
        TraitSentence,
        // The void devourer: hits fill a breath, let out B tiles long in four beats of A%.
        TraitBreath,
        // The fallen apostle: hits leave feathers, a finisher calls them home, each A% to what is in the way.
        TraitFeather,
        // The red dragon: a finisher calls a star down a moment later for A% within B.
        TraitStar,
        // The black hydra: the first attack after a roll splits three ways, A% each.
        TraitHeads,
        // The elites' cores (cores.csv); no weapon has these of its own.
        // Swarm: a hit leaps to one other within B for A%.
        TraitSplash,
        // Fire: a hit leaves burning ground of radius B for C seconds, A% each second.
        TraitScorch,
        // Frost: every A-th hit slows for B seconds.
        TraitFrost,
        // Summon: every tenth hit calls a shadow worker for B seconds that strikes what is near for A% each half second.
        TraitWorker,
    }

    public readonly struct GearEffect
    {
        public GearEffect(GearEffectKind kind, float a, float b = 0, float c = 0)
        {
            Kind = kind;
            A = a;
            B = b;
            C = c;
        }

        public GearEffectKind Kind { get; }
        public float A { get; }
        public float B { get; }
        public float C { get; }

        public const GearEffectKind FirstTrait = GearEffectKind.TraitWave;
        public bool IsTrait => Kind >= FirstTrait;

        // What keeps its wearer alive: of cores that do, only one works on the whole body (Docs/CraftingCombos.md 3.1).
        public bool Guards => Kind switch
        {
            GearEffectKind.StillGuard => true,
            GearEffectKind.NearGuard => true,
            GearEffectKind.LowGuard => true,
            GearEffectKind.HitGuard => true,
            GearEffectKind.LowHealth => true,
            GearEffectKind.RollWard => true,
            GearEffectKind.HurtWard => true,
            GearEffectKind.HitsWard => true,
            GearEffectKind.KillHeal => true,
            GearEffectKind.PotionMore => true,
            GearEffectKind.ArmorMore => true,
            GearEffectKind.HealthMore => true,
            GearEffectKind.SummonHealth => true,
            _ => false,
        };

        static readonly (string Name, GearEffectKind Kind, int Numbers)[] Names =
        {
            ("kill_heal", GearEffectKind.KillHeal, 1),
            ("kill_mana", GearEffectKind.KillMana, 1),
            ("roll_ward", GearEffectKind.RollWard, 3),
            ("thorns", GearEffectKind.Thorns, 1),
            ("block_longer", GearEffectKind.BlockLonger, 1),
            ("block_reflect", GearEffectKind.BlockReflect, 1),
            ("resolve_more", GearEffectKind.ResolveMore, 1),
            ("low_health", GearEffectKind.LowHealth, 3),
            ("first_strike", GearEffectKind.FirstStrike, 1),
            ("crit_burn", GearEffectKind.CritBurn, 1),
            ("vs_burning", GearEffectKind.VsBurning, 1),
            ("vs_chilled", GearEffectKind.VsChilled, 1),
            ("ward_damage", GearEffectKind.WardDamage, 1),
            ("crit_chill", GearEffectKind.CritChill, 1),
            ("vs_stacked", GearEffectKind.VsStacked, 2),
            ("crit_stacks", GearEffectKind.CritStacks, 1),
            ("paralyze_more", GearEffectKind.ParalyzeMore, 1),
            ("vs_paralyzed", GearEffectKind.VsParalyzed, 1),
            ("vs_triple", GearEffectKind.VsTriple, 1),
            ("pair_resonance", GearEffectKind.PairResonance, 1),
            ("vs_marked", GearEffectKind.VsMarked, 1),
            ("berserk_blood", GearEffectKind.BerserkBlood, 2),
            ("still_guard", GearEffectKind.StillGuard, 1),
            ("roll_haste", GearEffectKind.RollHaste, 2),
            ("near_guard", GearEffectKind.NearGuard, 2),
            ("potion_more", GearEffectKind.PotionMore, 1),
            ("low_guard", GearEffectKind.LowGuard, 2),
            ("hurt_ward", GearEffectKind.HurtWard, 3),
            ("near_more", GearEffectKind.NearMore, 2),
            ("mana_more", GearEffectKind.ManaMore, 2),
            ("low_more", GearEffectKind.LowMore, 2),
            ("attack_speed", GearEffectKind.AttackSpeed, 1),
            ("move_speed", GearEffectKind.MoveSpeed, 1),
            ("roll_more", GearEffectKind.RollMore, 2),
            ("hit_guard", GearEffectKind.HitGuard, 3),
            ("armor_more", GearEffectKind.ArmorMore, 1),
            ("health_more", GearEffectKind.HealthMore, 1),
            ("crit_more", GearEffectKind.CritMore, 1),
            ("roll_scorch", GearEffectKind.RollScorch, 3),
            ("fight_more", GearEffectKind.FightMore, 3),
            ("hurt_chill", GearEffectKind.HurtChill, 1),
            ("hits_ward", GearEffectKind.HitsWard, 3),
            ("summon_health", GearEffectKind.SummonHealth, 1),
            ("summon_more", GearEffectKind.SummonMore, 1),
            ("trait_wave", GearEffectKind.TraitWave, 2),
            ("trait_sandpit", GearEffectKind.TraitSandpit, 2),
            ("trait_seed", GearEffectKind.TraitSeed, 2),
            ("trait_plague", GearEffectKind.TraitPlague, 2),
            ("trait_tide", GearEffectKind.TraitTide, 2),
            ("trait_soul", GearEffectKind.TraitSoul, 2),
            ("trait_lava", GearEffectKind.TraitLava, 3),
            ("trait_gnaw", GearEffectKind.TraitGnaw, 2),
            ("trait_iai", GearEffectKind.TraitIai, 2),
            ("trait_echo", GearEffectKind.TraitEcho, 1),
            ("trait_grudge", GearEffectKind.TraitGrudge, 2),
            ("trait_thread", GearEffectKind.TraitThread, 2),
            ("trait_stand", GearEffectKind.TraitStand, 2),
            ("trait_rats", GearEffectKind.TraitRats, 2),
            ("trait_twin", GearEffectKind.TraitTwin, 1),
            ("trait_dawn", GearEffectKind.TraitDawn, 2),
            ("trait_sentence", GearEffectKind.TraitSentence, 2),
            ("trait_breath", GearEffectKind.TraitBreath, 2),
            ("trait_feather", GearEffectKind.TraitFeather, 1),
            ("trait_star", GearEffectKind.TraitStar, 2),
            ("trait_heads", GearEffectKind.TraitHeads, 1),
            ("trait_splash", GearEffectKind.TraitSplash, 2),
            ("trait_scorch", GearEffectKind.TraitScorch, 3),
            ("trait_frost", GearEffectKind.TraitFrost, 2),
            ("trait_worker", GearEffectKind.TraitWorker, 2),
        };

        public static GearEffect Parse(string text)
        {
            var parts = text.Trim().Split(':');
            if (parts.Length != 2) throw new FormatException($"효과 '{text}'는 '이름:숫자'로 적습니다.");
            var entry = Names.FirstOrDefault(n => n.Name == parts[0].Trim());
            if (entry.Name == null) throw new FormatException($"효과 '{parts[0]}'는 모릅니다({string.Join(", ", Names.Select(n => n.Name))}).");
            var numbers = parts[1].Split('/').Select(n => float.TryParse(n.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v >= 0
                ? v : throw new FormatException($"효과 '{text}'의 숫자 '{n}'를 읽지 못했습니다.")).ToArray();
            if (numbers.Length != entry.Numbers) throw new FormatException($"효과 '{entry.Name}'에는 숫자가 {entry.Numbers}개 있어야 합니다.");
            return new GearEffect(entry.Kind, numbers[0], numbers.Length > 1 ? numbers[1] : 0, numbers.Length > 2 ? numbers[2] : 0);
        }

        public static IReadOnlyList<GearEffect> ParseList(string text) =>
            string.IsNullOrWhiteSpace(text) ? Array.Empty<GearEffect>()
            : text.Split(';').Where(p => p.Trim().Length > 0).Select(Parse).ToList();

        static string N(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        public string Describe() => Kind switch
        {
            GearEffectKind.KillHeal => $"처치하면 생명력 {N(A)}% 회복",
            GearEffectKind.KillMana => $"처치하면 마나 {N(A)} 회복",
            GearEffectKind.RollWard => $"구르면 {N(B)}초 동안 생명력 {N(A)}% 보호막({N(C)}초마다)",
            GearEffectKind.Thorns => $"맞으면 받은 피해의 {N(A)}%를 되돌림",
            GearEffectKind.LowHealth => $"생명력 {N(A)}% 아래면 피해 {N(B)}% 더, 받는 피해 {N(C)}% 덜",
            GearEffectKind.FirstStrike => $"생명력이 가득한 적에게 피해 {N(A)}% 더",
            GearEffectKind.CritBurn => $"치명타가 적을 불태움(피해의 {N(A)}%)",
            GearEffectKind.VsBurning => $"불타는 적에게 피해 {N(A)}% 더",
            GearEffectKind.VsStacked => $"화상 {N(B)}층 이상인 적에게 피해 {N(A)}% 더",
            GearEffectKind.CritStacks => $"치명타가 화상 {N(A)}층을 쌓음",
            GearEffectKind.ParalyzeMore => $"마비 확률 {N(A)}% 더",
            GearEffectKind.VsParalyzed => $"마비된 적에게 피해 {N(A)}% 더",
            GearEffectKind.VsTriple => $"화상·냉기·감전이 함께 걸린 적에게 피해 {N(A)}% 더",
            GearEffectKind.VsMarked => $"표식 5층인 적에게 피해 {N(A)}% 더",
            GearEffectKind.VsChilled => $"느려진 적에게 피해 {N(A)}% 더",
            GearEffectKind.WardDamage => $"보호막이 있는 동안 피해 {N(A)}% 더",
            GearEffectKind.CritChill => $"치명타가 적을 {N(A)}초 동안 느리게 함",
            GearEffectKind.PairResonance => $"소환수 갈래 둘이면 공명 {N(A)}%",
            GearEffectKind.BerserkBlood => $"분노가 가득하면(버서커가 아니면 생명력 {N(A)}% 아래면) 피해 {N(B)}% 더",
            GearEffectKind.BlockLonger => $"(기사) 막기 자세 {N(A)}초 더",
            GearEffectKind.BlockReflect => $"(기사) 막은 피해의 {N(A)}%를 그 적에게 되돌림",
            GearEffectKind.ResolveMore => $"(기사) 결의 최대 +{N(A)}",
            GearEffectKind.StillGuard => $"1초 넘게 제자리에 서 있으면 받는 피해 {N(A)}% 덜",
            GearEffectKind.RollHaste => $"구른 뒤 {N(B)}초 동안 이동 속도 {N(A)}% 더",
            GearEffectKind.NearGuard => $"가까운 적 하나마다 받는 피해 {N(A)}% 덜(최대 {N(B)}%)",
            GearEffectKind.PotionMore => $"물약 회복량 {N(A)}% 더",
            GearEffectKind.LowGuard => $"생명력 {N(A)}% 아래면 받는 피해 {N(B)}% 덜",
            GearEffectKind.HurtWard => $"한 번에 생명력 {N(A)}% 넘게 잃으면 {N(GearEffects.HurtWardSeconds)}초 동안 생명력 {N(B)}% 보호막({N(C)}초마다)",
            GearEffectKind.NearMore => $"가까운 적 하나마다 피해 {N(A)}% 더(최대 {N(B)}%)",
            GearEffectKind.ManaMore => $"마나가 {N(A)}% 넘으면 피해 {N(B)}% 더",
            GearEffectKind.LowMore => $"생명력 {N(A)}% 아래면 피해 {N(B)}% 더",
            GearEffectKind.AttackSpeed => $"공격 속도 {N(A)}% 더",
            GearEffectKind.MoveSpeed => $"이동 속도 {N(A)}% 더",
            GearEffectKind.RollMore => $"구른 뒤 {N(B)}초 동안 피해 {N(A)}% 더",
            GearEffectKind.HitGuard => $"때릴 때마다 {N(C)}초 동안 받는 피해 {N(A)}% 덜(최대 {N(B)}%)",
            GearEffectKind.ArmorMore => $"방어 {N(A)}% 더",
            GearEffectKind.HealthMore => $"최대 생명력 {N(A)}% 더",
            GearEffectKind.CritMore => $"치명타 피해 +{N(A)}%",
            GearEffectKind.RollScorch => $"구른 자리가 {N(C)}초 동안 타오름(1초마다 피해 {N(A)}%)",
            GearEffectKind.FightMore => $"싸움이 {N(C)}초 이어질 때마다 피해 {N(A)}% 더(최대 {N(B)}%)",
            GearEffectKind.HurtChill => $"나를 때린 적을 {N(A)}초 동안 느리게 함",
            GearEffectKind.HitsWard => $"{N(B)}번 맞힐 때마다 {N(C)}초 동안 생명력 {N(A)}% 보호막",
            GearEffectKind.SummonHealth => $"소환물의 생명력 {N(A)}% 더",
            GearEffectKind.SummonMore => $"소환물이 주는 피해 {N(A)}% 더",
            GearEffectKind.TraitSplash => $"때리면 가까운 다른 적 하나에게도 튐(피해 {N(A)}%)",
            GearEffectKind.TraitScorch => $"맞은 자리가 {N(C)}초 동안 타오름(1초마다 피해 {N(A)}%)",
            GearEffectKind.TraitFrost => $"{N(A)}번째 타격마다 적을 {N(B)}초 동안 느리게 함",
            GearEffectKind.TraitWorker => $"열 번째 타격마다 그림자 일꾼을 {N(B)}초 동안 부름(0.5초마다 피해 {N(A)}%)",
            GearEffectKind.TraitWave => $"연타의 끝타가 앞으로 {N(B)}칸 뻗는 충격파를 냄(피해 {N(A)}%)",
            GearEffectKind.TraitSandpit => $"연타의 끝타가 맞은 자리에 모래 구덩이를 파 적을 끌어당김(피해 {N(A)}%)",
            GearEffectKind.TraitSeed => $"맞은 적에게 수정 씨앗을 심고 다음 타격에 터뜨림(피해 {N(A)}%)",
            GearEffectKind.TraitPlague => $"다섯 번 맞힐 때마다 역병이 터짐(피해 {N(A)}%)",
            GearEffectKind.TraitTide => $"연타의 끝타가 {N(B)}칸 나갔다 돌아오는 파도를 냄(오갈 때마다 피해 {N(A)}%)",
            GearEffectKind.TraitSoul => $"연타의 끝타가 맞은 적에게서 가까운 다른 적을 쫓는 혼을 뽑아냄(피해 {N(A)}%)",
            GearEffectKind.TraitLava => $"잠깐 쉬거나 4초 싸우며 열을 모은 뒤 첫 타격이 용암 웅덩이를 남김({N(C)}초 동안 피해 {N(A)}%)",
            GearEffectKind.TraitGnaw => $"한 적을 이어 때릴수록 피해 {N(A)}%씩 더(최대 {N(A * B)}%)",
            GearEffectKind.TraitIai => $"공격하려는 적을 때리면 발도로 한 번 더 벰(피해 {N(A)}%, {N(B)}초마다)",
            GearEffectKind.TraitEcho => $"치명타 뒤에 공허의 잔상이 같은 자리를 한 번 더 때림(피해 {N(A)}%)",
            GearEffectKind.TraitGrudge => $"맞은 뒤 첫 타격이 둘레를 내려찍음(피해 {N(A)}%)",
            GearEffectKind.TraitThread => $"맞은 적을 가까운 다른 적과 실로 이어 피해 {N(A)}%를 나눔(혼자면 실이 조여듦)",
            GearEffectKind.TraitStand => $"멈춰 서서 때리면 땅이 울림(피해 {N(A)}%)",
            GearEffectKind.TraitRats => $"맞은 적에게 쥐가 달라붙어 {N(B)}초 동안 0.5초마다 물음(피해 {N(A)}%). 적이 쓰러지면 옮겨 붙음",
            GearEffectKind.TraitTwin => $"두 번째 공격마다 쌍둥이 그림자가 반대쪽에서 함께 때림(피해 {N(A)}%)",
            GearEffectKind.TraitDawn => $"{N(B)}칸 걸은 뒤 첫 타격이 새벽빛으로 넓게 벰(피해 {N(A)}%)",
            GearEffectKind.TraitSentence => $"맞은 적에게 선고를 내려 {N(B)}초 동안 기본 공격으로 준 피해의 {N(A)}%를 한꺼번에 다시 입힘",
            GearEffectKind.TraitBreath => $"때릴수록 숨이 차오르고 가득 차면 {N(B)}칸 숨결을 네 번 뿜음(한 번에 피해 {N(A)}%)",
            GearEffectKind.TraitFeather => $"타격마다 깃털을 남기고 연타의 끝타에 모두 불러들임(깃털마다 피해 {N(A)}%)",
            GearEffectKind.TraitStar => $"연타의 끝타가 맞은 자리에 잠시 뒤 별이 떨어짐(피해 {N(A)}%)",
            GearEffectKind.TraitHeads => $"구른 뒤 첫 공격이 세 갈래로 갈라져 물어뜯음(갈래마다 피해 {N(A)}%)",
            _ => Kind.ToString(),
        };
    }

    // What raises the one ward gear gives.
    public enum WardTrigger { Roll, Hurt, Hits }

    // All a player's gear effects worn at once, added up (PlayerStats.Effects). The same kind twice adds its numbers;
    // of wards, and of the damage a ward gives, only the biggest counts.
    public sealed class GearEffects
    {
        public static readonly GearEffects None = new GearEffects(Array.Empty<GearEffect>());

        // Less damage taken never goes past this, however many pieces give it.
        public const float MostLessTaken = 50;
        // How near a monster has to be for what counts the monsters near.
        public const float NearTiles = 5;
        // How long the ward a heavy blow raises stays.
        public const float HurtWardSeconds = 5;

        public GearEffects(IEnumerable<GearEffect> effects)
        {
            foreach (var effect in effects)
            {
                switch (effect.Kind)
                {
                    case GearEffectKind.KillHeal: KillHeal += effect.A; break;
                    case GearEffectKind.KillMana: KillMana += effect.A; break;
                    case GearEffectKind.RollWard:
                        // One ward only, the biggest, with its own time and wait (Docs/CraftingCombos.md 3.5).
                        if (effect.A <= WardShare) break;
                        WardOn = WardTrigger.Roll;
                        WardShare = effect.A;
                        WardSeconds = effect.B;
                        WardCooldown = effect.C;
                        break;
                    case GearEffectKind.HurtWard:
                        if (effect.B <= WardShare) break;
                        WardOn = WardTrigger.Hurt;
                        WardAt = effect.A;
                        WardShare = effect.B;
                        WardSeconds = HurtWardSeconds;
                        WardCooldown = effect.C;
                        break;
                    case GearEffectKind.HitsWard:
                        if (effect.A <= WardShare) break;
                        WardOn = WardTrigger.Hits;
                        WardAt = effect.B;
                        WardShare = effect.A;
                        WardSeconds = effect.C;
                        WardCooldown = 0;
                        break;
                    case GearEffectKind.Thorns: Thorns += effect.A; break;
                    case GearEffectKind.LowHealth:
                        LowHealthBelow = Math.Max(LowHealthBelow, effect.A);
                        LowHealthMore += effect.B;
                        LowHealthLess = Math.Min(MostLessTaken, LowHealthLess + effect.C);
                        break;
                    case GearEffectKind.FirstStrike: FirstStrike += effect.A; break;
                    case GearEffectKind.CritBurn: CritBurn += effect.A; break;
                    case GearEffectKind.VsBurning: VsBurning += effect.A; break;
                    case GearEffectKind.VsChilled: VsChilled += effect.A; break;
                    case GearEffectKind.WardDamage: WardDamage = Math.Max(WardDamage, effect.A); break;
                    case GearEffectKind.CritChill: CritChill = Math.Max(CritChill, effect.A); break;
                    case GearEffectKind.VsStacked:
                        VsStacked += effect.A;
                        VsStackedAt = VsStackedAt > 0 ? Math.Min(VsStackedAt, (int)effect.B) : Math.Max(1, (int)effect.B);
                        break;
                    case GearEffectKind.CritStacks: CritStacks += (int)effect.A; break;
                    case GearEffectKind.ParalyzeMore: ParalyzeMore += effect.A; break;
                    case GearEffectKind.VsParalyzed: VsParalyzed += effect.A; break;
                    case GearEffectKind.VsTriple: VsTriple += effect.A; break;
                    case GearEffectKind.VsMarked: VsMarked += effect.A; break;
                    case GearEffectKind.PairResonance: PairResonance = Math.Max(PairResonance, effect.A); break;
                    case GearEffectKind.BerserkBlood:
                        BloodBelow = Math.Max(BloodBelow, effect.A);
                        BloodMore += effect.B;
                        break;
                    case GearEffectKind.BlockLonger: BlockLonger += effect.A; break;
                    case GearEffectKind.BlockReflect: BlockReflect += effect.A; break;
                    case GearEffectKind.ResolveMore: ResolveMore += (int)effect.A; break;
                    case GearEffectKind.StillGuard: StillGuard += effect.A; break;
                    case GearEffectKind.RollHaste:
                        RollHaste = Math.Max(RollHaste, effect.A);
                        RollHasteSeconds = Math.Max(RollHasteSeconds, effect.B);
                        break;
                    case GearEffectKind.NearGuard:
                        NearGuard += effect.A;
                        NearGuardMost += effect.B;
                        break;
                    case GearEffectKind.PotionMore: PotionMore += effect.A; break;
                    case GearEffectKind.LowGuard:
                        LowGuardBelow = Math.Max(LowGuardBelow, effect.A);
                        LowGuard += effect.B;
                        break;
                    case GearEffectKind.NearMore:
                        NearMore += effect.A;
                        NearMoreMost += effect.B;
                        break;
                    case GearEffectKind.ManaMore:
                        ManaMoreAbove = Math.Max(ManaMoreAbove, effect.A);
                        ManaMore += effect.B;
                        break;
                    // Each keeps its own line of health: two cores ask for different ones.
                    case GearEffectKind.LowMore: (_lows ??= new List<GearEffect>()).Add(effect); break;
                    case GearEffectKind.AttackSpeed: AttackSpeed += effect.A; break;
                    case GearEffectKind.MoveSpeed: MoveSpeed += effect.A; break;
                    case GearEffectKind.RollMore:
                        RollMore += effect.A;
                        RollMoreSeconds = Math.Max(RollMoreSeconds, effect.B);
                        break;
                    case GearEffectKind.HitGuard:
                        HitGuard += effect.A;
                        HitGuardMost += effect.B;
                        HitGuardSeconds = Math.Max(HitGuardSeconds, effect.C);
                        break;
                    case GearEffectKind.ArmorMore: ArmorMore += effect.A; break;
                    case GearEffectKind.HealthMore: HealthMore += effect.A; break;
                    case GearEffectKind.CritMore: CritMore += effect.A; break;
                    case GearEffectKind.RollScorch: RollScorch = effect; break;
                    case GearEffectKind.FightMore:
                        FightMore += effect.A;
                        FightMoreMost += effect.B;
                        FightMoreSeconds = Math.Max(FightMoreSeconds, effect.C);
                        break;
                    case GearEffectKind.HurtChill: HurtChill = Math.Max(HurtChill, effect.A); break;
                    case GearEffectKind.SummonHealth: SummonHealth += effect.A; break;
                    case GearEffectKind.SummonMore: SummonMore += effect.A; break;
                }
                Any = true;
            }
        }

        public bool Any { get; }
        public float KillHeal { get; }
        public float KillMana { get; }
        public float WardShare { get; }
        public float WardSeconds { get; }
        public float WardCooldown { get; }
        public float Thorns { get; }
        public float LowHealthBelow { get; }
        public float LowHealthMore { get; }
        public float LowHealthLess { get; }
        public float FirstStrike { get; }
        public float CritBurn { get; }
        public float VsBurning { get; }
        public float VsChilled { get; }
        public float WardDamage { get; }
        public float CritChill { get; }
        public float VsStacked { get; }
        public int VsStackedAt { get; }
        public float PairResonance { get; }
        public int CritStacks { get; }
        public float ParalyzeMore { get; }
        public float VsParalyzed { get; }
        public float VsTriple { get; }
        public float VsMarked { get; }
        public float BloodBelow { get; }
        public float BloodMore { get; }
        public float BlockLonger { get; }
        public float BlockReflect { get; }
        public int ResolveMore { get; }

        // What only cores give (GearEffectKind has what each means).
        readonly List<GearEffect> _lows;
        // What raises the one ward: a roll, a heavy blow past WardAt% of the most health, or every WardAt hits.
        public WardTrigger WardOn { get; }
        public float WardAt { get; }
        public float StillGuard { get; }
        public float RollHaste { get; }
        public float RollHasteSeconds { get; }
        public float NearGuard { get; }
        public float NearGuardMost { get; }
        public float PotionMore { get; }
        public float LowGuardBelow { get; }
        public float LowGuard { get; }
        public float NearMore { get; }
        public float NearMoreMost { get; }
        public float ManaMoreAbove { get; }
        public float ManaMore { get; }
        public float AttackSpeed { get; }
        public float MoveSpeed { get; }
        public float RollMore { get; }
        public float RollMoreSeconds { get; }
        public float HitGuard { get; }
        public float HitGuardMost { get; }
        public float HitGuardSeconds { get; }
        public float ArmorMore { get; }
        public float HealthMore { get; }
        public float CritMore { get; }
        public GearEffect? RollScorch { get; }
        public float FightMore { get; }
        public float FightMoreMost { get; }
        public float FightMoreSeconds { get; }
        public float HurtChill { get; }
        public float SummonHealth { get; }
        public float SummonMore { get; }

        // What the health at hand adds to the damage dealt.
        public float LowMoreAt(float health, float maxHealth)
        {
            float more = 0;
            if (_lows == null || maxHealth <= 0) return more;
            foreach (var low in _lows) if (health < maxHealth * low.A / 100f) more += low.B;
            return more;
        }

        public bool Low(float health, float maxHealth) => LowHealthBelow > 0 && maxHealth > 0 && health < maxHealth * LowHealthBelow / 100f;

        // How much more a blow of the player's deals for what the effects ask of the moment.
        public float DealtFactor(float health, float maxHealth, bool warded, bool targetFull, bool targetBurning, bool targetChilled, bool targetStacked = false,
            bool targetParalyzed = false, bool targetTriple = false, bool targetMarked = false, bool rages = false, bool fullRage = false, float moment = 0)
        {
            // moment: what the world adds for what only it knows (monsters near, mana, a roll just done, a long fight).
            float more = moment + LowMoreAt(health, maxHealth);
            // 광전사의 피: full rage for one with rage, low health for the rest.
            if (BloodMore > 0 && (rages ? fullRage : maxHealth > 0 && health < maxHealth * BloodBelow / 100f)) more += BloodMore;
            if (Low(health, maxHealth)) more += LowHealthMore;
            if (warded) more += WardDamage;
            if (targetFull) more += FirstStrike;
            if (targetBurning) more += VsBurning;
            if (targetChilled) more += VsChilled;
            if (targetStacked) more += VsStacked;
            if (targetParalyzed) more += VsParalyzed;
            if (targetTriple) more += VsTriple;
            if (targetMarked) more += VsMarked;
            return 1 + more / 100f;
        }

        // The share of a blow that still lands.
        public float TakenFactor(float health, float maxHealth) => Low(health, maxHealth) ? 1 - LowHealthLess / 100f : 1;
    }
}

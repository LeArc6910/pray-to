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
        // Struck again within C seconds: A% less damage taken each time, B% at most.
        AgainGuard,
        // Each skill in a row on one target deals A% more, B% at most.
        SameMore,
        // Moves A% faster while a foe near winds up a blow.
        SignHaste,
        // A% more damage to a foe winding up a blow.
        VsWinding,
        // Once in B seconds a blow deals A% less.
        NextGuard,
        // For B seconds after being struck: A% more damage.
        HurtMore,
        // Healing does A% more.
        HealMore,
        // A roll leaves threads of radius A for C seconds that slow for B seconds.
        RollSilk,
        // A% more damage to a slowed or bound target.
        VsHeld,
        // With A monsters near or more: B% of the most health back each second.
        NearHeal,
        // A% more damage to a groggy boss.
        VsGroggy,
        // A% less damage taken with a fellow within B tiles.
        AllyGuard,
        // A% more damage with a fellow within B tiles.
        AllyMore,
        // A% less damage taken with no fellow within B tiles.
        AloneGuard,
        // A% more damage with no fellow within B tiles.
        AloneMore,
        // A times in a boss fight what would fell the player leaves them at 1 health.
        LastStand,
        // Above A% health: B% more damage.
        HighMore,
        // A% less damage taken from a striker near.
        NearTake,
        // B% more damage to a target below A% health.
        VsLow,
        // A% of the mana a skill spends becomes a ward, B% of the most health at most.
        SpendWard,
        // A kill brings the skills back A seconds sooner.
        KillCool,
        // Rolls come back A% faster.
        RollFaster,
        // Not struck for B seconds: A% more damage.
        CalmMore,
        // For B seconds after living through an ultimate: A% more damage.
        UltimateMore,
        // The first basic attack after a skill deals A% more.
        SkillStrike,
        // Each B seconds A% of the health lost comes back.
        LostHeal,
        // Three different skills in a row: A% more damage for B seconds.
        ThreeSkills,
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
        // The gate twin of embers: every fifth attack a lone shadow stays behind and does it over for A%.
        TraitLone,
        // Not traits of a weapon, only what shows an armor's: the threads a roll leaves (roll_silk) and the last stand.
        TraitSilk,
        TraitLastStand,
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
            GearEffectKind.AgainGuard => true,
            GearEffectKind.NextGuard => true,
            GearEffectKind.HealMore => true,
            GearEffectKind.NearHeal => true,
            GearEffectKind.AllyGuard => true,
            GearEffectKind.AloneGuard => true,
            GearEffectKind.LastStand => true,
            GearEffectKind.NearTake => true,
            GearEffectKind.SpendWard => true,
            GearEffectKind.LostHeal => true,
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
            ("again_guard", GearEffectKind.AgainGuard, 3),
            ("same_more", GearEffectKind.SameMore, 2),
            ("sign_haste", GearEffectKind.SignHaste, 1),
            ("vs_winding", GearEffectKind.VsWinding, 1),
            ("next_guard", GearEffectKind.NextGuard, 2),
            ("hurt_more", GearEffectKind.HurtMore, 2),
            ("heal_more", GearEffectKind.HealMore, 1),
            ("roll_silk", GearEffectKind.RollSilk, 3),
            ("vs_held", GearEffectKind.VsHeld, 1),
            ("near_heal", GearEffectKind.NearHeal, 2),
            ("vs_groggy", GearEffectKind.VsGroggy, 1),
            ("ally_guard", GearEffectKind.AllyGuard, 2),
            ("ally_more", GearEffectKind.AllyMore, 2),
            ("alone_guard", GearEffectKind.AloneGuard, 2),
            ("alone_more", GearEffectKind.AloneMore, 2),
            ("last_stand", GearEffectKind.LastStand, 1),
            ("high_more", GearEffectKind.HighMore, 2),
            ("near_take", GearEffectKind.NearTake, 1),
            ("vs_low", GearEffectKind.VsLow, 2),
            ("spend_ward", GearEffectKind.SpendWard, 2),
            ("kill_cool", GearEffectKind.KillCool, 1),
            ("roll_faster", GearEffectKind.RollFaster, 1),
            ("calm_more", GearEffectKind.CalmMore, 2),
            ("ultimate_more", GearEffectKind.UltimateMore, 2),
            ("skill_strike", GearEffectKind.SkillStrike, 1),
            ("lost_heal", GearEffectKind.LostHeal, 2),
            ("three_skills", GearEffectKind.ThreeSkills, 2),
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
            ("trait_lone", GearEffectKind.TraitLone, 1),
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
            GearEffectKind.AgainGuard => $"{N(C)}초 안에 다시 맞을 때마다 받는 피해 {N(A)}% 덜(최대 {N(B)}%)",
            GearEffectKind.SameMore => $"같은 적에게 스킬을 이어 맞힐수록 피해 {N(A)}% 더(최대 {N(B)}%)",
            GearEffectKind.SignHaste => $"적의 공격 예고가 떠 있는 동안 이동 속도 {N(A)}% 더",
            GearEffectKind.VsWinding => $"공격을 준비하는 적에게 피해 {N(A)}% 더",
            GearEffectKind.NextGuard => $"{N(B)}초마다 한 번, 맞는 피해 {N(A)}% 덜",
            GearEffectKind.HurtMore => $"맞으면 {N(B)}초 동안 피해 {N(A)}% 더",
            GearEffectKind.HealMore => $"받는 회복 {N(A)}% 더",
            GearEffectKind.RollSilk => $"구른 자리에 실이 {N(C)}초 동안 남아 적을 {N(B)}초 느리게 함",
            GearEffectKind.VsHeld => $"느려지거나 묶인 적에게 피해 {N(A)}% 더",
            GearEffectKind.NearHeal => $"가까운 적이 {N(A)}마리 이상이면 1초마다 생명력 {N(B)}% 회복",
            GearEffectKind.VsGroggy => $"그로기에 빠진 적에게 피해 {N(A)}% 더",
            GearEffectKind.AllyGuard => $"{N(B)}칸 안에 동료가 있으면 받는 피해 {N(A)}% 덜",
            GearEffectKind.AllyMore => $"{N(B)}칸 안에 동료가 있으면 피해 {N(A)}% 더",
            GearEffectKind.AloneGuard => $"{N(B)}칸 안에 동료가 없으면 받는 피해 {N(A)}% 덜",
            GearEffectKind.AloneMore => $"{N(B)}칸 안에 동료가 없으면 피해 {N(A)}% 더",
            GearEffectKind.LastStand => $"쓰러질 피해를 받아도 생명력 1로 버팀(보스전마다 {N(A)}번)",
            GearEffectKind.HighMore => $"생명력 {N(A)}% 위면 피해 {N(B)}% 더",
            GearEffectKind.NearTake => $"가까운 적에게 받는 피해 {N(A)}% 덜",
            GearEffectKind.VsLow => $"생명력 {N(A)}% 아래인 적에게 피해 {N(B)}% 더",
            GearEffectKind.SpendWard => $"스킬에 쓴 마나의 {N(A)}%만큼 보호막(최대 생명력의 {N(B)}%까지)",
            GearEffectKind.KillCool => $"적을 쓰러뜨리면 스킬 재사용 {N(A)}초 줄어듦",
            GearEffectKind.RollFaster => $"구르기가 {N(A)}% 빨리 다시 참",
            GearEffectKind.CalmMore => $"{N(B)}초 동안 맞지 않으면 피해 {N(A)}% 더",
            GearEffectKind.UltimateMore => $"필살기를 맞고 살아남으면 {N(B)}초 동안 피해 {N(A)}% 더",
            GearEffectKind.SkillStrike => $"스킬을 쓴 뒤 첫 기본 공격의 피해 {N(A)}% 더",
            GearEffectKind.LostHeal => $"{N(B)}초마다 잃은 생명력의 {N(A)}% 회복",
            GearEffectKind.ThreeSkills => $"서로 다른 스킬 셋을 이어 쓰면 {N(B)}초 동안 피해 {N(A)}% 더",
            GearEffectKind.TraitLone => $"다섯 번째 공격을 홀로 남은 그림자가 그대로 한 번 더 함(피해 {N(A)}%)",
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
    public enum WardTrigger { Roll, Hurt, Hits, Spend }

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
                    case GearEffectKind.AgainGuard:
                        AgainGuard += effect.A;
                        AgainGuardMost += effect.B;
                        AgainGuardSeconds = Math.Max(AgainGuardSeconds, effect.C);
                        break;
                    case GearEffectKind.SameMore:
                        SameMore += effect.A;
                        SameMoreMost += effect.B;
                        break;
                    case GearEffectKind.SignHaste: SignHaste += effect.A; break;
                    case GearEffectKind.VsWinding: VsWinding += effect.A; break;
                    case GearEffectKind.NextGuard:
                        NextGuard += effect.A;
                        NextGuardSeconds = Math.Max(NextGuardSeconds, effect.B);
                        break;
                    case GearEffectKind.HurtMore:
                        HurtMore += effect.A;
                        HurtMoreSeconds = Math.Max(HurtMoreSeconds, effect.B);
                        break;
                    case GearEffectKind.HealMore: HealMore += effect.A; break;
                    case GearEffectKind.RollSilk: RollSilk = effect; break;
                    case GearEffectKind.VsHeld: VsHeld += effect.A; break;
                    case GearEffectKind.NearHeal:
                        NearHeal += effect.B;
                        NearHealAt = Math.Max(NearHealAt, effect.A);
                        break;
                    case GearEffectKind.VsGroggy: VsGroggy += effect.A; break;
                    case GearEffectKind.AllyGuard:
                        AllyGuard += effect.A;
                        AllyGuardTiles = Math.Max(AllyGuardTiles, effect.B);
                        break;
                    case GearEffectKind.AllyMore:
                        AllyMore += effect.A;
                        AllyMoreTiles = Math.Max(AllyMoreTiles, effect.B);
                        break;
                    case GearEffectKind.AloneGuard:
                        AloneGuard += effect.A;
                        AloneGuardTiles = Math.Max(AloneGuardTiles, effect.B);
                        break;
                    case GearEffectKind.AloneMore:
                        AloneMore += effect.A;
                        AloneMoreTiles = Math.Max(AloneMoreTiles, effect.B);
                        break;
                    case GearEffectKind.LastStand: LastStand += (int)effect.A; break;
                    case GearEffectKind.HighMore:
                        HighMore += effect.B;
                        HighMoreAbove = Math.Max(HighMoreAbove, effect.A);
                        break;
                    case GearEffectKind.NearTake: NearTake += effect.A; break;
                    case GearEffectKind.VsLow:
                        VsLow += effect.B;
                        VsLowBelow = Math.Max(VsLowBelow, effect.A);
                        break;
                    case GearEffectKind.SpendWard:
                        if (effect.B <= WardShare) break;
                        WardOn = WardTrigger.Spend;
                        WardAt = effect.A;
                        WardShare = effect.B;
                        WardSeconds = HurtWardSeconds;
                        WardCooldown = 0;
                        break;
                    case GearEffectKind.KillCool: KillCool += effect.A; break;
                    case GearEffectKind.RollFaster: RollFaster += effect.A; break;
                    case GearEffectKind.CalmMore:
                        CalmMore += effect.A;
                        CalmMoreSeconds = Math.Max(CalmMoreSeconds, effect.B);
                        break;
                    case GearEffectKind.UltimateMore:
                        UltimateMore += effect.A;
                        UltimateMoreSeconds = Math.Max(UltimateMoreSeconds, effect.B);
                        break;
                    case GearEffectKind.SkillStrike: SkillStrike += effect.A; break;
                    case GearEffectKind.LostHeal:
                        LostHeal += effect.A;
                        LostHealSeconds = Math.Max(LostHealSeconds, effect.B);
                        break;
                    case GearEffectKind.ThreeSkills:
                        ThreeSkills += effect.A;
                        ThreeSkillsSeconds = Math.Max(ThreeSkillsSeconds, effect.B);
                        break;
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
        // What raises the one ward: a roll, a heavy blow past WardAt% of the most health, every WardAt hits, or WardAt% of the mana a skill spends.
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
        public float AgainGuard { get; }
        public float AgainGuardMost { get; }
        public float AgainGuardSeconds { get; }
        public float SameMore { get; }
        public float SameMoreMost { get; }
        public float SignHaste { get; }
        public float VsWinding { get; }
        public float NextGuard { get; }
        public float NextGuardSeconds { get; }
        public float HurtMore { get; }
        public float HurtMoreSeconds { get; }
        public float HealMore { get; }
        public GearEffect? RollSilk { get; }
        public float VsHeld { get; }
        public float NearHeal { get; }
        public float NearHealAt { get; }
        public float VsGroggy { get; }
        public float AllyGuard { get; }
        public float AllyGuardTiles { get; }
        public float AllyMore { get; }
        public float AllyMoreTiles { get; }
        public float AloneGuard { get; }
        public float AloneGuardTiles { get; }
        public float AloneMore { get; }
        public float AloneMoreTiles { get; }
        public int LastStand { get; }
        public float HighMore { get; }
        public float HighMoreAbove { get; }
        public float NearTake { get; }
        public float VsLow { get; }
        public float VsLowBelow { get; }
        public float KillCool { get; }
        public float RollFaster { get; }
        public float CalmMore { get; }
        public float CalmMoreSeconds { get; }
        public float UltimateMore { get; }
        public float UltimateMoreSeconds { get; }
        public float SkillStrike { get; }
        public float LostHeal { get; }
        public float LostHealSeconds { get; }
        public float ThreeSkills { get; }
        public float ThreeSkillsSeconds { get; }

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

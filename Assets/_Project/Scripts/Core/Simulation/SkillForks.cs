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
                if (Cooldown != 0) parts.Add($"재사용 대기시간 {(Cooldown > 0 ? "+" : "")}{Cooldown.ToString("0.#", CultureInfo.InvariantCulture)}초");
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

        // The electromancer's (Docs/ClassW1/electromancer.md, World.Electromancy.cs).
        // Jumps LongChainJumps times for LongChainShare each. 긴 사슬.
        public const string LongChain = "long_chain";
        // Does not jump; its own hit may paralyse (HeavyBoltParalyze). 굵은 번개.
        public const string HeavyBolt = "heavy_bolt";
        // While the buff is on, every WandSwings basic attacks add a charge. 충전 완드.
        public const string ChargeWand = "charge_wand";
        // Leaps once more within BlinkAgainSeconds before its cooldown starts. 두 번 도약.
        public const string DoubleBlink = "double_blink";
        // Leaves shocking ground where it left (StaticTrailSeconds, TrailShare of the weapon each beat). 남는 전하.
        public const string StaticTrail = "static_trail";
        // Three bolts at random within its radius instead (ThreeBoltsReach each, ThreeBoltsShare of it). 벼락 셋.
        public const string ThreeBolts = "three_bolts";
        // Paralyses what it struck for ThunderShockSeconds, sure (not bosses). 천둥 충격.
        public const string ThunderShock = "thunder_shock";
        // A monster a burst shocks anew bursts too, half as hard, OverloadAgainSeconds later (once). 연쇄 과부하.
        public const string ChainOverload = "chain_overload";
        // Spends all charge, StoredChargeShare more each. 쌓아 두기.
        public const string StoredCharge = "stored_charge";
        // Stays at the aim for StillOrbSeconds. 멈춘 구.
        public const string StillOrb = "still_orb";
        // While the buff is on, monsters within StormEyeReach take StormEyeShare of the weapon every half second. 폭풍의 눈.
        public const string StormEye = "storm_eye";
        // While the buff is on, rolling shocks what it passes. 번개 걸음.
        public const string LightningWalk = "lightning_walk";
        // Paralyses LongBindSeconds longer and strikes nothing. 긴 묶음.
        public const string LongBind = "long_bind";
        // Draws the chained to the middle (not bosses). 당기는 사슬.
        public const string PullChain = "pull_chain";
        // Two rods may stand at once. 두 개.
        public const string TwoRods = "two_rods";
        // The rod also strikes everything within its radius every half second, RodDrawShare of the weapon. 끌어오는 침.
        public const string DrawingRod = "drawing_rod";
        // Instead of paralysing, a monster struck in the field passes BackflowShare on to the nearest other. 되흐름.
        public const string Backflow = "backflow";
        // All five bolts on the aim, GatheredRadius each. 모인 낙뢰.
        public const string Gathered = "gathered";
        // A cloud over its caster for StormCloudSeconds, a bolt every second on the nearest monster. 폭풍 구름.
        public const string StormCloud = "storm_cloud";

        public const int LongChainJumps = 5;
        public const float LongChainShare = 0.35f;
        public const float HeavyBoltParalyze = 0.2f;
        public const int WandSwings = 5;
        public const float BlinkAgainSeconds = 3f;
        public const float StaticTrailSeconds = 3f;
        public const int TrailShare = 30;
        public const float ThreeBoltsReach = 1.2f;
        public const float ThreeBoltsShare = 160f / 140f;
        public const float ThunderShockSeconds = 0.5f;
        public const float OverloadAgainSeconds = 0.3f;
        public const float StoredChargeShare = 0.2f;
        public const float StillOrbSeconds = 4f;
        public const float StormEyeReach = 2f;
        public const int StormEyeShare = 30;
        public const float LongBindSeconds = 0.8f;
        public const int RodDrawShare = 30;
        public const float BackflowShare = 0.2f;
        public const float GatheredRadius = 2f;
        public const float StormCloudSeconds = 4f;

        // The summoner's (W1, Docs/ClassW1/summoner.md; World.Summoning.cs).
        // The spirits strike with fire. 불꽃 정령.
        public const string FireSpirits = "fire_spirits";
        // The spirits strike with cold, and stay longer. 서리 정령.
        public const string FrostSpirits = "frost_spirits";
        // Allies within ShareReach have their summons strike harder too while it is on. 나누는 결속.
        public const string SharePact = "share_pact";
        // While it is on, BondShare of what the summons deal heals their caster. 생명 결속.
        public const string LifeBond = "life_bond";
        // A pool stays where it was used, healing who stands in it a share a second. 샘터.
        public const string SpringPool = "spring_pool";
        // The summons out stay SpiritWaterSeconds longer. 정령의 물.
        public const string SpiritWater = "spirit_water";
        // Monsters at the beast take ThornShare of the weapon's damage a second. 가시 가죽.
        public const string ThornHide = "thorn_hide";
        // One walking giant with health that strikes all within IceGiantReach and draws them. 얼음 거인 (냉기 정령).
        public const string IceGiant = "ice_giant";
        // As it comes, monsters within HowlReach go for the beast for HowlSeconds. 울부짖음.
        public const string Howl = "howl";
        // Each burst out around it as it goes. 흩어지는 무리.
        public const string Scatter = "scatter";
        // The spirits are spent in the burst, each striking twice as hard. 희생.
        public const string Sacrifice = "sacrifice";
        // Allies where it burst are healed. 치유 폭발.
        public const string HealingBlast = "healing_blast";
        // The phantom flies and strikes one monster within WingReach from afar. 날개 환수.
        public const string Winged = "winged";
        // The way the caster went strikes. 정령 길.
        public const string SpiritPath = "spirit_path";
        // Allies too may be swapped with, and are warded a moment. 지키는 바꾸기.
        public const string GuardSwap = "guard_swap";
        // The guardian takes one big blow for its ally and is gone. 막아서는 정령.
        public const string Interpose = "interpose";
        // The summons' blows hurry more. 광폭.
        public const string Frenzy = "frenzy";
        // With three summons or more out they strike harder too. 무리 본능.
        public const string PackInstinct = "pack_instinct";
        // Each summon goes for the monster nearest it and strikes about it. 흩어지는 명령.
        public const string ScatterCommand = "scatter_command";
        // Twice on a monster low on health. 처형 명령.
        public const string Execute = "execute";

        // The ranger's (Docs/ClassW1/ranger.md, World.Ranger.cs).
        // The volley's arrows fly one behind another down one line. 집중 사격.
        public const string Focus = "focus";
        // Blows on the mark are critical World.ExposeCrit more often. 약점 노출.
        public const string Expose = "expose";
        // Up to MultiMarks monsters marked at once, each to MultiMarkCap stacks. 여러 표식.
        public const string MultiMark = "multi_mark";
        // Three arrows back toward where the dash began. 물러나며 쏘기.
        public const string RetreatShot = "retreat_shot";
        // The next basic attack within WindSeconds strikes harder. 바람 타기.
        public const string RideWind = "ride_wind";
        // Goes through, only World.PierceSoften softer each. 관통.
        public const string PierceShot = "pierce_shot";
        // Up to twice as hard for having stood still before it (a second for all). 조준.
        public const string Aimed = "aimed";
        // The buff's ranged damage twice over on the mark. 매의 시야.
        public const string HawkSight = "hawk_sight";
        // Harder, not softer, for each gone through. 모이는 힘.
        public const string Gathering = "gathering";
        // Splits in three at the first monster it meets. 갈래 화살.
        public const string Split = "split";
        // Every World.DiveSeconds a dive on the mark, much harder, stunning. 급강하.
        public const string Dive = "dive";
        // The rain is fire. 불화살 비.
        public const string FireRain = "fire_rain";

        // The priest's (Docs/ClassW1/priest.md, World.Priest.cs).
        public const string PiercingLight = "piercing_light";
        public const string LightOrb = "light_orb";
        public const string Renew = "renew";
        public const string OverflowWard = "overflow_ward";
        public const string LoneBlessing = "lone_blessing";
        public const string ReflectWard = "reflect_ward";
        public const string DoubleWard = "double_ward";
        public const string CleansingLight = "cleansing_light";
        public const string FollowingSpring = "following_spring";
        public const string SearingSpring = "searing_spring";
        public const string Judgement = "judgement";
        public const string RingOfLight = "ring_of_light";
        public const string ManyAngels = "many_angels";
        public const string AngelTouch = "angel_touch";
        public const string BattleAura = "battle_aura";
        public const string WideAura = "wide_aura";
        public const string LifeChain = "life_chain";
        public const string BreathOfLife = "breath_of_life";
        public const string VeilOfLight = "veil_of_light";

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

        // 버서커 (W1, Docs/ClassW1/berserker.md): World.Berserker reads these.
        public const string BloodWhirl = "blood_whirl";
        public const string DeepWound = "deep_wound";
        public const string BloodCry = "blood_cry";
        public const string MadCry = "mad_cry";
        public const string QuakeLeap = "quake_leap";
        public const string DoubleLeap = "double_leap";
        public const string ThirstingBlade = "thirsting_blade";
        public const string BloodFeast = "blood_feast";
        public const string BloodWind = "blood_wind";
        public const string BladeFinale = "blade_finale";
        public const string DeepIgnore = "deep_ignore";
        public const string Repay = "repay";
        public const string ArmorBreak = "armor_break";
        public const string BoneBreak = "bone_break";
        public const string DeathsDoor = "deaths_door";
        public const string ColdFury = "cold_fury";
        public const string HookSpin = "hook_spin";
        public const string ExecutionChain = "execution_chain";
        public const string Undying = "undying";
        public const string AutoStand = "auto_stand";
        public const string BloodFestival = "blood_festival";
        public const string Executioner = "executioner";

        // 기사 (W1, Docs/ClassW1/knight.md): World.Knight reads these.
        public const string ShieldSlam = "shield_slam";
        public const string WideBash = "wide_bash";
        public const string Riposte = "riposte";
        public const string HoldBlock = "hold_block";
        public const string Challenge = "challenge";
        public const string RoaringTaunt = "roaring_taunt";
        public const string Breakthrough = "breakthrough";
        public const string RushToAlly = "rush_to_ally";
        public const string FirmOath = "firm_oath";
        public const string OathChain = "oath_chain";
        public const string CycloneSpin = "cyclone_spin";
        public const string ResolveCleave = "resolve_cleave";
        public const string Retribution = "retribution";
        public const string WideCounter = "wide_counter";
        public const string Ironclad = "ironclad";
        public const string SpikedArmor = "spiked_armor";
        public const string BouncingShield = "bouncing_shield";
        public const string HeavyShield = "heavy_shield";
        public const string BattleBanner = "battle_banner";
        public const string FuryCry = "fury_cry";
        public const string Aftershock = "aftershock";
        public const string Fissure = "fissure";

        // 도적 (W2, Docs/ClassW2/rogue.md): World.Rogue reads these.
        public const string TwinStab = "twin_stab";
        public const string WeakSpot = "weak_spot";
        public const string ShadowSprint = "shadow_sprint";
        public const string DeepShadow = "deep_shadow";
        public const string Virulent = "virulent";
        public const string SpreadingVenom = "spreading_venom";
        public const string Ambush = "ambush";
        public const string DoubleStep = "double_step";
        public const string ThickSmoke = "thick_smoke";
        public const string ToxicSmoke = "toxic_smoke";
        public const string PoisonBlades = "poison_blades";
        public const string Lacerate = "lacerate";
        public const string Hemorrhage = "hemorrhage";
        public const string CloneVanish = "clone_vanish";
        public const string Reaper = "reaper";
        public const string VanishAgain = "vanish_again";
        public const string LongShadow = "long_shadow";
        public const string CounterInstinct = "counter_instinct";
        public const string MarkJump = "mark_jump";
        public const string DeathSentence = "death_sentence";
        // 사무라이 (W2, Docs/ClassW2/samurai.md): World.Samurai reads these.
        public const string IaiMastery = "iai_mastery";
        public const string QuietSheath = "quiet_sheath";
        public const string SheathCounter = "sheath_counter";
        public const string MoonShadow = "moon_shadow";
        public const string FarRetreat = "far_retreat";
        public const string ReturnCut = "return_cut";
        public const string CounterFlash = "counter_flash";
        public const string GaleWake = "gale_wake";
        public const string PetalStorm = "petal_storm";
        public const string MirrorBlade = "mirror_blade";
        public const string FinalDraw = "final_draw";
        public const string FlowingBlade = "flowing_blade";
        // 네크로맨서 (W2, Docs/ClassW2/necromancer.md): World.Necromancer reads these.
        public const string SoulHunt = "soul_hunt";
        public const string RichSouls = "rich_souls";
        public const string SharedSouls = "shared_souls";
        public const string BoneWarrior = "bone_warrior";
        public const string WidePrison = "wide_prison";
        public const string Enfeeble = "enfeeble";
        public const string SoulCurse = "soul_curse";
        public const string PlagueCorpse = "plague_corpse";
        public const string SoulArmor = "soul_armor";
        public const string HungryDrain = "hungry_drain";
        public const string FrostMage = "frost_mage";
        public const string ThickPlague = "thick_plague";
        public const string SoulPlague = "soul_plague";
        public const string UndeadLord = "undead_lord";
        public const string EndlessDead = "endless_dead";
        // Druid (World.Druid.cs).
        public const string SwiftWolf = "swift_wolf";
        public const string BloodWolf = "blood_wolf";
        public const string CaveBear = "cave_bear";
        public const string RendingClaw = "rending_claw";
        public const string ThornRoots = "thorn_roots";
        public const string SpikedHide = "spiked_hide";
        // Monk (World.Monk.cs).
        public const string GatherKi = "gather_ki";
        public const string LightBody = "light_body";
        public const string FirmBody = "firm_body";
        public const string AfterimageBurst = "afterimage_burst";
        public const string HeavyReturn = "heavy_return";
        public const string MountainFall = "mountain_fall";
        public const string KiBody = "ki_body";
        public const string DeepKi = "deep_ki";
        public const string StompStep = "stomp_step";
        public const string PushingWave = "pushing_wave";
        public const string FlowingBody = "flowing_body";
        public const string ReturningKi = "returning_ki";
        // Warden (World.Ward.cs).
        public const string ThickBolt = "thick_bolt";
        public const string BoltReturn = "bolt_return";
        public const string HardSign = "hard_sign";
        public const string TwinSign = "twin_sign";
        public const string LongBarrier = "long_barrier";
        public const string ThornBarrier = "thorn_barrier";
        public const string ThriftyRecall = "thrifty_recall";
        public const string RoundVeil = "round_veil";
        public const string TightSeal = "tight_seal";
        public const string PullingWard = "pulling_ward";
        public const string DeepResonance = "deep_resonance";
        public const string RingingResonance = "ringing_resonance";
        public const string ChainBurst = "chain_burst";
        public const string EmberWard = "ember_ward";
        public const string FirmGuard = "firm_guard";
        // Bard (World.Bard.cs).
        public const string Fervor = "fervor";
        public const string LifeTune = "life_tune";
        public const string DeepDiscord = "deep_discord";
        public const string Dream = "dream";
        public const string WindStep = "wind_step";
        public const string Ovation = "ovation";
        public const string RingingEcho = "ringing_echo";
        public const string TwoHeroes = "two_heroes";
        // Chronomancer (World.Chrono.cs).
        public const string WideHaste = "wide_haste";
        public const string DeepHaste = "deep_haste";
        public const string StayRewind = "stay_rewind";
        public const string StickyTime = "sticky_time";
        public const string TwinImage = "twin_image";
        public const string FarLeap = "far_leap";
        public const string LeapSlow = "leap_slow";
        public const string TwiceSeen = "twice_seen";
        public const string WideForesight = "wide_foresight";
        public const string WideAging = "wide_aging";
        public const string Wither = "wither";
        public const string FollowField = "follow_field";
        public const string ClearSong = "clear_song";

        // The ranger's newer skills, the gunner's and the hunter's (Docs/ClassW3).
        public const string SplitChase = "split_chase";
        public const string ReapChase = "reap_chase";
        public const string WindArrow = "wind_arrow";
        public const string QuickStep = "quick_step";
        public const string LastRound = "last_round";
        public const string LeapReload = "leap_reload";
        public const string BigRecoil = "big_recoil";
        public const string ArmorBuck = "armor_buck";
        public const string WideBuck = "wide_buck";
        public const string FireRounds = "fire_rounds";
        public const string PierceRounds = "pierce_rounds";
        public const string IronCover = "iron_cover";
        public const string PowderCover = "powder_cover";
        public const string VitalSnipe = "vital_snipe";
        public const string FastSnipe = "fast_snipe";
        public const string BareFlash = "bare_flash";
        public const string ChainKeg = "chain_keg";
        public const string TurretStance = "turret_stance";
        public const string WarmBarrel = "warm_barrel";
        public const string GrowRicochet = "grow_ricochet";
        public const string BackRicochet = "back_ricochet";
        public const string ToughSnare = "tough_snare";
        public const string DragSnare = "drag_snare";
        public const string RustyTeeth = "rusty_teeth";
        public const string BigTrap = "big_trap";
        public const string HookShot = "hook_shot";
        public const string HeavyNet = "heavy_net";
        public const string ThornNet = "thorn_net";
        public const string LongFence = "long_fence";
        public const string PoisonFence = "poison_fence";
        public const string BlastDecoy = "blast_decoy";
        public const string TrapDecoy = "trap_decoy";
        public const string DoubleSnare = "double_snare";
        public const string ChainBlast = "chain_blast";
        public const string TrapInstinct = "trap_instinct";
        public const string MixedTraps = "mixed_traps";
        public const string TwinTurret = "twin_turret";
        public const string LongTurret = "long_turret";
        public const string SpotterShell = "spotter_shell";
        public const string ClusterShell = "cluster_shell";
        public const string TwinMortar = "twin_mortar";
        public const string HeavyLanding = "heavy_landing";
        public const string QuickSetup = "quick_setup";
        public const string WideScatter = "wide_scatter";
        public const string ChillScatter = "chill_scatter";
        public const string CrackFocus = "crack_focus";
        public const string ChainFocus = "chain_focus";
        public const string BlastCrate = "blast_crate";
        public const string ShareCrate = "share_crate";
        public const string ShockBunker = "shock_bunker";
        public const string ScreenBunker = "screen_bunker";
        public const string Salvage = "salvage";
        public const string FreshBlast = "fresh_blast";
        public const string TightMission = "tight_mission";
        public const string StrongAcid = "strong_acid";
        public const string StickyAcid = "sticky_acid";
        public const string FirstSip = "first_sip";
        public const string ChainReaction = "chain_reaction";
        public const string AcidVial = "acid_vial";
        public const string ThickGuard = "thick_guard";
        public const string DoubleSpill = "double_spill";
        public const string Antidote = "antidote";
        public const string SharedDose = "shared_dose";
        public const string Boiling = "boiling";
        public const string GatherPools = "gather_pools";
        public const string MixedVial = "mixed_vial";

        static readonly Dictionary<string, string> Texts = new Dictionary<string, string>
        {
            [Shards] = "터진 뒤 파편 셋",
            [HeavyBrand] = "켜진 동안 기본 공격이 층 2",
            [Share] = "주변 5칸 동료에게도 6초",
            [Slow] = "안의 적 느려짐",
            [Follow] = "나를 따라온다",
            [Spread] = "터진 적 주변 2칸에 층 2",
            [KeepHalf] = "층을 절반 남긴다",
            [Homing] = "가까운 적을 따라간다",
            [EndBurst] = "끝날 때 주변 2.5칸 300%",
            [Harden] = "받는 피해 20% 감소, 주변 불 없음",
            [Line] = "일직선으로 셋",
            [Pull] = "주변 3칸 적을 가운데로 끈다",
            [MoreStacks] = "옮긴 층 +1",
            [Consume] = "옮기지 않고 층마다 더 친다",
            [DeepFreeze] = "얼림 +1초, 깰 때 더 아프다",
            [FrostBurst] = "얼리지 않고 층마다 친다",
            [ChainShatter] = "깨진 조각이 다른 언 적도 깬다",
            [Fallback] = "언 적이 없으면 내 주변을 친다",
            [Heart] = "주변에서 언 적이 깨질 때 생명력 2%",
            [EndFreeze] = "끝나면 안의 적 모두 얼림",
            [FrostAura] = "켜진 동안 주변 2칸 적에게 초당 층 1",
            [EndSpikes] = "끝날 때 가시가 솟아 절반 더",
            [Spiked] = "닿은 적에게 층 1과 50%",
            [Prison] = "조준한 대상 주변을 3초 가둔다(보스 빼고)",
            [LongChain] = "튐 2 → 5, 튐 피해 50 → 35%",
            [HeavyBolt] = "튀지 않고 마비 확률 2배",
            [ChargeWand] = "켜진 동안 기본 공격 다섯 번마다 전류 +1",
            [DoubleBlink] = "3초 안에 한 번 더",
            [StaticTrail] = "떠난 자리에 3초 감전 장판(0.5초마다 30%)",
            [ThreeBolts] = "주변 무작위 셋(각 1.2칸 160%)",
            [ThunderShock] = "0.5초 마비 확정(보스 빼고)",
            [ChainOverload] = "새로 감전된 적이 0.3초 뒤 한 번 더(절반)",
            [StoredCharge] = "전류를 모두 써서 하나마다 +20%",
            [StillOrb] = "조준한 지점에 4초 머문다",
            [StormEye] = "주변 2칸 적을 0.5초마다 30%",
            [LightningWalk] = "구른 길이 감전",
            [LongBind] = "마비 +0.8초, 피해 없음",
            [PullChain] = "적을 가운데로 끈다(보스 빼고)",
            [TwoRods] = "둘까지 세운다",
            [DrawingRod] = "주변 적 모두 0.5초마다 30%",
            [Backflow] = "마비 대신 맞을 때 20%가 튄다",
            [Gathered] = "다섯이 한 점(반지름 2칸)",
            [StormCloud] = "4초 동안 나를 따라 1초마다 하나",
            [FireSpirits] = "화염 태그",
            [FrostSpirits] = "냉기 태그",
            [SharePact] = "주변 5칸 동료의 소환수도",
            [LifeBond] = "소환수 피해의 2%가 내 생명력",
            [SpringPool] = "그 자리 6초 샘, 안에서 초당 9%",
            [SpiritWater] = "나와 있는 소환수 지속 +3초",
            [ThornHide] = "마수에 붙은 적에게 초당 50%",
            [Howl] = "부를 때 주변 4칸 적이 3초 마수를 노린다",
            [IceGiant] = "거인 하나가 1.5초마다 주변 2칸을 치고 맞은 적을 끈다",
            [Scatter] = "사라질 때 저마다 주변 1.5칸 100%",
            [Sacrifice] = "정령을 없애고 터뜨려 하나마다 +100%",
            [HealingBlast] = "터진 곳 동료 생명력 7.5%",
            [Winged] = "날아다니며 6칸 안 적을 0.8초마다",
            [SpiritPath] = "지나간 길 120%",
            [GuardSwap] = "동료와도 바꾸고 1.5초 보호막 22%",
            [Interpose] = "큰 피해 한 번을 막고 사라진다",
            [Frenzy] = "공격 속도 +60%",
            [PackInstinct] = "소환수 셋 이상이면 피해 +20%",
            [ScatterCommand] = "소환수마다 가까운 적, 주변 1.2칸",
            [Execute] = "생명력 30% 아래 적에게 2배",
            [Focus] = "한 줄로 모아 쏜다",
            [Expose] = "표식된 적에게 모두의 치명타 확률 +15",
            [MultiMark] = "적 셋까지 표식, 저마다 3층까지",
            [RetreatShot] = "떠난 쪽으로 화살 셋(각 80%)",
            [RideWind] = "2초 안의 다음 기본 공격 +40%",
            [PierceShot] = "셋을 꿰뚫고 하나마다 20% 약해진다",
            [Aimed] = "쏘기 전 멈춰 있던 만큼 더(1초에 2배)",
            [HawkSight] = "표식된 적에게 원거리 피해 증가 2배",
            [Gathering] = "꿰뚫을 때마다 10% 세진다",
            [Split] = "처음 맞은 적에서 셋으로 갈라진다(각 60%)",
            [Dive] = "5초마다 표식된 적에게 급강하 400%, 0.5초 기절",
            [FireRain] = "화염 태그",
            [PiercingLight] = "적·동료를 모두 꿰뚫는다",
            [LightOrb] = "터지며 주변 1.5칸 적, 동료 생명력 6%",
            [Renew] = "6초 동안 나눠서 60%",
            [OverflowWard] = "넘친 만큼 보호막(최대 30%)",
            [LoneBlessing] = "조준한 방향 동료 하나에 피해 +35%",
            [ReflectWard] = "깨질 때 주변 2칸 200%",
            [DoubleWard] = "가까운 동료 둘에",
            [CleansingLight] = "지운 효과마다 생명력 8% 더",
            [FollowingSpring] = "나를 따라온다",
            [SearingSpring] = "안의 적 초당 40%",
            [Judgement] = "밀치지 않고 1초 기절",
            [RingOfLight] = "2초 뒤 한 번 더 50%",
            [ManyAngels] = "주변 동료 모두",
            [AngelTouch] = "막을 때 2초 무적도",
            [BattleAura] = "재생 대신 방어도 +25%",
            [WideAura] = "효과 -30%",
            [LifeChain] = "묶인 적을 동료가 치면 그 피해의 3%가 생명력",
            [BreathOfLife] = "쓰러진 동료 하나를 25%로 일으킨다",
            [VeilOfLight] = "회복 대신 6초 보호막 37%",
            [BloodWhirl] = "앞 대신 주변 전부(피해 -20%)",
            [DeepWound] = "맞은 적이 3초 동안 피해의 60% 출혈(대기 +1초)",
            [BloodCry] = "켜진 동안 흡혈 +1%p",
            [MadCry] = "주변 3칸 적이 2초 겁먹어 달아난다(보스 제외)",
            [QuakeLeap] = "범위 3칸에 0.5초 기절",
            [DoubleLeap] = "4초 안에 한 번 더 뛸 수 있다(생명력 없이)",
            [ThirstingBlade] = "켜진 동안 피의 베기 재사용 대기시간 절반",
            [BloodFeast] = "넘친 회복이 보호막(최대 15%)",
            [BloodWind] = "3초로 늘고 그동안 흡혈 두 배",
            [BladeFinale] = "끝날 때 주변 3.2칸 300%",
            [DeepIgnore] = "40% 대신 60%를 미룬다",
            [Repay] = "끝날 때 남은 몫을 주변 2.5칸에 피해로",
            [ArmorBreak] = "방어도 감소가 3번까지 쌓인다(최대 60%)",
            [BoneBreak] = "맞은 적이 0.8초 기절(보스 빼고, 재사용 대기시간 +3초)",
            [DeathsDoor] = "생명력 30% 아래면 공격 속도 +20%",
            [ColdFury] = "피해 증가 절반, 잃은 10%마다 받는 피해 -3%",
            [HookSpin] = "주변 4칸 적을 모두 끌어온다(피해 -50%)",
            [ExecutionChain] = "3초 안의 다음 스킬 피해 두 배",
            [Undying] = "버틴 뒤 3초 흡혈 세 배",
            [AutoStand] = "쓰지 않아도 죽을 때 저절로(재사용 대기시간 120초)",
            [BloodFestival] = "처치마다 분노 +10",
            [Executioner] = "생명력 20% 아래 적에게 피해 +40%",
            [ShieldSlam] = "밀치지 않고 0.8초 기절(보스 빼고), 피해 +40%",
            [WideBash] = "180°·2칸, 맞힌 적마다 결의 +1(최대 3)",
            [Riposte] = "막으면 앞 1.6칸을 200%로 되친다",
            [HoldBlock] = "최대 3초 유지, 초당 마나 4, 걷기 50%(대기 +4초)",
            [Challenge] = "한 적(보스 포함) 6초, 그 적이 주는 피해 -20%",
            [RoaringTaunt] = "반지름 6칸, 도발된 적의 방어도 -15% 4초",
            [Breakthrough] = "멈추지 않고 꿰뚫으며 길의 적 모두 0.5초 기절",
            [RushToAlly] = "동료 쪽이면 그 앞에 서고 둘이 3초 보호막 10%",
            [FirmOath] = "대신 받는 몫 50%, 이어진 동안 방어도 +30%",
            [OathChain] = "주변 4칸 동료 모두와 저마다 20%",
            [CycloneSpin] = "1.5초 돌며 걷는다(0.3초마다, 합 300%)",
            [ResolveCleave] = "결의 2를 써서 피해 2배",
            [Retribution] = "직전 3초 동안 막은 피해를 더한다",
            [WideCounter] = "주변 2.4칸, 피해 -25%",
            [Ironclad] = "밀리지 않고 2초마다 결의 +1",
            [SpikedArmor] = "나를 친 적에게 내 방어도의 100%를 되돌린다",
            [BouncingShield] = "튀는 수 3 → 6, 피해 -20%",
            [HeavyShield] = "튀지 않고 첫 적 1.5초 기절, 피해 +60%",
            [BattleBanner] = "깃발 자리 4칸 안에 12초",
            [FuryCry] = "나에게만 근접 피해 +50%·공격 속도 +20%",
            [Aftershock] = "1초 뒤 같은 자리에 50%가 두 번 더",
            [Fissure] = "앞으로 6칸 줄, 피해 +30%, 기절 없음",
            [TwinStab] = "두 번 찌른다(각 -30%)",
            [WeakSpot] = "등 뒤에서 2배 → 2.6배",
            [ShadowSprint] = "숨은 동안 이동 속도 +30%",
            [DeepShadow] = "2초 더, 은신 첫 타 피해 +50% → +80%",
            [Virulent] = "독 40% → 70%",
            [SpreadingVenom] = "독 든 적이 죽으면 2.5칸 안 적에게 옮는다",
            [Ambush] = "도착하면 1초 숨는다",
            [DoubleStep] = "3초 안에 한 번 더 걷는다",
            [ThickSmoke] = "연기가 3초 남아 안의 동료 모두 숨는다",
            [ToxicSmoke] = "맞은 적에게 독(그 타격의 300%를 3초)",
            [PoisonBlades] = "맞은 적에게 독(타격의 40%를 3초)",
            [Lacerate] = "상처 최대 3겹 → 5겹",
            [Hemorrhage] = "상처 있는 적은 남은 출혈의 150%를 한 번에",
            [CloneVanish] = "분신을 부르면 2초 숨는다",
            [Reaper] = "즉사 기준 35% → 50%",
            [VanishAgain] = "처치하면 2초 다시 숨는다",
            [LongShadow] = "구른 뒤 은신 0.5초 → 1.5초",
            [CounterInstinct] = "구른 뒤 2초 안 첫 타가 치명타",
            [MarkJump] = "표식된 적이 죽으면 6칸 안 적에게 옮는다",
            [DeathSentence] = "받는 피해 +25% → +40%, 5초",
            [IaiMastery] = "납도 점마다 +30% → +45%",
            [QuietSheath] = "자세 동안 느려지지 않는다",
            [SheathCounter] = "자세 동안 맞으면 납도 +1",
            [MoonShadow] = "마지막 베기가 맞으면 납도 +1",
            [FarRetreat] = "3칸 → 5칸 물러난다",
            [ReturnCut] = "피해 +30%, 납도 +3",
            [CounterFlash] = "되받기 150% → 400%",
            [GaleWake] = "지나간 뒤 납도 +2",
            [PetalStorm] = "출혈 60% → 120%",
            [MirrorBlade] = "그동안 치명타 피해 +40%",
            [FinalDraw] = "마지막 한 번 피해 2배",
            [FlowingBlade] = "그동안 이동 속도 +25%",
            [SoulHunt] = "영혼 화살로 처치하면 영혼 +1 더",
            [RichSouls] = "영혼마다 생명력 4% → 6%",
            [SharedSouls] = "6칸 안 동료도 채운 생명력의 절반",
            [BoneWarrior] = "해골 피해 +50%",
            [WidePrison] = "그 적 주변 2칸 몬스터도 가둔다",
            [Enfeeble] = "저주 동안 몬스터가 느려진다(보스 2초)",
            [SoulCurse] = "저주받은 적이 죽으면 영혼 +1 더",
            [PlagueCorpse] = "맞은 적에게 독(타격의 100%를 3초)",
            [SoulArmor] = "영혼마다 3% → 6%",
            [HungryDrain] = "회복 15% → 30%",
            [FrostMage] = "냉기로 친다",
            [ThickPlague] = "독 300% → 500%",
            [SoulPlague] = "맞은 적마다 영혼 +1(셋까지)",
            [UndeadLord] = "소환수 피해 +30% → +60%",
            [EndlessDead] = "해골 20초 → 40초",
            [SwiftWolf] = "늑대일 때 이동 속도 +15% 더",
            [BloodWolf] = "늑대일 때 처치하면 최대 생명력 3%",
            [CaveBear] = "곰일 때 최대 생명력 +20% 더",
            [RendingClaw] = "맞은 적에게 독(100%를 3초)",
            [ThornRoots] = "묶인 적에게 독(150%를 3초)",
            [SpikedHide] = "나를 친 몬스터에게 받은 피해의 30%",
            [GatherKi] = "맞으면 기 +1 → +2",
            [LightBody] = "피하면 재사용 대기시간이 바로 돌아온다",
            [FirmBody] = "그동안 방어도 +40%",
            [AfterimageBurst] = "잔상이 사라질 때 주변 2칸을 150%로 친다",
            [HeavyReturn] = "되돌림 200% → 350%",
            [MountainFall] = "맞은 몬스터 1초 기절",
            [KiBody] = "맞히면 기 +2",
            [DeepKi] = "기마다 +40% → +60%",
            [StompStep] = "주변 1.5칸도 같이 친다",
            [PushingWave] = "맞은 몬스터를 2칸 밀어낸다",
            [FlowingBody] = "그동안 이동 속도 +20%",
            [ReturningKi] = "맞은 적마다 기 +1(셋까지)",
            [ThickBolt] = "보호막 30% → 50%",
            [BoltReturn] = "맞히면 내구도 +5",
            [HardSign] = "넣은 내구도의 1.5배를 생명력으로",
            [TwinSign] = "나에게도 같은 인(내구도는 한 번만)",
            [LongBarrier] = "길이 3칸 → 5칸",
            [ThornBarrier] = "벽을 친 몬스터가 친 피해의 30%를 돌려받는다",
            [ThriftyRecall] = "돌려받는 내구도 +20%",
            [RoundVeil] = "앞 120° → 주변 전체",
            [TightSeal] = "묶임 1.5초 → 2.5초",
            [PullingWard] = "끌린 몬스터를 결계 한가운데로 1칸 당긴다",
            [DeepResonance] = "받는 피해 -20% → -30%",
            [RingingResonance] = "그동안 결계가 초당 생명력 2%를 되찾는다",
            [ChainBurst] = "결계가 없으면 나 주변에서 200%",
            [EmberWard] = "가장 최근 결계 하나는 남긴다",
            [FirmGuard] = "진이 받는 몫 30% → 50%",
            [Fervor] = "피해 +15% → +25%, 주변 4칸",
            [LifeTune] = "최대 생명력 +10%도",
            [DeepDiscord] = "방어도 -30% → -45%",
            [Dream] = "자는 몬스터를 깨우는 첫 타격 +50%",
            [WindStep] = "이동 속도 +10% → +20%",
            [Ovation] = "쓸 때 노래 주변 동료 생명력 10%",
            [RingingEcho] = "튀어도 줄지 않는다",
            [TwoHeroes] = "그다음 가까운 동료 하나도",
            [ClearSong] = "2초마다 동료의 상태 이상을 씻는다",
            [WideHaste] = "주변 5칸 동료 모두 2초씩",
            [DeepHaste] = "재사용 대기시간 -3초 → -5초",
            [StayRewind] = "자리는 두고 생명력 10% 더",
            [StickyTime] = "안의 적이 받는 피해 +15%",
            [TwinImage] = "잔상 40% → 70%",
            [FarLeap] = "5칸 → 8칸",
            [LeapSlow] = "떠난 자리 주변 3칸 몬스터 2초 느려짐",
            [TwiceSeen] = "두 번까지 피한다",
            [WideForesight] = "주변 5칸 동료 모두 한 번씩",
            [WideAging] = "그 적 주변 3칸 적 모두",
            [Wither] = "노화 동안 받는 피해 +20%",
            [FollowField] = "장판이 나를 따라다닌다",
            [SplitChase] = "화살이 표식 말고도 가까운 적들을 나눠 쫓는다",
            [ReapChase] = "표식 5층인 적에게 피해 +50%",
            [WindArrow] = "움직이며 쏜 세 번째 공격마다 화살 하나를 더 쏜다",
            [QuickStep] = "움직이며 쏠 때마다 질풍 걸음 대기 -0.3초",
            [LastRound] = "마지막 발의 피해가 2배",
            [LeapReload] = "물러나며 탄창을 채우고 바로 쏠 수 있다",
            [BigRecoil] = "맞은 몬스터를 멀리 밀치고 2초 느리게 한다",
            [ArmorBuck] = "맞은 적의 방어를 깎는다",
            [WideBuck] = "퍼지는 폭 90도",
            [FireRounds] = "강화탄이 화염이 되고 적을 태운다",
            [PierceRounds] = "강화탄이 둘을 더 꿰뚫는다",
            [IronCover] = "내구도 2배",
            [PowderCover] = "부서지거나 끝날 때 주변 2.5칸에 280% 폭발",
            [VitalSnipe] = "치명타 확률 +30",
            [FastSnipe] = "0.25초만 겨눈다",
            [BareFlash] = "맞은 적은 누구든 4초 동안 받는 피해 +15%",
            [ChainKeg] = "터지면서 작은 통 셋이 튀어 나가 35%씩 터진다",
            [TurretStance] = "서 있는 동안 받는 피해 -20%",
            [WarmBarrel] = "쏘는 동안 1초마다 공격 속도 +4%(최대 20%)",
            [GrowRicochet] = "튕길 때마다 피해 +20%",
            [BackRicochet] = "다음 적이 없으면 같은 적에게 되돌아온다(60%, 두 번까지)",
            [ToughSnare] = "묶는 시간 +1.5초",
            [DragSnare] = "주변 3칸 몬스터를 끌어와 함께 묶는다",
            [RustyTeeth] = "출혈 2배",
            [BigTrap] = "물리는 자리가 넓어진다",
            [HookShot] = "걸린 적을 맞히면 덫 주머니 +1(한 번 쏠 때 하나)",
            [HeavyNet] = "묶는 시간 +1초",
            [ThornNet] = "그물에 걸린 적이 피를 흘린다",
            [LongFence] = "울타리 길이 6.5칸",
            [PoisonFence] = "가시에 찔린 적이 중독된다",
            [BlastDecoy] = "사라질 때 주변 2.5칸이 터진다",
            [TrapDecoy] = "미끼 양옆에 올가미를 둘 놓는다",
            [DoubleSnare] = "올가미를 둘 남긴다",
            [ChainBlast] = "3칸 안의 내 덫도 함께 터진다",
            [TrapInstinct] = "쓰는 동안 덫이 두 배로 빨리 찬다",
            [MixedTraps] = "가운데 것이 곰덫이 된다",
            [TwinTurret] = "포탄 두 발을 나란히 쏜다(한 발 65%)",
            [LongTurret] = "11칸까지 쏘고 적 둘을 더 뚫는다",
            [SpotterShell] = "맞힌 적을 5초 동안 포탑이 먼저 쏘고 포탑 피해 +15%",
            [ClusterShell] = "터진 자리에서 작은 포탄 넷이 흩어져 45%씩",
            [TwinMortar] = "두 발을 이어 떨어뜨린다(한 발 65%)",
            [HeavyLanding] = "착지 피해 +60%, 맞은 적은 0.8초 기절",
            [QuickSetup] = "옮긴 뒤 4초 동안 반 더 빨리 쏜다",
            [WideScatter] = "130도를 쓸고 1칸 더 멀리 닿는다",
            [ChillScatter] = "맞은 적은 1.5초 느려진다",
            [CrackFocus] = "겨눈 적의 방어도 -25%(보스도)",
            [ChainFocus] = "쓰러지면 8칸 안 다음 적을 겨누고 2초 늘어난다",
            [BlastCrate] = "사라질 때 터져 2.5칸을 420%로 친다",
            [ShareCrate] = "3.5칸 안 동료와 나는 공격 속도 +12%",
            [ShockBunker] = "안의 적을 초당 80%로 지진다",
            [ScreenBunker] = "밖에서 쏜 적 투사체를 여덟 발까지 막는다",
            [Salvage] = "터진 포탑 스킬을 바로 다시 쓴다",
            [FreshBlast] = "남은 시간만큼 세다(최대 +60%)",
            [TightMission] = "1.8칸 안에 모여 떨어진다",
            [StrongAcid] = "방어도를 35% 녹인다",
            [StickyAcid] = "안의 적이 느려진다",
            [FirstSip] = "처음 들어서면 6%를 바로 채운다",
            [ChainReaction] = "닿은 내 장판도 저마다 터져 45%로 친다",
            [AcidVial] = "터진 자리에 작은 산 장판을 4초 남긴다",
            [ThickGuard] = "받는 피해 -16%, 보호막 60% 더 두껍다",
            [DoubleSpill] = "닿은 자리에도 그 앞에 던진 병의 장판을 남긴다",
            [Antidote] = "3초 동안 상태 이상에 걸리지 않는다",
            [SharedDose] = "그 동료 3칸 안의 동료도 절반을 받는다",
            [Boiling] = "장판이 30% 넓어진다",
            [GatherPools] = "장판을 모두 조준한 곳으로 모은다",
            [MixedVial] = "적에게는 산, 동료에게는 힘의 병 효과를 3초 준다",
        };

        internal static IEnumerable<string> AllTexts => Texts.Values;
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

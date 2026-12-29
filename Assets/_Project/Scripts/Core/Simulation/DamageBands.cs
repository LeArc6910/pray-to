using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // What one hit takes off a player (Docs/Difficulty.md, 2026-11-25, the owner's request: "적어도 한방에 체력이 20퍼센트
    // 이상 … 그 레벨대의 장비를 충분히 갖추면 5퍼센트 정도"). Every monster and boss belongs to a band, one for each tier of
    // gear (copper, iron, mithril, obsidian, void, stardust, orichalcum: Docs/LevelCap60.md), and armor is weighed against the band of what struck: a full common
    // set of the band's helmet, chest and boots takes a hit down to 1 / (1 + GearGuard), the set of the band below to
    // about twice that, no armor not at all. Armor counts as the square of its share of the band's, so a band's gear is
    // what keeps its monsters off and the gear of the band below gives way fast (the gate between bands).
    public static class DamageBands
    {
        public const int Bands = 7;
        // The band the rift's monsters are weighed in, whatever its tier (World.Rift.cs): the void, where it was made.
        public const int RiftBand = 5;

        // The rift levels whose stage-1 hits the hit table holds to the band's targets (HitTable, D5).
        public static readonly int[] RiftCheckedLevels = { 20, 30, 40, 50, 55 };
        public static readonly string[] TierNames = { "copper", "iron", "mithril", "obsidian", "void", "stardust", "orichalcum" };
        public static readonly string[] BandNames = { "구리", "철", "미스릴", "흑요석", "공허", "스타더스트", "오리하르콘" };

        // The armor of each tier's helmet, chest and boots, common, at the middle of their rolls rounded down (item_bases.csv): the
        // armor a band's monsters are weighed against. DifficultyTests checks these against the sheet.
        static readonly float[] BandArmor = { 13, 29, 59, 113, 207, 380, 571 };

        // Full band armor divides a hit by 1 + GearGuard (3.5): 20% bare is about 5% in the band's gear.
        public const float GearGuard = 2.5f;

        // The level a band's monsters are weighed at (Docs/Difficulty.md): where the band's fields and dungeons are met.
        // A boss is weighed at its own level + 1.
        static readonly int[] BandLevels = { 5, 13, 23, 32, 42, 54, 58 };

        // The maximum health of a character at the band's level in the band's full common set (sword, helmet, chest,
        // boots, ring, amulet at the middle of their rolls), no class: what a band's hits are made against. The rift
        // scales its monsters by it (World.Rift.cs). DifficultyTests checks these against the sheet.
        static readonly float[] BandHealth = { 125, 193, 278, 382, 525, 744, 925 };

        public static int Clamp(int band) => Math.Clamp(band, 1, Bands);

        // The band of a level: its tens, copper below 10 (a level 23 boss is a mithril boss), stardust
        // up to 54 and orichalcum from 55 (LC7, the wear level of its gear).
        public static int BandOfLevel(int level) => level >= OrichalcumLevel ? Bands : Math.Min(Bands - 1, Clamp(level / 10 + 1));

        public const int OrichalcumLevel = 55;

        // The first level of a band.
        public static int FirstLevelOf(int band) => Clamp(band) == Bands ? OrichalcumLevel : 10 * (Clamp(band) - 1);

        public static float ArmorOf(int band) => BandArmor[Clamp(band) - 1];

        public static int LevelOf(int band) => BandLevels[Clamp(band) - 1];

        public static float HealthOf(int band) => BandHealth[Clamp(band) - 1];

        // The band a monster of a biome belongs to when the sheet leaves it blank (monsters.csv band).
        public static int BandOf(Biome? biome) => biome switch
        {
            null or Biome.Cave => 1,
            Biome.Mushroom or Biome.Ice or Biome.Sand or Biome.Crystal => 2,
            Biome.Lake or Biome.Lava => 3,
            _ => 4,
        };

        // How armor holds against a kind of hit (Docs/ArmorCurve.md, 2026-11-26): what gets through is
        // floor + (1 - floor) / (1 + k × ratio^power), ratio the armor over the band's. k puts the band's own set (ratio 1)
        // at AtBand: every kind but a finishing blow lets 1 / (1 + GearGuard) through there as before, so the band's
        // numbers stay and only the gear around them moves. An ordinary monster's hit has no floor (armor can shut it out);
        // an elite's, a big body's and a boss's keep a floor and fall off steeper, so armor past the band's helps less and
        // armor short of it gives way faster. A finishing blow barely heeds armor: health is what lives through it.
        public readonly struct Curve
        {
            public Curve(float floor, float atBand, float power)
            {
                Floor = floor;
                AtBand = atBand;
                Power = power;
                K = (1 - floor) / (atBand - floor) - 1;
            }

            public float Floor { get; }
            public float AtBand { get; }
            public float Power { get; }
            public float K { get; }

            public float Share(float ratio) => Floor + (1 - Floor) / (1 + K * MathF.Pow(Math.Max(0, ratio), Power));
        }

        static readonly float BandShare = 1 / (1 + GearGuard);
        public static readonly Curve NormalCurve = new Curve(0, BandShare, 2);
        public static readonly Curve EliteCurve = new Curve(0.10f, BandShare, 3);
        public static readonly Curve HugeCurve = new Curve(0.14f, BandShare, 3);
        public static readonly Curve BossCurve = new Curve(0.18f, BandShare, 4);
        public static readonly Curve UltimateCurve = new Curve(0.60f, 0.75f, 2);

        // A finishing blow's raw damage: this many times the band's health (DamageBands.HealthOf).
        public const float UltimateHealth = 1.2f;

        public static Curve CurveOf(HitKind kind) => kind switch
        {
            HitKind.None or HitKind.Normal => NormalCurve,
            HitKind.Elite or HitKind.Large => EliteCurve,
            HitKind.Huge => HugeCurve,
            HitKind.Ultimate or HitKind.Doom => UltimateCurve,
            _ => BossCurve,
        };

        // The share of a hit of the band (and of the kind) that gets through this much armor.
        public static float Share(float armor, int band, HitKind kind = HitKind.Normal) =>
            CurveOf(kind).Share(Math.Max(0, armor) / ArmorOf(band));

        // A hit of the band through the armor: rounded, at least 1.
        public static int Taken(float damage, float armor, int band, HitKind kind = HitKind.Normal) =>
            Math.Max(1, (int)MathF.Round(damage * Share(armor, band, kind)));

        // An endgame boss's blow (from SparedLevel) made harder by the world's difficulty: the difficulty alone never turns
        // one a full bar outlasts on easy into one it does not (2026-12-22, EB1), so it stops at SparedShare of the health
        // and never under what the blow takes on easy.
        public const int SparedLevel = 45;
        public const float SparedShare = 0.95f;

        // Whose blows stop there: an endgame boss's in any world, every other boss's in a hard one (the owner's, 2026-12-22);
        // a normal world's stay as they were for those.
        public static bool Spares(int bossLevel, WorldDifficulty difficulty) => bossLevel >= SparedLevel || difficulty == WorldDifficulty.Hard;

        public static int Spared(int taken, int onEasy, float maxHealth) => Math.Min(taken, Math.Max(onEasy, (int)(maxHealth * SparedShare)));

        // The same, unrounded: what a burn or a pool's bite works from.
        public static float Through(float damage, float armor, int band, HitKind kind = HitKind.Normal) => damage * Share(armor, band, kind);

        // ---- What a hit is for (the targets of Docs/Difficulty.md) ----

        // The share of the health of a character of the band in the band's gear a hit of the kind should take: Aim, and
        // the range it may fall in; Bare: the least a character with no gear at all should lose to it (0: no floor).
        public readonly struct Target
        {
            public Target(float aim, float low, float high, float bare = 0)
            {
                Aim = aim;
                Low = low;
                High = high;
                Bare = bare;
            }

            public float Aim { get; }
            public float Low { get; }
            public float High { get; }
            public float Bare { get; }
        }

        public static Target TargetOf(HitKind kind) => kind switch
        {
            HitKind.Normal => new Target(0.06f, 0.05f, 0.075f, 0.20f),
            HitKind.Elite => new Target(0.10f, 0.085f, 0.125f, 0.35f),
            HitKind.Large => new Target(0.10f, 0.085f, 0.125f, 0.35f),
            HitKind.Huge => new Target(0.16f, 0.14f, 0.20f, 0.50f),
            HitKind.Quick => new Target(0.40f, 0.35f, 0.45f),
            HitKind.Slow => new Target(0.55f, 0.45f, 0.65f),
            HitKind.Heavy => new Target(0.78f, 0.70f, 0.90f),
            HitKind.Ultimate => new Target(0.90f, 0.86f, 0.95f),
            // Finisher review B (2026-11-29): a finisher easy to get out of hurts past a full bar (the black knight's judgement).
            HitKind.Doom => new Target(1.30f, 1.22f, 1.38f),
            HitKind.Barrage => new Target(0.12f, 0.09f, 0.16f),
            HitKind.Combo => new Target(0.25f, 0.20f, 0.30f),
            HitKind.FollowUp => new Target(0.18f, 0.14f, 0.24f),
            HitKind.Share => new Target(0.70f, 0.60f, 0.80f),
            HitKind.Roar => new Target(0.35f, 0.25f, 0.45f),
            _ => new Target(0, 0, 1),
        };

        // The gate: the gear of the band below takes this many times the band's gear's share of the health, at least.
        public const float GateLow = 2;
        public const float GateHigh = 3.2f;
        // A single attack of a monster against what its kind's usual hit is meant to be: its big blows may hurt more,
        // up to this many times the aim.
        public const float BigBlowCap = 2.5f;

        // A boss's attack by what it is (Docs/Difficulty.md 보스): a strongly warned one is its finishing blow; a volley's
        // shot, a dash of a run of dashes, an attack that only follows another and a shared circle have their own; the rest
        // by how long they warn.
        public static HitKind KindOf(BossAttack attack)
        {
            // EB10: putting out a lamp is no blow.
            if (attack.Shape == AttackShape.Summon || attack.Shape == AttackShape.Snuff || attack.Damage <= 0) return HitKind.None;
            // The noto counter answers a blow struck when it said not to: a finisher's share (2026-11-28, R1b).
            if (attack.Warning == AttackWarning.Strong && attack.Doom) return HitKind.Doom;
            if (attack.Warning == AttackWarning.Strong || attack.Shape == AttackShape.Counter) return HitKind.Ultimate;
            if (attack.Shape == AttackShape.Burst || attack.Shape == AttackShape.Spiral || attack.Shape == AttackShape.Orbit
                || attack.Shape == AttackShape.Feathers || attack.Shape == AttackShape.Guard && attack.Beats.Count == 0) return HitKind.Barrage;
            // Folded wings with beats of their own (EB10 rework): blows on the floor, however long they are held.
            if (attack.Shape == AttackShape.Guard) return HitKind.Quick;
            if (attack.Shape == AttackShape.Share) return HitKind.Share;
            // A chasing mound is marked only for the moment it stops (World.MoundStop, R3): a quick one.
            if (attack.Chases) return HitKind.Quick;
            if ((attack.Shape == AttackShape.Charge || attack.Shape == AttackShape.Pass) && attack.Count >= 2) return HitKind.Combo;
            // Walls that come one after another (R4a, Morg's ranks): each a share, as a run of dashes.
            if (attack.Shape == AttackShape.Wave && attack.Count >= 2) return HitKind.Combo;
            // A line that keeps turning may touch more than once (N4).
            if (attack.Shape == AttackShape.Sweep) return HitKind.Combo;
            // One's own walk coming back (EB5): long seen, but each step falls quick upon the last.
            if (attack.Shape == AttackShape.Steps) return HitKind.Quick;
            // EB10: the dash along the stuck feathers is a blow of its own, with its own warning.
            if (attack.Weight == 0 && attack.Shape != AttackShape.Charge) return HitKind.FollowUp;
            // The plague's heaps (N3) warn the whole time they are hunted, longer than their first mark: a heavy one.
            if (attack.Shape == AttackShape.Swarm) return HitKind.Heavy;
            return attack.Telegraph >= HeavyTelegraph ? HitKind.Heavy : attack.Telegraph >= SlowTelegraph ? HitKind.Slow : HitKind.Quick;
        }

        // A boss's attack warned this long or longer is a slow one, and this long a heavy one.
        public const float SlowTelegraph = 1.2f;
        public const float HeavyTelegraph = 1.4f;

        // A monster's kind of hit by its body: XL a mid-boss, L a big one, the rest ordinary.
        public static HitKind KindOf(MonsterDefinition monster) =>
            monster.Size == MonsterSize.XL ? HitKind.Huge : monster.Size == MonsterSize.L ? HitKind.Large : HitKind.Normal;

        // Whether a monster's attack hurts (not a blink, a call, a mend or a rally).
        public static bool Hurts(MonsterAttack attack) =>
            attack.Damage > 0 && attack.Shape != MonsterAttackShape.Mend && attack.Shape != MonsterAttackShape.Empower
            && attack.Shape != MonsterAttackShape.Summon && attack.Shape != MonsterAttackShape.Blink;

        // A monster's usual hit, in percent of its damage: its hurting attacks by how often it picks them (an old-way
        // fighter's one blow is 100).
        public static float UsualPercent(MonsterDefinition monster)
        {
            var hurting = monster.Attacks.Where(Hurts).ToList();
            if (hurting.Count == 0) return 100;
            float weights = hurting.Sum(a => Math.Max(1, a.Weight));
            return hurting.Sum(a => a.Damage * (float)Math.Max(1, a.Weight)) / weights;
        }
    }

    public enum HitKind : byte
    {
        None,
        // A field monster's usual hit (XS~M).
        Normal,
        // A field elite's (a leader's or a champion's) usual hit.
        Elite,
        // An L body's.
        Large,
        // An XL body's: a mid-boss, a dungeon's master.
        Huge,
        // A boss's attack warned less than DamageBands.SlowTelegraph.
        Quick,
        // A boss's attack warned DamageBands.SlowTelegraph up to DamageBands.HeavyTelegraph.
        Slow,
        // A boss's attack warned DamageBands.HeavyTelegraph or longer: the big slow blows.
        Heavy,
        // A boss's strongly warned blow (boss_attacks.csv warn strong): its finishing blow, nearly all of the health.
        Ultimate,
        // One shot of a boss's volley or spiral.
        Barrage,
        // One dash of a boss's run of dashes (a charge of count 2 and more): the later ones warn half as long.
        Combo,
        // An attack that only follows another (weight 0): the second blow a roll cannot also pass.
        FollowUp,
        // A shared circle, taken alone.
        Share,
        // The blast of a boss's roar at a new phase.
        Roar,
        // A finisher warned as doom (boss_attacks.csv warn doom): plain to read and to get out of, so it kills a full bar
        // of the band's own gear (about 130%).
        Doom,
    }

    // The table of what every hit takes (DevTools/CoreSandbox --hits, DifficultyTests): for every monster's usual hit
    // and attacks, its elites', every boss attack and roar, and a rift's monsters, the share of the health of a character
    // of the band (DamageBands.LevelOf, a boss's level + 1) with no gear, with the band below's full set and with the
    // band's own.
    public sealed class HitRow
    {
        public int Band { get; internal set; }
        public string Group { get; internal set; }
        public string Who { get; internal set; }
        public string What { get; internal set; }
        public HitKind Kind { get; internal set; }
        // Checked against the kind's target; the rest are shown and only kept under DamageBands.BigBlowCap.
        public bool Checked { get; internal set; }
        public float Raw { get; internal set; }
        public int Level { get; internal set; }
        public float Bare { get; internal set; }
        // NaN in the first band (no gear below).
        public float Below { get; internal set; }
        public float Geared { get; internal set; }
        // The band above's full set (NaN in the last band), and the band's set with health put in (HitTable.TankHealth).
        public float Above { get; internal set; }
        public float Tank { get; internal set; }
        // The band's better gear (Docs/Gear.md, HitTable.WearingBetter): a hunting set, that with the elites' uniques in,
        // and that with the boss pieces worn in the band (NaN where the band has none). Stats only, not effects.
        public float Crafted { get; internal set; }
        public float Elite { get; internal set; }
        public float BossGear { get; internal set; }

        public DamageBands.Target Target => DamageBands.TargetOf(Kind);
        public float Gate => float.IsNaN(Below) ? float.NaN : Below / Geared;
        // A finishing blow's gate is death: a band behind, it kills a full bar outright.
        public bool GateMet => float.IsNaN(Gate) || (Kind == HitKind.Ultimate || Kind == HitKind.Doom ? Below >= 1 : Gate >= DamageBands.GateLow && Gate <= DamageBands.GateHigh);

        // Whether the row meets its target: in range, over the bare floor, and the gate where there is one.
        public bool Meets =>
            Checked
                ? Geared >= Target.Low - 0.0005f && Geared <= Target.High + 0.0005f && Bare >= Target.Bare - 0.0005f
                    && GateMet
                : Geared <= Target.Aim * DamageBands.BigBlowCap;
    }

    public static class HitTable
    {
        // The tank column: the band's set and this much of its health again (copper 125 → 200).
        public const float TankHealth = 0.6f;

        // A field elite's hits (World.Elites.cs): a leader's, a big (L) leader's, a champion's.
        // damage: how many times its sheet's damage every blow deals, a world difficulty's (DifficultyLevel.Damage, CoreSandbox
        // --hits --difficulty); the targets stay the easy game's.
        // difficulty: whose rule of the bosses' cap holds (DamageBands.Spares).
        public static IReadOnlyList<HitRow> Build(LootData loot, MonsterData monsters, BossData bosses, float damage = 1f, WorldDifficulty difficulty = WorldDifficulty.Easy)
        {
            var rows = new List<HitRow>();
            const int Bands = DamageBands.Bands;
            var players = new Dictionary<(int Level, int Gear), PlayerStats>();
            var tanks = new Dictionary<(int Level, int Gear), PlayerStats>();
            // The band's set with health put in: as much health again as TankHealth of the set's (a tank's build).
            PlayerStats Tank(int level, int gear)
            {
                if (tanks.TryGetValue((level, gear), out var known)) return known;
                int extra = (int)MathF.Round(Player(level, gear).MaxHealth * TankHealth);
                return tanks[(level, gear)] = PlayerStats.From(Wearing(loot, gear), level: level,
                    blessing: new[] { new Modifier(StatType.MaxHealth, ModifierKind.Flat, extra) });
            }
            var better = new Dictionary<(int Level, int Band, int Step), PlayerStats>();
            PlayerStats Better(int level, int band, int step)
            {
                if (better.TryGetValue((level, band, step), out var known)) return known;
                var worn = WearingBetter(loot, band, step);
                return better[(level, band, step)] = worn == null ? null : PlayerStats.From(worn, level: level);
            }
            float Share(PlayerStats stats, float raw, int band, HitKind kind, bool spares)
            {
                if (stats == null) return float.NaN;
                int taken = DamageBands.Taken(raw, stats.Armor, band, kind);
                if (spares) taken = DamageBands.Spared(taken, DamageBands.Taken(raw / damage, stats.Armor, band, kind), stats.MaxHealth);
                return taken / stats.MaxHealth;
            }
            PlayerStats Player(int level, int gear)
            {
                if (players.TryGetValue((level, gear), out var known)) return known;
                return players[(level, gear)] = PlayerStats.From(Wearing(loot, gear), level: level);
            }

            void Add(int band, int level, string group, string who, string what, HitKind kind, bool check, float raw, bool spares = false)
            {
                raw *= damage;
                var bare = Player(level, 0);
                var below = band > 1 ? Player(level, band - 1) : null;
                var geared = Player(level, band);
                var above = band < Bands ? Player(level, band + 1) : null;
                var tank = Tank(level, band);
                rows.Add(new HitRow
                {
                    Band = band,
                    Group = group,
                    Who = who,
                    What = what,
                    Kind = kind,
                    Checked = check,
                    Raw = raw,
                    Level = level,
                    Bare = Share(bare, raw, band, kind, spares),
                    Below = Share(below, raw, band, kind, spares),
                    Geared = Share(geared, raw, band, kind, spares),
                    Above = Share(above, raw, band, kind, spares),
                    Tank = Share(tank, raw, band, kind, spares),
                    Crafted = Share(Better(level, band, 1), raw, band, kind, spares),
                    Elite = Share(Better(level, band, 2), raw, band, kind, spares),
                    BossGear = Share(Better(level, band, 3), raw, band, kind, spares),
                });
            }

            foreach (var monster in monsters.Monsters.OrderBy(m => m.Band).ThenBy(m => m.Size).ThenBy(m => m.Id))
            {
                int band = monster.Band;
                int level = DamageBands.LevelOf(band);
                var kind = DamageBands.KindOf(monster);
                float usual = DamageBands.UsualPercent(monster) / 100f;
                Add(band, level, "몬스터", monster.Name, "보통 한 방", kind, true, monster.Damage * usual);
                foreach (var attack in monster.Attacks.Where(DamageBands.Hurts))
                    Add(band, level, "몬스터", monster.Name, attack.Name, kind, false, monster.Damage * attack.Damage / 100f);

                // As a field elite: a leader (XL ones lead as they are) and a champion (never L or XL).
                if (monster.Size == MonsterSize.XL) continue;
                float lead = monster.Big ? World.BigLeaderPower : World.LeaderPower;
                Add(band, level, "정예", monster.Name + " 우두머리", "보통 한 방", monster.Big ? HitKind.Large : HitKind.Elite, true,
                    monster.Damage * usual * lead);
                var big = World.BigAttackOf(monster);
                if (big != null)
                    Add(band, level, "정예", monster.Name + " 우두머리", big.Name + "(큰 공격)", monster.Big ? HitKind.Large : HitKind.Elite, false,
                        monster.Damage * big.Damage / 100f * lead * World.BigHitShare);
                if (!monster.Big)
                    Add(band, level, "정예", monster.Name + " 챔피언", "보통 한 방", HitKind.Elite, true, monster.Damage * usual * World.ChampionPower);
            }

            foreach (var boss in bosses.Bosses.OrderBy(b => b.Level))
            {
                int band = DamageBands.BandOfLevel(boss.Level);
                int level = boss.Level + 1;
                bool spares = DamageBands.Spares(boss.Level, difficulty);
                foreach (var attack in boss.Attacks)
                {
                    // What the second of a pair lays with the first (EB1) is on the first's row.
                    if (boss.IsSecond && attack.Joint) continue;
                    var kind = DamageBands.KindOf(attack);
                    if (kind == HitKind.None) continue;
                    Add(band, level, "보스", boss.Name, attack.Name, kind, true, attack.Damage, spares);
                }
                if (boss.RoarDamage > 0) Add(band, level, "보스", boss.Name, "포효", HitKind.Roar, true, boss.RoarDamage, spares);
            }

            // A rift defense's monsters at stage 1 of each level, in its band (World.RiftDefense.cs). Held to the band's targets
            // at the levels in RiftCheckedLevels (D5, 40 in D6): a band's first rift, where the field's first zone is held too.
            // The second rift of a band hits a zone step harder, as the field's deeper zone does; at 10 four kinds sit a tenth
            // of a point over; 60 is the last rift, orichalcum's second (Docs/RiftDefense.md 12절, LC7).
            foreach (var (riftLevel, _) in World.RiftLevels)
                foreach (var monster in World.RiftDefenseKinds(monsters.Monsters, riftLevel))
                    Add(DamageBands.BandOfLevel(riftLevel), riftLevel, "균열", monster.Name, $"Lv {riftLevel} 1단계 보통 한 방", DamageBands.KindOf(monster),
                        DamageBands.RiftCheckedLevels.Contains(riftLevel),
                        monster.Damage * DamageBands.UsualPercent(monster) / 100f * World.RiftDefensePower(riftLevel, 1, monster));
            return rows;
        }

        static Item Middle(ItemBase itemBase) => new Item(itemBase, itemBase.Level, itemBase.IsLegendary ? Rarity.Legendary : Rarity.Common,
            itemBase.Implicits.Select(r => new Modifier(r.Stat, r.Kind, (r.Min + r.Max) / 2, r.Tags)).ToList(), Array.Empty<ItemAffix>(), 0);

        static int BandOfGear(ItemBase itemBase) => DamageBands.BandOfLevel(itemBase.Level);

        static float Guard(ItemBase itemBase) => itemBase.Implicits.Where(m => m.Kind == ModifierKind.Flat && m.Tags == SkillTag.None)
            .Sum(m => m.Stat == StatType.Armor ? 2 * (m.Min + m.Max) : m.Stat == StatType.MaxHealth ? m.Min + m.Max : 0);

        // The band's better gear at the middle of its rolls (Docs/Gear.md): step 1 its sturdiest hunting set (six pieces
        // and the set's bonuses), step 2 that with the band's elite uniques where they guard more, step 3 that with the
        // boss pieces worn in the band (the bosses of the band below) where they guard more. Null where there is none.
        public static Equipment WearingBetter(LootData loot, int band, int step)
        {
            var set = loot.Sets.Where(s => loot.Bases.Any(b => b.Set == s && !b.IsLegendary && BandOfGear(b) == band))
                .OrderByDescending(s => loot.Bases.Where(b => b.Set == s).Sum(Guard)).FirstOrDefault();
            if (set == null) return null;
            var equipment = new Equipment();
            foreach (var piece in loot.Bases.Where(b => b.Set == set)) equipment.Equip(Middle(piece));
            var swaps = new List<ItemBase>();
            if (step >= 2) swaps.AddRange(loot.Bases.Where(b => b.IsEliteUnique && BandOfGear(b) == band));
            if (step >= 3)
            {
                var boss = loot.Bases.Where(b => b.IsLegendary && !b.IsEliteUnique && b.Legendary != World.RiftLegendaries && b.Legendary != World.RiftStarLegendaries && BandOfGear(b) == band).ToList();
                if (boss.Count == 0) return null;
                swaps.AddRange(boss);
            }
            foreach (var swap in swaps.OrderBy(Guard))
            {
                if (swap.Slot == ItemSlot.Weapon || Guard(swap) <= Guard(equipment[swap.Slot].Base)) continue;
                equipment.Equip(Middle(swap));
            }
            return equipment;
        }

        // The band's full common set at the middle of its rolls, rounded down (sword, helmet, chest, boots, ring, amulet); 0 for none.
        public static Equipment Wearing(LootData loot, int band)
        {
            var equipment = new Equipment();
            if (band <= 0) return equipment;
            string tier = DamageBands.TierNames[DamageBands.Clamp(band) - 1];
            foreach (string slot in new[] { "sword", "helmet", "armor", "boots", "ring", "amulet" })
            {
                var itemBase = loot.FindBase($"{tier}_{slot}");
                var implicits = itemBase.Implicits.Select(r => new Modifier(r.Stat, r.Kind, (r.Min + r.Max) / 2, r.Tags)).ToList();
                equipment.Equip(new Item(itemBase, itemBase.Level, Rarity.Common, implicits, Array.Empty<ItemAffix>(), 0));
            }
            return equipment;
        }
    }
}

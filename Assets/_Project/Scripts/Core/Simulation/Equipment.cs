using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public sealed class Equipment
    {
        readonly Item[] _slots = new Item[Enum.GetValues(typeof(ItemSlot)).Length];

        // The weapon slot is the one in hand; Spare is the second weapon, carried and swapped to (Docs/Weapons.md,
        // 무기 두 벌).
        public Item this[ItemSlot slot] => _slots[(int)slot];

        public Item Spare { get; private set; }

        // Everything worn, the spare weapon last.
        public IEnumerable<Item> Items => Spare == null ? _slots.Where(item => item != null) : _slots.Where(item => item != null).Append(Spare);

        public Item Unequip(ItemSlot slot)
        {
            var item = _slots[(int)slot];
            _slots[(int)slot] = null;
            return item;
        }

        // Returns whatever the slot held before, or null.
        public Item Equip(Item item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            int slot = (int)item.Base.Slot;
            var previous = _slots[slot];
            _slots[slot] = item;
            return previous;
        }

        // A weapon into the spare slot; returns the one there before, or null.
        public Item EquipSpare(Item item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (item.Base.Slot != ItemSlot.Weapon) throw new ArgumentException("Only a weapon goes in the spare slot.", nameof(item));
            var previous = Spare;
            Spare = item;
            return previous;
        }

        public Item UnequipSpare()
        {
            var item = Spare;
            Spare = null;
            return item;
        }

        // The weapon in hand and the spare change places (either may be empty).
        public void SwapWeapons()
        {
            var held = _slots[(int)ItemSlot.Weapon];
            _slots[(int)ItemSlot.Weapon] = Spare;
            Spare = held;
        }
    }

    // The numbers combat uses, worked out from the gear, the chosen classes' passives and the buffs running, once
    // whenever any of them changes.
    public sealed class PlayerStats
    {
        public const float BaseHealth = 100;
        public const float BaseMoveSpeed = 5;
        public const float BaseAttacksPerSecond = 2;
        public const float BaseCritChance = 5;
        public const float BaseCritDamage = 150;
        // Skills cost mana (SkillDefinition.Mana); it comes back by itself, so much a second.
        public const float BaseMana = 100;
        public const float BaseManaRegen = 5;

        // What a class skill draws on when no weapon of its class's branch is worn (Docs/Weapons.md): the stronger
        // weapon's numbers, this share of its damage.
        public const float OffBranchShare = 0.8f;

        readonly StatSheet _sheet;
        readonly bool _armed;
        // 1, or OffBranchShare for the numbers a skill without its branch's weapon takes.
        readonly float _share;
        // What the weapon in hand itself hits for (its base's flat damage and the upgrade's part of it).
        readonly double _weaponHit;
        PlayerStats _weaker;

        // What the basic attack strikes as before the weapon's enchant.
        readonly SkillTag _plain;

        PlayerStats(StatSheet sheet, WeaponKind kind, SkillTag weaponTags, SkillTag grantedTags, SkillTag enchant, bool armed, double weaponHit, GearEffects effects,
            float share = 1)
        {
            Effects = effects;
            _weaponHit = weaponHit;
            _sheet = sheet;
            _armed = armed;
            _share = share;
            Kind = kind ?? WeaponKind.Fists;
            Attack = Kind.Attack;
            GrantedTags = grantedTags;
            Enchant = enchant;
            _plain = weaponTags | grantedTags;
            AttackTags = WithEnchant(_plain);
            MaxHealth = (float)sheet.Get(StatType.MaxHealth, BaseHealth) * (1 + effects.HealthMore / 100f);
            HealthRegen = (float)sheet.Get(StatType.HealthRegen);
            MaxMana = Math.Max(1, (float)sheet.Get(StatType.MaxMana, BaseMana));
            ManaRegen = Math.Max(0, (float)sheet.Get(StatType.ManaRegen, BaseManaRegen));
            Armor = (float)sheet.Get(StatType.Armor) * (1 + effects.ArmorMore / 100f);
            MoveSpeed = (float)sheet.Get(StatType.MoveSpeed, BaseMoveSpeed) * (1 + effects.MoveSpeed / 100f);
            float basic = Kind.BasicPercent / 100f;
            Damage = DamageFor(AttackTags) * basic;
            AttacksPerSecond = (float)sheet.Get(StatType.AttackSpeed, BaseAttacksPerSecond * Kind.Speed, _plain) * (1 + effects.AttackSpeed / 100f);
            CritChance = CritChanceFor(AttackTags);
            CritDamage = CritDamageFor(AttackTags);
            // The sheets write item rarity as "+N%", an increase, so it is worked out on a base of 100 and given
            // back as the bonus over that: two +50% affixes make +100%.
            ItemRarity = (float)sheet.Get(StatType.ItemRarity, 100) - 100;
            MiningSpeed = (float)sheet.Get(StatType.MiningSpeed, 100) - 100;
            FireAdded = Added(StatType.FireDamage, SkillTag.Fire);
            ColdAdded = Added(StatType.ColdDamage, SkillTag.Cold);
            LightningAdded = Added(StatType.LightningDamage, SkillTag.Lightning);
            PoisonAdded = Added(StatType.PoisonDamage, SkillTag.Poison);
            DarkAdded = Added(StatType.DarkDamage, SkillTag.Dark);
            HolyAdded = Added(StatType.HolyDamage, SkillTag.Holy);

            foreach (var element in World.ElementOrder)
                _resists[element] = Math.Clamp((int)Math.Round(sheet.Get(StatType.Resistance, 0, element)), 0, ResistCap);

            // The flat damage of the element, grown by whatever grows the basic attack and that element's attacks.
            float Added(StatType stat, SkillTag element)
            {
                double flat = sheet.Get(stat, 0, _plain | element);
                return flat <= 0 ? 0 : (float)(flat * sheet.Scale(StatType.Damage, _plain | element)) * share * basic;
            }
        }

        // The elemental damage each basic attack adds (StatType.FireDamage and the others), before a crit.
        public float FireAdded { get; }
        public float ColdAdded { get; }
        public float LightningAdded { get; }
        public float PoisonAdded { get; }
        public float DarkAdded { get; }
        public float HolyAdded { get; }

        public float AddedFor(SkillTag element) => element switch
        {
            SkillTag.Fire => FireAdded,
            SkillTag.Cold => ColdAdded,
            SkillTag.Lightning => LightningAdded,
            SkillTag.Poison => PoisonAdded,
            SkillTag.Dark => DarkAdded,
            SkillTag.Holy => HolyAdded,
            _ => 0,
        };

        // The weapon in hand's kind (fists when empty) and what its basic attack does.
        public WeaponKind Kind { get; }
        public BasicAttack Attack { get; internal set; }
        // The numbers as though the spare weapon were in hand (null without one): a skill of the spare's branch draws
        // on these (ForSkill).
        public PlayerStats Spare { get; private set; }
        // Tags of the basic attack: the weapon's, or melee when bare-handed, plus whatever buffs grant.
        public SkillTag AttackTags { get; internal set; }
        // The element a smith put on the weapon in hand (Item.Enchant), or None.
        public SkillTag Enchant { get; }
        // A blow with no element of its own strikes as the weapon's enchant (Docs/ElementRework.md 4.4).
        internal SkillTag WithEnchant(SkillTag tags) =>
            Enchant == SkillTag.None || World.ElementsOf(tags) != SkillTag.None ? tags : tags | Enchant | SkillTag.Enchanted;
        // The basic attack's tags with more on them (a hot round's fire), which an enchant gives way to.
        internal SkillTag AttackTagsWith(SkillTag more) =>
            World.ElementsOf(more) == SkillTag.None ? AttackTags | more : _plain | more;
        // Tags buffs add to every attack and skill.
        public SkillTag GrantedTags { get; }
        // What the worn gear and its sets do besides their stats (Docs/Gear.md).
        public GearEffects Effects { get; }
        // What the core in the weapon in hand does on its basic hits, beside the weapon's own trait, or null.
        public GearEffect? CoreTrait { get; private set; }
        public float MaxHealth { get; }
        // Per second.
        public float HealthRegen { get; }
        public float MaxMana { get; }
        // Mana a second.
        public float ManaRegen { get; }
        public float Armor { get; }
        // Tiles per second.
        public float MoveSpeed { get; }
        // Of the basic attack. Fists hit for 1 before any gear.
        public float Damage { get; }
        public float AttacksPerSecond { get; }
        // Over a whole while, a gun's loading counted (WeaponKind.Pace), and the seconds that loading takes: attack speed from
        // gear shortens it as it does the time between shots.
        public float AverageAttacksPerSecond => AttacksPerSecond * Kind.Pace / Kind.Speed;
        public float ReloadSeconds => Kind.Reload * BaseAttacksPerSecond * Kind.Speed / Math.Max(0.1f, AttacksPerSecond);
        // Percent.
        public float CritChance { get; }
        // Percent of normal damage a critical hit deals.
        public float CritDamage { get; }
        // Percent bonus to the odds of better drops from what this player kills.
        public float ItemRarity { get; }
        // Percent more wall each hit digs away, written like item rarity.
        public float MiningSpeed { get; }

        // The tags a skill hits with: its own, whatever buffs grant and more (its supports', a branch's), and the weapon's
        // enchant when none of those is an element. Summons and turrets strike with their own hands, so not with it.
        public SkillTag ContextFor(SkillDefinition skill, SkillTag more = SkillTag.None)
        {
            var tags = skill.Tags | GrantedTags | more;
            return TakesEnchant(skill) ? WithEnchant(tags) : tags;
        }

        public static bool TakesEnchant(SkillDefinition skill) =>
            (skill.Tags & SkillTag.Summon) == 0 && skill.Kind != SkillKind.Summon && !World.IsTurretRule(skill.Rule);

        // Damage, crit chance and crit damage for an attack or skill with these tags. What gear and growth give an element
        // is for attacks that are of it by themselves: an element lent by the enchant only says what resists the blow, or
        // one prefix of fire damage would make the fire enchant a tenth to a third more damage for nothing
        // (Docs/ElementRework.md 4.4, measured in Docs/BalanceCheck.md 19).
        public float DamageFor(SkillTag context) => (float)_sheet.Get(StatType.Damage, _armed ? 0 : 1, World.OwnElements(context)) * _share;

        // What a class's skill with these tags takes its percent of (Docs/Weapons.md, 스킬이 힘을 받는 규칙): as
        // DamageFor, but the weapon's own hit counts by the second, times its kind's pace. Quick light weapons and slow
        // heavy ones then give skills the same. Affixes and runes count as they are, and attack speed from gear does not.
        public float SkillDamageFor(SkillTag context) =>
            (float)_sheet.Get(StatType.Damage, (_armed ? 0 : 1) + _weaponHit * (Kind.Pace - 1), World.OwnElements(context)) * _share;

        // The numbers a class's skill draws on (Docs/Weapons.md, 스킬이 힘을 받는 규칙): the worn weapon of the class's
        // branch (ClassDefinition.Weapon), the one in hand first; with neither, the stronger of the two at
        // OffBranchShare. A skill of no class, or a class of no branch, takes the weapon in hand.
        public PlayerStats ForSkill(SkillDefinition skill) => ForBranch(skill?.Class?.Weapon ?? SkillTag.None, skill == null ? SkillTag.None : ContextFor(skill));

        public PlayerStats ForBranch(SkillTag branch, SkillTag context = SkillTag.None)
        {
            if (branch == SkillTag.None || Kind.Branch == branch) return this;
            if (Spare != null && Spare.Kind.Branch == branch) return Spare;
            var stronger = Spare != null && Spare.SkillDamageFor(context) > SkillDamageFor(context) ? Spare : this;
            return stronger._weaker ??= new PlayerStats(stronger._sheet, stronger.Kind, stronger._plain & ~stronger.GrantedTags, stronger.GrantedTags,
                stronger.Enchant, stronger._armed, stronger._weaponHit, stronger.Effects, OffBranchShare);
        }

        // Whether a class of this branch has a weapon of it worn (else its skills draw at OffBranchShare).
        public bool Wields(SkillTag branch) => branch == SkillTag.None || Kind.Branch == branch || Spare?.Kind.Branch == branch;

        public float CritChanceFor(SkillTag context) => (float)_sheet.Get(StatType.CritChance, BaseCritChance, World.OwnElements(context));

        public float CritDamageFor(SkillTag context) => (float)_sheet.Get(StatType.CritDamage, BaseCritDamage, World.OwnElements(context)) + Effects.CritMore;

        // What the passive tree and gear add to a skill with these tags: ranks over the ones learned, percent faster
        // cooldowns and percent longer buffs and spirits (SkillRules).
        public int SkillRankFor(SkillTag tags) => (int)Math.Round(_sheet.Get(StatType.SkillRank, 0, tags));

        public float CooldownRecoveryFor(SkillTag tags) => Math.Max(0, (float)_sheet.Get(StatType.CooldownRecovery, 100, tags) - 100);

        public float SkillDurationFor(SkillTag tags) => Math.Max(0, (float)_sheet.Get(StatType.SkillDuration, 100, tags) - 100);

        public static PlayerStats From(
            Equipment equipment,
            IEnumerable<ClassDefinition> classes = null,
            IEnumerable<SkillDefinition> buffs = null,
            ConsumableDefinition food = null,
            int level = 1,
            IEnumerable<PassiveNode> passives = null,
            IEnumerable<Modifier> pet = null,
            IEnumerable<Modifier> blessing = null,
            ConsumableDefinition tonic = null)
        {
            var common = new List<Modifier>();
            if (pet != null) common.AddRange(pet);
            // A shrine's blessing (World.Pois.cs).
            if (blessing != null) common.AddRange(blessing);
            var effects = new List<GearEffect>();
            // A passive point's effects (keystones, Docs/ClassW0.md P1) go with the gear's.
            foreach (var point in passives ?? Enumerable.Empty<PassiveNode>())
            {
                common.AddRange(point.Modifiers);
                effects.AddRange(point.Effects);
            }
            var picked = (classes ?? Enumerable.Empty<ClassDefinition>()).ToList();
            if (level > 1)
            {
                common.Add(new Modifier(StatType.MaxHealth, ModifierKind.Flat, Leveling.HealthAt(level)));
                common.Add(new Modifier(StatType.Damage, ModifierKind.More, Leveling.DamageAt(level, picked)));
            }
            var held = equipment[ItemSlot.Weapon];
            var spare = equipment.Spare;
            foreach (var item in equipment.Items)
            {
                effects.AddRange(item.Base.Effects);
                if (item == held || item == spare) continue;
                // A shield gives nothing of an attack's, as when it was the spare weapon: one from then may carry such affixes.
                common.AddRange(item.Base.Slot == ItemSlot.Shield ? item.Modifiers().Where(m => !IsAttackStat(m.Stat)) : item.Modifiers());
                // A piece made for one class gives that class more (class, class_bonus).
                if (item.Base.ClassBonus.Count > 0 && picked.Any(c => ItemText.IsFor(item.Base.ClassId, c.Id))) common.AddRange(item.Base.ClassBonus);
            }
            // Sets: what so many pieces worn together give, and the more a set's class gets. Both weapons count.
            foreach (var worn in equipment.Items.Where(i => i.Base.Set != null).GroupBy(i => i.Base.Set))
            {
                foreach (var bonus in worn.Key.ActiveBonuses(worn.Count()))
                {
                    common.AddRange(bonus.Modifiers);
                    effects.AddRange(bonus.Effects);
                    if (bonus.ClassBonus.Count > 0 && picked.Any(c => ItemText.IsFor(bonus.ClassId, c.Id))) common.AddRange(bonus.ClassBonus);
                }
            }
            if (food != null) common.AddRange(food.Buff);
            // A resistance potion goes on beside the food (Docs/ElementRework.md 4.1).
            if (tonic != null) common.AddRange(tonic.Buff);
            float share = ClassRules.PassiveShare(picked.Count);
            foreach (var chosen in picked)
            {
                common.AddRange(share >= 1 ? chosen.Passive
                    : chosen.Passive.Select(m => new Modifier(m.Stat, m.Kind, (int)Math.Round(m.Value * share), m.Tags)));
            }
            var granted = SkillTag.None;
            foreach (var buff in buffs ?? Enumerable.Empty<SkillDefinition>())
            {
                common.AddRange(buff.Modifiers);
                granted |= buff.Grants;
            }
            var stats = Make(held, spare);
            if (spare != null) stats.Spare = Make(spare, held);
            return stats;

            // The numbers with one weapon in hand: all of its stats, and of the other's only those that are not its
            // attack's (Docs/Weapons.md, 무기 두 벌).
            PlayerStats Make(Item hand, Item other)
            {
                var sheet = new StatSheet();
                sheet.Add(common);
                sheet.Add(WeaponStats(hand, attack: true));
                sheet.Add(WeaponStats(other, attack: false));
                // The cores that work with this weapon in hand (GearCores.Of): one of each kind of piece.
                var cores = GearCores.Of(equipment, hand).Where(c => c.State == CoreState.On).SelectMany(c => c.Effects).ToList();
                var all = effects.Concat(cores).ToList();
                return new PlayerStats(sheet, hand?.Base.Kind ?? WeaponKind.Fists, hand?.Base.Tags ?? SkillTag.Melee, granted, hand?.Enchant ?? SkillTag.None, hand != null, WeaponHit(hand),
                    all.Count > 0 ? new GearEffects(all) : GearEffects.None)
                {
                    CoreTrait = cores.Where(e => e.IsTrait).Select(e => (GearEffect?)e).FirstOrDefault(),
                };
            }

            static double WeaponHit(Item weapon) => weapon == null ? 0 : weapon.Implicits.Concat(weapon.UpgradeModifiers())
                .Where(m => m.Stat == StatType.Damage && m.Kind == ModifierKind.Flat && m.Tags == SkillTag.None).Sum(m => (double)m.Value);

            IEnumerable<Modifier> WeaponStats(Item weapon, bool attack)
            {
                if (weapon == null) return Enumerable.Empty<Modifier>();
                var all = weapon.Modifiers().AsEnumerable();
                if (weapon.Base.ClassBonus.Count > 0 && picked.Any(c => ItemText.IsFor(weapon.Base.ClassId, c.Id))) all = all.Concat(weapon.Base.ClassBonus);
                return attack ? all : all.Where(m => !IsAttackStat(m.Stat));
            }
        }

        // How much less an element hurts the player, in percent (Docs/ElementRework.md 4.1): from gear, runes, sets,
        // passive points, food and potions, never more than ResistCap. A boss's ultimate counts half of it.
        public const int ResistCap = 50;
        public const float UltimateResistShare = 0.5f;
        readonly Dictionary<SkillTag, int> _resists = new Dictionary<SkillTag, int>();
        public int ResistFor(SkillTag element) => _resists.TryGetValue(element, out int percent) ? percent : 0;

        // The share of a blow of the element that comes through the player's resistance.
        // more: resistance from where they stand (a warden's ward), within the same cap.
        public float ResistShare(SkillTag element, bool ultimate = false, int more = 0) =>
            1 - (element == SkillTag.None ? 0 : Math.Min(ResistCap, ResistFor(element) + more)) / 100f * (ultimate ? UltimateResistShare : 1);

        // The stats a weapon gives only to the attacks made with it (and to the skills that draw on it).
        public static bool IsAttackStat(StatType stat) => stat switch
        {
            StatType.Damage or StatType.AttackSpeed or StatType.CritChance or StatType.CritDamage or StatType.MiningSpeed
                or StatType.FireDamage or StatType.ColdDamage or StatType.LightningDamage
                or StatType.PoisonDamage or StatType.DarkDamage or StatType.HolyDamage => true,
            _ => false,
        };
    }

    public enum BasicAttackKind : byte
    {
        Swing,
        Arrow,
        Bolt,
    }

    // A weapon's basic attack (Docs/Weapons.md): its kind's (weapon_kinds.csv) shape and numbers. Melee (and bare
    // hands) swings, ranged shoots arrows, magic shoots bolts. A swing hits everything in its arc; a shot flies straight,
    // hits the first enemy it touches (or goes through Pierce more), may come back to the thrower (Returns) and may
    // burst there (Burst), and stops at walls. See Docs/Combat.md.
    // How a player's basic shot looks (BasicAttack.Look, carried in the snapshot).
    public enum ShotLook : byte
    {
        Plain,
        Bolt,
        Boomerang,
        Orb,
        Spark,
        // 방패 던지기's shield: a round shield seen from above, spinning (World.FlyShield).
        Shield,
        // A boss's (EB10): a black feather, a white one that flies faster, and one stuck in the ground.
        Feather,
        White,
        Quill,
        WhiteQuill,
        // A gun's bullet and a cannon's shell (weapon_kinds.csv look).
        Bullet,
        Shell,
    }

    public sealed class BasicAttack
    {
        public static readonly BasicAttack Swing = new BasicAttack(BasicAttackKind.Swing, "휘두르기");
        public static readonly BasicAttack Arrow = new BasicAttack(BasicAttackKind.Arrow, "화살", speed: 16, range: 8, radius: 0.12f);
        public static readonly BasicAttack Bolt = new BasicAttack(BasicAttackKind.Bolt, "마법 탄", speed: 11, range: 7, radius: 0.2f);

        internal BasicAttack(BasicAttackKind kind, string name, float speed = 0, float range = 0, float radius = 0, float reach = World.MeleeReach,
            float arc = World.MeleeArcDegrees, float push = 1, int pierce = 0, bool returns = false, float burst = 0, float stun = 0, ShotLook? look = null)
        {
            Kind = kind;
            Name = name;
            Speed = speed;
            Range = range;
            Radius = radius;
            Reach = reach;
            Arc = arc;
            Push = push;
            Pierce = pierce;
            Returns = returns;
            Burst = burst;
            Stun = stun;
            _look = look;
        }

        public BasicAttackKind Kind { get; }
        public string Name { get; }
        // For shots: tiles per second, how far they fly, and how thick they are.
        public float Speed { get; }
        public float Range { get; }
        public float Radius { get; }
        // For swings: how far past the player's edge and how wide (degrees). For both: how far it pushes (1 the usual).
        public float Reach { get; }
        public float Arc { get; }
        public float Push { get; }
        // For shots: how many monsters it goes on through, whether it comes back to the thrower (striking again on the
        // way), and how wide it bursts where it stops (0: only what it touches).
        public int Pierce { get; }
        public bool Returns { get; }
        public float Burst { get; }
        // Seconds the finisher dazes a monster it hits (0: none).
        public float Stun { get; }
        public bool Shoots => Kind != BasicAttackKind.Swing;

        // How its shot looks on the screen (Docs/Weapons.md 묶음 B): a boomerang that comes back, an orb's burst, a
        // crossbow's bolt that goes through, a wand's thin spark, or the plain arrow or ball. A kind may say it itself.
        readonly ShotLook? _look;
        public ShotLook Look => _look ?? (Returns ? ShotLook.Boomerang : Burst > 0 ? ShotLook.Orb
            : Kind == BasicAttackKind.Arrow && Pierce > 0 ? ShotLook.Bolt
            : Kind == BasicAttackKind.Bolt && Radius < Bolt.Radius ? ShotLook.Spark
            : ShotLook.Plain);

        public static BasicAttack For(SkillTag weaponTags) =>
            (weaponTags & SkillTag.Melee) != 0 ? Swing
            : (weaponTags & SkillTag.Ranged) != 0 ? Arrow
            : (weaponTags & SkillTag.Magic) != 0 ? Bolt
            : Swing;
    }
}

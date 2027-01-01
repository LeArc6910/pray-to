using System;

namespace Game.Core
{
    public enum StatType
    {
        MaxHealth,
        HealthRegen,
        Armor,
        MoveSpeed,
        Damage,
        AttackSpeed,
        CritChance,
        CritDamage,
        MiningSpeed,
        ItemRarity,
        MaxMana,
        ManaRegen,
        // Ranks added to the skills with the modifier's tags (Docs/Classes.md, 스킬을 키우는 특성): "Fire:SkillRank+1".
        SkillRank,
        // Percent faster skill cooldowns, written like item rarity ("+10%" an increase on 100).
        CooldownRecovery,
        // Percent longer buffs and spirits, likewise.
        SkillDuration,
        // Damage of an element a weapon adds to each basic attack (2026-11-09, Docs/Classes.md 원소 피해): it strikes
        // as that element alone just after the attack's own hit, grown by the attack's increases and that element's.
        FireDamage,
        ColdDamage,
        LightningDamage,
        PoisonDamage,
        DarkDamage,
        HolyDamage,
        // Percent less damage taken from an element (2027-01, Docs/ElementRework.md 4.1): "Fire:Resistance+6" for one,
        // "Resistance+2" for all six. Capped at PlayerStats.ResistCap.
        Resistance,
    }

    // Weapons and skills carry tags. Class combinations come from modifiers that only count for some tags.
    [Flags]
    public enum SkillTag
    {
        None = 0,
        Melee = 1 << 0,
        Ranged = 1 << 1,
        Magic = 1 << 2,
        Summon = 1 << 3,
        Fire = 1 << 4,
        Cold = 1 << 5,
        Lightning = 1 << 6,
        // Light (the priest's), which also grows with faith (World.Priest.cs).
        Holy = 1 << 7,
        Poison = 1 << 8,
        Dark = 1 << 9,
        // Not an element but how a blow came by its one: from the enchant on the weapon in hand (Item.Enchant). The blow
        // is then weaker in what the element leaves behind (World.EnchantShare). Never in a sheet.
        Enchanted = 1 << 10,
    }

    public enum ModifierKind
    {
        // +N
        Flat,
        // +N%, added up with every other increase to the same stat before multiplying
        Increased,
        // ×(1 + N%), each one multiplies on its own
        More,
    }
}

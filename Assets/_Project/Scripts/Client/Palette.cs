using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    static class Palette
    {
        public static readonly Color Rune = new Color(1f, 0.65f, 0.3f);
        public static readonly Color Potion = new Color(0.95f, 0.35f, 0.45f);
        // The dodge roll's slot (SkillBar) and its dust.
        public static readonly Color Roll = new Color(0.85f, 0.78f, 0.63f);
        // The weapons' slot on the skill bar (SkillBar.DrawWeapons, Docs/Weapons.md).
        public static readonly Color Weapons = new Color(0.7f, 0.78f, 0.9f);
        public static readonly Color Heal = new Color(0.45f, 1f, 0.5f);
        public static readonly Color Water = new Color(0.45f, 0.7f, 1f);
        // The edge of a quick slot holding the gear worn now.
        public static readonly Color Worn = new Color(0.95f, 0.78f, 0.3f);
        // A food's buff starting.
        public static readonly Color Food = new Color(1f, 0.75f, 0.35f);
        public static readonly Color Material = new Color(0.75f, 0.75f, 0.72f);
        public static readonly Color32 CopperOre = new Color32(214, 120, 64, 255);
        public static readonly Color32 IronOre = new Color32(168, 184, 204, 255);
        public static readonly Color32 Workbench = new Color32(176, 124, 72, 255);
        public static readonly Color32 Furnace = new Color32(232, 120, 48, 255);
        public static readonly Color32 Chest = new Color32(214, 170, 82, 255);
        public static readonly Color32 Drill = new Color32(150, 160, 176, 255);
        public static readonly Color32 Smelter = new Color32(250, 150, 60, 255);
        public static readonly Color32 Conveyor = new Color32(70, 70, 78, 255);
        public static readonly Color32 Splitter = new Color32(96, 92, 70, 255);
        public static readonly Color32 Arm = new Color32(180, 150, 70, 255);
        public static readonly Color32 Torch = new Color32(255, 200, 110, 255);
        public static readonly Color32 MithrilOre = new Color32(124, 210, 226, 255);
        public static readonly Color Dust = new Color(0.8f, 0.72f, 0.6f);
        public static readonly Color Sprout = new Color(0.45f, 0.8f, 0.35f);
        public static readonly Color Ripe = new Color(0.95f, 0.75f, 0.55f);

        public static Color Of(Rarity rarity) => rarity switch
        {
            Rarity.Uncommon => new Color(0.45f, 0.95f, 0.45f),
            Rarity.Rare => new Color(0.45f, 0.7f, 1f),
            Rarity.Epic => new Color(0.8f, 0.5f, 1f),
            Rarity.Legendary => new Color(1f, 0.62f, 0.18f),
            _ => new Color(0.85f, 0.85f, 0.85f),
        };

        static readonly Dictionary<GearCore, Color> Cores = new Dictionary<GearCore, Color>();

        // The light a gear core lies in and its words are written in (cores.csv).
        public static Color Of(GearCore core)
        {
            if (!Cores.TryGetValue(core, out var color))
                Cores[core] = color = ColorUtility.TryParseHtmlString(core.Color, out var parsed) ? parsed : Color.white;
            return color;
        }

        // A skill's colour from its tags, elements first: a fire whirlwind burns orange, a plain one is steel.
        public static Color Of(SkillTag tags)
        {
            if ((tags & SkillTag.Fire) != 0) return new Color(1f, 0.5f, 0.15f);
            if ((tags & SkillTag.Cold) != 0) return new Color(0.55f, 0.85f, 1f);
            if ((tags & SkillTag.Lightning) != 0) return new Color(1f, 0.95f, 0.4f);
            if ((tags & SkillTag.Poison) != 0) return new Color(0.5f, 0.88f, 0.3f);
            if ((tags & SkillTag.Dark) != 0) return new Color(0.7f, 0.42f, 0.95f);
            if ((tags & SkillTag.Summon) != 0) return new Color(0.45f, 0.9f, 0.8f);
            // Holy before magic: the priest's bolts are both, and they are light, not arcane violet.
            if ((tags & SkillTag.Holy) != 0) return new Color(1f, 0.94f, 0.7f);
            if ((tags & SkillTag.Magic) != 0) return new Color(0.75f, 0.55f, 1f);
            if ((tags & SkillTag.Melee) != 0) return new Color(0.9f, 0.9f, 0.95f);
            return new Color(1f, 0.8f, 0.35f);
        }
    }
}

using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The weapons that had an element of their own, gone since an element is put on a weapon at the smith's
    // (Docs/ElementRework.md 4.5, format 33 of a character and 21 of a world). One in an older save comes back as the weapon
    // that took its place, with its old element as its enchant: level, rarity, upgrade, affixes and runes are kept, and its
    // damage sits as far into the new range as it did in the old.
    static class OldWeapons
    {
        static readonly Dictionary<string, (string Id, SkillTag Element, int Min, int Max)> Table =
            new Dictionary<string, (string, SkillTag, int, int)>
        {
            ["frost_staff"] = ("oak_staff", SkillTag.Cold, 7, 10),
            ["storm_bow"] = ("falconer_bow", SkillTag.Lightning, 6, 9),
            ["flame_blade"] = ("serrated_blade", SkillTag.Fire, 17, 21),
            ["frost_bow"] = ("horn_bow", SkillTag.Cold, 14, 18),
            ["thunder_staff"] = ("silver_ring_staff", SkillTag.Lightning, 14, 18),
            ["titan_cinder"] = ("titan_heartstone", SkillTag.Fire, 68, 80),
            ["lord_scepter"] = ("gatelord_scepter", SkillTag.Lightning, 55, 65),
            ["general_blade"] = ("morg_executioner", SkillTag.Fire, 58, 68),
            ["abyssal_harpoon"] = ("serpent_hunter_harpoon", SkillTag.Cold, 125, 147),
            ["scorpion_weapon"] = ("scorpion_tail_staff", SkillTag.Lightning, 9, 11),
            ["salamander_weapon"] = ("salamander_spine_staff", SkillTag.Fire, 21, 24),
            ["silk_weapon"] = ("silk_wheel_staff", SkillTag.Fire, 83, 97),
            ["rift_weapon"] = ("rift_edge_staff", SkillTag.Cold, 83, 97),
            ["frostfang_bow"] = ("wolf_fang_bow", SkillTag.Cold, 10, 12),
            ["wraith_staff"] = ("ball_scepter", SkillTag.Lightning, 28, 33),
            ["frost_and_ember"] = ("twin_keepers_blade", SkillTag.Cold, 379, 441),
            ["crown_scepter"] = ("empty_throne_scepter", SkillTag.Fire, 348, 405),
            ["red_star_blade"] = ("scale_cleaver", SkillTag.Fire, 441, 510),
            ["mother_fang_spear"] = ("nine_heads_fang", SkillTag.Cold, 456, 528),
            // Not one of an element: the spear it came back as at first, before its kind was put away (0.221.0).
            ["nine_heads_spear"] = ("nine_heads_fang", SkillTag.None, 509, 588),
        };

        public static IEnumerable<string> Ids => Table.Keys;

        // The id it goes by now; any other id as it is.
        public static string NowCalled(string id) => id != null && Table.TryGetValue(id, out var now) ? now.Id : id;

        public static SkillTag ElementOf(string id) => id != null && Table.TryGetValue(id, out var now) ? now.Element : SkillTag.None;

        // The implicits of an old weapon as the new one has them: the damage first, the rest at their lowest.
        public static List<int> Implicits(string id, IReadOnlyList<int> was, ItemBase now)
        {
            var old = Table[id];
            var values = new List<int>();
            for (int i = 0; i < now.Implicits.Count; i++)
            {
                var range = now.Implicits[i];
                float at = i == 0 && was.Count > 0 && old.Max > old.Min ? Math.Clamp((was[0] - old.Min) / (float)(old.Max - old.Min), 0, 1) : 0;
                values.Add(range.Min + (int)MathF.Round((range.Max - range.Min) * at));
            }
            return values;
        }
    }
}

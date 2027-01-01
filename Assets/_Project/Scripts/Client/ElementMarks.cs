using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The six elements on the screen (Docs/ElementRework.md 4.3): each has a shape and a colour of its own, and a
    // weakness and a resistance are ▲ and ▼ besides, so nothing is told by colour alone.
    static class ElementMarks
    {
        public const string Weak = "▲";
        public const string Resist = "▼";

        public static readonly string[] Unknown = { ".###.", "#...#", "...#.", "..#..", ".....", "..#.." };
        public static readonly Color UnknownColor = new Color(0.8f, 0.78f, 0.72f);

        public static string[] Glyph(SkillTag element) => GrowthArt.GlyphOf(StatType.Damage, element);

        public static string Names(IEnumerable<SkillTag> elements) => string.Join(", ", elements.Select(StatText.TagName));

        // What the bestiary and the boss bar say of one: the element of its attacks, what it is weak to and what it
        // resists, "?" for what has not been found out yet (Records.ElementsKnown).
        public static List<string> Lines(SkillTag attack, ElementResists resists, SkillTag known) => new List<string>
        {
            $"공격 속성: {(attack == SkillTag.None ? "없음" : StatText.TagName(attack))}",
            $"{Weak} 약점: {Found(resists.Weaknesses, known)}",
            $"{Resist} 저항: {Found(resists.Resistances, known)}",
        };

        static string Found(IEnumerable<SkillTag> elements, SkillTag known)
        {
            bool all = known == World.ElementTags;
            string names = Names(elements.Where(e => (known & e) != 0));
            return names.Length == 0 ? (all ? "없음" : "?") : all ? names : names + ", ?";
        }

        // A hit's number with how the element took: ▲ on a weakness, ▼ where it is resisted.
        public static string Sign(float factor) => factor > 1.001f ? Weak : factor < 0.999f ? Resist : "";
    }
}

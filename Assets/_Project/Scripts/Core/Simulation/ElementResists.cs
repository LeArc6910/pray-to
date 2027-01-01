using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // How a monster or a boss takes each element (monsters.csv and bosses.csv resist, Docs/ElementRework.md 3):
    // percent less damage, negative for a weakness. No kind is immune: a sheet may resist up to its cap, and what an
    // element leaves behind (burning, frost, paralysis) takes hold whatever the resistance, its damage cut alike.
    public sealed class ElementResists
    {
        public const int MonsterCap = 50;
        public const int BossCap = 25;
        // The hardest a weakness may be.
        public const int WeakCap = 50;

        public static readonly ElementResists None = new ElementResists();

        readonly int[] _percents = new int[World.ElementOrder.Length];

        public int Of(SkillTag element)
        {
            int at = Array.IndexOf(World.ElementOrder, element);
            return at < 0 ? 0 : _percents[at];
        }

        // How much of a hit with these tags it takes: the hit's best element against it, 1 with none.
        public float Factor(SkillTag tags)
        {
            var elements = World.ElementsOf(tags);
            if (elements == SkillTag.None) return 1;
            float factor = 0;
            for (int i = 0; i < _percents.Length; i++)
            {
                if ((elements & World.ElementOrder[i]) != 0) factor = Math.Max(factor, 1 - _percents[i] / 100f);
            }
            return factor;
        }

        // The elements that hurt it more, and those that hurt it less, as the screens list them.
        public IEnumerable<SkillTag> Weaknesses => World.ElementOrder.Where(e => Of(e) < 0);
        public IEnumerable<SkillTag> Resistances => World.ElementOrder.Where(e => Of(e) > 0);

        // "cold:25|fire:-25", or blank for none.
        public static ElementResists Parse(string cell, int cap)
        {
            if (string.IsNullOrWhiteSpace(cell)) return None;
            var resists = new ElementResists();
            foreach (string part in cell.Split('|').Select(p => p.Trim()).Where(p => p.Length > 0))
            {
                string[] pieces = part.Split(':');
                if (pieces.Length != 2) throw new FormatException($"resist '{part}'는 fire:50처럼 적습니다.");
                var element = Element(pieces[0].Trim(), "resist의 원소");
                string number = pieces[1].Trim();
                bool negative = number.StartsWith("-");
                int percent = SheetValues.ParseNumber(negative ? number.Substring(1) : number, "resist");
                if (!negative && percent > cap) throw new FormatException($"resist는 {cap} 이하입니다(면역은 없습니다).");
                if (negative && percent > WeakCap) throw new FormatException($"resist의 약점은 -{WeakCap}까지입니다.");
                resists._percents[Array.IndexOf(World.ElementOrder, element)] = negative ? -percent : percent;
            }
            return resists;
        }

        // One of the six, or a wrong cell.
        public static SkillTag Element(string cell, string column = "element")
        {
            var tag = SheetValues.ParseEnum<SkillTag>(cell, column);
            return Array.IndexOf(World.ElementOrder, tag) >= 0
                ? tag
                : throw new FormatException($"{column} '{cell}'는 fire, cold, lightning, poison, dark, holy 중 하나입니다.");
        }
    }
}

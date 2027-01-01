using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // By the name on the boss's bar (Docs/ElementRework.md 4.3): the element of its attacks, then ▲ with the weaknesses
    // found out (or a "?"). The mouse over them, or a tap on a phone, tells the whole of it on a card: attack, weakness
    // and resistance. A pair shows each one's attack element and the card has both.
    sealed partial class GameRoot
    {
        bool _bossMarksOpen;

        // The card's text and the marks' place as last drawn, for the playtests (null and zero when none).
        internal static string BossMarksText { get; private set; }
        internal static Rect BossMarksShown { get; private set; }

        static IEnumerable<BossDefinition> BossesOf(BossDefinition boss) =>
            boss.Twin == null ? new[] { boss } : boss.IsSecond ? new[] { boss.Twin, boss } : new[] { boss, boss.Twin };

        // The small pictures in the order they stand; a null glyph is the ▲.
        List<(string[] Glyph, Color Color)> BossMarks(BossDefinition boss)
        {
            var marks = new List<(string[], Color)>();
            foreach (var one in BossesOf(boss))
            {
                if (one.Element != SkillTag.None) marks.Add((ElementMarks.Glyph(one.Element), Palette.Of(one.Element)));
            }
            if (boss.Twin != null) return marks;
            var known = Records.ElementsKnown(_client.Records, boss);
            var weak = boss.Resists.Weaknesses.Where(e => (known & e) != 0).ToList();
            if (weak.Count == 0 && known == World.ElementTags) return marks;
            marks.Add((WeakArrow, new Color(1f, 0.45f, 0.35f)));
            foreach (var element in weak) marks.Add((ElementMarks.Glyph(element), Palette.Of(element)));
            if (weak.Count == 0) marks.Add((ElementMarks.Unknown, ElementMarks.UnknownColor));
            return marks;
        }

        static readonly string[] WeakArrow = { "..#..", ".#o#.", "#####" };

        float BossMarksWidth(BossDefinition boss) => BossMarks(boss).Sum(m => UiSkin.IconSize(m.Glyph).x + 1);

        void DrawBossMarks(Rect area, BossDefinition boss)
        {
            var e = Event.current;
            float x = area.x;
            foreach (var (glyph, color) in BossMarks(boss))
            {
                var size = UiSkin.IconSize(glyph);
                if (e.type == EventType.Repaint) UiSkin.Icon(new Rect(x, area.y + (area.height - size.y) / 2, size.x, size.y), glyph, color);
                x += size.x + 1;
            }
            // A finger needs more room than the pictures take.
            var hit = Controls.UsingTouch ? new Rect(area.center.x - Mathf.Max(44, area.width) / 2, area.center.y - 22, Mathf.Max(44, area.width), 44) : area;
            Controls.Block(hit);
            if (Ui.Button(hit, "", "보스 속성", GUIStyle.none, Ui.Look.Normal, false)) _bossMarksOpen = !_bossMarksOpen;
            bool over = _bossMarksOpen || !Controls.UsingTouch && hit.Contains(e.mousePosition);
            string text = null;
            if (over)
            {
                text = string.Join("\n", BossesOf(boss).SelectMany(one =>
                {
                    var lines = ElementMarks.Lines(one.Element, one.Resists, Records.ElementsKnown(_client.Records, one));
                    if (boss.Twin != null) lines.Insert(0, ShortTwinName(one));
                    return lines;
                }));
                var size = Ui.CardSize(text, 240, out string wrapped);
                Ui.LateCard(new Rect(Mathf.Clamp(area.xMax - size.x, 4, Mathf.Max(4, Ui.Width - size.x - 4)), area.yMax + 22, size.x, size.y), wrapped);
            }
            if (e.type == EventType.Repaint) (BossMarksText, BossMarksShown) = (text, area);
        }
    }
}

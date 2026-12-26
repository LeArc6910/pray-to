using UnityEngine;

namespace Game.Client
{
    // Under the red dragon's bar, what is left of each of its parts (Docs/Bosses.md 붉은 별의 용): a short bar and a word
    // each, so that which to go for next is read without looking for it on the body. The one it draws light into blinks,
    // for breaking that one stops it; a broken one is out.
    public sealed partial class GameRoot
    {
        // In the order of World.DragonPart, short enough for a phone held upright.
        static readonly string[] DragonPartWords = { "머리", "앞발", "앞발", "날개", "날개", "목", "등", "허리", "꼬리", "가슴" };
        // From its head back to its tail.
        static readonly int[] DragonPartOrder = { 0, 5, 9, 1, 2, 3, 4, 6, 7, 8 };
        static GUIStyle _dragonPartStyle;
        static readonly GUIContent PartWord = new GUIContent();
        // For the playtests: how many are drawn.
        internal static int DragonPartBars { get; private set; }

        float DrawDragonParts(Rect under)
        {
            if (Event.current.type == EventType.Repaint) DragonPartBars = 0;
            var left = _view?.DragonPartsLeft;
            if (left == null) return 0;
            _dragonPartStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), wordWrap = false };
            Ui.Text(_dragonPartStyle, 9, bold: true);
            const float bar = 5, gap = 3;
            // As tall as the font needs, and in two rows where ten words do not fit side by side (a phone held upright).
            float words = PartWordHeight(_dragonPartStyle), widest = 0;
            foreach (string each in DragonPartWords)
            {
                PartWord.text = each;
                widest = Mathf.Max(widest, _dragonPartStyle.CalcSize(PartWord).x);
            }
            int row = (under.width + gap) / left.Length >= widest + gap ? left.Length : (left.Length + 1) / 2;
            float wide = (under.width - gap * (row - 1)) / row, line = bar + words + 3, tall = line * ((left.Length + row - 1) / row);
            if (Event.current.type != EventType.Repaint) return tall;
            var previous = GUI.color;
            GUI.color = new Color(0.05f, 0.02f, 0.02f, 0.6f * previous.a);
            GUI.DrawTexture(new Rect(under.x, under.y, under.width, tall), Texture2D.whiteTexture);
            for (int i = 0; i < left.Length; i++)
            {
                int part = DragonPartOrder[i];
                bool gone = left[part] <= 0, lit = !gone && part == _view.DragonPartLit;
                float blink = !lit ? 0 : Settings.ReduceMotion ? 1 : 0.5f + 0.5f * Mathf.Sin(Time.time * 14);
                var at = new Rect(under.x + i % row * (wide + gap), under.y + i / row * line + 2, wide, bar);
                GUI.color = new Color(0.2f, 0.1f, 0.08f, 0.95f * previous.a);
                GUI.DrawTexture(at, Texture2D.whiteTexture);
                var full = Color.Lerp(new Color(0.96f, 0.5f, 0.16f), new Color(1, 0.96f, 0.72f), blink);
                full.a = previous.a;
                GUI.color = full;
                if (!gone) GUI.DrawTexture(new Rect(at.x, at.y, Mathf.Max(1, at.width * left[part]), at.height), Texture2D.whiteTexture);
                var word = gone ? new Color(0.5f, 0.42f, 0.4f) : lit ? full : new Color(0.96f, 0.86f, 0.76f);
                word.a = previous.a * (gone ? 0.8f : 1);
                GUI.color = word;
                GUI.Label(new Rect(at.x, at.yMax, at.width, words), DragonPartWords[part], _dragonPartStyle);
                DragonPartBars++;
            }
            GUI.color = previous;
            return tall;
        }

        // How tall a word under a part's bar is in the font: the pixel font has a smallest size of its own, taller than asked.
        static float PartWordHeight(GUIStyle style)
        {
            PartWord.text = "가";
            return Mathf.Max(13, Mathf.Ceil(style.CalcSize(PartWord).y));
        }
    }
}

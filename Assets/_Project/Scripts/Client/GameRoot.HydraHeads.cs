using UnityEngine;

namespace Game.Client
{
    // Under the black hydra's bar, what is left of each of its heads (Docs/Bosses.md 검은 호수의 히드라): a bar and a name
    // each. A head cut off is a cracked, empty bar; while any is, water runs out along the bottom for as long as the rest
    // have to follow before they all grow again.
    public sealed partial class GameRoot
    {
        static GUIStyle _hydraHeadStyle, _hydraWindowStyle;
        // For the playtests: how many are drawn, and the seconds the water said (0: none runs).
        internal static int HydraHeadBars { get; private set; }
        internal static int HydraWindowShown { get; private set; }

        static readonly Color HydraBarDeep = new Color(0.03f, 0.09f, 0.1f), HydraBarFull = new Color(0.3f, 0.78f, 0.62f), HydraBarWater = new Color(0.36f, 0.86f, 0.84f);
        // How a cracked bar is broken: where along it (a share), and which way the crack leans.
        static readonly (float At, int Lean)[] HydraCracks = { (0.2f, 1), (0.47f, -1), (0.76f, 1) };

        float DrawHydraHeads(Rect under)
        {
            bool paints = Event.current.type == EventType.Repaint;
            if (paints) (HydraHeadBars, HydraWindowShown) = (0, 0);
            var left = _view?.HydraHeadsLeft;
            if (left == null) return 0;
            _hydraHeadStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), wordWrap = false };
            _hydraWindowStyle ??= new GUIStyle(_hydraHeadStyle) { alignment = TextAnchor.MiddleCenter };
            Ui.Text(_hydraHeadStyle, 9, bold: true);
            Ui.Text(_hydraWindowStyle, 9, bold: true);
            const float bar = 6, words = 13, gap = 4, water = 13;
            float seconds = _view.HydraWindowSeconds;
            bool runs = seconds > 0;
            float tall = 2 + bar + words + (runs ? water + 2 : 0) + 1;
            if (!paints) return tall;
            var previous = GUI.color;
            void Fill(Rect at, Color color, float alpha = 1)
            {
                color.a = alpha * previous.a;
                GUI.color = color;
                GUI.DrawTexture(at, Texture2D.whiteTexture);
            }
            Fill(new Rect(under.x, under.y, under.width, tall), new Color(0.02f, 0.04f, 0.05f), 0.6f);
            float wide = (under.width - gap * (left.Length - 1)) / left.Length;
            int shut = _view.HydraHeadShut;
            for (int i = 0; i < left.Length; i++)
            {
                bool cut = (_view.HydraHeadsCut >> i & 1) != 0;
                var at = new Rect(under.x + i * (wide + gap), under.y + 2, wide, bar);
                Fill(at, cut ? new Color(0.17f, 0.2f, 0.2f) : HydraBarDeep, 0.95f);
                if (!cut) Fill(new Rect(at.x, at.y, Mathf.Max(1, at.width * Mathf.Clamp01(left[i])), at.height), _view.HydraHeadStruck(i) ? Color.white : i == shut ? HydraBarWater : HydraBarFull);
                else
                    foreach (var (along, lean) in HydraCracks)
                        for (int k = 0; k < 3; k++)
                        {
                            // A crack: three short steps down through the bar, dark with a light lip.
                            float x = at.x + at.width * along + (k == 1 ? 2 : k == 2 ? 1 : 0) * lean, y = at.y + k * bar / 3;
                            Fill(new Rect(x, y, 2, bar / 3), new Color(0.01f, 0.02f, 0.02f));
                            Fill(new Rect(x + 2, y, 1, bar / 3), new Color(0.5f, 0.58f, 0.56f), 0.8f);
                        }
                var word = cut ? new Color(0.5f, 0.56f, 0.55f) : i == shut ? HydraBarWater : new Color(0.82f, 0.95f, 0.9f);
                word.a = previous.a * (cut ? 0.85f : 1);
                GUI.color = word;
                GUI.Label(new Rect(at.x, at.yMax, at.width, words), WorldView.HydraHeadNames[i], _hydraHeadStyle);
                HydraHeadBars++;
            }
            if (runs)
            {
                // Nearly out, it blinks.
                var at = new Rect(under.x, under.y + 2 + bar + words, under.width, water);
                float share = Mathf.Clamp01(_view.HydraWindowShare), blink = seconds > 3 || Settings.ReduceMotion ? 0 : 0.5f + 0.5f * Mathf.Sin(Time.time * 12);
                Fill(at, HydraBarDeep, 0.95f);
                var full = new Rect(at.x, at.y, at.width * share, at.height);
                Fill(full, Color.Lerp(new Color(0.1f, 0.42f, 0.46f), new Color(0.3f, 0.7f, 0.7f), blink));
                // Its surface, a wave running along it.
                float drift = Settings.ReduceMotion ? 0 : Time.time * 14 % 12;
                for (float x = -drift; x < full.width; x += 12)
                {
                    float from = Mathf.Max(0, x), to = Mathf.Min(full.width, x + 7);
                    if (to > from) Fill(new Rect(at.x + from, at.y, to - from, 1), HydraBarWater);
                    (from, to) = (Mathf.Max(0, x + 7), Mathf.Min(full.width, x + 12));
                    if (to > from) Fill(new Rect(at.x + from, at.y + 1, to - from, 1), HydraBarWater);
                }
                if (full.width > 2) Fill(new Rect(full.xMax - 2, at.y, 2, at.height), new Color(0.85f, 1, 0.97f));
                HydraWindowShown = Mathf.CeilToInt(seconds);
                string says = "다시 자라기까지 " + HydraWindowShown + "초";
                GUI.color = new Color(0, 0, 0, 0.85f * previous.a);
                GUI.Label(new Rect(at.x + 1, at.y + 1, at.width, at.height), says, _hydraWindowStyle);
                GUI.color = new Color(0.92f, 1, 0.98f, previous.a);
                GUI.Label(at, says, _hydraWindowStyle);
            }
            GUI.color = previous;
            return tall;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // A player's own ultimate (Docs/ClassW0.md W0b, Docs/ClassOverhaul.md 1절 필살기): a short cut-in on the user's
    // screen only, while the host's world goes on (the person's pick: 쓰는 사람 화면에만, 세계는 멈추지 않는다). In the
    // grammar of the boss finishers' card (GameRoot.DrawFinisherName, Docs/BossFinishers.md 3), its brush stroke
    // (FinisherArt.Band) in the class's colour:
    //   in (0.12 s): the view closes in on the player, a band of the class's colour sweeps across the middle;
    //   hold (to 0.6 s): the ultimate's name large on the stroke, the edges darkened;
    //   out (to 1 s): the band thins and fades, the view eases back.
    // Everyone else sees only the skill's own effect and a shake (WorldView). With Settings.ReduceMotion there is no
    // closing in and no sweep: the card only.
    static class UltimateCutscene
    {
        public const float InSeconds = 0.12f;
        public const float HoldSeconds = 0.6f;
        public const float Seconds = 1f;
        // How far the view closes in (the camera's height times this) at the hold.
        const float CloseIn = 0.8f;

        static SkillDefinition _skill;
        static float _since = -1;
        static Texture2D _band;
        static GUIStyle _name;
        static GUIStyle _label;

        // Times one began since the game started, for the playtests.
        public static int Played { get; private set; }

        public static bool Playing => _skill != null && _since >= 0 && Time.time - _since < Seconds;
        public static string Name => Playing ? _skill.Name : "";

        // The beat it is at, for the playtests: in, hold, out or "".
        public static string Stage
        {
            get
            {
                if (!Playing) return "";
                float age = Time.time - _since;
                return age < InSeconds ? "in" : age < HoldSeconds ? "hold" : "out";
            }
        }

        public static void Play(SkillDefinition skill)
        {
            if (skill == null) return;
            _skill = skill;
            _since = Time.time;
            _at = default;
            Played++;
        }

        // The camera's height times this (GameRoot sizes the view by it, with the finisher's drawing back).
        public static float Zoom
        {
            get
            {
                if (!Playing || Settings.ReduceMotion) return 1;
                float age = Time.time - _since;
                float t = age < InSeconds ? age / InSeconds : age < HoldSeconds ? 1 : 1 - (age - HoldSeconds) / (Seconds - HoldSeconds);
                t = Mathf.Clamp01(t);
                t = t * t * (3 - 2 * t);
                return Mathf.Lerp(1, CloseIn, t * Settings.MyFx / 100f);
            }
        }

        // Where the name stands, for the playtests too: its letters and the line over them.
        internal static Rect NameAt => NameUp ? _at : default;
        // Whether it is drawn at all: not with one's own effects off (Settings.MyFx).
        internal static bool NameUp => Playing && Settings.MyFx > 0;
        static Rect _at;
        static int _size;

        // Over the world and under the HUD. Sized in Ui points to the screen's width, so it fits a phone held upright; and
        // clear of what is drawn over it (GameRoot.InTheWay): on a phone held sideways the goal list and the buttons over the
        // world covered the name (2026-12-29).
        public static void Draw(IReadOnlyList<Rect> inTheWay)
        {
            // One's own effects thinned (Settings.MyFx) thin this too: it covers the middle of the screen.
            if (!NameUp) return;
            float age = Time.time - _since;
            var tint = ToColor(GrowthArt.ClassColor(_skill.Class));
            float come = Settings.ReduceMotion ? 1 : Mathf.Clamp01(age / InSeconds);
            float go = age < HoldSeconds ? 1 : 1 - Mathf.Clamp01((age - HoldSeconds) / (Seconds - HoldSeconds));
            float fade = Mathf.Min(come, go) * Settings.MyFx / 100f;
            var previous = GUI.color;
            if (Event.current.type == EventType.Repaint)
            {
                // The edges darkened toward the class's colour, as the finisher's room is.
                var deep = Color.Lerp(tint, Color.black, 0.75f);
                GUI.color = new Color(deep.r, deep.g, deep.b, 0.28f * fade * previous.a);
                GUI.DrawTexture(Ui.FullScreen, Texture2D.whiteTexture);
            }

            _name ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            _label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow };
            var words = new GUIContent($"「{_skill.Name}」");
            int size = 34;
            Ui.Text(_name, size, bold: true);
            var text = _name.CalcSize(words);
            float most = Ui.Width * 0.84f - 48;
            if (text.x > most)
            {
                size = Mathf.Max(16, Mathf.FloorToInt(size * most / text.x));
                Ui.Text(_name, size, bold: true);
                text = _name.CalcSize(words);
            }
            // Its letters and the line over them in the middle, or beside what is there; smaller where nothing takes them so large.
            Rect Wanted(Vector2 letters) => new Rect((Ui.Width - letters.x) / 2 - 8, Ui.Height * 0.4f - letters.y * 0.9f - 20, letters.x + 16, letters.y * 1.8f + 20);
            bool stands = _at.width > 0 && _at.xMax <= Ui.Width && _at.yMax <= Ui.Height && !inTheWay.Any(o => o.Overlaps(_at));
            if (!stands)
            {
                _at = Wanted(text);
                _size = size;
                foreach (int tried in new[] { size, 28, 24, 20, 16 })
                {
                    if (tried > size) continue;
                    Ui.Text(_name, tried, bold: true);
                    if (!(Ui.NearestClear(Wanted(_name.CalcSize(words)), inTheWay, Ui.WordsRoom) is Rect clear)) continue;
                    (_at, _size) = (clear, tried);
                    break;
                }
            }
            size = _size;
            Ui.Text(_name, size, bold: true);
            text = _name.CalcSize(words);
            var middle = new Vector2(_at.center.x, _at.yMax - text.y * 0.9f);
            // The stroke sweeps in from the left over the in, as wide as the words want, a little above the middle.
            float width = Mathf.Min(Ui.Width * 0.94f, text.x + 110);
            float height = text.y * 1.8f;
            float sweep = Settings.ReduceMotion ? 1 : 1 - Mathf.Pow(1 - come, 3);
            float thin = Mathf.Lerp(0.55f, 1, go);
            var band = new Rect(middle.x - width / 2 - (1 - sweep) * Ui.Width * 0.6f, middle.y - height * thin / 2, width, height * thin);
            if (Event.current.type == EventType.Repaint)
            {
                _band ??= Sprites.TextureOf(FinisherArt.Band());
                var deep = Color.Lerp(tint, Color.black, 0.4f);
                GUI.color = new Color(deep.r, deep.g, deep.b, 0.94f * fade * previous.a);
                GUI.DrawTexture(band, _band);
                GUI.color = new Color(tint.r, tint.g, tint.b, fade * previous.a);
                GUI.DrawTexture(new Rect(band.x + band.width * 0.1f, band.yMax - band.height * 0.18f, band.width * 0.8f, 3), Texture2D.whiteTexture);
            }
            Ui.Text(_label, 13, bold: true);
            GUI.color = new Color(1f, 0.9f, 0.6f, 0.9f * fade * previous.a);
            GUI.Label(new Rect(band.x, band.y - 20, band.width, 20), $"필살기 · {_skill.Class.Name}", _label);
            Ui.Text(_name, size, bold: true);
            GUI.color = new Color(0, 0, 0, 0.9f * fade * previous.a);
            GUI.Label(new Rect(band.x + 2, band.y + 2, band.width, band.height), words, _name);
            GUI.color = new Color(1f, 0.95f, 0.75f, fade * previous.a);
            GUI.Label(band, words, _name);
            GUI.color = previous;
        }

        static Color ToColor(Rgba c) => new Color(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f);
    }
}

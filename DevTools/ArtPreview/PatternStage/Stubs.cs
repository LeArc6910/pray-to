using System;
using Game.Core;
using UnityEngine;

// The rest of the client the screen code asks: the menu's choices as they come, no sound, no words on screen.
namespace Game.Client
{
    static class Settings
    {
        public static bool ScreenShake => true;
        public static int MyFx => 100;
        public static int AllyFx => 100;
        // The menu's 움직임 줄이기 (Program.cs, --still).
        public static bool ReduceMotion { get; set; }
        public static bool BossIntro => false;
        public static bool FadeBehind => true;
        public static bool RecordedSounds => false;
        // A film is to be read, so the dark of the caves is off (Program.cs, --dark turns it on).
        public static bool Darkness { get; set; }
        public static string Language => "ko";
    }

    static class Sounds
    {
        public static void Play(Sound sound, float volume = 1, string set = null) { }
        public static void Step(Ground ground, float volume) { }
        public static void StepAt(Ground ground, Vector3 at, Vector3 listener, float volume) { }
        public static void PlayAt(Sound sound, Vector3 at, Vector3 listener, float volume = 1, string set = null) { }
        public static bool PlaySkillAt(string id, Vector3 at, Vector3 listener, float volume = 1) => true;
        public static void PlayCreatureAt(string monster, Voice voice, Vector3 at, Vector3 listener, float volume = 0.6f) { }
    }

    static class Ui
    {
        public static float Width => Screen.width;
        public static float Height => Screen.height;
        public static bool Probing => false;
        public static Rect FullScreen => new Rect(0, 0, Width, Height);
        public static Vector2 FromScreen(Vector2 pixels) => pixels;
        public static int TextSize(int size) => size;
        public static GUIStyle Text(GUIStyle style, int size, bool bold = false)
        {
            (style.fontSize, style.fontStyle) = (size, bold ? FontStyle.Bold : FontStyle.Normal);
            return style;
        }
        public static string Wrap(string text, GUIStyle style, float width) => text;
        public static bool Short => false;
        public static System.Collections.Generic.IReadOnlyList<Rect> WorldShown => System.Array.Empty<Rect>();
        public static System.Collections.Generic.IReadOnlyList<Rect> Presses => System.Array.Empty<Rect>();
        public static Rect OffButtons(Rect wanted, System.Collections.Generic.IReadOnlyList<Rect> buttons,
            System.Collections.Generic.IReadOnlyList<Rect> rest, float bottom, float held = -1) => wanted;
        public static Rect? NearestClear(Rect wanted, System.Collections.Generic.IReadOnlyList<Rect> inTheWay, Rect within, float gap = 4) => wanted;
        public static Rect WordsRoom => new Rect(4, 4, Width - 8, Height - 8);
    }

    static class SkillBar
    {
        public static void DrawRounds(WorldClient client, Rect area) { }
    }

    static class Controls
    {
        public static bool UsingTouch => false;
    }

    static class GameRoot
    {
        public static string ShortTwinName(Game.Core.BossDefinition twin) => twin.Name;
        public static string RiftBanner(SimEvent e, int me) => null;
        public static Rect BannerRoom => Ui.FullScreen;
        public static float Banner => 0;
        public static string FinisherCard => "";
    }

    static class UltimateCutscene
    {
        public static void Play(SkillDefinition skill) { }
        public static bool NameUp => false;
    }

    static class Hints
    {
        public static bool FirstTime(string id) => false;
        public static string Tail(string id, string text) => "";
    }

    static class DevInfo
    {
        public static void DarkTime(float milliseconds) { }
    }
}

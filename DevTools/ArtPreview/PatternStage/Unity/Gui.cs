using System;

// Only so the screen code builds: the stage films the world, not the words over it, so nothing here draws.
namespace UnityEngine
{
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum TextClipping { Overflow, Clip }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
    public enum EventType { Repaint, Layout, MouseDown, MouseUp }
    public sealed class RectOffset { public RectOffset() { } public RectOffset(int left, int right, int top, int bottom) { } }
    public sealed class GUIStyleState { public Color textColor { get; set; } public Texture2D background { get; set; } }

    public sealed class GUIContent
    {
        public GUIContent(string text = "") => this.text = text;
        public string text { get; set; }
    }

    public sealed class GUIStyle
    {
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
        public GUIStyleState normal { get; } = new GUIStyleState();
        public TextAnchor alignment { get; set; }
        public TextClipping clipping { get; set; }
        public FontStyle fontStyle { get; set; }
        public bool wordWrap { get; set; }
        public bool richText { get; set; }
        public int fontSize { get; set; }
        public float lineHeight => 16;
        public RectOffset padding { get; set; }
        public RectOffset margin { get; set; }
        public Vector2 CalcSize(GUIContent text) => new Vector2((text.text ?? "").Length * 10, 16);
        public float CalcHeight(GUIContent text, float width) => 16;
    }

    public sealed class GUISkin { public GUIStyle label { get; } = new GUIStyle(); public GUIStyle box { get; } = new GUIStyle(); }

    public sealed class Event
    {
        public static Event current { get; } = new Event();
        public EventType type { get; set; }
    }

    public static class GUI
    {
        public static Color color { get; set; } = Color.white;
        public static GUISkin skin { get; } = new GUISkin();
        public static void Label(Rect at, string text, GUIStyle style = null) { }
        public static void Label(Rect at, GUIContent text, GUIStyle style = null) { }
        public static void DrawTexture(Rect at, Texture texture) { }
        public static void DrawTexture(Rect at, Texture texture, ScaleMode mode) { }
        public static void DrawTextureWithTexCoords(Rect at, Texture texture, Rect part) { }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Tilemaps;

namespace UnityEngine
{
    public class Object
    {
        bool _destroyed;
        public string name { get; set; } = "";
        public HideFlags hideFlags { get; set; }

        public static void Destroy(Object o)
        {
            if (o is null || o._destroyed) return;
            o._destroyed = true;
            if (o is GameObject g)
            {
                foreach (var child in g.transform.Children.ToList()) Destroy(child.gameObject);
                g.transform.SetParent(null, false);
                foreach (var part in g.Components) Destroy(part);
            }
            if (o is Renderer r) Scene.Renderers.Remove(r);
        }

        public static void DestroyImmediate(Object o) => Destroy(o);
        public static void Destroy(Object o, float after) => Destroy(o);
        public static void DontDestroyOnLoad(Object o) { }

        // Unity's null: a destroyed object counts as none.
        public static bool operator ==(Object a, Object b) => Gone(a) ? Gone(b) : !Gone(b) && ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !(a == b);
        public static implicit operator bool(Object o) => !Gone(o);
        static bool Gone(Object o) => o is null || o._destroyed;
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }

    public enum HideFlags { None, HideAndDontSave = 61 }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }

    public class TextAsset : Object
    {
        public TextAsset(string text) => this.text = text;
        public TextAsset(byte[] bytes) => (text, this.bytes) = ("", bytes);
        public string text { get; }
        public byte[] bytes { get; }
    }

    public sealed class AudioClip : Object { public bool LoadAudioData() => false; }

    public static class Resources
    {
        public static void UnloadAsset(Object o) { }
        public static T Load<T>(string path) where T : Object => null;
        public static T[] LoadAll<T>(string path) where T : Object => Array.Empty<T>();
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }

    public class Behaviour : Component
    {
        public bool enabled { get; set; } = true;
    }

    public class MonoBehaviour : Behaviour { }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> Components = new List<Component>();
        public Transform transform { get; }
        public bool activeSelf { get; private set; } = true;
        public bool activeInHierarchy => activeSelf && (transform.parent is null || transform.parent.gameObject.activeInHierarchy);

        public GameObject(string name = "", params Type[] parts)
        {
            this.name = name;
            transform = new Transform { gameObject = this };
            foreach (var part in parts) Add((Component)Activator.CreateInstance(part));
        }

        public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component, new() => (T)Add(new T());
        public T GetComponent<T>() where T : Component => Components.OfType<T>().FirstOrDefault();

        Component Add(Component part)
        {
            part.gameObject = this;
            Components.Add(part);
            if (part is Renderer r) Scene.Renderers.Add(r);
            return part;
        }
    }

    public sealed class Transform : Component
    {
        internal readonly List<Transform> Children = new List<Transform>();
        public Transform parent { get => _parent; set => SetParent(value, true); }
        Transform _parent;
        public Vector3 localPosition { get; set; }
        public Quaternion localRotation { get; set; } = Quaternion.identity;
        public Vector3 localScale { get; set; } = Vector3.one;
        public int childCount => Children.Count;

        public void SetParent(Transform to, bool keepsWorldPlace)
        {
            var was = position;
            _parent?.Children.Remove(this);
            _parent = to is null ? null : to;
            _parent?.Children.Add(this);
            if (keepsWorldPlace) position = was;
        }

        public void SetParent(Transform to) => SetParent(to, true);

        public Vector3 position
        {
            get => _parent is null ? localPosition : _parent.TransformPoint(localPosition);
            set => localPosition = _parent is null ? value : _parent.InverseTransformPoint(value);
        }

        public Quaternion rotation
        {
            get => _parent is null ? localRotation : _parent.rotation * localRotation;
            set => localRotation = _parent is null ? value : Inverse(_parent.rotation) * value;
        }

        public Vector3 localEulerAngles { get => localRotation.eulerAngles; set => localRotation = Quaternion.Euler(value.x, value.y, value.z); }
        public Vector3 eulerAngles { get => rotation.eulerAngles; set => rotation = Quaternion.Euler(value.x, value.y, value.z); }
        public Vector3 lossyScale => _parent is null ? localScale : Vector3.Scale(_parent.lossyScale, localScale);

        public Vector3 TransformPoint(Vector3 p)
        {
            p = localPosition + localRotation * Vector3.Scale(localScale, p);
            return _parent is null ? p : _parent.TransformPoint(p);
        }

        public Vector3 InverseTransformPoint(Vector3 p)
        {
            if (_parent is object) p = _parent.InverseTransformPoint(p);
            p = Inverse(localRotation) * (p - localPosition);
            return new Vector3(Over(p.x, localScale.x), Over(p.y, localScale.y), Over(p.z, localScale.z));
        }

        static float Over(float v, float by) => by == 0 ? 0 : v / by;
        static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
    }

    public sealed class Camera : Behaviour
    {
        public bool orthographic { get; set; } = true;
        public float orthographicSize { get; set; } = 9;
        public float aspect { get; set; } = 1.5f;
        public Color backgroundColor { get; set; }
        public int pixelWidth => Screen.width;
        public int pixelHeight => Screen.height;

        public Vector3 WorldToScreenPoint(Vector3 p)
        {
            var from = transform.position;
            float unit = Screen.height / (orthographicSize * 2);
            return new Vector3((p.x - from.x) * unit + Screen.width / 2f, (p.y - from.y) * unit + Screen.height / 2f, 10);
        }

        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            var s = WorldToScreenPoint(p);
            return new Vector3(s.x / Screen.width, s.y / Screen.height, 10);
        }
    }

    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp, Mirror }
    public enum TextureFormat { RGBA32, Alpha8 }

    public class Texture : Object
    {
        public int width { get; protected set; }
        public int height { get; protected set; }
        public FilterMode filterMode { get; set; } = FilterMode.Bilinear;
        public TextureWrapMode wrapMode { get; set; }
    }

    // Rows from the bottom, as Unity keeps them.
    public sealed class Texture2D : Texture
    {
        internal Color32[] Data;
        static Texture2D _white;

        public Texture2D(int width, int height, TextureFormat format = TextureFormat.RGBA32, bool mips = false)
        {
            this.width = width;
            this.height = height;
            Data = new Color32[width * height];
        }

        public static Texture2D whiteTexture
        {
            get
            {
                if (_white is null)
                {
                    _white = new Texture2D(1, 1);
                    _white.SetPixels32(new[] { new Color32(255, 255, 255, 255) });
                }
                return _white;
            }
        }

        public void SetPixels32(Color32[] pixels) => Array.Copy(pixels, Data, Data.Length);
        public Color32[] GetPixels32() => (Color32[])Data.Clone();

        public void SetPixels32(int x, int y, int w, int h, Color32[] pixels)
        {
            for (int j = 0; j < h; j++) Array.Copy(pixels, j * w, Data, (y + j) * width + x, w);
        }

        public void LoadRawTextureData(byte[] raw)
        {
            for (int i = 0; i < Data.Length; i++) Data[i] = new Color32(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
        }

        public void SetPixel(int x, int y, Color color) => Data[y * width + x] = color;
        public void Apply() { }
        public void Apply(bool mips) { }
        public void Apply(bool mips, bool unreadable) { }

        public bool Reinitialize(int w, int h)
        {
            width = w;
            height = h;
            Data = new Color32[w * h];
            return true;
        }
    }

    public enum SpriteMeshType { FullRect, Tight }
    public enum SpriteDrawMode { Simple, Sliced, Tiled }

    public sealed class Sprite : Object
    {
        public Texture2D texture { get; private set; }
        public Rect rect { get; private set; }
        public Rect textureRect => rect;
        public Vector2 pivot { get; private set; }
        public float pixelsPerUnit { get; private set; }
        public Bounds bounds => new Bounds(
            new Vector3((rect.width / 2 - pivot.x) / pixelsPerUnit, (rect.height / 2 - pivot.y) / pixelsPerUnit),
            new Vector3(rect.width / pixelsPerUnit, rect.height / pixelsPerUnit));

        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit = 100, uint extrude = 0, SpriteMeshType mesh = SpriteMeshType.Tight) =>
            new Sprite { texture = texture, rect = rect, pivot = new Vector2(pivot.x * rect.width, pivot.y * rect.height), pixelsPerUnit = pixelsPerUnit };
    }

    public struct Bounds
    {
        public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; }
        public Vector3 center, size;
        public Vector3 extents => size / 2;
        public Vector3 min => center - extents;
        public Vector3 max => center + extents;
    }

    public class Renderer : Component
    {
        public bool enabled { get; set; } = true;
        public int sortingOrder { get; set; }
        public string sortingLayerName { get; set; }
        internal bool Shown => enabled && gameObject.activeInHierarchy;
    }

    public sealed class SpriteRenderer : Renderer
    {
        public Sprite sprite { get; set; }
        public Color color { get; set; } = Color.white;
        public bool flipX { get; set; }
        public bool flipY { get; set; }
        public SpriteDrawMode drawMode { get; set; }
        public Vector2 size { get; set; } = Vector2.one;
        public Bounds bounds
        {
            get
            {
                if (sprite == null) return new Bounds(transform.position, Vector3.zero);
                var b = sprite.bounds;
                return new Bounds(transform.TransformPoint(b.center), Vector3.Scale(b.size, transform.lossyScale));
            }
        }
    }

    // Everything drawn, and drawing it: every sprite and tile in view in its sorting order, nearest pixel, alpha blended.
    public static class Scene
    {
        internal static readonly List<Renderer> Renderers = new List<Renderer>();

        // Takes everything off, for a new world to be drawn where another was.
        public static void Clear() => Renderers.Clear();

        // The camera's view, pixels rows from the top. What is laid on the picture itself and not in the world (the orders
        // from held on) was placed for a camera this far from this one.
        public static Color32[] Draw(Camera camera, int width, int height, float pixelsPerUnit, int held = int.MaxValue, Vector3 from = default)
        {
            var into = new Color32[width * height];
            for (int i = 0; i < into.Length; i++) into[i] = new Color32(0, 0, 0, 255);
            // The view on whole pixels, so the floor does not shimmer as it moves.
            float left = MathF.Round(camera.transform.position.x * pixelsPerUnit) - width / 2;
            float bottom = MathF.Round(camera.transform.position.y * pixelsPerUnit) - height / 2;
            foreach (var r in Renderers.Where(r => r.Shown).Select((r, i) => (r, i)).OrderBy(p => p.r.sortingOrder).ThenBy(p => p.i).Select(p => p.r).ToList())
            {
                bool own = r.sortingOrder >= held;
                if (r is SpriteRenderer s) DrawSprite(s, into, width, height, pixelsPerUnit, own ? left + MathF.Round(from.x * pixelsPerUnit) : left, own ? bottom + MathF.Round(from.y * pixelsPerUnit) : bottom);
                else if (r is TilemapRenderer t) t.Draw(into, width, height, pixelsPerUnit, left, bottom);
            }
            return into;
        }

        static void DrawSprite(SpriteRenderer r, Color32[] into, int width, int height, float ppu, float left, float bottom)
        {
            var sprite = r.sprite;
            if (sprite == null || r.color.a <= 0) return;
            var t = r.transform;
            var o = t.TransformPoint(Vector3.zero);
            var ax = t.TransformPoint(Vector3.right) - o;
            var ay = t.TransformPoint(Vector3.up) - o;
            float w = sprite.rect.width / sprite.pixelsPerUnit, h = sprite.rect.height / sprite.pixelsPerUnit;
            float px = sprite.pivot.x / sprite.pixelsPerUnit, py = sprite.pivot.y / sprite.pixelsPerUnit;
            float stepX = 1, stepY = 1;
            if (r.drawMode != SpriteDrawMode.Simple)
            {
                stepX = r.size.x / w;
                stepY = r.size.y / h;
                px *= stepX;
                py *= stepY;
                w = r.size.x;
                h = r.size.y;
            }
            bool tiled = r.drawMode == SpriteDrawMode.Tiled;
            Blit(sprite, r.color, r.flipX, r.flipY, tiled, stepX, stepY, w, h, px, py, o, ax, ay, into, width, height, ppu, left, bottom);
        }

        internal static void Blit(Sprite sprite, Color tint, bool flipX, bool flipY, bool tiled, float stepX, float stepY, float w, float h, float px, float py,
            Vector3 o, Vector3 ax, Vector3 ay, Color32[] into, int width, int height, float ppu, float left, float bottom)
        {
            float det = ax.x * ay.y - ax.y * ay.x;
            if (MathF.Abs(det) < 1e-9f) return;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                float u = (i & 1) * w - px, v = (i >> 1) * h - py;
                if (flipX) u = -u;
                if (flipY) v = -v;
                float x = (o.x + ax.x * u + ay.x * v) * ppu - left, y = (o.y + ax.y * u + ay.y * v) * ppu - bottom;
                x0 = MathF.Min(x0, x);
                y0 = MathF.Min(y0, y);
                x1 = MathF.Max(x1, x);
                y1 = MathF.Max(y1, y);
            }
            int fromX = Math.Max(0, (int)MathF.Floor(x0)), toX = Math.Min(width - 1, (int)MathF.Ceiling(x1));
            int fromY = Math.Max(0, (int)MathF.Floor(y0)), toY = Math.Min(height - 1, (int)MathF.Ceiling(y1));
            var data = sprite.texture.Data;
            int tw = sprite.texture.width, rw = (int)sprite.rect.width, rh = (int)sprite.rect.height, rx = (int)sprite.rect.x, ry = (int)sprite.rect.y;
            bool smooth = sprite.texture.filterMode != FilterMode.Point;
            for (int y = fromY; y <= toY; y++)
            {
                for (int x = fromX; x <= toX; x++)
                {
                    float wx = (x + 0.5f + left) / ppu - o.x, wy = (y + 0.5f + bottom) / ppu - o.y;
                    float u = (wx * ay.y - wy * ay.x) / det, v = (ax.x * wy - ax.y * wx) / det;
                    if (flipX) u = -u;
                    if (flipY) v = -v;
                    u = (u + px) / w;
                    v = (v + py) / h;
                    if (u < 0 || v < 0 || u >= 1 || v >= 1) continue;
                    if (tiled)
                    {
                        u = u * stepX % 1;
                        v = v * stepY % 1;
                    }
                    float a, cr, cg, cb;
                    if (smooth)
                    {
                        float fu = u * rw - 0.5f, fv = v * rh - 0.5f;
                        int iu = (int)MathF.Floor(fu), iv = (int)MathF.Floor(fv);
                        fu -= iu;
                        fv -= iv;
                        a = cr = cg = cb = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            var c = data[(ry + Mathf.Clamp(iv + (k >> 1), 0, rh - 1)) * tw + rx + Mathf.Clamp(iu + (k & 1), 0, rw - 1)];
                            float share = ((k & 1) == 1 ? fu : 1 - fu) * (k >> 1 == 1 ? fv : 1 - fv);
                            a += c.a * share;
                            cr += c.r * share;
                            cg += c.g * share;
                            cb += c.b * share;
                        }
                    }
                    else
                    {
                        var c = data[(ry + Math.Min(rh - 1, (int)(v * rh))) * tw + rx + Math.Min(rw - 1, (int)(u * rw))];
                        a = c.a;
                        cr = c.r;
                        cg = c.g;
                        cb = c.b;
                    }
                    a *= tint.a / 255f;
                    if (a <= 0) continue;
                    if (a > 1) a = 1;
                    ref var d = ref into[(height - 1 - y) * width + x];
                    d.r = Mix(d.r, cr * tint.r, a);
                    d.g = Mix(d.g, cg * tint.g, a);
                    d.b = Mix(d.b, cb * tint.b, a);
                }
            }
        }

        static byte Mix(byte under, float over, float a) => (byte)Math.Clamp(under + (over - under) * a + 0.5f, 0, 255);
    }
}

namespace UnityEngine.Tilemaps
{
    public class TileBase : ScriptableObject { }

    public class Tile : TileBase
    {
        public enum ColliderType { None, Sprite, Grid }
        public Sprite sprite { get; set; }
        public Color color { get; set; } = Color.white;
        public ColliderType colliderType { get; set; }
    }

    public sealed class Tilemap : Component
    {
        internal readonly Dictionary<(int X, int Y), Tile> Tiles = new Dictionary<(int, int), Tile>();
        internal readonly Dictionary<(int X, int Y), Color> Colors = new Dictionary<(int, int), Color>();
        public Color color { get; set; } = Color.white;

        public void SetTile(Vector3Int at, TileBase tile)
        {
            if (tile == null) Tiles.Remove((at.x, at.y));
            else Tiles[(at.x, at.y)] = (Tile)tile;
        }

        public void SetTiles(Vector3Int[] at, TileBase[] tiles)
        {
            for (int i = 0; i < at.Length; i++) SetTile(at[i], tiles[i]);
        }

        public void SetTilesBlock(BoundsInt at, TileBase[] tiles)
        {
            for (int y = 0; y < at.h; y++)
                for (int x = 0; x < at.w; x++) SetTile(new Vector3Int(at.xMin + x, at.yMin + y), tiles[y * at.w + x]);
        }

        public TileBase GetTile(Vector3Int at) => Tiles.TryGetValue((at.x, at.y), out var tile) ? tile : null;
        public bool HasTile(Vector3Int at) => Tiles.ContainsKey((at.x, at.y));
        public void SetColor(Vector3Int at, Color color) => Colors[(at.x, at.y)] = color;
        public void ClearAllTiles() => Tiles.Clear();
    }

    public sealed class TilemapRenderer : Renderer
    {
        public enum Mode { Chunk, Individual }
        public Mode mode { get; set; }

        internal void Draw(Color32[] into, int width, int height, float ppu, float left, float bottom)
        {
            var map = GetComponent<Tilemap>();
            var o = transform.position;
            for (int y = (int)MathF.Floor(bottom / ppu - o.y) - 1; y <= (bottom + height) / ppu - o.y + 1; y++)
            {
                for (int x = (int)MathF.Floor(left / ppu - o.x) - 1; x <= (left + width) / ppu - o.x + 1; x++)
                {
                    if (!map.Tiles.TryGetValue((x, y), out var tile) || tile.sprite == null) continue;
                    var s = tile.sprite;
                    var tint = map.color * tile.color * (map.Colors.TryGetValue((x, y), out var c) ? c : Color.white);
                    float unit = s.pixelsPerUnit;
                    // A tile's sprite sits by its pivot on the middle of its cell.
                    Scene.Blit(s, tint, false, false, false, 1, 1, s.rect.width / unit, s.rect.height / unit, s.pivot.x / unit, s.pivot.y / unit,
                        new Vector3(o.x + x + 0.5f, o.y + y + 0.5f), Vector3.right, Vector3.up, into, width, height, ppu, left, bottom);
                }
            }
        }
    }
}

namespace UnityEngine
{
    public sealed class Grid : Component { public Vector3 cellSize { get; set; } }
}

namespace UnityEngine.Rendering.Universal
{
    public sealed class Light2D : Behaviour
    {
        public enum LightType { Parametric, Freeform, Sprite, Point, Global }
        public LightType lightType { get; set; }
        public float intensity { get; set; }
        public Color color { get; set; }
    }
}

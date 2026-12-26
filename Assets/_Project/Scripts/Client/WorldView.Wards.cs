using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- The warden's wards on the screen (W2b, Docs/ClassW2/warden.md), in plain smooth shapes (their breaking, the
    // panes round a sign's bearer and the pips of a warden's wards are WorldView.W2b.cs): a wall is a sky-blue bar across the way, a circle a tinted disc with a bright rim, a
    // sign a ring round its bearer's feet, the sanctuary a gold-white disc (brighter while nothing reaches in), the net a
    // pale violet one. The less of a ward's health is left, the fainter it is drawn. ----
    sealed partial class WorldView
    {
        // For the playtests: wards drawn now, and of them walls, circles (seal, guardian, sanctuary, net) and signs.
        public int WardsShown { get; private set; }
        public int WallsShown { get; private set; }
        public int CirclesShown { get; private set; }
        public int SignsShown { get; private set; }
        // Monsters' shots stopped by a wall, as the view has heard of them (World.WardStoppedBurst).
        public int WardStops { get; private set; }

        static readonly Color WardBlue = new Color(0.49f, 0.78f, 0.94f);
        static readonly Color WardGold = new Color(1f, 0.92f, 0.62f);
        static readonly Color WardViolet = new Color(0.72f, 0.66f, 0.98f);

        readonly Dictionary<int, (SpriteRenderer Fill, SpriteRenderer Edge)> _wardViews = new Dictionary<int, (SpriteRenderer, SpriteRenderer)>();
        readonly HashSet<int> _wardSeen = new HashSet<int>();

        // Where a sign's bearer is drawn, so the ring keeps to their feet between snapshots.
        Vector3 BearerAt(int id, Vec2 fallback)
        {
            if (id == _client.PlayerId) return _self.Root.localPosition;
            return _others.TryGetValue(id, out var body) ? body.Root.localPosition : new Vector3(fallback.X, fallback.Y, 0);
        }

        void DrawWards()
        {
            _wardSeen.Clear();
            int walls = 0, circles = 0, signs = 0;
            foreach (var ward in _client.Wards())
            {
                _wardSeen.Add(ward.Id);
                if (!_wardViews.TryGetValue(ward.Id, out var view))
                {
                    view = (Renderer(_root.transform, "Ward", Shapes.Circle, Color.clear), Renderer(_root.transform, "Ward rim", Shapes.Ring, Color.clear));
                    _wardViews[ward.Id] = view;
                    var born = ward.Kind == WardKind.Wall ? (ward.At + ward.End) * 0.5f : ward.At;
                    _by = ByOf(ward.Owner);
                    AddFlash(new Vector3(born.X, born.Y, 0), Mathf.Max(0.6f, ward.Radius), ColorOf(ward.Kind), FlashKind.Impact);
                    _by = FxBy.None;
                }
                float strength = 0.45f + 0.55f * ward.Health / 100f;
                // Thinned with its owner's effects, but the rim always stays: what it guards must still be told.
                float inside = InkOf(ByOf(ward.Owner)), rim = InkOf(ByOf(ward.Owner), StandingFloor);
                var color = ColorOf(ward.Kind);
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 4 + ward.Id);
                var fill = view.Fill;
                var edge = view.Edge;
                fill.transform.localRotation = Quaternion.identity;
                edge.transform.localRotation = Quaternion.identity;
                switch (ward.Kind)
                {
                    case WardKind.Wall:
                    {
                        walls++;
                        var middle = (ward.At + ward.End) * 0.5f;
                        var along = ward.End - ward.At;
                        float length = Mathf.Max(0.2f, along.Length);
                        var turn = Quaternion.Euler(0, 0, Mathf.Atan2(along.Y, along.X) * Mathf.Rad2Deg);
                        fill.sprite = Shapes.Square;
                        fill.transform.localPosition = new Vector3(middle.X, middle.Y, 0);
                        fill.transform.localRotation = turn;
                        fill.transform.localScale = new Vector3(length, World.WallThickness, 1);
                        fill.color = new Color(color.r, color.g, color.b, 0.55f * strength * inside);
                        fill.sortingOrder = FootOrder(middle.Y);
                        // A bright core along it.
                        edge.sprite = Shapes.Square;
                        edge.transform.localPosition = new Vector3(middle.X, middle.Y, 0);
                        edge.transform.localRotation = turn;
                        edge.transform.localScale = new Vector3(length, 0.14f, 1);
                        edge.color = new Color(1, 1, 1, 0.85f * strength * pulse * rim);
                        edge.sortingOrder = FootOrder(middle.Y) + 1;
                        break;
                    }
                    case WardKind.Sign:
                    {
                        signs++;
                        SignGlow(ward);
                        var at = BearerAt(ward.Bearer, ward.At);
                        float size = World.PlayerRadius * 2 + 0.7f;
                        fill.sprite = Shapes.Circle;
                        fill.transform.localPosition = at;
                        fill.transform.localScale = new Vector3(size, size, 1);
                        fill.color = new Color(color.r, color.g, color.b, 0.2f * strength * inside);
                        fill.sortingOrder = 32;
                        edge.sprite = Shapes.Ring;
                        edge.transform.localPosition = at;
                        edge.transform.localScale = new Vector3(size, size, 1);
                        edge.color = new Color(color.r, color.g, color.b, 0.9f * strength * pulse * rim);
                        edge.sortingOrder = 33;
                        break;
                    }
                    default:
                    {
                        circles++;
                        float size = Mathf.Max(0.5f, ward.Radius * 2);
                        var at = new Vector3(ward.At.X, ward.At.Y, 0);
                        fill.sprite = Shapes.Circle;
                        fill.transform.localPosition = at;
                        fill.transform.localScale = new Vector3(size, size, 1);
                        fill.color = new Color(color.r, color.g, color.b, (ward.Kind == WardKind.Sanctuary ? 0.26f : 0.16f) * strength * inside);
                        fill.sortingOrder = 32;
                        edge.sprite = Shapes.Ring;
                        edge.transform.localPosition = at;
                        edge.transform.localScale = new Vector3(size, size, 1);
                        edge.color = new Color(color.r, color.g, color.b, 0.8f * strength * pulse * rim);
                        edge.sortingOrder = 33;
                        break;
                    }
                }
            }
            foreach (var id in _wardViews.Keys.Where(id => !_wardSeen.Contains(id)).ToList())
            {
                var gone = _wardViews[id];
                Object.Destroy(gone.Fill.gameObject);
                Object.Destroy(gone.Edge.gameObject);
                _wardViews.Remove(id);
            }
            DrawWardPips(_client.Wards());
            WardsShown = _wardSeen.Count;
            WallsShown = walls;
            CirclesShown = circles;
            SignsShown = signs;
        }

        static Color ColorOf(WardKind kind) => kind switch
        {
            WardKind.Sanctuary => WardGold,
            WardKind.Net => WardViolet,
            _ => WardBlue,
        };

        // A ward broken (SimEventType.Burst with World.WardBrokenBurst) shatters in blue; a monster's shot stopped by a wall (World.WardStoppedBurst) sparks.
        void WardBurst(int amount, Vec2 position)
        {
            var at = new Vector3(position.X, position.Y, 0);
            if (amount == World.WardBrokenBurst)
            {
                AddFlash(at, 1f, WardBlue, FlashKind.Burst);
                WardBroke(at);
                Hear(Sound.Boom, at, 0.5f);
            }
            else
            {
                WardStops++;
                AddFlash(at, 0.4f, Color.white, FlashKind.Impact);
            }
        }
    }
}

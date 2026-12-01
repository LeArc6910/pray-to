using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // BE7: the fog wall of a fight under way (BE1, World.ShutOut). While a boss of the open world is awake, pale mist
    // in its colour stands round the edge of its arena, so those kept out see what keeps them. A lair's door is shut
    // instead, so a pocket's boss has none.
    sealed partial class WorldView
    {
        sealed class FogRing
        {
            public GameObject Root;
            public List<SpriteRenderer> Wisps = new List<SpriteRenderer>();
            public Color Tint;
            public float Shown;
            public bool Seen;
            public ArenaShape Shape;
            public float Looked;
        }

        readonly Dictionary<int, FogRing> _fogRings = new Dictionary<int, FogRing>();

        // For the playtests: how many wisps of fog wall stand now.
        public int FogWallShown => _fogRings.Values.Where(r => r.Shown > 0.05f).Sum(r => r.Wisps.Count);

        const float FogFadeSeconds = 0.6f;
        const float FogAlpha = 0.5f;
        const float FogLookSeconds = 2;

        // For the playtests: where the first wisp stands.
        public Vec2? FogWallAt => _fogRings.Values.Where(r => r.Wisps.Count > 0).Select(r => (Vec2?)new Vec2(r.Wisps[0].transform.localPosition.x, r.Wisps[0].transform.localPosition.y)).FirstOrDefault();

        static Color FogTint(string boss) => boss switch
        {
            "cave_warden" => new Color(0.72f, 0.80f, 0.70f),
            "crystal_queen" => new Color(0.62f, 0.86f, 1.00f),
            "antlion" => new Color(0.92f, 0.80f, 0.56f),
            "mad_general" => new Color(0.92f, 0.46f, 0.40f),
            "tide_serpent" => new Color(0.42f, 0.84f, 0.84f),
            "shrine_samurai" => new Color(0.96f, 0.76f, 0.82f),
            "lava_titan" => new Color(1.00f, 0.56f, 0.30f),
            "void_lord" => new Color(0.70f, 0.50f, 0.96f),
            "crown_wraith" => new Color(0.66f, 0.76f, 1.00f),
            _ => new Color(0.80f, 0.84f, 0.90f),
        };

        void DrawFogWalls(List<EntityView> bosses)
        {
            foreach (var ring in _fogRings.Values) ring.Seen = false;
            foreach (var boss in bosses)
            {
                if (boss.BossState == BossState.Dormant || _client.Map.InPocket(boss.Position)) continue;
                if (!_fogRings.TryGetValue(boss.Id, out var ring))
                {
                    var shape = FogShape(boss.Position);
                    if (shape == null) continue;
                    ring = _fogRings[boss.Id] = RaiseFog(boss, shape);
                }
                ring.Seen = true;
                // A wall dug through opens a new way in: the ring is looked over again now and then.
                if (Time.time - ring.Looked > FogLookSeconds) PlaceFog(ring);
            }
            float step = Time.deltaTime / FogFadeSeconds;
            foreach (int id in _fogRings.Keys.ToList())
            {
                var ring = _fogRings[id];
                ring.Shown = Mathf.Clamp01(ring.Shown + (ring.Seen ? step : -step));
                if (!ring.Seen && ring.Shown <= 0)
                {
                    Object.Destroy(ring.Root);
                    _fogRings.Remove(id);
                    continue;
                }
                for (int k = 0; k < ring.Wisps.Count; k++)
                {
                    var wisp = ring.Wisps[k];
                    int frame = Mathf.FloorToInt(Time.time * 3 + k * 0.37f) % GroundArt.Frames, variant = k % 3;
                    wisp.sprite = Sprites.Get($"fx/fogwall/{variant}/{frame}", () => GroundArt.FogWall(frame, variant), new Vector2(0.5f, GroundArt.FogPivot));
                    float breath = 0.85f + 0.15f * Mathf.Sin(Time.time * 1.3f + k * 0.9f);
                    wisp.color = new Color(ring.Tint.r, ring.Tint.g, ring.Tint.b, FogAlpha * ring.Shown * breath);
                }
            }
        }

        // The arena a boss fights on: the one that holds it, or the nearest it has stepped a little out of.
        ArenaShape FogShape(Vec2 at)
        {
            ArenaShape best = null;
            float bestAway = 6;
            foreach (var shape in _client.ArenaShapes)
            {
                if (shape.Holds(at, 0)) return shape;
                float away = Vec2.Distance(shape.Middle, at) - shape.Span;
                if (away < bestAway) (best, bestAway) = (shape, away);
            }
            return best;
        }

        // A wisp on each open tile just outside the arena (every other one, the wisps are wider than a tile). Rock
        // round an arena needs none: only the ways in stand in fog.
        FogRing RaiseFog(EntityView boss, ArenaShape shape)
        {
            var ring = new FogRing { Root = new GameObject("FogWall"), Tint = FogTint(boss.Boss.Id), Shape = shape };
            ring.Root.transform.SetParent(_root.transform, false);
            PlaceFog(ring);
            return ring;
        }

        void PlaceFog(FogRing ring)
        {
            ring.Looked = Time.time;
            var shape = ring.Shape;
            var map = _client.Map;
            var (x0, y0, x1, y1) = shape.Box;
            int used = 0;
            for (int y = y0 - 1; y <= y1 + 1; y++)
                for (int x = x0 - 1; x <= x1 + 1; x++)
                {
                    if (!map.InBounds(x, y) || map.IsSolid(x, y) || Inside(shape, x, y)) continue;
                    if (!Inside(shape, x - 1, y) && !Inside(shape, x + 1, y) && !Inside(shape, x, y - 1) && !Inside(shape, x, y + 1)) continue;
                    if (((x + y) & 1) != 0 && !Lone(shape, map, x, y)) continue;
                    if (used == ring.Wisps.Count) ring.Wisps.Add(Renderer(ring.Root.transform, "Wisp", null, Color.clear));
                    var wisp = ring.Wisps[used++];
                    wisp.transform.localPosition = new Vector3(x + 0.5f, y + 0.5f, 0);
                    wisp.sortingOrder = FootOrder(y + 0.2f);
                }
            for (int k = ring.Wisps.Count - 1; k >= used; k--)
            {
                Object.Destroy(ring.Wisps[k].gameObject);
                ring.Wisps.RemoveAt(k);
            }
        }

        static bool Inside(ArenaShape shape, int x, int y) => shape.Holds(new Vec2(x + 0.5f, y + 0.5f), 0);

        // A gap one tile wide (a doorway through a wall) keeps its wisp whichever colour of the board it is on.
        static bool Lone(ArenaShape shape, TileMap map, int x, int y)
        {
            int open = 0;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dy != 0) && map.InBounds(x + dx, y + dy) && !map.IsSolid(x + dx, y + dy) && !Inside(shape, x + dx, y + dy)) open++;
            return open <= 2;
        }
    }
}

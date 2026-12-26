using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // BE7: the fog wall of a fight under way (BE1, World.ShutOut). While a boss is awake, pale mist in its colour
    // stands round the edge of its arena, so those kept out see what keeps them. In a lair it stands in the way in from
    // the entry room: a picture only, since what keeps others out there is the shut door (World.EnterDungeon).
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
            // A lair's inner walls that break as its boss's phase does: once open they are no way in.
            public HashSet<(int, int)> Broken = new HashSet<(int, int)>();
            public float Looked;
        }

        readonly Dictionary<int, FogRing> _fogRings = new Dictionary<int, FogRing>();

        // For the playtests: how many wisps of fog wall stand now.
        public int FogWallShown => _fogRings.Values.Where(r => r.Shown > 0.05f).Sum(r => r.Wisps.Count);

        const float FogFadeSeconds = 0.6f;
        // The wisp is drawn half see-through already (its densest pixels 205 of 255), so the wall is near whole: at 0.5
        // it showed a quarter of its tint at best and could not be told from the cave floor (2026-12-01).
        const float FogAlpha = 0.9f;
        // A ring with no more than this many tiles just outside is an arena walled by rock with a few ways in: those
        // stand thick in fog, every tile and FogDeep tiles down the way, so a doorway reads as shut.
        const int FogFewWays = 14, FogDeep = 3;
        const float FogLookSeconds = 2;

        // For the playtests: the wisp nearest a spot, and the middle of its arena (to look at it from inside).
        public (Vec2 At, Vec2 Middle)? FogWallNear(Vec2 from) => _fogRings.Values
            .SelectMany(r => r.Wisps.Select(w => (At: new Vec2(w.transform.localPosition.x, w.transform.localPosition.y), r.Shape.Middle)))
            .OrderBy(w => Vec2.Distance(w.At, from)).Select(w => ((Vec2 At, Vec2 Middle)?)w).FirstOrDefault();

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
            "gate_twins" or "gate_twins_ember" => new Color(0.74f, 0.88f, 0.98f),
            "royal_colossus" => new Color(0.96f, 0.82f, 0.52f),
            "hero_kyle" => new Color(0.98f, 0.82f, 0.78f),
            "fallen_apostle" => new Color(0.66f, 0.56f, 0.94f),
            "void_devourer" => new Color(0.44f, 0.62f, 0.98f),
            "plague_marshal" => new Color(0.72f, 0.86f, 0.42f),
            "red_dragon" => new Color(1.00f, 0.46f, 0.30f),
            "black_hydra" => new Color(0.36f, 0.72f, 0.68f),
            "old_demon_king" => new Color(0.58f, 0.38f, 0.90f),
            _ => new Color(0.80f, 0.84f, 0.90f),
        };

        void DrawFogWalls(List<EntityView> bosses)
        {
            foreach (var ring in _fogRings.Values) ring.Seen = false;
            foreach (var boss in bosses)
            {
                if (boss.BossState == BossState.Dormant) continue;
                if (!_fogRings.TryGetValue(boss.Id, out var ring))
                {
                    var shape = FogShape(boss.Position);
                    if (shape == null) continue;
                    // Two bosses on one ground (the gate twins) stand in one fog.
                    ring = _fogRings.Values.FirstOrDefault(r => r.Shape == shape);
                    if (ring == null) ring = _fogRings[boss.Id] = RaiseFog(boss, shape);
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
        // A lair's is not among the world's arenas: it comes with the lair.
        ArenaShape FogShape(Vec2 at)
        {
            if (_client.Map.InPocket(at)) return _client.GroundAt(at);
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
        // round an arena needs none: only the ways in stand in fog, and those thick (FogFewWays).
        FogRing RaiseFog(EntityView boss, ArenaShape shape)
        {
            var ring = new FogRing { Root = new GameObject("FogWall"), Tint = FogTint(boss.Boss.Id), Shape = shape };
            ring.Root.transform.SetParent(_root.transform, false);
            if (_client.Map.InPocket(boss.Position) && _client.DungeonAt(boss.Position) is DungeonInstance lair)
                ring.Broken.UnionWith(lair.Layout.Shifts.Select(t => (t.X, t.Y)));
            PlaceFog(ring);
            // The fog standing up is heard where the boss is, if any of it stands (BE7).
            if (ring.Wisps.Count > 0)
            {
                Hear(Sound.FogWall, new Vector3(boss.Position.X, boss.Position.Y, 0), 0.8f);
                _fogSounds++;
            }
            return ring;
        }

        void PlaceFog(FogRing ring)
        {
            ring.Looked = Time.time;
            var shape = ring.Shape;
            var map = _client.Map;
            var (x0, y0, x1, y1) = shape.Box;
            bool Open(int x, int y) => map.InBounds(x, y) && !map.IsSolid(x, y) && !Inside(shape, x, y) && !ring.Broken.Contains((x, y));
            // The open tiles just outside, touching the arena side on.
            var rim = new List<(int X, int Y)>();
            for (int y = y0 - 1; y <= y1 + 1; y++)
                for (int x = x0 - 1; x <= x1 + 1; x++)
                    if (Open(x, y) && (Inside(shape, x - 1, y) || Inside(shape, x + 1, y) || Inside(shape, x, y - 1) || Inside(shape, x, y + 1)))
                        rim.Add((x, y));
            var spots = new List<(int X, int Y)>();
            if (rim.Count <= FogFewWays)
            {
                // Walled round: fill each way in, FogDeep tiles down it.
                var seen = new HashSet<(int, int)>(rim);
                var front = new List<(int X, int Y)>(rim);
                spots.AddRange(rim);
                for (int depth = 1; depth < FogDeep; depth++)
                {
                    var next = new List<(int X, int Y)>();
                    foreach (var (x, y) in front)
                        foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                            if (Open(nx, ny) && seen.Add((nx, ny))) next.Add((nx, ny));
                    spots.AddRange(next);
                    front = next;
                }
            }
            else
                foreach (var (x, y) in rim)
                    if (((x + y) & 1) == 0 || Lone(shape, map, x, y)) spots.Add((x, y));
            int used = 0;
            foreach (var (x, y) in spots)
            {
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

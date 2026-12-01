using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Where the stars fell (Docs/LevelCap60.md LC2): once the void lord is down (the world's ProgressLevel reaches
    // StarfallLevel, the start of chapter 6) stars fall into one deep room each of the void abyss, the ice caves and the
    // mushroom forest. The rock round each such room turns in places to stardust veins, and its packs are the star
    // monsters' (packs.csv place "starfall"), led by an elite every day. The rooms are picked from the world's own rooms
    // by its seed, so the map the generator made does not change (no generator version) and worlds made before this
    // get them too; the veins are tile changes like any dug or built tile, saved and sent to clients as those are.
    public sealed partial class World
    {
        // The progress level (a boss's drop level) at which the stars fall: the void lord's.
        public const int StarfallLevel = 40;
        // Only rooms this deep or deeper (ZoneLevelAt), else the biome's deepest.
        public const int StarfallZone = 4;
        // The biomes a star falls into, one room each.
        public static readonly Biome[] StarfallBiomes = { Biome.Abyss, Biome.Ice, Biome.Mushroom };
        // packs.csv place of the star monsters' packs.
        public const string StarfallPlace = "starfall";
        // Of the rock tiles touching a site's floor within its radius plus this, how many in a hundred turn to stardust.
        public const int StarfallReach = 2;
        public const int StarfallVeinPercent = 40;

        readonly List<RoomNode> _starfallRooms = new List<RoomNode>();

        // Whether the stars have fallen in this world (saved, WorldSave format 18).
        public bool StarsFallen { get; private set; }

        // The rooms where the stars fall (or fell): empty in a world of caves.
        public IReadOnlyList<RoomNode> StarfallRooms => _starfallRooms;

        public bool IsStarfallRoom(RoomNode room) => room != null && _starfallRooms.Contains(room);

        // Whether a spot is within a site where the stars have fallen.
        public bool InStarfall(Vec2 at) => StarsFallen && _starfallRooms.Any(r => Vec2.Distance(at, r.Center) <= r.Radius + StarfallReach);

        void SetStarfall(RoomGraph rooms)
        {
            _starfallRooms.Clear();
            if (rooms == null) return;
            foreach (var biome in StarfallBiomes)
            {
                var own = _packRooms.Where(n => n.Biome == biome).ToList();
                if (own.Count == 0) continue;
                var deep = own.Where(n => ZoneLevelAt(n.Center) >= StarfallZone).ToList();
                if (deep.Count == 0)
                {
                    int deepest = own.Max(n => ZoneLevelAt(n.Center));
                    deep = own.Where(n => ZoneLevelAt(n.Center) == deepest).ToList();
                }
                // Not a room whose middle a waypoint or a road keeps clear of packs (Clear): its camp would have no
                // ground, as long as the biome has another.
                var open = deep.Where(n => !NearRoad(n.X, n.Y)).ToList();
                if (open.Count > 0) deep = open;
                var random = new GameRandom(_forageSeed + (ulong)biome * 0x9E3779B97F4A7C15UL, stream: 61);
                _starfallRooms.Add(deep.OrderBy(n => n.Index).ElementAt(random.Next(deep.Count)));
            }
        }

        // Called every step: the stars fall once the progress level reaches StarfallLevel.
        void CheckStarfall()
        {
            if (StarsFallen || ProgressLevel < StarfallLevel || _starfallRooms.Count == 0) return;
            FallStars();
        }

        // The stars fall now: the rock round each site turns to stardust in places, its packs are mustered anew as the
        // star monsters', and everyone is told.
        internal void FallStars()
        {
            if (StarsFallen) return;
            StarsFallen = true;
            foreach (var room in _starfallRooms)
            {
                foreach (var (x, y) in StarfallVeins(room)) SetTile(x, y, TileType.StardustOre);
                // Today's packs there go; the star monsters come in their place (World.Muster).
                foreach (var pack in _roomPacks.Values.Where(p => p.Room == room && !p.Active)) pack.Day = -1;
                _events.Add(new SimEvent(SimEventType.Starfall, 0, 0, _starfallRooms.Count, position: room.Center));
            }
        }

        // The rock a star turns to stardust at a site: rock (or a room's wall) touching floor, within its radius plus
        // StarfallReach of its middle, by each tile's own hash. A big round room has little rock that near, and a small
        // room may open into a wide cave, so when that gives fewer than StarfallMinVeins the touching rock further out
        // (up to StarfallSearch past the radius) comes next, nearest first; and if the room has still too little rock
        // round it, the star's shards lie on its open floor (tiles with floor all round, so no way is shut).
        public const int StarfallMinVeins = 12;
        public const int StarfallSearch = 8;

        List<(int X, int Y)> StarfallVeins(RoomNode room)
        {
            var veins = new List<(int, int)>();
            var further = new List<(int X, int Y, float Distance, uint Hash)>();
            var open = new List<(int X, int Y, uint Hash)>();
            int reach = room.Radius + StarfallReach, search = room.Radius + StarfallSearch;
            for (int y = room.Y - search; y <= room.Y + search; y++)
            {
                for (int x = room.X - search; x <= room.X + search; x++)
                {
                    if (!Map.InBounds(x, y) || Map.IsEdge(x, y)) continue;
                    float distance = Vec2.Distance(TileMap.Center(x, y), room.Center);
                    if (distance > search) continue;
                    ulong seed = unchecked(_forageSeed * 0xBF58476D1CE4E5B9UL + (ulong)(y * Map.Width + x) * 0x94D049BB133111EBUL);
                    uint hash = new GameRandom(seed, stream: 62).NextUInt();
                    var type = Map[x, y];
                    if (type == TileType.Floor)
                    {
                        if (distance >= 2 && distance <= room.Radius - 1 && FloorAllRound(x, y)) open.Add((x, y, hash));
                        continue;
                    }
                    if (type != TileType.Wall && !TileMap.IsRoomWall(type)) continue;
                    if (!TouchesFloor(x, y)) continue;
                    if (distance <= reach && (int)(hash % 100) < StarfallVeinPercent) veins.Add((x, y));
                    else further.Add((x, y, distance, hash));
                }
            }
            foreach (var t in further.OrderBy(t => t.Distance).ThenBy(t => t.Hash))
            {
                if (veins.Count >= StarfallMinVeins) break;
                veins.Add((t.X, t.Y));
            }
            // Shards on the floor: no two side by side, so each stands alone in the open.
            foreach (var t in open.OrderBy(t => t.Hash))
            {
                if (veins.Count >= StarfallMinVeins) break;
                if (veins.Any(v => Math.Abs(v.Item1 - t.X) <= 1 && Math.Abs(v.Item2 - t.Y) <= 1)) continue;
                veins.Add((t.X, t.Y));
            }
            return veins;
        }

        bool FloorAllRound(int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (!Map.InBounds(x + dx, y + dy) || Map[x + dx, y + dy] != TileType.Floor) return false;
            return true;
        }

        bool TouchesFloor(int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dy != 0) && Map.InBounds(x + dx, y + dy) && Map[x + dx, y + dy] == TileType.Floor) return true;
            return false;
        }

        // A world loaded from a save: whether its stars had fallen (the veins come back with its changed tiles).
        internal void RestoreStarfall(bool fallen) => StarsFallen = fallen;
    }
}

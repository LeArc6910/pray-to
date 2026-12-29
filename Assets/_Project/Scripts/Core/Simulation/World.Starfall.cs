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
    // A second, greater star falls the same way once Kyle's trial is passed (LC7, GreatStarLevel): into the sand, the
    // lake and the lava, with orichalcum veins and its own monsters (packs.csv place "greatstar").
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

        // The great star (LC7): the progress level of Kyle's trial (the last boss of the sixth step), its biomes and packs.
        public const int GreatStarLevel = 54;
        public static readonly Biome[] GreatStarBiomes = { Biome.Sand, Biome.Lake, Biome.Lava };
        public const string GreatStarPlace = "greatstar";
        // SimEventType.Starfall's Target: which fell.
        public const int FirstStar = 0;
        public const int GreatStar = 1;

        readonly List<RoomNode> _starfallRooms = new List<RoomNode>();
        readonly List<RoomNode> _greatStarRooms = new List<RoomNode>();

        // Whether the stars have fallen in this world (saved, WorldSave format 18).
        public bool StarsFallen { get; private set; }

        // The rooms where the stars fall (or fell): empty in a world of caves.
        public IReadOnlyList<RoomNode> StarfallRooms => _starfallRooms;

        public bool IsStarfallRoom(RoomNode room) => room != null && _starfallRooms.Contains(room);

        // Whether the great star has fallen (saved, WorldSave format 20), and where it falls.
        public bool GreatStarFallen { get; private set; }

        public IReadOnlyList<RoomNode> GreatStarRooms => _greatStarRooms;

        // Whether a spot is within a site where the stars have fallen.
        public bool InStarfall(Vec2 at) => StarsFallen && Near(_starfallRooms, at);

        public bool InGreatStar(Vec2 at) => GreatStarFallen && Near(_greatStarRooms, at);

        static bool Near(List<RoomNode> rooms, Vec2 at) => rooms.Any(r => Vec2.Distance(at, r.Center) <= r.Radius + StarfallReach);

        // The packs' place of a fallen star's site there, or null (World.PackChoices).
        string StarPlace(Vec2 at) => InStarfall(at) ? StarfallPlace : InGreatStar(at) ? GreatStarPlace : null;

        // Whether a star has fallen into the room: an elite leads its packs every day.
        bool StarFellIn(RoomNode room) => StarsFallen && _starfallRooms.Contains(room) || GreatStarFallen && _greatStarRooms.Contains(room);

        // The newest ore a star has brought, or null before any: what the deepest vaults and dungeon pay in besides.
        public string StarOre => GreatStarFallen ? "orichalcum_ore" : StarsFallen ? "stardust_ore" : null;

        void SetStarfall(RoomGraph rooms)
        {
            _starfallRooms.Clear();
            _greatStarRooms.Clear();
            if (rooms == null) return;
            PickStarRooms(StarfallBiomes, _starfallRooms);
            PickStarRooms(GreatStarBiomes, _greatStarRooms);
        }

        void PickStarRooms(Biome[] biomes, List<RoomNode> picked)
        {
            foreach (var biome in biomes)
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
                picked.Add(deep.OrderBy(n => n.Index).ElementAt(random.Next(deep.Count)));
            }
        }

        // Called every step: the stars fall once the progress level reaches StarfallLevel, the great star at GreatStarLevel.
        void CheckStarfall()
        {
            if (!StarsFallen && ProgressLevel >= StarfallLevel && _starfallRooms.Count > 0) FallStars();
            if (!GreatStarFallen && ProgressLevel >= GreatStarLevel && _greatStarRooms.Count > 0) FallGreatStar();
        }

        // The stars fall now: the rock round each site turns to stardust in places, its packs are mustered anew as the
        // star monsters', and everyone is told.
        internal void FallStars()
        {
            if (StarsFallen) return;
            StarsFallen = true;
            Fall(_starfallRooms, TileType.StardustOre, FirstStar);
        }

        internal void FallGreatStar()
        {
            if (GreatStarFallen) return;
            GreatStarFallen = true;
            Fall(_greatStarRooms, TileType.OrichalcumOre, GreatStar);
        }

        void Fall(List<RoomNode> rooms, TileType ore, int star)
        {
            foreach (var room in rooms)
            {
                foreach (var (x, y) in StarfallVeins(room)) SetTile(x, y, ore);
                // Today's packs there go; the star monsters come in their place (World.Muster).
                foreach (var pack in _roomPacks.Values.Where(p => p.Room == room && !p.Active)) pack.Day = -1;
                _events.Add(new SimEvent(SimEventType.Starfall, 0, star, rooms.Count, position: room.Center));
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
        internal void RestoreStarfall(bool fallen, bool great)
        {
            StarsFallen = fallen;
            GreatStarFallen = great;
        }
    }
}

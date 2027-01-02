using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Game.Core
{
    // A world as its host saves it: the seed to rebuild the caves from, the tiles players changed since, the crops
    // and how long they had grown, what the chests and machines hold, and how far the bosses have moved drops on. Monsters, ground loot and half-dug
    // walls are not kept. Tiles and crops are written by name, so a save still reads after the sheets change.
    // SavedAt is given by the caller (Core never reads the clock) and lets crops grow for the time the world was
    // closed. See Docs/Saving.md.
    public sealed class WorldSave
    {
        internal const string Magic = "PTWO";
        // 2 added chests, 3 machines, 4 whether each crop was watered, 5 beds and their owners.
        // 6: a filter's chosen material on each machine. 7: the world's clock (Calendar), and crops as how far they have
        // grown and the water they have left (Docs/Time.md). 8: the highest void rift tier it may open. 9: the base
        // defense level and the day it was last defended (Docs/Defense.md).
        // 10 (2026-11-09): each machine ends with an animal house's affection and the day it was last petted.
        // 11 (2026-11-09): locked doors and their owners, after the beds.
        // 12 (2026-11-21): which generator made the map, after its size (Docs/WorldRework.md 옛 월드).
        // 13 (2026-11-22): the things to find in the rooms (World.Pois.cs, Docs/WorldRework.md 저장과 통신): the chests and
        // carts opened, by index, the day each player last prayed at each shrine and the camp each last rested at, after
        // the locks.
        // 14 (2026-11-22): the minecart lines mended (World.Travel.cs, Docs/WorldRework.md 광차, 묶음 3c), by index, last.
        // 15 (2026-11-22): how often each dungeon gate has been entered (World.DungeonEntries, 묶음 5a), by gate index, last.
        // The dungeons themselves are not kept: the pocket's rows are never written (World.SavedTiles holds the world's).
        // 16 (2026-11-22): each dungeon's record by its key (World.DungeonRecords, 묶음 5b) in place of 15's counts by gate:
        // how often it was entered, its fastest run in seconds, the day of its last run and how many runs, last.
        // 17 (2026-11-25, Docs/TitleRework.md 4-2): when it was made (seconds since 1970, from the caller), the seconds
        // played in it, and the biomes its players have stood in (BiomeVisits), in the head after SavedAt, so the world
        // list reads them without the rest (ReadSummary).
        // 18 (2026-12-01, Docs/LevelCap60.md LC2): whether the stars have fallen (World.StarsFallen), last. Before it, a
        // world whose progress level reached 40 has them fall again when it loads (the veins come as new tile changes).
        // 19 (2026-12-03, Docs/Difficulty.md 난이도 고르기): the world's difficulty (WorldDifficulty) as a byte, at the end of
        // the head after the progress level, so the world list shows it. Before it, a world is easy.
        // 20 (2026-12-29, Docs/LevelCap60.md LC7): whether the great star has fallen (World.GreatStarFallen), last. Before it,
        // a world whose progress level reached 54 has it fall when it loads.
        // 21 (2027-01-02): a weapon in a chest keeps its enchant (SavedItems), as in format 33 of a character.
        // 22: the core in a piece of gear in a chest (SavedItems), as in format 34 of a character.
        public const int FormatVersion = 22;
        public const int EnchantVersion = 21;
        // The core in a piece of gear, by its id.
        public const int CoreVersion = 22;
        // How long each crop took to grow before format 7, in seconds, so a crop from then comes back as far along.
        static readonly Dictionary<string, float> SecondsBeforeDays = new Dictionary<string, float>
        {
            ["mushroom"] = 180,
            ["fire_pepper"] = 240,
            ["glow_cap"] = 200,
            ["frost_berry"] = 240,
            ["star_melon"] = 300,
        };

        WorldSave(
            ulong seed,
            long savedAt,
            long clock,
            int riftTier,
            int progressLevel,
            List<TileChange> tiles,
            List<(CropDefinition Crop, int X, int Y, long Grown, long WetLeft)> crops,
            List<(int X, int Y, Inventory Contents)> chests,
            List<SavedMachine> machines,
            List<string> warnings,
            List<(int X, int Y, string Owner)> beds = null,
            int defenseLevel = 1,
            int defenseDay = 0,
            List<(int X, int Y, string Owner)> locks = null)
        {
            Locks = locks ?? new List<(int, int, string)>();
            OpenedPois = new List<int>();
            Prayers = new List<(string, int, int)>();
            LastCamps = new List<(string, int)>();
            FixedRails = new List<int>();
            DungeonEntries = new List<(int, int)>();
            DungeonRecords = new List<DungeonRecord>();
            DefenseLevel = defenseLevel;
            DefenseDay = defenseDay;
            Beds = beds ?? new List<(int, int, string)>();
            Chests = chests;
            Machines = machines;
            Seed = seed;
            SavedAt = savedAt;
            Clock = clock;
            RiftTier = riftTier;
            ProgressLevel = progressLevel;
            Tiles = tiles;
            Crops = crops;
            Warnings = warnings;
        }

        public ulong Seed { get; }
        // The map's size when it was made: a world saved before the bigger map (2026-11-11) goes on at its own size.
        public int Width { get; private set; } = WorldGenerator.DefaultSize;
        public int Height { get; private set; } = WorldGenerator.DefaultSize;
        // Which generator made the map (WorldGenerator.CaveVersion, RoomVersion): a world saved before there were two
        // is the caves of version 1, and goes on as them.
        public int Generator { get; private set; } = WorldGenerator.CaveVersion;
        // How hard the world is (World.Difficulty.cs); easy for a save from before format 19.
        public WorldDifficulty Difficulty { get; private set; }
        // Seconds since 1970 when it was saved, as the caller counted them: when it was last played. Nothing grows by it: a
        // closed world waits.
        public long SavedAt { get; }
        // When it was made (seconds since 1970, from the caller; 0 for a save from before format 17), the seconds played in
        // it while hosted, and the biomes its players have stood in (BiomeVisits; none known before format 17).
        public long CreatedAt { get; private set; }
        public double PlayedSeconds { get; private set; }
        public int Visited { get; private set; }
        // The world's clock (Calendar); 0, the first morning, for a save from before days.
        public long Clock { get; }
        // 1 for a save from before rifts.
        public int RiftTier { get; }
        // 1 and 0 (never) for a save from before base defense.
        public int DefenseLevel { get; }
        public int DefenseDay { get; }
        public int ProgressLevel { get; }
        public IReadOnlyList<TileChange> Tiles { get; }
        // How many ticks each crop had grown, and the ticks of water it had left.
        public IReadOnlyList<(CropDefinition Crop, int X, int Y, long Grown, long WetLeft)> Crops { get; }
        public IReadOnlyList<(int X, int Y, Inventory Contents)> Chests { get; }
        // Whose bed is where, by player name.
        public IReadOnlyList<(int X, int Y, string Owner)> Beds { get; }
        // Whose lock is on which door (World.LockDoor), by player name.
        public IReadOnlyList<(int X, int Y, string Owner)> Locks { get; }
        public IReadOnlyList<SavedMachine> Machines { get; }
        // The chests and carts opened (World.OpenedPois), the shrines prayed at by name and day, and each name's last
        // camp; all empty for a save from before format 13.
        public IReadOnlyList<int> OpenedPois { get; private set; }
        public IReadOnlyList<(string Name, int Poi, int Day)> Prayers { get; private set; }
        public IReadOnlyList<(string Name, int Poi)> LastCamps { get; private set; }
        // The minecart lines mended (World.FixedRails); empty for a save from before format 14.
        public IReadOnlyList<int> FixedRails { get; private set; }
        // How often each dungeon gate was entered, by gate index: only a save of format 15 has these.
        public IReadOnlyList<(int Gate, int Entered)> DungeonEntries { get; private set; }
        // Each dungeon's record (World.DungeonRecords); empty for a save from before format 16.
        public IReadOnlyList<DungeonRecord> DungeonRecords { get; private set; }
        // Whether the stars have fallen (World.Starfall.cs); false for a save from before format 18.
        public bool StarsFallen { get; private set; }
        // And whether the great star has (World.GreatStarFallen); false before format 20.
        public bool GreatStarFallen { get; private set; }

        public sealed class SavedMachine
        {
            internal SavedMachine(int x, int y, int direction, int timer, MaterialDefinition carried, float progress,
                List<(MaterialDefinition, int)> input, List<(MaterialDefinition, int)> output, IReadOnlyList<MaterialDefinition> settings = null,
                Recipe recipe = null, int affection = 0, int pettedDay = -1)
            {
                Affection = affection;
                PettedDay = pettedDay;
                Settings = settings ?? Array.Empty<MaterialDefinition>();
                Recipe = recipe;
                X = x;
                Y = y;
                Direction = direction;
                Timer = timer;
                Carried = carried;
                Progress = progress;
                Input = input;
                Output = output;
            }

            public int X { get; }
            public int Y { get; }
            public int Direction { get; }
            public int Timer { get; }
            public MaterialDefinition Carried { get; }
            public float Progress { get; }
            public IReadOnlyList<(MaterialDefinition Material, int Count)> Input { get; }
            // A filter's chosen material, or null.
            // A filter's materials.
            public IReadOnlyList<MaterialDefinition> Settings { get; }
            // An assembler's recipe, or null.
            public Recipe Recipe { get; }
            public IReadOnlyList<(MaterialDefinition Material, int Count)> Output { get; }
            // A coop's, barn's or fold's (World.PetAnimals); 0 and -1 for the rest.
            public int Affection { get; }
            public int PettedDay { get; }
        }
        public IReadOnlyList<string> Warnings { get; }

        public static byte[] Write(World world, ulong seed, long savedAt, int generator = WorldGenerator.CaveVersion, long createdAt = 0, double playedSeconds = 0,
            int visited = 0)
        {
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            {
                w.Write(Encoding.ASCII.GetBytes(Magic));
                w.Write(FormatVersion);
                w.Write(seed);
                w.Write(world.Map.Width);
                w.Write(world.Map.Height);
                w.Write((byte)generator);
                w.Write(savedAt);
                w.Write(createdAt);
                w.Write(Math.Max(0, playedSeconds));
                w.Write((ushort)visited);
                w.Write(world.Clock);
                // The old rift's tier (format 9 to now): read and let go since the rift defense (2026-12-01).
                w.Write(0);
                w.Write(world.DefenseLevel);
                w.Write(world.DefenseDay);
                w.Write(world.ProgressLevel);
                w.Write((byte)world.Difficulty);

                // A trap's grates still down go as the floor they fell on (World.SavedTiles).
                var tiles = world.SavedTiles();
                var names = tiles.Select(t => t.Type.ToString()).Distinct().ToList();
                w.Write((ushort)names.Count);
                foreach (string name in names) w.Write(name);
                w.Write(tiles.Count);
                foreach (var tile in tiles)
                {
                    w.Write((ushort)tile.X);
                    w.Write((ushort)tile.Y);
                    w.Write((byte)names.IndexOf(tile.Type.ToString()));
                }

                var crops = world.Crops.ToList();
                w.Write(crops.Count);
                foreach (var crop in crops)
                {
                    w.Write((ushort)crop.X);
                    w.Write((ushort)crop.Y);
                    w.Write(crop.Definition.Id);
                    w.Write((long)crop.GrownAt(world.Tick));
                    w.Write(crop.WetLeft(world.Tick));
                }

                var chests = world.Chests.ToList();
                w.Write(chests.Count);
                foreach (var (x, y, contents) in chests)
                {
                    w.Write((ushort)x);
                    w.Write((ushort)y);
                    w.Write((ushort)contents.Items.Count);
                    foreach (var item in contents.Items) SavedItems.Write(w, item);
                    SavedItems.WriteCounts(w, contents.Runes.Select(p => (p.Key.Id, p.Value)));
                    SavedItems.WriteCounts(w, contents.Consumables.Select(p => (p.Key.Id, p.Value)));
                    SavedItems.WriteCounts(w, contents.Materials.Select(p => (p.Key.Id, p.Value)));
                }

                var machines = world.Machines.ToList();
                w.Write(machines.Count);
                foreach (var machine in machines)
                {
                    w.Write((ushort)machine.X);
                    w.Write((ushort)machine.Y);
                    // The high bit is set for a machine switched off; saves from before switches have it clear.
                    w.Write((byte)(machine.Direction | (machine.Enabled ? 0 : Machine.OffBit)));
                    w.Write(machine.Timer);
                    w.Write(machine.Carried?.Id ?? "");
                    w.Write(machine.Progress);
                    SavedItems.WriteCounts(w, machine.Inputs.Select(p => (p.Key.Id, p.Value)));
                    SavedItems.WriteCounts(w, machine.Outputs.Select(p => (p.Key.Id, p.Value)));
                    // A filter's materials (ids joined by |, which no id has), or an assembler's recipe.
                    w.Write(machine.Settings.Count > 0 ? string.Join("|", machine.Settings.Select(m => m.Id)) : machine.Recipe?.Id ?? "");
                    w.Write((byte)machine.Affection);
                    w.Write(machine.PettedDay);
                }

                var beds = world.Beds.ToList();
                w.Write(beds.Count);
                foreach (var (x, y, owner) in beds)
                {
                    w.Write((ushort)x);
                    w.Write((ushort)y);
                    w.Write(owner);
                }

                var locks = world.Locks.ToList();
                w.Write(locks.Count);
                foreach (var (x, y, owner) in locks)
                {
                    w.Write((ushort)x);
                    w.Write((ushort)y);
                    w.Write(owner);
                }

                var opened = world.OpenedPois.ToList();
                w.Write(opened.Count);
                foreach (int index in opened) w.Write((ushort)index);
                var prayers = world.Prayers.ToList();
                w.Write(prayers.Count);
                foreach (var (name, poi, day) in prayers)
                {
                    w.Write(name);
                    w.Write((ushort)poi);
                    w.Write(day);
                }
                var camps = world.LastCamps.ToList();
                w.Write(camps.Count);
                foreach (var (name, poi) in camps)
                {
                    w.Write(name);
                    w.Write((ushort)poi);
                }
                var rails = world.FixedRails.ToList();
                w.Write(rails.Count);
                foreach (int line in rails) w.Write((ushort)line);
                var records = world.DungeonRecords.ToList();
                w.Write(records.Count);
                foreach (var record in records)
                {
                    w.Write(record.Key);
                    w.Write(record.Entered);
                    w.Write(record.BestSeconds);
                    w.Write(record.LastClearDay);
                    w.Write(record.Clears);
                }
                w.Write(world.StarsFallen);
                w.Write(world.GreatStarFallen);
            }
            return stream.ToArray();
        }

        // What the world list shows (Docs/TitleRework.md 4-2): the head only, before the tiles. Throws InvalidDataException
        // when it is not a world save this game can read.
        public static WorldSummary ReadSummary(byte[] data, string name = "")
        {
            try
            {
                using var r = new BinaryReader(new MemoryStream(data ?? Array.Empty<byte>()), Encoding.UTF8);
                var head = ReadHead(r);
                return new WorldSummary(name ?? "", head.Version, head.Seed, head.Width, head.Height, head.Generator, head.Clock, head.CreatedAt, head.Played,
                    head.SavedAt, head.Visited, head.Progress, head.Difficulty);
            }
            catch (Exception e) when (e is EndOfStreamException || e is IOException || e is ArgumentException)
            {
                throw new InvalidDataException("월드 저장 데이터가 깨졌습니다.", e);
            }
        }

        static (int Version, ulong Seed, int Width, int Height, int Generator, long SavedAt, long CreatedAt, double Played, int Visited, long Clock, int RiftTier,
            int DefenseLevel, int DefenseDay, int Progress, WorldDifficulty Difficulty) ReadHead(BinaryReader r)
        {
            int version = SavedItems.ReadHeader(r, Magic, FormatVersion, "월드");
            ulong seed = r.ReadUInt64();
            int width = r.ReadInt32();
            int height = r.ReadInt32();
            if (width <= 0 || height <= 0 || width > 1 << 14 || height > 1 << 14) throw new InvalidDataException("월드 저장 데이터의 크기가 이상합니다.");
            int generator = version >= 12 ? r.ReadByte() : WorldGenerator.CaveVersion;
            long savedAt = r.ReadInt64();
            long createdAt = version >= 17 ? r.ReadInt64() : 0;
            double played = version >= 17 ? r.ReadDouble() : 0;
            if (double.IsNaN(played) || double.IsInfinity(played) || played < 0) played = 0;
            int visited = version >= 17 ? r.ReadUInt16() : 0;
            long clock = version >= 7 ? r.ReadInt64() : 0;
            int riftTier = version >= 8 ? r.ReadInt32() : 1;
            int defenseLevel = version >= 9 ? r.ReadInt32() : 1;
            int defenseDay = version >= 9 ? r.ReadInt32() : 0;
            int progress = r.ReadInt32();
            var difficulty = version >= 19 ? DifficultySheet.FromByte(r.ReadByte()) : WorldDifficulty.Easy;
            return (version, seed, width, height, generator, savedAt, createdAt, played, visited, clock, riftTier, defenseLevel, defenseDay, Math.Max(1, progress),
                difficulty);
        }

        // Throws InvalidDataException when the data is not a world save this game can read. Chests need the loot
        // sheets to read their contents; without them chests come back empty.
        public static WorldSave Read(byte[] data, TileData tileData, LootData loot = null)
        {
            var warnings = new List<string>();
            try
            {
                using var r = new BinaryReader(new MemoryStream(data ?? Array.Empty<byte>()), Encoding.UTF8);
                var (version, seed, width, height, generator, savedAt, createdAt, played, visited, clock, riftTier, defenseLevel, defenseDay, progress, difficulty) = ReadHead(r);

                var names = new List<string>();
                for (int count = r.ReadUInt16(); count > 0; count--) names.Add(r.ReadString());
                var types = names.Select(name => Enum.TryParse(name, out TileType type) ? type : (TileType?)null).ToList();
                var tiles = new List<TileChange>();
                for (int count = r.ReadInt32(); count > 0; count--)
                {
                    int x = r.ReadUInt16();
                    int y = r.ReadUInt16();
                    int index = r.ReadByte();
                    var type = index < types.Count ? types[index] : null;
                    if (type == null || x >= width || y >= height) continue;
                    tiles.Add(new TileChange(x, y, type.Value));
                }
                int unknownTiles = names.Count(name => !Enum.TryParse(name, out TileType _));
                if (unknownTiles > 0) warnings.Add($"없어진 칸 종류 {unknownTiles}가지를 건너뛰었습니다.");

                var crops = new List<(CropDefinition, int, int, long, long)>();
                for (int count = r.ReadInt32(); count > 0; count--)
                {
                    int x = r.ReadUInt16();
                    int y = r.ReadUInt16();
                    string id = r.ReadString();
                    long grown = Math.Max(0, r.ReadInt64());
                    long wetLeft = 0;
                    if (version >= 7) wetLeft = Math.Max(0, r.ReadInt64());
                    else if (version >= 4) r.ReadBoolean();
                    var crop = tileData?.Crops.FirstOrDefault(c => c.Id == id);
                    if (crop == null)
                    {
                        warnings.Add($"없어진 작물 '{id}'를 건너뛰었습니다.");
                        continue;
                    }
                    // Before days a crop's age was ticks since planting; it comes back as far along, dry.
                    if (version < 7 && SecondsBeforeDays.TryGetValue(id, out float before))
                        grown = (long)Math.Min(crop.GrowTicks, grown / (before * World.TicksPerSecond) * crop.GrowTicks);
                    crops.Add((crop, x, y, grown, wetLeft));
                }

                var chests = new List<(int, int, Inventory)>();
                for (int count = version >= 2 ? r.ReadInt32() : 0; count > 0; count--)
                {
                    int x = r.ReadUInt16();
                    int y = r.ReadUInt16();
                    var contents = new Inventory();
                    int items = r.ReadUInt16();
                    for (int i = 0; i < items; i++)
                    {
                        var item = loot == null ? SavedItems.Skip(r, version >= EnchantVersion, version >= CoreVersion) : SavedItems.Read(r, loot, warnings, version >= EnchantVersion, version >= CoreVersion);
                        if (item != null) contents.TryAdd(item);
                    }
                    var runes = SavedItems.ReadCounts(r);
                    var consumables = SavedItems.ReadCounts(r);
                    var materials = SavedItems.ReadCounts(r);
                    if (loot != null)
                    {
                        foreach (var (id, n) in runes) Add(loot.Runes.FirstOrDefault(d => d.Id == id), d => contents.AddRune(d, n), id);
                        foreach (var (id, n) in consumables) Add(loot.Consumables.FirstOrDefault(d => d.Id == id), d => contents.AddConsumable(d, n), id);
                        foreach (var (id, n) in materials) Add(loot.Materials.FirstOrDefault(d => d.Id == id), d => contents.AddMaterial(d, n), id);
                    }
                    chests.Add((x, y, contents));
                }
                var machines = new List<SavedMachine>();
                for (int count = version >= 3 ? r.ReadInt32() : 0; count > 0; count--)
                {
                    int x = r.ReadUInt16();
                    int y = r.ReadUInt16();
                    int direction = r.ReadByte();
                    int timer = r.ReadInt32();
                    string carried = r.ReadString();
                    float along = r.ReadSingle();
                    var input = SavedItems.ReadCounts(r);
                    var output = SavedItems.ReadCounts(r);
                    MaterialDefinition Find(string id) => loot?.Materials.FirstOrDefault(m => m.Id == id);
                    List<(MaterialDefinition, int)> Resolve(List<(string Id, int Count)> stacks) =>
                        stacks.Select(s => (Find(s.Id), s.Count)).Where(s => s.Item1 != null).ToList();
                    string setting = version >= 6 ? r.ReadString() : "";
                    var picks = setting.Split('|').Where(id => id.Length > 0).Select(Find).Where(m => m != null).ToList();
                    int affection = version >= 10 ? r.ReadByte() : 0;
                    int pettedDay = version >= 10 ? r.ReadInt32() : -1;
                    machines.Add(new SavedMachine(x, y, direction, timer, carried.Length > 0 ? Find(carried) : null, along, Resolve(input), Resolve(output),
                        picks, setting.Length > 0 ? loot?.Recipes.FirstOrDefault(rc => rc.Id == OldWeapons.NowCalled(setting)) : null, affection, pettedDay));
                }
                var beds = new List<(int, int, string)>();
                for (int count = version >= 5 ? r.ReadInt32() : 0; count > 0; count--)
                {
                    int x = r.ReadUInt16();
                    int y = r.ReadUInt16();
                    beds.Add((x, y, r.ReadString()));
                }
                var locks = new List<(int, int, string)>();
                for (int count = version >= 11 ? r.ReadInt32() : 0; count > 0; count--)
                {
                    int x = r.ReadUInt16();
                    int y = r.ReadUInt16();
                    locks.Add((x, y, r.ReadString()));
                }
                var opened = new List<int>();
                for (int count = version >= 13 ? r.ReadInt32() : 0; count > 0; count--) opened.Add(r.ReadUInt16());
                var prayers = new List<(string, int, int)>();
                for (int count = version >= 13 ? r.ReadInt32() : 0; count > 0; count--) prayers.Add((r.ReadString(), r.ReadUInt16(), r.ReadInt32()));
                var camps = new List<(string, int)>();
                for (int count = version >= 13 ? r.ReadInt32() : 0; count > 0; count--) camps.Add((r.ReadString(), r.ReadUInt16()));
                var rails = new List<int>();
                for (int count = version >= 14 ? r.ReadInt32() : 0; count > 0; count--) rails.Add(r.ReadUInt16());
                var entries = new List<(int, int)>();
                for (int count = version == 15 ? r.ReadInt32() : 0; count > 0; count--) entries.Add((r.ReadUInt16(), r.ReadInt32()));
                var records = new List<DungeonRecord>();
                for (int count = version >= 16 ? r.ReadInt32() : 0; count > 0; count--)
                    records.Add(new DungeonRecord(r.ReadString(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32()));
                bool starsFallen = version >= 18 && r.ReadBoolean();
                bool greatStar = version >= 20 && r.ReadBoolean();
                return new WorldSave(seed, savedAt, clock, riftTier, Math.Max(1, progress), tiles, crops, chests, machines, warnings, beds,
                    defenseLevel, defenseDay, locks)
                {
                    CreatedAt = createdAt, PlayedSeconds = played, Visited = visited,
                    Width = width, Height = height, Generator = generator, OpenedPois = opened, Prayers = prayers, LastCamps = camps, FixedRails = rails, DungeonEntries = entries,
                    DungeonRecords = records, StarsFallen = starsFallen, GreatStarFallen = greatStar, Difficulty = difficulty,
                };

                void Add<T>(T definition, Action<T> add, string id) where T : class
                {
                    if (definition != null) add(definition);
                    else warnings.Add($"상자 속 없어진 '{id}'를 건너뛰었습니다.");
                }
            }
            catch (Exception e) when (e is EndOfStreamException || e is IOException || e is ArgumentException)
            {
                throw new InvalidDataException("월드 저장 데이터가 깨졌습니다.", e);
            }
        }
    }
}

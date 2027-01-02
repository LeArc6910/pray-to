using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public static class RepoFile
    {
        // Unity runs tests from the project root; dotnet test runs them from the build output folder.
        public static string Find(string relativePath)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string candidate = Path.Combine(dir.FullName, relativePath);
                    if (File.Exists(candidate)) return candidate;
                }
            }
            throw new FileNotFoundException(relativePath);
        }
    }

    public static class Mods
    {
        // A single modifier written in the sheet syntax, e.g. "Fire:Damage+12%".
        public static Modifier Of(string text)
        {
            var range = ModifierSyntax.Parse(text);
            Assert.IsTrue(range.IsFixed, text);
            return new Modifier(range.Stat, range.Kind, range.Min, range.Tags);
        }
    }

    public static class ShippedLoot
    {
        public static LootData Load() => WithCores(Read(LootSheets.CoresFile));

        static string Read(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Loot/" + file));

        // The shipped sheets with another cores.csv.
        public static LootData WithCores(string cores)
        {
            return LootSheets.Parse(
                Read(LootSheets.BasesFile),
                Read(LootSheets.AffixesFile),
                Read(LootSheets.RunesFile),
                Read(LootSheets.RunewordsFile),
                Read(LootSheets.ConsumablesFile),
                Read(LootSheets.MaterialsFile),
                Read(LootSheets.RecipesFile),
                Read(LootSheets.SetsFile),
                Read(WeaponKind.File),
                cores);
        }
    }

    public static class Gear
    {
        public static readonly LootData Data = ShippedLoot.Load();

        // An item with the lowest implicit rolls, the given affixes and empty sockets.
        public static Item Plain(string baseId, int sockets = 0, Rarity rarity = Rarity.Common, params ItemAffix[] affixes)
        {
            var itemBase = Data.FindBase(baseId);
            var implicits = itemBase.Implicits.Select(r => new Modifier(r.Stat, r.Kind, r.Min, r.Tags)).ToList();
            return new Item(itemBase, itemBase.Level, rarity, implicits, affixes, sockets);
        }

        // A save's bytes with these items as they were written before enchants: each without its last byte. For tests
        // that put an older version on a save of now (CharacterSave.EnchantVersion, WorldSave.EnchantVersion).
        public static byte[] BeforeEnchants(byte[] save, params Item[] items)
        {
            foreach (var item in items)
            {
                using var stream = new System.IO.MemoryStream();
                using (var w = new System.IO.BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) SavedItems.Write(w, item);
                var written = stream.ToArray();
                int at = save.AsSpan().IndexOf(written);
                if (at < 0) throw new InvalidOperationException($"{item.Base.Id} is not in the save");
                // The element and the (empty) core after it.
                save = save.Take(at + written.Length - 2).Concat(save.Skip(at + written.Length)).ToArray();
            }
            return save;
        }

        // The affix's first tier with a chosen value.
        public static ItemAffix Affix(string id, int value)
        {
            var tier = Data.FindAffix(id).Tiers[0];
            return new ItemAffix(tier, new Modifier(tier.Modifier.Stat, tier.Modifier.Kind, value, tier.Modifier.Tags));
        }

        public static Equipment Wearing(params string[] baseIds)
        {
            var equipment = new Equipment();
            foreach (string id in baseIds) equipment.Equip(Plain(id));
            return equipment;
        }

        // A weapon in hand with an element put on it at the smith's (World.EnchantItem).
        public static Equipment Enchanted(string baseId, SkillTag element)
        {
            var weapon = Plain(baseId);
            weapon.Enchant = element;
            var equipment = new Equipment();
            equipment.Equip(weapon);
            return equipment;
        }
    }

    // Moves a player somewhere in steps the host accepts: it takes only about two tiles a move (World.MovePlayer), and
    // a longer jump is refused and leaves the player where they were.
    public static class Moves
    {
        public static void Walk(World world, Player player, Vec2 to)
        {
            for (int i = 0; i < 200 && Vec2.Distance(player.Position, to) > 0.001f; i++)
            {
                var step = (to - player.Position).ClampLength(2);
                Assert.IsTrue(world.MovePlayer(player.Id, player.Position + step, player.Facing, 10), "the host refused a step");
            }
        }
    }

    public static class Maps
    {
        // '#' is wall and anything else floor. The first row is the top of the map, as it reads on screen.
        public static TileMap FromRows(params string[] rows)
        {
            var map = new TileMap(rows[0].Length, rows.Length, TileType.Floor);
            for (int row = 0; row < rows.Length; row++)
            {
                for (int x = 0; x < rows[row].Length; x++)
                {
                    if (rows[row][x] == '#') map[x, rows.Length - 1 - row] = TileType.Wall;
                    if (rows[row][x] == '~') map[x, rows.Length - 1 - row] = TileType.Water;
                }
            }
            return map;
        }

        // An open room with walls around it.
        public static TileMap Room(int size)
        {
            var rows = Enumerable.Range(0, size)
                .Select(row => row == 0 || row == size - 1 ? new string('#', size) : "#" + new string('.', size - 2) + "#")
                .ToArray();
            return FromRows(rows);
        }
    }

    public static class Monsters
    {
        public static readonly MonsterData Shipped = WithPacks();

        // The shipped monsters with the packs of packs.csv on them, as the game reads them (GameSheets.LoadMonsters).
        static MonsterData WithPacks()
        {
            var data = MonsterSheet.Parse(
                File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Monsters/monsters.csv")),
                File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Monsters/monster_attacks.csv")));
            PackSheet.Parse(File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Monsters/packs.csv")), data);
            return data;
        }

        public const string Header = "id,name,level,health,damage,armor,speed,radius,aggro,reach,windup,cooldown,weight\n";

        // A slime that hits hard enough to drop a bare-handed player in one strike.
        public static readonly MonsterData Brute = MonsterSheet.Parse(Header + "brute,깡패,1,1000,500,0,2,0.4,8,0.5,0.5,1,1\n");

        // Never notices anyone and takes a beating, so targets stay where they were put.
        public static readonly MonsterDefinition Dummy = MonsterSheet.Parse(Header + "dummy,허수아비,1,1000,0,0,1,0.4,0,0.5,0.5,1,1\n").Find("dummy");
    }

    public static class Bosses
    {
        static string Read(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + file));

        public static readonly BossData Shipped = BossSheet.Parse(Read(BossSheet.BossesFile), Read(BossSheet.AttacksFile), Monsters.Shipped, Read(BossBeatSheet.BeatsFile), Read(BossAwakenSheet.File));

        // The shipped bosses with their arenas and entrances (arenas.csv). Read apart from Shipped, which stays without
        // them: the fights' own tests start the moment a boss wakes.
        public static readonly BossData Staged = WithArenas();

        static BossData WithArenas()
        {
            var data = BossSheet.Parse(Read(BossSheet.BossesFile), Read(BossSheet.AttacksFile), Monsters.Shipped, Read(BossBeatSheet.BeatsFile), Read(BossAwakenSheet.File));
            ArenaSheet.Parse(Read(ArenaSheet.File), data);
            return data;
        }

        public const string BossesHeader = "id,name,health,health_per_player,armor,speed,radius,phases,roar,roar_radius,roar_damage\n";
        public const string AttacksHeader =
            "boss,id,name,phases,shape,target,telegraph,damage,radius,length,angle,width,count,spread,speed,cooldown,weight,summon\n";

        // A boss that only ever uses the given attack rows, for testing one pattern at a time.
        public static BossDefinition With(string attackRows, string phases = "", int health = 1000) =>
            Parse(BossesHeader + $"dummy,허수아비,{health},50,0,2,1,{phases},1,3,10\n", AttacksHeader + attackRows).Find("dummy");

        public static BossData Parse(string bosses, string attacks, string beats = null) => BossSheet.Parse(bosses, attacks, Monsters.Shipped, beats);
    }

    public static class Tiles
    {
        static string Read(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/World/" + file));

        public static readonly TileData Shipped = TileSheet.Parse(Read(TileSheet.File), Gear.Data, Read(TileSheet.CropsFile), Read(TileSheet.MachinesFile), Read(TerrainSheet.File), Read(RoomSheet.File), Read(RoomSheet.RolesFile), Read(PoiSheet.File),
            Read(DungeonSheet.File), Read(DungeonSheet.GraphsFile));
    }

    public static class People
    {
        static string Read(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Npcs/" + file));

        public static readonly NpcData Shipped = NpcSheet.Parse(Read(NpcSheet.NpcsFile), Read(NpcSheet.ShopFile), Gear.Data, Read(NpcSheet.RequestsFile));
    }

    public static class Tales
    {
        static string Read(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Story/" + file));

        public static readonly StoryData Shipped = StorySheet.Parse(Read(StorySheet.PlacesFile), Read(StorySheet.CharactersFile), Read(StorySheet.StoryFile), Gear.Data, Bosses.Shipped,
            File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + BossHintSheet.File)), File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Bosses/" + BossHintSheet.RulesFile)), Read(StoryAskSheet.File), Read(QuestSheet.File));
        public static readonly string PlacesCsv = Read(StorySheet.PlacesFile);
        public static readonly string CharactersCsv = Read(StorySheet.CharactersFile);

        // The shipped places and people with a story of the test's own.
        public static StoryData Parse(string places, string characters, string story) => StorySheet.Parse(places, characters, story, Gear.Data, Bosses.Shipped);
    }

    public static class Guide
    {
        public static readonly GuideData Shipped = GuideSheet.Parse(File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Guide/" + GuideSheet.File)), Gear.Data);
    }

    public static class Classes
    {
        static string Read(string file) => File.ReadAllText(RepoFile.Find("Assets/_Project/Data/Classes/" + file));

        public static readonly ClassData Shipped = ClassSheet.Parse(Read(ClassSheet.ClassesFile), Read(ClassSheet.SkillsFile), Read(ClassSheet.PassivesFile),
            Read(LifeSkillSheet.SkillsFile), Read(LifeSkillSheet.PassivesFile));

        public const string ClassesHeader = "id,name,description,passive\n";
        public const string SkillsHeader = "id,name,class,kind,tags,damage,cooldown,radius,speed,range,duration,modifiers,grants,description\n";

        public static SkillDefinition Skill(string id) => Shipped.Skills.First(s => s.Id == id);
    }

    // Small hand-written sheets, so a test can see every row it depends on.
    public static class TestLoot
    {
        public const string BasesHeader = "id,name,slot,level,tags,implicit,sockets,weight\n";
        public const string AffixesHeader = "id,kind,name,slots,level,weight,modifier\n";
        public const string RunesHeader = "id,name,level,weight,weapon,armor,jewelry\n";
        public const string RunewordsHeader = "id,name,slots,runes,modifiers\n";

        public const string Bases = BasesHeader +
            "sword,검,weapon,1,melee,Damage+5,2,1\n" +
            "helm,투구,helmet,1,,Armor+3,2,1\n";

        public const string Affixes = AffixesHeader +
            "sharp,prefix,날카로운,weapon,1,1,Damage+1~2\n" +
            "sharp,,,,10,1,Damage+4~5\n" +
            "swift,suffix,신속의,weapon|ring,1,1,AttackSpeed+3~5%\n";

        public const string Runes = RunesHeader +
            "ember,불씨 룬,1,1,Fire:Damage+12%,Armor+4,Fire:Damage+6%\n" +
            "wind,바람 룬,1,1,AttackSpeed+6%,MoveSpeed+4%,AttackSpeed+3%\n";

        public const string Runewords = RunewordsHeader +
            "storm,폭풍,weapon,wind|ember,Lightning:Damage+40%\n";

        public static LootData Parse(
            string bases = Bases,
            string affixes = Affixes,
            string runes = Runes,
            string runewords = Runewords,
            string consumables = "",
            string materials = "",
            string recipes = "") =>
            LootSheets.Parse(bases, affixes, runes, runewords, consumables, materials, recipes);

        public static void AssertError(LootData data, params string[] parts)
        {
            Assert.IsTrue(
                data.Errors.Any(error => parts.All(error.Contains)),
                $"No error mentions {string.Join(" + ", parts)}. Errors:\n{string.Join("\n", data.Errors)}");
        }
    }

    public static class Reels
    {
        // Lets the bite go on until the reel gauge's marker is in the middle, and presses: the fish is landed.
        public static void Land(World world, Player player)
        {
            int ticks = World.CenterTicks(player.Fishing.Difficulty);
            for (int i = 0; i < ticks; i++) world.Step();
            Assert.IsTrue(world.Fish(player.Id, ticks));
        }
    }

    // Building things as a player would: standing beside a tile facing it and placing, then letting time pass.
    public static class Builds
    {
        public static void Place(World world, Player player, MaterialDefinition material, int x, int y, Vec2 facing)
        {
            Face(world, player, x, y, facing);
            player.Inventory.AddMaterial(material);
            Assert.IsTrue(world.PlaceTile(player.Id, material), $"{material.Id} at ({x}, {y})");
            Assert.AreEqual(material.Places, world.Map[x, y], $"{material.Id} landed somewhere else");
        }

        // Stands the player on the tile beside (x, y), facing it that way.
        public static void Face(World world, Player player, int x, int y, Vec2 facing) => Walk(world, player, TileMap.Center(x, y) - facing, facing);

        // Walks straight to the spot; what stands in the way stops them short.
        public static void Walk(World world, Player player, Vec2 stand, Vec2 facing)
        {
            for (int i = 0; i < 20 && Vec2.Distance(player.Position, stand) > 0.01f; i++)
            {
                world.MovePlayer(player.Id, player.Position + (stand - player.Position).ClampLength(1.5f), facing, 10);
            }
            world.MovePlayer(player.Id, player.Position, facing, 1);
        }

        public static void Run(World world, float seconds)
        {
            for (int i = 0; i < World.Ticks(seconds); i++) world.Step();
            world.TakeEvents();
        }
    }
}

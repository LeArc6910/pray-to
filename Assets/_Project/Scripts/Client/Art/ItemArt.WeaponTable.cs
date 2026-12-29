using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // The weapons of the table (Docs/WeaponTable.md): thirteen kinds, each from a hunting set, the elites, the rift and a
    // boss of its band. The kind gives the drawing, the source its colours and a crest of its own: the boss's horn, wing
    // or tentacle, the set's beast, the rift's loose shards. The crest is laid on both sides of the kind's crest place, so one
    // source's thirteen weapons look made by one hand and one kind's many weapons differ in outline, not only in colour.
    static partial class ItemArt
    {
        // Where a crest sits on a kind's drawing: a pixel of the weapon, the way it points and the way out to one side.
        readonly struct CrestPlace
        {
            public CrestPlace(int x, int y, int fx, int fy, int ox, int oy) => (X, Y, FX, FY, OX, OY) = (x, y, fx, fy, ox, oy);
            public readonly int X, Y, FX, FY, OX, OY;
        }

        // Each kind's two crest places and the pixel its stone is set in. In the 10 by 10 of the kinds' own rows.
        static readonly Dictionary<string, (CrestPlace One, CrestPlace Other, (int X, int Y) Stone)> CrestPlaces =
            new Dictionary<string, (CrestPlace, CrestPlace, (int, int))>
            {
                ["sword"] = (new CrestPlace(5, 5, 1, -1, -1, 0), new CrestPlace(5, 5, 1, -1, 0, 1), (4, 6)),
                ["dagger"] = (new CrestPlace(5, 5, 1, -1, -1, 0), new CrestPlace(5, 5, 1, -1, 0, 1), (4, 7)),
                ["greatsword"] = (new CrestPlace(4, 5, 1, -1, -1, 0), new CrestPlace(5, 5, 1, -1, 0, 1), (3, 7)),
                ["spear"] = (new CrestPlace(6, 3, 1, -1, -1, 0), new CrestPlace(6, 3, 1, -1, 0, 1), (7, 2)),
                ["hammer"] = (new CrestPlace(4, 3, 0, -1, -1, 0), new CrestPlace(7, 3, 0, -1, 1, 0), (6, 1)),
                ["gauntlet"] = (new CrestPlace(2, 7, 0, -1, -1, 0), new CrestPlace(7, 7, 0, -1, 1, 0), (4, 5)),
                ["bow"] = (new CrestPlace(2, 4, 0, -1, -1, 0), new CrestPlace(2, 5, 0, 1, -1, 0), (2, 4)),
                ["crossbow"] = (new CrestPlace(4, 7, 0, -1, -1, 0), new CrestPlace(5, 7, 0, -1, 1, 0), (4, 5)),
                ["gun"] = (new CrestPlace(5, 4, 1, -1, -1, 0), new CrestPlace(6, 4, 1, -1, 0, 1), (6, 6)),
                ["cannon"] = (new CrestPlace(3, 3, 1, -1, -1, 0), new CrestPlace(6, 5, 1, -1, 0, 1), (2, 7)),
                ["throwing"] = (new CrestPlace(4, 4, -1, -1, -1, 0), new CrestPlace(6, 6, 1, 0, 0, 1), (5, 5)),
                ["staff"] = (new CrestPlace(6, 3, 1, -1, -1, 0), new CrestPlace(6, 3, 1, -1, 0, 1), (5, 4)),
                ["wand"] = (new CrestPlace(5, 5, 1, -1, -1, 0), new CrestPlace(5, 5, 1, -1, 0, 1), (4, 6)),
                ["orb"] = (new CrestPlace(3, 6, 0, -1, -1, 0), new CrestPlace(6, 6, 0, -1, 1, 0), (4, 6)),
                ["lute"] = (new CrestPlace(5, 4, 1, -1, -1, 0), new CrestPlace(5, 4, 1, -1, 0, 1), (4, 7)),
            };

        // A crest: from its foot (the last row) along the weapon, and in each row from the weapon's side outward. The letters
        // are the metal (L M m d), the stone (g G w) and gold (y). '|' parts the rows.
        static readonly Dictionary<string, string> Crests = new Dictionary<string, string>
        {
            // Bosses.
            ["cave_warden"] = ".g.|MM.|MmL|mm.",
            ["antlion"] = ".L.|..L|.MM|MM.",
            ["crystal_queen"] = "..w|.g.|gG.|Gg.",
            ["mad_general"] = "...|L..|MML|rr.",
            ["tide_serpent"] = ".g.|..g|.g.|gG.",
            ["crown_wraith"] = "y.y|yyy|...|g..",
            ["lava_titan"] = "...|.gw|dGg|dd.",
            ["vein_eater"] = "L.L|M.M|.g.|MM.",
            ["shrine_samurai"] = "...|.gg|.wg|yr.",
            ["void_lord"] = "..g|.G.|G.g|.G.",
            ["black_knight"] = "..d|.dd|dG.|dd.",
            ["silk_mother"] = "s.s|.s.|s.s|.s.",
            ["royal_colossus"] = "...|yYy|Y.Y|yYy",
            ["plague_marshal"] = "...|.g.|gGg|.M.",
            ["gate_twins"] = "g..|.g.|.G.|G..",
            ["hero_kyle"] = "..w|.wg|wg.|gG.",
            ["old_demon_king"] = ".G.|..G|.GG|gG.",
            ["void_devourer"] = "...|G.G|gwg|.G.",
            ["fallen_apostle"] = "..d|.dG|dGw|Gw.",
            ["red_dragon"] = "G.w|GG.|gGG|G..",
            ["black_hydra"] = "g.g|GgG|.G.|.G.",
            // The hunting sets' beasts.
            ["beetle"] = "...|.L.|MMm|...",
            ["slime"] = "...|.g.|.L.|MM.",
            ["frostwolf"] = "...|L..|sL.|ss.",
            ["scorpion"] = "...|.LL|..M|.M.",
            ["crab"] = "...|L.L|MLM|...",
            ["salamander"] = "...|r..|yr.|r..",
            ["shadow"] = "...|..m|.m.|m..",
            ["voideye"] = "...|.M.|MwM|.M.",
            ["silk"] = "...|s..|.s.|s..",
            ["comet"] = "...|..w|.L.|L..",
            ["nebula"] = "...|g..|..g|.w.",
            ["starlion"] = "...|yLy|LML|.y.",
            ["corona"] = "...|L..|LL.|L..",
            ["gilded"] = "...|...|yy.|y..",
            // The rift's shards, loose from the weapon.
            ["rift_first"] = "...|.g.|...|.G.",
            ["rift_split"] = "...|.g.|.G.|...",
            ["rift_deep"] = "...|.gG|...|.g.",
            ["rift_twisted"] = ".g.|..G|.g.|...",
            ["rift"] = "..g|.G.|..g|...",
            ["rift_star"] = "..y|.ywy|..y|...",
        };

        // The elites' seven bands: a collar of gold with one more thing each band.
        static readonly string[] EliteCrests = { "...|...|.y.|yy.", "...|y..|yy.|...", "...|.y.|yLy|...", "...|..y|yy.|.y.", "...|y.y|yy.|...", ".y.|yg.|y..|...", "..y|.y.|yyg|..." };

        // Whose crest a weapon of the table wears; null for the ore weapons and the older pieces with their own drawings.
        static string CrestOf(ItemBase item)
        {
            if (item.Slot != ItemSlot.Weapon || item.IsPickaxe || item.IsElemental || item.Kind == null || !CrestPlaces.ContainsKey(item.Kind.Id)) return null;
            if (item.IsEliteUnique) return EliteCrests[DamageBands.BandOfLevel(item.Level) - 1];
            string source = item.IsLegendary ? item.Legendary : item.SetId;
            return source != null && Crests.TryGetValue(source, out string crest) ? crest : null;
        }

        // The kind's rows on a wider ground with the crest on both sides, behind the weapon, and the stone set in it.
        static string[] Crested(string[] rows, ItemBase item, string crest)
        {
            const int Edge = 3;
            int size = rows.Length + Edge * 2;
            var ground = Enumerable.Range(0, size).Select(_ => Enumerable.Repeat('.', size).ToArray()).ToArray();
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++) ground[y + Edge][x + Edge] = rows[y][x];
            var bare = ground.Select(r => (char[])r.Clone()).ToArray();
            var (one, other, stone) = CrestPlaces[item.Kind.Id];
            var lines = crest.Split('|');
            foreach (var place in new[] { one, other })
                for (int i = 0; i < lines.Length; i++)
                {
                    int along = lines.Length - 1 - i;
                    int x = place.X + Edge + place.FX * along, y = place.Y + Edge + place.FY * along;
                    // Out from the weapon's own side here, however wide it is.
                    while (Inside(x, y) && bare[y][x] != '.') (x, y) = (x + place.OX, y + place.OY);
                    foreach (char c in lines[i])
                    {
                        if (c != '.' && Inside(x, y) && bare[y][x] == '.') ground[y][x] = c;
                        (x, y) = (x + place.OX, y + place.OY);
                    }
                }
            ground[stone.Y + Edge][stone.X + Edge] = item.Set != null && !item.IsLegendary ? 'M' : 'g';
            return ground.Select(r => new string(r)).ToArray();

            bool Inside(int x, int y) => x >= 0 && y >= 0 && x < size && y < size;
        }
    }
}

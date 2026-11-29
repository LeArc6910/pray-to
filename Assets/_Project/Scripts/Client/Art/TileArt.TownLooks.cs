using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // The towns' floors in each biome's look (묶음 T5 of Docs/TownLayout.md, TownLooks): the paving (stone, brick), the
    // piers' planks and the streets, drawn for frost, desert and ember. Each is the plain tile (the same slabs, boards,
    // cobbles and kerbs) in the look's colours with a few marks of its own: snow in the joints, sand blown into them,
    // embers in the cracks. FlatArt and the road's kerbs are laid over it as over the plain one.
    static partial class TileArt
    {
        static readonly Dictionary<(TileType, TownLook), PixelImage> TownFloors = new Dictionary<(TileType, TownLook), PixelImage>();
        static readonly Dictionary<(int, TownLook), PixelImage> TownRoads = new Dictionary<(int, TownLook), PixelImage>();

        // The paving or pier tile (StoneFloor, BrickFloor, Dock) in the look, before its edges; or null.
        public static PixelImage TownFloor(TileType type, TownLook look)
        {
            if (look == TownLook.Plain || type != TileType.StoneFloor && type != TileType.BrickFloor && type != TileType.Dock) return null;
            if (TownFloors.TryGetValue((type, look), out var made)) return made;
            return TownFloors[(type, look)] = DrawTownFloor(type, look);
        }

        // The street tile of the variant (RoadVariant: its kerbs by its neighbours) in the look; or null.
        public static PixelImage TownRoad(int variant, TownLook look)
        {
            if (look != TownLook.Frost && look != TownLook.Desert && look != TownLook.Ember) return null;
            variant = System.Math.Clamp(variant, 0, RoadVariants - 1);
            if (TownRoads.TryGetValue((variant, look), out var made)) return made;
            int sides = variant & 15, corners = variant >> 4 & 15, laying = variant >> 8;
            var road = DrawRoad(sides, corners, laying, look == TownLook.Frost ? FrostRoad : look == TownLook.Desert ? DesertRoad : EmberRoad);
            if (look == TownLook.Frost)
            {
                // Snow lying on some of the cobbles' tops, away from the kerbs.
                var snow = Rgba.Hex("#FFFFFF");
                foreach (var (x, y) in laying == 0 ? new[] { (4, 4), (5, 4), (10, 8), (7, 12) } : new[] { (6, 4), (11, 8), (12, 8), (4, 12) })
                {
                    // Only on a cobble (not a kerb laid over it, nor a joint).
                    var at = road[x, y];
                    bool cobble = false;
                    foreach (var tint in FrostRoad.Tints) cobble |= SameRgb(at, tint.Light) || SameRgb(at, tint.Main);
                    if (cobble) road[x, y] = snow;
                }
            }
            return TownRoads[(variant, look)] = road;
        }

        static bool SameRgb(Rgba a, Rgba b) => a.R == b.R && a.G == b.G && a.B == b.B;

        // Frost: grey-blue cobbles with snow on their tops, snow in the joints, kerbs capped white.
        static readonly RoadPaint FrostRoad = new RoadPaint
        {
            Mortar = Rgba.Hex("#56667E"), Grit = Rgba.Hex("#EAF4FC"), Edge = Rgba.Hex("#2A384C"),
            Tints = new[] { RoadPaint.Of("#E2ECF6", "#AEBFD2", "#8A9EB6"), RoadPaint.Of("#D4E0EC", "#A0B2C6", "#7E92AA"), RoadPaint.Of("#F0F6FC", "#BCCBDC", "#96A8BE") },
            Kerb = RoadPaint.Of("#FFFFFF", "#CCDAE8", "#8CA2BA"),
        };

        // Desert: flags of pale sandstone, sand in the joints.
        static readonly RoadPaint DesertRoad = new RoadPaint
        {
            Mortar = Rgba.Hex("#8A6C44"), Grit = Rgba.Hex("#E8D09C"), Edge = Rgba.Hex("#4A3620"),
            Tints = new[] { RoadPaint.Of("#EAD2A2", "#D2B482", "#AE9060"), RoadPaint.Of("#E0C694", "#C6A876", "#A48656"), RoadPaint.Of("#F0DAAE", "#DABE8C", "#B6986A") },
            Kerb = RoadPaint.Of("#F6E4BA", "#DEC492", "#A88654"),
        };

        // Ember: basalt cobbles, embers in the joints.
        static readonly RoadPaint EmberRoad = new RoadPaint
        {
            Mortar = Rgba.Hex("#3A3032"), Grit = Rgba.Hex("#A8361A"), Edge = Rgba.Hex("#181214"),
            Tints = new[] { RoadPaint.Of("#A2968F", "#857974", "#6A5F5C"), RoadPaint.Of("#978B86", "#7B706C", "#625856"), RoadPaint.Of("#ACA09A", "#8D817B", "#70655F") },
            Kerb = RoadPaint.Of("#B8ACA6", "#948882", "#685E5A"),
        };

        static PixelImage DrawTownFloor(TileType type, TownLook look)
        {
            PixelImage tile;
            (int X, int Y)[] marks;
            Rgba mark;
            switch (type, look)
            {
                // Frost: blue-grey slabs (the brick a frosted mauve), snow caught in the joints; rimed boards with snow
                // along their lit edges.
                case (TileType.StoneFloor, TownLook.Frost):
                    tile = Slabs("#8C9CB0", "#A8B8CC", "#76869C", "#4E5C72");
                    marks = new[] { (7, 7), (8, 7), (7, 6), (3, 15), (4, 15), (11, 11), (15, 2) };
                    mark = Rgba.Hex("#EAF4FC");
                    break;
                case (TileType.BrickFloor, TownLook.Frost):
                    tile = Slabs("#9A7E84", "#B49A9E", "#846A72", "#56444C");
                    marks = new[] { (7, 7), (8, 7), (7, 6), (3, 15), (4, 15), (11, 11), (15, 2) };
                    mark = Rgba.Hex("#EAF4FC");
                    break;
                case (TileType.Dock, TownLook.Frost):
                    tile = Planks("#C4CCD4", "#988C84", "#7A6E68", "#2E2A32", "#5A5660");
                    marks = new[] { (2, 0), (3, 0), (4, 0), (9, 5), (10, 5), (13, 10), (14, 10), (6, 15), (7, 15), (5, 1), (12, 6) };
                    mark = Rgba.Hex("#F4FAFF");
                    break;
                // Desert: dull sandstone slabs (the brick terracotta), sand blown into the joints; bleached boards.
                case (TileType.StoneFloor, TownLook.Desert):
                    tile = Slabs("#B09A7C", "#C4AE90", "#9A866A", "#6E5C46");
                    marks = new[] { (7, 7), (6, 7), (3, 15), (11, 12), (15, 3), (12, 15) };
                    mark = Rgba.Hex("#D8C08E");
                    break;
                case (TileType.BrickFloor, TownLook.Desert):
                    tile = Slabs("#C07C54", "#D49268", "#A66844", "#74442C");
                    marks = new[] { (7, 7), (6, 7), (3, 15), (11, 12), (15, 3), (12, 15) };
                    mark = Rgba.Hex("#E0C08C");
                    break;
                case (TileType.Dock, TownLook.Desert):
                    tile = Planks("#DCC494", "#C0A270", "#A08456", "#4A3620", "#6E5A44");
                    marks = new (int, int)[0];
                    mark = default;
                    break;
                // Ember: basalt slabs (the brick scorched), an ember in a crack; charred boards nailed with iron.
                case (TileType.StoneFloor, TownLook.Ember):
                    tile = Slabs("#584E4E", "#6C6260", "#483E40", "#261E20");
                    marks = new[] { (7, 3), (7, 4), (11, 12) };
                    mark = Rgba.Hex("#A8361A");
                    break;
                case (TileType.BrickFloor, TownLook.Ember):
                    tile = Slabs("#8C4A3A", "#A45C46", "#763C30", "#3A1C18");
                    marks = new[] { (7, 3), (11, 12) };
                    mark = Rgba.Hex("#D8581E");
                    break;
                case (TileType.Dock, TownLook.Ember):
                    tile = Planks("#6E564C", "#503E36", "#3A2C28", "#140E0E", "#6E6662");
                    marks = new[] { (6, 4), (12, 9) };
                    mark = Rgba.Hex("#A8361A");
                    break;
                default:
                    return null;
            }
            foreach (var (x, y) in marks) tile[x, y] = mark;
            return tile;
        }
    }
}

using Game.Core;

namespace Game.Client
{
    // The towns' floors in each biome's look (묶음 T5 of Docs/TownLayout.md, TownLooks): the paving (stone, brick), the
    // piers' planks and the streets, drawn for frost, desert and ember. Each is a tile of the plain one's size; FlatArt
    // and the road's kerbs are laid over it as over the plain one. A tile not drawn yet is null, and the plain one is
    // drawn instead.
    static partial class TileArt
    {
        // The paving or pier tile (StoneFloor, BrickFloor, Dock) in the look, before its edges; or null.
        public static PixelImage TownFloor(TileType type, TownLook look) => null;

        // The street tile of the variant (RoadVariant: its kerbs by its neighbours) in the look; or null.
        public static PixelImage TownRoad(int variant, TownLook look) => null;
    }
}

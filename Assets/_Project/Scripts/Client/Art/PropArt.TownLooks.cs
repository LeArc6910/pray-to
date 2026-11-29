using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Client
{
    // The towns' buildings in each biome's look (묶음 T5 of Docs/TownLayout.md, TownLooks): frost, desert and ember
    // drawings of the inn, the smithy, the shop, the temple, the barracks, the stable, the palace and the market stall.
    // Each is the plain one's size, its door and its roof rows (TownCanopy) where the plain one has them, so it stands,
    // lights and fades the same. A drawing not made yet is null, and the plain one is drawn instead.
    static partial class PropArt
    {
        static readonly Dictionary<(TileType, TownLook), PixelImage> TownLooksMade = new Dictionary<(TileType, TownLook), PixelImage>();

        // The building in the look, or null (the plain look, or not drawn yet).
        public static PixelImage TownBuildingLook(TileType type, TownLook look)
        {
            if (look == TownLook.Plain) return null;
            if (TownLooksMade.TryGetValue((type, look), out var made)) return made;
            var drawn = DrawTownLook(type, look);
            TownLooksMade[(type, look)] = drawn;
            return drawn;
        }

        static PixelImage DrawTownLook(TileType type, TownLook look) => null;
    }
}

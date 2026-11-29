using System.Collections.Generic;

namespace Game.Core
{
    // How a town looks by the biome it stands in (묶음 T5 of Docs/TownLayout.md; the owner: "C는 생물군계마다 다르게 만들어줘").
    // The biomes fall into four looks for the towns' buildings: the plain one (the dirt cave, the mushroom forest, the
    // crystal caves, the lake), frost (the ice cave: snow on the roofs, ice brick), desert (the sand cave: mud brick,
    // awnings and tents) and ember (the lava fields and the abyss: black stone, iron roofs).
    public enum TownLook : byte
    {
        Plain,
        Frost,
        Desert,
        Ember,
    }

    public static class TownLooks
    {
        public static TownLook Of(Biome biome) => biome switch
        {
            Biome.Ice => TownLook.Frost,
            Biome.Sand => TownLook.Desert,
            Biome.Lava or Biome.Abyss => TownLook.Ember,
            _ => TownLook.Plain,
        };

        // Whether the tile is inside a town laid out by version 11 (its things are the town's, not the cave's).
        public static bool InTown(IReadOnlyList<PlaceSite> places, int x, int y)
        {
            if (places != null)
                foreach (var site in places)
                    if (site.Planned && (x - site.X) * (x - site.X) + (y - site.Y) * (y - site.Y) <= site.Radius * site.Radius) return true;
            return false;
        }

        // The look of a town laid out by version 11 the tile is in, or plain anywhere else (its floors, streets and docks
        // are drawn in that look; a paved floor elsewhere keeps its one look).
        public static TownLook LookAt(IReadOnlyList<PlaceSite> places, int x, int y)
        {
            if (places != null)
                foreach (var site in places)
                    if (site.Planned && (x - site.X) * (x - site.X) + (y - site.Y) * (y - site.Y) <= site.Radius * site.Radius) return Of(site.Biome);
            return TownLook.Plain;
        }

        // The biome a thing at the tile is drawn for: inside a town laid out by version 11 its own (the biome at its
        // middle), so the whole town is of one look though a biome's border runs through it; anywhere else the tile's.
        public static Biome BiomeAt(IReadOnlyList<PlaceSite> places, BiomeMap biomes, int x, int y)
        {
            if (places != null)
                foreach (var site in places)
                    if (site.Planned && (x - site.X) * (x - site.X) + (y - site.Y) * (y - site.Y) <= site.Radius * site.Radius) return site.Biome;
            return biomes[x, y];
        }
    }
}

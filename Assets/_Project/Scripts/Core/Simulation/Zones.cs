using System;

namespace Game.Core
{
    // The level a spot is for (2026-11-27, Docs/ZoneLevels.md, NextTasks 3b): its biome's band (DamageBands.LevelOf, the
    // level its monsters are weighed at) and its zone (World.ZoneLevelAt: a zone more every ZoneRing tiles from the
    // spawn, each past the first +50% health and +35% hits), two levels a zone. What the screen shows by the place's
    // name, in its banner and on the map, so a player sees where they are ahead of themselves.
    public static class Zones
    {
        // Levels a zone past the first adds, and the range either side of the middle.
        public const int LevelsPerZone = 2;
        public const int Spread = 2;
        // Below the range by more than this: far too deep (red); below it at all: deep (orange).
        public const int FarBelow = 4;

        // The zone at a spot as World.ZoneLevelAt works it out with the game's WorldConfig, out of a dungeon.
        public static int ZoneAt(Vec2 spawn, Vec2 at, int mapScale, int zoneLevel = 1, float ring = 30) =>
            zoneLevel + (ring > 0 ? (int)(Vec2.Distance(at, spawn) / (ring * Math.Max(1, mapScale))) : 0);

        public static (int Low, int High) LevelRange(Biome biome, int zone)
        {
            int middle = DamageBands.LevelOf(DamageBands.BandOf(biome)) + LevelsPerZone * Math.Max(0, zone - 1);
            return (Math.Max(1, middle - Spread), middle + Spread);
        }

        // The range around a level itself (a boss's, a rift's), the same spread.
        public static (int Low, int High) LevelRange(int level) => (Math.Max(1, level - Spread), level + Spread);

        // A dungeon's. Its Level is a zone, not a level (DungeonInstance.Level), so it reads as the field's does at that zone
        // of its biome; but a lair is for its boss's level, and a rift's Level is a real one.
        public static (int Low, int High) LevelRange(DungeonInstance dungeon) =>
            dungeon.Gate.Lair != null ? LevelRange(dungeon.Gate.Lair.Level)
            : dungeon.Gate.Rift ? LevelRange(dungeon.Level)
            : LevelRange(dungeon.Biome, dungeon.Level);

        // What a dungeon's card and the line under the minimap say of it: "Lv 5~9", a lair "권장 레벨 60" (as its boss's
        // entrance says it), a rift its own level.
        public static string Text(DungeonInstance dungeon) =>
            dungeon.Gate.Lair != null ? $"권장 레벨 {dungeon.Gate.Lair.Level}"
            : dungeon.Gate.Rift ? $"레벨 {dungeon.Level}"
            : Text(LevelRange(dungeon));

        // 0: the player is up to it; 1: below it (orange); 2: far below (red).
        public static int Danger(int playerLevel, (int Low, int High) range) =>
            playerLevel >= range.Low ? 0 : playerLevel >= range.Low - FarBelow ? 1 : 2;

        public static string Text((int Low, int High) range) => $"Lv {range.Low}~{range.High}";
    }
}
